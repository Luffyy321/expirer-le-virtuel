using System.Collections.Generic;
using System.IO;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools/Créer les repères de respiration : vibrations, disque et lumiere de respiration, sons rythmes,
// particules de souffle, vie du decor (champignons, ondes, petales, sons ponctuels), souffle des plantes
// appele aussi par Tools/Créer le menu (les sons et la lumiere ont leur carte dans l'onglet Guide du panneau)
// on peut le relancer : l'objet "Repères respiration" (racine de la scene) est reutilise
public static class CreerReperes
{
    public const string nom = "Repères respiration";
    // 2 : cercle plus grand ; 3 : disque plein + lumiere ; 4 : reglages de jour ; 5 : lumiere haute (1,2 m), plus grande portee
    const int version = 5;

    // les sons rythmes : nom (= nom du fichier dans Assets/Audio/Guide, sans la nappe), icone, volume par defaut, coupe au depart
    static readonly string[] nomsSons = { "Nappe", "Bruit rose", "Bruit brun", "Vagues", "Vent doux" };
    static readonly string[] iconesSons = { "Nappe", "Bruit", "Bruit brun", "Vagues", "Vent" };
    static readonly float[] volumesSons = { 0.3f, 0.2f, 0.2f, 0.2f, 0.2f };
    static readonly bool[] muetsSons = { false, true, true, false, false };
    // filtres : le bruit brun est deja grave, les vagues et le vent ont besoin d'aigus pour "souffler"
    static readonly float[] filtresFermes = { 600f, 700f, 300f, 500f, 500f };
    static readonly float[] filtresOuverts = { 5000f, 6000f, 2500f, 7000f, 6000f };

    public static string IconeSon(int i) { return iconesSons[i]; }

    [MenuItem("Tools/Créer les repères de respiration")]
    static void Menu()
    {
        Installer(out _, out _);
    }

    public static RepereRespiration Installer(out SonRythme[] sons, out SonSouffle souffle)
    {
        sons = new SonRythme[0];
        souffle = null;
        XROrigin origin = Object.FindAnyObjectByType<XROrigin>();
        RespirationCarree respiration = Object.FindAnyObjectByType<RespirationCarree>(FindObjectsInactive.Include);
        if (origin == null || respiration == null)
        {
            Debug.LogWarning("Repères de respiration : il faut un XR Origin et un RespirationCarree dans la scène");
            return null;
        }

        StyleUI style = FinitionUI.ChargerStyle();
        string rapport = "=== Repères de respiration ===\n";

        GameObject go = GameObject.Find(nom);
        if (go == null)
        {
            go = new GameObject(nom);
            Undo.RegisterCreatedObjectUndo(go, "Repères respiration");
        }
        Undo.RecordObject(go, "Repères respiration");
        go.SetActive(true);

        // anciens elements : composants dont le script a ete supprime (nappe synthetisee, SouffleGuide),
        // leur AudioSource + filtre sur l'objet parent, et l'enfant "Souffles" (inspiration / expiration)
        int vides = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
        if (vides > 0) rapport += "ancien souffle guide retiré\n";
        AudioLowPassFilter ancienFiltre = go.GetComponent<AudioLowPassFilter>();
        if (ancienFiltre != null) Undo.DestroyObjectImmediate(ancienFiltre);
        AudioSource ancienneSource = go.GetComponent<AudioSource>();
        if (ancienneSource != null) Undo.DestroyObjectImmediate(ancienneSource);
        Transform anciensSouffles = go.transform.Find("Souffles");
        if (anciensSouffles != null)
        {
            Undo.DestroyObjectImmediate(anciensSouffles.gameObject);
            rapport += "sons Inspiration / Expiration retirés\n";
        }

        RepereRespiration reperes = go.GetComponent<RepereRespiration>();
        if (reperes == null) reperes = Undo.AddComponent<RepereRespiration>(go);

        // ------------------------------------------------ sons rythmes : la nappe + 4 boucles
        sons = InstallerSons(go.transform, respiration, ref rapport);
        souffle = InstallerSouffle(go.transform, respiration, ref rapport);
        rapport += BrillerChampignons.Appliquer(false) + "\n";

        // ------------------------------------------------ disque au sol
        Transform cercle = go.transform.Find("Cercle au sol");
        if (cercle == null)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Cercle au sol";
            Object.DestroyImmediate(quad.GetComponent<Collider>()); // ne doit pas gener le rayon
            quad.transform.SetParent(go.transform, false);
            cercle = quad.transform;
        }
        cercle.gameObject.SetActive(true);
        cercle.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Renderer rendu = cercle.GetComponent<Renderer>();
        rendu.enabled = true;
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rendu.receiveShadows = false;
        rendu.sharedMaterial = MateriauCercle(style, ref rapport);

