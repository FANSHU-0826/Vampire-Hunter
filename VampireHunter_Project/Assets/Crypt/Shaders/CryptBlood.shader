Shader "VampireHunter/CryptBlood"
{
    Properties
    {
        [MainColor] [HDR] _BaseColor ("Blood", Color) = (0.72, 0.025, 0.055, 0.92)
        [HDR] _RimColor ("Scarlet Rim", Color) = (2.1, 0.14, 0.2, 1.0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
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
            float4 _RimColor;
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
                float n1 = Noise2D(i.worldPos.xz * 3.4 + _Time.y * 0.25);
                float n2 = Noise2D(i.worldPos.xz * 7.8 - _Time.y * 0.45);
                float n = n1 * 0.65 + n2 * 0.35;

                // Erosion dissolve driven by alpha so blood pools break apart organically
                float alphaIn = saturate(_BaseColor.a * i.color.a);
                float dissolve = 1.0 - alphaIn;
                float mask = smoothstep(dissolve * 0.82, dissolve * 0.82 + 0.22, n * 0.62 + alphaIn * 0.58);
                float edgeBand = smoothstep(0.0, 0.25, mask) * (1.0 - smoothstep(0.25, 0.65, mask));

                float3 coreCol = _BaseColor.rgb * i.color.rgb * (0.65 + 0.55 * n);
                float3 finalCol = coreCol + _RimColor.rgb * edgeBand * 0.85;
                return half4(finalCol, saturate(mask * alphaIn * 1.15));
            }
            ENDHLSL
        }
    }
}
