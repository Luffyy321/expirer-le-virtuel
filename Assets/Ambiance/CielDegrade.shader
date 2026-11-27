// ciel en degrade doux a 3 couleurs (zenith, horizon, bas) + halo du soleil
// tres leger : quelques calculs par pixel, pas de texture, compatible VR (single pass instanced)
// les couleurs sont reglees par AmbianceDecor depuis le preset du decor
Shader "Skybox/Degrade Doux"
{
    Properties
    {
        _CouleurZenith ("Couleur zénith", Color) = (0.36, 0.47, 0.72, 1)
        _CouleurHorizon ("Couleur horizon", Color) = (1.0, 0.72, 0.55, 1)
        _CouleurBas ("Couleur sous l'horizon", Color) = (0.42, 0.36, 0.40, 1)
        _ExposantZenith ("Étalement vers le zénith", Range(0.1, 4)) = 0.55
        _ExposantBas ("Étalement vers le bas", Range(0.1, 4)) = 0.4
        _Exposition ("Exposition", Range(0, 3)) = 1

        _DirectionSoleil ("Direction du soleil (mise par script)", Vector) = (0, 0.2, 1, 0)
        _CouleurHalo ("Couleur du halo", Color) = (1.0, 0.75, 0.5, 1)
        _TailleHalo ("Finesse du halo", Range(1, 64)) = 8
        _IntensiteHalo ("Intensité du halo", Range(0, 2)) = 0.6
        _FinesseDisque ("Finesse du disque", Range(50, 5000)) = 900
        _IntensiteDisque ("Intensité du disque", Range(0, 4)) = 1.5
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
                half _FinesseDisque;
                half _IntensiteDisque;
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

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.direction);

                // degrade : horizon -> zenith au dessus, horizon -> bas en dessous
                half haut = pow(saturate(d.y), _ExposantZenith);
                half bas = pow(saturate(-d.y), _ExposantBas);
                half3 couleur = lerp(_CouleurHorizon.rgb, _CouleurZenith.rgb, haut);
                couleur = lerp(couleur, _CouleurBas.rgb, bas);

                // halo large et disque net autour du soleil
                half versSoleil = saturate(dot(d, normalize(_DirectionSoleil.xyz)));
                couleur += _CouleurHalo.rgb * (pow(versSoleil, _TailleHalo) * _IntensiteHalo
                                             + pow(versSoleil, _FinesseDisque) * _IntensiteDisque);

                couleur *= _Exposition;

                // un peu de bruit invisible pour eviter les bandes dans les degrades (ecran 8 bits)
                float bruit = frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715))));
                couleur += (bruit - 0.5) / 255.0;

                return half4(couleur, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
