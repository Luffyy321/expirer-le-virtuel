using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tools/Préparer les décors : transforme chaque .glb de Assets/Decor en prefab pret pour la scene
public static class PreparerDecors
{
    const string dossierDecor = "Assets/Decor";
    const float largeurSolVoulue = 14f;  // largeur minimum du sol apres agrandissement (en metres)
    const float rayonCentre = 3f;        // zone degagee au centre : 6 m de diametre
    const float tailleGrosObjet = 0.8f;  // au dessus de cette taille, un objet au centre est masque
    const float taillePlanteMax = 2.5f;  // au dessus, une plante ne bouge pas au vent (trop grosse)

    // on reconnait les objets grace au nom de leur materiau
    static string[] motsSol = { "island_grass", "sf_grass", "island_earth", "sf_earth" };
    static string[] motsSolDessus = { "island_grass", "sf_grass" };
    static string[] motsEau = { "water" };
    static string[] motsPlantes = { "grass", "tuft", "fern", "flower", "plant", "leaf", "leaves", "vine", "blossom", "bush", "moss", "lily" };
    static string[] motsArbres = { "tree" };
    static string[] motsVent = { "grass", "tuft", "fern", "flower", "plant", "leaf", "leaves", "vine", "blossom", "bush" };
    static string[] motsFlottants = { "lily" };
    static string[] motsBois = { "branch", "log" };
    // materiaux avec transparence (texture PNG, mode BLEND dans le .glb) : toujours en Alpha Clipping
    // sf_plants = les herbes du decor Nature
    static string[] motsAlphaClip = { "sf_plants" };
    const float seuilAlpha = 0.5f;

