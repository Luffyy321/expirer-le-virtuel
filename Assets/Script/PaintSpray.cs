using UnityEngine;
using UnityEngine.InputSystem;

// Remplace FireTrigger : meme logique de souffle, mais declenche un spray de peinture.
// La couleur de depart est bleue, puis elle ne change que quand on choisit une bombe (PaintCan).
public class PaintSpray : MonoBehaviour
{
    public ParticleSystem sprayEffect;
    public PaintSplatter splatter;       // le script place sur le meme objet que le Particle System
    public AudioSource sprayAudio;
    public BreathDetector breathDetector;

    public bool autoriserToucheDebug = true;
    public Key triggerKey = Key.Space;

    // couleur de base : bleue (le nom change expres pour ignorer les anciennes valeurs sauvegardees)
    public Color couleurDeBase = new Color(0.2f, 0.6f, 1f);

    bool souffleEnCours = false;

    void Start()
    {
        DefinirCouleur(couleurDeBase);
    }

    void Update()
    {
        bool souffleActif = (breathDetector != null && breathDetector.souffle)
                             || (autoriserToucheDebug && Keyboard.current != null && Keyboard.current[triggerKey].isPressed);

        if (souffleActif && !souffleEnCours)
        {
            souffleEnCours = true;

            sprayEffect.Play();
            if (sprayAudio != null && !sprayAudio.isPlaying)
                sprayAudio.Play();
        }

        if (!souffleActif && souffleEnCours)
        {
            souffleEnCours = false;
            sprayEffect.Stop();
            if (sprayAudio != null)
                sprayAudio.Stop();
        }
    }

    // appelee par les bombes de peinture (PaintCan)
    public void DefinirCouleur(Color c)
    {
        // couleur des particules du spray (et des systemes enfants, comme la brume)
        foreach (ParticleSystem s in sprayEffect.GetComponentsInChildren<ParticleSystem>())
        {
            var main = s.main;
            main.startColor = c;
        }

        // couleur des taches laissees sur les murs
        if (splatter != null)
            splatter.couleur = c;
    }
}