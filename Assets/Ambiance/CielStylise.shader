// ciel stylise, clean et leger (pas realiste), une seule passe sans texture, compatible VR (single pass instanced) :
// - degrade doux a 3 couleurs (zenith, horizon, bas)
// - quelques nuages en aplats a deux tons (lumiere / ombre), bord net mais anti-aliase, qui derivent lentement
// - soleil ou lune (croissant reglable) avec un halo doux
// - etoiles qui scintillent un peu, et de rares etoiles filantes (foret de nuit)
// - nuit : voie lactee, nebuleuse diffuse, aurore en rubans qui ondulent (selon la variante de ciel)
// - jour : nuages nacres irises, parhelies (halo de 22 degres + faux soleils), ciel rose
// - chaque effet a son bouton dans l'onglet Effets : ils s'additionnent
// - le ciel respire : etoiles / voie lactee / aurore et un peu la lumiere du ciel montent a l'inspiration
// chaque element couteux n'est calcule que si son reglage n'est pas a 0
// tout est regle par AmbianceDecor depuis le preset du decor
Shader "Skybox/Ciel Stylise"
{
    Properties
    {
        _CouleurZenith ("Couleur zénith", Color) = (0.36, 0.47, 0.72, 1)
        _CouleurHorizon ("Couleur horizon", Color) = (1.0, 0.72, 0.55, 1)
        _CouleurBas ("Couleur sous l'horizon", Color) = (0.42, 0.36, 0.40, 1)
        _ExposantZenith ("Étalement vers le zénith", Range(0.1, 4)) = 0.55
        _ExposantBas ("Étalement vers le bas", Range(0.1, 4)) = 0.4
        _Exposition ("Exposition", Range(0, 3)) = 1

        _DirectionSoleil ("Direction de l'astre (mise par script)", Vector) = (0, 0.2, 1, 0)
        _CouleurHalo ("Couleur du halo", Color) = (1.0, 0.75, 0.5, 1)
        _TailleHalo ("Finesse du halo", Range(1, 64)) = 8
        _IntensiteHalo ("Intensité du halo", Range(0, 2)) = 0.6
        _IntensiteDisque ("Intensité de l'astre", Range(0, 4)) = 1.5
        _CouleurAstre ("Couleur de l'astre", Color) = (1, 0.95, 0.85, 1)
        _TailleAstre ("Taille de l'astre (degrés)", Range(0.5, 15)) = 4
        _Lune ("Lune (0 = soleil)", Range(0, 1)) = 0
        _Croissant ("Croissant de lune", Range(0, 1)) = 0.6

        _CouleurNuages ("Couleur des nuages", Color) = (1, 0.96, 0.92, 1)
        _CouleurOmbreNuages ("Ombre des nuages", Color) = (0.85, 0.78, 0.82, 1)
        _OpaciteNuages ("Opacité des nuages (0 = aucun)", Range(0, 1)) = 0.9
        _CouvertureNuages ("Couverture", Range(0, 1)) = 0.35
        _TailleNuages ("Échelle", Range(0.2, 4)) = 1
        _NetteteNuages ("Douceur du bord", Range(0.002, 0.3)) = 0.02
        _VentNuages ("Dérive (xy, mise par script)", Vector) = (0.004, 0.001, 0, 0)

        _DensiteEtoiles ("Densité des étoiles", Range(0, 1)) = 0
        _IntensiteEtoiles ("Éclat des étoiles", Range(0, 3)) = 1
        _Scintillement ("Scintillement", Range(0, 1)) = 0.4
        _FilanteDepart ("Étoile filante : départ (mis par script)", Vector) = (0, 1, 0, -100)
        _FilanteMouvement ("Étoile filante : trajet + durée (mis par script)", Vector) = (0, 0, 0, 0)
        _VoieLactee ("Voie lactée", Range(0, 1)) = 0
        _Aurore ("Aurore", Range(0, 1)) = 0
        _CouleurAurore1 ("Aurore : bas", Color) = (0.25, 1, 0.6, 1)
        _CouleurAurore2 ("Aurore : haut", Color) = (0.6, 0.35, 1, 1)
        _Nebuleuse ("Nébuleuse", Range(0, 1)) = 0
        _CouleurNebuleuse1 ("Nébuleuse : couleur 1", Color) = (0.3, 0.45, 1, 1)
        _CouleurNebuleuse2 ("Nébuleuse : couleur 2", Color) = (1, 0.4, 0.75, 1)
        _RespirationCiel ("Le ciel respire", Range(0, 1)) = 0.3
        _Respiration ("Enveloppe (mise par script)", Range(0, 1)) = 0
        _DirectionVue ("Cap du regard de départ (radians, mis par script)", Float) = 0
        _Nacres ("Nuages nacrés", Range(0, 1)) = 0
        _Parhelies ("Parhélies", Range(0, 1)) = 0
        _CielRose ("Ciel rosé", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CouleurZenith;
                half4 _CouleurHorizon;
                half4 _CouleurBas;
                half _ExposantZenith;
                half _ExposantBas;
                half _Exposition;
                float4 _DirectionSoleil;
                half4 _CouleurHalo;
                half _TailleHalo;
                half _IntensiteHalo;
                half _IntensiteDisque;
                half4 _CouleurAstre;
                float _TailleAstre;
                half _Lune;
                half _Croissant;
                half4 _CouleurNuages;
                half4 _CouleurOmbreNuages;
                half _OpaciteNuages;
                half _CouvertureNuages;
                float _TailleNuages;
                half _NetteteNuages;
                float4 _VentNuages;
                half _DensiteEtoiles;
                half _IntensiteEtoiles;
                half _Scintillement;
                float4 _FilanteDepart;
                float4 _FilanteMouvement;
                half _VoieLactee;
                half _Aurore;
                half4 _CouleurAurore1;
                half4 _CouleurAurore2;
                half _Nebuleuse;
                half4 _CouleurNebuleuse1;
                half4 _CouleurNebuleuse2;
                half _RespirationCiel;
                half _Respiration;
                float _DirectionVue;
                half _Nacres;
                half _Parhelies;
                half _CielRose;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.direction = v.positionOS.xyz;
                return o;
            }

            // ---------------------------------------------------------------- hasard et bruit
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float Bruit(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // deux octaves seulement : des formes simples et rondes
            float Nuage(float2 p)
            {
                return 0.65 * Bruit(p) + 0.35 * Bruit(p * 2.13 + 7.31);
            }

            float DistanceSegment(float2 p, float2 a, float2 b)
            {
                float2 ab = b - a;
                float h = saturate(dot(p - a, ab) / max(dot(ab, ab), 1e-6));
                return length(p - a - ab * h);
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.direction);
                float3 L = normalize(_DirectionSoleil.xyz);

                // ------------------------------------------------ degrade
                half haut = pow(saturate(d.y), _ExposantZenith);
                half bas = pow(saturate(-d.y), _ExposantBas);
                half3 couleur = lerp(_CouleurHorizon.rgb, _CouleurZenith.rgb, haut);
                couleur = lerp(couleur, _CouleurBas.rgb, bas);

                // ------------------------------------------------ halo
                half versAstre = saturate(dot(d, L));
                couleur += _CouleurHalo.rgb * pow(versAstre, _TailleHalo) * _IntensiteHalo;

                half auDessus = smoothstep(0.0, 0.25, d.y);
                half souffle = 1.0 + _RespirationCiel * _Respiration; // le ciel de nuit respire (+30 %)
                float sv = sin(_DirectionVue), cv = cos(_DirectionVue);
                float2 dl = float2(d.x * cv - d.z * sv, d.x * sv + d.z * cv); // x = droite, y = devant (regard de depart)

                // ------------------------------------------------ voie lactee : une bande pale et irreguliere en travers du ciel
                half bande = 0.0;
                if (_VoieLactee > 0.001)
                {
                    float3 normale = normalize(float3(0.45, 0.35, 0.82));
                    float b = dot(d, normale);
                    bande = exp(-b * b / 0.03) * _VoieLactee;
                    float2 uvV = d.xz / (abs(d.y) + 1.2) * 4.0;
                    half texture_ = 0.35 + 0.65 * Nuage(uvV + 3.7) * Nuage(uvV * 2.3 + 1.1) * 1.6;
                    couleur += half3(0.70, 0.76, 1.0) * bande * texture_ * 0.16 * souffle * auDessus;
                }

                // ------------------------------------------------ nebuleuse : grandes taches de couleur tres diffuses
                if (_Nebuleuse > 0.001)
                {
                    float2 uvN = d.xz / (abs(d.y) + 0.6) * 1.3 + 3.1;
                    half n1 = smoothstep(0.45, 0.85, Nuage(uvN));
                    half n2 = Nuage(uvN * 1.7 + 5.3);
                    half3 teinteN = lerp(_CouleurNebuleuse1.rgb, _CouleurNebuleuse2.rgb, n2);
                    couleur += teinteN * n1 * n1 * _Nebuleuse * 0.3 * souffle * auDessus;
                }

                // ------------------------------------------------ aurore : deux rubans au nord, traînees verticales, bord qui ondule lentement
                if (_Aurore > 0.001)
                {
                    float az = atan2(dl.x, dl.y);                          // 0 = devant le joueur
                    half face = 0.25 + 0.75 * smoothstep(-0.5, 0.35, dl.y); // surtout devant et sur les cotes
                    float2 cercle = float2(cos(az), sin(az));
                    [unroll] for (int k = 0; k < 2; k++)
                    {
                        float centre = 0.30 + 0.07 * k + 0.05 * sin(az * 2.0 + _Time.y * 0.05 + k * 1.7)
                                     + 0.025 * sin(az * 5.0 - _Time.y * 0.035 + k);
                        float local = d.y - centre;
                        // bord bas net, puis s'efface en montant
                        half profil = smoothstep(-0.025, 0.01, local) * exp(-max(local, 0.0) / (0.10 + 0.04 * k));
                        half rideaux = 0.45 + 0.55 * Bruit(cercle * 2.6 * (1.0 + k) + float2(k * 7.0, _Time.y * 0.04));
                        half3 teinteA = lerp(_CouleurAurore1.rgb, _CouleurAurore2.rgb, saturate(local / 0.18));
                        couleur += teinteA * profil * rideaux * face * _Aurore * (0.55 - 0.15 * k) * souffle;
                    }
                }

                // ------------------------------------------------ etoiles (cellules 3D : aucune couture)
                if (_DensiteEtoiles > 0.001 && d.y > 0.0)
                {
                    float3 p = d * 90.0;
                    float3 cellule = floor(p);
                    float3 h = Hash33(cellule);
                    float3 f = frac(p) - 0.5 - (Hash33(cellule + 11.7) - 0.5) * 0.6;
                    half present = step(1.0 - _DensiteEtoiles * 0.35 * (1.0 + bande * 1.5), h.x); // plus d'etoiles dans la voie lactee
                    half eclat = smoothstep(0.14, 0.0, length(f));
                    half scintille = 1.0 - _Scintillement * 0.5 * (1.0 + sin(_Time.y * (1.5 + h.y * 3.0) + h.z * 60.0));
                    couleur += present * eclat * scintille * (0.4 + 0.6 * h.y) * _IntensiteEtoiles * auDessus * souffle;
                }

                // ------------------------------------------------ etoile filante
                // decidee par AmbianceDecor (devant le joueur, entre 25 et 50 degres de hauteur) :
                // _FilanteDepart = direction de depart (xyz) + instant de depart (w, meme horloge que _Time.y)
                // _FilanteMouvement = trajet sur le ciel pendant sa vie (xyz) + duree (w) ; w = 0 : aucune
                if (_FilanteMouvement.w > 0.0)
                {
                    float avance = (_Time.y - _FilanteDepart.w) / _FilanteMouvement.w;
                    if (avance > 0.0 && avance < 1.0)
                    {
                        float3 tete = normalize(_FilanteDepart.xyz + _FilanteMouvement.xyz * avance);
                        float3 queue = normalize(_FilanteDepart.xyz + _FilanteMouvement.xyz * max(avance - 0.3, 0.0));
                        float3 ab = tete - queue;
                        float le_long = saturate(dot(d - queue, ab) / max(dot(ab, ab), 1e-6)); // 0 = queue, 1 = tete
                        float dist = length(d - queue - ab * le_long);
                        float largeur = 0.0045 * (0.4 + 0.6 * le_long); // plus fine vers la queue
                        half eclat = smoothstep(largeur, 0.0, dist) * le_long * le_long * sin(avance * 3.1416);
                        couleur += eclat * 2.0;
                    }
                }

                // ------------------------------------------------ ciel rose : large bande rose puis violette au-dessus de l'horizon,
                // centree sur le regard de depart (et pas a l'oppose du soleil, qui est lui aussi devant le joueur)
                if (_CielRose > 0.001 && d.y > -0.05)
                {
                    half face = pow(saturate(dl.y * 0.5 + 0.5), 1.2);                          // tres large, maximale devant
                    half bandeV = smoothstep(0.0, 0.06, d.y) * (1.0 - smoothstep(0.30, 0.62, d.y)); // jusqu'a ~35 degres
                    half3 teinteV = lerp(half3(1.0, 0.45, 0.62), half3(0.62, 0.36, 0.90), saturate(d.y / 0.45));
                    half ombre = (1.0 - smoothstep(0.0, 0.06, d.y)) * smoothstep(-0.05, 0.0, d.y); // l'ombre de la Terre, bleutee
                    couleur = lerp(couleur, teinteV, bandeV * face * 0.85 * _CielRose);
                    couleur = lerp(couleur, half3(0.38, 0.42, 0.68), ombre * face * 0.5 * _CielRose);
                }

                // ------------------------------------------------ nuages nacres : voiles fins irises qui ondulent, devant le joueur
                if (_Nacres > 0.001 && d.y > 0.03)
                {
                    float az = atan2(dl.x, dl.y);
                    half face = smoothstep(-0.2, 0.5, dl.y);
                    float2 uvN = float2(az * 3.0, d.y * 9.0);
                    uvN.y += 0.35 * sin(uvN.x * 0.9 + _Time.y * 0.04);      // ondulation tres lente
                    half voile = smoothstep(0.52, 0.78, Nuage(uvN * float2(1.0, 2.2) + float2(_Time.y * 0.005, 0.0)));
                    half hauteurN = smoothstep(0.04, 0.12, d.y) * (1.0 - smoothstep(0.30, 0.48, d.y));
                    float teinte = frac(Nuage(uvN * 0.7 + 3.0) * 2.0 + az * 0.3 + _Time.y * 0.004);
                    half3 irise = 0.5 + 0.5 * cos(6.2832 * (teinte + float3(0.0, 0.33, 0.67))); // rose, vert, violet
                    irise = lerp(half3(1, 1, 1), irise, 0.55);                                   // pastel
                    couleur = lerp(couleur, irise * 1.05, voile * hauteurN * face * 0.45 * _Nacres);
                }

                // ------------------------------------------------ parhelies : halo fin de 22 degres + deux faux soleils
                if (_Parhelies > 0.001)
                {
                    float c22 = dot(d, L);
                    half anneau = exp(-pow((c22 - 0.9272) / 0.0055, 2.0)); // 22 degres, fin
                    // faux soleils : a la hauteur du soleil, ~22 degres de chaque cote (un peu plus si le soleil monte)
                    float ecart = radians(22.0) / max(cos(asin(saturate(L.y))), 0.5);
                    float cs = cos(ecart), ss = sin(ecart);
                    float3 g = normalize(float3(L.x * cs - L.z * ss, L.y, L.x * ss + L.z * cs));
                    float3 dr = normalize(float3(L.x * cs + L.z * ss, L.y, -L.x * ss + L.z * cs));
                    half faux = exp(-(1.0 - dot(d, g)) / 0.00018) + exp(-(1.0 - dot(d, dr)) / 0.00018);
                    half3 teinteP = lerp(half3(1.0, 0.72, 0.62), half3(1, 1, 1), 0.5); // bord interieur un peu rose
                    couleur += teinteP * (anneau * 0.18 + faux * 0.9) * _Parhelies * step(0.0, c22);
                }

                // ------------------------------------------------ soleil ou lune : disque net, croissant pour la lune
                if (versAstre > 0.9)
                {
                    float rayon = radians(_TailleAstre) * 0.5;
                    float3 droite = normalize(cross(L, abs(L.y) > 0.99 ? float3(1, 0, 0) : float3(0, 1, 0)));
                    float3 dessus = cross(droite, L);
                    float2 q = float2(dot(d, droite), dot(d, dessus)) / rayon;
                    float aa = 0.05; // bord net, juste assez doux pour ne pas crenele
                    half disque = 1.0 - smoothstep(1.0 - aa, 1.0 + aa, length(q));
                    // ombre de la lune : un disque decale (croissant 0 = pleine lune, 1 = fin croissant)
                    float decale = lerp(2.2, 0.35, _Croissant);
                    half ombre = 1.0 - smoothstep(1.0 - aa, 1.0 + aa, length(q - float2(decale, 0.15)));
                    disque *= 1.0 - ombre * _Lune;
                    disque *= saturate(_IntensiteDisque * 4.0); // intensite 0 = pas d'astre (et pas de disque noir)
                    couleur = lerp(couleur, _CouleurAstre.rgb * _IntensiteDisque, disque * step(0.0, dot(d, L)));
                }

                // ------------------------------------------------ nuages en aplats (au-dessus de l'horizon)
                // (branche sur un reglage du materiau seulement : fwidth reste fiable)
                if (_OpaciteNuages > 0.001)
                {
                    float2 uv = d.xz / max(d.y + 0.12, 0.05) * (0.9 / _TailleNuages) + _VentNuages.xy * _Time.y;
                    float c = Nuage(uv);
                    float seuil = 1.0 - _CouvertureNuages;
                    float aa = max(fwidth(c), _NetteteNuages);
                    half masque = smoothstep(seuil - aa, seuil + aa, c) * smoothstep(0.02, 0.18, d.y); // s'effacent vers l'horizon
                    if (masque > 0.0)
                    {
                        // cote tourne vers l'astre plus clair : la densite baisse quand on va vers lui
                        float c2 = Nuage(uv + normalize(L.xz + 1e-4) * 0.09);
                        half lumiere = smoothstep(-aa, aa, c - c2 + 0.01);
                        half3 teinte = lerp(_CouleurOmbreNuages.rgb, _CouleurNuages.rgb, lumiere);
                        teinte += _CouleurHalo.rgb * pow(versAstre, _TailleHalo * 0.5) * 0.25 * _IntensiteHalo; // bord eclaire pres de l'astre
                        couleur = lerp(couleur, teinte, masque * _OpaciteNuages);
                    }
                }

                couleur *= _Exposition * (1.0 + 0.25 * _RespirationCiel * _Respiration); // lumiere du ciel ~ +8 % a l'inspiration

                // un peu de bruit invisible pour eviter les bandes dans les degrades (ecran 8 bits)
                float tramage = frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715))));
                couleur += (tramage - 0.5) / 255.0;

                return half4(couleur, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
