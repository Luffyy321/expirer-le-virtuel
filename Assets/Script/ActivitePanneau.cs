using UnityEngine;
using UnityEngine.EventSystems;

// ajoute par MenuAmbiance sur le fond du panneau et sur chaque bouton / slider :
// - garde le panneau ouvert tant que le rayon est dessus (fermeture auto apres 15 s sans usage)
// - affiche dans la console survol / appui / clic si "logs" est coche (pour verifier que le rayon touche bien)
public class ActivitePanneau : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerClickHandler
{
    public bool logs = false;

    AnimPanneau anim;
    bool survole = false;

    void Awake()
    {
        anim = GetComponentInParent<AnimPanneau>(true);
    }

    void Update()
    {
        if (survole && anim != null) anim.Activite();
    }

    void OnDisable()
    {
        survole = false; // pas d'evenement "sortie" quand le panneau se ferme
    }

    public void OnPointerEnter(PointerEventData e)
    {
        survole = true;
        if (anim != null) anim.Activite();
        if (logs) Debug.Log("panneau : survol de " + name);
    }

    public void OnPointerExit(PointerEventData e)
    {
        survole = false;
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (anim != null) anim.Activite();
        if (logs) Debug.Log("panneau : appui sur " + name);
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (logs) Debug.Log("panneau : clic sur " + name);
    }
}
