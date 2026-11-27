using UnityEngine;
using Unity.XR.CoreUtils;

// petites animations pour rendre le decor vivant (sur la racine de chaque prefab de decor)
// tout se fait dans un seul Update, pas de shader special : leger pour un casque autonome
public class VieDecor : MonoBehaviour
{
    // 0 = coupe, 1 = normal, plus = plus fort
    public float intensiteVent = 1f;
    public float intensiteEau = 1f;
    public float intensiteFlottants = 1f;
    public float intensiteParticules = 1f;

    public Transform[] plantes;   // pivots places a la base de chaque plante
    public Renderer[] eaux;
    public Transform[] flottants; // nenuphars, branches sur l'eau...
    public ParticleSystem particules;

    public float angleVent = 4f;    // en degres
    public float vitesseVent = 1.3f;
    public float vitesseEau = 0.02f;
    public float hauteurFlottants = 0.015f; // en metres
    public float vitesseFlottants = 0.7f;

    // respiration : a l'inspiration les plantes se penchent vers le joueur et y restent pendant "retiens",
    // a l'expiration elles basculent vers l'exterieur, puis reviennent droites pendant "maintiens"
    public float amplitudeRespiration = 25f; // en degres, 0 = coupe
    public float porteeRespiration = 0f;     // en metres, 0 = tout le decor ; sinon au-dela les plantes ne suivent plus

    // le decor est un prefab : la respiration et la camera du joueur sont trouvees au lancement
    RespirationCarree respiration;
    Transform joueur;
    float penchePrecedent;

    Quaternion[] rotationsPlantes;
    Vector3[] positionsFlottants;
    Quaternion[] rotationsFlottants;
    Material[] materiauxEau;
    Color[] couleursEau;
    Vector3[] positionsEau;
    float debitParticules;

    void Start()
    {
        rotationsPlantes = new Quaternion[plantes.Length];
        for (int i = 0; i < plantes.Length; i++)
            rotationsPlantes[i] = plantes[i].rotation;

        positionsFlottants = new Vector3[flottants.Length];
        rotationsFlottants = new Quaternion[flottants.Length];
        for (int i = 0; i < flottants.Length; i++)
        {
            positionsFlottants[i] = flottants[i].position;
            rotationsFlottants[i] = flottants[i].rotation;
        }

        materiauxEau = new Material[eaux.Length];
        couleursEau = new Color[eaux.Length];
        positionsEau = new Vector3[eaux.Length];
        for (int i = 0; i < eaux.Length; i++)
        {
            materiauxEau[i] = eaux[i].material; // copie, on ne touche pas a l'asset
            couleursEau[i] = materiauxEau[i].GetColor("_BaseColor");
            positionsEau[i] = eaux[i].transform.position;
        }

        if (particules != null)
            debitParticules = particules.emission.rateOverTimeMultiplier;

        respiration = FindAnyObjectByType<RespirationCarree>(FindObjectsInactive.Include);
        joueur = FindAnyObjectByType<XROrigin>().Camera.transform;
    }

    // +1 = penchee vers le joueur, -1 = vers l'exterieur ; continue d'une phase a l'autre (aucun a-coup)
    //   inspire 0 -> +1, retiens +1, souffle +1 -> -1, maintiens -1 -> 0
    float Penche()
    {
        float cible = 0f;
        if (respiration.enMarche && OptionsEffets.Actif("plantes"))
        {
            float p = Mathf.Clamp01(respiration.tempsPhase / respiration.dureePhase);
            float d = p * p * (3f - 2f * p);
            switch (respiration.phase)
            {
                case 0: cible = d; break;
                case 1: cible = 1f; break;
                case 2: cible = 1f - 2f * d; break;
                default: cible = -(1f - d); break;
            }
        }
        // petit lissage : si le rythme s'arrete ou saute de phase, les plantes y vont en douceur
        penchePrecedent = Mathf.Lerp(penchePrecedent, cible, 1f - Mathf.Exp(-Time.deltaTime / 0.25f));
        return penchePrecedent;
    }

    void Update()
    {
        float t = Time.time;

        // vent : une onde qui traverse le decor, avec des rafales lentes
        float rafale = 0.7f + 0.3f * Mathf.Sin(t * 0.35f);
        float penche = Penche() * amplitudeRespiration;
        Vector3 centre = joueur.position;
        for (int i = 0; i < plantes.Length; i++)
        {
            Vector3 p = plantes[i].position;
            float onde = Mathf.Sin(t * vitesseVent + p.x * 0.4f + p.z * 0.3f);
            float angle = onde * angleVent * rafale * intensiteVent;
            Quaternion vent = Quaternion.Euler(angle, 0f, angle * 0.6f);

            // souffle : la verticale de la plante pivote VERS le joueur (penche > 0, inspiration)
            // ou a l'oppose (penche < 0, expiration) ; construit sans produit vectoriel : aucun doute sur le sens
            Quaternion souffle = Quaternion.identity;
            if (penche != 0f)
            {
                Vector3 versJoueur = centre - p;
                versJoueur.y = 0f;
                float distance = versJoueur.magnitude;
                float poids = porteeRespiration <= 0f ? 1f : Mathf.Clamp01((porteeRespiration - distance) / (porteeRespiration * 0.5f));
                if (poids > 0f && distance > 0.01f)
                {
                    float a = penche * poids * Mathf.Deg2Rad;
                    Vector3 penchee = Vector3.up * Mathf.Cos(a) + (versJoueur / distance) * Mathf.Sin(a);
                    souffle = Quaternion.FromToRotation(Vector3.up, penchee);
                }
            }

            plantes[i].rotation = souffle * vent * rotationsPlantes[i];
        }

        // eau : la texture glisse, la surface ondule un peu et brille plus ou moins
        for (int i = 0; i < eaux.Length; i++)
        {
            float decalage = t * vitesseEau * intensiteEau;
            materiauxEau[i].SetTextureOffset("_BaseMap", new Vector2(decalage, decalage * 0.5f));

            float reflet = 1f + 0.06f * Mathf.Sin(t * 0.9f) * intensiteEau;
            Color c = couleursEau[i] * reflet;
            c.a = couleursEau[i].a;
            materiauxEau[i].SetColor("_BaseColor", c);

            eaux[i].transform.position = positionsEau[i] + Vector3.up * Mathf.Sin(t * 0.6f) * 0.004f * intensiteEau;
        }

        // elements flottants : montent, descendent et tournent doucement
        for (int i = 0; i < flottants.Length; i++)
        {
            float phase = i * 1.7f;
            float y = Mathf.Sin(t * vitesseFlottants + phase) * hauteurFlottants * intensiteFlottants;
            float tourne = Mathf.Sin(t * 0.25f + phase) * 6f * intensiteFlottants;

            flottants[i].position = positionsFlottants[i] + Vector3.up * y;
            flottants[i].rotation = Quaternion.Euler(0f, tourne, 0f) * rotationsFlottants[i];
        }

        // particules : plus ou moins nombreuses
        if (particules != null)
        {
            ParticleSystem.EmissionModule emission = particules.emission;
            emission.rateOverTimeMultiplier = debitParticules * intensiteParticules;
        }
    }

    void OnDestroy()
    {
        if (materiauxEau == null) return;
        foreach (Material m in materiauxEau)
            if (m != null) Destroy(m);
    }
}
