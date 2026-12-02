Shader "Aurora/Station Metal"
{
    Properties
    {
        _Color ("Paint", Color) = (.35,.39,.42,1)
        _MainTex ("Metal", 2D) = "white" {}
        _WorldScale ("Tiles per meter", Float) = 2
        _TextureMix ("Wear", Range(0,1)) = .65
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Color;
            float _WorldScale, _TextureMix;

            struct Vertex
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Fragment
            {
                float4 position : SV_POSITION;
                float3 worldPosition : TEXCOORD0;
                float3 normal : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Fragment vert(Vertex input)
            {
                Fragment o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(Fragment, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position = UnityObjectToClipPos(input.position);
                o.worldPosition = mul(unity_ObjectToWorld, input.position).xyz;
                o.normal = UnityObjectToWorldNormal(input.normal);
                return o;
            }

            fixed4 frag(Fragment input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 p = input.worldPosition;
                float3 n = normalize(input.normal);
                float3 weights = pow(abs(n), 4);
                weights /= max(.001, weights.x + weights.y + weights.z);
                float3 uv = p * _WorldScale;
                float3 metal = tex2D(_MainTex, uv.yz).rgb * weights.x +
                    tex2D(_MainTex, uv.xz).rgb * weights.y + tex2D(_MainTex, uv.xy).rgb * weights.z;
                float wear = dot(metal, float3(.22, .71, .07));

                // Потолочные светильники повторяются каждые два метра.
                float fixture = round((p.z - .2) * .5) * 2 + .2;
                float3 lamp = float3(0, 2.78, fixture) - p;
                float falloff = rcp(1 + .26 * dot(lamp, lamp));
                float3 l = normalize(lamp + float3(0, .002, 0));
                float3 v = normalize(_WorldSpaceCameraPos - p);
                float spotlight = saturate(dot(n, l));
                float gloss = pow(saturate(dot(n, normalize(l + v))), lerp(20, 42, wear));
                float3 light = float3(.76, .86, 1.0);
                if (p.z > 7.5 && p.z < 14.0) light = float3(1.0, .78, .53);
                if (p.z > 19.75) light = float3(.52, .87, 1.0);
                float floorBounce = .13 + .15 * saturate(1 - p.y / 2.8);
                float3 finish = _Color.rgb * lerp(1, .52 + 1.35 * metal, _TextureMix);
                float3 shading = float3(.23, .28, .36) + floorBounce + 1.65 * light * spotlight * falloff;
                return float4(finish * shading + gloss * falloff * light * (.06 + wear * .18), 1);
            }
            ENDCG
        }
    }
    Fallback "Aurora/Surface"
}
