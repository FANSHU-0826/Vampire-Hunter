Shader "VampireHunter/CryptMemory"
{
    Properties { _Tint ("Memory tint", Color) = (.41,.68,.85,.68) }
    SubShader
    {
        Tags { "Queue"="Transparent+4" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; float3 normalWS:TEXCOORD1; };
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            CBUFFER_END
            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }
            half4 frag(Varyings input):SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float edge = pow(1 - saturate(dot(normalize(input.normalWS), view)), 1.7);
                float grain = .8 + .2 * sin(dot(input.positionWS, float3(14, 38, 19)));
                return half4(_Tint.rgb * (.44 + .95 * edge), _Tint.a * grain * (.42 + .58 * edge));
            }
            ENDHLSL
        }
    }
}
