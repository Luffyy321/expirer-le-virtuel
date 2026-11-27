using UnityEngine;
using UnityEngine.UI;

// un rond de l'onglet Effets (ou "Sons de nature") : allume / eteint une option d'OptionsEffets
// pose sur le bouton par Tools/Créer le menu
[RequireComponent(typeof(Button))]
public class CarteOption : MonoBehaviour
{
    public string cle;
    public PictoRond picto;
    public AudioSource sonClic;

    void Start()
    {
        Button b = GetComponent<Button>();
        if (GetComponent<ClicAuPress>() == null) gameObject.AddComponent<ClicAuPress>().logs = false;
        b.onClick.AddListener(Basculer);
        if (picto != null) picto.actif = OptionsEffets.Actif(cle);
    }

    void Basculer()
    {
        bool actif = !OptionsEffets.Actif(cle);
        OptionsEffets.Regler(cle, actif);
        if (picto != null) picto.actif = actif;
        if (sonClic != null) sonClic.Play();
    }
}
