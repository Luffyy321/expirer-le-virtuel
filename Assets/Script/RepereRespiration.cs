using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

// reperes qui suivent le rythme de RespirationCarree :
// - une vibration legere des manettes a chaque changement de phase, plus marquee au debut de "souffle"
// - un disque de lumiere doux au sol autour des pieds : se resserre a l'inspiration, se tient, s'elargit, se tient
// - une Point Light sans ombres pres du sol qui eclaire l'herbe autour du joueur au meme rythme
// - l'enveloppe (0 = poumons vides, 1 = pleins), lue par qui en a besoin
// (le son du souffle guide lit lui-meme RespirationCarree)
// installe par Tools/Créer le menu (ou Tools/Créer les repères de respiration)
public class RepereRespiration : MonoBehaviour
{
    public RespirationCarree respiration;
    public Transform tete;    // la Main Camera : le cercle se place sous ses pieds
    public Transform sol;     // le XR Origin : donne la hauteur du sol
    public StyleUI style;     // couleur d'accent du decor

    [Header("Vibrations")]
    public bool vibrations = true;
    [Range(0f, 1f)] public float amplitude = 0.15f;
    public float duree = 0.06f;
    [Range(0f, 1f)] public float amplitudeSouffle = 0.35f; // debut de l'expiration
    public float dureeSouffle = 0.15f;

    [Header("Cercle au sol")]
    public Renderer cercle;           // quad a plat, texture de disque degrade
    // assez grand pour etre vu sans baisser la tete (vers 45 degres sous l'horizon)
    // a l'inspiration il se resserre vers le joueur (on attire), a l'expiration il s'elargit (on pousse)
    public float rayonFerme = 0.8f;   // en metres, poumons pleins (serre autour des pieds)
    public float rayonOuvert = 1.6f;  // poumons vides (large)
    [Range(0f, 2f)] public float luminosite = 1f;
    [Range(0f, 1f)] public float luminositeAttente = 0.45f; // avant que le rythme demarre (debut du tuto)
    public float hauteurCercle = 0.03f; // au-dessus du sol
    public int versionReglages = 0;     // pour Tools/Créer le menu : met a jour les anciens reglages une seule fois

    [Header("Lumière de respiration")]
    public Light lumiere;               // Point Light sans ombres, couleur d'accent
    public float hauteurLumiere = 1.2f; // assez haut pour eclairer les objets du cercle et la vegetation autour
    // la lumiere suit la taille du cercle : cercle serre (poumons pleins) = moins, cercle large (poumons vides) = plus
    public float intensiteFermee = 0.8f;  // cercle serre
    public float intensiteOuverte = 4f;   // cercle large
    public float porteeFermee = 6f;       // en metres, cercle serre
    public float porteeOuverte = 10f;     // cercle large

    // "Lumière" (disque + Point Light, lies) et "Vibrations" s'allument / s'eteignent dans l'onglet Effets (OptionsEffets)

    // le bord visible du disque est a 90 % du rayon de la texture
    const float rayonTexture = 0.9f;

    // reglages du decor (PresetAmbiance), envoyes par AmbianceDecor : de jour il faut plus fort pour etre vu
    static float multiplicateurLumiere = 1f;
    static float multiplicateurPortee = 1f;
    static float opaciteDisque = 0f;

    public static void ReglerDecor(float intensite, float portee, float opacite)
    {
        multiplicateurLumiere = intensite;
        multiplicateurPortee = portee;
        opaciteDisque = opacite;
    }

    int dernierePhase = -1;
    float visible = 0f; // fondu d'apparition au lancement
    float fonduDisque = 1f, fonduLumiere = 1f;
    Material matCercle;
    HapticImpulsePlayer[] joueursHaptiques;
    readonly List<UnityEngine.XR.InputDevice> manettes = new List<UnityEngine.XR.InputDevice>();

    // 0 = poumons vides, 1 = pleins, avec une courbe douce
    public float Enveloppe { get; private set; }
    public static float EnveloppeGlobale { get; private set; } // la meme, pour le ciel (AmbianceDecor)

    void Start()
    {
        if (cercle != null) matCercle = cercle.material; // copie : la couleur change avec le decor
        joueursHaptiques = FindObjectsByType<HapticImpulsePlayer>(FindObjectsInactive.Exclude);
    }

