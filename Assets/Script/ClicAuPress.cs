using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ajoute sur les boutons du panneau : le bouton reagit des l'appui de la gachette, comme les sliders
// (le clic normal d'Unity n'arrive qu'au relachement, et seulement si le rayon est encore sur le bouton)
[RequireComponent(typeof(Button))]
public class ClicAuPress : MonoBehaviour, IPointerDownHandler
{
    Button bouton;

    void Awake()
    {
        bouton = GetComponent<Button>();
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left || !bouton.IsInteractable()) return;
        e.eligibleForClick = false; // sinon le bouton serait declenche une deuxieme fois au relachement
        bouton.onClick.Invoke();
    }

    // ajoute le composant s'il manque
    public static void Ajouter(Button b)
    {
        if (b.GetComponent<ClicAuPress>() == null) b.gameObject.AddComponent<ClicAuPress>();
    }
}
