using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.UI;

// Tools/Finition du tuto : texte du tuto lisible en VR (police, contour, taille, distance), fondu,
// noms des objets ("les cristaux"...), couleur d'accent de chaque decor
// + les outils communs de l'interface utilises par Tools/Créer le menu :
//   style, icones et sprites dessines par script, anneau du bouton, materiaux
public static class FinitionUI
{
    public const string dossierUI = "Assets/UI";
    public const string dossierIcones = dossierUI + "/Icones";
    const string cheminStyle = dossierUI + "/Style UI.asset";
    const string cheminMatTuto = dossierUI + "/M_Texte Tuto.mat";

    public static readonly Color accentNature = new Color(1f, 0.78f, 0.6f);   // peche, comme l'horizon du crepuscule
    public static readonly Color accentForet = new Color(0.6f, 0.78f, 1f);    // bleu lune

    // texte du tuto : plus pres que le cercle des pierres (1,35 m au plus pres) pour ne jamais passer derriere
    static readonly Vector3 positionTuto = new Vector3(0f, -0.2f, 1.2f); // par rapport a la tete, en metres
    const float hauteurMajusculesTuto = 0.032f; // en metres : environ 1,5 degre a 1,2 m, confortable a lire
    const float largeurTuto = 0.8f;             // en metres : la phrase passe sur 2 lignes, sans tourner la tete
    const float hauteurTuto = 0.3f;

    [MenuItem("Tools/Finition du tuto")]
    static void Menu()
    {
        FinirTuto();
    }

    // ---------------------------------------------------------------- tuto

    public static void FinirTuto()
    {
        string rapport = "=== Finition du tuto ===\n";
        StyleUI style = ChargerStyle();

        CerclePierres cercle = Object.FindFirstObjectByType<CerclePierres>(FindObjectsInactive.Include);
        if (cercle != null) rapport += NommerObjets(cercle);
        rapport += AccentsDesDecors();

        TutoRespiration tuto = Object.FindFirstObjectByType<TutoRespiration>(FindObjectsInactive.Include);
        if (tuto == null || tuto.texte == null)
        {
            Debug.Log(rapport + "ATTENTION : pas de TutoRespiration avec un texte dans la scène");
            return;
        }

        Undo.RecordObject(tuto, "Finition du tuto");
        tuto.cercle = cercle;
        ConvertirTextes(tuto, ref rapport);

        // texte : police du style, contour + ombre douce, centre, taille confortable
        TMP_Text texte = tuto.texte;
        Canvas canvas = texte.canvas;
        float echelle = canvas != null ? canvas.transform.lossyScale.y : texte.transform.lossyScale.y;
        if (echelle <= 0f) echelle = 0.002f;

        Undo.RecordObject(texte, "Finition du tuto");
        if (style.policeTitre != null) texte.font = style.policeTitre;
        Material mat = MateriauTexteTuto(texte.font);
        if (mat != null) texte.fontSharedMaterial = mat;
        texte.fontSize = hauteurMajusculesTuto / 0.7f / echelle; // les majuscules font ~70 % de la taille de police
        texte.enableAutoSizing = false;
        texte.alignment = TextAlignmentOptions.Center;
        texte.textWrappingMode = TextWrappingModes.Normal;
        texte.color = style.texte;
        texte.raycastTarget = false;
        texte.UpdateMeshPadding();

        RectTransform rt = texte.rectTransform;
        Undo.RecordObject(rt, "Finition du tuto");
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(largeurTuto, hauteurTuto) / echelle;
        rt.anchoredPosition = Vector2.zero;

        // fondu
        if (texte.GetComponent<CanvasGroup>() == null) Undo.AddComponent<CanvasGroup>(texte.gameObject);
        TexteTuto affichage = texte.GetComponent<TexteTuto>();
        if (affichage == null) affichage = Undo.AddComponent<TexteTuto>(texte.gameObject);
        Undo.RecordObject(affichage, "Finition du tuto");
        affichage.style = style;
        tuto.affichage = affichage;
        EditorUtility.SetDirty(affichage);

        // distance : le Canvas suit la tete avec un LazyFollow
        if (canvas != null)
        {
            LazyFollow suivi = canvas.GetComponent<LazyFollow>();
            if (suivi != null)
            {
                SerializedObject so = new SerializedObject(suivi);
                so.FindProperty("m_TargetOffset").vector3Value = positionTuto;
                so.ApplyModifiedProperties();
                rapport += "texte placé à " + positionTuto.z + " m devant, " + (-positionTuto.y) + " m sous les yeux\n";
            }
            else rapport += "ATTENTION : pas de LazyFollow sur " + canvas.name + ", le texte reste où il est\n";
        }

        EditorUtility.SetDirty(texte);
        EditorUtility.SetDirty(tuto);
        EditorSceneManager.MarkSceneDirty(tuto.gameObject.scene);
        Debug.Log(rapport + "texte du tuto : " + texte.font.name + ", " + texte.fontSize.ToString("0") + " pt, contour + ombre, fondu "
                  + style.dureeFondu + " s. Pense à sauvegarder la scène.");
    }