    [MenuItem("Tools/Préparer les décors")]
    static void Preparer()
    {
        Directory.CreateDirectory(dossierDecor + "/Prefabs");
        Directory.CreateDirectory(dossierDecor + "/Materiaux");
        AssetDatabase.Refresh();

        Material matParticules = CreerMateriauParticules();

        string rapport = "";
        foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { dossierDecor }))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            if (!chemin.ToLower().EndsWith(".glb")) continue;
            rapport += PreparerUnDecor(chemin, matParticules) + "\n";
        }

        File.WriteAllText(dossierDecor + "/Rapport decors.txt", rapport);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log(rapport);
    }

    static string PreparerUnDecor(string cheminGlb, Material matParticules)
    {
        string nomFichier = Path.GetFileNameWithoutExtension(cheminGlb);
        bool foret = nomFichier.Contains("enchanted");
        string nom = foret ? "Forêt enchantée" : (nomFichier.Contains("nature") ? "Nature" : nomFichier);

        string dossierMat = dossierDecor + "/Materiaux/" + nomFichier;
        Directory.CreateDirectory(dossierMat);
        AssetDatabase.Refresh();

        // on travaille dans une scene temporaire pour ne pas toucher a la scene ouverte
        Scene scene = EditorSceneManager.NewPreviewScene();
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(cheminGlb);
        GameObject modele = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
        PrefabUtility.UnpackPrefabInstance(modele, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

        GameObject racine = new GameObject(nom);
        SceneManager.MoveGameObjectToScene(racine, scene);
        modele.transform.SetParent(racine.transform, false);

        Renderer[] rendus = modele.GetComponentsInChildren<Renderer>(true);

        // 1. materiaux en URP/Lit
        Dictionary<Material, Material> convertis = new Dictionary<Material, Material>();
        foreach (Renderer r in rendus)
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                if (!convertis.ContainsKey(mats[i]))
                    convertis[mats[i]] = ConvertirMateriau(mats[i], dossierMat);
                mats[i] = convertis[mats[i]];
            }
            r.sharedMaterials = mats;
        }

        // 2. on agrandit pour avoir un sol assez large
        List<MeshFilter> sols = new List<MeshFilter>();
        foreach (Renderer r in rendus)
            if (NomContient(r, motsSolDessus) && r.GetComponent<MeshFilter>() != null)
                sols.Add(r.GetComponent<MeshFilter>());

        if (sols.Count == 0)
        {
            Debug.LogWarning(nom + " : sol non trouve, on prend le plus gros objet");
            sols.Add(PlusGrosMesh(rendus));
        }

        Bounds boiteSol = BoiteDe(sols);
        float largeur = Mathf.Min(boiteSol.size.x, boiteSol.size.z);
        float facteur = Mathf.Max(1f, largeurSolVoulue / largeur);
        modele.transform.localScale *= facteur;

        // 3. centre du sol en (0, 0, 0) : le decor sera pose sur le XR Origin
        boiteSol = BoiteDe(sols);
        Vector3 centre = boiteSol.center;
        float hauteurSol = HauteurSol(sols, centre.x, centre.z, boiteSol.max.y);
        modele.transform.position -= new Vector3(centre.x, hauteurSol, centre.z);

        // 4. on masque les gros objets au centre (arbres, rochers), on garde herbe et fleurs
        string masques = "";
        foreach (Renderer r in rendus)
        {
            if (NomContient(r, motsSol) || NomContient(r, motsEau)) continue;
            if (NomContient(r, motsPlantes) && !NomContient(r, motsArbres)) continue; // herbe, fleurs, fougeres : on garde

            Bounds b = r.bounds;
            float taille = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            float distance = new Vector2(b.center.x, b.center.z).magnitude;

            if (taille > tailleGrosObjet && distance < rayonCentre)
            {
                masques += "  - " + NomMateriau(r) + " (" + r.name + ", " + taille.ToString("0.0") + " m)\n";
                r.gameObject.SetActive(false);
            }
        }

        // 5. vie du decor
        VieDecor vie = racine.AddComponent<VieDecor>();
        List<Renderer> eaux = new List<Renderer>();
        foreach (Renderer r in rendus)
            if (NomContient(r, motsEau)) eaux.Add(r);

        List<Transform> plantes = new List<Transform>();
        List<Transform> flottants = new List<Transform>();
        string listeFlottants = "";

        foreach (Renderer r in rendus)
        {
            if (!r.gameObject.activeInHierarchy) continue;
            if (NomContient(r, motsSol) || NomContient(r, motsEau)) continue;

            Bounds b = r.bounds;
            float taille = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));

            if (NomContient(r, motsFlottants) || (NomContient(r, motsBois) && SurLEau(b, eaux)))
            {
                flottants.Add(AjouterPivot(r.transform, b.center));
                listeFlottants += "  - " + NomMateriau(r) + " (" + r.name + ")\n";
            }
            else if (NomContient(r, motsVent) && taille < taillePlanteMax)
            {
                // le pivot est a la base de la plante, pour qu'elle se balance depuis le sol
                plantes.Add(AjouterPivot(r.transform, new Vector3(b.center.x, b.min.y, b.center.z)));
            }
        }

        vie.plantes = plantes.ToArray();
        vie.eaux = eaux.ToArray();
        vie.flottants = flottants.ToArray();
        vie.particules = CreerParticules(racine.transform, foret, matParticules);

        // reglages adaptes a chaque decor
        if (foret)
        {
            vie.intensiteVent = 0.6f; // foret calme et protegee
            vie.angleVent = 3f;
            vie.vitesseVent = 0.9f;
        }
        else
        {
            vie.intensiteVent = 1f;
            vie.angleVent = 5f;
            vie.vitesseVent = 1.4f;
        }

        string cheminPrefab = dossierDecor + "/Prefabs/" + nom + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(racine, cheminPrefab);
        EditorSceneManager.ClosePreviewScene(scene);

        string rapport = "=== " + nom + " ===\n";
        rapport += "Agrandi x" + facteur.ToString("0.0") + ", sol de " + largeur * facteur + " m de large\n";
        rapport += plantes.Count + " plantes au vent, " + eaux.Count + " eau(x), " + flottants.Count + " flottant(s)\n";
        rapport += "Masques au centre :\n" + (masques == "" ? "  (rien)\n" : masques);
        rapport += "Flottants :\n" + (listeFlottants == "" ? "  (rien)\n" : listeFlottants);
        return rapport;
    }

    static Material ConvertirMateriau(Material src, string dossier)
    {
        string nom = src.name.Replace("/", "_").Replace(":", "_");
        string chemin = dossier + "/" + nom + ".mat";
        string n = nom.ToLower();

        Material m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, chemin);
        }
        else
        {
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
        }

        // couleur et textures (noms des proprietes de glTFast, puis ceux d'URP au cas ou)
        m.SetTexture("_BaseMap", LireTexture(src, "baseColorTexture", "_BaseMap", "_MainTex"));
        m.SetColor("_BaseColor", LireCouleur(src, Color.white, "baseColorFactor", "_BaseColor", "_Color"));

        Texture normale = LireTexture(src, "normalTexture", "_BumpMap");
        m.SetTexture("_BumpMap", normale);

        Color emission = LireCouleur(src, Color.black, "emissiveFactor", "_EmissionColor");
        m.SetTexture("_EmissionMap", LireTexture(src, "emissiveTexture", "_EmissionMap"));
        m.SetColor("_EmissionColor", emission);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

        m.SetFloat("_Metallic", LireFloat(src, 0f, "metallicFactor", "_Metallic"));
        float rugosite = LireFloat(src, 1f, "roughnessFactor");
        m.SetFloat("_Smoothness", Mathf.Min(0.6f, 1f - rugosite));

        bool plante = Contient(n, motsAlphaClip)
                      || (Contient(n, motsPlantes) && !Contient(n, motsSol) && !n.Contains("moss"));
        if (plante)
        {
            // herbes, fleurs, feuilles : on decoupe la transparence et on voit les deux faces
            // seuil fixe : les materiaux "BLEND" du .glb ont un alphaCutoff a 0, qui ne decoupe rien (bord noir)
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", seuilAlpha);
            m.SetFloat("_Cull", 0f);
        }
        else
        {
            m.SetFloat("_AlphaClip", 0f);
            m.SetFloat("_Cull", 2f);
        }

        m.SetFloat("_Surface", 0f); // opaque (les plantes "BLEND" passent en alpha clip, moins cher)

        if (Contient(n, motsEau))
            m.SetFloat("_Smoothness", 0.9f);

        BaseShaderGUI.SetMaterialKeywords(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Texture LireTexture(Material m, params string[] noms)
    {
        foreach (string nom in noms)
            if (m.HasProperty(nom) && m.GetTexture(nom) != null) return m.GetTexture(nom);
        return null;
    }

    static Color LireCouleur(Material m, Color defaut, params string[] noms)
    {
        foreach (string nom in noms)
            if (m.HasProperty(nom)) return m.GetColor(nom);
        return defaut;
    }

    static float LireFloat(Material m, float defaut, params string[] noms)
    {
        foreach (string nom in noms)
            if (m.HasProperty(nom)) return m.GetFloat(nom);
        return defaut;
    }

    static bool Contient(string texte, string[] mots)
    {
        foreach (string mot in mots)
            if (texte.Contains(mot)) return true;
        return false;
    }

    static string NomMateriau(Renderer r)
    {
        return r.sharedMaterial != null ? r.sharedMaterial.name : "";
    }

    static bool NomContient(Renderer r, string[] mots)
    {
        return Contient(NomMateriau(r).ToLower(), mots);
    }

    static MeshFilter PlusGrosMesh(Renderer[] rendus)
    {
        MeshFilter meilleur = null;
        float plusGros = 0f;
        foreach (Renderer r in rendus)
        {
            MeshFilter mf = r.GetComponent<MeshFilter>();
            float taille = r.bounds.size.x * r.bounds.size.z;
            if (mf != null && taille > plusGros)
            {
                plusGros = taille;
                meilleur = mf;
            }
        }
        return meilleur;
    }

    static Bounds BoiteDe(List<MeshFilter> sols)
    {
        Bounds b = sols[0].GetComponent<Renderer>().bounds;
        foreach (MeshFilter mf in sols)
            b.Encapsulate(mf.GetComponent<Renderer>().bounds);
        return b;
    }

    // hauteur du sol au centre : moyenne de quelques points autour, en lisant les triangles du mesh
    static float HauteurSol(List<MeshFilter> sols, float x, float z, float parDefaut)
    {
        List<Vector3> triangles = new List<Vector3>();
        foreach (MeshFilter mf in sols)
        {
            Vector3[] sommets = mf.sharedMesh.vertices;
            int[] indices = mf.sharedMesh.triangles;
            Matrix4x4 versMonde = mf.transform.localToWorldMatrix;
            foreach (int i in indices)
                triangles.Add(versMonde.MultiplyPoint3x4(sommets[i]));
        }

        float somme = 0f;
        int trouves = 0;
        for (int k = 0; k < 9; k++)
        {
            float px = x, pz = z;
            if (k > 0)
            {
                float angle = k * Mathf.PI / 4f;
                px += Mathf.Cos(angle);
                pz += Mathf.Sin(angle);
            }

            float h;
            if (HauteurAuPoint(triangles, px, pz, out h))
            {
                somme += h;
                trouves++;
            }
        }

        if (trouves == 0)
        {
            Debug.LogWarning("hauteur du sol non trouvee au centre, on prend le haut du sol");
            return parDefaut;
        }
        return somme / trouves;
    }

    static bool HauteurAuPoint(List<Vector3> tris, float x, float z, out float h)
    {
        h = float.MinValue;
        bool trouve = false;

        for (int i = 0; i < tris.Count; i += 3)
        {
            Vector3 a = tris[i], b = tris[i + 1], c = tris[i + 2];
            float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
            if (Mathf.Abs(d) < 0.0000001f) continue;

            float u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d;
            float v = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
            float w = 1f - u - v;
            if (u < 0f || v < 0f || w < 0f) continue;

            float y = u * a.y + v * b.y + w * c.y;
            if (y > h)
            {
                h = y;
                trouve = true;
            }
        }
        return trouve;
    }

    static bool SurLEau(Bounds b, List<Renderer> eaux)
    {
        foreach (Renderer eau in eaux)
        {
            Bounds e = eau.bounds;
            bool dessus = b.center.x > e.min.x && b.center.x < e.max.x && b.center.z > e.min.z && b.center.z < e.max.z;
            if (dessus && Mathf.Abs(b.min.y - e.max.y) < 0.3f) return true;
        }
        return false;
    }

    // ajoute un parent vide a l'endroit voulu, pour faire tourner l'objet autour de ce point
    static Transform AjouterPivot(Transform objet, Vector3 position)
    {
        GameObject pivot = new GameObject("Pivot " + objet.name);
        pivot.transform.SetParent(objet.parent, false);
        pivot.transform.position = position;
        objet.SetParent(pivot.transform, true);
        return pivot.transform;
    }

    static ParticleSystem CreerParticules(Transform parent, bool lucioles, Material mat)
    {
        GameObject go = new GameObject(lucioles ? "Lucioles" : "Pollen");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 1.3f, 0f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0f;

        ParticleSystem.EmissionModule emission = ps.emission;
        ParticleSystem.ShapeModule forme = ps.shape;
        forme.shapeType = ParticleSystemShapeType.Box;

        ParticleSystem.NoiseModule bruit = ps.noise;
        bruit.enabled = true;
        bruit.quality = ParticleSystemNoiseQuality.Low;

        Gradient fondu = new Gradient();
        if (lucioles)
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 1f, 0.4f), new Color(1f, 0.85f, 0.35f));
            main.maxParticles = 60;
            emission.rateOverTime = 7f;
            forme.scale = new Vector3(12f, 2.5f, 12f);
            bruit.strength = 0.2f;
            bruit.frequency = 0.4f;

            // les lucioles s'allument et s'eteignent
            fondu.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.2f, 0.45f),
                        new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        }
        else
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.025f);
            main.startColor = new Color(1f, 0.95f, 0.8f, 0.6f);
            main.maxParticles = 120;
            emission.rateOverTime = 10f;
            forme.scale = new Vector3(12f, 3f, 12f);
            bruit.strength = 0.1f;
            bruit.frequency = 0.2f;

            fondu.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        }

        ParticleSystem.ColorOverLifetimeModule couleur = ps.colorOverLifetime;
        couleur.enabled = true;
        couleur.color = fondu;

        ParticleSystemRenderer rendu = go.GetComponent<ParticleSystemRenderer>();
        rendu.sharedMaterial = mat;
        rendu.renderMode = ParticleSystemRenderMode.Billboard;

        ps.Play();
        return ps;
    }

    // petit point lumineux flou, en additif
    static Material CreerMateriauParticules()
    {
        string cheminTexture = dossierDecor + "/Particule.png";
        int taille = 64;
        Texture2D tex = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
        for (int y = 0; y < taille; y++)
        {
            for (int x = 0; x < taille; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(taille / 2f, taille / 2f)) / (taille / 2f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        }
        File.WriteAllBytes(cheminTexture, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(cheminTexture);

        TextureImporter importeur = (TextureImporter)AssetImporter.GetAtPath(cheminTexture);
        importeur.alphaIsTransparency = true;
        importeur.mipmapEnabled = false;
        importeur.SaveAndReimport();

        string cheminMat = dossierDecor + "/Materiaux/M_Particules.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(cheminMat);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(m, cheminMat);
        }

        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(cheminTexture));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f); // transparent
        m.SetFloat("_Blend", 2f);   // additif
        BaseShaderGUI.SetMaterialKeywords(m);
        EditorUtility.SetDirty(m);
        return m;
    }
}
