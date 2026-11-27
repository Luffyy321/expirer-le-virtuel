using System.Collections.Generic;
using UnityEngine;

// fait vivre le decor affiche, au rythme de la respiration ; chaque effet se regle (et se coupe) dans le preset
// d'ambiance du decor (rubrique "Vie du décor"), lu en direct via AmbianceDecor.Actuel :
//   - champignons lumineux : brillent plus fort a l'inspiration, s'adoucissent a l'expiration
//   - petales / feuilles qui tombent doucement autour du joueur
//   - sons ponctuels rares et spatialises (oiseau, grenouille, criquet) au hasard autour du joueur
// bouton de l'onglet Effets : Champignons (foret seulement) ; carte "Sons de nature" de l'onglet Sons
// leger pour un casque : un petit ParticleSystem, deux AudioSource, quelques materiaux copies
public class EffetsDecor : MonoBehaviour
{
    public RespirationCarree respiration;
    public RepereRespiration reperes; // l'enveloppe (0 = poumons vides, 1 = pleins)
    public Transform tete;            // la Main Camera
    public Transform sol;             // le XR Origin

    public Material materiauPetales;

    public AudioClip[] clipsOiseaux;
    public AudioClip[] clipsGrenouilles;
    public AudioClip[] clipsCriquets;

    // decor affiche et ses elements
    VieDecor decor;
    float prochaineRecherche;
    readonly Dictionary<VieDecor, List<Lueur>> lueursParDecor = new Dictionary<VieDecor, List<Lueur>>();
    List<Lueur> lueurs;
    float facteurLueur = 1f;

    ParticleSystem petales;
    AudioSource[] sources;
    int prochaineSource;
    float prochainSon;

    class Lueur
    {
        public Material materiau; // copie, jamais l'asset
        public Color base_;
    }

    static PresetAmbiance Preset => AmbianceDecor.Actuel;

