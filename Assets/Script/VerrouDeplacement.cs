using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

// sur le XR Origin : le joueur ne peut ni se deplacer ni tourner avec les manettes
// - au lancement, coupe tous les fournisseurs de locomotion (sauf la gravite) et le dit dans la console
// - a chaque frame, recoupe ceux qui se seraient rallumes, et remet le XR Origin a sa place s'il a glisse
//   ou tourne. La HAUTEUR reste libre : la gravite du rig pose le joueur sur le sol (la bloquer creait un
//   aller-retour a chaque frame, et les objets du cercle, places autour du XR Origin, sautaient)
// - passe avant tous les autres scripts (ordre -1000) : CerclePierres lit toujours une position deja corrigee
// la tete reste libre : le casque (et le simulateur au clavier) bougent la camera, pas le XR Origin
// pose par Tools/Bloquer le déplacement (appele par Tools/Créer le menu)
[DefaultExecutionOrder(-1000)]
public class VerrouDeplacement : MonoBehaviour
{
    public bool logs = true;

    Vector3 position;
    float angleY;
    LocomotionProvider[] fournisseurs; // cherches une seule fois (pas de recherche a chaque frame)
    int corrections;
    float prochainBilan;

    void Start()
    {
        position = transform.position;
        angleY = transform.eulerAngles.y;
        int n = Couper(false);
        if (logs) Debug.Log("VerrouDeplacement : " + n + " fournisseur(s) de locomotion coupé(s), XR Origin fixé à x = "
                            + position.x.ToString("0.00") + ", z = " + position.z.ToString("0.00") + " (hauteur libre pour la gravité)");
        prochainBilan = Time.time + 5f;
    }

    // avant les autres scripts, puis apres tous les deplacements de la frame
    void Update() { Verifier("Update"); }
    void LateUpdate() { Verifier("LateUpdate"); }

    void Verifier(string moment)
    {
        Couper(true);

        Vector3 p = transform.position;
        float dx = p.x - position.x, dz = p.z - position.z;
        float dAngle = Mathf.DeltaAngle(transform.eulerAngles.y, angleY);
        if (dx * dx + dz * dz > 1e-8f || Mathf.Abs(dAngle) > 0.01f)
        {
            corrections++;
            if (logs && corrections <= 5)
                Debug.LogWarning("VerrouDeplacement (" + moment + ") : XR Origin déplacé de " + Mathf.Sqrt(dx * dx + dz * dz).ToString("0.0000")
                                 + " m et tourné de " + dAngle.ToString("0.00") + "°, remis en place");
            transform.SetPositionAndRotation(new Vector3(position.x, p.y, position.z), Quaternion.Euler(0f, angleY, 0f));
        }

        if (logs && Time.time >= prochainBilan)
        {
            if (corrections > 5) Debug.LogWarning("VerrouDeplacement : " + corrections + " corrections ces 5 dernières secondes");
            corrections = 0;
            prochainBilan = Time.time + 5f;
        }
    }

    int Couper(bool avertir)
    {
        if (fournisseurs == null)
            fournisseurs = FindObjectsByType<LocomotionProvider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int n = 0;
        foreach (LocomotionProvider l in fournisseurs)
        {
            if (l == null || !l.enabled || l.GetType().Name == "GravityProvider") continue;
            l.enabled = false;
            n++;
            if (avertir && logs) Debug.LogWarning("VerrouDeplacement : " + l.GetType().Name + " (" + l.name + ") s'était rallumé, recoupé");
        }
        return n;
    }
}
