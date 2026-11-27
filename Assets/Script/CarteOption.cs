using UnityEngine;
using UnityEngine.UI;

// un rond de l'onglet Effets (ou "Sons de nature") : allume / eteint une option d'OptionsEffets
[RequireComponent(typeof(Button))]
public class CarteOption : MonoBehaviour
{
    public string cle;
    public PictoRond picto;
    public AudioSource sonClic;

    void Start()
    {
        Button b = GetComponent<Button>();
        ClicAuPress.Ajouter(b);
        b.onClick.AddListener(Basculer);
        picto.actif = OptionsEffets.Actif(cle);
    }

    void Basculer()
    {
        bool actif = !OptionsEffets.Actif(cle);
        OptionsEffets.Regler(cle, actif);
        picto.actif = actif;
        sonClic.Play();
    }
}
