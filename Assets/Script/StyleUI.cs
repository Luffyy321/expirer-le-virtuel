using TMPro;
using UnityEngine;

// le style commun a toute l'interface : couleurs, polices, durees d'animation
// cree par Tools/Créer le menu dans Assets/UI/Style UI.asset, a regler dans l'Inspector
// la couleur d'accent suit le decor : AmbianceDecor la change avec le preset (accentUI)
[CreateAssetMenu(fileName = "Style UI", menuName = "Ambiance/Style de l'interface")]
public class StyleUI : ScriptableObject
{
    [Header("Couleurs")]
    public Color fond = new Color(0.07f, 0.08f, 0.11f, 0.82f);       // fond du panneau
    public Color surface = new Color(1f, 1f, 1f, 0.07f);             // boutons, pistes des sliders
    public Color surfaceSurvol = new Color(1f, 1f, 1f, 0.16f);
    public Color surfaceAppui = new Color(1f, 1f, 1f, 0.03f);
    public Color texte = new Color(0.93f, 0.95f, 1f, 1f);
    public Color texteDoux = new Color(0.93f, 0.95f, 1f, 0.6f);      // icones, libelles secondaires
    public Color texteSurAccent = new Color(0.07f, 0.08f, 0.11f, 1f); // texte du choix actuel
    public Color accent = new Color(0.55f, 0.75f, 1f, 1f);           // si aucun decor n'a encore donne le sien

    [Header("Polices")]
    public TMP_FontAsset police;      // texte courant
    public TMP_FontAsset policeTitre; // titres, tuto

    [Header("Animations (secondes)")]
    public float dureeFondu = 0.5f;    // texte du tuto
    public float dureePanneau = 0.25f; // ouverture / fermeture du panneau
    public float dureeSurvol = 0.12f;  // survol des boutons et sliders
    [Range(0.5f, 1f)] public float echellePanneauFerme = 0.92f;

    // ---- accent du decor (valeur partagee pendant le jeu, pas sauvegardee dans l'asset) ----
    static bool accentRegle = false;
    static Color accentDecor;

    public static void ReglerAccent(Color c)
    {
        accentDecor = c;
        accentRegle = true;
    }

    public Color Accent()
    {
        return accentRegle ? accentDecor : accent;
    }

    // ---- style par defaut si un composant n'a pas de style relie ----
    static StyleUI parDefaut;

    public static StyleUI Ou(StyleUI style)
    {
        if (style != null) return style;
        if (parDefaut == null)
        {
            parDefaut = CreateInstance<StyleUI>();
            parDefaut.hideFlags = HideFlags.HideAndDontSave;
        }
        return parDefaut;
    }

    // courbe douce pour toutes les animations : demarre vite, finit en douceur
    public static float Adoucir(float t)
    {
        t = Mathf.Clamp01(t);
        float u = 1f - t;
        return 1f - u * u * u;
    }

    // pour les couleurs qui suivent un etat (survol...) : rapproche "actuel" de "cible" en environ "duree" secondes
    public static Color Suivre(Color actuel, Color cible, float duree)
    {
        if (duree <= 0f) return cible;
        return Color.Lerp(actuel, cible, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 4f / duree));
    }

    public static float Suivre(float actuel, float cible, float duree)
    {
        if (duree <= 0f) return cible;
        return Mathf.Lerp(actuel, cible, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 4f / duree));
    }
}