        // ------------------------------------------------ lumiere de respiration
        Transform tLumiere = Enfant(go.transform, "Lumière respiration");
        Light lumiere = tLumiere.GetComponent<Light>();
        if (lumiere == null) lumiere = Undo.AddComponent<Light>(tLumiere.gameObject);
        lumiere.type = LightType.Point;
        lumiere.shadows = LightShadows.None;
        lumiere.lightmapBakeType = LightmapBakeType.Realtime;
        lumiere.renderMode = LightRenderMode.ForcePixel; // toujours par pixel : c'est un repere principal
        lumiere.color = style.accent;

        Undo.RecordObject(reperes, "Repères respiration");
        reperes.respiration = respiration;
        reperes.tete = origin.Camera.transform;
        reperes.sol = origin.transform;
        reperes.style = style;
        reperes.cercle = rendu;
        reperes.lumiere = lumiere;
        if (reperes.versionReglages < version)
        {
            reperes.rayonFerme = 0.8f;
            reperes.rayonOuvert = 1.6f;
            reperes.hauteurCercle = 0.03f;
            reperes.luminosite = 1f;
            reperes.luminositeAttente = 0.45f;
            reperes.hauteurLumiere = 1.2f; // eclaire les objets du cercle et la vegetation autour
            reperes.intensiteFermee = 0.8f;
            reperes.intensiteOuverte = 4f;
            reperes.porteeFermee = 6f;
            reperes.porteeOuverte = 10f;
            reperes.versionReglages = version;
            rapport += "lumière de respiration : 1,2 m de haut, portée 6 → 10 m, intensité 0,8 → 4\n";
        }
        EditorUtility.SetDirty(reperes);

        rapport += MettreAJourPlantes();
        rapport += MettreAJourPresets();

        // ------------------------------------------------ particules de souffle
        Transform tParticules = Enfant(go.transform, "Particules souffle");
        ParticleSystem ps = tParticules.GetComponent<ParticleSystem>();
        if (ps == null) ps = Undo.AddComponent<ParticleSystem>(tParticules.gameObject);
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.maxParticles = 15;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule forme = ps.shape;
        forme.enabled = false;
        ParticleSystemRenderer rp = tParticules.GetComponent<ParticleSystemRenderer>();
        rp.renderMode = ParticleSystemRenderMode.Billboard;
        rp.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rp.receiveShadows = false;
        rp.sharedMaterial = MateriauParticules("M_Particules Souffle.mat", FinitionUI.TextureHalo(FinitionUI.dossierUI + "/Halo.png"), true);
        ParticulesSouffle particules = tParticules.GetComponent<ParticulesSouffle>();
        if (particules == null) particules = Undo.AddComponent<ParticulesSouffle>(tParticules.gameObject);
        Undo.RecordObject(particules, "Repères respiration");
        particules.reperes = reperes;
        particules.tete = origin.Camera.transform;
        particules.sol = origin.transform;
        particules.style = style;
        EditorUtility.SetDirty(particules);

        // ------------------------------------------------ vie du decor
        Transform tEffets = Enfant(go.transform, "Effets décor");
        EffetsDecor effets = tEffets.GetComponent<EffetsDecor>();
        if (effets == null) effets = Undo.AddComponent<EffetsDecor>(tEffets.gameObject);
        Undo.RecordObject(effets, "Repères respiration");
        effets.respiration = respiration;
        effets.reperes = reperes;
        effets.tete = origin.Camera.transform;
        effets.sol = origin.transform;
        effets.materiauPetales = MateriauParticules("M_Petales.mat", FinitionUI.TexturePetale(FinitionUI.dossierUI + "/Petale.png"), false);
        GenererPonctuels.Generer(false); // ne cree que les familles absentes du dossier
        effets.clipsOiseaux = GenererPonctuels.Trouver(GenererPonctuels.motsOiseaux);
        effets.clipsGrenouilles = GenererPonctuels.Trouver(GenererPonctuels.motsGrenouilles);
        effets.clipsCriquets = GenererPonctuels.Trouver(GenererPonctuels.motsCriquets);
        rapport += "sons ponctuels : " + effets.clipsOiseaux.Length + " oiseau(x), " + effets.clipsGrenouilles.Length + " grenouille(s), "
                 + effets.clipsCriquets.Length + " criquet(s) (" + GenererPonctuels.dossier + ")\n";
        EditorUtility.SetDirty(effets);

