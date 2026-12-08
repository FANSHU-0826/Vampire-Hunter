Shader "VampireHunter/CryptEnergy"
{
    Properties
    {
        [MainColor] [HDR] _BaseColor ("Energy", Color) = (2.6, 0.14, 0.24, 1.0)
        [HDR] _CoreColor ("Hot Core", Color) = (3.4, 0.78, 0.45, 1.0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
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
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                float3 worldPos : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _CoreColor;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x),
                    lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), f.x),
                    f.y);
            }

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.worldPos = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.worldPos);
                o.uv = i.uv;
                o.color = i.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float soft = saturate(1.0 - abs(i.uv.y - 0.5) * 2.0);
                float plasma = Noise2D(float2(i.uv.x * 5.0 - _Time.y * 4.5, i.uv.y * 3.0 + _Time.y * 1.4));
                float core = pow(soft, 2.4) * (0.65 + 0.55 * plasma);
                float glow = pow(soft, 0.85) * (0.55 + 0.45 * plasma);

                float3 col = lerp(_BaseColor.rgb, _CoreColor.rgb, saturate(core * 0.85)) * i.color.rgb;
                float alpha = saturate(_BaseColor.a * i.color.a * (0.2 + 0.95 * glow));
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
