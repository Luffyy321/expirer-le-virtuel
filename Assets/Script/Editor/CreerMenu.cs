using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

// Tools/Créer le menu : construit le menu d'ambiance dans la scene ouverte (panneau, ouvert par la manette gauche)
// installe aussi les reperes de respiration (disque et lumiere, vibrations, sons rythmes, vie du decor)
// et bloque le deplacement du joueur (Tools/Bloquer le déplacement)
// avec le style commun (Assets/UI/Style UI.asset), puis fait la finition du tuto
// on peut le relancer (apres avoir ajoute des sons ou des decors) : l'ancien menu est remplace
public static class CreerMenu
{
    const string dossierSons = "Assets/Audio/Ambiance";
    const string dossierUI = FinitionUI.dossierUI;
    const string cheminClic = "Assets/VRTemplateAssets/Audio/Button_22_click.wav";

    // mots cles par son, dans le meme ordre que MixeurAmbiance.noms
    static string[][] motsSons =
    {
        new[] { "eau", "water", "riviere", "rivière", "river", "ruisseau", "stream", "creek", "brook", "cascade", "waterfall",
                "vague", "wave", "ocean", "océan", "lake", "fontaine", "fountain" },
        new[] { "pluie", "rain", "orage", "storm", "thunder", "drizzle", "averse" },
        new[] { "vent", "wind", "breeze", "brise", "souffle", "gust", "rafale" },
        new[] { "oiseau", "bird", "chirp", "dawn chorus", "merle", "rossignol" },
        new[] { "feu", "fire", "flamme", "flame", "braise", "campfire", "fireplace", "cheminee", "cheminée", "crackl" },
    };
    // on teste "oiseaux" avant "eau", sinon "oiseaux" serait pris pour de l'eau
    static int[] ordreTest = { 3, 1, 2, 4, 0 };

    // mise en page du panneau (en mm : 1 unite du Canvas = 1 mm)
    const float largeurPanneau = 620f;
    const int marge = 32;
    const float espacement = 12f;
    const float hauteurLigne = 48f;
    const float hauteurBouton = 64f;

    static StyleUI style;
    static Sprite arrondi;
    static Sprite contour;
    static Sprite rond;
    static Sprite anneauRond;

    // cartes a pictogramme rond (4 colonnes)
    const int colonnesCartes = 4;
    const float tailleRond = 88f;
    const float hauteurNom = 26f;
    const float hauteurSliderFin = 22f;

    [MenuItem("Tools/Créer le menu")]
    static void Creer()
    {
        XROrigin origin = Object.FindFirstObjectByType<XROrigin>();
        if (origin == null)
        {
            EditorUtility.DisplayDialog("Créer le menu", "Pas de XR Origin dans la scène ouverte.", "OK");
            return;
        }
        Camera cam = origin.Camera;

        style = FinitionUI.ChargerStyle();
        Directory.CreateDirectory(dossierUI);
        arrondi = FinitionUI.SpriteArrondi(dossierUI + "/Arrondi.png", 64, 20);
        contour = FinitionUI.SpriteArrondi(dossierUI + "/Contour Arrondi.png", 64, 20, 2.5f);
        rond = FinitionUI.SpriteArrondi(dossierUI + "/Rond.png", 64, 32);
        anneauRond = FinitionUI.SpriteArrondi(dossierUI + "/Anneau Rond.png", 128, 64, 5f);

        // composants de la scene
        CerclePierres cercle = Object.FindFirstObjectByType<CerclePierres>();
        ChoixDecor choixDecor = TrouverOuCreer<ChoixDecor>("Decors");
        MixeurAmbiance mixeur = TrouverOuCreer<MixeurAmbiance>("Ambiance");
        if (cercle != null) FinitionUI.NommerObjets(cercle); // "Cristaux", "Orbes" sur les boutons

        Undo.RecordObject(choixDecor, "Créer le menu");
        choixDecor.centre = origin.transform;
        choixDecor.decors = ChargerPrefabs("Assets/Decor/Prefabs");
        EditorUtility.SetDirty(choixDecor);

        Undo.RecordObject(mixeur, "Créer le menu");
        RemplirSons(mixeur);

        // on remplace l'ancien menu
        GameObject ancien = GameObject.Find("Menu Ambiance");
        if (ancien != null) Undo.DestroyObjectImmediate(ancien);

        GameObject racine = new GameObject("Menu Ambiance");
        Undo.RegisterCreatedObjectUndo(racine, "Créer le menu");
        racine.transform.position = origin.transform.position;
        racine.transform.rotation = Quaternion.Euler(0f, origin.transform.eulerAngles.y, 0f);

        MenuAmbiance menu = racine.AddComponent<MenuAmbiance>();
        menu.cameraJoueur = cam.transform;
        menu.decors = choixDecor;
        menu.cercle = cercle;

        // le panneau s'ouvre avec le bouton Menu / Y de la manette gauche (plus de bouton 3D)
        AudioSource clic = racine.AddComponent<AudioSource>();
        clic.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(cheminClic);
        clic.playOnAwake = false;
        clic.spatialBlend = 0f;
        clic.volume = 0.5f;
        menu.sonClic = clic;

        // repères de respiration : les sons rythmes et la lumiere ont leur carte dans l'onglet Guide
        RepereRespiration reperes = CreerReperes.Installer(out SonRythme[] sonsGuide, out SonSouffle souffle);
        BloquerDeplacement.Bloquer();

        CreerPanneau(racine.transform, menu, mixeur, choixDecor, cercle, souffle, sonsGuide);
        VerifierEventSystem();

        EditorUtility.SetDirty(mixeur);
        EditorSceneManager.MarkSceneDirty(origin.gameObject.scene);
        Selection.activeGameObject = racine;
        Debug.Log("Menu créé : il s'ouvre avec le bouton Menu ou Y de la manette gauche (simulateur : Shift + M ou Shift + 2). Pense à sauvegarder la scène.");

        // verifie et corrige tout ce qui touche a l'interaction avec le panneau
        ReparerMenu.Verifier();

        // meme style pour le texte du tuto
        FinitionUI.FinirTuto();
    }

