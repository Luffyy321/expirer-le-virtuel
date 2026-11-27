using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// rendu des boutons et sliders du panneau, avec les couleurs de StyleUI :
// - survol : fond plus clair + fin contour couleur d'accent (slider : la poignee grossit)
// - appui : un peu plus sombre et legerement enfonce
// - choisi (le decor ou l'objet actuel) : fond couleur d'accent + petit point
// mis par Tools/Créer le menu ; MenuAmbiance change "choisi"
public class EtatUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public StyleUI style;
    public bool choisi = false;

    [Header("Bouton")]
    public Image fond;
    public Image contour;   // rectangle arrondi vide, visible au survol
    public Image point;     // petit rond devant le texte du choix actuel
    public TMP_Text texte;
    public Image icone;

    [Header("Slider")]
    public Image piste;
    public Image remplissage;
    public RectTransform poignee;
    public float taillePoignee = 28f;
    public float taillePoigneeSurvol = 36f;

    bool survol = false;
    bool appui = false;
    bool premiere = true;

    Color cFond, cContour, cPoint, cTexte, cIcone, cPiste, cRemplissage;
    float tPoignee, echelle = 1f;

    void OnDisable()
    {
        survol = false;
        appui = false;
        premiere = true; // a la prochaine ouverture les couleurs sont mises d'un coup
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

        // couleurs visees selon l'etat
        Color vFond = choisi ? accent : (appui ? s.surfaceAppui : (survol ? s.surfaceSurvol : s.surface));
        if (choisi && survol) vFond = Color.Lerp(accent, Color.white, 0.15f);
        Color vContour = survol && !choisi ? accent : Transparent(accent);
        Color vPoint = choisi ? s.texteSurAccent : Transparent(s.texteSurAccent);
        Color vTexte = choisi ? s.texteSurAccent : s.texte;
        Color vIcone = survol ? accent : s.texteDoux;
        Color vPiste = survol || appui ? s.surfaceSurvol : s.surface;

        cFond = StyleUI.Suivre(cFond, vFond, d);
        cContour = StyleUI.Suivre(cContour, vContour, d);
        cPoint = StyleUI.Suivre(cPoint, vPoint, d);
        cTexte = StyleUI.Suivre(cTexte, vTexte, d);
        cIcone = StyleUI.Suivre(cIcone, vIcone, d);
        cPiste = StyleUI.Suivre(cPiste, vPiste, d);
        cRemplissage = StyleUI.Suivre(cRemplissage, accent, d);
        tPoignee = StyleUI.Suivre(tPoignee, survol || appui ? taillePoigneeSurvol : taillePoignee, d);
        echelle = StyleUI.Suivre(echelle, appui && poignee == null ? 0.97f : 1f, d * 0.5f);

        if (fond != null) fond.color = cFond;
        if (contour != null) contour.color = cContour;
        if (point != null) point.color = cPoint;
        if (texte != null) texte.color = cTexte;
        if (icone != null) icone.color = cIcone;
        if (piste != null) piste.color = cPiste;
        if (remplissage != null) remplissage.color = cRemplissage;
        if (poignee != null) poignee.sizeDelta = new Vector2(tPoignee, tPoignee);
        transform.localScale = Vector3.one * echelle;
    }

    static Color Transparent(Color c)
    {
        c.a = 0f;
        return c;
    }
}
