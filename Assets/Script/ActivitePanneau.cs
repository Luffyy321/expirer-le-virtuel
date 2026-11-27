using UnityEngine;
using UnityEngine.EventSystems;

// ajoute par MenuAmbiance sur le fond du panneau et sur chaque bouton / slider :
// garde le panneau ouvert tant que le rayon est dessus (fermeture auto apres 15 s sans usage)
public class ActivitePanneau : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
{
    AnimPanneau anim;
    bool survole;

    void Awake()
    {
        anim = GetComponentInParent<AnimPanneau>(true);
    }

    void Update()
    {
        if (survole) anim.Activite();
    }

    void OnDisable()
    {
        survole = false; // pas d'evenement "sortie" quand le panneau se ferme
    }

    public void OnPointerEnter(PointerEventData e)
    {
        survole = true;
        anim.Activite();
    }

    public void OnPointerExit(PointerEventData e)
    {
        survole = false;
    }

    public void OnPointerDown(PointerEventData e)
    {
        anim.Activite();
    }
}
