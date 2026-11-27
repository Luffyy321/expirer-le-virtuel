using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

public class MenuAmbiance : MonoBehaviour
{
    public GameObject panneau;          // le Canvas
    public AnimPanneau animPanneau;     // fondu + echelle, fermeture auto
    public Button boutonFermer;         // la croix en haut du panneau
    public Transform cameraJoueur;
    public AudioSource sonClic;

    // ouvre / ferme le panneau : bouton Menu ou Y de la manette gauche
    // (simulateur XRI : Shift + M ou Shift + 2)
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

    // hauteur du centre du panneau par rapport aux yeux (negatif = plus bas que les yeux)
    // -0.2 : un peu sous le regard, facile a viser avec le simulateur comme avec le casque
    public float hauteurPanneau = -0.2f;
    public float distancePanneau = 1f;    // en metres devant le joueur
    public float inclinaisonPanneau = 20f; // en degres, le panneau regarde un peu vers le haut

    public bool logsUI = true; // affiche dans la console ce que le rayon survole et clique sur le panneau

    NearFarInteractor[] rayons; // pour les logs : quelle main recoit la gachette
    InputAction actionMenu;
    float dernierBasculement = -1f;

    bool Ouvert => animPanneau != null ? animPanneau.Ouvert : panneau.activeSelf;

    void OnEnable()
    {
        actionMenu = new InputAction("Menu (manette gauche)", InputActionType.Button);
        foreach (string liaison in liaisonsMenu) actionMenu.AddBinding(liaison);
        actionMenu.performed += _ => BoutonMenu();
        actionMenu.Enable();
    }

    void OnDisable()
    {
        if (actionMenu == null) return;
        actionMenu.Disable();
        actionMenu.Dispose();
        actionMenu = null;
    }

    void BoutonMenu()
    {
        // si deux boutons arrivent ensemble, on ne bascule qu'une fois
        if (Time.unscaledTime - dernierBasculement < 0.25f) return;
        dernierBasculement = Time.unscaledTime;
        if (logsUI) Debug.Log("MenuAmbiance : bouton Menu / Y de la manette gauche");
        Basculer();
    }

    void Start()
    {
        if (animPanneau == null) animPanneau = panneau.GetComponent<AnimPanneau>();
        if (animPanneau != null) animPanneau.FermerTout();
        else panneau.SetActive(false);

        // par securite : le rayon touche le panneau meme s'il est vu de dos
        TrackedDeviceGraphicRaycaster raycaster = panneau.GetComponent<TrackedDeviceGraphicRaycaster>();
        if (raycaster != null) raycaster.ignoreReversedGraphics = false;
        else Debug.LogWarning("MenuAmbiance : pas de Tracked Device Graphic Raycaster sur le panneau");

        // sur le fond et sur chaque slider / bouton : garde le panneau ouvert tant qu'on le vise (+ logs)
        // (pas sur les images enfants des sliders, sinon elles prendraient les clics a la place du slider)
        Transform fond = panneau.transform.childCount > 0 ? panneau.transform.GetChild(0) : null;
        if (fond != null) Activite(fond.gameObject);
        foreach (Selectable s in panneau.GetComponentsInChildren<Selectable>(true))
            Activite(s.gameObject);

        rayons = FindObjectsByType<NearFarInteractor>(FindObjectsSortMode.None);

        if (decors == null) Debug.LogWarning("MenuAmbiance : champ 'decors' vide, les boutons Décor ne feront rien");
        if (cercle == null) Debug.LogWarning("MenuAmbiance : champ 'cercle' vide, les boutons Objets ne feront rien");

        // onClick relie par code (ces liens n'apparaissent pas dans l'Inspector du bouton, c'est normal)
        for (int i = 0; i < boutonsDecor.Length; i++)
        {
            int index = i;
            if (!PreparerBouton(boutonsDecor[i], "Décor", i)) continue;
            boutonsDecor[i].onClick.AddListener(() => ChoisirDecor(index));
        }

        for (int i = 0; i < boutonsObjets.Length; i++)
        {
            int index = i;
            if (!PreparerBouton(boutonsObjets[i], "Objets", i)) continue;
            boutonsObjets[i].onClick.AddListener(() => ChoisirObjet(index));
        }

        if (boutonFermer != null && PreparerBouton(boutonFermer, "Fermer", 0))
            boutonFermer.onClick.AddListener(Fermer);

        MettreAJourBoutons();
    }

