using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

// Tools/Réparer l'interaction du menu : verifie tout ce qui permet au rayon des manettes
// de cliquer sur le panneau, corrige ce qui ne va pas et affiche un rapport dans la console
public static class ReparerMenu
{
    static string rapport;

    [MenuItem("Tools/Réparer l'interaction du menu")]
    static void Menu()
    {
        Verifier();
    }

    public static void Verifier()
    {
        rapport = "=== Interaction du menu ===\n";

        VerifierEventSystem();
        VerifierInteractors();
        VerifierPanneau();
        VerifierColliders();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log(rapport + "Pense à sauvegarder la scène.");
    }

    static void Ligne(string texte)
    {
        rapport += texte + "\n";
    }

    // 1. un seul EventSystem, avec un XR UI Input Module actif
    static void VerifierEventSystem()
    {
        EventSystem[] systemes = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        if (systemes.Length == 0)
        {
            GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));
            Undo.RegisterCreatedObjectUndo(go, "Réparer le menu");
            Ligne("EventSystem : absent -> créé avec XR UI Input Module");
            return;
        }

        // on garde le premier, on desactive les autres (deux EventSystem se genent)
        EventSystem es = systemes[0];
        for (int i = 1; i < systemes.Length; i++)
        {
            Undo.RecordObject(systemes[i].gameObject, "Réparer le menu");
            systemes[i].gameObject.SetActive(false);
            Ligne("EventSystem en double désactivé : " + systemes[i].name);
        }

        if (!es.gameObject.activeSelf || !es.enabled)
        {
            Undo.RecordObject(es.gameObject, "Réparer le menu");
            Undo.RecordObject(es, "Réparer le menu");
            es.gameObject.SetActive(true);
            es.enabled = true;
            Ligne("EventSystem : était désactivé -> activé");
        }

        XRUIInputModule module = es.GetComponent<XRUIInputModule>();
        if (module == null)
        {
            module = Undo.AddComponent<XRUIInputModule>(es.gameObject);
            Ligne("XR UI Input Module : absent -> ajouté");
        }

        // un seul module d'entree actif
        foreach (BaseInputModule autre in es.GetComponents<BaseInputModule>())
        {
            if (autre == module || !autre.enabled) continue;
            Undo.RecordObject(autre, "Réparer le menu");
            autre.enabled = false;
            Ligne("module " + autre.GetType().Name + " désactivé (en conflit avec XR UI Input Module)");
        }

        Undo.RecordObject(module, "Réparer le menu");
        if (!module.enabled || !module.enableXRInput)
        {
            module.enabled = true;
            module.enableXRInput = true;
            Ligne("XR UI Input Module : XR Input était coupé -> activé");
        }
        EditorUtility.SetDirty(module);
        Ligne("EventSystem : OK (" + es.name + ")");
    }

    // 2. UI Interaction activee sur les interactors des manettes et des mains
    static void VerifierInteractors()
    {
        int nombre = 0;

        foreach (NearFarInteractor i in Object.FindObjectsByType<NearFarInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            nombre++;
            if (i.enableUIInteraction && i.enableFarCasting) continue;
            Undo.RecordObject(i, "Réparer le menu");
            i.enableUIInteraction = true;
            i.enableFarCasting = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(i);
            Ligne("UI Interaction activée sur " + i.name);
        }

        foreach (XRRayInteractor i in Object.FindObjectsByType<XRRayInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (i.name.ToLower().Contains("teleport")) continue; // le rayon de teleportation ne doit pas cliquer
            nombre++;
            if (i.enableUIInteraction) continue;
            Undo.RecordObject(i, "Réparer le menu");
            i.enableUIInteraction = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(i);
            Ligne("UI Interaction activée sur " + i.name);
        }

        foreach (XRPokeInteractor i in Object.FindObjectsByType<XRPokeInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            nombre++;
            if (i.enableUIInteraction) continue;
            Undo.RecordObject(i, "Réparer le menu");
            i.enableUIInteraction = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(i);
            Ligne("UI Interaction activée sur " + i.name);
        }

        if (nombre == 0)
            Ligne("ATTENTION : aucun interactor trouvé dans la scène (XR Origin absent ?)");
        else
            Ligne("Interactors : " + nombre + " vérifiés");
    }

    // 3. le panneau : bon raycaster, bonne camera, calque UI, et les textes ne captent pas les clics
    static void VerifierPanneau()
    {
        MenuAmbiance menu = Object.FindFirstObjectByType<MenuAmbiance>(FindObjectsInactive.Include);
        if (menu == null || menu.panneau == null)
        {
            Ligne("ATTENTION : pas de MenuAmbiance avec un panneau dans la scène, lance Tools/Créer le menu");
            return;
        }

        GameObject panneau = menu.panneau;
        Canvas canvas = panneau.GetComponent<Canvas>();
        Undo.RecordObject(canvas, "Réparer le menu");
        canvas.renderMode = RenderMode.WorldSpace;
        if (menu.cameraJoueur != null)
            canvas.worldCamera = menu.cameraJoueur.GetComponent<Camera>();

        // le GraphicRaycaster classique ne marche pas avec les rayons XR
        GraphicRaycaster classique = panneau.GetComponent<GraphicRaycaster>();
        if (classique != null)
        {
            Undo.DestroyObjectImmediate(classique);
            Ligne("GraphicRaycaster classique retiré du panneau");
        }

        TrackedDeviceGraphicRaycaster raycaster = panneau.GetComponent<TrackedDeviceGraphicRaycaster>();
        if (raycaster == null)
        {
            raycaster = Undo.AddComponent<TrackedDeviceGraphicRaycaster>(panneau);
            Ligne("Tracked Device Graphic Raycaster : absent -> ajouté");
        }
        Undo.RecordObject(raycaster, "Réparer le menu");
        raycaster.enabled = true;
        raycaster.checkFor3DOcclusion = false; // aucun objet 3D ne peut bloquer le panneau
        raycaster.checkFor2DOcclusion = false;
        raycaster.ignoreReversedGraphics = false;

        // calque UI, comme les menus du template VR
        int calqueUI = LayerMask.NameToLayer("UI");
        foreach (Transform t in panneau.GetComponentsInChildren<Transform>(true))
        {
            Undo.RecordObject(t.gameObject, "Réparer le menu");
            t.gameObject.layer = calqueUI;
        }

        // seuls le fond, les sliders et les boutons recoivent le rayon, pas les textes ni les decorations
        foreach (TMP_Text texte in panneau.GetComponentsInChildren<TMP_Text>(true))
        {
            Undo.RecordObject(texte, "Réparer le menu");
            texte.raycastTarget = false;
        }
        foreach (Image image in panneau.GetComponentsInChildren<Image>(true))
        {
            string n = image.name;
            bool decoration = n == "Contour" || n == "Anneau" || n == "Point" || n == "Separateur" || n.StartsWith("Icone");
            Undo.RecordObject(image, "Réparer le menu");
            image.raycastTarget = !decoration;
        }
        foreach (Selectable s in panneau.GetComponentsInChildren<Selectable>(true))
        {
            Undo.RecordObject(s, "Réparer le menu");
            s.interactable = true;
        }

        // on calcule la mise en page maintenant (sinon le fond peut garder une hauteur de 0 dans l'editeur)
        bool etaitActif = panneau.activeSelf;
        panneau.SetActive(true);
        foreach (RectTransform rt in panneau.GetComponentsInChildren<RectTransform>(true))
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        panneau.SetActive(etaitActif);

        // une CanvasGroup qui bloque tout ?
        foreach (CanvasGroup groupe in panneau.GetComponentsInParent<CanvasGroup>(true))
        {
            if (groupe.interactable && groupe.blocksRaycasts) continue;
            Undo.RecordObject(groupe, "Réparer le menu");
            groupe.interactable = true;
            groupe.blocksRaycasts = true;
            Ligne("CanvasGroup qui bloquait les clics corrigé sur " + groupe.name);
        }

        EditorUtility.SetDirty(panneau);
        Ligne("Panneau : OK (raycaster XR, calque UI, textes non cliquables)");
    }

    // 4. colliders proches du joueur qui pourraient gener
    static void VerifierColliders()
    {
        MenuAmbiance menu = Object.FindFirstObjectByType<MenuAmbiance>(FindObjectsInactive.Include);
        if (menu == null || menu.cameraJoueur == null) return;

        Vector3 tete = menu.cameraJoueur.position;
        string proches = "";

        foreach (Collider c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!c.enabled) continue;
            if (c is CharacterController) continue; // le corps du joueur, le rayon part de dedans

            // trop gros pour etre "devant" (sol, murs) : on regarde seulement ce qui est a moins de 1,5 m
            Vector3 point = c.ClosestPoint(tete);
            if (Vector3.Distance(point, tete) < 1.5f && point.y > tete.y - 1.2f)
                proches += "  - " + c.name + " (" + c.GetType().Name + ")\n";
        }

        if (proches == "")
            Ligne("Colliders : rien de gênant près du joueur");
        else
            Ligne("Colliders à moins de 1,5 m du joueur (le panneau reste cliquable, mais vérifie qu'ils ne sont pas entre toi et lui) :\n" + proches);
    }
}