    void Update()
    {
        bool enMarche = respiration != null && respiration.enMarche;
        int phase = respiration != null ? respiration.phase : 3;
        float p = respiration != null ? Mathf.Clamp01(respiration.tempsPhase / Mathf.Max(0.01f, respiration.dureePhase)) : 0f;

        // enveloppe : monte (inspire), tient, descend (souffle), tient
        float e;
        if (phase == 0) e = Mathf.SmoothStep(0f, 1f, p);
        else if (phase == 1) e = 1f;
        else if (phase == 2) e = 1f - Mathf.SmoothStep(0f, 1f, p);
        else e = 0f;
        Enveloppe = enMarche ? e : 0f;
        EnveloppeGlobale = Enveloppe;


        // vibration au changement de phase
        if (enMarche && phase != dernierePhase)
        {
            if (dernierePhase >= 0 && vibrations && OptionsEffets.Actif("vibrations"))
            {
                if (phase == 2) Vibrer(amplitudeSouffle, dureeSouffle);
                else Vibrer(amplitude, duree);
            }
            dernierePhase = phase;
        }
        if (!enMarche) dernierePhase = -1;

        // visible des le lancement (discret pendant l'attente du tuto), plein quand le rythme tourne
        visible = Mathf.MoveTowards(visible, enMarche ? 1f : luminositeAttente, Time.deltaTime / 1.5f);
        // chaque option s'allume / s'eteint en fondu
        fonduDisque = Mathf.MoveTowards(fonduDisque, OptionsEffets.Actif("lumiere") ? 1f : 0f, Time.deltaTime / 0.6f);
        fonduLumiere = Mathf.MoveTowards(fonduLumiere, OptionsEffets.Actif("lumiere") ? 1f : 0f, Time.deltaTime / 0.6f);

        PlacerCercle();
        PlacerLumiere();
    }

    void PlacerLumiere()
    {
        if (lumiere == null || tete == null) return;
        float y = (sol != null ? sol.position.y : 0f) + hauteurLumiere;
        lumiere.transform.position = new Vector3(tete.position.x, y, tete.position.z);
        lumiere.shadows = LightShadows.None;
        lumiere.color = StyleUI.Ou(style).Accent();
        // meme fondu d'apparition que le disque (discret avant que le rythme demarre)
        float force = visible * fonduLumiere;
        float ouverture = 1f - Enveloppe; // 1 = cercle large (poumons vides), 0 = cercle serre (poumons pleins)
        lumiere.intensity = Mathf.Lerp(intensiteFermee, intensiteOuverte, ouverture) * force * multiplicateurLumiere;
        lumiere.range = Mathf.Lerp(porteeFermee, porteeOuverte, ouverture) * multiplicateurPortee;
        lumiere.enabled = force > 0f;
    }

    void PlacerCercle()
    {
        if (cercle == null || tete == null) return;

        float force = visible * fonduDisque;
        cercle.enabled = force > 0f;
        if (!cercle.enabled) return;

        float y = (sol != null ? sol.position.y : 0f) + hauteurCercle;
        cercle.transform.position = new Vector3(tete.position.x, y, tete.position.z);
        cercle.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // a plat, face vers le haut

        float rayon = Mathf.Lerp(rayonOuvert, rayonFerme, Enveloppe); // poumons pleins = serre
        cercle.transform.localScale = Vector3.one * (2f * rayon / rayonTexture);

        if (matCercle != null)
        {
            Color c = StyleUI.Ou(style).Accent();
            c.a = Mathf.Clamp01(luminosite * force * Mathf.Lerp(1f, 0.75f, Enveloppe)); // comme la lumiere : plus vif quand le cercle est large
            matCercle.SetColor("_BaseColor", c);
            matCercle.SetFloat("_Multiplicateur", multiplicateurLumiere);
            matCercle.SetFloat("_Opacite", opaciteDisque);
        }
    }

    void Vibrer(float force, float temps)
    {
        // les manettes du rig XRI ont un HapticImpulsePlayer ; sinon on passe par l'API XR generale
        bool envoye = false;
        if (joueursHaptiques != null)
            foreach (HapticImpulsePlayer h in joueursHaptiques)
                if (h != null && h.isActiveAndEnabled && h.SendHapticImpulse(force, temps)) envoye = true;
        if (envoye) return;

        UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(UnityEngine.XR.InputDeviceCharacteristics.Controller, manettes);
        foreach (UnityEngine.XR.InputDevice m in manettes)
            if (m.TryGetHapticCapabilities(out UnityEngine.XR.HapticCapabilities c) && c.supportsImpulse)
                m.SendHapticImpulse(0, force, temps);
    }

    void OnDestroy()
    {
        if (matCercle != null) Destroy(matCercle);
    }
}
