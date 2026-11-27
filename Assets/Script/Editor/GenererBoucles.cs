using System.IO;
using UnityEditor;
using UnityEngine;

// Tools/Générer les boucles : quatre boucles douces de 30 s dans Assets/Audio/Guide, sorties a -18 dB
//   Bruit rose : souffle doux, passe-bas a 3 kHz
//   Bruit brun : plus grave et feutre (bruit integre)
//   Vagues     : bruit filtre qui gonfle et se retire (4 vagues de longueurs differentes en 30 s)
//   Vent doux  : passe-bande dont la frequence et le volume varient lentement, rafales legeres
// boucle sans coupure : on calcule 32 s et on fond les 2 dernieres dans le debut ;
// toutes les variations lentes font un nombre entier de cycles en 30 s
// chaque boucle est ensuite modulee par le rythme (SonRythme), comme la nappe
public static class GenererBoucles
{
    public static readonly string[] noms = { "Bruit rose", "Bruit brun", "Vagues", "Vent doux" };

    const int fe = 44100;     // frequence d'echantillonnage
    const int boucle = 30;    // secondes
    const int fondu = 2;      // secondes de fondu enchaine fin -> debut
    const float niveauSortie = -18f;

    public static string Chemin(string nom)
    {
        return GenererNappe.dossier + "/" + nom + ".wav";
    }

    [MenuItem("Tools/Générer les boucles")]
    static void Menu()
    {
        Generer();
        Debug.Log("Boucles générées dans " + GenererNappe.dossier + " : " + string.Join(", ", noms) + " (30 s, -18 dB). "
                  + "Relance Tools/Créer le menu pour les relier.");
    }

    public static void Generer()
    {
        Directory.CreateDirectory(GenererNappe.dossier);
        for (int k = 0; k < noms.Length; k++)
        {
            EditorUtility.DisplayProgressBar("Générer les boucles", noms[k], k / (float)noms.Length);
            int n = fe * (boucle + fondu);
            float[] g = new float[n], d = new float[n];
            Calculer(k, g, 101 + k * 17);
            Calculer(k, d, 977 + k * 31); // bruit different a droite : son large
            Ecrire(Chemin(noms[k]), Boucler(g), Boucler(d));
        }
        EditorUtility.ClearProgressBar();
    }

    static void Calculer(int type, float[] s, int graine)
    {
        uint x = (uint)graine * 2654435761u + 1u;
        float b0 = 0, b1 = 0, b2 = 0;            // bruit rose
        float brun = 0;                          // bruit brun
        float lp1 = 0, lp2 = 0;                  // passe-bas
        float bas = 0, bande = 0;                // filtre d'etat (vent)
        float hpE = 0, hpS = 0;                  // passe-haut leger (vagues)

        for (int i = 0; i < s.Length; i++)
        {
            float t = (i / (float)fe) % boucle; // temps dans la boucle : periodique
            x ^= x << 13; x ^= x >> 17; x ^= x << 5;
            float blanc = (x / 4294967295f) * 2f - 1f;
            b0 = 0.99765f * b0 + blanc * 0.0990460f;
            b1 = 0.96300f * b1 + blanc * 0.2965164f;
            b2 = 0.57000f * b2 + blanc * 1.0526913f;
            float rose = (b0 + b1 + b2 + blanc * 0.1848f) * 0.11f;

            float v;
            switch (type)
            {
                case 0: // bruit rose doux
                    v = PasseBas(rose, ref lp1, ref lp2, 3000f);
                    break;
                case 1: // bruit brun : integration avec fuite, puis passe-bas a 800 Hz
                    brun = (brun + blanc * 0.02f) * 0.998f;
                    v = PasseBas(brun, ref lp1, ref lp2, 800f);
                    break;
                case 2: // vagues : chaque vague gonfle (40 %) puis se retire longuement
                    {
                        float vague = Vague(t);
                        float coupure = 250f + 2200f * vague;
                        v = PasseBas(rose, ref lp1, ref lp2, coupure);
                        // retire le tres grave : l'eau "chuinte" au lieu de gronder
                        float coef = Mathf.Exp(-2f * Mathf.PI * 120f / fe);
                        hpS = coef * (hpS + v - hpE);
                        hpE = v;
                        v = hpS * (0.12f + 0.88f * vague);
                        break;
                    }
                default: // vent doux : passe-bande qui glisse, rafales lentes
                    {
                        float w = 2f * Mathf.PI / boucle;
                        float glisse = 0.5f + 0.25f * Mathf.Sin(w * t) + 0.15f * Mathf.Sin(2f * w * t + 1.3f) + 0.1f * Mathf.Sin(5f * w * t + 0.4f);
                        float centre = Mathf.Lerp(250f, 900f, Mathf.Clamp01(glisse));
                        float rafale = 0.45f + 0.35f * (0.5f + 0.5f * Mathf.Sin(3f * w * t + 2.1f)) + 0.2f * (0.5f + 0.5f * Mathf.Sin(7f * w * t));
                        float f = 2f * Mathf.Sin(Mathf.PI * centre / fe);
                        float q = 0.6f; // amortissement : bande assez large, souffle doux
                        bas += f * bande;
                        float haut = rose - bas - q * bande;
                        bande += f * haut;
                        v = bande * rafale;
                        break;
                    }
            }
            s[i] = v;
        }
    }

