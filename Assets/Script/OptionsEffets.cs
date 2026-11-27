using System.Collections.Generic;
using UnityEngine;

// les interrupteurs de l'onglet Effets (et la carte "Sons de nature"), sauvegardes
// les scripts concernes demandent OptionsEffets.Actif("plantes")... ; ils passent par-dessus les reglages des presets
public static class OptionsEffets
{
    // cle, nom affiche, icone, actif par defaut
    // seulement les effets majeurs ; les petits (particules, petales, ondes, champignons, etoiles filantes) sont toujours actifs
    // deux categories dans l'onglet Effets ; les effets du ciel s'additionnent (chacun son bouton)
    public static readonly string[] cles =
        { "aurore", "nebuleuse", "voieLactee", "nuages", "nacres", "parhelies", "cielRose",
          "lumiere", "plantes", "champignons", "vibrations" };
    public static readonly string[] noms =
        { "Aurore boréale", "Nébuleuse", "Voie lactée", "Nuages", "Nuages nacrés", "Parhélies", "Ciel rosé",
          "Lumière", "Végétation animée", "Champignons", "Vibrations" };
    public static readonly string[] icones =
        { "Aurore", "Nebuleuse", "VoieLactee", "Nuages", "Nacres", "Parhelies", "CielRose",
          "Lumiere", "Plantes", "Champignons", "Vibrations" };
    public static readonly bool[] ciel =
        { true, true, true, true, true, true, true,
          false, false, false, false };
    // condition d'affichage dans le menu (ConditionDecor) : "" = toujours, "plantes", "foret", "plaine"
    public static readonly string[] conditions =
        { "foret", "foret", "foret", "plaine", "plaine", "plaine", "plaine",
          "", "plantes", "foret", "" };

    public const string sonsNature = "sonsNature"; // carte de l'onglet Sons, coupee par defaut

    static readonly Dictionary<string, bool> cache = new Dictionary<string, bool>();

    // tout est actif au depart, sauf les sons de nature, la nebuleuse et les parhelies (plus marques)
    static bool ParDefaut(string cle)
    {
        return cle != sonsNature && cle != "nebuleuse" && cle != "parhelies";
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
