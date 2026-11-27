using TMPro;
using UnityEngine;

// tuto en trois temps :
//   1. introduction : une phrase a la fois, en fondu (le rythme est a l'arret)
//   2. le rythme demarre : le mot de chaque phase ("Inspire", "Retiens", "Souffle", "Maintiens") pendant 2 cycles
//   3. plus aucun texte
public class TutoRespiration : MonoBehaviour
{
    public RespirationCarree respiration;
    public TMP_Text texte;
    public TexteTuto affichage;  // fondu + montee (Tools/Finition du tuto), sinon le texte change d'un coup
    public CerclePierres cercle; // pour {objets} si on en remet dans une phrase ("les cristaux", "les orbes"...)

    public float delaiDebut = 3f;    // calme avant la premiere phrase
    public float dureePhrase = 6f;   // chaque phrase de l'introduction reste a l'ecran (fondus compris)
    public int cyclesGuides = 2;     // nombre de cycles complets avec les mots de phase

    public string[] phrasesIntro =
    {
        "Ralentir sa respiration aide le corps à réduire son rythme cardiaque et son niveau de stress.",
        "La respiration carrée se fait en quatre temps.",
        "Suivez le rythme pour guider votre respiration."
    };

    // {objets}, {Objets} et {suspendus} sont remplaces si on les utilise (accordes a l'objet choisi)
    public string[] motsPhases = { "Inspirez", "Retenez", "Soufflez", "Maintenez" };

    public int versionTextes = 0; // Tools/Créer le menu remet les textes une seule fois
    const int version = 3; // 2 : nouvelle premiere phrase ; 3 : vouvoiement, phrases plus longues a l'ecran

    // 0 = attente, 1 = introduction, 2 = mots de phase, 3 = fini
    int etape = 0;
    float chrono = 0f;
    int phrase = -1;
    int dernierePhase = -1;
    int cycles = 0;

    // vrai tant que le tuto n'est pas fini
    public bool EnCours => etape < 3;

    // remplace les anciennes phrases du tuto (une seule fois)
    public bool MettreAJourTextes()
    {
        if (versionTextes >= version) return false;
        phrasesIntro = new[]
        {
            "Ralentir sa respiration aide le corps à réduire son rythme cardiaque et son niveau de stress.",
            "La respiration carrée se fait en quatre temps.",
            "Suivez le rythme pour guider votre respiration."
        };
        motsPhases = new[] { "Inspirez", "Retenez", "Soufflez", "Maintenez" };
        delaiDebut = 3f;
        dureePhrase = 6f;
        versionTextes = version;
        return true;
    }

    void Awake()
    {
        MettreAJourTextes();
    }

    void Start()
    {
        respiration.enMarche = false;
        respiration.phase = 0;
        respiration.tempsPhase = 0f;
        if (affichage == null) texte.text = "";
    }

    void Update()
    {
        chrono += Time.deltaTime;

        if (etape == 0)
        {
            if (chrono >= delaiDebut)
            {
                chrono = 0f;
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
                    Montrer("");
                    etape = 3;
                    return;
                }
            }
            dernierePhase = p;
            if (p < motsPhases.Length) Montrer(motsPhases[p]);
        }
    }

    void ProchainePhrase()
    {
        chrono = 0f;
        phrase++;
        if (phrase < phrasesIntro.Length)
        {
            Montrer(phrasesIntro[phrase]);
            return;
        }

        // fin de l'introduction : le rythme demarre, les mots de phase prennent le relais
        respiration.phase = 0;
        respiration.tempsPhase = 0f;
        respiration.enMarche = true;
        dernierePhase = -1;
        cycles = 0;
        etape = 2;
    }

    void Montrer(string texteAAfficher)
    {
        texteAAfficher = Remplacer(texteAAfficher);

        if (affichage == null)
        {
            texte.text = texteAAfficher;
            return;
        }

        if (texteAAfficher == "") affichage.Effacer();
        else affichage.Afficher(texteAAfficher);
    }

    string Remplacer(string s)
    {
        if (!s.Contains("{")) return s;
        string nom = cercle != null ? cercle.NomObjet() : "les pierres";
        string majuscule = nom.Length > 0 ? char.ToUpper(nom[0]) + nom.Substring(1) : nom;
        bool feminin = cercle != null ? cercle.Feminin() : true;
        return s.Replace("{Objets}", majuscule).Replace("{objets}", nom)
                .Replace("{suspendus}", feminin ? "suspendues" : "suspendus");
    }
}
