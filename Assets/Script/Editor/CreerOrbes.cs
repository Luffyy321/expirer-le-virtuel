using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools/Créer les orbes : un prefab de sphere lumineuse, ajoute a la liste d'objets du CerclePierres
public static class CreerOrbes
{
    const string cheminPrefab = "Assets/Prefabs/Orbe.prefab";
    const string cheminMat = "Assets/Materials/M_Orbe.mat";

    [MenuItem("Tools/Créer les orbes")]
    static void Creer()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(cheminMat);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, cheminMat);
        }
        mat.SetColor("_BaseColor", new Color(0.9f, 0.95f, 1f));
        mat.SetFloat("_Smoothness", 0.85f);
        mat.SetColor("_EmissionColor", Color.white); // remplacee par CerclePierres pendant l'exercice
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        BaseShaderGUI.SetMaterialKeywords(mat);
        EditorUtility.SetDirty(mat);

        GameObject orbe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orbe.name = "Orbe";
        Object.DestroyImmediate(orbe.GetComponent<Collider>());
        orbe.transform.localScale = Vector3.one * 0.16f;
        orbe.GetComponent<Renderer>().sharedMaterial = mat;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(orbe, cheminPrefab);
        Object.DestroyImmediate(orbe);
        AssetDatabase.SaveAssets();

        // on l'ajoute a la liste du CerclePierres de la scene ouverte, s'il n'y est pas deja
        CerclePierres cercle = Object.FindFirstObjectByType<CerclePierres>();
        if (cercle == null)
        {
            Debug.Log("Orbe créé : " + cheminPrefab + " (pas de CerclePierres dans la scène)");
            return;
        }

        if (ArrayUtility.Contains(cercle.prefabsObjets, prefab))
        {
            Debug.Log("Orbe mis à jour, déjà dans la liste du CerclePierres");
            return;
        }

        Undo.RecordObject(cercle, "Ajouter l'orbe");
        GameObject[] liste = cercle.prefabsObjets;
        ArrayUtility.Add(ref liste, prefab);
        cercle.prefabsObjets = liste;
        EditorUtility.SetDirty(cercle);
        EditorSceneManager.MarkSceneDirty(cercle.gameObject.scene);
        Debug.Log("Orbe créé et ajouté au CerclePierres. Pense à sauvegarder la scène.");
    }
}
