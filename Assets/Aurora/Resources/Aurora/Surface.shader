Shader "Aurora/Surface"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Glow ("Unlit", Range(0,1)) = 0
        _MainTex ("Surface detail", 2D) = "white" {}
        _WorldScale ("Tiles per meter", Float) = 1
        _TextureMix ("Texture strength", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Glow, _WorldScale, _TextureMix;
            sampler2D _MainTex;

            struct Vertex { float4 position : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Fragment
            {
                float4 position : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 world : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Fragment vert(Vertex input)
            {
                Fragment output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(Fragment, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.position);
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.world = mul(unity_ObjectToWorld, input.position).xyz;
                return output;
            }

            fixed4 frag(Fragment input) : SV_Target
            {
                if (_Glow > .9) return _Color;
                float3 normal = normalize(input.normal);
                float3 lightDirection = normalize(float3(-.57, .76, -.55));
                float3 light = float3(.28, .36, .51);
                light += saturate(dot(normal, lightDirection)) * float3(.83, .78, .68);
                light += saturate(dot(normal, -lightDirection)) * float3(.10, .18, .24);
                float3 finish = _Color.rgb;
                if (_TextureMix > .01)
                {
                    float3 weights = pow(abs(normal), 4);
                    weights /= max(.001, weights.x + weights.y + weights.z);
                    float3 p = input.world * _WorldScale;
                    float3 detail = tex2D(_MainTex, p.yz).rgb * weights.x +
                        tex2D(_MainTex, p.xz).rgb * weights.y + tex2D(_MainTex, p.xy).rgb * weights.z;
                    finish *= lerp(1, .53 + detail * 1.50, _TextureMix);
                    float3 view = normalize(_WorldSpaceCameraPos - input.world);
                    float highlight = pow(saturate(dot(normal, normalize(lightDirection + view))), 22);
                    light += highlight * .31;
                }
                return float4(finish * light, 1);
            }
            ENDCG
        }
    }
}
