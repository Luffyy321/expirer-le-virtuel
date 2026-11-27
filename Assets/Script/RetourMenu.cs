using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// A mettre dans chaque scene de jeu (peinture, feu, respiration).
// - dans le casque : maintenir le bouton Menu ou Y de la manette gauche
// - sur PC : touche Echap
// - ou relier Retour() a n'importe quel bouton d'interface (On Click)
public class RetourMenu : MonoBehaviour
{
    public string sceneMenu = "Calibrage";   // nom EXACT de la scene de calibrage (qui contient le menu)
    public float dureeMaintien = 1.5f;       // temps a maintenir le bouton de la manette, pour eviter les erreurs
    public bool autoriserToucheDebug = true; // Echap sur PC

    InputAction actionManette;
    float tempsMaintenu = 0f;
    bool enCours = false;

    void OnEnable()
    {
        actionManette = new InputAction("RetourMenu", InputActionType.Button);
        actionManette.AddBinding("<XRController>{LeftHand}/{Menu}");
        actionManette.AddBinding("<XRController>{LeftHand}/{SecondaryButton}");
        actionManette.Enable();
    }

    void OnDisable()
    {
        actionManette.Disable();
        actionManette.Dispose();
    }

    void Update()
    {
        if (autoriserToucheDebug && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Retour();
            return;
        }

        if (actionManette.IsPressed())
        {
            tempsMaintenu += Time.deltaTime;
            if (tempsMaintenu >= dureeMaintien) Retour();
        }
        else
        {
            tempsMaintenu = 0f;
        }
    }

    public void Retour()
    {
        if (enCours) return;
        enCours = true;

        // le menu s'ouvrira directement au retour dans la scene de calibrage
        CalibrationUI.retourDepuisUnJeu = true;
        SceneManager.LoadScene(sceneMenu);
    }
}