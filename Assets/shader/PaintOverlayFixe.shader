// Affiche la peinture par-dessus un mur, sur une copie transparente du mur.
// La peinture est stockee face par face (+X, -X, +Y, -Y, +Z, -Z) et lue selon l'orientation de la surface.
Shader "Custom/PaintOverlay"
{
    Properties
    {
        _TexPX ("+X", 2D) = "black" {}
        _TexNX ("-X", 2D) = "black" {}
        _TexPY ("+Y", 2D) = "black" {}
        _TexNY ("-Y", 2D) = "black" {}
        _TexPZ ("+Z", 2D) = "black" {}
        _TexNZ ("-Z", 2D) = "black" {}
        _Decalage ("Decalage devant le mur (m)", Float) = 0.003
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }

        Blend One OneMinusSrcAlpha   // la peinture est premultipliee
        ZWrite Off
        Cull Back

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _TexPX;
            sampler2D _TexNX;
            sampler2D _TexPY;
            sampler2D _TexNY;
            sampler2D _TexPZ;
            sampler2D _TexNZ;
            float4 _BoundsMin;
            float4 _BoundsSize;
            float _Decalage;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 lpos : TEXCOORD0;
                float3 lnor : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                // la copie est decalee de quelques mm devant le mur (en metres) :
                // plus de conflit de profondeur avec le mur, quel que soit l'angle de vue
                float3 normaleMonde = UnityObjectToWorldNormal(v.normal);
                float3 positionMonde = mul(unity_ObjectToWorld, v.vertex).xyz + normaleMonde * _Decalage;
                o.pos = UnityWorldToClipPos(positionMonde);

                o.lpos = v.vertex.xyz;
                o.lnor = v.normal;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // position dans la boite du mur, entre 0 et 1
                float3 p = (i.lpos - _BoundsMin.xyz) / max(_BoundsSize.xyz, 0.0001);

                float3 n = i.lnor;
                float3 a = abs(n);
                fixed4 col;

                // meme regle que dans PaintCanvas.cs : X -> (z,y), Y -> (x,z), Z -> (x,y)
                if (a.x >= a.y && a.x >= a.z)
                {
                    float4 uv = float4(p.z, p.y, 0, 0);
                    col = n.x > 0 ? tex2Dlod(_TexPX, uv) : tex2Dlod(_TexNX, uv);
                }
                else if (a.y >= a.z)
                {
                    float4 uv = float4(p.x, p.z, 0, 0);
                    col = n.y > 0 ? tex2Dlod(_TexPY, uv) : tex2Dlod(_TexNY, uv);
                }
                else
                {
                    float4 uv = float4(p.x, p.y, 0, 0);
                    col = n.z > 0 ? tex2Dlod(_TexPZ, uv) : tex2Dlod(_TexNZ, uv);
                }

                return col;
            }
            ENDCG
        }
    }
}
