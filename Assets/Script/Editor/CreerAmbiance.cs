using System.IO;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Tools/Créer l'ambiance des décors : ciel stylise, soleil, lumiere ambiante, brouillard et post-process
// cree un preset par decor dans Assets/Ambiance (jamais ecrase : tes reglages sont gardes si tu relances)
// et branche tout dans la scene ouverte. On peut le relancer sans risque.
public static class CreerAmbiance
{
    const string dossier = "Assets/Ambiance";
    const string cheminCiel = dossier + "/M_Ciel.mat";
    const string cheminProfil = dossier + "/Profil Ambiance.asset";

    [MenuItem("Tools/Créer l'ambiance des décors")]
    static void Creer()
    {
        ChoixDecor choix = Object.FindFirstObjectByType<ChoixDecor>(FindObjectsInactive.Include);
        if (choix == null)
        {
            EditorUtility.DisplayDialog("Créer l'ambiance", "Pas de ChoixDecor dans la scène ouverte : lance d'abord Tools/Créer le menu.", "OK");
            return;
        }

        Directory.CreateDirectory(dossier);
        AssetDatabase.Refresh();
        string rapport = "=== Ambiance des décors ===\n";

        // ciel
        Material ciel = MateriauCiel();
        if (ciel == null)
        {
            EditorUtility.DisplayDialog("Créer l'ambiance", "Shader Skybox/Ciel Stylise introuvable (Assets/Ambiance/CielStylise.shader).", "OK");
            return;
        }

        // un preset par decor, dans l'ordre de ChoixDecor.decors
        int nombre = choix.decors != null ? choix.decors.Length : 0;
        PresetAmbiance[] presets = new PresetAmbiance[nombre];
        for (int i = 0; i < nombre; i++)
        {
            string nom = choix.decors[i] != null ? choix.decors[i].name : "Décor " + i;
            string chemin = dossier + "/Preset " + nom + ".asset";
            PresetAmbiance p = AssetDatabase.LoadAssetAtPath<PresetAmbiance>(chemin);
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<PresetAmbiance>();
                if (nom.ToLower().Contains("for")) RemplirForet(p); // Forêt enchantée
                else RemplirNature(p);
                RemplirCielEtVie(p, nom.ToLower().Contains("for"));
                AssetDatabase.CreateAsset(p, chemin);
                rapport += "preset créé : " + chemin + "\n";
            }
            else
            {
                rapport += "preset gardé (déjà là) : " + chemin + "\n";
                if (p.versionCiel < 1)
                {
                    RemplirCielEtVie(p, nom.ToLower().Contains("for"));
                    EditorUtility.SetDirty(p);
                    rapport += "  + ciel stylisé et vie du décor\n";
                }
            }
            presets[i] = p;
        }

