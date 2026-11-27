using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools/Générer la nappe : cree Assets/Audio/Guide/Nappe guide.wav, une nappe douce de 30 s qui boucle sans coupure
// recette :
//   - accord de re majeur 9 ouvert (Re2, La2, Fa#3, Mi4), aucune dissonance
//   - des sinusoides presque pures, chaque note doublee et desaccordee de +-0,1 Hz (chorus lent)
//   - le volume de chaque note respire lentement (LFO de 0,05 a 0,1 Hz)
//   - passe-bas doux vers 1 500 Hz, pas de bruit
//   - reverberation longue et legere calculee (type Freeverb), stereo un peu elargie
//   - normalisee a -12 dB : jamais de saturation
// boucle parfaite : toutes les frequences font un nombre entier de cycles en 30 s,
// et le filtre + la reverb sont calcules sur trois tours, on garde le dernier (la queue de reverb "fait le tour")
// on peut la regenerer autant qu'on veut : le fichier est remplace et le souffle guide le reprend
public static class GenererNappe
{
    public const string dossier = "Assets/Audio/Guide";
    public const string chemin = dossier + "/Nappe guide.wav";

    const int frequenceEchantillon = 44100;
    const int dureeBoucle = 30;          // secondes
    const float pasFrequence = 1f / dureeBoucle; // toutes les frequences sont des multiples de 1/30 Hz

    // l'accord : frequence (Hz) et volume de chaque note (les graves un peu plus presents)
    static readonly float[] notes = { 73.42f, 110.00f, 185.00f, 329.63f }; // Re2, La2, Fa#3, Mi4
    static readonly float[] volumes = { 1.00f, 0.80f, 0.55f, 0.35f };
    const float desaccord = 0.1f;    // Hz, entre les deux voix de chaque note
    const float harmonique2 = 0.06f; // tres peu d'harmoniques : un son rond
    const float harmonique3 = 0.015f;

    const float coupure = 1500f;     // Hz, passe-bas
    const float melangeReverb = 0.28f; // part de reverb (legere)
    const float niveauSortie = -12f; // dB crete

