using UnityEditor;
using UnityEngine;

// reglages d'import automatiques pour les sons de Assets/Audio/Ambiance (boucles d'ambiance)
public class ImportAmbiance : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Audio/Ambiance/")) return;
        Appliquer((AudioImporter)assetImporter);
    }

    static void Appliquer(AudioImporter importeur)
    {
        importeur.loadInBackground = true;

        AudioImporterSampleSettings reglages = importeur.defaultSampleSettings;
        reglages.loadType = AudioClipLoadType.CompressedInMemory; // peu de memoire, pas de lecture disque
        reglages.compressionFormat = AudioCompressionFormat.Vorbis;
        reglages.quality = 0.6f;
        importeur.defaultSampleSettings = reglages;
    }

    // appele par Tools/Créer le menu, au cas ou le son a ete importe avant ce script
    public static void Regler(string chemin)
    {
        AudioImporter importeur = AssetImporter.GetAtPath(chemin) as AudioImporter;
        if (importeur == null) return;

        AudioImporterSampleSettings avant = importeur.defaultSampleSettings;
        if (avant.loadType == AudioClipLoadType.CompressedInMemory && avant.compressionFormat == AudioCompressionFormat.Vorbis) return;

        Appliquer(importeur);
        importeur.SaveAndReimport();
    }
}
