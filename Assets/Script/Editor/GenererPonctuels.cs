using System.IO;
using UnityEditor;
using UnityEngine;

// Tools/Générer les sons ponctuels : petits sons rares pour EffetsDecor, dans Assets/Audio/Ponctuels (mono, spatialises)
//   Oiseau 1 / Oiseau 2 : quelques gazouillis (balayages de frequence, presque des sinus purs)
//   Grenouille          : deux coassements graves et ronds
//   Criquet             : trois stridulations douces
// on peut ajouter ou remplacer par ses fichiers : le nom doit contenir oiseau / bird, grenouille / frog, criquet / cricket / grillon
public static class GenererPonctuels
{
    public const string dossier = "Assets/Audio/Ponctuels";
    public static readonly string[] motsOiseaux = { "oiseau", "bird" };
    public static readonly string[] motsGrenouilles = { "grenouille", "frog" };
    public static readonly string[] motsCriquets = { "criquet", "cricket", "grillon" };

    const int fe = 44100;
    const float niveauSortie = -12f; // le volume final est bas : reglage du preset + distance

    [MenuItem("Tools/Générer les sons ponctuels")]
    static void Menu()
    {
        Generer(true);
        Debug.Log("Sons ponctuels générés dans " + dossier + ". Relance Tools/Créer le menu pour les relier.");
    }

    // tout = false : ne cree que les familles absentes du dossier
    public static void Generer(bool tout)
    {
        Directory.CreateDirectory(dossier);
        if (tout || Trouver(motsOiseaux).Length == 0)
        {
            Ecrire(dossier + "/Oiseau 1.wav", Oiseau(4, 3400f, 4600f, 7));
            Ecrire(dossier + "/Oiseau 2.wav", Oiseau(3, 2600f, 3900f, 19));
        }
        if (tout || Trouver(motsGrenouilles).Length == 0) Ecrire(dossier + "/Grenouille.wav", Grenouille());
        if (tout || Trouver(motsCriquets).Length == 0) Ecrire(dossier + "/Criquet.wav", Criquet());
    }

    public static AudioClip[] Trouver(string[] mots)
    {
        System.Collections.Generic.List<AudioClip> liste = new System.Collections.Generic.List<AudioClip>();
        if (!Directory.Exists(dossier)) return liste.ToArray();
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { dossier }))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            string nom = Path.GetFileNameWithoutExtension(chemin).ToLower();
            foreach (string m in mots)
                if (nom.Contains(m))
                {
                    AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(chemin);
                    if (c != null) liste.Add(c);
                    break;
                }
        }
        return liste.ToArray();
    }

    // quelques gazouillis : chaque note monte puis redescend un peu, avec un leger vibrato
    static float[] Oiseau(int notes, float bas, float haut, int graine)
    {
        System.Random h = new System.Random(graine);
        float[] s = new float[(int)(fe * (0.25f * notes + 0.3f))];
        float t0 = 0.05f;
        for (int k = 0; k < notes; k++)
        {
            float duree = 0.07f + (float)h.NextDouble() * 0.06f;
            float f0 = Mathf.Lerp(bas, haut, (float)h.NextDouble());
            float f1 = f0 * (1.15f + 0.2f * (float)h.NextDouble());
            double phase = 0;
            int debut = (int)(t0 * fe), n = (int)(duree * fe);
            for (int i = 0; i < n && debut + i < s.Length; i++)
            {
                float u = i / (float)n;
                float f = Mathf.Lerp(f0, f1, Mathf.Sin(u * Mathf.PI)) * (1f + 0.02f * Mathf.Sin(u * 60f));
                phase += 2.0 * System.Math.PI * f / fe;
                float env = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 2f);
                s[debut + i] += (float)(System.Math.Sin(phase) + 0.12 * System.Math.Sin(2 * phase)) * env;
            }
            t0 += duree + 0.06f + (float)h.NextDouble() * 0.08f;
        }
        return s;
    }

    // coassement : impulsions rapides (25 par seconde) d'un son grave et rond, filtre doucement
    static float[] Grenouille()
    {
        float[] s = new float[(int)(fe * 1.1f)];
        float[] debuts = { 0.05f, 0.6f };
        foreach (float t0 in debuts)
        {
            int debut = (int)(t0 * fe), n = (int)(0.32f * fe);
            double phase = 0;
            float lp = 0;
            for (int i = 0; i < n && debut + i < s.Length; i++)
            {
                float t = i / (float)fe, u = i / (float)n;
                phase += 2.0 * System.Math.PI * (230.0 - 30.0 * u) / fe;
                // dent de scie adoucie : riche mais pas agressive
                float scie = (float)(phase / (2 * System.Math.PI) % 1.0) * 2f - 1f;
                lp += (scie - lp) * 0.08f;
                float pulsation = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * 25f), 3f);
                float env = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.7f);
                s[debut + i] += lp * pulsation * env;
            }
        }
        return s;
    }

    // stridulation : un sinus aigu (4,6 kHz) hache en petites impulsions
    static float[] Criquet()
    {
        float[] s = new float[(int)(fe * 1.4f)];
        for (int k = 0; k < 3; k++)
        {
            int debut = (int)((0.05f + k * 0.45f) * fe), n = (int)(0.25f * fe);
            for (int i = 0; i < n && debut + i < s.Length; i++)
            {
                float t = i / (float)fe, u = i / (float)n;
                float porteuse = Mathf.Sin(2f * Mathf.PI * 4600f * t);
                float impulsions = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 38f * t)), 4f);
                float env = Mathf.Sin(u * Mathf.PI);
                s[debut + i] += porteuse * impulsions * env;
            }
        }
        return s;
    }

    static void Ecrire(string chemin, float[] s)
    {
        // fondus de 5 ms aux bouts, puis normalisation
        int f = fe / 200;
        for (int i = 0; i < f && i < s.Length; i++)
        {
            s[i] *= i / (float)f;
            s[s.Length - 1 - i] *= i / (float)f;
        }
        float crete = 1e-6f;
        foreach (float v in s) crete = Mathf.Max(crete, Mathf.Abs(v));
        float gain = Mathf.Pow(10f, niveauSortie / 20f) / crete;

        using (BinaryWriter w = new BinaryWriter(File.Create(chemin)))
        {
            int octets = s.Length * 2;
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + octets);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            w.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1); // mono : le son est spatialise par Unity
            w.Write(fe);
            w.Write(fe * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            w.Write(octets);
            foreach (float v in s) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(v * gain * 32767f), -32767, 32767));
        }
        AssetDatabase.ImportAsset(chemin);
        AudioImporter importeur = (AudioImporter)AssetImporter.GetAtPath(chemin);
        AudioImporterSampleSettings reglages = importeur.defaultSampleSettings;
        reglages.loadType = AudioClipLoadType.DecompressOnLoad;
        importeur.defaultSampleSettings = reglages;
        importeur.SaveAndReimport();
    }
}
