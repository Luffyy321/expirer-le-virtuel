using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools/Générer les souffles : cree Assets/Audio/Guide/Inspiration.wav et Expiration.wav
// un souffle humain doux : bruit rose filtre en passe-bande (500 - 2 000 Hz), enveloppe naturelle,
// duree = dureePhase de RespirationCarree, volume bas (-18 dB), aucun clic (fondus aux deux bouts)
// joues par SonSouffle (carte "Souffle" de l'onglet Sons) au debut de "inspire" et de "souffle"
// on peut les remplacer par ses propres fichiers : le nom doit contenir "inspi" / "expi"
public static class GenererSouffles
{
    public const string cheminInspiration = GenererNappe.dossier + "/Inspiration.wav";
    public const string cheminExpiration = GenererNappe.dossier + "/Expiration.wav";

    const int fe = 44100;
    const float niveauSortie = -18f;
    const float fonduEntree = 0.05f;
    const float fonduSortie = 0.3f; // courbe douce (cosinus) : aucun claquement a la fin
    public const string version = "souffle v2"; // marque dans l'importeur : Tools/Créer le menu regenere les anciens fichiers

    [MenuItem("Tools/Générer les souffles")]
    static void Menu()
    {
        float duree = Generer();
        SonSouffle souffle = Object.FindAnyObjectByType<SonSouffle>(FindObjectsInactive.Include);
        if (souffle != null)
        {
            Undo.RecordObject(souffle, "Générer les souffles");
            souffle.clipInspiration = AssetDatabase.LoadAssetAtPath<AudioClip>(cheminInspiration);
            souffle.clipExpiration = AssetDatabase.LoadAssetAtPath<AudioClip>(cheminExpiration);
            EditorUtility.SetDirty(souffle);
            EditorSceneManager.MarkSceneDirty(souffle.gameObject.scene);
        }
        Debug.Log("Souffles générés (" + duree.ToString("0.#") + " s chacun) : " + cheminInspiration + ", " + cheminExpiration
                  + (souffle != null ? " ; reliés à la carte Souffle" : ""));
    }

    // renvoie la duree utilisee
    public static float Generer()
    {
        RespirationCarree respiration = Object.FindAnyObjectByType<RespirationCarree>(FindObjectsInactive.Include);
        float duree = respiration != null ? Mathf.Max(1f, respiration.dureePhase) : 5f;
        Directory.CreateDirectory(GenererNappe.dossier);
        Creer(cheminInspiration, duree, true, 11);
        Creer(cheminExpiration, duree, false, 23);
        return duree;
    }

    static void Creer(string chemin, float duree, bool inspiration, int graine)
    {
        int n = Mathf.RoundToInt(duree * fe);
        float[] g = new float[n], d = new float[n];
        uint x = (uint)(graine * 2654435761u + 1u);
        uint y = x ^ 0x9E3779B9u; // deuxieme bruit pour la droite : un souffle un peu large

        float[] b = new float[6], hp = new float[4], hpEntree = new float[4], lp = new float[4];
        float coefHp = Mathf.Exp(-2f * Mathf.PI * 500f / fe);
        float lent = 0f; // petite irregularite lente du debit d'air

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)(n - 1);
            float env = Enveloppe(t, inspiration);
            float debut = i / (float)fe, reste = (n - 1 - i) / (float)fe;
            env *= Doux(debut / fonduEntree) * Doux(reste / fonduSortie);

            x = Xor(x);
            lent += (Blanc(x) * 0.5f - lent) * 0.0004f;
            env *= 1f + lent * 0.6f;

            // l'air plus fort sonne un peu plus clair : le passe-bas suit l'enveloppe (1 100 a 2 000 Hz)
            float coefLp = 1f - Mathf.Exp(-2f * Mathf.PI * Mathf.Lerp(1100f, 2000f, env) / fe);

