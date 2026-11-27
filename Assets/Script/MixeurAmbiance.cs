using UnityEngine;
using UnityEngine.UI;

public class MixeurAmbiance : MonoBehaviour
{
    // meme ordre dans toutes les listes, rempli par Tools/Créer le menu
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
            muets[i] = PlayerPrefs.GetInt("muet2" + noms[i], 1) == 1; // coupes par defaut (seul le Souffle joue au depart)

            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.clip = sons[i];
            source.loop = true;
            source.spatialBlend = 0f; // son 2D, partout pareil
            source.playOnAwake = false;
            source.volume = muets[i] ? 0f : volumes[i];
            source.Play();
            sources[i] = source;

            int index = i;
            Slider slider = i < sliders.Length ? sliders[i] : null;
            if (slider != null)
            {
                slider.value = volumes[i];
                slider.onValueChanged.AddListener(v => ChangerVolume(index, v));
            }

            Button bouton = boutons != null && i < boutons.Length ? boutons[i] : null;
            if (bouton != null)
            {
                if (bouton.GetComponent<ClicAuPress>() == null) bouton.gameObject.AddComponent<ClicAuPress>().logs = false;
                bouton.onClick.AddListener(() => Basculer(index));
            }
            MettreAJourPicto(i);
        }
    }

    public void ChangerVolume(int index, float volume)
    {
        if (sources[index] == null) return;

        volumes[index] = volume;
        sources[index].volume = muets[index] ? 0f : volume;
        PlayerPrefs.SetFloat("volume" + noms[index], volume);
    }

    // le rond du son : coupe ou remet, le volume regle est garde
    public void Basculer(int index)
    {
        if (sources == null || sources[index] == null) return;

        muets[index] = !muets[index];
        sources[index].volume = muets[index] ? 0f : volumes[index];
        PlayerPrefs.SetInt("muet2" + noms[index], muets[index] ? 1 : 0);
        if (sonClic != null) sonClic.Play();
        MettreAJourPicto(index);
    }

    public bool EstActif(int index)
    {
        return sources != null && sources[index] != null && !muets[index];
    }

    void MettreAJourPicto(int index)
    {
        PictoRond p = pictos != null && index < pictos.Length ? pictos[index] : null;
        if (p != null) p.actif = !muets[index];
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
