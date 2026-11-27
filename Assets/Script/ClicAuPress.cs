using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ajoute par MenuAmbiance sur les boutons du panneau :
// le bouton reagit des l'appui de la gachette, comme les sliders,
// au lieu d'attendre le relachement (le clic normal d'Unity n'arrive qu'au relachement,
// et seulement si le rayon est encore sur le meme bouton a ce moment-la)
[RequireComponent(typeof(Button))]
public class ClicAuPress : MonoBehaviour, IPointerDownHandler
{
    public bool logs = true;

    Button bouton;

    void Awake()
    {
        bouton = GetComponent<Button>();
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left) return;
        if (!bouton.IsActive() || !bouton.IsInteractable()) return;

        // le clic du relachement est annule, sinon le bouton serait declenche deux fois
        e.eligibleForClick = false;

        if (logs) Debug.Log("panneau : bouton déclenché à l'appui : " + name);
        bouton.onClick.Invoke();
    }
}
