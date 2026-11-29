using System.Collections.Generic;
using UnityEngine;

// les interrupteurs de l'onglet Effets (CarteOption), sauvegardes
// les scripts concernes demandent OptionsEffets.Actif("plantes")... ; ils passent par-dessus les reglages des presets
// cles : aurore, nebuleuse, voieLactee, nuages, nacres, parhelies, cielRose, lumiere, plantes, champignons, vibrations
public static class OptionsEffets
{
    static readonly Dictionary<string, bool> cache = new Dictionary<string, bool>();

    // tout est actif au depart, sauf la nebuleuse et les parhelies (plus marques)
    static bool ParDefaut(string cle)
    {
        return cle != "nebuleuse" && cle != "parhelies";
    }

    public static bool Actif(string cle)
    {
        if (cache.TryGetValue(cle, out bool v)) return v;
        v = PlayerPrefs.GetInt("effet_" + cle, ParDefaut(cle) ? 1 : 0) == 1;
        cache[cle] = v;
        return v;
    }

    public static void Regler(string cle, bool actif)
    {
        cache[cle] = actif;
        PlayerPrefs.SetInt("effet_" + cle, actif ? 1 : 0);
        PlayerPrefs.Save();
    }
}
