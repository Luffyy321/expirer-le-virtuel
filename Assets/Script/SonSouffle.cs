using UnityEngine;
using UnityEngine.UI;

// carte "Souffle" de l'onglet Sons : une inspiration au debut de "inspire", une expiration au debut de "souffle"
// actif par defaut ; volume et coupe sauvegardes
// sans claquement : deux sources en alternance, un souffle encore en cours s'efface en 80 ms
[RequireComponent(typeof(AudioSource))]
public class SonSouffle : MonoBehaviour
{
    public RespirationCarree respiration;
    public AudioClip clipInspiration;
    public AudioClip clipExpiration;

    [Range(0f, 1f)] public float volume = 0.5f;
    public bool muet = false;
    public Slider slider;
    public Button bouton;
    public PictoRond picto;
    public AudioSource sonClic;

    const float fonduSortie = 0.08f;

    AudioSource[] sources;
    float[] gains = new float[2]; // 1 = joue normalement, descend vers 0 quand la source s'efface
    bool[] sEfface = new bool[2];
    int courante;
    float niveau; // volume du joueur, lisse
    int dernierePhase = -1;

    void Awake()
    {
        volume = PlayerPrefs.GetFloat("volumeSouffle3", volume);
        muet = PlayerPrefs.GetInt("muetSouffle3", 0) == 1;
        sources = new[] { GetComponent<AudioSource>(), gameObject.AddComponent<AudioSource>() };
        foreach (AudioSource s in sources)
        {
            s.playOnAwake = false;
            s.spatialBlend = 0f;
        }
        niveau = muet ? 0f : volume;
    }

    void Start()
    {
        slider.value = volume;
        slider.onValueChanged.AddListener(v =>
        {
            volume = v;
            PlayerPrefs.SetFloat("volumeSouffle3", v);
        });
        ClicAuPress.Ajouter(bouton);
        bouton.onClick.AddListener(Basculer);
        picto.actif = !muet;
    }

    void Basculer()
    {
        muet = !muet;
        PlayerPrefs.SetInt("muetSouffle3", muet ? 1 : 0);
        picto.actif = !muet;
        sonClic.Play();
    }

    void Update()
    {
        int phase = respiration.enMarche ? respiration.phase : -1;
        if (phase != dernierePhase)
        {
            dernierePhase = phase;
            if (phase == 0) Jouer(clipInspiration);
            else if (phase == 2) Jouer(clipExpiration);
            else if (phase == -1) EffacerTout();
        }

        // volume du joueur lisse, et fondu des sources qui s'effacent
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
        if (sources[courante].isPlaying) sEfface[courante] = true; // l'ancien souffle s'efface doucement
        courante = 1 - courante;
        sources[courante].clip = c;
        gains[courante] = 1f;
        sEfface[courante] = false;
        sources[courante].volume = niveau;
        sources[courante].Play();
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
