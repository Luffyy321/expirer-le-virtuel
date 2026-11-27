using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// applique le preset d'ambiance du decor choisi : ciel, soleil, lumiere ambiante, brouillard, post-process
// appele par ChoixDecor a chaque changement de decor, avec un fondu doux
// leger pour un casque autonome : pas d'ombres, Bloom en quart de resolution, rien de calcule en continu
public class AmbianceDecor : MonoBehaviour
{
    public PresetAmbiance[] presets; // dans le meme ordre que ChoixDecor.decors
    public Light soleil;             // la Directional Light
    public Volume volume;            // le Global Volume
    public Material ciel;            // materiau du shader Skybox/Degrade Doux

    public float dureeTransition = 2f; // en secondes, quand on change de decor dans le menu

    // dans l'editeur : le preset est relu a chaque frame en Play, pour regler en direct dans l'Inspector
    public bool reglageEnDirect = true;

    // le preset affiche en ce moment (pendant un fondu : le melange) ; lu par EffetsDecor
    public static PresetAmbiance Actuel { get; private set; }

    public bool logsFilantes = true;
    float prochaineFilante = -1f;
    PresetAmbiance cible; // le preset vise
    ChoixDecor choix;
    bool vueFixee;
    float capDepart; // cap du regard de depart, en degres
    bool fondusPrets;

    // effets du ciel activables dans l'onglet Effets (OptionsEffets), chacun en fondu ;
    // un effet ne s'applique qu'avec son decor (sinon il reste comme le preset le dit)
    static readonly string[] clesCiel = { "aurore", "nebuleuse", "voieLactee", "nuages", "nacres", "parhelies", "cielRose" };
    static readonly bool[] cielForet = { true, true, true, false, false, false, false };
    readonly float[] fondusCiel = { 1f, 1f, 1f, 1f, 1f, 1f, 1f };

    int actuel = -1;
    float progression = 1f;
    PresetAmbiance depart; // etat au debut du fondu
    PresetAmbiance etat;   // etat affiche pendant le fondu
    Material cielActif;

    Bloom bloom;
    Tonemapping tonemapping;
    ColorAdjustments couleurs;
    Vignette vignette;

    public void Appliquer(int index, bool instantane)
    {
        if (presets == null || index < 0 || index >= presets.Length || presets[index] == null)
        {
            Debug.LogWarning("AmbianceDecor : pas de preset pour le décor n°" + index + ", relance Tools/Créer l'ambiance des décors");
            return;
        }

        Preparer();

        PresetAmbiance nouveau = presets[index];
        if (instantane || actuel < 0 || cible == null || !Application.isPlaying || dureeTransition <= 0f)
        {
            actuel = index;
            cible = nouveau;
            progression = 1f;
            Envoyer(cible);
            DynamicGI.UpdateEnvironment();
            return;
        }

        // on part de ce qui est affiche maintenant (meme si un fondu etait en cours)
        depart.CopierDe(progression < 1f ? etat : cible);
        actuel = index;
        cible = nouveau;
        progression = 0f;
    }

    void Update()
    {
        if (actuel < 0) return;

        Filantes();
        FixerVue();
        EffetsCiel(false);
        // le ciel respire : etoiles, voie lactee, aurore (et un peu la lumiere du ciel) a l'inspiration
        if (cielActif != null) cielActif.SetFloat("_Respiration", RepereRespiration.EnveloppeGlobale);

        if (progression < 1f)
        {
            progression = Mathf.Min(1f, progression + Time.deltaTime / dureeTransition);
            PresetAmbiance.Melanger(depart, cible, Mathf.SmoothStep(0f, 1f, progression), etat);
            Envoyer(etat);
            if (progression >= 1f) DynamicGI.UpdateEnvironment();
            return;
        }

#if UNITY_EDITOR
        if (reglageEnDirect && cible != null) Envoyer(cible);
#endif
    }