            x = Xor(x);
            y = Xor(y);
            g[i] = Filtrer(Rose(Blanc(x), b, 0), hp, hpEntree, lp, 0, coefHp, coefLp) * env;
            d[i] = Filtrer(Rose(Blanc(y), b, 3), hp, hpEntree, lp, 2, coefHp, coefLp) * env;
        }

        // le filtre peut laisser un reste infime : les derniers echantillons valent exactement zero
        for (int i = Mathf.Max(0, n - 64); i < n; i++) { g[i] = 0f; d[i] = 0f; }
        g[0] = 0f; d[0] = 0f;

        float crete = 1e-6f;
        for (int i = 0; i < n; i++) crete = Mathf.Max(crete, Mathf.Abs(g[i]), Mathf.Abs(d[i]));
        Ecrire(chemin, g, d, Mathf.Pow(10f, niveauSortie / 20f) / crete);

        AssetDatabase.ImportAsset(chemin);
        AudioImporter importeur = (AudioImporter)AssetImporter.GetAtPath(chemin);
        AudioImporterSampleSettings reglages = importeur.defaultSampleSettings;
        reglages.loadType = AudioClipLoadType.DecompressOnLoad; // court : pret a jouer sans delai
        reglages.compressionFormat = AudioCompressionFormat.PCM; // sans compression : la fin reste exactement a zero
        importeur.defaultSampleSettings = reglages;
        importeur.userData = version;
        importeur.SaveAndReimport();
    }

    // inspiration : monte doucement, sommet vers 60 % ; expiration : sommet vers 25 %, longue decroissance
    static float Enveloppe(float t, bool inspiration)
    {
        float u = inspiration ? Mathf.Pow(t, 1.35f) : Mathf.Pow(t, 0.5f);
        return Mathf.Pow(Mathf.Sin(Mathf.PI * u), 1.6f);
    }

    // 0 -> 1 en courbe douce (demi-cosinus)
    static float Doux(float t)
    {
        t = Mathf.Clamp01(t);
        return 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI);
    }

    static uint Xor(uint v)
    {
        v ^= v << 13; v ^= v >> 17; v ^= v << 5;
        return v;
    }

    static float Blanc(uint v)
    {
        return (v / 4294967295f) * 2f - 1f;
    }

    static float Rose(float blanc, float[] b, int k)
    {
        b[k] = 0.99765f * b[k] + blanc * 0.0990460f;
        b[k + 1] = 0.96300f * b[k + 1] + blanc * 0.2965164f;
        b[k + 2] = 0.57000f * b[k + 2] + blanc * 1.0526913f;
        return (b[k] + b[k + 1] + b[k + 2] + blanc * 0.1848f) * 0.11f;
    }

    // passe-bande : passe-haut 2 etages (500 Hz) puis passe-bas 2 etages
    static float Filtrer(float v, float[] hp, float[] hpEntree, float[] lp, int k, float coefHp, float coefLp)
    {
        for (int e = 0; e < 2; e++)
        {
            float sortie = coefHp * (hp[k + e] + v - hpEntree[k + e]);
            hpEntree[k + e] = v;
            hp[k + e] = sortie;
            v = sortie;
        }
        lp[k] += (v - lp[k]) * coefLp;
        lp[k + 1] += (lp[k] - lp[k + 1]) * coefLp;
        return lp[k + 1];
    }

    static void Ecrire(string fichier, float[] g, float[] d, float gain)
    {
        int n = g.Length;
        using (BinaryWriter w = new BinaryWriter(File.Create(fichier)))
        {
            int octets = n * 4;
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + octets);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            w.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)2);
            w.Write(fe);
            w.Write(fe * 4);
            w.Write((short)4);
            w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            w.Write(octets);
            for (int i = 0; i < n; i++)
            {
                w.Write((short)Mathf.Clamp(Mathf.RoundToInt(g[i] * gain * 32767f), -32767, 32767));
                w.Write((short)Mathf.Clamp(Mathf.RoundToInt(d[i] * gain * 32767f), -32767, 32767));
            }
        }
    }
}
