// Dessine UNE tache de peinture dans la texture d'un mur,
// en masquant les pixels caches par un pochoir.
Shader "Custom/PaintDab"
{
    Properties
    {
        _MainTex ("Tache", 2D) = "white" {}
        _Color ("Couleur", Color) = (1,1,1,1)
        _StencilTex ("Pochoir", 2D) = "black" {}
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcAlpha   // peinture "premultipliee" : la derniere tache recouvre les anciennes

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _StencilTex;
            fixed4 _Color;
            float _Angle;
            float4x4 _CanvasL2W;     // calque (mur) : local -> monde
            float4x4 _StencilW2L;    // pochoir : monde -> local
            float4 _StencilPos;
            float4 _StencilFwd;
            float _StencilActif;
            float _StencilDist;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;   // position dans la tache (0..1)
                float2 cuv    : TEXCOORD1;   // position dans le calque du mur (0..1)
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
                float2 cuv : TEXCOORD1;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.cuv = v.cuv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // rotation de la tache autour de son centre
                float2 p = (i.uv - 0.5) * 1.41421356;
                float s = sin(_Angle);
                float c = cos(_Angle);
                float2 q = float2(c * p.x - s * p.y, s * p.x + c * p.y) + 0.5;

                float dedans = (q.x >= 0 && q.x <= 1 && q.y >= 0 && q.y <= 1) ? 1 : 0;
                fixed4 tex = tex2D(_MainTex, saturate(q));
                float a = tex.a * _Color.a * dedans;

                // pochoir
                if (_StencilActif > 0.5)
                {
                    // position de ce pixel dans le monde
                    float3 monde = mul(_CanvasL2W, float4(i.cuv.x - 0.5, i.cuv.y - 0.5, 0, 1)).xyz;

                    // le pixel doit etre derriere la plaque, pas trop loin
                    float d = dot(monde - _StencilPos.xyz, _StencilFwd.xyz);

                    // position du pixel sur la plaque (projection droite)
                    float3 sl = mul(_StencilW2L, float4(monde, 1)).xyz;
                    float2 suv = sl.xy + 0.5;

                    float4 plaque = tex2Dlod(_StencilTex, float4(suv, 0, 0));

                    float zone = (d > -0.01 && d < _StencilDist
                                  && suv.x >= 0 && suv.x <= 1
                                  && suv.y >= 0 && suv.y <= 1) ? 1 : 0;

                    // plaque opaque = peinture bloquee, trou transparent = peinture passe
                    a *= 1 - plaque.a * zone;
                }

                return fixed4(_Color.rgb * a, a);
            }
            ENDCG
        }
    }
}
