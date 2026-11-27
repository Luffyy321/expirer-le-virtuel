using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

// sur le XR Origin : le joueur ne peut ni se deplacer ni tourner avec les manettes
// - coupe tous les fournisseurs de locomotion (sauf la gravite), et les recoupe s'ils se rallument
// - remet le XR Origin a sa place s'il glisse ou tourne ; la hauteur reste libre pour la gravite
// - passe avant les autres scripts : CerclePierres lit toujours une position deja corrigee
// la tete reste libre : le casque (et le simulateur au clavier) bougent la camera, pas le XR Origin
[DefaultExecutionOrder(-1000)]
public class VerrouDeplacement : MonoBehaviour
{
    Vector3 position;
    float angleY;
    LocomotionProvider[] fournisseurs;

    void Start()
    {
        position = transform.position;
        angleY = transform.eulerAngles.y;
        fournisseurs = FindObjectsByType<LocomotionProvider>(FindObjectsInactive.Include);
    }

    // avant les autres scripts, puis apres tous les deplacements de la frame
    void Update() { Verifier(); }
    void LateUpdate() { Verifier(); }

    void Verifier()
    {
        foreach (LocomotionProvider l in fournisseurs)
            if (l.enabled && l.GetType().Name != "GravityProvider") l.enabled = false;

        Vector3 p = transform.position;
        bool glisse = Mathf.Abs(p.x - position.x) > 0.0001f || Mathf.Abs(p.z - position.z) > 0.0001f;
        if (glisse || Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, angleY)) > 0.01f)
            transform.SetPositionAndRotation(new Vector3(position.x, p.y, position.z), Quaternion.Euler(0f, angleY, 0f));
    }
}
