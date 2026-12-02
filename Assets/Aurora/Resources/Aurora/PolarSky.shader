Shader "Aurora/Polar Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Vertex { float4 position : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Fragment { float4 position : SV_POSITION; float3 ray : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Fragment vert(Vertex input)
            {
                Fragment output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(Fragment, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.position);
                output.ray = input.position.xyz;
                return output;
            }

            fixed4 frag(Fragment input) : SV_Target
            {
                float3 d = normalize(input.ray);
                float y = d.y - .26 * d.x;
                float waves = sin(d.x * 9 + d.z * 6) * .046 + sin(d.x * 23 + d.z) * .018;
                float dust = exp(-12 * abs(y + .11 + waves)) * (.44 + .56 * saturate(d.z));
                float corona = pow(saturate(dot(d, normalize(float3(-.72, .34, .68)))), 17);
                float filament = pow(saturate(1 - abs(y + waves * 1.5 + .21) * 28), 2) * saturate(d.z);
                float3 color = float3(.006, .013, .045);
                color += dust * float3(.022, .051, .10);
                color += corona * float3(.12, .23, .29);
                color += filament * float3(.008, .041, .032);
                return float4(color, 1);
            }
            ENDCG
        }
    }
}
