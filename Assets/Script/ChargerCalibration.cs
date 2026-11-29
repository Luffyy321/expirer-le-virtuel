using UnityEngine;

// A mettre dans chaque scene de jeu (peinture, feu, respiration).
// Recupere les seuils du calibrage sauvegardes par le Calibrator et les donne au BreathDetector de la scene.
public class ChargerCalibration : MonoBehaviour
{
    public BreathDetector detector;   // si vide, on le cherche tout seul

    void Start()
    {
        if (detector == null)
            detector = FindAnyObjectByType<BreathDetector>();

        // sans calibrage sauvegarde, les seuils par defaut du BreathDetector sont gardes
        if (PlayerPrefs.HasKey("seuilFreqSouffle"))
        {
            detector.seuilVolumeHaut = PlayerPrefs.GetFloat("seuilVolumeHaut");
            detector.seuilVolumeBas = PlayerPrefs.GetFloat("seuilVolumeBas");
            detector.seuilFreqSouffle = PlayerPrefs.GetFloat("seuilFreqSouffle");
        }

        // sans ca, le detecteur reste en attente du calibrage et ne detecte jamais de souffle
        detector.calibrationTerminee = true;
    }
}