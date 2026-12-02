Shader "Aurora/Ice Giant"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Vertex { float4 position : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Fragment
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 local : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Fragment vert(Vertex input)
            {
                Fragment output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(Fragment, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.position);
                output.world = mul(unity_ObjectToWorld, input.position).xyz;
                output.local = input.position.xyz;
                output.normal = UnityObjectToWorldNormal(input.normal);
                return output;
            }

            fixed4 frag(Fragment input) : SV_Target
            {
                float3 normal = normalize(input.normal);
                float3 view = normalize(_WorldSpaceCameraPos - input.world);
                float light = smoothstep(-.30, .65, dot(normal, normalize(float3(-.61, .58, -.52))));
                float limb = pow(1 - saturate(dot(normal, view)), 3.2);
                float y = input.local.y + .22 * input.local.x;
                float ripples = sin(input.local.x * 22 + y * 18) * .025 + sin(input.local.z * 63 - y * 33) * .004;
                float bands = sin((y + ripples) * 57) * .23 + sin(y * 20) * .26 + .5;
                float3 ice = lerp(float3(.095, .25, .48), float3(.47, .77, .93), saturate(bands));
                return float4(ice * (.20 + light * .85) + limb * float3(.14, .40, .52) * (.28 + light * .72), 1);
            }
            ENDCG
        }
    }
}
