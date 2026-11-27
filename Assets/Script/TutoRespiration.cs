using UnityEngine;

// tuto en trois temps :
//   1. introduction : une phrase a la fois, en fondu (le rythme est a l'arret)
//   2. le rythme demarre : le mot de chaque phase ("Inspirez", "Retenez", "Soufflez", "Maintenez") pendant 2 cycles
//   3. plus aucun texte
public class TutoRespiration : MonoBehaviour
{
    public RespirationCarree respiration;
    public TexteTuto affichage; // fondu + petite montee du texte

    public float delaiDebut = 3f;  // calme avant la premiere phrase
    public float dureePhrase = 6f; // chaque phrase de l'introduction reste a l'ecran (fondus compris)
    public int cyclesGuides = 2;   // nombre de cycles complets avec les mots de phase

    public string[] phrasesIntro =
    {
        "Ralentir sa respiration aide le corps à réduire son rythme cardiaque et son niveau de stress.",
        "La respiration carrée se fait en quatre temps.",
        "Suivez le rythme pour guider votre respiration."
    };
    public string[] motsPhases = { "Inspirez", "Retenez", "Soufflez", "Maintenez" };

    // 0 = attente, 1 = introduction, 2 = mots de phase, 3 = fini
    int etape = 0;
    float chrono = 0f;
    int phrase = -1;
    int dernierePhase = -1;
    int cycles = 0;

    void Start()
    {
        respiration.enMarche = false;
        respiration.phase = 0;
        respiration.tempsPhase = 0f;
    }

    void Update()
    {
        chrono += Time.deltaTime;

        if (etape == 0)
        {
            if (chrono >= delaiDebut)
            {
                etape = 1;
                ProchainePhrase();
            }
        }
        else if (etape == 1)
        {
            if (chrono >= dureePhrase) ProchainePhrase();
        }
        else if (etape == 2)
        {
            int p = respiration.phase;
            if (p == dernierePhase) return;

            // retour a "inspire" apres "maintiens" : un cycle complet de plus
            if (p == 0 && dernierePhase == 3)
            {
                cycles++;
                if (cycles >= cyclesGuides)
                {
                    affichage.Effacer();
                    etape = 3;
                    return;
                }
            }
            dernierePhase = p;
            affichage.Afficher(motsPhases[p]);
        }
    }

    void ProchainePhrase()
    {
        chrono = 0f;
        phrase++;
        if (phrase < phrasesIntro.Length)
        {
            affichage.Afficher(phrasesIntro[phrase]);
            return;
        }

        // fin de l'introduction : le rythme demarre, les mots de phase prennent le relais
        respiration.phase = 0;
        respiration.tempsPhase = 0f;
        respiration.enMarche = true;
        etape = 2;
    }
}
