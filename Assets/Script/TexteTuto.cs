using TMPro;
using UnityEngine;

// affiche le texte du tuto en fondu avec une legere montee
// Afficher("...") : l'ancien texte s'en va en montant, le nouveau arrive par en dessous
// Effacer() : le texte disparait en montant
[RequireComponent(typeof(TMP_Text))]
[RequireComponent(typeof(CanvasGroup))]
public class TexteTuto : MonoBehaviour
{
    public StyleUI style;
    public float montee = 0.03f; // en metres, la hauteur du petit mouvement

    TMP_Text texte;
    CanvasGroup groupe;
    RectTransform rt;
    Vector2 positionRepos;

    string prochain = null;   // texte en attente pendant que l'ancien disparait
    bool visible = false;     // vrai = on va vers "affiche"
    float etat = 0f;          // 0 = cache, 1 = affiche
    bool enSortie = false;    // vrai pendant la disparition (le texte monte au-dessus)

    void Awake()
    {
        texte = GetComponent<TMP_Text>();
        groupe = GetComponent<CanvasGroup>();
        rt = GetComponent<RectTransform>();
        positionRepos = rt.anchoredPosition;

        groupe.alpha = 0f;
        groupe.interactable = false;
        groupe.blocksRaycasts = false;
        texte.text = "";
    }

    public void Afficher(string nouveau)
    {
        if (etat <= 0f && !visible)
        {
            // rien a l'ecran : on affiche directement
            texte.text = nouveau;
            prochain = null;
            visible = true;
            enSortie = false;
            return;
        }

        // un texte est la : il part d'abord, le nouveau viendra ensuite
        prochain = nouveau;
        visible = false;
        enSortie = true;
    }

    public void Effacer()
    {
        prochain = null;
        visible = false;
        enSortie = true;
    }

    void Update()
    {
        float duree = Mathf.Max(0.01f, StyleUI.Ou(style).dureeFondu);
        etat = Mathf.MoveTowards(etat, visible ? 1f : 0f, Time.deltaTime / duree);

        // fin de la disparition : on passe au texte suivant s'il y en a un
        if (!visible && etat <= 0f)
        {
            enSortie = false;
            if (prochain != null)
            {
                texte.text = prochain;
                prochain = null;
                visible = true;
            }
            else texte.text = "";
        }

        float t = StyleUI.Adoucir(etat);
        groupe.alpha = t;

        // la montee est donnee en metres : on la convertit dans les unites du Canvas
        float echelle = rt.parent != null ? Mathf.Max(0.0001f, rt.parent.lossyScale.y) : 1f;
        float decalage = (1f - t) * montee / echelle;
        rt.anchoredPosition = positionRepos + Vector2.up * (enSortie ? decalage : -decalage);
    }
}
