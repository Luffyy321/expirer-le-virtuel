using UnityEngine;

// une quinzaine de points lumineux discrets autour du joueur, au rythme de RespirationCarree :
//   inspire : aspires vers le joueur      retiens : flottent pres de lui
//   souffle : souffles vers l'exterieur   maintiens : flottent loin
// leger pour un casque : un ParticleSystem sans simulation, le script place lui-meme les 15 particules
// installe par Tools/Créer le menu (enfant "Particules souffle" de "Repères respiration")
[RequireComponent(typeof(ParticleSystem))]
public class ParticulesSouffle : MonoBehaviour
{
    public RepereRespiration reperes; // donne l'enveloppe (0 = poumons vides, 1 = pleins)
    public Transform tete;            // la Main Camera
    public Transform sol;             // le XR Origin (hauteur du sol)
    public StyleUI style;             // couleur d'accent du decor

    [Range(1, 40)] public int nombre = 15;
    public float rayonLoin = 2.8f;    // en metres, poumons vides
    public float rayonProche = 0.9f;  // poumons pleins
    public float hauteurMin = 0.4f;   // au-dessus du sol
    public float hauteurMax = 1.8f;
    public float taille = 0.045f;     // en metres
    [Range(0f, 1f)] public float luminosite = 0.55f;
    public float flottement = 0.08f;  // en metres, petite derive permanente

    ParticleSystem systeme;
    ParticleSystem.Particle[] points;
    float[] angles, hauteurs, ecarts, phases, retards;
    float fondu = 1f;
    float[] enveloppes; // chaque point suit l'enveloppe avec son propre petit retard : un mouvement de nuee

    void Start()
    {
        systeme = GetComponent<ParticleSystem>();
        ParticleSystem.MainModule main = systeme.main;
        main.loop = false;
        main.playOnAwake = false;
        main.maxParticles = nombre;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.simulationSpeed = 0f; // le script fait tout
        ParticleSystem.EmissionModule emission = systeme.emission;
        emission.enabled = false;

        points = new ParticleSystem.Particle[nombre];
        angles = new float[nombre];
        hauteurs = new float[nombre];
        ecarts = new float[nombre];
        phases = new float[nombre];
        retards = new float[nombre];
        enveloppes = new float[nombre];
        Random.State ancien = Random.state;
        Random.InitState(1234);
        for (int i = 0; i < nombre; i++)
        {
            // reparties tout autour, avec un peu de hasard
            angles[i] = (i + Random.Range(-0.35f, 0.35f)) / nombre * Mathf.PI * 2f;
            hauteurs[i] = Random.Range(hauteurMin, hauteurMax);
            ecarts[i] = Random.Range(0.85f, 1.15f);
            phases[i] = Random.Range(0f, 100f);
            retards[i] = Random.Range(0.15f, 0.6f);
            points[i].remainingLifetime = 1e6f;
            points[i].startLifetime = 1e6f;
            points[i].velocity = Vector3.zero;
        }
        Random.state = ancien;
        systeme.Play();
    }

    void LateUpdate()
    {
        if (tete == null || points == null) return;

        float cible = reperes != null ? reperes.Enveloppe : 0f;
        float t = Time.time;
        Vector3 centre = new Vector3(tete.position.x, sol != null ? sol.position.y : 0f, tete.position.z);
        Color accent = StyleUI.Ou(style).Accent();

        for (int i = 0; i < nombre; i++)
        {
            enveloppes[i] = Mathf.Lerp(enveloppes[i], cible, 1f - Mathf.Exp(-Time.deltaTime / retards[i]));
            float e = enveloppes[i];

            // aspires en spirale douce vers le joueur, souffles vers l'exterieur
            float rayon = Mathf.Lerp(rayonLoin, rayonProche, e) * ecarts[i];
            float angle = angles[i] + e * 0.6f + Mathf.Sin(t * 0.07f + phases[i]) * 0.15f;
            float y = hauteurs[i] + Mathf.Sin(t * 0.35f + phases[i]) * flottement * 1.5f;
            Vector3 derive = new Vector3(Mathf.Sin(t * 0.23f + phases[i] * 1.3f), 0f, Mathf.Cos(t * 0.19f + phases[i] * 0.7f)) * flottement;

            points[i].position = centre + new Vector3(Mathf.Cos(angle) * rayon, y, Mathf.Sin(angle) * rayon) + derive;

            // scintillement leger ; un peu plus vifs quand ils sont pres (poumons pleins)
            float scintille = 0.7f + 0.3f * Mathf.Sin(t * 1.3f + phases[i] * 3f);
            Color c = accent;
            c.a = Mathf.Clamp01(luminosite * scintille * Mathf.Lerp(0.7f, 1f, e)) * fondu;
            points[i].startColor = c;
            points[i].startSize = taille * Mathf.Lerp(0.9f, 1.1f, scintille);
            points[i].remainingLifetime = 1e6f;
        }
        systeme.SetParticles(points, nombre);
    }
}
