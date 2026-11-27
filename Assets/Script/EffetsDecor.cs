using System.Collections.Generic;
using UnityEngine;

// fait vivre le decor affiche, au rythme de la respiration ; chaque effet se regle (et se coupe) dans le preset
// d'ambiance du decor (rubrique "Vie du décor"), lu en direct via AmbianceDecor.Actuel :
//   - champignons lumineux : brillent plus fort a l'inspiration, s'adoucissent a l'expiration
//   - petales / feuilles qui tombent doucement autour du joueur
//   - sons ponctuels rares et spatialises (oiseau, grenouille, criquet) au hasard autour du joueur
// (les etoiles filantes et les oiseaux sont dans le shader du ciel, les vagues de vent dans VieDecor)
// bouton de l'onglet Effets : Champignons (foret seulement)
// leger pour un casque : deux petits ParticleSystem, deux AudioSource, quelques materiaux copies
// installe par Tools/Créer le menu (enfant "Effets décor" de "Repères respiration")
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

    public bool logs = true;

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
    int dernierePhase = -1;

    class Lueur
    {
        public Material materiau; // copie, jamais l'asset
        public Color base_;
    }

    static PresetAmbiance Preset => AmbianceDecor.Actuel;

    void Start()
    {
        if (respiration == null) respiration = FindAnyObjectByType<RespirationCarree>();
        if (reperes == null) reperes = FindAnyObjectByType<RepereRespiration>();
        if (tete == null && Camera.main != null) tete = Camera.main.transform;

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
        if (p == null || tete == null) return;

        bool enMarche = respiration != null && respiration.enMarche;
        int phase = respiration != null ? respiration.phase : 3;

        // champignons : pleins feux poumons pleins, tres doux poumons vides
        // (sans HDR, monter au-dessus de 1 ne se voit presque pas : on joue donc entre 25 % et 100 %)
        float a = OptionsEffets.Actif("champignons") ? p.respirationChampignons : 0f;
        float e = reperes != null ? reperes.Enveloppe : 0f;
        float cible = enMarche && a > 0f ? Mathf.Lerp(1f - 0.75f * a, 1f, e) : 1f;
        facteurLueur = Mathf.Lerp(facteurLueur, cible, 1f - Mathf.Exp(-Time.deltaTime / 0.3f));
        if (logs && enMarche && phase != dernierePhase && lueurs != null && lueurs.Count > 0)
            Debug.Log("EffetsDecor : phase " + phase + ", champignons à " + Mathf.RoundToInt(facteurLueur * 100f) + " % (de "
                      + Mathf.RoundToInt((1f - 0.75f * a) * 100f) + " % poumons vides à 100 % poumons pleins), " + lueurs.Count + " matériau(x)");
        if (lueurs != null)
            foreach (Lueur l in lueurs)
                l.materiau.SetColor("_EmissionColor", l.base_ * facteurLueur);

        dernierePhase = enMarche ? phase : -1;


        // petales : suivent le joueur, coupes si le preset le dit
        if (petales != null)
        {
            petales.transform.position = new Vector3(tete.position.x, Sol() + 4f, tete.position.z);
            ParticleSystem.EmissionModule emission = petales.emission;
            emission.rateOverTime = p.petales ? p.nombrePetales / 16f : 0f;
            ParticleSystem.MainModule main = petales.main;
            Color clair = Color.Lerp(p.couleurPetales, Color.white, 0.4f);
            main.startColor = new ParticleSystem.MinMaxGradient(p.couleurPetales, clair);
        }

        // sons ponctuels rares
        if (Time.time >= prochainSon)
        {
            prochainSon = Time.time + Random.Range(Mathf.Max(2f, p.intervalleMin), Mathf.Max(p.intervalleMin + 1f, p.intervalleMax));
            if (p.sonsPonctuels && OptionsEffets.Actif(OptionsEffets.sonsNature)) JouerPonctuel(p);
        }
    }

    float Sol()
    {
        return sol != null ? sol.position.y : 0f;
    }

    // ---------------------------------------------------------------- decor affiche
    void ChercherDecor()
    {
        prochaineRecherche = Time.time + 1f;
        if (decor != null && decor.isActiveAndEnabled) return;

        decor = null;
        foreach (VieDecor v in FindObjectsByType<VieDecor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (v.isActiveAndEnabled) decor = v;
        if (decor == null) { lueurs = null; return; }

        if (!lueursParDecor.TryGetValue(decor, out lueurs))
        {
            lueurs = TrouverLueurs(decor, logs);
            lueursParDecor[decor] = lueurs;
            if (logs) Debug.Log("EffetsDecor : décor « " + decor.name + " », " + lueurs.Count + " matériau(x) lumineux qui respirent");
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

    static List<Lueur> TrouverLueurs(VieDecor v, bool logs)
    {
        List<Lueur> liste = new List<Lueur>();
        Dictionary<Material, Material> copies = new Dictionary<Material, Material>();

        // diagnostic : tous les materiaux du decor, avec leur emission ; [RESPIRE] = retenu pour l'effet
        if (logs)
        {
            HashSet<Material> vus = new HashSet<Material>();
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            int emissifs = 0;
            foreach (Renderer r in v.GetComponentsInChildren<Renderer>(true))
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null || !vus.Add(m)) continue;
                    bool aEmission = m.HasProperty("_EmissionColor");
                    Color c = aEmission ? m.GetColor("_EmissionColor") : Color.black;
                    bool emissif = aEmission && m.IsKeywordEnabled("_EMISSION") && c.maxColorComponent >= 0.01f;
                    if (emissif) emissifs++;
                    sb.Append(emissif && EstLueur(m) ? "  [RESPIRE] " : emissif ? "  [émission] " : "  ");
                    sb.Append(m.name).Append(" (").Append(m.shader.name).Append(")");
                    if (aEmission) sb.Append(" émission ").Append(c.r.ToString("0.00")).Append("/").Append(c.g.ToString("0.00")).Append("/").Append(c.b.ToString("0.00"))
                                   .Append(m.IsKeywordEnabled("_EMISSION") ? " activée" : " DÉSACTIVÉE");
                    sb.Append("\n");
                }
            Debug.Log("EffetsDecor : matériaux de « " + v.name + " » (" + vus.Count + ", dont " + emissifs + " avec émission)\n" + sb);
        }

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
        if (materiauPetales == null) return null;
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
        if (p.oiseaux && clipsOiseaux != null && clipsOiseaux.Length > 0) choix.Add(clipsOiseaux);
        if (p.grenouilles && clipsGrenouilles != null && clipsGrenouilles.Length > 0) choix.Add(clipsGrenouilles);
        if (p.criquets && clipsCriquets != null && clipsCriquets.Length > 0) choix.Add(clipsCriquets);
        if (choix.Count == 0) return;

        AudioClip[] famille = choix[Random.Range(0, choix.Count)];
        AudioClip clip = famille[Random.Range(0, famille.Length)];
        if (clip == null) return;

        // au hasard autour du joueur, entre 5 et 12 m ; les oiseaux un peu plus haut
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float distance = Random.Range(5f, 12f);
        float hauteur = famille == clipsOiseaux ? Random.Range(2f, 5f) : Random.Range(0.1f, 0.8f);
        AudioSource s = sources[prochaineSource];
        prochaineSource = (prochaineSource + 1) % sources.Length;
        s.transform.position = new Vector3(tete.position.x + Mathf.Cos(angle) * distance, Sol() + hauteur,
                                           tete.position.z + Mathf.Sin(angle) * distance);
        s.pitch = Random.Range(0.93f, 1.07f);
        s.PlayOneShot(clip, p.volumePonctuels * Random.Range(0.7f, 1f));
        if (logs) Debug.Log("EffetsDecor : son « " + clip.name + " » à " + distance.ToString("0") + " m");
    }

    void OnDestroy()
    {
        foreach (List<Lueur> liste in lueursParDecor.Values)
            foreach (Lueur l in liste)
                if (l.materiau != null) Destroy(l.materiau);
    }
}
