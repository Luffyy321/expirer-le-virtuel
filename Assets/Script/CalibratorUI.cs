using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CalibrationUI : MonoBehaviour
{
    public Calibrator calibrator;
    public BreathDetector detector;

    // les ecrans (enfants de Screens)
    public GameObject screenIntro;
    public GameObject screenAttente;
    public GameObject screenSilence;
    public GameObject screenLecture;
    public GameObject screenSouffle;
    public GameObject screenTermine;
    public GameObject screenMenu; // menu de choix du jeu, apres le calibrage

    // en-tete
    public TMP_Text headerLabel;
    public TMP_Text headerCount;

    // textes qui changent
    public TMP_Text titreAttente;
    public TMP_Text countdownSilence;
    public TMP_Text countdownSouffle;
    public TMP_Text statusText;

    // barres des jauges (les GaugeFill)
    public Image fillSilence;
    public Image fillLecture;
    public Image fillSouffle;

    // titres des etapes, affiches aussi sur l'ecran d'attente
    public string titreSilence = "Rester silencieux";
    public string titreLecture = "Lire à voix haute";
    public string titreSouffle = "Souffler dans le micro";

    // volume qui remplit la jauge en entier, a ajuster selon le micro
    public float volumeMax = 0.05f;

    public Color couleurAccent = new Color(0.949f, 0.694f, 0.204f);
    public Color couleurGris = new Color(0.655f, 0.639f, 0.604f);

    // nom de la scene a charger avec "Lancer l'experience" (plus utilise si on passe par le menu)
    public string sceneExperience;

    // mis a vrai par RetourMenu quand on revient d'un jeu :
    // on ouvre directement le menu, sans refaire le calibrage
    public static bool retourDepuisUnJeu = false;

    bool menuOuvert = false;
    bool premiereFrame = true;

    void Update()
    {
        // premiere frame : le Calibrator a fini son Start (qui remet la phase sur Intro)
        if (premiereFrame)
        {
            premiereFrame = false;

            if (retourDepuisUnJeu)
            {
                retourDepuisUnJeu = false;

                if (detector.calibrationTerminee)
                {
                    calibrator.phaseActuelle = Calibrator.Phase.Termine;
                    menuOuvert = true;
                }
            }
        }

        Calibrator.Phase phase = calibrator.phaseActuelle;

        if (phase == Calibrator.Phase.Intro)
        {
            AfficherEcran(screenIntro);
            headerLabel.text = "INTRODUCTION";
            headerCount.text = "";
            return;
        }

        headerLabel.text = "CALIBRAGE MICRO";

        if (phase == Calibrator.Phase.Termine)
        {
            // menu de choix du jeu
            if (menuOuvert)
            {
                AfficherEcran(screenMenu);
                headerLabel.text = "MENU";
                headerCount.text = "";
                return;
            }

            AfficherEcran(screenTermine);
            headerCount.text = "OK";

            if (detector.souffle)
            {
                statusText.text = "SOUFFLE DÉTECTÉ";
                statusText.color = couleurAccent;
            }
            else
            {
                statusText.text = "EN ATTENTE";
                statusText.color = couleurGris;
            }
            return;
        }

        // numero et titre de l'etape en cours
        string titre = titreSilence;
        if (phase == Calibrator.Phase.Silence)
        {
            headerCount.text = "1 / 3";
            titre = titreSilence;
        }
        else if (phase == Calibrator.Phase.Voix)
        {
            headerCount.text = "2 / 3";
            titre = titreLecture;
        }
        else if (phase == Calibrator.Phase.Souffle)
        {
            headerCount.text = "3 / 3";
            titre = titreSouffle;
        }

        // avant le clic sur "Je suis pret"
        if (calibrator.enPause)
        {
            AfficherEcran(screenAttente);
            titreAttente.text = titre;
            return;
        }

        // pendant la mesure
        float niveau = Mathf.Clamp01(detector.volumeLisse / volumeMax);
        int restant = Mathf.Max(1, Mathf.CeilToInt(calibrator.dureePhase - calibrator.tempsPhase));
        string countdown = restant.ToString("00") + "<size=20><color=#A7A39A> s</color></size>";

        if (phase == Calibrator.Phase.Silence)
        {
            AfficherEcran(screenSilence);
            countdownSilence.text = countdown;
            fillSilence.fillAmount = niveau;
        }
        else if (phase == Calibrator.Phase.Voix)
        {
            AfficherEcran(screenLecture);
            fillLecture.fillAmount = niveau;
        }
        else if (phase == Calibrator.Phase.Souffle)
        {
            AfficherEcran(screenSouffle);
            countdownSouffle.text = countdown;
            fillSouffle.fillAmount = niveau;
        }
    }

    // affiche seulement l'ecran demande
    // SetActive ne fait rien si l'etat ne change pas, donc on ne desactive pas l'ecran affiche a chaque frame
    void AfficherEcran(GameObject ecran)
    {
        screenIntro.SetActive(ecran == screenIntro);
        screenAttente.SetActive(ecran == screenAttente);
        screenSilence.SetActive(ecran == screenSilence);
        screenLecture.SetActive(ecran == screenLecture);
        screenSouffle.SetActive(ecran == screenSouffle);
        screenTermine.SetActive(ecran == screenTermine);

        if (screenMenu != null)
            screenMenu.SetActive(ecran == screenMenu);
    }

    // a relier aux boutons dans l'inspector (On Click)

    public void Commencer()
    {
        menuOuvert = false;
        calibrator.LancerCalibrage();
    }

    public void Pret()
    {
        calibrator.Pret();
    }

    public void Recalibrer()
    {
        menuOuvert = false;
        calibrator.LancerCalibrage();
    }

    // bouton "Lancer l'experience" de l'ecran de fin : ouvre le menu
    public void OuvrirMenu()
    {
        menuOuvert = true;
    }

    // bouton "Retour" du menu : revient a l'ecran de fin du calibrage
    public void FermerMenu()
    {
        menuOuvert = false;
    }

    // boutons du menu : ecris le nom de la scene dans le champ de l'argument, a cote de la fonction
    public void ChargerScene(string nomScene)
    {
        if (string.IsNullOrEmpty(nomScene) || !Application.CanStreamedLevelBeLoaded(nomScene))
        {
            Debug.LogWarning("CalibrationUI : la scene '" + nomScene + "' est introuvable. "
                + "Verifie son nom et qu'elle est bien dans les Build Settings.");
            return;
        }

        SceneManager.LoadScene(nomScene);
    }

    public void LancerExperience()
    {
        SceneManager.LoadScene(sceneExperience);
    }
}