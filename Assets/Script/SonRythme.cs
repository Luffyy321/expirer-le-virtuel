using UnityEngine;
using UnityEngine.UI;

// une boucle sonore (nappe, bruit rose, bruit brun, vagues, vent doux) dont le volume et un passe-bas
// suivent RespirationCarree :
//   inspire : monte doucement, le filtre s'ouvre
//   retiens : glisse vers un niveau bas en ~1 s et y reste
//   souffle : remonte vite puis redescend lentement, le filtre se referme
//   maintiens : reste bas
// tout est lisse : aucun a-coup. Sans fichier audio, le son reste muet.
// installe par Tools/Créer le menu (un enfant "Son ..." de "Repères respiration" par boucle),
// avec sa carte dans l'onglet Guide du panneau (rond = coupe / remet, slider = volume, sauvegardes)
[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(AudioLowPassFilter))]
public class SonRythme : MonoBehaviour
{
    public RespirationCarree respiration;
    public AudioClip clip;
    public string cle = "Nappe"; // nom de sauvegarde (volume / coupe)

    [Range(0f, 1f)] public float volume = 0.2f;
    public bool muet = false;
    public Slider slider;   // rempli par Tools/Créer le menu
    public Button bouton;   // le rond : coupe / remet
    public PictoRond picto;
    public AudioSource sonClic;

    [Header("Modulation selon les phases")]
    [Range(0f, 1f)] public float niveauBas = 0.25f;        // retentions et attente
    [Range(0f, 1f)] public float niveauHaut = 1f;          // en haut de l'inspiration
    [Range(0f, 1f)] public float niveauExpiration = 0.85f; // l'expiration repart un peu moins fort
    public float filtreFerme = 600f;   // Hz, au niveau bas
    public float filtreOuvert = 5000f; // Hz, au niveau haut
    public float lissage = 0.15f;      // secondes : adoucit tous les changements

    public bool logs = false; // un log a chaque changement de phase (un seul son suffit)

    AudioSource source;
    AudioLowPassFilter filtre;
    float niveau;
    float gain;
    int dernierePhase = -1;

    string CleVolume => cle == "Nappe" ? "volumeGuide" : "volumeBoucle" + cle; // la nappe garde son ancienne sauvegarde
    string CleMuet => cle == "Nappe" ? "muetGuide3" : "muetBoucle2" + cle; // nouvelles cles : nouveaux reglages de depart

    void Awake()
    {
        volume = PlayerPrefs.GetFloat(CleVolume, volume);
        muet = PlayerPrefs.GetInt(CleMuet, 1) == 1; // tous coupes au depart (seul le Souffle joue)
        if (respiration == null) respiration = FindAnyObjectByType<RespirationCarree>();

        source = GetComponent<AudioSource>();
        filtre = GetComponent<AudioLowPassFilter>();
        filtre.lowpassResonanceQ = 1f;

        niveau = niveauBas;
        source.loop = true;
        source.spatialBlend = 0f;
        source.playOnAwake = false;
        source.volume = 0f;
        source.clip = clip;
        if (clip == null)
        {
            source.Stop();
            Debug.LogWarning("Son « " + cle + " » : aucun fichier audio (lance Tools/Générer les boucles ou Tools/Générer la nappe), il reste muet");
            return;
        }
        // chaque boucle part d'un endroit different : elles ne "respirent" pas toutes pareil
        source.timeSamples = Random.Range(0, Mathf.Max(1, clip.samples - 1));
        source.Play();
    }

    void Start()
    {
        if (slider != null)
        {
            slider.value = volume;
            slider.onValueChanged.AddListener(v =>
            {
                volume = v;
                PlayerPrefs.SetFloat(CleVolume, v);
            });
        }
        if (bouton != null)
        {
            if (bouton.GetComponent<ClicAuPress>() == null) bouton.gameObject.AddComponent<ClicAuPress>().logs = false;
            bouton.onClick.AddListener(Basculer);
        }
        if (picto != null) picto.actif = !muet;
    }

    public void Basculer()
    {
        muet = !muet;
        PlayerPrefs.SetInt(CleMuet, muet ? 1 : 0);
        if (picto != null) picto.actif = !muet;
        if (sonClic != null) sonClic.Play();
    }

    void Update()
    {
        bool enMarche = respiration != null && respiration.enMarche;
        int phase = respiration != null ? respiration.phase : 3;
        float duree = respiration != null ? Mathf.Max(0.01f, respiration.dureePhase) : 5f;
        float p = respiration != null ? Mathf.Clamp01(respiration.tempsPhase / duree) : 0f;

        if (enMarche && phase != dernierePhase)
        {
            if (logs)
                Debug.Log("Sons rythmés : phase " + phase + " (" + NomPhase(phase) + ") à t = " + Time.time.ToString("0.0")
                          + " s, durée " + duree.ToString("0.#") + " s");
            dernierePhase = phase;
        }
        if (!enMarche) dernierePhase = -1;

        if (clip == null) return;

        float cible;
        if (!enMarche) cible = niveauBas;
        else if (phase == 0) cible = Mathf.Lerp(niveauBas, niveauHaut, Doux(p));          // inspire : monte
        else if (phase == 1) cible = Mathf.Lerp(niveauHaut, niveauBas, Doux(p * duree));  // retiens : bas en ~1 s
        else if (phase == 2)                                                               // souffle
        {
            float sommet = niveauHaut * niveauExpiration;
            float attaque = Mathf.Clamp01(p * duree / 0.6f); // remonte en 0,6 s
            float descente = Mathf.InverseLerp(0.6f / duree, 1f, p);
            cible = attaque < 1f ? Mathf.Lerp(niveauBas, sommet, Doux(attaque)) : Mathf.Lerp(sommet, niveauBas, Doux(descente));
        }
        else cible = niveauBas;                                                             // maintiens

        float k = 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.01f, lissage));
        niveau += (cible - niveau) * k;
        gain += ((muet ? 0f : volume) - gain) * k;
        source.volume = niveau * gain;

        float ouverture = Mathf.InverseLerp(niveauBas, niveauHaut, niveau);
        filtre.cutoffFrequency = filtreFerme * Mathf.Pow(filtreOuvert / filtreFerme, ouverture);
    }

    public static string NomPhase(int phase)
    {
        switch (phase)
        {
            case 0: return "inspire";
            case 1: return "retiens";
            case 2: return "souffle";
            default: return "maintiens";
        }
    }

    static float Doux(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    void OnApplicationPause(bool pause)
    {
        if (pause) PlayerPrefs.Save();
    }
}
