using UnityEngine;
using UnityEngine.UI;

// onglets en haut du panneau (Sons, Effets, Décor, Objets) : une seule section visible a la fois
// l'onglet actif est en couleur d'accent (EtatUI), la section qui arrive apparait en fondu
// le dernier onglet ouvert est garde d'une session a l'autre
public class OngletsPanneau : MonoBehaviour
{
    public StyleUI style;
    public Button[] onglets; // dans le meme ordre que sections
    public GameObject[] sections;
    public AudioSource sonClic;

    int actuel = -1;
    CanvasGroup fondu;
    float etat = 1f;

    void Awake()
    {
        for (int i = 0; i < onglets.Length; i++)
        {
            int index = i;
            ClicAuPress.Ajouter(onglets[i]);
            onglets[i].onClick.AddListener(() => Choisir(index, true));
        }
        Choisir(Mathf.Clamp(PlayerPrefs.GetInt("onglet", 0), 0, sections.Length - 1), false);
    }

    void Choisir(int index, bool avecSon)
    {
        if (index == actuel) return;
        if (avecSon) sonClic.Play();

        actuel = index;
        for (int i = 0; i < sections.Length; i++) sections[i].SetActive(i == index);
        for (int i = 0; i < onglets.Length; i++) onglets[i].GetComponent<EtatUI>().choisi = i == index;

        // petit fondu de la section qui arrive (pas au premier affichage)
        fondu = sections[index].GetComponent<CanvasGroup>();
        etat = avecSon ? 0f : 1f;
        fondu.alpha = StyleUI.Adoucir(etat);
        PlayerPrefs.SetInt("onglet", index);
    }

    void Update()
    {
        if (etat >= 1f) return;
        etat = Mathf.MoveTowards(etat, 1f, Time.unscaledDeltaTime / StyleUI.Ou(style).dureePanneau);
        fondu.alpha = StyleUI.Adoucir(etat);
    }
}
