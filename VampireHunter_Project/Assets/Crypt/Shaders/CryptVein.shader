Shader "VampireHunter/CryptVein"
{
    Properties
    {
        [MainColor] [HDR] _BaseColor ("Blood in stone", Color) = (2.1, 0.06, 0.14, 0.92)
        [HDR] _PulseColor ("Molten Pulse", Color) = (3.4, 0.48, 0.22, 1.0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _PulseColor;
            CBUFFER_END

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // Warped fracture ribbon edge
                float warp = 0.09 * sin(i.uv.x * 11.0 + sin(i.uv.x * 3.7) * 2.0);
                float dist = abs(i.uv.y - 0.5 + warp) * 2.0;
                float outer = pow(saturate(1.0 - dist), 1.35);
                float hotCore = pow(saturate(1.0 - dist * 1.35), 3.0);

                float grain = 0.72 + 0.28 * sin(i.uv.x * 43.0 + sin(i.uv.x * 13.0) * 2.0);
                float wave = pow(saturate(sin(i.uv.x * 1.9 - _Time.y * 2.8)), 5.0);
                float heartbeat = 0.72 + 0.55 * wave;

                float3 col = lerp(_BaseColor.rgb, _PulseColor.rgb, saturate(hotCore * (0.45 + 0.75 * wave)));
                float alpha = saturate(_BaseColor.a * outer * grain * heartbeat);
                return half4(col * heartbeat, alpha);
            }
            ENDHLSL
        }
    }
}
