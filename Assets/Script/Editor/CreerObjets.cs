using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools/Créer les objets placeholders : lanterne, pierre runique, lotus en primitives assemblees,
// chacun dans son prefab (Assets/Prefabs/Objets/), ajoutes a la liste du cercle avec leurs noms
// pour changer de modele plus tard : ouvre le prefab et remplace l'enfant "Modele", le code ne change pas
// un prefab deja la n'est jamais ecrase (tes modeles sont gardes si tu relances)
// les materiaux avec emission brillent au rythme du souffle (CerclePierres), les autres restent tels quels
public static class CreerObjets
{
    const string dossier = "Assets/Prefabs/Objets";
    const string dossierMat = dossier + "/Materiaux";

    [MenuItem("Tools/Créer les objets placeholders")]
    static void Creer()
    {
        Directory.CreateDirectory(dossierMat);
        AssetDatabase.Refresh();
        string rapport = "=== Objets placeholders ===\n";

        List<GameObject> crees = new List<GameObject>
        {
            Prefab("Lanterne", Lanterne, ref rapport),
            Prefab("Pierre runique", PierreRunique, ref rapport),
            Prefab("Lotus", Lotus, ref rapport),
        };

        CerclePierres cercle = Object.FindAnyObjectByType<CerclePierres>(FindObjectsInactive.Include);
        if (cercle == null)
        {
            Debug.Log(rapport + "ATTENTION : pas de CerclePierres dans la scène, les prefabs ne sont pas ajoutés au cercle");
            return;
        }

        Undo.RecordObject(cercle, "Créer les objets");
        List<GameObject> liste = new List<GameObject>();
        if (cercle.prefabsObjets != null)
            foreach (GameObject g in cercle.prefabsObjets) if (g != null) liste.Add(g);
        foreach (GameObject g in crees)
            if (g != null && !liste.Contains(g)) liste.Add(g);
        cercle.prefabsObjets = liste.ToArray();

        // noms, libelles et accord, dans le meme ordre (les noms deja remplis sont gardes)
        RealignerNoms(cercle);
        rapport += FinitionUI.NommerObjets(cercle);

        EditorUtility.SetDirty(cercle);
        EditorSceneManager.MarkSceneDirty(cercle.gameObject.scene);
        Debug.Log(rapport + cercle.prefabsObjets.Length + " objets dans le cercle. Relance Tools/Créer le menu pour les boutons, puis sauvegarde la scène.");
    }

    // si des objets ont ete retires de la liste, les noms ne correspondent plus : on les recalcule
    static void RealignerNoms(CerclePierres cercle)
    {
        int n = cercle.prefabsObjets.Length;
        if (cercle.nomsObjets != null && cercle.nomsObjets.Length > n)
        {
            cercle.nomsObjets = null;
            cercle.labelsObjets = null;
            cercle.femininObjets = null;
            cercle.deboutObjets = null;
        }
    }

    delegate void Construire(Transform modele);

    static GameObject Prefab(string nom, Construire construire, ref string rapport)
    {
        string chemin = dossier + "/" + nom + ".prefab";
        GameObject existant = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
        if (existant != null)
        {
            rapport += "gardé (déjà là) : " + chemin + "\n";
            return existant;
        }

        GameObject racine = new GameObject(nom);
        GameObject modele = new GameObject("Modele"); // a remplacer par le vrai modele plus tard
        modele.transform.SetParent(racine.transform, false);
        construire(modele.transform);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(racine, chemin);
        Object.DestroyImmediate(racine);
        rapport += "créé : " + chemin + "\n";
        return prefab;
    }

    // ------------------------------------------------------------ lanterne (~16 cm)
    static void Lanterne(Transform m)
    {
        Material verre = Mat("Lanterne verre", new Color(1f, 0.72f, 0.38f), 0.6f, new Color(1f, 0.55f, 0.2f));
        Material metal = Mat("Lanterne metal", new Color(0.16f, 0.13f, 0.11f), 0.5f);

        Piece(PrimitiveType.Cylinder, "Verre", m, verre, new Vector3(0f, 0f, 0f), new Vector3(0.06f, 0.045f, 0.06f));
        Piece(PrimitiveType.Cylinder, "Socle", m, metal, new Vector3(0f, -0.05f, 0f), new Vector3(0.075f, 0.006f, 0.075f));
        Piece(PrimitiveType.Cylinder, "Chapeau", m, metal, new Vector3(0f, 0.05f, 0f), new Vector3(0.075f, 0.006f, 0.075f));
        Piece(PrimitiveType.Sphere, "Toit", m, metal, new Vector3(0f, 0.058f, 0f), new Vector3(0.055f, 0.025f, 0.055f));
        // quatre montants fins autour du verre
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI / 2f + Mathf.PI / 4f;
            Piece(PrimitiveType.Cube, "Montant " + i, m, metal,
                  new Vector3(Mathf.Cos(a) * 0.031f, 0f, Mathf.Sin(a) * 0.031f), new Vector3(0.005f, 0.095f, 0.005f));
        }

