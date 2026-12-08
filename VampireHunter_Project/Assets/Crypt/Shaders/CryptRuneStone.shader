Shader "VampireHunter/CryptRuneStone"
{
    Properties
    {
        _BaseMap("Original albedo",2D)="white"{}
        _BaseColor("Stone tint",Color)=(0.8,0.8,0.8,1)
        [Normal]_BumpMap("Original normals",2D)="bump"{}
        _BumpScale("Normal strength",Float)=0.8
        _MetallicGlossMap("Metal smoothness",2D)="white"{}
        _Metallic("Metallic",Range(0,1))=0
        _Smoothness("Smoothness",Range(0,1))=0.2
        _OcclusionMap("Occlusion",2D)="white"{}
        _OcclusionStrength("AO",Range(0,1))=0.7
        _EmissionMap("Emission",2D)="white"{}
        _EmissionColor("Unused emission",Color)=(0,0,0,0)
        _RuneColor("Crimson runes",Color)=(0.55,0.025,0.018,1)
        _RuneGlow("Restrained rune emission",Float)=1.2
        _MossDarkening("Desaturate and darken moss",Range(0,1))=0.92
        [HideInInspector]_CameraFade("Camera obstruction fade",Range(0,1))=1
        [HideInInspector]_Surface("Surface",Float)=0
        [HideInInspector]_Cull("Cull",Float)=2
        [HideInInspector]_Cutoff("Cutoff",Float)=0.5
        [HideInInspector]_AlphaClip("Alpha clip",Float)=0
        [HideInInspector]_WorkflowMode("Workflow",Float)=1
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass
        {
            Name "ForwardLit"
            Tags {"LightMode"="UniversalForward"}
            Cull [_Cull] ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertex
            #pragma fragment RuneFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _METALLICSPECGLOSSMAP
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            half4 _RuneColor;
            half _RuneGlow, _MossDarkening, _CameraFade;
            half4 RuneFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                clip(_CameraFade-frac(52.9829189*frac(dot(input.positionCS.xy,float2(0.06711056,0.00583715)))));
                SurfaceData surface;
                InitializeStandardLitSurfaceData(input.uv,surface);
                // Colour-select the authored blue engraving and green moss, preserving
                // all original source maps. No destructive recolouring of the texture.
                half3 raw=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.uv).rgb;
                half moss=smoothstep(0.015,0.13,raw.g-max(raw.r,raw.b));
                half rune=smoothstep(0.035,0.19,raw.b-max(raw.r,raw.g)*0.92);
                half grey=dot(surface.albedo,half3(0.2126,0.7152,0.0722));
                surface.albedo=lerp(surface.albedo,grey*half3(0.32,0.35,0.31),moss*_MossDarkening);
                surface.albedo=lerp(surface.albedo,_RuneColor.rgb*0.3,rune);
                surface.emission=_RuneColor.rgb*rune*_RuneGlow;
                surface.smoothness=min(surface.smoothness,0.25);
                InputData data; InitializeInputData(input,surface.normalTS,data);
                half4 color=UniversalFragmentPBR(data,surface);
                color.rgb=MixFog(color.rgb,data.fogCoord);color.a=1;
                return color;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