    void Activite(GameObject go)
    {
        ActivitePanneau a = go.GetComponent<ActivitePanneau>();
        if (a == null) a = go.AddComponent<ActivitePanneau>();
        a.logs = logsUI;
    }

    void Update()
    {
        if (logsUI && panneau.activeSelf) LogGachettes();
    }

    // dit quelle main a recu "UI Press" (la gachette) et ce que son rayon vise a ce moment-la
    void LogGachettes()
    {
        foreach (NearFarInteractor r in rayons)
        {
            if (r == null || r.uiPressInput == null || !r.uiPressInput.ReadWasPerformedThisFrame()) continue;

            string vise = "rien de l'UI";
            if (r.TryGetCurrentUIRaycastResult(out RaycastResult hit) && hit.gameObject != null)
                vise = hit.gameObject.name;

            string blocage = r.hasSelection ? " | BLOQUÉ : cette main tient un objet (grip)" : "";
            Debug.Log("MenuAmbiance : gâchette " + r.handedness + " (" + r.name + "), son rayon vise : " + vise + blocage);
        }
    }

    // verifie le bouton et le fait reagir des l'appui, comme les sliders
    bool PreparerBouton(Button b, string section, int i)
    {
        if (b == null)
        {
            Debug.LogWarning("MenuAmbiance : bouton " + section + " n°" + i + " manquant, relance Tools/Créer le menu");
            return false;
        }

        b.interactable = true;
        if (b.image != null) b.image.raycastTarget = true;
        if (b.GetComponent<ClicAuPress>() == null) b.gameObject.AddComponent<ClicAuPress>().logs = logsUI;
        return true;
    }

    public void Basculer()
    {
        if (sonClic != null) sonClic.Play();

        if (Ouvert)
        {
            FermerSansSon();
            return;
        }

        // devant le joueur, dans la direction ou il regarde (sans tenir compte de la tete penchee)
        Vector3 direction = cameraJoueur.forward;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f) direction = cameraJoueur.up; // s'il regarde droit vers le bas
        direction.y = 0f;
        direction.Normalize();

        panneau.transform.position = cameraJoueur.position + direction * distancePanneau + Vector3.up * hauteurPanneau;
        // le +Z du Canvas doit pointer a l'oppose du joueur : on voit alors sa face avant
        panneau.transform.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(inclinaisonPanneau, 0f, 0f);

        // verification : si le +Z pointe vers le joueur, on retourne le panneau
        Vector3 versPanneau = panneau.transform.position - cameraJoueur.position;
        if (Vector3.Dot(panneau.transform.forward, versPanneau) < 0f)
        {
            panneau.transform.Rotate(0f, 180f, 0f, Space.World);
            Debug.Log("MenuAmbiance : panneau retourné (il était de dos)");
        }

        if (logsUI)
            Debug.Log("MenuAmbiance : panneau ouvert à " + versPanneau.magnitude.ToString("0.00") + " m, +Z vers l'avant : "
                      + (Vector3.Dot(panneau.transform.forward, versPanneau) > 0f));

        MettreAJourBoutons();
        if (animPanneau != null) animPanneau.Ouvrir();
        else panneau.SetActive(true);
    }

    // la croix du panneau
    public void Fermer()
    {
        if (sonClic != null) sonClic.Play();
        FermerSansSon();
    }

    void FermerSansSon()
    {
        if (animPanneau != null) animPanneau.Fermer();
        else panneau.SetActive(false);
    }

    void ChoisirDecor(int index)
    {
        if (sonClic != null) sonClic.Play();
        decors.Choisir(index);
        MettreAJourBoutons();
    }

    void ChoisirObjet(int index)
    {
        if (sonClic != null) sonClic.Play();
        cercle.ChangerObjet(index);
        MettreAJourBoutons();
    }

    // le bouton du choix actuel est mis en valeur (couleur d'accent + point), par EtatUI
    void MettreAJourBoutons()
    {
        for (int i = 0; i < boutonsDecor.Length; i++)
            Choisi(boutonsDecor[i], decors != null && i == decors.choix);

        for (int i = 0; i < boutonsObjets.Length; i++)
            Choisi(boutonsObjets[i], cercle != null && i == cercle.choixObjet);
    }

    static void Choisi(Button b, bool choisi)
    {
        if (b == null) return;
        EtatUI etat = b.GetComponent<EtatUI>();
        if (etat != null) etat.choisi = choisi;
        PictoRond picto = b.GetComponent<PictoRond>();
        if (picto != null) picto.actif = choisi; // le choix actuel est entoure de l'anneau
    }
}
