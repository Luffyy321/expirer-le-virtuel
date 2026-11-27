using System.Collections.Generic;
using UnityEngine;

// place les objets en LateUpdate, apres tous les mouvements de la frame (gravite du rig, VerrouDeplacement) :
// ils lisent toujours la position finale du XR Origin, sans saut d'une frame a l'autre
[DefaultExecutionOrder(100)]
public class CerclePierres : MonoBehaviour
{
    public GameObject[] prefabsObjets; // cristaux, orbes, lanternes... on en affiche un a la fois
    public int choixObjet = 0;

    // dans le meme ordre que prefabsObjets, remplis par Tools/Finition du tuto (a corriger a la main si besoin)
    public string[] nomsObjets;    // pour le tuto : "les cristaux", "les lanternes"
    public string[] labelsObjets;  // pour les boutons du menu : "Cristaux", "Lanternes"
    public bool[] femininObjets;   // pour accorder le tuto : "suspendus" / "suspendues"
    public bool[] deboutObjets;    // vrai = l'objet reste droit (tourne seulement autour de Y) : lanternes, lotus...
    public Transform centre;       // le XR Origin, le sol du cercle est a sa hauteur
    public Transform cameraJoueur; // la Main Camera du XR Origin

    public int nombrePierres = 22;
    public float rayonSol = 2.6f;
    public float rayonHaut = 1.35f;

    // au repos, le bas de chaque objet flotte a cette hauteur au-dessus du sol (en metres)
    // calcule avec les bounds du mesh, quel que soit le prefab et sa rotation
    public float hauteurAuSol = 0.05f;

    // mesuree sur la camera apres quelques frames, 1.5 en attendant
    public float hauteurYeux = 1.5f;
    public int framesAvantMesure = 10;

    // reglees par RespirationCarree a chaque frame
    public float progression = 0f; // 0 = au sol, 1 = a hauteur des yeux
    public Color couleur = Color.black;
    public bool vibrer = false;
    public bool briller = false;

    public float intensite = 2f;

    // retour du souffle
    public float amplitudeVibration = 0.03f; // en metres
    public float intensiteSouffle = 1.5f;    // brillance en plus
    public float dureeMontee = 0.05f;
    public float dureeRetombee = 0.3f;

    // flash au changement de phase
    public float dureeMonteeFlash = 0.05f;
    public float dureeRetombeeFlash = 0.4f;

    // file de rendu des objets opaques du cercle (le cercle au sol est en 2480, cf. CercleSol.shader)
    public const int fileObjets = 2490;

    Transform[] pierres;
    float[] angles;
    float[] sousLePivot;  // distance entre le pivot de chaque objet et le bas de son mesh
    List<Material> copies = new List<Material>();  // copies des materiaux du prefab
    List<Material> lumineux = new List<Material>(); // ceux qui brillent avec le souffle
    float vibration = 0f; // 0 a 1
    float brillance = 0f; // 0 a 1
    float forceFlash = 0f;
    float tempsFlash = 999f; // temps depuis le dernier flash
    int frames = 0;
    bool hauteurMesuree = false;

    void Awake()
    {
        // dans Awake pour que le menu connaisse le bon choix dans son Start
        choixObjet = PlayerPrefs.GetInt("objet", choixObjet);
        if (choixObjet < 0 || choixObjet >= prefabsObjets.Length) choixObjet = 0;
    }

    void Start()
    {
        CreerCercle();
    }

    // nom de l'objet choisi, pour les phrases du tuto
    public string NomObjet()
    {
        if (nomsObjets != null && choixObjet < nomsObjets.Length && !string.IsNullOrEmpty(nomsObjets[choixObjet]))
            return nomsObjets[choixObjet];
        return "les pierres";
    }

    public bool Feminin()
    {
        if (femininObjets != null && choixObjet < femininObjets.Length) return femininObjets[choixObjet];
        return NomObjet() == "les pierres";
    }

    // texte du bouton de l'objet n°index dans le menu
    public string LabelObjet(int index)
    {
        if (labelsObjets != null && index < labelsObjets.Length && !string.IsNullOrEmpty(labelsObjets[index]))
            return labelsObjets[index];
        return prefabsObjets[index] != null ? prefabsObjets[index].name : "?";
    }

    // appele par le menu : change d'objet sans toucher au rythme (progression, couleur... restent pareils)
    public void ChangerObjet(int index)
    {
        if (index < 0 || index >= prefabsObjets.Length) return;

        foreach (Transform pierre in pierres)
            Destroy(pierre.gameObject);
        DetruireCopies();

        choixObjet = index;
        PlayerPrefs.SetInt("objet", index);
        PlayerPrefs.Save();

        CreerCercle();
    }