    static T TrouverOuCreer<T>(string nom) where T : Component
    {
        T composant = Object.FindFirstObjectByType<T>();
        if (composant != null) return composant;

        GameObject go = new GameObject(nom);
        Undo.RegisterCreatedObjectUndo(go, "Créer le menu");
        return go.AddComponent<T>();
    }

    static GameObject[] ChargerPrefabs(string dossier)
    {
        List<GameObject> liste = new List<GameObject>();
        if (!AssetDatabase.IsValidFolder(dossier)) return liste.ToArray();

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { dossier }))
            liste.Add(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)));
        return liste.ToArray();
    }

    static void RemplirSons(MixeurAmbiance mixeur)
    {
        mixeur.sons = new AudioClip[mixeur.noms.Length];
        if (mixeur.sliders == null || mixeur.sliders.Length != mixeur.noms.Length)
            mixeur.sliders = new Slider[mixeur.noms.Length];

        string rapport = "=== Sons d'ambiance (" + dossierSons + ") ===\n";
        if (!AssetDatabase.IsValidFolder(dossierSons))
        {
            Debug.Log(rapport + "dossier absent : crée-le et mets-y tes sons (eau, pluie, vent, oiseaux, feu dans le nom)");
            return;
        }

        AssetDatabase.Refresh(); // prend les fichiers copies a la main depuis l'explorateur
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { dossierSons }))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            string nom = Path.GetFileNameWithoutExtension(chemin).ToLower().Replace('_', ' ').Replace('-', ' ');

            bool reconnu = false;
            foreach (int k in ordreTest)
            {
                if (!ContientUnMot(nom, motsSons[k])) continue;
                reconnu = true;

                if (mixeur.sons[k] == null)
                {
                    ImportAmbiance.Regler(chemin); // Vorbis, compresse en memoire
                    mixeur.sons[k] = AssetDatabase.LoadAssetAtPath<AudioClip>(chemin);
                    rapport += mixeur.noms[k] + " <- " + chemin + "\n";
                }
                else rapport += "IGNORÉ (il y a déjà un son " + mixeur.noms[k] + ") : " + chemin + "\n";
                break;
            }
            if (!reconnu) rapport += "NON RECONNU (mets eau, pluie, vent, oiseaux ou feu dans le nom) : " + chemin + "\n";
        }

        for (int k = 0; k < mixeur.noms.Length; k++)
            if (mixeur.sons[k] == null) rapport += mixeur.noms[k] + " : pas de son (pas de slider)\n";
        Debug.Log(rapport);
    }

    static bool ContientUnMot(string texte, string[] mots)
    {
        foreach (string mot in mots)
            if (texte.Contains(mot)) return true;
        return false;
    }

    // ------------------------------------------------------------------ panneau
    // Panneau (Canvas world space, CanvasGroup + AnimPanneau)
    //   Fond (colonne)
    //     Entete : titre + croix
    //     Ambiance : une ligne par son (icone, nom, slider)
    //     Décor / Objets : grilles de boutons
    static void CreerPanneau(Transform parent, MenuAmbiance menu, MixeurAmbiance mixeur, ChoixDecor choixDecor, CerclePierres cercle, SonSouffle souffle, SonRythme[] sonsGuide)
    {
        // Canvas en world space, 1 unite = 1 mm
        GameObject canvasGO = new GameObject("Panneau", typeof(RectTransform), typeof(Canvas), typeof(TrackedDeviceGraphicRaycaster),
                                             typeof(CanvasGroup), typeof(AnimPanneau));
        canvasGO.transform.SetParent(parent, false);
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = menu.cameraJoueur.GetComponent<Camera>();
        RectTransform rtCanvas = canvasGO.GetComponent<RectTransform>();
        rtCanvas.sizeDelta = new Vector2(largeurPanneau, 700f);
        canvasGO.transform.localScale = Vector3.one * 0.001f;
        canvasGO.transform.localPosition = new Vector3(0.35f, 1.45f, 0.65f);
        menu.panneau = canvasGO;

        AnimPanneau anim = canvasGO.GetComponent<AnimPanneau>();
        anim.style = style;
        menu.animPanneau = anim;

        // fond arrondi, sa hauteur s'adapte au contenu
        GameObject fond = CreerUI("Fond", canvasGO.transform);
        Image imageFond = fond.AddComponent<Image>();
        imageFond.sprite = arrondi;
        imageFond.type = Image.Type.Sliced;
        imageFond.pixelsPerUnitMultiplier = 0.6f; // coins un peu plus ronds sur le grand panneau
        imageFond.color = style.fond;
        RectTransform rtFond = fond.GetComponent<RectTransform>();
        rtFond.sizeDelta = new Vector2(largeurPanneau, 0f);

        VerticalLayoutGroup colonne = fond.AddComponent<VerticalLayoutGroup>();
        colonne.padding = new RectOffset(marge, marge, marge - 8, marge);
        colonne.spacing = espacement;
        colonne.childControlWidth = true;
        colonne.childControlHeight = true;
        colonne.childForceExpandWidth = true;
        colonne.childForceExpandHeight = false;
        ContentSizeFitter ajuste = fond.AddComponent<ContentSizeFitter>();
        ajuste.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // en haut : les onglets + la croix, sur une seule ligne
        GameObject entete = CreerUI("Onglets", fond.transform);
        HorizontalLayoutGroup rangeeEntete = entete.AddComponent<HorizontalLayoutGroup>();
        rangeeEntete.spacing = espacement;
        rangeeEntete.childAlignment = TextAnchor.MiddleLeft;
        rangeeEntete.childControlWidth = true;
        rangeeEntete.childControlHeight = true;
        rangeeEntete.childForceExpandWidth = false;
        rangeeEntete.childForceExpandHeight = false;
        entete.AddComponent<LayoutElement>().preferredHeight = 56f;

        string[] nomsOnglets = { "Sons", "Effets", "Décor", "Objets" };
        Button[] onglets = new Button[nomsOnglets.Length];
        for (int i = 0; i < nomsOnglets.Length; i++)
        {
            onglets[i] = CreerBoutonUI(nomsOnglets[i], entete.transform, false);
            onglets[i].name = "Onglet " + nomsOnglets[i];
            LayoutElement le = onglets[i].gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.preferredHeight = 52f;
            onglets[i].GetComponentInChildren<TextMeshProUGUI>().font = style.policeTitre;
        }
        menu.boutonFermer = CreerBoutonFermer(entete.transform);
        Separateur(fond.transform);

        // section Sons : TOUS les sons sur une page (ambiance, nappe, boucles rythmees, sons de nature)
        // (rond = coupe / remet le son, slider fin = volume) ; au depart seule la nappe joue
        GameObject sectionAmbiance = CreerSection("Section Sons", fond.transform);
        Transform grilleSons = CreerGrilleCartes(sectionAmbiance.transform, true);
        Undo.RecordObject(mixeur, "Créer le menu");
        mixeur.boutons = new Button[mixeur.noms.Length];
        mixeur.pictos = new PictoRond[mixeur.noms.Length];
        mixeur.sonClic = menu.sonClic;
        bool auMoinsUnSon = false;
        // en premier : le Souffle (inspiration / expiration), le seul son actif au depart
        if (souffle != null)
        {
            Undo.RecordObject(souffle, "Créer le menu");
            souffle.bouton = CreerCarte("Souffle", "Souffle", grilleSons, true, souffle.volume, out souffle.picto, out souffle.slider);
            souffle.sonClic = menu.sonClic;
            EditorUtility.SetDirty(souffle);
        }
        for (int i = 0; i < mixeur.noms.Length; i++)
        {
            if (mixeur.sons[i] == null)
            {
                mixeur.sliders[i] = null;
                continue;
            }
            mixeur.boutons[i] = CreerCarte(mixeur.noms[i], mixeur.noms[i], grilleSons, true, mixeur.volumesDefaut[i],
                                           out mixeur.pictos[i], out mixeur.sliders[i]);
            auMoinsUnSon = true;
        }
        if (sonsGuide != null)
            for (int i = 0; i < sonsGuide.Length; i++)
            {
                SonRythme s = sonsGuide[i];
                if (s == null) continue;
                Undo.RecordObject(s, "Créer le menu");
                s.bouton = CreerCarte(s.cle, CreerReperes.IconeSon(i), grilleSons, true, s.volume, out s.picto, out s.slider);
                s.sonClic = menu.sonClic;
                EditorUtility.SetDirty(s);
                auMoinsUnSon = true;
            }
        // sons ponctuels (oiseaux, grenouilles, criquets) : un rond seul, coupe par defaut
        CreerCarteOption(OptionsEffets.sonsNature, "Sons de nature", "Oiseaux", grilleSons, menu.sonClic);

        if (!auMoinsUnSon)
        {
            TextMeshProUGUI vide = CreerTexte("Ajoute tes sons dans Assets/Audio/Ambiance", sectionAmbiance.transform, 20, style.police);
            vide.fontStyle = FontStyles.Italic;
            vide.color = style.texteDoux;
            vide.alignment = TextAlignmentOptions.Center;
        }

        // section Effets : les effets majeurs s'allument / s'eteignent (sauvegarde) ; les petits sont toujours actifs
        GameObject sectionGuide = CreerSection("Section Effets", fond.transform);
        // deux categories, chacune avec son petit titre : Ciel puis Environnement
        foreach (bool categorieCiel in new[] { true, false })
        {
            TextMeshProUGUI titre = CreerTexte(categorieCiel ? "Ciel" : "Environnement", sectionGuide.transform, 22, style.policeTitre);
            titre.color = style.texteDoux;
            titre.alignment = TextAlignmentOptions.Left;
            Transform grilleEffets = CreerGrilleCartes(sectionGuide.transform, false);
            for (int i = 0; i < OptionsEffets.cles.Length; i++)
                if (OptionsEffets.ciel[i] == categorieCiel)
                    CreerCarteOption(OptionsEffets.cles[i], OptionsEffets.noms[i], OptionsEffets.icones[i], grilleEffets, menu.sonClic,
                                     OptionsEffets.conditions[i]);
            // seulement les effets du decor affiche
            grilleEffets.gameObject.AddComponent<CartesSelonDecor>();
        }

        // section Décor : un rond par decor, le choix actuel est entoure
        GameObject sectionDecor = CreerSection("Section Décor", fond.transform);
        Transform grilleDecor = CreerGrilleCartes(sectionDecor.transform, false);
        menu.boutonsDecor = new Button[choixDecor.decors.Length];
        for (int i = 0; i < choixDecor.decors.Length; i++)
        {
            string nomDecor = choixDecor.decors[i].name;
            menu.boutonsDecor[i] = CreerCarte(nomDecor, IconeDecor(nomDecor), grilleDecor, false, 0f, out _, out _);
        }

        // section Objets : un rond par objet
        GameObject sectionObjets = CreerSection("Section Objets", fond.transform);
        Transform grilleObjets = CreerGrilleCartes(sectionObjets.transform, false);
        if (cercle != null)
        {
            menu.boutonsObjets = new Button[cercle.prefabsObjets.Length];
            for (int i = 0; i < cercle.prefabsObjets.Length; i++)
            {
                string label = cercle.LabelObjet(i);
                menu.boutonsObjets[i] = CreerCarte(label, label, grilleObjets, false, 0f, out _, out _);
            }
        }
        else
        {
            menu.boutonsObjets = new Button[0];
            Debug.LogWarning("pas de CerclePierres dans la scène : onglet Objets vide");
        }

        GameObject[] sections = { sectionAmbiance, sectionGuide, sectionDecor, sectionObjets };

        // toutes les sections prennent la hauteur de la plus grande : le panneau garde la meme taille
        // d'un onglet a l'autre ; son haut reste fixe, il ne pousse que vers le bas
        LayoutRebuilder.ForceRebuildLayoutImmediate(rtFond);
        float hauteurMax = 0f;
        foreach (GameObject s in sections)
        {
            RectTransform rt = (RectTransform)s.transform;
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            hauteurMax = Mathf.Max(hauteurMax, LayoutUtility.GetPreferredHeight(rt));
        }
        foreach (GameObject s in sections)
            s.GetComponent<LayoutElement>().minHeight = hauteurMax;
        rtFond.pivot = new Vector2(0.5f, 1f);
        rtFond.anchoredPosition = new Vector2(0f, 200f); // le haut du panneau a 20 cm au-dessus du point vise

        OngletsPanneau gestion = fond.AddComponent<OngletsPanneau>();
        gestion.style = style;
        gestion.onglets = onglets;
        gestion.sections = sections;
        gestion.sonClic = menu.sonClic;
        gestion.logs = menu.logsUI;

        // dans l'editeur on ne laisse visible que le premier onglet
        for (int i = 0; i < sections.Length; i++) sections[i].SetActive(i == 0);

        canvasGO.SetActive(false); // ferme au depart
    }

    // une section d'onglet : colonne + fondu
    static GameObject CreerSection(string nom, Transform parent)
    {
        GameObject go = CreerUI(nom, parent);
        VerticalLayoutGroup colonne = go.AddComponent<VerticalLayoutGroup>();
        colonne.spacing = espacement;
        colonne.childControlWidth = true;
        colonne.childControlHeight = true;
        colonne.childForceExpandWidth = true;
        colonne.childForceExpandHeight = false;
        colonne.childAlignment = TextAnchor.UpperCenter;
        go.AddComponent<LayoutElement>();
        go.AddComponent<CanvasGroup>();
        return go;
    }

    static GameObject CreerUI(string nom, Transform parent)
    {
        GameObject go = new GameObject(nom, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    static TextMeshProUGUI CreerTexte(string texte, Transform parent, float taille, TMP_FontAsset police)
    {
        GameObject go = CreerUI("Texte " + texte, parent);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = texte;
        tmp.font = police;
        tmp.fontSize = taille;
        tmp.color = style.texte;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.raycastTarget = false;
        return tmp;
    }

    // titre de section en petites capitales espacees, couleur d'accent du decor
    static void TitreSection(string texte, Transform parent)
    {
        TextMeshProUGUI tmp = CreerTexte(texte.ToUpper(), parent, 20, style.policeTitre);
        tmp.name = "Titre " + texte;
        tmp.characterSpacing = 8f;
        tmp.color = style.accent;
        tmp.gameObject.AddComponent<LayoutElement>().preferredHeight = 30f;
        tmp.gameObject.AddComponent<TeinteAccent>().style = style;
    }

    // fine ligne entre deux sections
    static void Separateur(Transform parent)
    {
        GameObject go = CreerUI("Separateur", parent);
        Image image = go.AddComponent<Image>();
        image.color = style.surface;
        image.raycastTarget = false;
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = 2f;
        le.minHeight = 2f;
    }

    static Image CreerImage(string nom, Transform parent, Sprite sprite, Color couleur)
    {
        GameObject go = CreerUI(nom, parent);
        Image image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.color = couleur;
        image.raycastTarget = false;
        image.preserveAspect = true;
        return image;
    }

    static Slider CreerLigneSlider(string nom, float valeur, Transform parent)
    {
        GameObject ligne = CreerUI("Ligne " + nom, parent);
        HorizontalLayoutGroup rangee = ligne.AddComponent<HorizontalLayoutGroup>();
        rangee.spacing = 14f;
        rangee.childAlignment = TextAnchor.MiddleLeft;
        rangee.childControlWidth = true;
        rangee.childControlHeight = true;
        rangee.childForceExpandWidth = false;
        rangee.childForceExpandHeight = false;
        ligne.AddComponent<LayoutElement>().preferredHeight = hauteurLigne;

        // icone du son
        Image icone = CreerImage("Icone " + nom, ligne.transform, FinitionUI.Icone(nom), style.texteDoux);
        LayoutElement leIcone = icone.gameObject.AddComponent<LayoutElement>();
        leIcone.preferredWidth = 36f;
        leIcone.preferredHeight = 36f;

        TextMeshProUGUI label = CreerTexte(nom, ligne.transform, 24, style.police);
        LayoutElement leLabel = label.gameObject.AddComponent<LayoutElement>();
        leLabel.preferredWidth = 120f;
        leLabel.preferredHeight = hauteurLigne;

        DefaultControls.Resources res = new DefaultControls.Resources();
        res.background = arrondi;
        res.standard = arrondi;
        res.knob = rond;
        GameObject go = DefaultControls.CreateSlider(res);
        go.name = "Slider " + nom;
        go.transform.SetParent(ligne.transform, false);
        LayoutElement leSlider = go.AddComponent<LayoutElement>();
        leSlider.flexibleWidth = 1f;
        leSlider.preferredHeight = hauteurLigne;

        Slider slider = go.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = valeur;
        slider.transition = Selectable.Transition.None; // les couleurs sont gerees par EtatUI

        // piste fine au milieu (10 mm), toute la hauteur de la ligne reste cliquable via le slider
        RectTransform piste = (RectTransform)go.transform.Find("Background");
        piste.anchorMin = new Vector2(0f, 0.5f);
        piste.anchorMax = new Vector2(1f, 0.5f);
        piste.sizeDelta = new Vector2(0f, 10f);
        piste.anchoredPosition = Vector2.zero;
        Image imagePiste = piste.GetComponent<Image>();
        imagePiste.type = Image.Type.Sliced;
        imagePiste.color = style.surface;

        RectTransform zoneRemplissage = (RectTransform)go.transform.Find("Fill Area");
        zoneRemplissage.anchorMin = new Vector2(0f, 0.5f);
        zoneRemplissage.anchorMax = new Vector2(1f, 0.5f);
        zoneRemplissage.offsetMin = new Vector2(5f, -5f);
        zoneRemplissage.offsetMax = new Vector2(-15f, 5f);
        Image remplissage = slider.fillRect.GetComponent<Image>();
        remplissage.type = Image.Type.Sliced;
        remplissage.color = style.accent;

        // poignee ronde centree verticalement (le slider ne change que sa position horizontale)
        RectTransform poignee = slider.handleRect;
        poignee.anchorMin = new Vector2(poignee.anchorMin.x, 0.5f);
        poignee.anchorMax = new Vector2(poignee.anchorMax.x, 0.5f);
        poignee.sizeDelta = new Vector2(28f, 28f);
        poignee.GetComponent<Image>().color = style.texte;

        // toute la ligne fait reagir le slider visuellement (fond non cliquable, c'est le slider qui recoit le rayon)
        EtatUI etat = go.AddComponent<EtatUI>();
        etat.style = style;
        etat.piste = imagePiste;
        etat.remplissage = remplissage;
        etat.poignee = poignee;
        etat.icone = icone;

        return slider;
    }

    // ------------------------------------------------------------------ cartes a pictogramme rond
    // Carte
    //   Rond (bouton, PictoRond) : fond sombre rond, Anneau autour, Icone au trait au centre
    //   Nom
    //   Slider fin (cartes de son seulement)
    static Button CreerCarte(string nom, string icone, Transform parent, bool avecSlider, float valeur,
                             out PictoRond picto, out Slider slider)
    {
        GameObject carte = CreerUI("Carte " + nom, parent);
        VerticalLayoutGroup colonne = carte.AddComponent<VerticalLayoutGroup>();
        colonne.spacing = 6f;
        colonne.childAlignment = TextAnchor.UpperCenter;
        colonne.childControlWidth = true;
        colonne.childControlHeight = true;
        colonne.childForceExpandWidth = false;
        colonne.childForceExpandHeight = false;

        // le rond
        GameObject go = CreerUI("Rond " + nom, carte.transform);
        Image fond = go.AddComponent<Image>();
        fond.sprite = rond;
        fond.color = new Color(0.03f, 0.04f, 0.06f, 0.85f);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth = tailleRond;
        le.preferredHeight = tailleRond;
        Button b = go.AddComponent<Button>();
        b.transition = Selectable.Transition.None; // les couleurs sont gerees par PictoRond
        b.targetGraphic = fond;

        Image anneau = CreerImage("Anneau", go.transform, anneauRond, new Color(1f, 1f, 1f, 0f));
        anneau.preserveAspect = false;
        RectTransform rtAnneau = anneau.rectTransform;
        rtAnneau.anchorMin = Vector2.zero;
        rtAnneau.anchorMax = Vector2.one;
        rtAnneau.offsetMin = new Vector2(-5f, -5f); // un peu plus grand que le rond
        rtAnneau.offsetMax = new Vector2(5f, 5f);

        Image dessin = CreerImage("Icone " + nom, go.transform, FinitionUI.Icone(icone), style.texte);
        RectTransform rtIcone = dessin.rectTransform;
        rtIcone.anchorMin = rtIcone.anchorMax = new Vector2(0.5f, 0.5f);
        rtIcone.sizeDelta = new Vector2(52f, 52f);

        // le nom
        TextMeshProUGUI texte = CreerTexte(nom, carte.transform, 20, style.police);
        texte.alignment = TextAlignmentOptions.Center;
        texte.enableAutoSizing = true;
        texte.fontSizeMin = 14;
        texte.fontSizeMax = 20;
        texte.textWrappingMode = TextWrappingModes.NoWrap;
        LayoutElement leNom = texte.gameObject.AddComponent<LayoutElement>();
        leNom.preferredHeight = hauteurNom;
        leNom.flexibleWidth = 1f;

        picto = go.AddComponent<PictoRond>();
        picto.style = style;
        picto.fond = fond;
        picto.anneau = anneau;
        picto.icone = dessin;
        picto.nom = texte;

        slider = null;
        if (avecSlider)
        {
            slider = CreerSliderFin(nom, valeur, carte.transform);
            picto.reglage = slider.gameObject.AddComponent<CanvasGroup>();
        }
        return b;
    }

    // slider fin sous le nom d'un son
    static Slider CreerSliderFin(string nom, float valeur, Transform parent)
    {
        DefaultControls.Resources res = new DefaultControls.Resources();
        res.background = arrondi;
        res.standard = arrondi;
        res.knob = rond;
        GameObject go = DefaultControls.CreateSlider(res);
        go.name = "Slider " + nom;
        go.transform.SetParent(parent, false);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth = tailleRond + 20f;
        le.preferredHeight = hauteurSliderFin;

        Slider slider = go.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = valeur;
        slider.transition = Selectable.Transition.None;

        RectTransform piste = (RectTransform)go.transform.Find("Background");
        piste.anchorMin = new Vector2(0f, 0.5f);
        piste.anchorMax = new Vector2(1f, 0.5f);
        piste.sizeDelta = new Vector2(0f, 6f);
        piste.anchoredPosition = Vector2.zero;
        Image imagePiste = piste.GetComponent<Image>();
        imagePiste.type = Image.Type.Sliced;
        imagePiste.color = style.surface;

        RectTransform zone = (RectTransform)go.transform.Find("Fill Area");
        zone.anchorMin = new Vector2(0f, 0.5f);
        zone.anchorMax = new Vector2(1f, 0.5f);
        zone.offsetMin = new Vector2(5f, -3f);
        zone.offsetMax = new Vector2(-15f, 3f);
        Image remplissage = slider.fillRect.GetComponent<Image>();
        remplissage.type = Image.Type.Sliced;
        remplissage.color = style.accent;

        RectTransform poignee = slider.handleRect;
        poignee.anchorMin = new Vector2(poignee.anchorMin.x, 0.5f);
        poignee.anchorMax = new Vector2(poignee.anchorMax.x, 0.5f);
        poignee.sizeDelta = new Vector2(18f, 18f);
        poignee.GetComponent<Image>().color = style.texte;

        EtatUI etat = go.AddComponent<EtatUI>();
        etat.style = style;
        etat.piste = imagePiste;
        etat.remplissage = remplissage;
        etat.poignee = poignee;
        etat.taillePoignee = 18f;
        etat.taillePoigneeSurvol = 24f;
        return slider;
    }

    // un rond seul qui allume / eteint une option (OptionsEffets)
    static void CreerCarteOption(string cle, string nom, string icone, Transform grille, AudioSource clic, string condition = "")
    {
        Button b = CreerCarte(nom, icone, grille, false, 0f, out PictoRond picto, out _);
        CarteOption option = b.gameObject.AddComponent<CarteOption>();
        option.cle = cle;
        option.picto = picto;
        option.sonClic = clic;
        // la carte entiere (rond + nom) n'apparait qu'avec les decors ou l'effet existe
        if (!string.IsNullOrEmpty(condition)) b.transform.parent.gameObject.AddComponent<ConditionDecor>().condition = condition;
    }

    static Transform CreerGrilleCartes(Transform parent, bool avecSlider)
    {
        GameObject go = CreerUI("Grille", parent);
        GridLayoutGroup grille = go.AddComponent<GridLayoutGroup>();
        float largeur = (largeurPanneau - 2 * marge - espacement * (colonnesCartes - 1)) / colonnesCartes;
        float hauteur = tailleRond + 6f + hauteurNom + (avecSlider ? 6f + hauteurSliderFin : 0f) + 8f;
        grille.cellSize = new Vector2(largeur, hauteur);
        grille.spacing = new Vector2(espacement, espacement + 4f);
        grille.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grille.constraintCount = colonnesCartes;
        return go.transform;
    }

    static string IconeDecor(string nomDecor)
    {
        string n = nomDecor.ToLower();
        if (n.Contains("for")) return "Foret";
        if (n.Contains("nature") || n.Contains("prairie") || n.Contains("colline")) return "Nature";
        return "Decor";
    }

    static Transform CreerGrille(Transform parent, int colonnes)
    {
        GameObject go = CreerUI("Grille", parent);
        GridLayoutGroup grille = go.AddComponent<GridLayoutGroup>();
        float largeur = (largeurPanneau - 2 * marge - espacement * (colonnes - 1)) / colonnes;
        grille.cellSize = new Vector2(largeur, hauteurBouton);
        grille.spacing = new Vector2(espacement, espacement);
        grille.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grille.constraintCount = colonnes;
        return go.transform;
    }

    static Button CreerBoutonUI(string texte, Transform parent, bool avecPoint = true)
    {
        TMP_DefaultControls.Resources res = new TMP_DefaultControls.Resources();
        res.standard = arrondi;
        GameObject go = TMP_DefaultControls.CreateButton(res);
        go.name = "Bouton " + texte;
        go.transform.SetParent(parent, false);

        Button b = go.GetComponent<Button>();
        b.transition = Selectable.Transition.None; // les couleurs sont gerees par EtatUI

        Image image = go.GetComponent<Image>();
        image.type = Image.Type.Sliced;
        image.color = style.surface;

        // contour fin couleur d'accent, visible au survol
        Image bord = CreerImage("Contour", go.transform, contour, new Color(1f, 1f, 1f, 0f));
        bord.type = Image.Type.Sliced;
        bord.preserveAspect = false;
        Etirer(bord.rectTransform);

        // petit point devant le texte du choix actuel (pas sur les onglets)
        Image point = null;
        if (avecPoint)
        {
            point = CreerImage("Point", go.transform, rond, new Color(1f, 1f, 1f, 0f));
            RectTransform rtPoint = point.rectTransform;
            rtPoint.anchorMin = rtPoint.anchorMax = new Vector2(0f, 0.5f);
            rtPoint.sizeDelta = new Vector2(10f, 10f);
            rtPoint.anchoredPosition = new Vector2(24f, 0f);
        }

        TextMeshProUGUI tmp = go.GetComponentInChildren<TextMeshProUGUI>();
        tmp.text = texte;
        tmp.font = style.police;
        tmp.fontSize = 22;
        tmp.color = style.texte;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 14;
        tmp.fontSizeMax = 22;
        tmp.raycastTarget = false;
        float m = avecPoint ? 40f : 12f;
        tmp.margin = new Vector4(m, 0f, m, 0f); // la place du point a gauche, centre quand meme
        tmp.transform.SetAsLastSibling();

        EtatUI etat = go.AddComponent<EtatUI>();
        etat.style = style;
        etat.fond = image;
        etat.contour = bord;
        etat.point = point;
        etat.texte = tmp;

        return b;
    }

    // croix ronde en haut a droite
    static Button CreerBoutonFermer(Transform parent)
    {
        GameObject go = CreerUI("Bouton Fermer", parent);
        Image image = go.AddComponent<Image>();
        image.sprite = rond;
        image.color = style.surface;
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth = 52f;
        le.preferredHeight = 52f;

        Button b = go.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.targetGraphic = image;

        Image croix = CreerImage("Icone Fermer", go.transform, FinitionUI.Icone("Fermer"), style.texteDoux);
        RectTransform rt = croix.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(30f, 30f);

        EtatUI etat = go.AddComponent<EtatUI>();
        etat.style = style;
        etat.fond = image;
        etat.icone = croix;
        return b;
    }

    static void Etirer(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void VerifierEventSystem()
    {
        EventSystem es = Object.FindFirstObjectByType<EventSystem>();
        if (es == null)
        {
            GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));
            Undo.RegisterCreatedObjectUndo(go, "Créer le menu");
            return;
        }

        if (es.GetComponent<XRUIInputModule>() != null) return;

        // un seul module d'entree a la fois : on desactive les autres
        foreach (BaseInputModule module in es.GetComponents<BaseInputModule>())
        {
            Undo.RecordObject(module, "Créer le menu");
            module.enabled = false;
        }
        Undo.AddComponent<XRUIInputModule>(es.gameObject);
    }
}