    // une etoile filante devant le joueur (25 a 50 degres de hauteur, a moins de 50 degres de son regard),
    // environ toutes les "periodeFilantes" secondes du preset (0 = aucune)
    void Filantes()
    {
        if (cielActif == null || Actuel == null) return;
        float periode = Actuel.periodeFilantes;
        if (periode <= 0f)
        {
            prochaineFilante = -1f;
            return;
        }
        float maintenant = Time.timeSinceLevelLoad; // la meme horloge que _Time.y dans le shader
        if (prochaineFilante < 0f) prochaineFilante = maintenant + Random.Range(0.3f, 0.8f) * periode;
        if (maintenant < prochaineFilante) return;
        prochaineFilante = maintenant + Random.Range(0.6f, 1.4f) * periode;

        Camera cam = Camera.main;
        float cap = cam != null ? cam.transform.eulerAngles.y : 0f;
        float azimut = cap + Random.Range(-50f, 50f);
        float hauteur = Random.Range(25f, 50f);
        Vector3 depart = Quaternion.Euler(-hauteur, azimut, 0f) * Vector3.forward;
        // trajet d'environ 25 degres, de cote et un peu vers le bas
        float sens = Random.value < 0.5f ? -1f : 1f;
        Vector3 cote = Vector3.Cross(Vector3.up, depart).normalized * sens;
        Vector3 mouvement = (cote * 0.9f + Vector3.down * 0.45f).normalized * 0.45f;
        float duree = Random.Range(0.8f, 1.2f);
        cielActif.SetVector("_FilanteDepart", new Vector4(depart.x, depart.y, depart.z, maintenant));
        cielActif.SetVector("_FilanteMouvement", new Vector4(mouvement.x, mouvement.y, mouvement.z, duree));
        if (logsFilantes)
            Debug.Log("Étoile filante : à " + Mathf.RoundToInt(Mathf.DeltaAngle(cap, azimut)) + "° de ton regard, " + Mathf.RoundToInt(hauteur)
                      + "° de hauteur ; prochaine dans " + (prochaineFilante - maintenant).ToString("0") + " s");
    }

    // aurore et nuages nacres face au joueur : la direction de son regard au depart (une fois le casque suivi)
    void FixerVue()
    {
        if (vueFixee || cielActif == null || Camera.main == null || Time.timeSinceLevelLoad < 0.5f) return;
        capDepart = Camera.main.transform.eulerAngles.y;
        cielActif.SetFloat("_DirectionVue", capDepart * Mathf.Deg2Rad);
        vueFixee = true;
        if (cible != null && progression >= 1f) Envoyer(cible); // le soleil se place devant le joueur
    }

    // les effets du ciel du preset affiche, multiplies par leur bouton (fondu de ~1 s quand on clique)
    void EffetsCiel(bool instantane)
    {
        if (cielActif == null || Actuel == null) return;
        if (choix == null) choix = GetComponent<ChoixDecor>();
        bool foret = choix != null && choix.choix >= 0 && choix.choix < choix.decors.Length && choix.decors[choix.choix] != null
                     && choix.decors[choix.choix].name.ToLower().Contains("for");
        PresetAmbiance p = Actuel;
        float[] valeurs = { p.aurore, p.nebuleuse, p.voieLactee, p.opaciteNuages, p.nacres, p.parhelies, p.cielRose };
        string[] proprietes = { "_Aurore", "_Nebuleuse", "_VoieLactee", "_OpaciteNuages", "_Nacres", "_Parhelies", "_CielRose" };
        for (int i = 0; i < clesCiel.Length; i++)
        {
            bool actif = cielForet[i] != foret || OptionsEffets.Actif(clesCiel[i]); // bouton absent de ce decor : effet laisse tel quel
            float cibleFondu = actif ? 1f : 0f;
            fondusCiel[i] = instantane || !Application.isPlaying ? cibleFondu : Mathf.MoveTowards(fondusCiel[i], cibleFondu, Time.deltaTime);
            cielActif.SetFloat(proprietes[i], valeurs[i] * fondusCiel[i]);
        }
    }

