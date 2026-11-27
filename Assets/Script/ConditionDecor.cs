using UnityEngine;

// sur une carte du panneau : elle n'apparait que si le decor affiche remplit la condition (verifie par CartesSelonDecor)
//   "plantes" : le decor affiche a des plantes qui respirent
//   "foret"   : la Foret (nom du decor qui contient "for")
//   "plaine"  : un decor de jour (tous les autres)
public class ConditionDecor : MonoBehaviour
{
    public string condition = "";

    public bool Remplie(ChoixDecor choix, VieDecor vie)
    {
        bool foret = choix.decors[choix.choix].name.ToLower().Contains("for");
        if (condition == "plantes") return vie != null && vie.plantes.Length > 0;
        if (condition == "foret") return foret;
        if (condition == "plaine") return !foret;
        return true;
    }
}