        // profil de post-process (rempli par AmbianceDecor)
        VolumeProfile profil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(cheminProfil);
        if (profil == null)
        {
            profil = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profil, cheminProfil);
        }
        foreach (System.Type t in new[] { typeof(Bloom), typeof(Tonemapping), typeof(ColorAdjustments), typeof(Vignette) })
        {
            if (profil.Has(t)) continue;
            VolumeComponent c = profil.Add(t, false);
            c.name = t.Name;
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, profil);
        }
        EditorUtility.SetDirty(profil);

        // scene
        Light soleil = TrouverSoleil(ref rapport);
        Volume volume = TrouverVolume(profil, ref rapport);
        ActiverPostProcessCamera(ref rapport);

        AmbianceDecor ambiance = choix.GetComponent<AmbianceDecor>();
        if (ambiance == null) ambiance = Undo.AddComponent<AmbianceDecor>(choix.gameObject);
        Undo.RecordObject(ambiance, "Créer l'ambiance");
        ambiance.presets = presets;
        ambiance.soleil = soleil;
        ambiance.volume = volume;
        ambiance.ciel = ciel;
        EditorUtility.SetDirty(ambiance);

        Undo.RecordObject(choix, "Créer l'ambiance");
        choix.ambiance = ambiance;
        EditorUtility.SetDirty(choix);

        // on applique tout de suite le decor choisi, pour voir le resultat dans la Scene view
        if (nombre > 0)
        {
            int index = Mathf.Clamp(choix.choix, 0, nombre - 1);
            ambiance.Appliquer(index, true);
            foreach (VolumeComponent c in profil.components) EditorUtility.SetDirty(c);
            EditorUtility.SetDirty(ciel);
            rapport += "ambiance appliquée dans l'éditeur : " + presets[index].name + "\n";
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(choix.gameObject.scene);
        Selection.activeObject = nombre > 0 ? presets[0] : null;
        Debug.Log(rapport + "Règle les presets dans Assets/Ambiance (en Play, les changements se voient en direct). Pense à sauvegarder la scène.");
    }

    static Light TrouverSoleil(ref string rapport)
    {
        Light soleil = null;
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { soleil = l; break; }

        if (soleil == null)
        {
            GameObject go = new GameObject("Directional Light");
            Undo.RegisterCreatedObjectUndo(go, "Créer l'ambiance");
            soleil = go.AddComponent<Light>();
            soleil.type = LightType.Directional;
            rapport += "Directional Light créée\n";
        }

        Undo.RecordObject(soleil, "Créer l'ambiance");
        Undo.RecordObject(soleil.gameObject, "Créer l'ambiance");
        soleil.gameObject.SetActive(true);
        soleil.enabled = true;
        soleil.shadows = LightShadows.None;
        soleil.lightmapBakeType = LightmapBakeType.Realtime;
        EditorUtility.SetDirty(soleil);
        rapport += "soleil : " + soleil.name + " (activé, sans ombres, temps réel)\n";
        return soleil;
    }

    static Volume TrouverVolume(VolumeProfile profil, ref string rapport)
    {
        Volume volume = null;
        foreach (Volume v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (v.isGlobal && v.enabled) { volume = v; break; }

        if (volume == null)
        {
            GameObject go = new GameObject("Global Volume");
            Undo.RegisterCreatedObjectUndo(go, "Créer l'ambiance");
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            rapport += "Global Volume créé\n";
        }

        Undo.RecordObject(volume, "Créer l'ambiance");
        if (volume.sharedProfile != profil && volume.sharedProfile != null)
            rapport += "Volume : ancien profil remplacé (" + AssetDatabase.GetAssetPath(volume.sharedProfile) + ", fichier gardé)\n";
        volume.sharedProfile = profil;
        EditorUtility.SetDirty(volume);
        rapport += "Volume : " + volume.name + " -> " + cheminProfil + "\n";
        return volume;
    }

    static void ActiverPostProcessCamera(ref string rapport)
    {
        XROrigin origin = Object.FindFirstObjectByType<XROrigin>();
        Camera cam = origin != null ? origin.Camera : Camera.main;
        if (cam == null)
        {
            rapport += "ATTENTION : caméra non trouvée, vérifie que Post Processing est coché dessus\n";
            return;
        }

        UniversalAdditionalCameraData donnees = cam.GetUniversalAdditionalCameraData();
        if (donnees.renderPostProcessing) return;
        Undo.RecordObject(donnees, "Créer l'ambiance");
        donnees.renderPostProcessing = true;
        PrefabUtility.RecordPrefabInstancePropertyModifications(donnees);
        rapport += "Post Processing activé sur la caméra " + cam.name + "\n";
    }

    // crepuscule doux : ciel lavande, horizon peche, soleil bas et chaud
    // disque et lumiere au sol : de jour (Nature) il faut nettement plus fort et un disque un peu opaque
    public static void ReglerSol(PresetAmbiance p, bool jour)
    {
        p.intensiteLumiereSol = jour ? 3f : 1f;
        p.porteeLumiereSol = jour ? 1.3f : 1f;
        p.opaciteDisque = jour ? 0.5f : 0f;
        p.versionReglagesSol = 1;
    }

    // le materiau du ciel, passe sur le shader stylise (cree s'il n'existe pas)
    public static Material MateriauCiel()
    {
        Shader shaderCiel = Shader.Find("Skybox/Ciel Stylise");
        if (shaderCiel == null) return null;
        Material ciel = AssetDatabase.LoadAssetAtPath<Material>(cheminCiel);
        if (ciel == null)
        {
            ciel = new Material(shaderCiel);
            AssetDatabase.CreateAsset(ciel, cheminCiel);
        }
        ciel.shader = shaderCiel; // l'ancien degrade est remplace, les reglages communs gardent leur nom
        EditorUtility.SetDirty(ciel);
        return ciel;
    }

    // ciel stylise (astre, nuages, etoiles) + vie du decor, accordes a chaque decor ; une seule fois
    public static void RemplirCielEtVie(PresetAmbiance p, bool foret)
    {
        if (foret)
        {
            // nuit : pas de lune (seulement la lueur rasante a l'horizon), etoiles, rares etoiles filantes, quelques nuages sombres
            p.lune = true;
            p.intensiteDisque = 0f; // 0 = astre cache
            p.couleurAstre = new Color(0.92f, 0.95f, 1f);
            p.tailleAstre = 5f;
            p.croissant = 0.7f;
            p.opaciteNuages = 0.5f;
            p.couvertureNuages = 0.12f;
            p.tailleNuages = 1.3f;
            p.douceurNuages = 0.03f;
            p.couleurNuages = new Color(0.20f, 0.24f, 0.40f);
            p.couleurOmbreNuages = new Color(0.10f, 0.12f, 0.24f);
            p.vitesseNuages = 0.002f;
            p.directionNuages = 200f;
            p.densiteEtoiles = 0.6f;
            p.intensiteEtoiles = 1.2f;
            p.scintillement = 0.5f;
            p.periodeFilantes = 20f;

            p.respirationChampignons = 1f; // de 25 % (poumons vides) a 100 % (poumons pleins)
            p.petales = false;
            p.sonsPonctuels = true;
            p.oiseaux = false;
            p.grenouilles = true;
            p.criquets = true;
            p.intervalleMin = 10f;
            p.intervalleMax = 25f;
            p.volumePonctuels = 0.2f;
        }
        else
        {
            // crepuscule : soleil bas, quelques nuages ronds et blancs teintes de peche, petales
            p.lune = false;
            p.couleurAstre = new Color(1f, 0.93f, 0.80f);
            p.tailleAstre = 4.5f;
            p.croissant = 0f;
            p.opaciteNuages = 0.95f;
            p.couvertureNuages = 0.32f;
            p.tailleNuages = 1f;
            p.douceurNuages = 0.02f;
            p.couleurNuages = new Color(1f, 0.93f, 0.88f);
            p.couleurOmbreNuages = new Color(0.86f, 0.72f, 0.78f);
            p.vitesseNuages = 0.004f;
            p.directionNuages = 30f;
            p.densiteEtoiles = 0f;
            p.intensiteEtoiles = 1f;
            p.scintillement = 0.4f;
            p.periodeFilantes = 0f;

            p.respirationChampignons = 0f;
            p.petales = true;
            p.nombrePetales = 14;
            p.couleurPetales = new Color(1f, 0.82f, 0.86f);
            p.sonsPonctuels = true;
            p.oiseaux = true;
            p.grenouilles = true;
            p.criquets = false;
            p.intervalleMin = 12f;
            p.intervalleMax = 30f;
            p.volumePonctuels = 0.25f;
        }
        RemplirNuitEtJour(p, foret);
    }

    // 6 : effets du ciel combinables (boutons de l'onglet Effets) : aurore, nebuleuse, voie lactee (foret) ;
    //     nuages nacres, parhelies, ciel rose (plaine) ; le ciel respire
    public static void RemplirNuitEtJour(PresetAmbiance p, bool foret)
    {
        p.respirationCiel = 0.3f;
        if (foret)
        {
            p.aurore = 0.9f;
            p.couleurAurore1 = new Color(0.25f, 1f, 0.6f);
            p.couleurAurore2 = new Color(0.6f, 0.35f, 1f);
            p.nebuleuse = 0.8f;
            p.couleurNebuleuse1 = new Color(0.30f, 0.45f, 1f);
            p.couleurNebuleuse2 = new Color(1f, 0.40f, 0.75f);
            p.voieLactee = 0.7f;
            p.nacres = 0f;
            p.parhelies = 0f;
            p.cielRose = 0f;
        }
        else
        {
            p.aurore = 0f;
            p.nebuleuse = 0f;
            p.voieLactee = 0f;
            p.nacres = 0.7f;
            p.parhelies = 0.6f;
            p.cielRose = 0.7f;
        }
        RemplirVersion7(p, foret);
    }

    // 7 : soleil devant le joueur et au-dessus des montagnes (parhelies visibles), ciel rose plus marque
    public static void RemplirVersion7(PresetAmbiance p, bool foret)
    {
        if (!foret)
        {
            p.soleilDevant = true;
            p.decalageSoleil = 15f;  // un peu a droite : le halo de 22 degres et les deux faux soleils tiennent dans le champ de vision
            p.hauteurSoleil = 28f;   // au-dessus des montagnes
            p.cielRose = 0.9f;
        }
        p.versionCiel = 7;
    }

    static void RemplirNature(PresetAmbiance p)
    {
        p.couleurZenith = new Color(0.36f, 0.47f, 0.72f);
        p.couleurHorizon = new Color(1f, 0.72f, 0.55f);
        p.couleurBas = new Color(0.42f, 0.36f, 0.40f);
        p.etalementZenith = 0.55f;
        p.etalementBas = 0.4f;
        p.expositionCiel = 1f;

        p.hauteurSoleil = 12f;
        p.orientationSoleil = 230f;
        p.couleurLumiere = new Color(1f, 0.78f, 0.58f);
        p.intensiteLumiere = 0.9f;

        p.couleurHalo = new Color(1f, 0.75f, 0.5f);
        p.finesseHalo = 8f;
        p.intensiteHalo = 0.6f;
        p.intensiteDisque = 1.5f;

        p.ambianteCiel = new Color(0.45f, 0.50f, 0.65f);
        p.ambianteHorizon = new Color(0.62f, 0.52f, 0.48f);
        p.ambianteSol = new Color(0.25f, 0.22f, 0.20f);
        p.intensiteAmbiante = 1f;
        p.intensiteReflets = 0.5f;

        p.brouillard = true;
        p.brouillardCouleurHorizon = true;
        p.debutBrouillard = 6f;
        p.finBrouillard = 45f;

        p.bloomIntensite = 0.5f;
        p.bloomSeuil = 0.8f;
        p.bloomDiffusion = 0.7f;
        p.bloomTeinte = new Color(1f, 0.9f, 0.8f);

        p.expositionPost = 0.2f;
        p.contraste = 5f;
        p.saturation = 5f;
        p.filtreCouleur = new Color(1f, 0.97f, 0.94f);

        p.vignetteIntensite = 0.25f;
        p.vignetteDouceur = 0.4f;
        p.vignetteCouleur = new Color(0.08f, 0.05f, 0.06f);

        p.accentUI = FinitionUI.accentNature;
        ReglerSol(p, true);
    }

    // nuit bleutee : ciel bleu nuit, derniere lueur chaude et rasante a l'horizon, champignons qui brillent
    static void RemplirForet(PresetAmbiance p)
    {
        p.couleurZenith = new Color(0.04f, 0.06f, 0.16f);
        p.couleurHorizon = new Color(0.18f, 0.26f, 0.42f);
        p.couleurBas = new Color(0.05f, 0.07f, 0.10f);
        p.etalementZenith = 0.7f;
        p.etalementBas = 0.5f;
        p.expositionCiel = 1f;

        p.hauteurSoleil = 8f;
        p.orientationSoleil = 140f;
        p.couleurLumiere = new Color(1f, 0.8f, 0.7f);
        p.intensiteLumiere = 0.35f;

        p.couleurHalo = new Color(0.9f, 0.6f, 0.55f);
        p.finesseHalo = 6f;
        p.intensiteHalo = 0.25f;
        p.intensiteDisque = 0f; // pas de disque : juste une lueur

        p.ambianteCiel = new Color(0.16f, 0.22f, 0.40f);
        p.ambianteHorizon = new Color(0.20f, 0.24f, 0.36f);
        p.ambianteSol = new Color(0.08f, 0.09f, 0.12f);
        p.intensiteAmbiante = 1.1f;
        p.intensiteReflets = 0.4f;

        p.brouillard = true;
        p.brouillardCouleurHorizon = true;
        p.debutBrouillard = 4f;
        p.finBrouillard = 35f;

        p.bloomIntensite = 0.8f;
        p.bloomSeuil = 0.7f;
        p.bloomDiffusion = 0.75f;
        p.bloomTeinte = new Color(0.8f, 0.9f, 1f);

        p.expositionPost = 0.35f;
        p.contraste = 0f;
        p.saturation = 0f;
        p.filtreCouleur = new Color(0.92f, 0.96f, 1f);

        p.vignetteIntensite = 0.3f;
        p.vignetteDouceur = 0.45f;
        p.vignetteCouleur = new Color(0.02f, 0.03f, 0.06f);

        p.accentUI = FinitionUI.accentForet;
        ReglerSol(p, false);
    }
}
