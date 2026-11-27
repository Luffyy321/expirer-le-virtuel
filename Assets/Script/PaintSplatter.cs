using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// A mettre sur le MEME GameObject que le Particle System du spray.
// - sur un mur equipe d'un PaintCanvas : on peint dans la texture du mur (bords nets, pochoirs)
// - sur n'importe quelle autre surface : on pose des sprites de peinture comme avant
[RequireComponent(typeof(ParticleSystem))]
public class PaintSplatter : MonoBehaviour
{
    [Header("Shaders (glisser les 2 fichiers .shader)")]
    public Shader shaderDab;                     // PaintDab
    public Shader shaderAffichage;               // PaintOverlay

    [Header("Prefab et sprites")]
    public GameObject splatPrefab;               // prefab avec un SpriteRenderer (sans collider !)
    public Sprite[] spritesTaches;               // plusieurs formes de taches, tirees au hasard
    public Sprite spriteCoulure;                 // optionnel (surfaces sans PaintCanvas) : pivot en HAUT

    [Header("Couleur")]
    public Color couleur = Color.blue;           // mise a jour par PaintSpray
    [Range(0f, 0.3f)] public float variationCouleur = 0f;
    public Vector2 alphaMinMax = new Vector2(1f, 1f);

    [Header("Taches")]
    public Vector2 tailleMinMax = new Vector2(0.05f, 0.25f);
    [Range(0f, 1f)] public float probabiliteSplat = 0.3f;
    public float decalage = 0.01f;

    // 0 = aucune limite (surfaces sans PaintCanvas uniquement)
    public int limiteSplats = 0;

    [Header("Gouttelettes autour des grosses taches")]
    public int gouttesMax = 3;
    [Range(0f, 1f)] public float probabiliteGouttes = 0.5f;

    [Header("Coulures (surfaces sans PaintCanvas)")]
    [Range(0f, 1f)] public float probabiliteCoulure = 0.15f;
    public Vector2 longueurCoulure = new Vector2(0.1f, 0.4f);
    public float dureeCoulure = 2f;

    [Header("Angles et murs voisins")]
    public bool prolongerSurLesAngles = true;
    [Range(4, 16)] public int nombreRayonsAngles = 8;   // plus c'est haut, plus c'est precis (et plus ca coute)

    ParticleSystem ps;
    List<ParticleCollisionEvent> evenements = new List<ParticleCollisionEvent>();
    Queue<GameObject> splats = new Queue<GameObject>();
    int ordreActuel = 0;
    Sprite spriteParDefaut;

    void Awake()
    {
        ps = GetComponent<ParticleSystem>();

        if (splatPrefab != null)
        {
            SpriteRenderer sr = splatPrefab.GetComponent<SpriteRenderer>();
            if (sr != null) spriteParDefaut = sr.sprite;
        }
    }

    void OnParticleCollision(GameObject other)
    {
        int n = ps.GetCollisionEvents(other, evenements);
        PaintCanvas canvas = other.GetComponentInParent<PaintCanvas>();

        for (int i = 0; i < n; i++)
        {
            if (Random.value > probabiliteSplat) continue;

            if (canvas != null)
                PeindreSurCanvas(canvas, evenements[i].intersection, evenements[i].normal);
            else
                CreerTache(evenements[i].intersection, evenements[i].normal);
        }
    }

    // ---------- Peinture dans la texture du mur ----------

    void PeindreSurCanvas(PaintCanvas canvas, Vector3 point, Vector3 normale)
    {
        if (!canvas.pret) canvas.Initialiser(shaderDab, shaderAffichage);
        if (!canvas.pret) return;

        // t*t : beaucoup de petites taches, quelques grosses
        float t = Random.value;
        float taille = Mathf.Lerp(tailleMinMax.x, tailleMinMax.y, t * t);

        Sprite sprite = ChoisirSpriteOuDefaut();
        if (sprite == null) return;

        float tailleMetres = sprite.bounds.size.x * taille;
        Color c = CouleurVariee();
        canvas.Peindre(point, normale, tailleMetres, sprite.texture, c);

        // la tache deborde sur les murs voisins (angles, retours de fenetres...)
        if (prolongerSurLesAngles)
            ProlongerSurLesAngles(point, normale, tailleMetres, sprite.texture, c);

        // petites gouttes autour des grosses taches
        if (t > 0.5f && Random.value < probabiliteGouttes)
        {
            Vector3 droite = Vector3.Cross(normale, Vector3.up);
            if (droite.sqrMagnitude < 0.01f) droite = Vector3.Cross(normale, Vector3.right);
            droite.Normalize();
            Vector3 haut = Vector3.Cross(normale, droite);

            int nb = Random.Range(1, gouttesMax + 1);
            for (int i = 0; i < nb; i++)
            {
                Vector2 dec = Random.insideUnitCircle.normalized * Random.Range(0.6f, 1.4f) * tailleMetres * 0.5f;
                Vector3 p = point + droite * dec.x + haut * dec.y;

                Sprite spriteGoutte = ChoisirSpriteOuDefaut();
                if (spriteGoutte == null) continue;

                canvas.Peindre(p, normale, spriteGoutte.bounds.size.x * taille * Random.Range(0.1f, 0.3f),
                               spriteGoutte.texture, CouleurVariee());
            }
        }
    }

