Shader "VampireHunter/CryptLightHalo"
{
    Properties
    {
        [HDR] _Color ("Halo Color", Color) = (1.6, 0.58, 0.16, 0.32)
        _Softness ("Edge Softness", Range(0.5, 4.0)) = 2.1
        _DepthFade ("Depth Fade", Range(0.1, 4.0)) = 1.2
        _PulseSpeed ("Pulse Speed", Float) = 2.6
        _PulseAmp ("Pulse Amplitude", Range(0, 0.4)) = 0.08
    }
    SubShader
    {
        Tags { "Queue"="Transparent+3" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha One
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
                float4 screenPos : TEXCOORD1;
                float eyeDepth : TEXCOORD2;
                float3 centerWS : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _Softness;
            float _DepthFade;
            float _PulseSpeed;
            float _PulseAmp;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                // Billboard toward camera around object center
                float3 centerWS = TransformObjectToWorld(float3(0, 0, 0));
                float3 scale = float3(
                    length(float3(UNITY_MATRIX_M[0].x, UNITY_MATRIX_M[1].x, UNITY_MATRIX_M[2].x)),
                    length(float3(UNITY_MATRIX_M[0].y, UNITY_MATRIX_M[1].y, UNITY_MATRIX_M[2].y)),
                    length(float3(UNITY_MATRIX_M[0].z, UNITY_MATRIX_M[1].z, UNITY_MATRIX_M[2].z))
                );
                float3 rightWS = UNITY_MATRIX_V[0].xyz;
                float3 upWS = UNITY_MATRIX_V[1].xyz;
                float3 worldPos = centerWS + (rightWS * input.positionOS.x * scale.x + upWS * input.positionOS.y * scale.y);

                output.positionCS = TransformWorldToHClip(worldPos);
                output.uv = input.uv;
                output.screenPos = ComputeScreenPos(output.positionCS);
                output.eyeDepth = -TransformWorldToView(worldPos).z;
                output.centerWS = centerWS;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 centered = (input.uv - 0.5) * 2.0;
                float dist = length(centered);
                float radial = pow(saturate(1.0 - dist), _Softness);
                float core = pow(saturate(1.0 - dist * 1.45), 3.0) * 0.55;

                float phase = _Time.y * _PulseSpeed + dot(input.centerWS.xz, float2(0.73, 1.19));
                float pulse = 1.0 + _PulseAmp * (sin(phase) * 0.65 + sin(phase * 2.31) * 0.35);

                float2 screenUV = input.screenPos.xy / max(0.0001, input.screenPos.w);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                float depthFade = saturate((sceneEyeDepth - input.eyeDepth) / max(0.05, _DepthFade));

                float alpha = saturate((radial + core) * _Color.a * depthFade * pulse);
                return half4(_Color.rgb * pulse, alpha);
            }
            ENDHLSL
        }
    }
}