    [MenuItem("Tools/Générer la nappe")]
    static void Menu()
    {
        Generer();
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(chemin);
        // la nappe de la scene reprend le fichier tout de suite
        SonRythme souffle = null;
        foreach (SonRythme s in Object.FindObjectsByType<SonRythme>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (s.cle == "Nappe") souffle = s;
        if (souffle != null && clip != null)
        {
            Undo.RecordObject(souffle, "Générer la nappe");
            souffle.clip = clip;
            EditorUtility.SetDirty(souffle);
            EditorSceneManager.MarkSceneDirty(souffle.gameObject.scene);
        }
        EditorGUIUtility.PingObject(clip);
        Debug.Log("Nappe générée : " + chemin + " (30 s, boucle, -12 dB)" + (souffle != null ? ", reliée à la nappe de la scène" : ""));
    }

    public static void Generer()
    {
        int n = frequenceEchantillon * dureeBoucle;
        float[] g = new float[n];
        float[] d = new float[n];

        // ---------------------------------------------------------------- 1. l'accord (un tour exact)
        System.Random hasard = new System.Random(7); // toujours la meme nappe pour une meme recette
        for (int k = 0; k < notes.Length; k++)
        {
            float f = Arrondir(notes[k]);
            for (int voix = 0; voix < 2; voix++)
            {
                float fv = f + (voix == 0 ? -desaccord : desaccord);
                // LFO de volume : 2 ou 3 cycles en 30 s (0,067 ou 0,1 Hz), chaque voix a son rythme
                float lfo = (2 + (k + voix) % 2) * pasFrequence;
                double phase0 = hasard.NextDouble() * 2.0 * System.Math.PI;
                double phaseLfo = hasard.NextDouble() * 2.0 * System.Math.PI;
                // stereo elargie : une voix un peu a gauche, l'autre un peu a droite
                float pan = (voix == 0 ? -0.35f : 0.35f) * (k % 2 == 0 ? 1f : -1f);
                float gainG = Mathf.Sqrt(0.5f * (1f - pan));
                float gainD = Mathf.Sqrt(0.5f * (1f + pan));

                double w = 2.0 * System.Math.PI * fv / frequenceEchantillon;
                double wl = 2.0 * System.Math.PI * lfo / frequenceEchantillon;
                for (int i = 0; i < n; i++)
                {
                    double a = phase0 + w * i;
                    double s = System.Math.Sin(a) + harmonique2 * System.Math.Sin(2.0 * a) + harmonique3 * System.Math.Sin(3.0 * a);
                    double vie = 0.7 + 0.3 * System.Math.Sin(phaseLfo + wl * i); // entre 0,4 et 1
                    float v = (float)(s * vie) * volumes[k];
                    g[i] += v * gainG;
                    d[i] += v * gainD;
                }
            }
            EditorUtility.DisplayProgressBar("Générer la nappe", "accord", 0.4f * (k + 1) / notes.Length);
        }

        // ---------------------------------------------------------------- 2. passe-bas + reverb, sur trois tours
        float coef = 1f - Mathf.Exp(-2f * Mathf.PI * coupure / frequenceEchantillon);
        float lg1 = 0, lg2 = 0, ld1 = 0, ld2 = 0;
        Reverb reverbG = new Reverb(0);
        Reverb reverbD = new Reverb(23); // decalage des retards : la reverb est differente a droite (stereo large)
        float[] sortieG = new float[n];
        float[] sortieD = new float[n];
        for (int tour = 0; tour < 3; tour++)
        {
            for (int i = 0; i < n; i++)
            {
                lg1 += (g[i] - lg1) * coef; lg2 += (lg1 - lg2) * coef;
                ld1 += (d[i] - ld1) * coef; ld2 += (ld1 - ld2) * coef;
                float rg = reverbG.Traiter(lg2 + ld2 * 0.3f);
                float rd = reverbD.Traiter(ld2 + lg2 * 0.3f);
                if (tour == 2)
                {
                    sortieG[i] = lg2 * (1f - melangeReverb) + rg * melangeReverb;
                    sortieD[i] = ld2 * (1f - melangeReverb) + rd * melangeReverb;
                }
            }
            EditorUtility.DisplayProgressBar("Générer la nappe", "réverbération", 0.4f + 0.5f * (tour + 1) / 3f);
        }

        // ---------------------------------------------------------------- 3. normalisation a -12 dB et ecriture
        float crete = 1e-6f;
        for (int i = 0; i < n; i++) crete = Mathf.Max(crete, Mathf.Abs(sortieG[i]), Mathf.Abs(sortieD[i]));
        float gain = Mathf.Pow(10f, niveauSortie / 20f) / crete;

        Directory.CreateDirectory(dossier);
        EcrireWav(chemin, sortieG, sortieD, gain);
        EditorUtility.ClearProgressBar();

        AssetDatabase.ImportAsset(chemin);
        AudioImporter importeur = (AudioImporter)AssetImporter.GetAtPath(chemin);
        importeur.forceToMono = false;
        importeur.loadInBackground = true;
        AudioImporterSampleSettings reglages = importeur.defaultSampleSettings;
        reglages.loadType = AudioClipLoadType.CompressedInMemory;
        reglages.compressionFormat = AudioCompressionFormat.Vorbis;
        reglages.quality = 0.7f;
        importeur.defaultSampleSettings = reglages;
        importeur.SaveAndReimport();
    }

    // frequence arrondie a un multiple de 1/30 Hz : un nombre entier de cycles dans la boucle
    static float Arrondir(float f)
    {
        return Mathf.Round(f / pasFrequence) * pasFrequence;
    }

    static void EcrireWav(string fichier, float[] g, float[] d, float gain)
    {
        int n = g.Length;
        using (BinaryWriter w = new BinaryWriter(File.Create(fichier)))
        {
            int octets = n * 2 * 2;
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + octets);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            w.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            w.Write(16);
            w.Write((short)1);          // PCM
            w.Write((short)2);          // stereo
            w.Write(frequenceEchantillon);
            w.Write(frequenceEchantillon * 4);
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

    // reverberation de type Freeverb : 8 filtres en peigne amortis en parallele, puis 4 passe-tout
    class Reverb
    {
        static readonly int[] peignes = { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 };
        static readonly int[] passeTout = { 556, 441, 341, 225 };
        const float retour = 0.92f;   // longue queue (2 a 3 s)
        const float amorti = 0.45f;   // les aigus s'eteignent plus vite : reverb chaude
        const float entree = 0.03f;

        readonly float[][] bufP, bufA;
        readonly int[] posP, posA;
        readonly float[] memoire;

        public Reverb(int decalage)
        {
            bufP = new float[peignes.Length][];
            posP = new int[peignes.Length];
            memoire = new float[peignes.Length];
            for (int i = 0; i < peignes.Length; i++) bufP[i] = new float[peignes[i] + decalage];
            bufA = new float[passeTout.Length][];
            posA = new int[passeTout.Length];
            for (int i = 0; i < passeTout.Length; i++) bufA[i] = new float[passeTout[i] + decalage];
        }

        public float Traiter(float x)
        {
            float e = x * entree;
            float sortie = 0f;
            for (int i = 0; i < bufP.Length; i++)
            {
                float[] b = bufP[i];
                float y = b[posP[i]];
                memoire[i] = y * (1f - amorti) + memoire[i] * amorti;
                b[posP[i]] = e + memoire[i] * retour;
                if (++posP[i] >= b.Length) posP[i] = 0;
                sortie += y;
            }
            for (int i = 0; i < bufA.Length; i++)
            {
                float[] b = bufA[i];
                float y = b[posA[i]];
                b[posA[i]] = sortie + y * 0.5f;
                if (++posA[i] >= b.Length) posA[i] = 0;
                sortie = y - sortie;
            }
            return sortie;
        }
    }
}