        // anse : un anneau debout au-dessus du toit
        GameObject anse = new GameObject("Anse", typeof(MeshFilter), typeof(MeshRenderer));
        anse.transform.SetParent(m, false);
        anse.transform.localPosition = new Vector3(0f, 0.085f, 0f);
        anse.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        anse.GetComponent<MeshFilter>().sharedMesh = FinitionUI.MaillageAnneau(dossierMat + "/Anse.asset", 0.018f, 0.0025f);
        anse.GetComponent<MeshRenderer>().sharedMaterial = metal;
    }

    // ------------------------------------------------------------ pierre runique (~14 cm)
    static void PierreRunique(Transform m)
    {
        Material pierre = Mat("Pierre runique", new Color(0.40f, 0.44f, 0.50f), 0.2f);
        Material rune = Mat("Rune", new Color(0.3f, 0.95f, 0.85f), 0.5f, new Color(0.25f, 1f, 0.85f));

        Piece(PrimitiveType.Sphere, "Dalle", m, pierre, Vector3.zero, new Vector3(0.095f, 0.14f, 0.045f));

        // une rune simple (trait vertical + deux branches), gravee sur les deux faces
        foreach (float cote in new[] { -1f, 1f })
        {
            float z = cote * 0.019f;
            Piece(PrimitiveType.Cube, "Rune tronc", m, rune, new Vector3(0f, 0f, z), new Vector3(0.006f, 0.07f, 0.008f));
            Piece(PrimitiveType.Cube, "Rune branche G", m, rune, new Vector3(-0.012f, 0.02f, z), new Vector3(0.006f, 0.032f, 0.008f),
                  Quaternion.Euler(0f, 0f, -40f));
            Piece(PrimitiveType.Cube, "Rune branche D", m, rune, new Vector3(0.012f, 0.02f, z), new Vector3(0.006f, 0.032f, 0.008f),
                  Quaternion.Euler(0f, 0f, 40f));
        }
    }

    // ------------------------------------------------------------ lotus (~14 cm de large)
    static void Lotus(Transform m)
    {
        Material petale = Mat("Lotus petale", new Color(1f, 0.62f, 0.76f), 0.35f);
        Material petaleClair = Mat("Lotus petale clair", new Color(1f, 0.80f, 0.88f), 0.35f);
        Material coeur = Mat("Lotus coeur", new Color(1f, 0.82f, 0.35f), 0.4f, new Color(1f, 0.7f, 0.25f));
        Material feuille = Mat("Lotus feuille", new Color(0.28f, 0.52f, 0.36f), 0.3f);

        Piece(PrimitiveType.Cylinder, "Feuille", m, feuille, new Vector3(0f, -0.012f, 0f), new Vector3(0.14f, 0.002f, 0.14f));

        Couronne(m, petale, 8, 0.032f, -30f, new Vector3(0.03f, 0.012f, 0.07f), 0f);
        Couronne(m, petaleClair, 6, 0.016f, -60f, new Vector3(0.022f, 0.01f, 0.05f), 0.012f);

        Piece(PrimitiveType.Sphere, "Coeur", m, coeur, new Vector3(0f, 0.012f, 0f), Vector3.one * 0.024f);
    }

    // une couronne de petales qui partent du centre, pointe relevee
    static void Couronne(Transform m, Material mat, int nombre, float rayon, float inclinaison, Vector3 taille, float hauteur)
    {
        for (int i = 0; i < nombre; i++)
        {
            float angle = i * 360f / nombre + (nombre == 6 ? 30f : 0f);
            Quaternion r = Quaternion.Euler(0f, angle, 0f);
            Vector3 position = r * new Vector3(0f, hauteur, rayon);
            Piece(PrimitiveType.Sphere, "Petale " + i, m, mat, position, taille, r * Quaternion.Euler(inclinaison, 0f, 0f));
        }
    }

    // ------------------------------------------------------------ outils

    static GameObject Piece(PrimitiveType type, string nom, Transform parent, Material mat, Vector3 position, Vector3 echelle)
    {
        return Piece(type, nom, parent, mat, position, echelle, Quaternion.identity);
    }

    static GameObject Piece(PrimitiveType type, string nom, Transform parent, Material mat, Vector3 position, Vector3 echelle, Quaternion rotation)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = nom;
        Object.DestroyImmediate(go.GetComponent<Collider>()); // les objets du cercle ne se touchent pas
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = rotation;
        go.transform.localScale = echelle;
        Renderer r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go;
    }

    // URP Lit ; avec une emission = cette partie brille avec le souffle
    static Material Mat(string nom, Color couleur, float lisse, Color? emission = null)
    {
        string chemin = dossierMat + "/M_" + nom + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (mat != null) return mat;

        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", couleur);
        mat.SetFloat("_Smoothness", lisse);
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        AssetDatabase.CreateAsset(mat, chemin);
        return mat;
    }
}
