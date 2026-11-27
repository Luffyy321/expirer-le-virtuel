using System.Collections.Generic;
using UnityEngine;

// A mettre sur un QUAD (le pochoir). Son image (PNG) a une plaque opaque et un trou transparent.
// La peinture ne passe que par le trou, et suit exactement ses contours.
public class PaintStencil : MonoBehaviour
{
    public static List<PaintStencil> actifs = new List<PaintStencil>();

    public Texture2D masque;           // plaque = opaque, trou en forme de motif = transparent
    public float distanceMax = 0.15f;  // distance max entre le pochoir et le mur pour qu'il bloque la peinture

    void OnEnable()
    {
        actifs.Add(this);
    }

    void OnDisable()
    {
        actifs.Remove(this);
    }

    void Start()
    {
        // l'image sert aussi d'aspect visuel a la plaque
        Renderer r = GetComponent<Renderer>();
        if (r != null && masque != null)
            r.material.mainTexture = masque;
    }

    // visible dans la Scene view : fleche bleue = direction vers le mur, boite = zone ou le pochoir agit
    void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(new Vector3(0f, 0f, distanceMax * 0.5f / Mathf.Max(0.001f, transform.lossyScale.z)),
                            new Vector3(1f, 1f, distanceMax / Mathf.Max(0.001f, transform.lossyScale.z)));

        Gizmos.color = Color.blue;
        Gizmos.DrawLine(Vector3.zero, new Vector3(0f, 0f, 1f));
    }
}