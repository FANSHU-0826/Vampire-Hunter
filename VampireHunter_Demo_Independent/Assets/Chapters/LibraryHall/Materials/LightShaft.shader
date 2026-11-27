Shader "Library/LightShaft"
{
    Properties
    {
        _Color ("Colour", Color) = (0.55, 0.72, 1, 1)
        _Intensity ("Intensity", Float) = 1
        _Softness ("Softness", Float) = 1.6
        _Noise ("Noise", Float) = 0.35
        _NoiseScale ("Noise Scale", Float) = 3
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Cull Back
        Pass
        {
            Name "Shaft"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Intensity;
                float _Softness;
                float _Noise;
                float _NoiseScale;
            CBUFFER_END

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash(i);
                float b = Hash(i + float2(1, 0));
                float c = Hash(i + float2(0, 1));
                float d = Hash(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionHCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 viewDir = normalize(_WorldSpaceCameraPos.xyz - input.positionWS);
                float facing = saturate(dot(normalize(input.normalWS), viewDir));
                float core = pow(facing, _Softness);
                float lengthFade = smoothstep(0.0, 0.22, input.uv.y) * smoothstep(1.0, 0.55, input.uv.y);
                float2 scroll = float2(_Time.y * 0.05, _Time.y * 0.011);
                float grain = ValueNoise(input.uv * _NoiseScale * float2(2.0, 1.0) + scroll);
                float shimmer = lerp(1.0, 0.55 + grain * 0.9, _Noise);
                float3 colour = _Color.rgb * core * lengthFade * shimmer * _Intensity;
                return half4(colour, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
