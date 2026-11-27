using System.Collections.Generic;
using UnityEngine;

// A mettre directement sur un MUR (un objet avec un MeshFilter et un collider).
// La peinture est memorisee dans une texture par face (+X, -X, +Y, -Y, +Z, -Z) du mur,
// et affichee par un objet enfant transparent cree automatiquement au premier coup de spray.
[DisallowMultipleComponent]
public class PaintCanvas : MonoBehaviour
{
    public float texelsParMetre = 200f;   // finesse de la peinture (200 = 5 mm par pixel)
    public int resolutionMax = 2048;      // taille maximum de la texture d'une face
    public bool inverserY = false;        // a cocher si la peinture apparait retournee de haut en bas

    // affiche dans la console pourquoi un pochoir bloque ou non la peinture (1 message par seconde)
    public bool debugPochoir = false;

    public bool pret { get; private set; }

    struct Dab
    {
        public Vector2 uv;
        public Vector2 tailleUV;
        public float angle;
        public Texture tex;
        public Color couleur;
        public Vector3 origine;
        public Vector3 axeU;
        public Vector3 axeV;
        public bool stencilActif;
        public Texture stencilTex;
        public Matrix4x4 stencilW2L;
        public Vector3 stencilPos;
        public Vector3 stencilFwd;
        public float stencilDist;
    }

    static readonly string[] nomsTex = { "_TexPX", "_TexNX", "_TexPY", "_TexNY", "_TexPZ", "_TexNZ" };

    RenderTexture[] rts = new RenderTexture[6];
    List<Dab>[] dabs = new List<Dab>[6];

    Material matDab;
    Material matAffichage;
    Texture2D vide;
    Bounds bornes;
    float dernierLog = -10f;

    void Awake()
    {
        for (int i = 0; i < 6; i++)
            dabs[i] = new List<Dab>();
    }

    // appele automatiquement par PaintSplatter la premiere fois qu'on peint sur ce mur
    public void Initialiser(Shader shaderDab, Shader shaderAffichage)
    {
        if (pret || shaderDab == null || shaderAffichage == null) return;

        MeshFilter mf = GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null)
        {
            Debug.LogError("PaintCanvas : '" + name + "' n'a pas de MeshFilter, impossible de peindre dessus.");
            return;
        }

        bornes = mf.sharedMesh.bounds;

        vide = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        vide.SetPixel(0, 0, Color.clear);
        vide.Apply();

        matDab = new Material(shaderDab);

        matAffichage = new Material(shaderAffichage);
        foreach (string nom in nomsTex)
            matAffichage.SetTexture(nom, vide);
        matAffichage.SetVector("_BoundsMin", bornes.min);
        matAffichage.SetVector("_BoundsSize", bornes.size);

        // copie transparente du mur, qui affiche la peinture
        GameObject o = new GameObject("PaintOverlay");
        o.transform.SetParent(transform, false);
        o.layer = gameObject.layer;

        MeshFilter omf = o.AddComponent<MeshFilter>();
        omf.sharedMesh = mf.sharedMesh;

        MeshRenderer omr = o.AddComponent<MeshRenderer>();
        Material[] mats = new Material[mf.sharedMesh.subMeshCount];
        for (int i = 0; i < mats.Length; i++) mats[i] = matAffichage;
        omr.sharedMaterials = mats;
        omr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        omr.receiveShadows = false;