        EditorSceneManager.MarkSceneDirty(go.scene);
        Debug.Log(rapport + "Hiérarchie : « " + nom + " » (racine de la scène) > « Cercle au sol », « Lumière respiration », "
                  + "« Particules souffle », « Effets décor », « Son … » (un par boucle).");
        return reperes;
    }

    // un enfant "Son <nom>" par boucle, avec SonRythme + AudioSource + passe-bas
    static SonRythme[] InstallerSons(Transform parent, RespirationCarree respiration, ref string rapport)
    {
        // fichiers manquants : on les genere (la nappe et les 4 boucles)
        if (AssetDatabase.LoadAssetAtPath<AudioClip>(GenererNappe.chemin) == null && ClipNappe() == null)
        {
            GenererNappe.Generer();
            rapport += "nappe générée : " + GenererNappe.chemin + "\n";
        }
        bool manque = false;
        foreach (string n in GenererBoucles.noms)
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(GenererBoucles.Chemin(n)) == null) manque = true;
        if (manque)
        {
            GenererBoucles.Generer();
            rapport += "boucles générées : " + string.Join(", ", GenererBoucles.noms) + "\n";
        }

        List<SonRythme> liste = new List<SonRythme>();
        for (int i = 0; i < nomsSons.Length; i++)
        {
            Transform t = Enfant(parent, "Son " + nomsSons[i]);
            if (t.GetComponent<AudioSource>() == null) Undo.AddComponent<AudioSource>(t.gameObject);
            if (t.GetComponent<AudioLowPassFilter>() == null) Undo.AddComponent<AudioLowPassFilter>(t.gameObject);
            SonRythme s = t.GetComponent<SonRythme>();
            bool nouveau = s == null;
            if (nouveau) s = Undo.AddComponent<SonRythme>(t.gameObject);
            Undo.RecordObject(s, "Repères respiration");
            s.respiration = respiration;
            s.cle = nomsSons[i];
            s.clip = i == 0 ? ClipNappe() : AssetDatabase.LoadAssetAtPath<AudioClip>(GenererBoucles.Chemin(nomsSons[i]));
            s.logs = i == 0; // un seul log de phase suffit
            if (nouveau)
            {
                s.volume = volumesSons[i];
                s.muet = muetsSons[i];
                s.filtreFerme = filtresFermes[i];
                s.filtreOuvert = filtresOuverts[i];
            }
            AudioSource source = t.GetComponent<AudioSource>();
            source.playOnAwake = false; // SonRythme lance la lecture lui-meme
            source.loop = true;
            source.spatialBlend = 0f;
            source.clip = s.clip;
            EditorUtility.SetDirty(s);
            rapport += "son « " + nomsSons[i] + " » : " + (s.clip != null ? s.clip.name : "AUCUN FICHIER (muet)") + "\n";
            liste.Add(s);
        }
        return liste.ToArray();
    }

    // inspiration / expiration (carte Souffle) : fichiers avec "inspi" / "expi" dans le nom, generes s'il en manque
    static SonSouffle InstallerSouffle(Transform parent, RespirationCarree respiration, ref string rapport)
    {
        AudioClip inspi = ClipAvec("inspi"), expi = ClipAvec("expi");
        if (inspi == null || expi == null || Ancien(GenererSouffles.cheminInspiration) || Ancien(GenererSouffles.cheminExpiration))
        {
            float duree = GenererSouffles.Generer();
            rapport += "souffles générés (" + duree.ToString("0.#") + " s) : Inspiration.wav, Expiration.wav\n";
            if (inspi == null) inspi = AssetDatabase.LoadAssetAtPath<AudioClip>(GenererSouffles.cheminInspiration);
            if (expi == null) expi = AssetDatabase.LoadAssetAtPath<AudioClip>(GenererSouffles.cheminExpiration);
        }
        Transform t = Enfant(parent, "Son Souffle");
        if (t.GetComponent<AudioSource>() == null) Undo.AddComponent<AudioSource>(t.gameObject);
        SonSouffle s = t.GetComponent<SonSouffle>();
        if (s == null) s = Undo.AddComponent<SonSouffle>(t.gameObject);
        Undo.RecordObject(s, "Repères respiration");
        s.respiration = respiration;
        s.clipInspiration = inspi;
        s.clipExpiration = expi;
        AudioSource source = t.GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        EditorUtility.SetDirty(s);
        rapport += "souffle : « " + (inspi != null ? inspi.name : "aucun") + " » / « " + (expi != null ? expi.name : "aucun") + " »\n";
        return s;
    }

    // un fichier genere par une ancienne version de Tools/Générer les souffles (tes propres fichiers ne sont pas touches)
    static bool Ancien(string chemin)
    {
        AssetImporter imp = AssetImporter.GetAtPath(chemin);
        return imp != null && imp.userData != GenererSouffles.version;
    }

    static AudioClip ClipAvec(string mot)
    {
        if (!Directory.Exists(GenererNappe.dossier)) return null;
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { GenererNappe.dossier }))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            if (!Path.GetFileNameWithoutExtension(chemin).ToLower().Contains(mot)) continue;
            AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(chemin);
            if (c != null) return c;
        }
        return null;
    }

    // la nappe : Nappe guide.wav, ou un autre fichier du dossier qui n'est pas une des 4 boucles
    static AudioClip ClipNappe()
    {
        AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(GenererNappe.chemin);
        if (c != null) return c;
        if (!Directory.Exists(GenererNappe.dossier)) return null;
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { GenererNappe.dossier }))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            string n = Path.GetFileNameWithoutExtension(chemin);
            if (System.Array.IndexOf(GenererBoucles.noms, n) >= 0) continue;
            if (n.ToLower().Contains("inspi") || n.ToLower().Contains("expi")) continue; // les souffles
            c = AssetDatabase.LoadAssetAtPath<AudioClip>(chemin);
            if (c != null) return c;
        }
        return null;
    }

    // enfant de "Repères respiration", cree s'il n'existe pas
    static Transform Enfant(Transform parent, string nomEnfant)
    {
        Transform e = parent.Find(nomEnfant);
        if (e == null)
        {
            GameObject g = new GameObject(nomEnfant);
            Undo.RegisterCreatedObjectUndo(g, "Repères respiration");
            g.transform.SetParent(parent, false);
            e = g.transform;
        }
        e.gameObject.SetActive(true);
        return e;
    }

    // presets d'ambiance deja crees : disque et lumiere (Nature = jour, plus fort), ciel stylise et vie du decor
    static string MettreAJourPresets()
    {
        AmbianceDecor ambiance = Object.FindAnyObjectByType<AmbianceDecor>(FindObjectsInactive.Include);
        if (ambiance == null || ambiance.presets == null) return "";
        string r = "";

        // le ciel passe sur le shader stylise
        Material ciel = CreerAmbiance.MateriauCiel();
        if (ciel != null && ambiance.ciel != ciel)
        {
            Undo.RecordObject(ambiance, "Repères respiration");
            ambiance.ciel = ciel;
            EditorUtility.SetDirty(ambiance);
        }
        if (ciel == null) r += "ATTENTION : shader Skybox/Ciel Stylise introuvable (Assets/Ambiance/CielStylise.shader)\n";

        foreach (PresetAmbiance p in ambiance.presets)
        {
            if (p == null) continue;
            bool foret = p.name.ToLower().Contains("for"); // la Foret est de nuit, le reste de jour
            if (p.versionReglagesSol < 1)
            {
                CreerAmbiance.ReglerSol(p, !foret);
                EditorUtility.SetDirty(p);
                r += "preset « " + p.name + " » : lumière au sol ×" + p.intensiteLumiereSol + ", disque opacité " + p.opaciteDisque + "\n";
            }
            if (p.versionCiel < 1)
            {
                CreerAmbiance.RemplirCielEtVie(p, foret);
                EditorUtility.SetDirty(p);
                r += "preset « " + p.name + " » : ciel stylisé (" + (foret ? "étoiles" : "soleil, nuages") + ") et vie du décor\n";
            }
            if (p.versionCiel < 2)
            {
                // 2 : plus de lune dans la foret (l'astre est cache, son halo rasant reste a l'horizon)
                if (foret)
                {
                    p.intensiteDisque = 0f;
                    r += "preset « " + p.name + " » : lune retirée\n";
                }
                p.versionCiel = 2;
                EditorUtility.SetDirty(p);
            }
            if (p.versionCiel < 3)
            {
                // 3 : champignons nettement plus marques (25 % -> 100 %)
                if (foret)
                {
                    p.respirationChampignons = 1f;
                    r += "preset « " + p.name + " » : respiration des champignons à 1\n";
                }
                p.versionCiel = 3;
                EditorUtility.SetDirty(p);
            }
            if (p.versionCiel < 4)
            {
                // 4 : etoiles filantes plus frequentes dans la foret (~20 s)
                if (foret)
                {
                    p.periodeFilantes = 20f;
                    r += "preset « " + p.name + " » : une étoile filante toutes les ~20 s\n";
                }
                p.versionCiel = 4;
                EditorUtility.SetDirty(p);
            }
            if (p.versionCiel < 6)
            {
                // 6 : effets du ciel combinables (aurore, nebuleuse, voie lactee / nuages nacres, parhelies, ciel rose)
                CreerAmbiance.RemplirNuitEtJour(p, foret);
                EditorUtility.SetDirty(p);
                r += "preset « " + p.name + " » : " + (foret ? "aurore, nébuleuse, voie lactée"
                                                             : "nuages nacrés, parhélies, ciel rosé") + ", le ciel respire\n";
            }
            if (p.versionCiel < 7)
            {
                CreerAmbiance.RemplirVersion7(p, foret);
                EditorUtility.SetDirty(p);
                if (!foret) r += "preset « " + p.name + " » : soleil devant toi à 28°, ciel rosé plus marqué\n";
            }
        }
        foreach (string guid in AssetDatabase.FindAssets("t:PresetAmbiance", new[] { "Assets/Ambiance" }))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            if (!chemin.Contains(" - ")) continue; // "Preset <decor> - <variante>.asset"
            AssetDatabase.DeleteAsset(chemin);
            r += "ancienne variante de ciel supprimée : " + chemin + "\n";
        }
        AssetDatabase.SaveAssets();
        return r;
    }

    // materiau de particules : additif (halo, ondes) ou en transparence (petales)
    static Material MateriauParticules(string nomFichier, Texture2D texture, bool additif)
    {
        string chemin = FinitionUI.dossierUI + "/" + nomFichier;
        Material m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(m, chemin);
        }
        m.SetTexture("_BaseMap", texture);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f);              // transparent
        m.SetFloat("_Blend", additif ? 2f : 0f); // additif ou alpha
        m.SetFloat("_Cull", 0f);                 // visible des deux cotes
        UnityEditor.BaseShaderGUI.SetMaterialKeywords(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    // les decors sont des prefabs instancies au lancement : on met a jour VieDecor dans chaque prefab
    static string MettreAJourPlantes()
    {
        ChoixDecor choix = Object.FindAnyObjectByType<ChoixDecor>(FindObjectsInactive.Include);
        if (choix == null || choix.decors == null) return "";
        string r = "";
        foreach (GameObject prefab in choix.decors)
        {
            if (prefab == null) continue;
            VieDecor vie = prefab.GetComponent<VieDecor>();
            if (vie == null) continue;
            if (vie.MettreAJourReglages())
            {
                EditorUtility.SetDirty(vie);
                if (PrefabUtility.IsPartOfPrefabAsset(prefab)) PrefabUtility.SavePrefabAsset(prefab);
                r += "plantes de « " + prefab.name + " » : souffle " + vie.amplitudeRespiration + "°, toute la zone\n";
            }
            r += "« " + prefab.name + " » : " + (vie.plantes != null ? vie.plantes.Length : 0) + " plantes qui respirent\n";
        }
        return r;
    }

    static Material MateriauCercle(StyleUI style, ref string rapport)
    {
        Texture2D tex = FinitionUI.TextureCercleSol(FinitionUI.dossierUI + "/Cercle Sol.png");
        string chemin = FinitionUI.dossierUI + "/M_Cercle Sol.mat";
        Shader shader = Shader.Find("Ambiance/Cercle Sol");
        if (shader == null)
        {
            rapport += "ATTENTION : shader Ambiance/Cercle Sol introuvable (Assets/Ambiance/CercleSol.shader)\n";
            return FinitionUI.MateriauUnlit(chemin, true, tex, style.accent);
        }

        Material m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, chemin);
        }
        m.shader = shader;
        m.shaderKeywords = new string[0];
        m.renderQueue = -1; // la file du shader (2480)
        m.SetTexture("_BaseMap", tex);
        Color c = style.accent;
        c.a = 1f;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Intensite", 0.8f); // disque plein : moins fort que l'ancien trait, sinon il delave le sol
        m.SetFloat("_Multiplicateur", 1f);
        m.SetFloat("_Opacite", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }
}
