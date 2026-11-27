using UnityEngine;
using UnityEngine.UI;

// sons d'ambiance (feu...) : chacun sa carte dans l'onglet Sons (rond = coupe / remet, slider = volume)
public class MixeurAmbiance : MonoBehaviour
{
    // meme ordre dans toutes les listes ; un son absent est ignore
    public string[] noms = { "Eau", "Pluie", "Vent", "Oiseaux", "Feu" };
    public AudioClip[] sons = new AudioClip[5];
    public float[] volumesDefaut = { 0.45f, 0.25f, 0.3f, 0.35f, 0.25f };
    public Slider[] sliders = new Slider[5];
    public Button[] boutons = new Button[5];   // le rond de chaque son : coupe / remet
    public PictoRond[] pictos = new PictoRond[5];
    public AudioSource sonClic;

    AudioSource[] sources;
    float[] volumes;
    bool[] muets;

    void Start()
    {
        sources = new AudioSource[noms.Length];
        volumes = new float[noms.Length];
        muets = new bool[noms.Length];

        for (int i = 0; i < noms.Length; i++)
        {
            if (sons[i] == null) continue; // son absent : on l'ignore

            volumes[i] = PlayerPrefs.GetFloat("volume" + noms[i], volumesDefaut[i]);
            muets[i] = PlayerPrefs.GetInt("muet2" + noms[i], 1) == 1; // coupes au depart (seul le souffle joue)

            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.clip = sons[i];
            source.loop = true;
            source.spatialBlend = 0f; // son 2D, partout pareil
            source.playOnAwake = false;
            source.volume = muets[i] ? 0f : volumes[i];
            source.Play();
            sources[i] = source;

            int index = i;
            sliders[i].value = volumes[i];
            sliders[i].onValueChanged.AddListener(v => ChangerVolume(index, v));
            ClicAuPress.Ajouter(boutons[i]);
            boutons[i].onClick.AddListener(() => Basculer(index));
            pictos[i].actif = !muets[i];
        }
    }

    void ChangerVolume(int index, float volume)
    {
        volumes[index] = volume;
        sources[index].volume = muets[index] ? 0f : volume;
        PlayerPrefs.SetFloat("volume" + noms[index], volume);
    }

    // le rond du son : coupe ou remet, le volume regle est garde
    void Basculer(int index)
    {
        muets[index] = !muets[index];
        sources[index].volume = muets[index] ? 0f : volumes[index];
        PlayerPrefs.SetInt("muet2" + noms[index], muets[index] ? 1 : 0);
        sonClic.Play();
        pictos[index].actif = !muets[index];
    }

    // on sauvegarde quand on enleve le casque ou qu'on quitte
    void OnApplicationPause(bool pause)
    {
        if (pause) PlayerPrefs.Save();
    }

    void OnApplicationQuit()
    {
        PlayerPrefs.Save();
    }
}
