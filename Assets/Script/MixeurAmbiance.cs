using UnityEngine;
using UnityEngine.UI;

// ambiances de l'onglet Sons (mer, pluie, nature, oiseaux, vent, feu, bouilloire, vinyle) : boucles continues,
// elles ne suivent pas les phases ; chacune sa carte (rond = coupe / remet, curseur = volume, sauvegardes)
// au depart toutes sont coupees, sauf l'ambiance d'office du decor affiche (Nature dans la plaine, Vent dans la foret) ;
// tant qu'on n'a pas touche a une ambiance, elle suit le decor ; des qu'on clique dessus, notre choix est garde
public class MixeurAmbiance : MonoBehaviour
{
    // meme ordre dans toutes les listes
    public string[] noms;
    public AudioClip[] sons;
    public float[] volumesDefaut; // position du curseur au depart
    public Slider[] sliders;
    public Button[] boutons;      // le rond de chaque son : coupe / remet
    public PictoRond[] pictos;
    public AudioSource sonClic;

    public ChoixDecor decors;
    public int[] ambianceParDecor; // pour chaque decor, l'ambiance jouee d'office (indice dans noms)

    AudioSource[] sources;
    float[] volumes;
    bool[] muets;
    int decorActuel = -1;

    // nouvelles cles : les nouvelles ambiances partent bien coupees
    string CleVolume(int i) => "ambVolume" + noms[i];
    string CleMuet(int i) => "ambMuet" + noms[i];

    void Start()
    {
        sources = new AudioSource[noms.Length];
        volumes = new float[noms.Length];
        muets = new bool[noms.Length];

        for (int i = 0; i < noms.Length; i++)
        {
            volumes[i] = PlayerPrefs.GetFloat(CleVolume(i), volumesDefaut[i]);

            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.clip = sons[i];
            source.loop = true;
            source.spatialBlend = 0f; // son 2D, partout pareil
            source.playOnAwake = false;
            sources[i] = source;

            int index = i;
            sliders[i].value = volumes[i];
            sliders[i].onValueChanged.AddListener(v => ChangerVolume(index, v));
            ClicAuPress.Ajouter(boutons[i]);
            boutons[i].onClick.AddListener(() => Basculer(index));
        }
        SuivreDecor();
    }

    void Update()
    {
        if (decors.choix != decorActuel) SuivreDecor();
    }

    // chaque ambiance jamais touchee : jouee si c'est celle du decor, coupee sinon
    void SuivreDecor()
    {
        decorActuel = decors.choix;
        int dOffice = ambianceParDecor[decorActuel];
        for (int i = 0; i < noms.Length; i++)
            Regler(i, PlayerPrefs.HasKey(CleMuet(i)) ? PlayerPrefs.GetInt(CleMuet(i)) == 1 : i != dOffice);
    }

    void ChangerVolume(int index, float volume)
    {
        volumes[index] = volume;
        sources[index].volume = volume;
        PlayerPrefs.SetFloat(CleVolume(index), volume);
    }

    // le rond du son : coupe ou remet, le volume regle est garde, le choix ne suit plus le decor
    void Basculer(int index)
    {
        Regler(index, !muets[index]);
        PlayerPrefs.SetInt(CleMuet(index), muets[index] ? 1 : 0);
        sonClic.Play();
    }

    // un son coupe est mis en pause : rien a decoder pour rien (leger pour le casque)
    void Regler(int index, bool muet)
    {
        muets[index] = muet;
        AudioSource s = sources[index];
        s.volume = volumes[index];
        if (muet) s.Pause();
        else
        {
            s.UnPause();                   // reprend la ou il en etait
            if (!s.isPlaying) s.Play();    // jamais lance
        }
        pictos[index].actif = !muet;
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
