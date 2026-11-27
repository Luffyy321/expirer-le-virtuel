using UnityEngine;

// tous les reglages d'ambiance d'un decor : ciel, lumiere, brouillard, post-process
// cree par Tools/Créer l'ambiance des décors, a regler dans l'Inspector
// en Play, les changements se voient tout de suite (AmbianceDecor les relit a chaque frame dans l'editeur)
[CreateAssetMenu(fileName = "Preset Ambiance", menuName = "Ambiance/Preset de décor")]
public class PresetAmbiance : ScriptableObject
{
    [Header("Ciel (dégradé)")]
    public Color couleurZenith = new Color(0.36f, 0.47f, 0.72f);
    public Color couleurHorizon = new Color(1f, 0.72f, 0.55f);
    public Color couleurBas = new Color(0.42f, 0.36f, 0.40f);
    [Range(0.1f, 4f)] public float etalementZenith = 0.55f; // petit = le zenith descend plus bas
    [Range(0.1f, 4f)] public float etalementBas = 0.4f;
    [Range(0f, 3f)] public float expositionCiel = 1f;

    [Header("Soleil (Directional Light)")]
    [Range(-10f, 90f)] public float hauteurSoleil = 12f;    // en degres au dessus de l'horizon, bas = rasant
    [Range(0f, 360f)] public float orientationSoleil = 230f; // en degres autour du joueur
    public bool soleilDevant = false;                 // place le soleil dans le champ de vision de depart (orientation ignoree)
    [Range(-90f, 90f)] public float decalageSoleil = 15f; // en degres a droite du regard de depart
    public Color couleurLumiere = new Color(1f, 0.78f, 0.58f);
    [Range(0f, 3f)] public float intensiteLumiere = 0.9f;

    [Header("Halo du soleil dans le ciel")]
    public Color couleurHalo = new Color(1f, 0.75f, 0.5f);
    [Range(1f, 64f)] public float finesseHalo = 8f; // grand = petit halo
    [Range(0f, 2f)] public float intensiteHalo = 0.6f;
    [Range(0f, 4f)] public float intensiteDisque = 1.5f; // 0 = pas de soleil / lune visible (le halo reste)

    [Header("Astre : soleil ou lune")]
    public bool lune = false;                       // la foret de nuit : une lune en croissant
    public Color couleurAstre = new Color(1f, 0.95f, 0.85f);
    [Range(0.5f, 15f)] public float tailleAstre = 4f; // en degres
    [Range(0f, 1f)] public float croissant = 0.6f;    // 0 = pleine lune, 1 = fin croissant

    [Header("Nuages stylisés")]
    [Range(0f, 1f)] public float opaciteNuages = 0.9f; // 0 = aucun nuage
    [Range(0f, 1f)] public float couvertureNuages = 0.3f;
    [Range(0.2f, 4f)] public float tailleNuages = 1f;
    [Range(0.002f, 0.3f)] public float douceurNuages = 0.02f; // petit = bord net
    public Color couleurNuages = new Color(1f, 0.96f, 0.92f);
    public Color couleurOmbreNuages = new Color(0.86f, 0.78f, 0.82f);
    [Range(0f, 0.05f)] public float vitesseNuages = 0.004f;
    [Range(0f, 360f)] public float directionNuages = 30f;

    [Header("Étoiles")]
    [Range(0f, 1f)] public float densiteEtoiles = 0f;
    [Range(0f, 3f)] public float intensiteEtoiles = 1f;
    [Range(0f, 1f)] public float scintillement = 0.4f;
    [Range(0f, 120f)] public float periodeFilantes = 0f; // une etoile filante toutes les ~ secondes, 0 = aucune
    [Range(0f, 1f)] public float voieLactee = 0f;

    [Header("Aurore et nébuleuse (boutons de l'onglet Effets, Forêt)")]
    [Range(0f, 1f)] public float aurore = 0f;
    public Color couleurAurore1 = new Color(0.25f, 1f, 0.6f);  // bas des rubans
    public Color couleurAurore2 = new Color(0.6f, 0.35f, 1f);  // haut des rubans
    [Range(0f, 1f)] public float nebuleuse = 0f;
    public Color couleurNebuleuse1 = new Color(0.30f, 0.45f, 1f);
    public Color couleurNebuleuse2 = new Color(1f, 0.40f, 0.75f);

    [Header("Le ciel respire")]
    [Range(0f, 1f)] public float respirationCiel = 0.3f; // etoiles / aurore +30 % a l'inspiration, lumiere du ciel ~ +8 %

