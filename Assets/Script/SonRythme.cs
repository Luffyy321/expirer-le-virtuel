using UnityEngine;
using UnityEngine.UI;

// une boucle sonore (nappe, bruit rose, bruit brun, vagues, vent doux) dont le volume et un passe-bas
// suivent RespirationCarree, en douceur :
//   inspire : monte, le filtre s'ouvre
//   retiens : redescend au niveau bas en ~1 s
//   souffle : remonte vite puis redescend lentement
//   maintiens : reste bas
// sa carte dans l'onglet Sons : rond = coupe / remet, slider = volume (sauvegardes)
[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(AudioLowPassFilter))]
public class SonRythme : MonoBehaviour
{
    public RespirationCarree respiration;
    public AudioClip clip;
    public string cle = "Nappe"; // nom de sauvegarde (volume / coupe)

    [Range(0f, 1f)] public float volume = 0.2f;
    public bool muet = false;
    public Slider slider;
    public Button bouton;
    public PictoRond picto;
    public AudioSource sonClic;

    [Header("Modulation selon les phases")]
    [Range(0f, 1f)] public float niveauBas = 0.25f;        // retentions et attente
    [Range(0f, 1f)] public float niveauHaut = 1f;          // en haut de l'inspiration
    [Range(0f, 1f)] public float niveauExpiration = 0.85f; // l'expiration repart un peu moins fort
    public float filtreFerme = 600f;   // Hz, au niveau bas
    public float filtreOuvert = 5000f; // Hz, au niveau haut
    public float lissage = 0.15f;      // secondes

    AudioSource source;
    AudioLowPassFilter filtre;
    float niveau;
    float gain;

    // la nappe garde ses anciennes cles de sauvegarde
    string CleVolume => cle == "Nappe" ? "volumeGuide" : "volumeBoucle" + cle;
    string CleMuet => cle == "Nappe" ? "muetGuide3" : "muetBoucle2" + cle;

    void Awake()
    {
        volume = PlayerPrefs.GetFloat(CleVolume, volume);
        muet = PlayerPrefs.GetInt(CleMuet, 1) == 1; // coupe au depart (seul le souffle joue)

        source = GetComponent<AudioSource>();
        filtre = GetComponent<AudioLowPassFilter>();
        filtre.lowpassResonanceQ = 1f;
        niveau = niveauBas;
        source.volume = 0f;
        source.clip = clip;
        // chaque boucle part d'un endroit different : elles ne respirent pas toutes pareil
        source.timeSamples = Random.Range(0, clip.samples - 1);
        source.Play();
    }

    void Start()
    {
        slider.value = volume;
        slider.onValueChanged.AddListener(v =>
        {
            volume = v;
            PlayerPrefs.SetFloat(CleVolume, v);
        });
        ClicAuPress.Ajouter(bouton);
        bouton.onClick.AddListener(Basculer);
        picto.actif = !muet;
    }

    void Basculer()
    {
        muet = !muet;
        PlayerPrefs.SetInt(CleMuet, muet ? 1 : 0);
        picto.actif = !muet;
        sonClic.Play();
    }

    void Update()
    {
        float duree = respiration.dureePhase;
        float p = Mathf.Clamp01(respiration.tempsPhase / duree);

        float cible = niveauBas; // attente et maintiens
        if (respiration.enMarche)
        {
            if (respiration.phase == 0) cible = Mathf.Lerp(niveauBas, niveauHaut, Doux(p));
            else if (respiration.phase == 1) cible = Mathf.Lerp(niveauHaut, niveauBas, Doux(p * duree));
            else if (respiration.phase == 2)
            {
                float sommet = niveauHaut * niveauExpiration;
                float attaque = p * duree / 0.6f; // remonte en 0,6 s
                cible = attaque < 1f ? Mathf.Lerp(niveauBas, sommet, Doux(attaque))
                                     : Mathf.Lerp(sommet, niveauBas, Doux(Mathf.InverseLerp(0.6f / duree, 1f, p)));
            }
        }

        float k = 1f - Mathf.Exp(-Time.deltaTime / lissage);
        niveau += (cible - niveau) * k;
        gain += ((muet ? 0f : volume) - gain) * k;
        source.volume = niveau * gain;

        // filtre en octaves entre ferme et ouvert
        float ouverture = Mathf.InverseLerp(niveauBas, niveauHaut, niveau);
        filtre.cutoffFrequency = filtreFerme * Mathf.Pow(filtreOuvert / filtreFerme, ouverture);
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
