using UnityEngine;
using UnityEngine.UI;

// onglets en haut du panneau : une seule section visible a la fois (Ambiance, Décor, Objets)
// l'onglet actif est en couleur d'accent (EtatUI), la section qui arrive apparait en fondu
// le dernier onglet ouvert est garde d'une session a l'autre
// construit par Tools/Créer le menu
public class OngletsPanneau : MonoBehaviour
{
    public StyleUI style;
    public Button[] onglets;     // dans le meme ordre que sections
    public GameObject[] sections;
    public AudioSource sonClic;
    public bool logs = false;

    const string cle = "onglet";
    int actuel = -1;
    CanvasGroup fondu;
    float etat = 1f;

    void Awake()
    {
        for (int i = 0; i < onglets.Length; i++)
        {
            int index = i;
            if (onglets[i] == null) continue;
            if (onglets[i].GetComponent<ClicAuPress>() == null)
                onglets[i].gameObject.AddComponent<ClicAuPress>().logs = logs; // reagit des l'appui, comme les autres boutons
            onglets[i].onClick.AddListener(() => Choisir(index, true));
        }

        int depart = Mathf.Clamp(PlayerPrefs.GetInt(cle, 0), 0, Mathf.Max(0, sections.Length - 1));
        Choisir(depart, false);
    }

    public void Choisir(int index, bool avecSon)
    {
        if (index < 0 || index >= sections.Length || index == actuel) return;
        if (avecSon && sonClic != null) sonClic.Play();

        actuel = index;
        for (int i = 0; i < sections.Length; i++)
            if (sections[i] != null) sections[i].SetActive(i == index);
        for (int i = 0; i < onglets.Length; i++)
        {
            EtatUI e = onglets[i] != null ? onglets[i].GetComponent<EtatUI>() : null;
            if (e != null) e.choisi = i == index;
        }

        // petit fondu de la section qui arrive (pas au premier affichage)
        fondu = sections[index] != null ? sections[index].GetComponent<CanvasGroup>() : null;
        etat = avecSon ? 0f : 1f;
        if (fondu != null) fondu.alpha = StyleUI.Adoucir(etat);

        PlayerPrefs.SetInt(cle, index);
    }

    void Update()
    {
        if (fondu == null || etat >= 1f) return;
        etat = Mathf.MoveTowards(etat, 1f, Time.unscaledDeltaTime / Mathf.Max(0.01f, StyleUI.Ou(style).dureePanneau));
        fondu.alpha = StyleUI.Adoucir(etat);
    }
}
