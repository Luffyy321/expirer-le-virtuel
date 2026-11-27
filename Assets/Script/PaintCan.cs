using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// A mettre sur chaque bombe de peinture (objet avec un collider).
// Le XR Simple Interactable est ajoute automatiquement au lancement si besoin.
// Quand on selectionne la bombe (rayon de la manette + bouton Grab), la couleur du spray change.
public class PaintCan : MonoBehaviour
{
    public Color couleur = Color.red;
    public PaintSpray spray;                 // si vide, on le cherche tout seul dans la scene
    public Renderer rendererCouleur;         // la partie de la bombe a teinter (optionnel)
    public AudioSource sonChoix;             // optionnel : petit son quand on choisit la bombe

    // test sans manette : clic gauche en visant la bombe avec le centre de la camera
    public bool autoriserSourisDebug = true;
    public float distanceSourisDebug = 5f;

    XRSimpleInteractable interactable;

    void Awake()
    {
        interactable = GetComponent<XRSimpleInteractable>();
        if (interactable == null)
            interactable = gameObject.AddComponent<XRSimpleInteractable>();

        interactable.selectEntered.AddListener(_ => Choisir());
    }

    void Start()
    {
        if (spray == null)
            spray = FindFirstObjectByType<PaintSpray>();

        if (rendererCouleur != null)
            rendererCouleur.material.color = couleur;
    }

    void OnDestroy()
    {
        if (interactable != null)
            interactable.selectEntered.RemoveAllListeners();
    }

    void Update()
    {
        if (!autoriserSourisDebug || Mouse.current == null || Camera.main == null) return;
        if (!Mouse.current.leftButton.wasPressedThisFrame) return;

        Ray rayon = new Ray(Camera.main.transform.position, Camera.main.transform.forward);
        if (Physics.Raycast(rayon, out RaycastHit hit, distanceSourisDebug))
        {
            if (hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform))
                Choisir();
        }
    }

    public void Choisir()
    {
        if (spray == null) return;

        spray.DefinirCouleur(couleur);
        Debug.Log("PaintCan : couleur choisie " + couleur);

        if (sonChoix != null)
            sonChoix.Play();
    }
}