        pret = true;
    }

    // pointMonde / normaleMonde : ou la particule a touche le mur, tailleMetres : largeur de la tache
    public void Peindre(Vector3 pointMonde, Vector3 normaleMonde, float tailleMetres, Texture texture, Color couleur)
    {
        if (!pret || texture == null) return;

        Vector3 p = transform.InverseTransformPoint(pointMonde);
        Vector3 n = transform.InverseTransformDirection(normaleMonde);

        int face, iu, iv;
        Vector2 uv;
        Vector3 origine, axeU, axeV;
        Projeter(p, n, out face, out uv, out origine, out axeU, out axeV, out iu, out iv);

        Vector3 taille = bornes.size;
        Vector3 echelle = transform.lossyScale;

        float largeurM = Mathf.Max(0.001f, taille[iu] * Mathf.Abs(echelle[iu]));
        float hauteurM = Mathf.Max(0.001f, taille[iv] * Mathf.Abs(echelle[iv]));

        CreerTextureFace(face, largeurM, hauteurM);

        Dab d = new Dab();
        d.uv = uv;
        d.tailleUV = new Vector2(tailleMetres / largeurM, tailleMetres / hauteurM);
        d.angle = Random.Range(0f, Mathf.PI * 2f);
        d.tex = texture;
        d.couleur = couleur;
        d.origine = origine;
        d.axeU = axeU;
        d.axeV = axeV;

        bool log = debugPochoir && Time.time - dernierLog > 1f;
        if (log) dernierLog = Time.time;

        if (log && PaintStencil.actifs.Count == 0)
            Debug.Log("PaintCanvas : aucun PaintStencil actif dans la scene");

        // y a-t-il un pochoir entre nous et le mur a cet endroit ?
        foreach (PaintStencil st in PaintStencil.actifs)
        {
            Transform t = st.transform;

            float dist = Vector3.Dot(pointMonde - t.position, t.forward);
            Vector3 sl = t.InverseTransformPoint(pointMonde);
            float marge = tailleMetres / Mathf.Max(0.01f, Mathf.Abs(t.lossyScale.x));

            bool distanceOk = dist >= -0.01f && dist <= st.distanceMax;
            bool dansPlaque = Mathf.Abs(sl.x) <= 0.5f + marge && Mathf.Abs(sl.y) <= 0.5f + marge;

            if (log)
            {
                Debug.Log("Pochoir '" + st.name + "' : distance au mur = " + dist.ToString("F3")
                    + " m (doit etre entre 0 et " + st.distanceMax + ")"
                    + " | position sur la plaque = (" + sl.x.ToString("F2") + ", " + sl.y.ToString("F2")
                    + ") (doit etre entre -0.5 et 0.5)"
                    + " | masque = " + (st.masque != null ? st.masque.name : "AUCUN"));
            }

            if (!distanceOk || !dansPlaque) continue;
            if (st.masque == null) continue;

            d.stencilActif = true;
            d.stencilTex = st.masque;
            d.stencilW2L = t.worldToLocalMatrix;
            d.stencilPos = t.position;
            d.stencilFwd = t.forward;
            d.stencilDist = st.distanceMax;
            break;
        }

        dabs[face].Add(d);
    }

    // choisit la face (selon la normale) et calcule la position de la tache dans la texture de cette face
    // regle : X -> (u=z, v=y)   Y -> (u=x, v=z)   Z -> (u=x, v=y)   (la meme est dans PaintOverlay.shader)
    void Projeter(Vector3 p, Vector3 n, out int face, out Vector2 uv,
                  out Vector3 origine, out Vector3 axeU, out Vector3 axeV, out int iu, out int iv)
    {
        Vector3 min = bornes.min;
        Vector3 s = bornes.size;
        s.x = Mathf.Max(s.x, 0.0001f);
        s.y = Mathf.Max(s.y, 0.0001f);
        s.z = Mathf.Max(s.z, 0.0001f);

        Vector3 a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));

        if (a.x >= a.y && a.x >= a.z)
        {
            face = n.x > 0 ? 0 : 1;
            iu = 2; iv = 1;
            uv = new Vector2((p.z - min.z) / s.z, (p.y - min.y) / s.y);
            origine = new Vector3(p.x, min.y, min.z);
            axeU = new Vector3(0, 0, s.z);
            axeV = new Vector3(0, s.y, 0);
        }
        else if (a.y >= a.z)
        {
            face = n.y > 0 ? 2 : 3;
            iu = 0; iv = 2;
            uv = new Vector2((p.x - min.x) / s.x, (p.z - min.z) / s.z);
            origine = new Vector3(min.x, p.y, min.z);
            axeU = new Vector3(s.x, 0, 0);
            axeV = new Vector3(0, 0, s.z);
        }
        else
        {
            face = n.z > 0 ? 4 : 5;
            iu = 0; iv = 1;
            uv = new Vector2((p.x - min.x) / s.x, (p.y - min.y) / s.y);
            origine = new Vector3(min.x, min.y, p.z);
            axeU = new Vector3(s.x, 0, 0);
            axeV = new Vector3(0, s.y, 0);
        }
    }

    // la texture d'une face n'est creee que si on peint dessus
    void CreerTextureFace(int face, float largeurM, float hauteurM)
    {
        if (rts[face] != null) return;

        int w = Mathf.Clamp(Mathf.RoundToInt(largeurM * texelsParMetre), 64, resolutionMax);
        int h = Mathf.Clamp(Mathf.RoundToInt(hauteurM * texelsParMetre), 64, resolutionMax);

        RenderTexture rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        rt.wrapMode = TextureWrapMode.Clamp;
        rt.filterMode = FilterMode.Bilinear;
        rt.Create();

        RenderTexture precedent = RenderTexture.active;
        RenderTexture.active = rt;
        GL.Clear(false, true, Color.clear);
        RenderTexture.active = precedent;

        rts[face] = rt;
        matAffichage.SetTexture(nomsTex[face], rt);
    }

    // toutes les taches de la frame sont dessinees d'un coup
    void LateUpdate()
    {
        if (!pret) return;

        for (int face = 0; face < 6; face++)
        {
            if (dabs[face].Count == 0 || rts[face] == null) continue;

            RenderTexture precedent = RenderTexture.active;
            Graphics.SetRenderTarget(rts[face]);
            GL.PushMatrix();
            GL.LoadOrtho();

            for (int i = 0; i < dabs[face].Count; i++)
                Dessiner(dabs[face][i]);

            GL.PopMatrix();
            RenderTexture.active = precedent;

            dabs[face].Clear();
        }
    }

    void Dessiner(Dab d)
    {
        matDab.SetTexture("_MainTex", d.tex);
        matDab.SetColor("_Color", d.couleur);
        matDab.SetFloat("_Angle", d.angle);
        matDab.SetMatrix("_CanvasL2W", transform.localToWorldMatrix);
        matDab.SetVector("_FaceOrigin", d.origine);
        matDab.SetVector("_FaceU", d.axeU);
        matDab.SetVector("_FaceV", d.axeV);
        matDab.SetFloat("_StencilActif", d.stencilActif ? 1f : 0f);

        if (d.stencilActif)
        {
            matDab.SetTexture("_StencilTex", d.stencilTex);
            matDab.SetMatrix("_StencilW2L", d.stencilW2L);
            matDab.SetVector("_StencilPos", d.stencilPos);
            matDab.SetVector("_StencilFwd", d.stencilFwd);
            matDab.SetFloat("_StencilDist", d.stencilDist);
        }

        matDab.SetPass(0);

        // le carre est agrandi pour contenir la tache meme tournee
        Vector2 demi = d.tailleUV * 1.41421356f * 0.5f;

        GL.Begin(GL.QUADS);
        Coin(d.uv, demi, -1, -1);
        Coin(d.uv, demi, 1, -1);
        Coin(d.uv, demi, 1, 1);
        Coin(d.uv, demi, -1, 1);
        GL.End();
    }

    void Coin(Vector2 centre, Vector2 demi, int sx, int sy)
    {
        Vector2 p = new Vector2(centre.x + sx * demi.x, centre.y + sy * demi.y);

        GL.MultiTexCoord2(0, (sx + 1) * 0.5f, (sy + 1) * 0.5f); // position dans la tache
        GL.MultiTexCoord2(1, p.x, p.y);                          // position dans la texture du mur
        GL.Vertex3(p.x, inverserY ? 1f - p.y : p.y, 0f);
    }

    void OnDestroy()
    {
        for (int i = 0; i < 6; i++)
            if (rts[i] != null) rts[i].Release();
    }
}