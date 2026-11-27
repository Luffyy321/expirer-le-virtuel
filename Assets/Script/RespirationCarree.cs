using UnityEngine;
using UnityEngine.InputSystem;

public class RespirationCarree : MonoBehaviour
{
    public CerclePierres pierres;
    public BreathDetector detector;
    public bool toucheDebug = true; // Espace = souffle

    public float dureePhase = 5f; // duree de chaque phase, et aussi de la descente complete en soufflant

    // 0 = inspire, 1 = retiens, 2 = souffle, 3 = maintiens
    public int phase = 0;
    public float tempsPhase = 0f;
    public bool enMarche = true;

    // pendant la phase souffle, on ignore les coupures plus courtes que ca
    public float toleranceCoupure = 0.5f;

    // flash a chaque changement de phase, plus fort au debut du souffle
    public float intensiteFlash = 2f;
    public float intensiteFlashSouffle = 5f;

    public Color couleurMaintien = Color.white;
    public Color couleurAction = new Color(0.2f, 0.6f, 1f);

    float tempsSansSouffle = 999f; // depuis combien de temps on ne souffle plus
    float departInspire = 0f;      // progression des cristaux au debut de l'inspire

    void Update()
    {
        if (!enMarche) return;

        bool souffleActif = SouffleActif();

        if (souffleActif)
            tempsSansSouffle = 0f;
        else
            tempsSansSouffle += Time.deltaTime;

        // le rythme ne depend jamais du souffle
        tempsPhase += Time.deltaTime;
        if (tempsPhase >= dureePhase)
        {
            tempsPhase = 0f;
            phase = (phase + 1) % 4;

            if (phase == 0)
                departInspire = pierres.progression;

            if (phase == 2)
                pierres.Flash(intensiteFlashSouffle);
            else
                pierres.Flash(intensiteFlash);
        }

        float p = tempsPhase / dureePhase;

        // position : inspire monte depuis la position actuelle, souffle descend seulement si on souffle
        if (phase == 0)
        {
            pierres.progression = Mathf.Lerp(departInspire, 1f, p);
        }
        else if (phase == 2 && tempsSansSouffle < toleranceCoupure)
        {
            pierres.progression -= Time.deltaTime / dureePhase;
            if (pierres.progression < 0f) pierres.progression = 0f;
        }

        // couleur : avance toujours en temps reel
        if (phase == 0 || phase == 2)
            pierres.couleur = Color.Lerp(couleurAction, couleurMaintien, p);
        else
            pierres.couleur = Color.Lerp(couleurMaintien, couleurAction, p);

        // retour du souffle
        if (phase == 2)
        {
            pierres.vibrer = false;
            pierres.briller = souffleActif;
        }
        else
        {
            pierres.vibrer = souffleActif;
            pierres.briller = false;
        }
    }

    bool SouffleActif()
    {
        if (detector != null && detector.souffle) return true;
        return toucheDebug && Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
    }
}
