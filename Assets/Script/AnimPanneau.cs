using UnityEngine;

// ouverture / fermeture du panneau en fondu avec une legere mise a l'echelle,
// et fermeture automatique si personne ne s'en sert pendant "delaiFermeture" secondes
// (ActivitePanneau, sur le fond et chaque bouton / slider, signale quand le rayon est dessus)
[RequireComponent(typeof(CanvasGroup))]
public class AnimPanneau : MonoBehaviour
{
    public StyleUI style;
    public float delaiFermeture = 15f; // en secondes, 0 = jamais

    CanvasGroup groupe;
    Vector3 echelleOuvert;
    bool ouvert = false;
    float etat = 0f; // 0 = ferme, 1 = ouvert
    float dernierUsage;
    bool pret = false;

    public bool Ouvert => ouvert;

    void Preparer()
    {
        if (pret) return;
        groupe = GetComponent<CanvasGroup>();
        echelleOuvert = transform.localScale;
        pret = true;
    }

    void Awake()
    {
        Preparer();
    }

    public void Ouvrir()
    {
        Preparer();
        ouvert = true;
        dernierUsage = Time.unscaledTime;
        groupe.interactable = true;
        groupe.blocksRaycasts = true;
        if (!gameObject.activeSelf)
        {
            etat = 0f;
            Appliquer();
            gameObject.SetActive(true);
        }
    }

    public void Fermer()
    {
        Preparer();
        ouvert = false;
        // le rayon ne peut plus cliquer pendant que le panneau s'en va
        groupe.interactable = false;
        groupe.blocksRaycasts = false;
    }

    public void FermerTout()
    {
        Fermer();
        etat = 0f;
        Appliquer();
        gameObject.SetActive(false);
    }

    // appele tant que le rayon est sur le panneau
    public void Activite()
    {
        dernierUsage = Time.unscaledTime;
    }

    void Update()
    {
        if (ouvert && delaiFermeture > 0f && Time.unscaledTime - dernierUsage > delaiFermeture)
            Fermer();

        float duree = Mathf.Max(0.01f, StyleUI.Ou(style).dureePanneau);
        etat = Mathf.MoveTowards(etat, ouvert ? 1f : 0f, Time.unscaledDeltaTime / duree);
        Appliquer();

        if (!ouvert && etat <= 0f) gameObject.SetActive(false);
    }

    void Appliquer()
    {
        float t = StyleUI.Adoucir(etat);
        groupe.alpha = t;
        transform.localScale = echelleOuvert * Mathf.Lerp(StyleUI.Ou(style).echellePanneauFerme, 1f, t);
    }
}