    [Header("Ciel de jour (boutons de l'onglet Effets, plaine)")]
    [Range(0f, 1f)] public float nacres = 0f;        // nuages nacres : voiles fins irises qui ondulent
    [Range(0f, 1f)] public float parhelies = 0f;     // halo de 22 degres autour du soleil + deux faux soleils
    [UnityEngine.Serialization.FormerlySerializedAs("ceintureVenus")]
    [Range(0f, 1f)] public float cielRose = 0f;      // ciel rose : large bande rose et violette au-dessus de l'horizon, devant le joueur

    [Header("Lumière ambiante (dégradé)")]
    public Color ambianteCiel = new Color(0.45f, 0.50f, 0.65f);
    public Color ambianteHorizon = new Color(0.62f, 0.52f, 0.48f);
    public Color ambianteSol = new Color(0.25f, 0.22f, 0.20f);
    [Range(0f, 3f)] public float intensiteAmbiante = 1f;
    [Range(0f, 1f)] public float intensiteReflets = 0.5f;

    [Header("Brouillard (linéaire)")]
    public bool brouillard = true;
    public bool brouillardCouleurHorizon = true; // sinon prend couleurBrouillard
    public Color couleurBrouillard = new Color(0.9f, 0.7f, 0.6f);
    public float debutBrouillard = 6f; // en metres
    public float finBrouillard = 45f;

    [Header("Post-process : Bloom")]
    [Range(0f, 3f)] public float bloomIntensite = 0.5f;
    [Range(0f, 1.5f)] public float bloomSeuil = 0.8f; // sans HDR, rester sous 1
    [Range(0f, 1f)] public float bloomDiffusion = 0.7f;
    public Color bloomTeinte = new Color(1f, 0.9f, 0.8f);

    [Header("Post-process : couleurs (Tonemapping ACES)")]
    [Range(-2f, 2f)] public float expositionPost = 0.2f; // ACES assombrit un peu, on compense
    [Range(-100f, 100f)] public float contraste = 5f;
    [Range(-100f, 100f)] public float saturation = 5f;
    public Color filtreCouleur = new Color(1f, 0.97f, 0.94f);

    [Header("Post-process : Vignette")]
    [Range(0f, 1f)] public float vignetteIntensite = 0.25f;
    [Range(0.01f, 1f)] public float vignetteDouceur = 0.4f;
    public Color vignetteCouleur = new Color(0.08f, 0.05f, 0.06f);

    [Header("Interface")]
    public Color accentUI = new Color(1f, 0.78f, 0.6f); // anneau du bouton, choix actuel, sliders, titres

    [Header("Repères au sol (disque + lumière)")]
    [Range(0f, 8f)] public float intensiteLumiereSol = 1f; // multiplie le disque et la Point Light (plus fort de jour)
    [Range(0.5f, 3f)] public float porteeLumiereSol = 1f;  // multiplie la portee de la lumiere
    [Range(0f, 1f)] public float opaciteDisque = 0f;       // 0 = additif, plus = couvre davantage le sol (de jour)
    public int versionReglagesSol = 0;                     // pour Tools/Créer le menu

    [Header("Vie du décor")]
    [Range(0f, 1f)] public float respirationChampignons = 0f; // champignons lumineux : plus forts a l'inspiration
    public bool petales = false;                              // petales / feuilles qui tombent doucement
    [Range(0, 40)] public int nombrePetales = 14;
    public Color couleurPetales = new Color(1f, 0.82f, 0.86f);
    public bool sonsPonctuels = true;                         // sons rares, spatialises, autour du joueur
    public bool oiseaux = true;
    public bool grenouilles = false;
    public bool criquets = false;
    public float intervalleMin = 12f;                         // secondes entre deux sons
    public float intervalleMax = 30f;
    [Range(0f, 1f)] public float volumePonctuels = 0.25f;
    public int versionCiel = 0;                               // pour Tools/Créer le menu

    public Color CouleurBrouillard()
    {
        return brouillardCouleurHorizon ? couleurHorizon : couleurBrouillard;
    }

