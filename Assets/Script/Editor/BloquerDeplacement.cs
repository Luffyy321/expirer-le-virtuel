using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

// Tools/Bloquer le déplacement : le joueur reste a sa place (appele aussi par Tools/Créer le menu)
// - coupe tous les "locomotion providers" du XR Origin : deplacement continu, teleportation, rotation au stick
//   ou par crans, deplacement par saisie, escalade, saut...
// - coupe les rayons de teleportation des manettes
// - garde le suivi de la tete (rotation ET position : les petits mouvements naturels evitent la nausee)
public static class BloquerDeplacement
{
    [MenuItem("Tools/Bloquer le déplacement")]
    static void Menu()
    {
        Bloquer();
    }

    public static void Bloquer()
    {
        XROrigin origin = Object.FindAnyObjectByType<XROrigin>(FindObjectsInactive.Include);
        if (origin == null)
        {
            Debug.LogWarning("Bloquer le déplacement : pas de XR Origin dans la scène");
            return;
        }
        string rapport = "=== Déplacement bloqué ===\n";
        int coupes = 0;

        // la locomotion peut etre sous le XR Origin ou a cote (objet "Locomotion" du rig XRI) : on cherche dans toute la scene
        foreach (LocomotionProvider l in Object.FindObjectsByType<LocomotionProvider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l.GetType().Name == "GravityProvider") continue; // garde les pieds au sol, ne deplace pas
            if (!l.enabled) continue;
            Undo.RecordObject(l, "Bloquer le déplacement");
            l.enabled = false;
            EditorUtility.SetDirty(l);
            rapport += "coupé : " + l.GetType().Name + " (" + l.gameObject.name + ")\n";
            coupes++;
        }

        foreach (MonoBehaviour m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m == null) continue;
            string type = m.GetType().Name;

            // le gestionnaire d'entrees des manettes du rig XRI : plus de teleportation ni de mouvement au stick
            if (type == "ControllerInputActionManager")
            {
                SerializedObject so = new SerializedObject(m);
                bool change = false;
                change |= Mettre(so, "m_TeleportInteractor");
                change |= Mettre(so, "m_SmoothMotionEnabled", false);
                change |= Mettre(so, "m_SmoothTurnEnabled", false);
                if (change)
                {
                    so.ApplyModifiedProperties();
                    rapport += "manette « " + m.gameObject.name + " » : téléportation et mouvement au stick retirés\n";
                    coupes++;
                }
            }

            // les rayons de teleportation (objets "Teleport Interactor" du rig)
            if (type.Contains("Interactor") && m.gameObject.name.ToLower().Contains("teleport") && m.gameObject.activeSelf)
            {
                Undo.RecordObject(m.gameObject, "Bloquer le déplacement");
                m.gameObject.SetActive(false);
                rapport += "rayon de téléportation désactivé : " + m.gameObject.name + "\n";
                coupes++;
            }
        }

        // au lancement aussi : recoupe ce qui se rallumerait et garde le XR Origin a sa place
        if (origin.GetComponent<VerrouDeplacement>() == null)
        {
            Undo.AddComponent<VerrouDeplacement>(origin.gameObject);
            rapport += "verrou ajouté sur « " + origin.name + " » (VerrouDeplacement)\n";
        }

        if (coupes == 0) rapport += "rien à couper (déjà bloqué)\n";
        rapport += "suivi de la tête gardé (rotation et position)";
        EditorSceneManager.MarkSceneDirty(origin.gameObject.scene);
        Debug.Log(rapport);
    }

    // met une reference a vide
    static bool Mettre(SerializedObject so, string nom)
    {
        SerializedProperty p = so.FindProperty(nom);
        if (p == null || p.propertyType != SerializedPropertyType.ObjectReference || p.objectReferenceValue == null) return false;
        p.objectReferenceValue = null;
        return true;
    }

    static bool Mettre(SerializedObject so, string nom, bool valeur)
    {
        SerializedProperty p = so.FindProperty(nom);
        if (p == null || p.propertyType != SerializedPropertyType.Boolean || p.boolValue == valeur) return false;
        p.boolValue = valeur;
        return true;
    }
}
