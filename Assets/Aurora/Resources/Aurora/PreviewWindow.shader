Shader "Aurora/Preview Window"
{
    Properties { _MainTex ("Window", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragment
            #include "UnityCG.cginc"
            sampler2D _MainTex;

            fixed4 fragment(v2f_img input) : SV_Target
            {
                float2 uv = float2(.14 + input.uv.x * .85, .22 + input.uv.y * .78);
                fixed3 art = tex2D(_MainTex, uv).rgb;
                return float4(art * float3(.39, .55, .66), 1);
            }
            ENDCG
        }
    }
}