    // melange a -> b (t de 0 a 1) dans "resultat", pour les transitions douces entre decors
    public static void Melanger(PresetAmbiance a, PresetAmbiance b, float t, PresetAmbiance resultat)
    {
        resultat.couleurZenith = Color.Lerp(a.couleurZenith, b.couleurZenith, t);
        resultat.couleurHorizon = Color.Lerp(a.couleurHorizon, b.couleurHorizon, t);
        resultat.couleurBas = Color.Lerp(a.couleurBas, b.couleurBas, t);
        resultat.etalementZenith = Mathf.Lerp(a.etalementZenith, b.etalementZenith, t);
        resultat.etalementBas = Mathf.Lerp(a.etalementBas, b.etalementBas, t);
        resultat.expositionCiel = Mathf.Lerp(a.expositionCiel, b.expositionCiel, t);

        resultat.hauteurSoleil = Mathf.Lerp(a.hauteurSoleil, b.hauteurSoleil, t);
        resultat.orientationSoleil = Mathf.LerpAngle(a.orientationSoleil, b.orientationSoleil, t);
        resultat.soleilDevant = t < 0.5f ? a.soleilDevant : b.soleilDevant;
        resultat.decalageSoleil = Mathf.Lerp(a.decalageSoleil, b.decalageSoleil, t);
        resultat.couleurLumiere = Color.Lerp(a.couleurLumiere, b.couleurLumiere, t);
        resultat.intensiteLumiere = Mathf.Lerp(a.intensiteLumiere, b.intensiteLumiere, t);

        resultat.couleurHalo = Color.Lerp(a.couleurHalo, b.couleurHalo, t);
        resultat.finesseHalo = Mathf.Lerp(a.finesseHalo, b.finesseHalo, t);
        resultat.intensiteHalo = Mathf.Lerp(a.intensiteHalo, b.intensiteHalo, t);
        resultat.intensiteDisque = Mathf.Lerp(a.intensiteDisque, b.intensiteDisque, t);

        resultat.ambianteCiel = Color.Lerp(a.ambianteCiel, b.ambianteCiel, t);
        resultat.ambianteHorizon = Color.Lerp(a.ambianteHorizon, b.ambianteHorizon, t);
        resultat.ambianteSol = Color.Lerp(a.ambianteSol, b.ambianteSol, t);
        resultat.intensiteAmbiante = Mathf.Lerp(a.intensiteAmbiante, b.intensiteAmbiante, t);
        resultat.intensiteReflets = Mathf.Lerp(a.intensiteReflets, b.intensiteReflets, t);

        resultat.brouillard = a.brouillard || b.brouillard;
        resultat.brouillardCouleurHorizon = false; // la couleur melangee est deja calculee
        resultat.couleurBrouillard = Color.Lerp(a.brouillard ? a.CouleurBrouillard() : b.CouleurBrouillard(),
                                                b.brouillard ? b.CouleurBrouillard() : a.CouleurBrouillard(), t);
        // un decor sans brouillard = brouillard repousse tres loin
        resultat.debutBrouillard = Mathf.Lerp(a.brouillard ? a.debutBrouillard : 500f, b.brouillard ? b.debutBrouillard : 500f, t);
        resultat.finBrouillard = Mathf.Lerp(a.brouillard ? a.finBrouillard : 1000f, b.brouillard ? b.finBrouillard : 1000f, t);

        resultat.bloomIntensite = Mathf.Lerp(a.bloomIntensite, b.bloomIntensite, t);
        resultat.bloomSeuil = Mathf.Lerp(a.bloomSeuil, b.bloomSeuil, t);
        resultat.bloomDiffusion = Mathf.Lerp(a.bloomDiffusion, b.bloomDiffusion, t);
        resultat.bloomTeinte = Color.Lerp(a.bloomTeinte, b.bloomTeinte, t);

        resultat.expositionPost = Mathf.Lerp(a.expositionPost, b.expositionPost, t);
        resultat.contraste = Mathf.Lerp(a.contraste, b.contraste, t);
        resultat.saturation = Mathf.Lerp(a.saturation, b.saturation, t);
        resultat.filtreCouleur = Color.Lerp(a.filtreCouleur, b.filtreCouleur, t);

        resultat.vignetteIntensite = Mathf.Lerp(a.vignetteIntensite, b.vignetteIntensite, t);
        resultat.vignetteDouceur = Mathf.Lerp(a.vignetteDouceur, b.vignetteDouceur, t);
        resultat.vignetteCouleur = Color.Lerp(a.vignetteCouleur, b.vignetteCouleur, t);

        resultat.accentUI = Color.Lerp(a.accentUI, b.accentUI, t);
        resultat.intensiteLumiereSol = Mathf.Lerp(a.intensiteLumiereSol, b.intensiteLumiereSol, t);
        resultat.porteeLumiereSol = Mathf.Lerp(a.porteeLumiereSol, b.porteeLumiereSol, t);
        resultat.opaciteDisque = Mathf.Lerp(a.opaciteDisque, b.opaciteDisque, t);

        // astre, nuages, etoiles
        resultat.lune = t < 0.5f ? a.lune : b.lune;
        resultat.couleurAstre = Color.Lerp(a.couleurAstre, b.couleurAstre, t);
        resultat.tailleAstre = Mathf.Lerp(a.tailleAstre, b.tailleAstre, t);
        resultat.croissant = Mathf.Lerp(a.croissant, b.croissant, t);
        resultat.opaciteNuages = Mathf.Lerp(a.opaciteNuages, b.opaciteNuages, t);
        resultat.couvertureNuages = Mathf.Lerp(a.couvertureNuages, b.couvertureNuages, t);
        resultat.tailleNuages = Mathf.Lerp(a.tailleNuages, b.tailleNuages, t);
        resultat.douceurNuages = Mathf.Lerp(a.douceurNuages, b.douceurNuages, t);
        resultat.couleurNuages = Color.Lerp(a.couleurNuages, b.couleurNuages, t);
        resultat.couleurOmbreNuages = Color.Lerp(a.couleurOmbreNuages, b.couleurOmbreNuages, t);
        resultat.vitesseNuages = Mathf.Lerp(a.vitesseNuages, b.vitesseNuages, t);
        resultat.directionNuages = Mathf.LerpAngle(a.directionNuages, b.directionNuages, t);
        resultat.densiteEtoiles = Mathf.Lerp(a.densiteEtoiles, b.densiteEtoiles, t);
        resultat.intensiteEtoiles = Mathf.Lerp(a.intensiteEtoiles, b.intensiteEtoiles, t);
        resultat.scintillement = Mathf.Lerp(a.scintillement, b.scintillement, t);
        resultat.periodeFilantes = t < 0.5f ? a.periodeFilantes : b.periodeFilantes;

        // vie du decor : les reglages "oui / non" basculent a mi-fondu
        resultat.respirationChampignons = Mathf.Lerp(a.respirationChampignons, b.respirationChampignons, t);
        resultat.petales = t < 0.5f ? a.petales : b.petales;
        resultat.nombrePetales = t < 0.5f ? a.nombrePetales : b.nombrePetales;
        resultat.couleurPetales = Color.Lerp(a.couleurPetales, b.couleurPetales, t);
        resultat.voieLactee = Mathf.Lerp(a.voieLactee, b.voieLactee, t);
        resultat.aurore = Mathf.Lerp(a.aurore, b.aurore, t);
        resultat.couleurAurore1 = Color.Lerp(a.couleurAurore1, b.couleurAurore1, t);
        resultat.couleurAurore2 = Color.Lerp(a.couleurAurore2, b.couleurAurore2, t);
        resultat.nebuleuse = Mathf.Lerp(a.nebuleuse, b.nebuleuse, t);
        resultat.couleurNebuleuse1 = Color.Lerp(a.couleurNebuleuse1, b.couleurNebuleuse1, t);
        resultat.couleurNebuleuse2 = Color.Lerp(a.couleurNebuleuse2, b.couleurNebuleuse2, t);
        resultat.respirationCiel = Mathf.Lerp(a.respirationCiel, b.respirationCiel, t);
        resultat.nacres = Mathf.Lerp(a.nacres, b.nacres, t);
        resultat.parhelies = Mathf.Lerp(a.parhelies, b.parhelies, t);
        resultat.cielRose = Mathf.Lerp(a.cielRose, b.cielRose, t);
        resultat.sonsPonctuels = t < 0.5f ? a.sonsPonctuels : b.sonsPonctuels;
        resultat.oiseaux = t < 0.5f ? a.oiseaux : b.oiseaux;
        resultat.grenouilles = t < 0.5f ? a.grenouilles : b.grenouilles;
        resultat.criquets = t < 0.5f ? a.criquets : b.criquets;
        resultat.intervalleMin = Mathf.Lerp(a.intervalleMin, b.intervalleMin, t);
        resultat.intervalleMax = Mathf.Lerp(a.intervalleMax, b.intervalleMax, t);
        resultat.volumePonctuels = Mathf.Lerp(a.volumePonctuels, b.volumePonctuels, t);
    }

    public void CopierDe(PresetAmbiance source)
    {
        Melanger(source, source, 0f, this);
        brouillard = source.brouillard;
        brouillardCouleurHorizon = source.brouillardCouleurHorizon;
        couleurBrouillard = source.couleurBrouillard;
        debutBrouillard = source.debutBrouillard;
        finBrouillard = source.finBrouillard;
    }
}
