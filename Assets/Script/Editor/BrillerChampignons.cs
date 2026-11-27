using UnityEditor;
using UnityEngine;

// Tools/Faire briller les champignons (appele aussi par Tools/Créer le menu)
// les materiaux des champignons de la Foret ont l'emission activee, mais leur texture d'emission (venue du .glb)
// est presque noire : ils ne brillent pas. On remplace l'emission par leur propre couleur :
//   texture d'emission = texture de couleur, couleur d'emission = couleur de base, case Emission activee
// l'ancienne texture et l'ancienne couleur sont ecrites dans la console (pour revenir en arriere a la main)
// EffetsDecor fait ensuite varier cette lueur avec la respiration
public static class BrillerChampignons
{
    const string dossier = "Assets/Decor/Materiaux";
    static readonly string[] mots = { "mushroom", "shroom", "champi" };
    const int version = 1; // un materiau deja traite porte l'etiquette "BrilleRespiration"

    [MenuItem("Tools/Faire briller les champignons")]
    static void Menu()
    {
        Debug.Log(Appliquer(true));
    }

    // force = true : retraite aussi les materiaux deja faits
    public static string Appliquer(bool force)
    {
        string rapport = "=== Champignons lumineux ===\n";
        int modifies = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { dossier }))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m == null || !EstChampignon(m.name) || !m.HasProperty("_EmissionColor")) continue;
            if (!force && m.GetTag("BrilleRespiration", false) == version.ToString()) continue;

            Texture ancienneTexture = m.HasProperty("_EmissionMap") ? m.GetTexture("_EmissionMap") : null;
            Color ancienneCouleur = m.GetColor("_EmissionColor");
            Texture baseMap = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
            Color baseCouleur = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;

            Undo.RecordObject(m, "Faire briller les champignons");
            if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", baseMap);
            baseCouleur.a = 1f;
            m.SetColor("_EmissionColor", baseCouleur);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetOverrideTag("BrilleRespiration", version.ToString());
            EditorUtility.SetDirty(m);
            modifies++;

            rapport += "  " + m.name + " : émission = couleur de base " + Couleur(baseCouleur)
                     + " + texture « " + (baseMap != null ? baseMap.name : "aucune") + " »"
                     + "  (avant : " + Couleur(ancienneCouleur) + ", texture « " + (ancienneTexture != null ? ancienneTexture.name : "aucune") + " »)\n";
        }
        if (modifies > 0) AssetDatabase.SaveAssets();
        rapport += modifies > 0 ? modifies + " matériau(x) modifié(s) dans " + dossier : "champignons déjà lumineux (rien à changer)";
        return rapport;
    }

    static bool EstChampignon(string nom)
    {
        nom = nom.ToLower();
        foreach (string m in mots) if (nom.Contains(m)) return true;
        return false;
    }

    static string Couleur(Color c)
    {
        return c.r.ToString("0.00") + "/" + c.g.ToString("0.00") + "/" + c.b.ToString("0.00");
    }
}
