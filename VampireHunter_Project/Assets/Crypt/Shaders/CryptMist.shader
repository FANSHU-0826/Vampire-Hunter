Shader "VampireHunter/CryptMist"
{
    Properties
    {
        _Color ("Mist", Color) = (0.14, 0.19, 0.34, 0.22)
        _DepthFade ("Depth Fade", Range(0.2, 4.0)) = 1.4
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float eyeDepth : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _DepthFade;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x),
                    lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), f.x),
                    f.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.52;
                for (int k = 0; k < 3; k++)
                {
                    v += a * ValueNoise(p);
                    p = p * 2.07 + float2(13.1, 7.7);
                    a *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.world = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.world);
                o.uv = i.uv;
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.eyeDepth = -TransformWorldToView(o.world).z;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float bx = saturate((0.5 - abs(i.uv.x - 0.5)) * 2.5);
                float by = saturate((0.5 - abs(i.uv.y - 0.5)) * 2.8);
                float edge = pow(bx * by, 0.85);

                float2 w1 = i.world.xz * 0.24 + float2(_Time.y * 0.06, -_Time.y * 0.04);
                float2 w2 = i.world.xz * 0.46 + float2(-_Time.y * 0.045, _Time.y * 0.035);
                float cloud = Fbm(w1) * 0.65 + Fbm(w2) * 0.45;
                float wisps = smoothstep(0.28, 0.88, cloud);

                float2 screenUV = i.screenPos.xy / max(0.0001, i.screenPos.w);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                float soft = saturate((sceneEyeDepth - i.eyeDepth) / max(0.1, _DepthFade));
                // Keep mist visible even if depth texture is unavailable (sceneEyeDepth <= 0)
                soft = sceneEyeDepth > 0.01 ? lerp(0.35, 1.0, soft) : 1.0;

                float3 tint = lerp(_Color.rgb * 0.78, _Color.rgb * 1.25, wisps);
                return half4(tint, _Color.a * edge * wisps * soft);
            }
            ENDHLSL
        }
    }
}
