using UnityEngine;
using Unity.XR.CoreUtils;

// petites animations pour rendre le decor vivant, rempli par Tools/Préparer les décors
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
    public RespirationCarree respiration;    // trouvee toute seule si vide
    public Transform joueur;                 // la camera, trouvee toute seule si vide
    public bool logs = true;                 // verifier que les plantes recoivent bien la respiration
    public int versionReglages = 0;          // met a jour une seule fois les anciens reglages
    const int version = 2;                   // 1 : 15 degres, tout le decor ; 2 : 25 degres

    int dernierePhase = -2;
    bool dernierEnMarche;
    float penchePrecedent;

    Quaternion[] rotationsPlantes;
    Vector3[] positionsFlottants;
    Quaternion[] rotationsFlottants;
    Material[] materiauxEau;
    Color[] couleursEau;
    Vector3[] positionsEau;
    float debitParticules;

    // anciens reglages (effet invisible) remplaces une seule fois ; appele aussi par Tools/Créer le menu
    public bool MettreAJourReglages()
    {
        if (versionReglages >= version) return false;
        amplitudeRespiration = 25f;
        porteeRespiration = 0f;
        versionReglages = version;
        return true;
    }

    void Awake()
    {
        MettreAJourReglages(); // les decors deja prepares avant ce changement en profitent aussi
    }

    void Start()
    {
        rotationsPlantes = new Quaternion[plantes.Length];
        for (int i = 0; i < plantes.Length; i++)
            if (plantes[i] != null) rotationsPlantes[i] = plantes[i].rotation;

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

        if (respiration == null) respiration = FindAnyObjectByType<RespirationCarree>(FindObjectsInactive.Include);
        if (joueur == null && Camera.main != null) joueur = Camera.main.transform;
        if (joueur == null)
        {
            // camera XR sans le tag MainCamera : on passe par le XR Origin
            XROrigin origin = FindAnyObjectByType<XROrigin>();
            if (origin != null && origin.Camera != null) joueur = origin.Camera.transform;
        }

        if (logs) LogDepart();
    }

    void LogDepart()
    {
        int dansPortee = 0, nulles = 0, figees = 0;
        Vector3 centre = joueur != null ? joueur.position : transform.position;
        float plusLoin = 0f;
        foreach (Transform plante in plantes)
        {
            if (plante == null) { nulles++; continue; }
            Vector3 d = plante.position - centre;
            d.y = 0f;
            plusLoin = Mathf.Max(plusLoin, d.magnitude);
            if (porteeRespiration <= 0f || d.magnitude < porteeRespiration) dansPortee++;
            // un mesh fusionne par le "static batching" ne bouge plus, meme si on tourne son pivot
            foreach (Renderer r in plante.GetComponentsInChildren<Renderer>())
                if (r.isPartOfStaticBatch) { figees++; break; }
        }
        Debug.Log("VieDecor (" + name + ") : respiration " + (respiration != null ? "trouvée (" + respiration.name + ")" : "ABSENTE")
                  + ", joueur " + (joueur != null ? joueur.name : "ABSENT (centre du décor utilisé)")
                  + ", " + plantes.Length + " plantes, " + dansPortee + " dans la portée"
                  + (porteeRespiration <= 0f ? " (tout le décor)" : " (" + porteeRespiration + " m)")
                  + ", la plus loin à " + plusLoin.ToString("0.0") + " m, amplitude " + amplitudeRespiration + "°"
                  + (nulles > 0 ? ", " + nulles + " plantes manquantes" : "")
                  + (figees > 0 ? ", ATTENTION " + figees + " plantes figées par le static batching (décocher Static)" : ""));
        if (respiration != null && !respiration.enMarche)
            Debug.Log("VieDecor (" + name + ") : le rythme n'est pas encore lancé, les plantes attendent");
    }

    void LogPhase()
    {
        if (!logs || respiration == null) return;
        if (respiration.enMarche == dernierEnMarche && respiration.phase == dernierePhase) return;
        dernierEnMarche = respiration.enMarche;
        dernierePhase = respiration.phase;
        if (!respiration.enMarche) { Debug.Log("VieDecor (" + name + ") : rythme arrêté, plantes droites"); return; }
        LogMesure(respiration.phase);
        string[] effets = { "se penchent vers toi", "restent penchées vers toi", "basculent vers l'extérieur", "reviennent droites" };
        Debug.Log("VieDecor (" + name + ") : phase " + respiration.phase + ", les plantes " + effets[Mathf.Clamp(respiration.phase, 0, 3)]
                  + " (jusqu'à " + amplitudeRespiration + "°)");
    }

    // mesure reelle, au changement de phase, sur la plante la plus proche : de combien son sommet
    // s'est rapproche (ou eloigne) du joueur par rapport au repos, a la fin de la phase precedente
    void LogMesure(int phase)
    {
        if (joueur == null || plantes.Length == 0) return;
        int proche = -1;
        float meilleur = float.MaxValue;
        for (int i = 0; i < plantes.Length; i++)
        {
            if (plantes[i] == null) continue;
            Vector3 d = plantes[i].position - joueur.position;
            d.y = 0f;
            if (d.sqrMagnitude < meilleur) { meilleur = d.sqrMagnitude; proche = i; }
        }
        if (proche < 0) return;

        Transform plante = plantes[proche];
        float hauteur = 0.3f;
        Renderer r = plante.GetComponentInChildren<Renderer>();
        if (r != null) hauteur = Mathf.Max(0.05f, r.bounds.size.y);

        // inclinaison ajoutee au repos (souffle + vent), appliquee a la verticale
        Vector3 haut = (plante.rotation * Quaternion.Inverse(rotationsPlantes[proche])) * Vector3.up;
        Vector3 versJoueur = joueur.position - plante.position;
        versJoueur.y = 0f;
        float deplacement = Vector3.Dot(new Vector3(haut.x, 0f, haut.z), versJoueur.normalized) * hauteur;

        string[] finDe = { "du maintien", "d'inspiration", "de rétention", "d'expiration" }; // phase precedente
        string sens = deplacement > 0.005f ? "VERS toi" : deplacement < -0.005f ? "vers l'EXTÉRIEUR" : "droit";
        Debug.Log("VieDecor (" + name + ") : mesure en fin " + finDe[Mathf.Clamp(phase, 0, 3)] + " — plante « " + plante.name + " » à "
                  + Mathf.Sqrt(meilleur).ToString("0.0") + " m : sommet " + Mathf.Abs(deplacement).ToString("0.00") + " m " + sens);
    }

    // +1 = penchee vers le joueur, -1 = vers l'exterieur ; continue d'une phase a l'autre (aucun a-coup)
    //   inspire 0 -> +1, retiens +1, souffle +1 -> -1, maintiens -1 -> 0
    float Penche()
    {
        float cible = 0f;
        if (respiration != null && respiration.enMarche && amplitudeRespiration != 0f && OptionsEffets.Actif("plantes"))
        {
            float p = Mathf.Clamp01(respiration.tempsPhase / Mathf.Max(0.01f, respiration.dureePhase));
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
        LogPhase();
        float penche = Penche() * amplitudeRespiration;
        Vector3 centre = joueur != null ? joueur.position : transform.position;
        for (int i = 0; i < plantes.Length; i++)
        {
            if (plantes[i] == null) continue;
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