    void Start()
    {
        petales = CreerPetales();

        sources = new AudioSource[2];
        for (int i = 0; i < sources.Length; i++)
        {
            GameObject go = new GameObject("Son ponctuel " + (i + 1));
            go.transform.SetParent(transform, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 1f;        // spatialise : on entend d'ou ca vient
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = 2f;
            s.maxDistance = 30f;
            s.dopplerLevel = 0f;
            sources[i] = s;
        }
        prochainSon = Time.time + Random.Range(6f, 12f);
    }

    void Update()
    {
        if (Time.time >= prochaineRecherche) ChercherDecor();
        PresetAmbiance p = Preset;
        if (p == null) return;

        // champignons : pleins feux poumons pleins, tres doux poumons vides
        // (sans HDR, monter au-dessus de 1 ne se voit presque pas : on joue donc entre 25 % et 100 %)
        float a = OptionsEffets.Actif("champignons") ? p.respirationChampignons : 0f;
        float cible = respiration.enMarche && a > 0f ? Mathf.Lerp(1f - 0.75f * a, 1f, reperes.Enveloppe) : 1f;
        facteurLueur = Mathf.Lerp(facteurLueur, cible, 1f - Mathf.Exp(-Time.deltaTime / 0.3f));
        if (lueurs != null)
            foreach (Lueur l in lueurs)
                l.materiau.SetColor("_EmissionColor", l.base_ * facteurLueur);

        // petales : suivent le joueur, coupes si le preset le dit
        petales.transform.position = new Vector3(tete.position.x, sol.position.y + 4f, tete.position.z);
        ParticleSystem.EmissionModule emission = petales.emission;
        emission.rateOverTime = p.petales ? p.nombrePetales / 16f : 0f;
        ParticleSystem.MainModule main = petales.main;
        main.startColor = new ParticleSystem.MinMaxGradient(p.couleurPetales, Color.Lerp(p.couleurPetales, Color.white, 0.4f));

        // sons ponctuels rares
        if (Time.time >= prochainSon)
        {
            prochainSon = Time.time + Random.Range(p.intervalleMin, p.intervalleMax);
            if (p.sonsPonctuels && OptionsEffets.Actif(OptionsEffets.sonsNature)) JouerPonctuel(p);
        }
    }

    // ---------------------------------------------------------------- decor affiche
    void ChercherDecor()
    {
        prochaineRecherche = Time.time + 1f;
        if (decor != null && decor.isActiveAndEnabled) return;

        decor = null;
        foreach (VieDecor v in FindObjectsByType<VieDecor>())
            if (v.isActiveAndEnabled) decor = v;
        if (decor == null) { lueurs = null; return; }

        if (!lueursParDecor.TryGetValue(decor, out lueurs))
        {
            lueurs = TrouverLueurs(decor);
            lueursParDecor[decor] = lueurs;
        }
    }

    // les materiaux lumineux des champignons (et des petites capsules lumineuses) : copies propres a ce decor
    static readonly string[] motsLueurs = { "mushroom", "shroom", "champi", "fung", "glow" };

    static bool EstLueur(Material m)
    {
        string n = m.name.ToLower();
        foreach (string mot in motsLueurs) if (n.Contains(mot)) return true;
        return false;
    }

    static List<Lueur> TrouverLueurs(VieDecor v)
    {
        List<Lueur> liste = new List<Lueur>();
        Dictionary<Material, Material> copies = new Dictionary<Material, Material>();

        foreach (Renderer r in v.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            bool change = false;
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m == null || !m.HasProperty("_EmissionColor") || !EstLueur(m)) continue;
                if (copies.ContainsKey(m)) { mats[i] = copies[m]; change = true; continue; }
                Color c = m.GetColor("_EmissionColor");
                if (!m.IsKeywordEnabled("_EMISSION") || c.maxColorComponent < 0.01f) continue;

                if (!copies.TryGetValue(m, out Material copie))
                {
                    copie = new Material(m) { name = m.name + " (respire)" };
                    copies[m] = copie;
                    liste.Add(new Lueur { materiau = copie, base_ = c });
                }
                mats[i] = copie;
                change = true;
            }
            if (change) r.sharedMaterials = mats;
        }
        return liste;
    }

    // ---------------------------------------------------------------- petales
    ParticleSystem CreerPetales()
    {
        ParticleSystem ps = NouveauSysteme("Pétales", materiauPetales, 40);
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = 16f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.055f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        ParticleSystem.ShapeModule forme = ps.shape;
        forme.enabled = true;
        forme.shapeType = ParticleSystemShapeType.Box;
        forme.scale = new Vector3(10f, 0.2f, 10f);

        // chute lente (4 m en 16 s) qui flotte de cote, en tournant
        ParticleSystem.VelocityOverLifetimeModule vitesse = ps.velocityOverLifetime;
        vitesse.enabled = true;
        vitesse.space = ParticleSystemSimulationSpace.World;
        vitesse.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
        vitesse.y = new ParticleSystem.MinMaxCurve(-0.3f, -0.2f);
        vitesse.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
        ParticleSystem.NoiseModule bruit = ps.noise;
        bruit.enabled = true;
        bruit.quality = ParticleSystemNoiseQuality.Low;
        bruit.strength = 0.25f;
        bruit.frequency = 0.3f;
        ParticleSystem.RotationOverLifetimeModule rotation = ps.rotationOverLifetime;
        rotation.enabled = true;
        rotation.z = new ParticleSystem.MinMaxCurve(-1f, 1f); // radians par seconde
        ParticleSystem.ColorOverLifetimeModule couleur = ps.colorOverLifetime;
        couleur.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
        couleur.color = g;

        ps.Play();
        return ps;
    }

    ParticleSystem NouveauSysteme(string nom, Material mat, int max)
    {
        GameObject go = new GameObject(nom);
        go.transform.SetParent(transform, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSpeed = 0f;
        main.maxParticles = max;
        main.gravityModifier = 0f;
        ParticleSystem.ShapeModule forme = ps.shape;
        forme.enabled = false;
        ParticleSystemRenderer rendu = go.GetComponent<ParticleSystemRenderer>();
        rendu.sharedMaterial = mat;
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rendu.receiveShadows = false;
        return ps;
    }

    // ---------------------------------------------------------------- sons ponctuels
    void JouerPonctuel(PresetAmbiance p)
    {
        List<AudioClip[]> choix = new List<AudioClip[]>();
        if (p.oiseaux) choix.Add(clipsOiseaux);
        if (p.grenouilles) choix.Add(clipsGrenouilles);
        if (p.criquets) choix.Add(clipsCriquets);
        if (choix.Count == 0) return;

        AudioClip[] famille = choix[Random.Range(0, choix.Count)];
        AudioClip clip = famille[Random.Range(0, famille.Length)];

        // au hasard autour du joueur, entre 5 et 12 m ; les oiseaux un peu plus haut
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float distance = Random.Range(5f, 12f);
        float hauteur = famille == clipsOiseaux ? Random.Range(2f, 5f) : Random.Range(0.1f, 0.8f);
        AudioSource s = sources[prochaineSource];
        prochaineSource = (prochaineSource + 1) % sources.Length;
        s.transform.position = new Vector3(tete.position.x + Mathf.Cos(angle) * distance, sol.position.y + hauteur,
                                           tete.position.z + Mathf.Sin(angle) * distance);
        s.pitch = Random.Range(0.93f, 1.07f);
        s.PlayOneShot(clip, p.volumePonctuels * Random.Range(0.7f, 1f));
    }

    void OnDestroy()
    {
        foreach (List<Lueur> liste in lueursParDecor.Values)
            foreach (Lueur l in liste)
                Destroy(l.materiau);
    }
}
