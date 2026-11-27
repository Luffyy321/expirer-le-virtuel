using UnityEngine;
using UnityEngine.UI;

// donne a ce texte ou cette image la couleur d'accent du decor (titres du panneau)
[RequireComponent(typeof(Graphic))]
public class TeinteAccent : MonoBehaviour
{
    public StyleUI style;
    [Range(0f, 1f)] public float opacite = 1f;

    Graphic graphique;

    void Awake()
    {
        graphique = GetComponent<Graphic>();
    }

    void OnEnable()
    {
        if (graphique != null) graphique.color = Couleur(); // pas de fondu a l'ouverture
    }

    void Update()
    {
        graphique.color = StyleUI.Suivre(graphique.color, Couleur(), StyleUI.Ou(style).dureeSurvol);
    }

    Color Couleur()
    {
        Color c = StyleUI.Ou(style).Accent();
        c.a *= opacite;
        return c;
    }
}