    void CreerCercle()
    {
        if (prefabsObjets.Length == 0 || prefabsObjets[choixObjet] == null)
        {
            Debug.Log("CerclePierres : aucun objet dans la liste");
            pierres = new Transform[0];
            return;
        }

        GameObject prefab = prefabsObjets[choixObjet];

        // copie de chaque materiau du prefab, pour ne pas modifier les assets du projet
        // s'il y a plusieurs materiaux, seuls ceux qui ont deja une emission brillent avec le souffle
        // (la lanterne s'allume, son chapeau reste sombre) ; sinon tous brillent, comme avant
        Dictionary<Material, Material> correspondance = new Dictionary<Material, Material>();
        foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
            foreach (Material m in r.sharedMaterials)
            {
                if (m == null || correspondance.ContainsKey(m)) continue;
                Material copie = new Material(m);
                // dessines apres l'anneau lumineux du sol (file 2480) : il ne passe jamais devant eux
                if (copie.renderQueue <= fileObjets) copie.renderQueue = fileObjets;
                correspondance[m] = copie;
                copies.Add(copie);
                if (m.IsKeywordEnabled("_EMISSION")) lumineux.Add(copie);
            }
        if (lumineux.Count == 0) lumineux.AddRange(copies);
        foreach (Material m in lumineux) m.EnableKeyword("_EMISSION");

        pierres = new Transform[nombrePierres];
        angles = new float[nombrePierres];
        sousLePivot = new float[nombrePierres];
        bool debout = deboutObjets != null && choixObjet < deboutObjets.Length && deboutObjets[choixObjet];

        for (int i = 0; i < nombrePierres; i++)
        {
            GameObject pierre = Instantiate(prefab, transform);
            pierre.name = "Pierre " + i;

            // un peu de variation pour que les pierres ne soient pas toutes pareilles
            // debout : seulement un tour sur lui-meme, il garde le haut en haut
            pierre.transform.rotation = debout
                ? Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * prefab.transform.rotation
                : Random.rotation;
            pierre.transform.localScale = prefab.transform.localScale * Random.Range(0.8f, 1.2f);

            foreach (Renderer r in pierre.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = r.sharedMaterials;
                for (int k = 0; k < mats.Length; k++)
                    if (mats[k] != null && correspondance.TryGetValue(mats[k], out Material copie)) mats[k] = copie;
                r.sharedMaterials = mats;
            }

            sousLePivot[i] = MesurerBas(pierre.transform);
            pierres[i] = pierre.transform;
            angles[i] = i * Mathf.PI * 2f / nombrePierres;
        }

        Placer();
    }

    // de combien le mesh descend sous le pivot, avec la rotation et l'echelle de l'objet
    static float MesurerBas(Transform objet)
    {
        bool trouve = false;
        float bas = 0f;
        foreach (Renderer r in objet.GetComponentsInChildren<Renderer>())
        {
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue; // pas les particules
            float y = r.bounds.min.y;
            bas = trouve ? Mathf.Min(bas, y) : y;
            trouve = true;
        }
        return trouve ? objet.position.y - bas : 0f;
    }

    void Update()
    {
        // on attend que le tracking soit pret avant de lire la hauteur du casque
        if (!hauteurMesuree)
        {
            frames++;
            if (frames >= framesAvantMesure)
            {
                float h = cameraJoueur.position.y - centre.position.y;
                if (h > 0.5f) // sinon le casque n'est pas encore suivi, on reessaie a la frame suivante
                {
                    hauteurYeux = h;
                    hauteurMesuree = true;
                    Debug.Log("hauteur des yeux : " + hauteurYeux);
                }
            }
        }

        // monte vite, retombe en douceur
        vibration = Approcher(vibration, vibrer);
        brillance = Approcher(brillance, briller);
        tempsFlash += Time.deltaTime;
    }

    void LateUpdate()
    {
        Placer();
    }

    // appele par RespirationCarree a chaque changement de phase
    public void Flash(float force)
    {
        forceFlash = force;
        tempsFlash = 0f;
    }

    float ValeurFlash()
    {
        if (tempsFlash < dureeMonteeFlash)
            return tempsFlash / dureeMonteeFlash;

        float descente = 1f - (tempsFlash - dureeMonteeFlash) / dureeRetombeeFlash;
        return Mathf.Max(0f, descente);
    }

    float Approcher(float valeur, bool actif)
    {
        if (actif)
            return Mathf.MoveTowards(valeur, 1f, Time.deltaTime / dureeMontee);
        else
            return Mathf.MoveTowards(valeur, 0f, Time.deltaTime / dureeRetombee);
    }

    void Placer()
    {
        float t = Mathf.SmoothStep(0f, 1f, progression);

        float rayon = Mathf.Lerp(rayonSol, rayonHaut, t);

        for (int i = 0; i < pierres.Length; i++)
        {
            // au repos : le bas du mesh a "hauteurAuSol" du sol ; en haut : le centre a hauteur des yeux
            float hauteur = Mathf.Lerp(sousLePivot[i] + hauteurAuSol, hauteurYeux, t);
            Vector3 decalage = new Vector3(Mathf.Cos(angles[i]) * rayon, hauteur, Mathf.Sin(angles[i]) * rayon);
            Vector3 tremblement = Random.insideUnitSphere * amplitudeVibration * vibration;
            pierres[i].position = centre.position + decalage + tremblement;
        }

        float flash = ValeurFlash() * forceFlash;
        Color emission = couleur * (intensite + brillance * intensiteSouffle + flash);
        foreach (Material m in lumineux) m.SetColor("_EmissionColor", emission);
    }

    void DetruireCopies()
    {
        foreach (Material m in copies)
            if (m != null) Destroy(m);
        copies.Clear();
        lumineux.Clear();
    }

    void OnDestroy()
    {
        DetruireCopies();
    }
}