    // introduction + mots de phase ("Maintiens" a la place de "Attends") : remis une seule fois
    static void ConvertirTextes(TutoRespiration tuto, ref string rapport)
    {
        rapport += tuto.MettreAJourTextes() ? "textes du tuto : introduction + mots de phase\n" : "textes du tuto : déjà prêts\n";
    }

    // contour fin sombre + ombre douce autour des lettres : lisible sur le ciel clair comme sur la foret
    static Material MateriauTexteTuto(TMP_FontAsset police)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(cheminMatTuto);
        if (mat != null) return mat;
        if (police == null || police.material == null) return null;

        mat = new Material(police.material);
        Shader mobile = Shader.Find("TextMeshPro/Mobile/Distance Field"); // plus leger sur casque
        if (mobile != null) mat.shader = mobile;

        mat.EnableKeyword("OUTLINE_ON");
        mat.SetColor("_OutlineColor", new Color(0.03f, 0.04f, 0.07f, 0.9f));
        mat.SetFloat("_OutlineWidth", 0.12f);
        mat.SetFloat("_OutlineSoftness", 0.05f);

        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.45f));
        mat.SetFloat("_UnderlayOffsetX", 0f);
        mat.SetFloat("_UnderlayOffsetY", -0.15f);
        mat.SetFloat("_UnderlayDilate", 0.35f);
        mat.SetFloat("_UnderlaySoftness", 0.6f);

        AssetDatabase.CreateAsset(mat, cheminMatTuto);
        return mat;
    }

    // ---------------------------------------------------------------- noms des objets et accents

    public static string NommerObjets(CerclePierres cercle)
    {
        int n = cercle.prefabsObjets != null ? cercle.prefabsObjets.Length : 0;
        Undo.RecordObject(cercle, "Noms des objets");
        cercle.nomsObjets = Redimensionner(cercle.nomsObjets, n);
        cercle.labelsObjets = Redimensionner(cercle.labelsObjets, n);
        int ancienFeminin = cercle.femininObjets != null ? cercle.femininObjets.Length : 0;
        bool[] feminin = new bool[n];
        for (int i = 0; i < n && i < ancienFeminin; i++) feminin[i] = cercle.femininObjets[i];
        int ancienDebout = cercle.deboutObjets != null ? cercle.deboutObjets.Length : 0;
        bool[] debout = new bool[n];
        for (int i = 0; i < n && i < ancienDebout; i++) debout[i] = cercle.deboutObjets[i];

        string rapport = "";
        for (int i = 0; i < n; i++)
        {
            string nomPrefab = cercle.prefabsObjets[i] != null ? cercle.prefabsObjets[i].name : "";
            Deviner(nomPrefab, out string pluriel, out string label, out bool fem);
            bool nouveau = string.IsNullOrEmpty(cercle.nomsObjets[i]);
            if (nouveau) cercle.nomsObjets[i] = pluriel;
            if (string.IsNullOrEmpty(cercle.labelsObjets[i])) cercle.labelsObjets[i] = label;
            if (nouveau || i >= ancienFeminin) feminin[i] = fem;
            // une fois rempli, "garder debout" n'est plus touche : tu peux le changer dans l'Inspector
            if (i >= ancienDebout) debout[i] = GarderDebout(nomPrefab);
            rapport += "objet " + nomPrefab + " : « " + cercle.nomsObjets[i] + " » / bouton « " + cercle.labelsObjets[i] + " »"
                       + (debout[i] ? " / debout" : "") + "\n";
        }
        cercle.femininObjets = feminin;
        cercle.deboutObjets = debout;
        EditorUtility.SetDirty(cercle);
        return rapport;
    }

    // lanternes, lotus, pierres runiques : restent droits ; cristaux et orbes : rotation libre
    static bool GarderDebout(string nomPrefab)
    {
        string n = nomPrefab.ToLower();
        return n.Contains("lantern") || n.Contains("lotus") || n.Contains("run");
    }

    static void Deviner(string nom, out string pluriel, out string label, out bool feminin)
    {
        string n = nom.ToLower();
        feminin = false;
        if (n.Contains("cryst") || n.Contains("crist")) { pluriel = "les cristaux"; label = "Cristaux"; }
        else if (n.Contains("orb")) { pluriel = "les orbes"; label = "Orbes"; }
        else if (n.Contains("lantern")) { pluriel = "les lanternes"; label = "Lanternes"; feminin = true; }
        else if (n.Contains("run")) { pluriel = "les pierres runiques"; label = "Runes"; feminin = true; }
        else if (n.Contains("lotus")) { pluriel = "les lotus"; label = "Lotus"; }
        else if (n.Contains("pierre") || n.Contains("stone") || n.Contains("rock")) { pluriel = "les pierres"; label = "Pierres"; feminin = true; }
        else if (n.Contains("lumi") || n.Contains("light")) { pluriel = "les lumières"; label = "Lumières"; feminin = true; }
        else { pluriel = "les " + n; label = nom; }
    }

    static string[] Redimensionner(string[] t, int n)
    {
        string[] r = new string[n];
        for (int i = 0; i < n; i++) r[i] = t != null && i < t.Length ? t[i] : "";
        return r;
    }

    // la foret recoit un accent bleu (les presets deja crees ont le peche par defaut)
    static string AccentsDesDecors()
    {
        string rapport = "";
        foreach (string guid in AssetDatabase.FindAssets("t:PresetAmbiance"))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            PresetAmbiance p = AssetDatabase.LoadAssetAtPath<PresetAmbiance>(chemin);
            if (p == null) continue;
            bool foret = p.name.ToLower().Contains("for");
            if (foret && Proche(p.accentUI, accentNature))
            {
                Undo.RecordObject(p, "Accent du décor");
                p.accentUI = accentForet;
                EditorUtility.SetDirty(p);
                rapport += "accent de " + p.name + " : bleu lune\n";
            }
        }
        AssetDatabase.SaveAssets();
        return rapport;
    }

    static bool Proche(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.01f;
    }

    // ---------------------------------------------------------------- style

    public static StyleUI ChargerStyle()
    {
        Directory.CreateDirectory(dossierUI);
        StyleUI style = AssetDatabase.LoadAssetAtPath<StyleUI>(cheminStyle);
        if (style == null)
        {
            style = ScriptableObject.CreateInstance<StyleUI>();
            AssetDatabase.CreateAsset(style, cheminStyle);
        }
        if (style.police == null) style.police = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/IBMPlexSans-Regular SDF.asset");
        if (style.policeTitre == null) style.policeTitre = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/IBMPlexSans-SemiBold SDF.asset");
        if (style.police == null) style.police = TMP_Settings.defaultFontAsset;
        if (style.policeTitre == null) style.policeTitre = style.police;
        EditorUtility.SetDirty(style);
        AssetDatabase.SaveAssets();
        return style;
    }

    // ---------------------------------------------------------------- sprites

    // rectangle arrondi (rond si rayon = taille / 2), decoupe en 9 pour s'etirer sans deformer les coins
    // epaisseur > 0 : seulement le contour
    public static Sprite SpriteArrondi(string chemin, int taille, int rayon, float epaisseur = 0f)
    {
        Texture2D tex = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
        float demi = taille / 2f;
        for (int y = 0; y < taille; y++)
        {
            for (int x = 0; x < taille; x++)
            {
                float qx = Mathf.Abs(x + 0.5f - demi) - (demi - rayon);
                float qy = Mathf.Abs(y + 0.5f - demi) - (demi - rayon);
                float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - rayon;
                float a = Mathf.Clamp01(0.5f - d);
                if (epaisseur > 0f) a *= Mathf.Clamp01(0.5f + d + epaisseur);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        int bord = Mathf.Min(rayon, taille / 2 - 1);
        return Enregistrer(tex, chemin, new Vector4(bord, bord, bord, bord), false);
    }

    // halo rond tres doux (pour la lueur du bouton)
    public static Texture2D TextureHalo(string chemin)
    {
        const int taille = 128;
        Texture2D tex = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
        for (int y = 0; y < taille; y++)
        {
            for (int x = 0; x < taille; x++)
            {
                float r = new Vector2(x + 0.5f - taille / 2f, y + 0.5f - taille / 2f).magnitude / (taille / 2f);
                float a = Mathf.Clamp01(1f - r);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        }
        Enregistrer(tex, chemin, Vector4.zero, true);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
    }

    // disque de lumiere doux pour le sol : plein au centre, fondu jusqu'au rayon 0,9 de la texture
    // petale : une ellipse pointue aux bords doux, un peu plus claire au centre
    public static Texture2D TexturePetale(string chemin)
    {
        const int taille = 64;
        Texture2D tex = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
        for (int y = 0; y < taille; y++)
            for (int x = 0; x < taille; x++)
            {
                float u = (x + 0.5f) / taille * 2f - 1f, v = (y + 0.5f) / taille * 2f - 1f;
                float largeur = 0.55f * (1f - v * v * 0.6f) * (1f - Mathf.Max(0f, v) * 0.35f); // plus pointu en haut
                float d = Mathf.Sqrt(u * u / (largeur * largeur) + v * v / 0.85f);
                float a = 1f - Mathf.SmoothStep(0.85f, 1f, d);
                float clair = Mathf.Lerp(1f, 0.85f, d);
                tex.SetPixel(x, y, new Color(clair, clair, clair, a));
            }
        Enregistrer(tex, chemin, Vector4.zero, true);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
    }

    public static Texture2D TextureCercleSol(string chemin)
    {
        const int taille = 256;
        Texture2D tex = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
        for (int y = 0; y < taille; y++)
        {
            for (int x = 0; x < taille; x++)
            {
                float r = new Vector2(x + 0.5f - taille / 2f, y + 0.5f - taille / 2f).magnitude / (taille / 2f);
                // disque plein et doux : lumineux au centre, s'efface vers le bord (aucun anneau)
                float u = r / 0.9f;
                float a = Mathf.Exp(-2.2f * u * u);                            // degrade radial
                a *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1.05f, u)); // bord tres fondu
                if (r > 0.995f) a = 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        Enregistrer(tex, chemin, Vector4.zero, true);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
    }

    static Sprite Enregistrer(Texture2D tex, string chemin, Vector4 bords, bool mipmaps)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(chemin));
        File.WriteAllBytes(chemin, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(chemin);

        TextureImporter importeur = (TextureImporter)AssetImporter.GetAtPath(chemin);
        importeur.textureType = TextureImporterType.Sprite;
        importeur.spriteImportMode = SpriteImportMode.Single;
        importeur.alphaIsTransparency = true;
        importeur.mipmapEnabled = mipmaps; // les icones vues de loin en VR scintillent moins avec des mipmaps
        importeur.wrapMode = TextureWrapMode.Clamp;
        importeur.spriteBorder = bords;
        importeur.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(chemin);
    }

    // ---------------------------------------------------------------- icones dessinees par script
    // chaque icone = une forme en "distance signee" (negatif = dedans) sur un carre de 0 a 1, en blanc,
    // teintee ensuite par l'Image ou le materiau

    delegate float Forme(Vector2 p);

    const float trait = 0.04f; // demi-epaisseur des traits

    // toutes les icones sont au trait, meme epaisseur : un jeu coherent
    public static Sprite Icone(string nom)
    {
        Forme forme;
        float w = trait;
        switch (nom)
        {
            case "Eau": // trois vagues
                forme = p => Mathf.Min(Mathf.Min(Trait(p, Vague(0.66f, 0.045f), w), Trait(p, Vague(0.50f, 0.045f), w)),
                                       Trait(p, Vague(0.34f, 0.045f), w));
                break;
            case "Pluie": // nuage + trois gouttes en trait
                {
                    Vector2[] a1 = Arc(0.36f, 0.58f, 0.11f, 270f, 80f);
                    Vector2[] a2 = Arc(0.54f, 0.64f, 0.14f, 150f, 20f);
                    Vector2[] a3 = Arc(0.69f, 0.56f, 0.10f, 90f, -90f);
                    forme = p => Min(Trait(p, a1, w), Trait(p, a2, w), Trait(p, a3, w),
                                     Segment(p, 0.36f, 0.47f, 0.69f, 0.46f, w),
                                     Segment(p, 0.38f, 0.34f, 0.34f, 0.22f, w),
                                     Segment(p, 0.53f, 0.34f, 0.49f, 0.22f, w),
                                     Segment(p, 0.68f, 0.34f, 0.64f, 0.22f, w));
                    break;
                }
            case "Bruit": // un trace irregulier, comme un signal de bruit
                {
                    Vector2[] zz = { new Vector2(0.14f, 0.50f), new Vector2(0.24f, 0.66f), new Vector2(0.32f, 0.38f), new Vector2(0.41f, 0.72f),
                                     new Vector2(0.50f, 0.30f), new Vector2(0.59f, 0.64f), new Vector2(0.68f, 0.42f), new Vector2(0.77f, 0.60f),
                                     new Vector2(0.86f, 0.50f) };
                    forme = p => Trait(p, zz, w);
                    break;
                }
            case "Bruit brun": // plus grave : une onde lente et ronde sur une ligne de base
                forme = p => Min(Trait(p, Vague(0.56f, 0.12f), w), Segment(p, 0.14f, 0.28f, 0.86f, 0.28f, w));
                break;
            case "Vagues": // une vague qui s'enroule + une petite vague devant
                {
                    Vector2[] creux = Concat(new[] { new Vector2(0.12f, 0.40f), new Vector2(0.30f, 0.46f) }, Arc(0.48f, 0.56f, 0.16f, 220f, 20f));
                    Vector2[] enroule = Arc(0.56f, 0.60f, 0.07f, 20f, 200f);
                    forme = p => Min(Trait(p, creux, w), Trait(p, enroule, w), Trait(p, Vague(0.26f, 0.035f), w));
                    break;
                }
            case "Lumiere": // un soleil : cercle et huit rayons
                forme = p =>
                {
                    float d = Trait(p, Arc(0.5f, 0.5f, 0.15f, 0f, 360f), w);
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI / 4f;
                        d = Mathf.Min(d, Segment(p, 0.5f + Mathf.Cos(a) * 0.25f, 0.5f + Mathf.Sin(a) * 0.25f,
                                                    0.5f + Mathf.Cos(a) * 0.35f, 0.5f + Mathf.Sin(a) * 0.35f, w));
                    }
                    return d;
                };
                break;
            case "Disque": // un disque vu en perspective, deux anneaux
                {
                    Vector2[] e1 = Ellipse(0.5f, 0.42f, 0.34f, 0.13f);
                    Vector2[] e2 = Ellipse(0.5f, 0.42f, 0.17f, 0.06f);
                    forme = p => Mathf.Min(Trait(p, e1, w), Trait(p, e2, w));
                    break;
                }
            case "Particules": // quelques points de tailles differentes
                forme = p => Min(Disque(p, 0.32f, 0.62f, 0.07f), Disque(p, 0.62f, 0.72f, 0.05f), Disque(p, 0.70f, 0.40f, 0.08f),
                                 Disque(p, 0.40f, 0.30f, 0.045f), Disque(p, 0.20f, 0.42f, 0.035f));
                break;
            case "Plantes": // une tige et deux feuilles
                {
                    Vector2 attache = new Vector2(0.5f, 0.40f);
                    Vector2[] gauche = Tourner(Goutte(0.5f, 0.54f, 0.12f, 0.5f), attache, 50f);
                    Vector2[] droite = Tourner(Goutte(0.5f, 0.54f, 0.12f, 0.5f), attache, -50f);
                    forme = p => Min(Segment(p, 0.5f, 0.16f, 0.5f, 0.66f, w), Trait(p, gauche, w), Trait(p, droite, w));
                    break;
                }
            case "Petales": // deux petales qui tombent
                {
                    Vector2[] a1 = Tourner(Goutte(0.36f, 0.58f, 0.13f, 0.55f), new Vector2(0.36f, 0.58f), 35f);
                    Vector2[] a2 = Tourner(Goutte(0.64f, 0.36f, 0.11f, 0.55f), new Vector2(0.64f, 0.36f), -50f);
                    forme = p => Mathf.Min(Trait(p, a1, w), Trait(p, a2, w));
                    break;
                }
            case "Ondes": // cercles concentriques sur l'eau, vus a plat
                forme = p => Min(Trait(p, Ellipse(0.5f, 0.45f, 0.10f, 0.045f), w), Trait(p, Ellipse(0.5f, 0.45f, 0.23f, 0.10f), w),
                                 Trait(p, Ellipse(0.5f, 0.45f, 0.36f, 0.16f), w));
                break;
            case "Champignons": // chapeau rond et pied
                forme = p => Min(Trait(p, Arc(0.5f, 0.48f, 0.28f, 0f, 180f), w), Segment(p, 0.22f, 0.48f, 0.78f, 0.48f, w),
                                 Segment(p, 0.43f, 0.48f, 0.43f, 0.20f, w), Segment(p, 0.57f, 0.48f, 0.57f, 0.20f, w),
                                 Segment(p, 0.43f, 0.20f, 0.57f, 0.20f, w));
                break;
            case "Filantes": // une etoile et sa trainee
                forme = p => Min(Disque(p, 0.70f, 0.70f, 0.06f), Segment(p, 0.62f, 0.62f, 0.24f, 0.24f, w),
                                 Segment(p, 0.66f, 0.54f, 0.42f, 0.30f, w * 0.8f), Segment(p, 0.54f, 0.66f, 0.30f, 0.42f, w * 0.8f));
                break;
            case "Vibrations": // une manette (boitier arrondi) qui vibre
                forme = p => Min(Anneau(Boite(p, 0.5f, 0.5f, 0.12f, 0.22f, 0.05f), w),
                                 Trait(p, Arc(0.5f, 0.5f, 0.26f, 150f, 210f), w), Trait(p, Arc(0.5f, 0.5f, 0.26f, -30f, 30f), w),
                                 Trait(p, Arc(0.5f, 0.5f, 0.36f, 155f, 205f), w), Trait(p, Arc(0.5f, 0.5f, 0.36f, -25f, 25f), w));
                break;
            case "Aurore": // deux rubans ondules
                forme = p => Mathf.Min(Trait(p, Vague(0.62f, 0.07f), w), Trait(p, Vague(0.40f, 0.07f), w));
                break;
            case "Nebuleuse": // une spirale douce et deux etoiles
                {
                    Vector2[] spirale = new Vector2[48];
                    for (int k = 0; k < spirale.Length; k++)
                    {
                        float u = k / 47f, a = u * Mathf.PI * 3.2f, r = 0.05f + 0.28f * u;
                        spirale[k] = new Vector2(0.5f + Mathf.Cos(a) * r, 0.5f + Mathf.Sin(a) * r * 0.75f);
                    }
                    forme = p => Min(Trait(p, spirale, w), Disque(p, 0.82f, 0.82f, 0.035f), Disque(p, 0.18f, 0.20f, 0.03f));
                    break;
                }
            case "VoieLactee": // une bande inclinee pointillee d'etoiles
                forme = p => Min(Segment(p, 0.16f, 0.30f, 0.84f, 0.70f, w * 0.7f), Segment(p, 0.20f, 0.20f, 0.88f, 0.60f, w * 0.7f),
                                 Disque(p, 0.34f, 0.46f, 0.035f), Disque(p, 0.56f, 0.50f, 0.04f), Disque(p, 0.70f, 0.70f, 0.03f),
                                 Disque(p, 0.46f, 0.30f, 0.03f), Disque(p, 0.78f, 0.56f, 0.035f));
                break;
            case "Nuages": // un nuage rond au trait
                {
                    Vector2[] haut = Concat(Concat(Arc(0.34f, 0.46f, 0.12f, 180f, 70f), Arc(0.52f, 0.56f, 0.15f, 150f, 20f)),
                                            Arc(0.70f, 0.46f, 0.11f, 110f, -90f));
                    forme = p => Mathf.Min(Trait(p, haut, w), Segment(p, 0.22f, 0.35f, 0.70f, 0.35f, w));
                    break;
                }
            case "Nacres": // voiles fins ondules, un peu decales
                forme = p => Min(Trait(p, Vague(0.66f, 0.05f), w * 0.8f), Trait(p, Vague(0.50f, 0.06f), w * 0.8f), Trait(p, Vague(0.34f, 0.05f), w * 0.8f));
                break;
            case "Parhelies": // le soleil, son grand halo et deux faux soleils
                forme = p => Min(Disque(p, 0.5f, 0.5f, 0.07f), Trait(p, Arc(0.5f, 0.5f, 0.30f, 0f, 360f), w * 0.7f),
                                 Disque(p, 0.20f, 0.5f, 0.045f), Disque(p, 0.80f, 0.5f, 0.045f));
                break;
            case "CielRose": // horizon et bande au-dessus
                forme = p => Min(Segment(p, 0.12f, 0.30f, 0.88f, 0.30f, w), Trait(p, Arc(0.5f, -0.30f, 0.80f, 50f, 130f), w),
                                 Trait(p, Arc(0.5f, -0.30f, 0.95f, 58f, 122f), w * 0.7f));
                break;
            case "Vent":
                {
                    Vector2[] l1 = Concat(new[] { new Vector2(0.14f, 0.62f) }, Arc(0.58f, 0.72f, 0.10f, -90f, 180f));
                    Vector2[] l2 = Concat(new[] { new Vector2(0.14f, 0.44f) }, Arc(0.72f, 0.34f, 0.10f, 90f, -180f));
                    forme = p => Min(Trait(p, l1, w), Trait(p, l2, w), Segment(p, 0.14f, 0.26f, 0.46f, 0.26f, w));
                    break;
                }
            case "Oiseaux":
                {
                    Vector2[][] o1 = Mouette(0.40f, 0.56f, 1.3f);
                    Vector2[][] o2 = Mouette(0.70f, 0.34f, 0.85f);
                    forme = p => Min(Trait(p, o1[0], w), Trait(p, o1[1], w), Trait(p, o2[0], w), Trait(p, o2[1], w));
                    break;
                }
            case "Feu": // flamme et petite flamme dedans, au trait
                {
                    Vector2[] dehors = Goutte(0.5f, 0.47f, 0.36f, 0.72f);
                    Vector2[] dedans = Goutte(0.5f, 0.32f, 0.15f, 0.75f);
                    forme = p => Mathf.Min(Trait(p, dehors, w), Trait(p, dedans, w));
                    break;
                }
            case "Souffle": // ondes d'air qui partent d'un point
                forme = p => Min(Disque(p, 0.26f, 0.5f, 0.045f),
                                 Trait(p, Arc(0.26f, 0.5f, 0.17f, -50f, 50f), w),
                                 Trait(p, Arc(0.26f, 0.5f, 0.32f, -45f, 45f), w),
                                 Trait(p, Arc(0.26f, 0.5f, 0.47f, -40f, 40f), w));
                break;
            case "Nappe": // une croche : tete ronde, hampe, crochet
                forme = p => Min(Trait(p, Arc(0.40f, 0.30f, 0.10f, 0f, 360f), w),
                                 Segment(p, 0.50f, 0.30f, 0.50f, 0.80f, w),
                                 Segment(p, 0.50f, 0.80f, 0.70f, 0.64f, w));
                break;
            case "Nature": // collines et soleil
                forme = p => Min(Trait(p, Arc(0.38f, 0.28f, 0.24f, 180f, 0f), w),
                                 Trait(p, Arc(0.66f, 0.28f, 0.18f, 120f, 0f), w),
                                 Segment(p, 0.12f, 0.28f, 0.88f, 0.28f, w),
                                 Trait(p, Arc(0.70f, 0.70f, 0.09f, 0f, 360f), w));
                break;
            case "Foret": // deux sapins et un croissant de lune
                {
                    Vector2[] s1 = { new Vector2(0.22f, 0.34f), new Vector2(0.36f, 0.78f), new Vector2(0.50f, 0.34f), new Vector2(0.22f, 0.34f) };
                    Vector2[] s2 = { new Vector2(0.52f, 0.30f), new Vector2(0.63f, 0.62f), new Vector2(0.74f, 0.30f), new Vector2(0.52f, 0.30f) };
                    forme = p => Min(Trait(p, s1, w), Trait(p, s2, w),
                                     Segment(p, 0.36f, 0.34f, 0.36f, 0.20f, w), Segment(p, 0.63f, 0.30f, 0.63f, 0.20f, w),
                                     Trait(p, Arc(0.76f, 0.78f, 0.08f, 70f, 290f), w));
                    break;
                }
            case "Cristaux":
                {
                    Vector2[] c = { new Vector2(0.5f, 0.86f), new Vector2(0.66f, 0.62f), new Vector2(0.58f, 0.16f),
                                    new Vector2(0.42f, 0.16f), new Vector2(0.34f, 0.62f), new Vector2(0.5f, 0.86f) };
                    forme = p => Min(Trait(p, c, w), Segment(p, 0.34f, 0.62f, 0.66f, 0.62f, w),
                                     Segment(p, 0.5f, 0.62f, 0.5f, 0.16f, w * 0.8f));
                    break;
                }
            case "Orbes":
                forme = p => Mathf.Min(Trait(p, Arc(0.5f, 0.5f, 0.30f, 0f, 360f), w),
                                       Trait(p, Arc(0.5f, 0.5f, 0.18f, 100f, 165f), w));
                break;
            case "Lanternes":
                forme = p => Min(Anneau(Boite(p, 0.5f, 0.46f, 0.13f, 0.19f, 0.04f), w),
                                 Segment(p, 0.33f, 0.70f, 0.67f, 0.70f, w),
                                 Segment(p, 0.33f, 0.24f, 0.67f, 0.24f, w),
                                 Trait(p, Arc(0.5f, 0.70f, 0.08f, 0f, 180f), w),
                                 Segment(p, 0.5f, 0.40f, 0.5f, 0.52f, w));
                break;
            case "Runes":
                forme = p => Min(Anneau(Boite(p, 0.5f, 0.5f, 0.20f, 0.32f, 0.12f), w),
                                 Segment(p, 0.5f, 0.68f, 0.5f, 0.32f, w),
                                 Segment(p, 0.5f, 0.56f, 0.40f, 0.66f, w),
                                 Segment(p, 0.5f, 0.56f, 0.60f, 0.66f, w));
                break;
            case "Lotus": // trois petales qui partent de la base
                {
                    Vector2 basePetales = new Vector2(0.5f, 0.30f);
                    Vector2[] centre = Goutte(0.5f, 0.52f, 0.22f, 0.55f);
                    Vector2[] gauche = Tourner(Goutte(0.5f, 0.48f, 0.18f, 0.55f), basePetales, 55f);
                    Vector2[] droite = Tourner(Goutte(0.5f, 0.48f, 0.18f, 0.55f), basePetales, -55f);
                    forme = p => Min(Trait(p, centre, w), Trait(p, gauche, w), Trait(p, droite, w),
                                     Trait(p, Arc(0.5f, 0.42f, 0.28f, 215f, 325f), w));
                    break;
                }
            case "Fermer":
                forme = p => Mathf.Min(Segment(p, 0.28f, 0.28f, 0.72f, 0.72f, w), Segment(p, 0.28f, 0.72f, 0.72f, 0.28f, w));
                break;
            case "Menu":
                forme = p => Min(Segment(p, 0.18f, 0.72f, 0.82f, 0.72f, w), Segment(p, 0.18f, 0.50f, 0.82f, 0.50f, w),
                                 Segment(p, 0.18f, 0.28f, 0.82f, 0.28f, w));
                break;
            default: // icone generique : un rond et un point
                forme = p => Mathf.Min(Trait(p, Arc(0.5f, 0.5f, 0.28f, 0f, 360f), w), Disque(p, 0.5f, 0.5f, 0.06f));
                break;
        }

        const int taille = 128;
        Texture2D tex = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
        for (int y = 0; y < taille; y++)
            for (int x = 0; x < taille; x++)
            {
                float d = forme(new Vector2((x + 0.5f) / taille, (y + 0.5f) / taille));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d * taille)));
            }
        return Enregistrer(tex, dossierIcones + "/" + nom + ".png", Vector4.zero, true);
    }

    static float Disque(Vector2 p, float cx, float cy, float r)
    {
        return (p - new Vector2(cx, cy)).magnitude - r;
    }

    static float Boite(Vector2 p, float cx, float cy, float dx, float dy, float r)
    {
        float qx = Mathf.Abs(p.x - cx) - dx + r;
        float qy = Mathf.Abs(p.y - cy) - dy + r;
        return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }

    static float DistanceSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
        return (p - (a + ab * t)).magnitude;
    }

    static float Segment(Vector2 p, float ax, float ay, float bx, float by, float r)
    {
        return DistanceSegment(p, new Vector2(ax, ay), new Vector2(bx, by)) - r;
    }

    static float Trait(Vector2 p, Vector2[] points, float r)
    {
        float d = float.MaxValue;
        for (int i = 0; i + 1 < points.Length; i++) d = Mathf.Min(d, DistanceSegment(p, points[i], points[i + 1]));
        return d - r;
    }

    // forme pleine fermee (pair / impair)
    static float Polygone(Vector2 p, Vector2[] points)
    {
        float d = float.MaxValue;
        bool dedans = false;
        for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
        {
            Vector2 a = points[i], b = points[j];
            d = Mathf.Min(d, DistanceSegment(p, a, b));
            if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) dedans = !dedans;
        }
        return dedans ? -d : d;
    }

    static Vector2[] Ellipse(float cx, float cy, float rx, float ry)
    {
        Vector2[] e = new Vector2[41];
        for (int i = 0; i <= 40; i++)
        {
            float a = i / 40f * Mathf.PI * 2f;
            e[i] = new Vector2(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry);
        }
        return e;
    }

    static float Min(params float[] d)
    {
        float m = float.MaxValue;
        foreach (float v in d) m = Mathf.Min(m, v);
        return m;
    }

    // contour d'une forme pleine (distance signee) : un trait d'epaisseur 2 * w
    static float Anneau(float d, float w)
    {
        return Mathf.Abs(d) - w;
    }

    static Vector2[] Tourner(Vector2[] points, Vector2 centre, float degres)
    {
        Quaternion q = Quaternion.Euler(0f, 0f, degres);
        Vector2[] r = new Vector2[points.Length];
        for (int i = 0; i < points.Length; i++) r[i] = centre + (Vector2)(q * (points[i] - centre));
        return r;
    }

    static Vector2[] Vague(float y)
    {
        return Vague(y, 0.055f);
    }

    static Vector2[] Vague(float y, float amplitude)
    {
        List<Vector2> l = new List<Vector2>();
        for (int i = 0; i <= 40; i++)
        {
            float t = i / 40f;
            l.Add(new Vector2(Mathf.Lerp(0.14f, 0.86f, t), y + amplitude * Mathf.Sin(t * Mathf.PI * 3f)));
        }
        return l.ToArray();
    }

    static Vector2[] Arc(float cx, float cy, float r, float de, float a)
    {
        List<Vector2> l = new List<Vector2>();
        int n = Mathf.Max(4, Mathf.CeilToInt(Mathf.Abs(a - de) / 8f));
        for (int i = 0; i <= n; i++)
        {
            float ang = Mathf.Lerp(de, a, i / (float)n) * Mathf.Deg2Rad;
            l.Add(new Vector2(cx + Mathf.Cos(ang) * r, cy + Mathf.Sin(ang) * r));
        }
        return l.ToArray();
    }

    // deux ailes en arc qui se rejoignent au milieu
    static Vector2[][] Mouette(float cx, float cy, float s)
    {
        return new[]
        {
            Arc(cx - 0.11f * s, cy - 0.06f * s, 0.12f * s, 150f, 35f),
            Arc(cx + 0.11f * s, cy - 0.06f * s, 0.12f * s, 145f, 30f),
        };
    }

    // goutte pointe en haut (flamme)
    static Vector2[] Goutte(float cx, float cy, float r, float largeur)
    {
        List<Vector2> l = new List<Vector2>();
        for (int i = 0; i <= 48; i++)
        {
            float t = i / 48f * Mathf.PI * 2f;
            l.Add(new Vector2(cx + r * largeur * Mathf.Sin(t) * Mathf.Sin(t / 2f), cy + r * Mathf.Cos(t)));
        }
        return l.ToArray();
    }

    static Vector2[] Concat(Vector2[] a, Vector2[] b)
    {
        Vector2[] r = new Vector2[a.Length + b.Length];
        a.CopyTo(r, 0);
        b.CopyTo(r, a.Length);
        return r;
    }

    // ---------------------------------------------------------------- 3D : anneau et materiaux

    // tore plat (dans le plan XZ, axe Y), sauvegarde en asset
    public static Mesh MaillageAnneau(string chemin, float rayon, float epaisseur)
    {
        const int segments = 48, cotes = 8;
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
        bool nouveau = m == null;
        if (nouveau) m = new Mesh { name = "Anneau" };
        m.Clear();

        List<Vector3> sommets = new List<Vector3>();
        List<Vector3> normales = new List<Vector3>();
        List<int> triangles = new List<int>();
        for (int i = 0; i <= segments; i++)
        {
            float u = i / (float)segments * Mathf.PI * 2f;
            Vector3 centre = new Vector3(Mathf.Cos(u), 0f, Mathf.Sin(u)) * rayon;
            for (int j = 0; j <= cotes; j++)
            {
                float v = j / (float)cotes * Mathf.PI * 2f;
                Vector3 n = new Vector3(Mathf.Cos(u) * Mathf.Cos(v), Mathf.Sin(v), Mathf.Sin(u) * Mathf.Cos(v));
                sommets.Add(centre + n * epaisseur);
                normales.Add(n);
            }
        }
        for (int i = 0; i < segments; i++)
            for (int j = 0; j < cotes; j++)
            {
                int a = i * (cotes + 1) + j, b = a + cotes + 1;
                // faces vers l'exterieur
                triangles.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
            }

        m.SetVertices(sommets);
        m.SetNormals(normales);
        m.SetTriangles(triangles, 0);
        m.RecalculateBounds();

        if (nouveau) AssetDatabase.CreateAsset(m, chemin);
        else EditorUtility.SetDirty(m);
        return m;
    }

    // URP Unlit : opaque, ou transparent (melange alpha) pour le halo et l'icone
    public static Material MateriauUnlit(string chemin, bool transparent, Texture texture, Color couleur)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(m, chemin);
        }

        if (transparent)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f); // visible des deux cotes
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        else
        {
            m.SetFloat("_Surface", 0f);
            m.SetOverrideTag("RenderType", "Opaque");
            m.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.SetFloat("_DstBlend", (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", 1f);
            m.SetFloat("_Cull", 2f);
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Geometry;
        }

        if (texture != null) m.SetTexture("_BaseMap", texture);
        m.SetColor("_BaseColor", couleur);
        EditorUtility.SetDirty(m);
        return m;
    }
}
