Shader "VampireHunter/CryptShield"
{
    Properties
    {
        [HDR] _RimColor ("Rim Color", Color) = (2.8, 0.14, 0.32, 1.0)
        [HDR] _CoreColor ("Core Color", Color) = (0.42, 0.02, 0.08, 0.16)
        _FresnelPower ("Fresnel Power", Range(1.0, 6.0)) = 2.6
        _PulseSpeed ("Pulse Speed", Float) = 2.8
        _IntersectFade ("Intersection Depth", Range(0.1, 2.0)) = 0.65
    }
    SubShader
    {
        Tags { "Queue"="Transparent+6" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float eyeDepth : TEXCOORD3;
                float3 localPos : TEXCOORD4;
            };

            CBUFFER_START(UnityPerMaterial)
            float4 _RimColor;
            float4 _CoreColor;
            float _FresnelPower;
            float _PulseSpeed;
            float _IntersectFade;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // Hexagonal cell edge distance for crisp stylized V Rising / Hades energy barrier
            float HexEdge(float2 uv)
            {
                float2 r = float2(1.0, 1.7320508);
                float2 h = r * 0.5;
                float2 a = fmod(abs(uv), r) - h;
                float2 b = fmod(abs(uv - h), r) - h;
                float2 gv = dot(a, a) < dot(b, b) ? a : b;
                float d = max(abs(gv.x), dot(abs(gv), normalize(r)));
                return smoothstep(0.41, 0.49, d);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float breath = 1.0 + 0.018 * sin(_Time.y * _PulseSpeed + input.positionOS.y * 5.0);
                float3 posOS = input.positionOS.xyz * breath;
                output.positionWS = TransformObjectToWorld(posOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.screenPos = ComputeScreenPos(output.positionCS);
                output.eyeDepth = -TransformWorldToView(output.positionWS).z;
                output.localPos = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float fresnel = pow(saturate(1.0 - abs(dot(N, V))), _FresnelPower);

                // Cylindrical projection for hex/vein energy pattern
                float angle = atan2(input.localPos.z, input.localPos.x);
                float2 hexUV = float2(angle * 3.2, input.localPos.y * 5.2 - _Time.y * 0.55);
                float hex = HexEdge(hexUV);

                // Flowing blood energy bands
                float flow = Noise2D(float2(angle * 2.5, input.localPos.y * 4.0 - _Time.y * 1.1));
                float scanWave = pow(saturate(sin(input.localPos.y * 9.0 - _Time.y * _PulseSpeed)), 6.0);

                // Depth intersection glow where shield touches floor/body
                float2 screenUV = input.screenPos.xy / max(0.0001, input.screenPos.w);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                float intersect = pow(saturate(1.0 - abs(sceneEyeDepth - input.eyeDepth) / max(0.05, _IntersectFade)), 2.2);

                float pattern = hex * (0.35 + 0.65 * flow) + scanWave * 0.45;
                float energy = saturate(fresnel * 1.15 + intersect * 1.1 + pattern * (0.28 + 0.72 * fresnel));

                float3 col = lerp(_CoreColor.rgb, _RimColor.rgb, saturate(fresnel + intersect * 0.8 + pattern * 0.45));
                col += _RimColor.rgb * (scanWave * 0.35 + intersect * 0.55);
                float alpha = saturate(_CoreColor.a + energy * 0.85);

                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
