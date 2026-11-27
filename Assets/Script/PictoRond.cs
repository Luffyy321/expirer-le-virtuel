using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// rendu d'un pictogramme rond du panneau (sons, decors, objets), avec les couleurs de StyleUI :
// - actif (son allume, ou decor / objet choisi) : anneau lumineux couleur d'accent, icone claire
// - inactif (son coupe, ou autre choix) : rond plus terne, icone grise
// - survol : le rond grossit un peu et s'eclaircit ; appui : il s'enfonce legerement
// pose sur le bouton rond par Tools/Créer le menu ; "actif" est change par MixeurAmbiance, SonRythme, MenuAmbiance, RepereRespiration
public class PictoRond : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public StyleUI style;
    public bool actif = true;

    public Image fond;     // le rond sombre
    public Image anneau;   // l'anneau autour
    public Image icone;    // le dessin au trait
    public TMP_Text nom;   // sous le rond (optionnel)
    public CanvasGroup reglage; // le slider sous le nom (optionnel), attenue quand le son est coupe

    public float grossissement = 1.08f;
    public Color couleurFond = new Color(0.03f, 0.04f, 0.06f, 0.85f);
    public Color couleurFondSurvol = new Color(0.13f, 0.14f, 0.19f, 0.9f);

    bool survol, appui, premiere = true;
    Color cFond, cAnneau, cIcone, cNom;
    float echelle = 1f, alphaReglage = 1f;

    void OnDisable()
    {
        survol = false;
        appui = false;
        premiere = true;
    }

    public void OnPointerEnter(PointerEventData e) { survol = true; }
    public void OnPointerExit(PointerEventData e) { survol = false; appui = false; }
    public void OnPointerDown(PointerEventData e) { appui = true; }
    public void OnPointerUp(PointerEventData e) { appui = false; }

    void Update()
    {
        StyleUI s = StyleUI.Ou(style);
        Color accent = s.Accent();
        float d = premiere ? 0f : s.dureeSurvol;
        premiere = false;

        Color terne = s.texteDoux;
        terne.a *= 0.55f;

        Color vFond = survol ? couleurFondSurvol : couleurFond;
        if (!actif) vFond.a *= 0.7f;
        Color vAnneau = actif ? accent : Transparent(s.texte, survol ? 0.25f : 0.08f);
        Color vIcone = actif ? s.texte : (survol ? s.texteDoux : terne);
        Color vNom = actif ? s.texte : s.texteDoux;

        cFond = StyleUI.Suivre(cFond, vFond, d);
        cAnneau = StyleUI.Suivre(cAnneau, vAnneau, d);
        cIcone = StyleUI.Suivre(cIcone, vIcone, d);
        cNom = StyleUI.Suivre(cNom, vNom, d);
        echelle = StyleUI.Suivre(echelle, appui ? 0.96f : (survol ? grossissement : 1f), d * 0.7f);
        alphaReglage = StyleUI.Suivre(alphaReglage, actif ? 1f : 0.4f, d);

        if (fond != null) fond.color = cFond;
        if (anneau != null) anneau.color = cAnneau;
        if (icone != null) icone.color = cIcone;
        if (nom != null) nom.color = cNom;
        if (reglage != null) reglage.alpha = alphaReglage;
        transform.localScale = Vector3.one * echelle;
    }

    static Color Transparent(Color c, float a)
    {
        c.a = a;
        return c;
    }
}
