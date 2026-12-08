Shader "VampireHunter/CryptPuddle"
{
    Properties
    {
        _WaterTint("Water tint and opacity",Color)=(0.055,0.075,0.095,0.24)
        _Smoothness("Water smoothness",Range(0,1))=0.94
        _RippleStrength("Quiet surface ripples",Range(0,0.1))=0.018
        _EdgeFade("Soft shoreline",Range(0.01,0.4))=0.14
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10"}
        Pass
        {
            Name "Quiet water"
            Tags {"LightMode"="UniversalForward"}
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex WaterVertex
            #pragma fragment WaterFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _WaterTint;
                half _Smoothness,_RippleStrength,_EdgeFade;
            CBUFFER_END
            struct Attributes {float4 positionOS:POSITION;half4 color:COLOR;};
            struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half shore:TEXCOORD1;half fog:TEXCOORD2;};
            Varyings WaterVertex(Attributes input)
            {
                Varyings o;VertexPositionInputs p=GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.shore=input.color.a;o.fog=ComputeFogFactor(p.positionCS.z);return o;
            }
            half4 WaterFragment(Varyings input):SV_Target
            {
                half shore=smoothstep(0,_EdgeFade,input.shore);
                float2 p=input.positionWS.xz;
                half3 normal=normalize(half3(sin(p.x*7.1+p.y*3.2+_Time.y*0.3)*_RippleStrength,1,cos(p.y*8.2-p.x*2.7+_Time.y*0.23)*_RippleStrength));
                InputData data=(InputData)0;data.positionWS=input.positionWS;data.normalWS=normal;
                data.viewDirectionWS=GetWorldSpaceNormalizeViewDir(input.positionWS);data.shadowCoord=TransformWorldToShadowCoord(input.positionWS);
                data.fogCoord=input.fog;data.bakedGI=SampleSH(normal);data.vertexLighting=VertexLighting(input.positionWS,normal);
                data.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(input.positionCS);data.shadowMask=half4(1,1,1,1);
                SurfaceData surface=(SurfaceData)0;surface.albedo=_WaterTint.rgb;surface.metallic=0;
                surface.specular=half3(0.04,0.04,0.04);surface.smoothness=_Smoothness;surface.occlusion=1;
                half fresnel=pow(1-saturate(dot(normal,data.viewDirectionWS)),4);
                surface.alpha=shore*saturate(_WaterTint.a+fresnel*0.25);
                half4 color=UniversalFragmentPBR(data,surface);color.rgb=MixFog(color.rgb,data.fogCoord);color.a=surface.alpha;return color;
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
