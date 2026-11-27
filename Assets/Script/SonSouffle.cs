using UnityEngine;
using UnityEngine.UI;

// carte "Souffle" de l'onglet Sons : une inspiration au debut de "inspire", une expiration au debut de "souffle"
// (Tools/Générer les souffles, ou tes fichiers avec "inspi" / "expi" dans le nom, dans Assets/Audio/Guide)
// active par defaut ; volume et coupe sauvegardes
// sans claquement : deux sources en alternance ; un souffle qui joue encore n'est jamais coupe net,
// il s'efface en douceur (80 ms) pendant que le suivant demarre
[RequireComponent(typeof(AudioSource))]
public class SonSouffle : MonoBehaviour
{
    public RespirationCarree respiration;
    public AudioClip clipInspiration;
    public AudioClip clipExpiration;

    [Range(0f, 1f)] public float volume = 0.5f;
    public bool muet = false;
    public Slider slider;   // rempli par Tools/Créer le menu
    public Button bouton;
    public PictoRond picto;
    public AudioSource sonClic;

    const string cleVolume = "volumeSouffle3";
    const string cleMuet = "muetSouffle3";
    const float fonduSortie = 0.08f; // secondes, pour un souffle encore en cours

    AudioSource[] sources;
    float[] gains;       // 1 = joue normalement, descend vers 0 quand la source s'efface
    bool[] sEfface;
    int courante;
    float niveau;        // volume du joueur, lisse
    int dernierePhase = -1;

    void Awake()
    {
        volume = PlayerPrefs.GetFloat(cleVolume, volume);
        muet = PlayerPrefs.GetInt(cleMuet, 0) == 1; // actif par defaut
        if (respiration == null) respiration = FindAnyObjectByType<RespirationCarree>();

        AudioSource premiere = GetComponent<AudioSource>();
        sources = new[] { premiere, gameObject.AddComponent<AudioSource>() };
        foreach (AudioSource s in sources)
        {
            s.playOnAwake = false;
            s.loop = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
        }
        gains = new float[2];
        sEfface = new bool[2];
        niveau = muet ? 0f : volume;
    }

    void Start()
    {
        if (slider != null)
        {
            slider.value = volume;
            slider.onValueChanged.AddListener(v =>
            {
                volume = v;
                PlayerPrefs.SetFloat(cleVolume, v);
            });
        }
        if (bouton != null)
        {
            if (bouton.GetComponent<ClicAuPress>() == null) bouton.gameObject.AddComponent<ClicAuPress>().logs = false;
            bouton.onClick.AddListener(Basculer);
        }
        if (picto != null) picto.actif = !muet;
        if (clipInspiration == null || clipExpiration == null)
            Debug.LogWarning("Souffle : sons d'inspiration / expiration manquants (lance Tools/Générer les souffles)");
    }

    public void Basculer()
    {
        muet = !muet;
        PlayerPrefs.SetInt(cleMuet, muet ? 1 : 0);
        if (picto != null) picto.actif = !muet;
        if (sonClic != null) sonClic.Play();
    }

    void Update()
    {
        bool enMarche = respiration != null && respiration.enMarche;
        int phase = enMarche ? respiration.phase : -1;

        if (phase != dernierePhase)
        {
            dernierePhase = phase;
            AudioClip c = phase == 0 ? clipInspiration : phase == 2 ? clipExpiration : null;
            if (c != null) Jouer(c);
            else if (!enMarche) EffacerTout();
        }

        // volume du joueur (slider, coupe) lisse, et fondu de sortie des sources qui s'effacent
        niveau = Mathf.MoveTowards(niveau, muet ? 0f : volume, Time.deltaTime * 2f);
        for (int i = 0; i < 2; i++)
        {
            if (sEfface[i])
            {
                gains[i] = Mathf.MoveTowards(gains[i], 0f, Time.deltaTime / fonduSortie);
                if (gains[i] <= 0f)
                {
                    sources[i].Stop(); // deja silencieuse : aucun claquement
                    sEfface[i] = false;
                }
            }
            sources[i].volume = niveau * gains[i];
        }
    }

    void Jouer(AudioClip c)
    {
        // l'ancienne source (si elle joue encore la fin de son souffle) s'efface doucement
        if (sources[courante].isPlaying) sEfface[courante] = true;
        courante = 1 - courante;
        AudioSource s = sources[courante];
        s.Stop();
        s.clip = c;
        gains[courante] = 1f;
        sEfface[courante] = false;
        s.volume = niveau;
        s.Play();
    }

    void EffacerTout()
    {
        for (int i = 0; i < 2; i++)
            if (sources[i].isPlaying) sEfface[i] = true;
    }

    void OnApplicationPause(bool pause)
    {
        if (pause) PlayerPrefs.Save();
    }
}
