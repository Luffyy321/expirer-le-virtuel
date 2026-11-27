using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

// le panneau du menu : s'ouvre / se ferme avec le bouton Menu ou Y de la manette gauche
// (simulateur XRI : Shift + M ou Shift + 2), devant le joueur, un peu sous le regard
public class MenuAmbiance : MonoBehaviour
{
    public GameObject panneau;      // le Canvas
    public AnimPanneau animPanneau; // fondu + echelle, fermeture auto
    public Button boutonFermer;     // la croix en haut du panneau
    public Transform cameraJoueur;
    public AudioSource sonClic;

    // liaisons par "usage" : marchent avec les manettes OpenXR (Quest...) comme avec le simulateur
    public string[] liaisonsMenu =
    {
        "<XRController>{LeftHand}/{MenuButton}",
        "<XRController>{LeftHand}/{SecondaryButton}",
    };

    public ChoixDecor decors;
    public CerclePierres cercle;
    public Button[] boutonsDecor;
    public Button[] boutonsObjets;

    public float hauteurPanneau = -0.2f;   // centre du panneau par rapport aux yeux, en metres
    public float distancePanneau = 1f;     // en metres devant le joueur
    public float inclinaisonPanneau = 20f; // en degres, le panneau regarde un peu vers le haut

    InputAction actionMenu;
    float dernierBasculement = -1f;

    void OnEnable()
    {
        actionMenu = new InputAction("Menu (manette gauche)", InputActionType.Button);
        foreach (string liaison in liaisonsMenu) actionMenu.AddBinding(liaison);
        actionMenu.performed += _ => BoutonMenu();
        actionMenu.Enable();
    }

    void OnDisable()
    {
        actionMenu.Disable();
        actionMenu.Dispose();
    }

    void BoutonMenu()
    {
        // si les deux boutons arrivent ensemble, on ne bascule qu'une fois
        if (Time.unscaledTime - dernierBasculement < 0.25f) return;
        dernierBasculement = Time.unscaledTime;
        Basculer();
    }

    void Start()
    {
        animPanneau.FermerTout();

        // le rayon touche le panneau meme s'il est vu de dos
        panneau.GetComponent<TrackedDeviceGraphicRaycaster>().ignoreReversedGraphics = false;

        // garde le panneau ouvert tant qu'on vise le fond ou un bouton / slider
        // (pas sur les images enfants des sliders, sinon elles prendraient les clics a la place du slider)
        panneau.transform.GetChild(0).gameObject.AddComponent<ActivitePanneau>();
        foreach (Selectable s in panneau.GetComponentsInChildren<Selectable>(true))
            s.gameObject.AddComponent<ActivitePanneau>();

        for (int i = 0; i < boutonsDecor.Length; i++)
        {
            int index = i;
            boutonsDecor[i].GetComponent<PictoRond>().nom.text = decors.decors[i].name; // le nom du prefab : "Plaine", "Forêt enchantée"
            ClicAuPress.Ajouter(boutonsDecor[i]);
            boutonsDecor[i].onClick.AddListener(() => ChoisirDecor(index));
        }
        for (int i = 0; i < boutonsObjets.Length; i++)
        {
            int index = i;
            ClicAuPress.Ajouter(boutonsObjets[i]);
            boutonsObjets[i].onClick.AddListener(() => ChoisirObjet(index));
        }
        ClicAuPress.Ajouter(boutonFermer);
        boutonFermer.onClick.AddListener(Fermer);

        MettreAJourBoutons();
    }

    void Basculer()
    {
        sonClic.Play();
        if (animPanneau.Ouvert)
        {
            animPanneau.Fermer();
            return;
        }

        // devant le joueur, dans la direction ou il regarde (sans tenir compte de la tete penchee)
        Vector3 direction = cameraJoueur.forward;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f) direction = new Vector3(cameraJoueur.up.x, 0f, cameraJoueur.up.z); // regard vers le bas
        direction.Normalize();

        panneau.transform.position = cameraJoueur.position + direction * distancePanneau + Vector3.up * hauteurPanneau;
        panneau.transform.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(inclinaisonPanneau, 0f, 0f);

        MettreAJourBoutons();
        animPanneau.Ouvrir();
    }

    // la croix du panneau
    void Fermer()
    {
        sonClic.Play();
        animPanneau.Fermer();
    }

    void ChoisirDecor(int index)
    {
        sonClic.Play();
        decors.Choisir(index);
        MettreAJourBoutons();
    }

    void ChoisirObjet(int index)
    {
        sonClic.Play();
        cercle.ChangerObjet(index);
        MettreAJourBoutons();
    }

    // le choix actuel est entoure de l'anneau
    void MettreAJourBoutons()
    {
        for (int i = 0; i < boutonsDecor.Length; i++)
            boutonsDecor[i].GetComponent<PictoRond>().actif = i == decors.choix;
        for (int i = 0; i < boutonsObjets.Length; i++)
            boutonsObjets[i].GetComponent<PictoRond>().actif = i == cercle.choixObjet;
    }
}
