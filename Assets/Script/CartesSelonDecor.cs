using UnityEngine;

// sur une grille du panneau (onglets Effets et Décor) : chaque carte qui porte un ConditionDecor
// n'apparait que quand le decor affiche le permet (effet propre a la Foret ou a la plaine, variantes de ciel...)
// verifie a l'ouverture de l'onglet, puis deux fois par seconde (la grille se reorganise toute seule)
public class CartesSelonDecor : MonoBehaviour
{
    ConditionDecor[] cartes;
    ChoixDecor choix;
    float prochaine;

    void OnEnable()
    {
        Verifier();
    }

    void Update()
    {
        if (Time.unscaledTime >= prochaine) Verifier();
    }

    void Verifier()
    {
        prochaine = Time.unscaledTime + 0.5f;
        if (cartes == null) cartes = GetComponentsInChildren<ConditionDecor>(true);
        if (choix == null) choix = FindAnyObjectByType<ChoixDecor>();
        VieDecor vie = null;
        foreach (VieDecor v in FindObjectsByType<VieDecor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (v.isActiveAndEnabled) vie = v;

        foreach (ConditionDecor c in cartes)
        {
            if (c == null) continue;
            bool visible = c.Remplie(choix, vie);
            if (c.gameObject.activeSelf != visible) c.gameObject.SetActive(visible);
        }
    }
}