    void Preparer()
    {
        if (depart == null)
        {
            depart = ScriptableObject.CreateInstance<PresetAmbiance>();
            etat = ScriptableObject.CreateInstance<PresetAmbiance>();
            depart.hideFlags = HideFlags.HideAndDontSave;
            etat.hideFlags = HideFlags.HideAndDontSave;
        }

        // en Play on travaille sur une copie du ciel, pour ne pas modifier le materiau du projet
        if (cielActif == null && ciel != null)
            cielActif = Application.isPlaying ? new Material(ciel) : ciel;

        if (soleil != null)
        {
            soleil.gameObject.SetActive(true);
            soleil.enabled = true;
            soleil.shadows = LightShadows.None; // ombres temps reel trop couteuses sur casque autonome
        }

        if (volume != null && bloom == null)
        {
            // en Play, volume.profile est une copie : le profil du projet n'est pas modifie
            VolumeProfile profil = Application.isPlaying ? volume.profile : volume.sharedProfile;
            if (profil == null) return;
            bloom = Composant<Bloom>(profil);
            tonemapping = Composant<Tonemapping>(profil);
            couleurs = Composant<ColorAdjustments>(profil);
            vignette = Composant<Vignette>(profil);
        }
    }

    static T Composant<T>(VolumeProfile profil) where T : VolumeComponent
    {
        if (!profil.TryGet(out T c)) c = profil.Add<T>(false);
        c.active = true;
        return c;
    }

