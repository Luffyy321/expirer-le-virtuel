// anneau lumineux au sol (RepereRespiration)
// - _Opacite 0 = additif (il eclaire ce qu'il recouvre, jamais de bord noir) ; 1 = couvre et teinte le sol
//   (de jour, sur de l'herbe claire, un disque purement additif ne se voit presque plus)
// - ZTest Always : toujours dessine par-dessus le sol et l'herbe (sinon l'herbe le cache)
// - file 2480 : apres le sol (2000) et l'herbe en alpha clip (2450), mais AVANT les objets du cercle,
//   que CerclePierres met en 2490 : cristaux, lanternes... restent devant l'anneau
// - pas de brouillard, pas de texture d'eclairage : tres leger, compatible VR (single pass instanced)
Shader "Ambiance/Cercle Sol"
{
    Properties
    {
        _BaseMap ("Texture de l'anneau", 2D) = "white" {}
        _BaseColor ("Couleur", Color) = (0.55, 0.75, 1, 1)
        _Intensite ("Intensité", Range(0, 4)) = 1.5
        _Multiplicateur ("Multiplicateur du décor", Range(0, 8)) = 1
        _Opacite ("Opacité (0 = additif)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "AlphaTest+30" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Blend One OneMinusSrcAlpha // alpha premultiplie : additif quand l'alpha de sortie vaut 0
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "CercleSol"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Intensite;
                half _Multiplicateur;
                half _Opacite;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a;
                // de jour le multiplicateur rend le disque plus present ; l'alpha de sortie dose la part "opaque"
                half fort = saturate(a * _Multiplicateur);
                return half4(_BaseColor.rgb * a * _Intensite * _Multiplicateur, fort * _Opacite);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