    // 4 vagues de longueurs differentes, qui remplissent exactement 30 s
    static readonly float[] durees = { 9f, 6.5f, 8f, 6.5f };
    static float Vague(float t)
    {
        float debut = 0f;
        for (int i = 0; i < durees.Length; i++)
        {
            if (t < debut + durees[i] || i == durees.Length - 1)
            {
                float u = Mathf.Clamp01((t - debut) / durees[i]);
                // monte vite (gonfle), redescend lentement (se retire) ; jamais tout a fait a zero
                float forme = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.6f)), 2f);
                return 0.08f + 0.92f * forme * (i % 2 == 0 ? 1f : 0.8f);
            }
            debut += durees[i];
        }
        return 0f;
    }

    static float PasseBas(float v, ref float a, ref float b, float coupure)
    {
        float coef = 1f - Mathf.Exp(-2f * Mathf.PI * coupure / fe);
        a += (v - a) * coef;
        b += (a - b) * coef;
        return b;
    }

    // 32 s -> 30 s : les 2 dernieres secondes sont fondues (puissance constante) dans les 2 premieres
    static float[] Boucler(float[] s)
    {
        int n = fe * boucle, f = fe * fondu;
        float[] r = new float[n];
        for (int i = 0; i < n; i++) r[i] = s[i];
        for (int i = 0; i < f; i++)
        {
            float a = (i + 0.5f) / f * Mathf.PI * 0.5f;
            r[i] = s[i] * Mathf.Sin(a) + s[n + i] * Mathf.Cos(a);
        }
        return r;
    }

    static void Ecrire(string chemin, float[] g, float[] d)
    {
        float crete = 1e-6f;
        for (int i = 0; i < g.Length; i++) crete = Mathf.Max(crete, Mathf.Abs(g[i]), Mathf.Abs(d[i]));
        float gain = Mathf.Pow(10f, niveauSortie / 20f) / crete;

        int n = g.Length;
        using (BinaryWriter w = new BinaryWriter(File.Create(chemin)))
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

        AssetDatabase.ImportAsset(chemin);
        AudioImporter importeur = (AudioImporter)AssetImporter.GetAtPath(chemin);
        importeur.loadInBackground = true;
        AudioImporterSampleSettings reglages = importeur.defaultSampleSettings;
        reglages.loadType = AudioClipLoadType.CompressedInMemory;
        reglages.compressionFormat = AudioCompressionFormat.Vorbis;
        reglages.quality = 0.6f;
        importeur.defaultSampleSettings = reglages;
        importeur.SaveAndReimport();
    }
}