    void Envoyer(PresetAmbiance p)
    {
        Actuel = p;
        // soleil
        Vector3 versSoleil = Vector3.up;
        if (soleil != null)
        {
            // soleil devant le joueur (plaine) : au-dessus des montagnes, dans son champ de vision de depart
            float orientation = p.soleilDevant && vueFixee ? capDepart + p.decalageSoleil : p.orientationSoleil;
            soleil.transform.rotation = Quaternion.Euler(p.hauteurSoleil, orientation, 0f);
            soleil.color = p.couleurLumiere;
            soleil.intensity = p.intensiteLumiere;
            versSoleil = -soleil.transform.forward;
            RenderSettings.sun = soleil;
        }

        // ciel
        if (cielActif != null)
        {
            cielActif.SetColor("_CouleurZenith", p.couleurZenith);
            cielActif.SetColor("_CouleurHorizon", p.couleurHorizon);
            cielActif.SetColor("_CouleurBas", p.couleurBas);
            cielActif.SetFloat("_ExposantZenith", p.etalementZenith);
            cielActif.SetFloat("_ExposantBas", p.etalementBas);
            cielActif.SetFloat("_Exposition", p.expositionCiel);
            cielActif.SetVector("_DirectionSoleil", versSoleil);
            cielActif.SetColor("_CouleurHalo", p.couleurHalo);
            cielActif.SetFloat("_TailleHalo", p.finesseHalo);
            cielActif.SetFloat("_IntensiteHalo", p.intensiteHalo);
            cielActif.SetFloat("_IntensiteDisque", p.intensiteDisque);
            cielActif.SetColor("_CouleurAstre", p.couleurAstre);
            cielActif.SetFloat("_TailleAstre", p.tailleAstre);
            cielActif.SetFloat("_Lune", p.lune ? 1f : 0f);
            cielActif.SetFloat("_Croissant", p.croissant);
            cielActif.SetFloat("_CouvertureNuages", p.couvertureNuages);
            cielActif.SetFloat("_TailleNuages", p.tailleNuages);
            cielActif.SetFloat("_NetteteNuages", p.douceurNuages);
            cielActif.SetColor("_CouleurNuages", p.couleurNuages);
            cielActif.SetColor("_CouleurOmbreNuages", p.couleurOmbreNuages);
            float angle = p.directionNuages * Mathf.Deg2Rad;
            cielActif.SetVector("_VentNuages", new Vector4(Mathf.Cos(angle), Mathf.Sin(angle), 0f, 0f) * p.vitesseNuages);
            cielActif.SetFloat("_DensiteEtoiles", p.densiteEtoiles);
            cielActif.SetFloat("_IntensiteEtoiles", p.intensiteEtoiles);
            cielActif.SetFloat("_Scintillement", p.scintillement);
            cielActif.SetColor("_CouleurAurore1", p.couleurAurore1);
            cielActif.SetColor("_CouleurAurore2", p.couleurAurore2);
            cielActif.SetColor("_CouleurNebuleuse1", p.couleurNebuleuse1);
            cielActif.SetColor("_CouleurNebuleuse2", p.couleurNebuleuse2);
            cielActif.SetFloat("_RespirationCiel", p.respirationCiel);
            EffetsCiel(!fondusPrets); // le tout premier envoi est instantane, ensuite les boutons font un fondu
            fondusPrets = true;
            RenderSettings.skybox = cielActif;
        }

        // lumiere ambiante en degrade, accordee au ciel
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = p.ambianteCiel * p.intensiteAmbiante;
        RenderSettings.ambientEquatorColor = p.ambianteHorizon * p.intensiteAmbiante;
        RenderSettings.ambientGroundColor = p.ambianteSol * p.intensiteAmbiante;
        RenderSettings.reflectionIntensity = p.intensiteReflets;

        // brouillard lineaire de la couleur de l'horizon
        RenderSettings.fog = p.brouillard;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = p.CouleurBrouillard();
        RenderSettings.fogStartDistance = p.debutBrouillard;
        RenderSettings.fogEndDistance = Mathf.Max(p.debutBrouillard + 0.1f, p.finBrouillard);

        // couleur d'accent de l'interface, accordee au decor (fondue elle aussi pendant la transition)
        StyleUI.ReglerAccent(p.accentUI);
        // disque et lumiere au sol : plus forts de jour pour rester visibles
        RepereRespiration.ReglerDecor(p.intensiteLumiereSol, p.porteeLumiereSol, p.opaciteDisque);

        // post-process
        if (bloom != null)
        {
            bloom.intensity.Override(p.bloomIntensite);
            bloom.threshold.Override(p.bloomSeuil);
            bloom.scatter.Override(p.bloomDiffusion);
            bloom.tint.Override(p.bloomTeinte);
            bloom.highQualityFiltering.Override(false);
            bloom.downscale.Override(BloomDownscaleMode.Quarter); // moins cher sur casque
            bloom.maxIterations.Override(4);
        }
        if (tonemapping != null) tonemapping.mode.Override(TonemappingMode.ACES);
        if (couleurs != null)
        {
            couleurs.postExposure.Override(p.expositionPost);
            couleurs.contrast.Override(p.contraste);
            couleurs.saturation.Override(p.saturation);
            couleurs.colorFilter.Override(p.filtreCouleur);
        }
        if (vignette != null)
        {
            vignette.intensity.Override(p.vignetteIntensite);
            vignette.smoothness.Override(p.vignetteDouceur);
            vignette.color.Override(p.vignetteCouleur);
        }
    }

    [ContextMenu("Appliquer le décor choisi")]
    void AppliquerDepuisMenu()
    {
        ChoixDecor choix = GetComponent<ChoixDecor>();
        bloom = null; // relit le profil
        Appliquer(choix != null ? choix.choix : Mathf.Max(0, actuel), true);
    }

    void OnDestroy()
    {
        if (!Application.isPlaying)
        {
            if (depart != null) DestroyImmediate(depart);
            if (etat != null) DestroyImmediate(etat);
            return;
        }
        if (cielActif != null && cielActif != ciel) Destroy(cielActif);
        if (depart != null) Destroy(depart);
        if (etat != null) Destroy(etat);
    }
}
