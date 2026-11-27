using UnityEngine;

// sur une carte du panneau : elle n'apparait que si le decor affiche remplit la condition (verifie par CartesSelonDecor)
//   "plantes"  : le decor affiche a des plantes qui respirent
//   "foret"    : la Foret (nom du decor qui contient "for")
//   "plaine"   : un decor de jour (tous les autres)
//   "decor:N"  : le decor n° N de ChoixDecor (variantes de ciel)
public class ConditionDecor : MonoBehaviour
{
    public string condition = "";

    public bool Remplie(ChoixDecor choix, VieDecor vie)
    {
        if (string.IsNullOrEmpty(condition)) return true;
        int index = choix != null ? choix.choix : -1;
        string nom = choix != null && index >= 0 && index < choix.decors.Length && choix.decors[index] != null
                   ? choix.decors[index].name.ToLower() : "";

        if (condition == "plantes") return vie != null && vie.plantes != null && vie.plantes.Length > 0 && vie.amplitudeRespiration > 0f;
        if (condition == "foret") return nom.Contains("for");
        if (condition == "plaine") return nom != "" && !nom.Contains("for");
        if (condition.StartsWith("decor:") && int.TryParse(condition.Substring(6), out int n)) return n == index;
        return true;
    }
}