    // Quand une tache est proche d'un angle, on lance des rayons autour d'elle.
    // Si un rayon touche un autre mur (ou une autre face), on y pose une tache complementaire
    // de la taille de ce qui "depasse" : la peinture semble continuer autour de l'angle.
    void ProlongerSurLesAngles(Vector3 point, Vector3 normale, float tailleMetres, Texture texture, Color c)
    {
        float rayon = tailleMetres * 0.5f;

        Vector3 tangente = Vector3.Cross(normale, Vector3.up);
        if (tangente.sqrMagnitude < 0.01f) tangente = Vector3.Cross(normale, Vector3.right);
        tangente.Normalize();

        Vector3 origine = point + normale * 0.02f;
        int nb = Mathf.Max(4, nombreRayonsAngles);

        for (int i = 0; i < nb; i++)
        {
            Vector3 dir = Quaternion.AngleAxis(i * 360f / nb, normale) * tangente;

            if (!Physics.Raycast(origine, dir, out RaycastHit hit, rayon, ~0, QueryTriggerInteraction.Ignore))
                continue;

            PaintCanvas autre = hit.collider.GetComponentInParent<PaintCanvas>();
            if (autre == null) continue;

            if (!autre.pret) autre.Initialiser(shaderDab, shaderAffichage);
            if (!autre.pret) continue;

            // taille de la partie qui depasse l'angle
            float depasse = rayon - hit.distance;
            float tailleSecondaire = depasse * 2.4f;
            if (tailleSecondaire < 0.02f) continue;

            autre.Peindre(hit.point, hit.normal, tailleSecondaire, texture, c);
        }
    }

    Sprite ChoisirSpriteOuDefaut()
    {
        Sprite sp = ChoisirSprite();
        return sp != null ? sp : spriteParDefaut;
    }

    // ---------- Sprites sur les autres surfaces ----------

    int ProchainOrdre()
    {
        ordreActuel = Mathf.Min(ordreActuel + 1, 32000);
        return ordreActuel;
    }

    void CreerTache(Vector3 position, Vector3 normale)
    {
        float t = Random.value;
        float taille = Mathf.Lerp(tailleMinMax.x, tailleMinMax.y, t * t);

        PoserSprite(position, normale, taille, ChoisirSprite());

        if (t > 0.5f && Random.value < probabiliteGouttes)
        {
            Vector3 droite = Vector3.Cross(normale, Vector3.up);
            if (droite.sqrMagnitude < 0.01f) droite = Vector3.Cross(normale, Vector3.right);
            droite.Normalize();
            Vector3 haut = Vector3.Cross(normale, droite);

            int nb = Random.Range(1, gouttesMax + 1);
            for (int i = 0; i < nb; i++)
            {
                Vector2 dec = Random.insideUnitCircle.normalized * Random.Range(0.6f, 1.4f) * taille;
                Vector3 p = position + droite * dec.x + haut * dec.y;
                PoserSprite(p, normale, taille * Random.Range(0.1f, 0.3f), ChoisirSprite());
            }
        }

        bool murVertical = Mathf.Abs(normale.y) < 0.3f;
        if (spriteCoulure != null && murVertical && t > 0.4f && Random.value < probabiliteCoulure)
            StartCoroutine(Couler(position, normale, taille));
    }

    Sprite ChoisirSprite()
    {
        if (spritesTaches == null || spritesTaches.Length == 0) return null;
        return spritesTaches[Random.Range(0, spritesTaches.Length)];
    }

    GameObject PoserSprite(Vector3 position, Vector3 normale, float taille, Sprite sprite)
    {
        Quaternion rot = Quaternion.LookRotation(-normale) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        GameObject s = Instantiate(splatPrefab, position + normale * decalage, rot);
        s.transform.localScale = Vector3.one * taille;

        SpriteRenderer sr = s.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            if (sprite != null) sr.sprite = sprite;
            sr.flipX = Random.value > 0.5f;
            sr.color = CouleurVariee();
            sr.sortingOrder = ProchainOrdre();
        }

        Enregistrer(s);
        return s;
    }

    Color CouleurVariee()
    {
        Color c = couleur;

        if (variationCouleur > 0f)
        {
            Color.RGBToHSV(couleur, out float h, out float sat, out float val);
            val = Mathf.Clamp01(val + Random.Range(-variationCouleur, variationCouleur));
            c = Color.HSVToRGB(h, sat, val);
        }

        c.a = Random.Range(alphaMinMax.x, alphaMinMax.y);
        return c;
    }

    IEnumerator Couler(Vector3 position, Vector3 normale, float taille)
    {
        Quaternion rot = Quaternion.LookRotation(-normale, Vector3.up);
        GameObject s = Instantiate(splatPrefab, position + normale * decalage, rot);

        SpriteRenderer sr = s.GetComponent<SpriteRenderer>();
        sr.sprite = spriteCoulure;
        sr.color = CouleurVariee();
        sr.sortingOrder = ProchainOrdre();
        Enregistrer(s);

        float largeur = taille * 0.4f;
        float longueurFinale = Random.Range(longueurCoulure.x, longueurCoulure.y);

        float temps = 0f;
        while (temps < dureeCoulure)
        {
            if (s == null) yield break;

            temps += Time.deltaTime;
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(temps / dureeCoulure), 2f);
            s.transform.localScale = new Vector3(largeur, longueurFinale * k, 1f);
            yield return null;
        }
    }

    void Enregistrer(GameObject s)
    {
        if (limiteSplats <= 0) return;

        splats.Enqueue(s);
        if (splats.Count > limiteSplats)
            Destroy(splats.Dequeue());
    }
}