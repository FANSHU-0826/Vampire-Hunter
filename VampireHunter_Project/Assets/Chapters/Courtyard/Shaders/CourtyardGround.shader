Shader "Courtyard/WeatheredGround" {
Properties { _StoneTex("Stone",2D)="white"{} _StoneNormal("Stone normal",2D)="bump"{} _SoilTex("Moss soil",2D)="white"{} _RoadTex("Route stone",2D)="white"{} _RoadNormal("Route normal",2D)="bump"{} _EarthTex("Rocky dirt",2D)="white"{} _EarthNormal("Rocky dirt normal",2D)="bump"{} _Color("Tint",Color)=(1,1,1,1) }
SubShader { Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"} Pass { Name "ForwardLit" Tags {"LightMode"="UniversalForward"}
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
#pragma multi_compile _ _ADDITIONAL_LIGHTS
#pragma multi_compile_fragment _ _SHADOWS_SOFT
#pragma multi_compile_fog
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
TEXTURE2D(_StoneNormal);SAMPLER(sampler_StoneNormal);TEXTURE2D(_StoneTex);SAMPLER(sampler_StoneTex);TEXTURE2D(_SoilTex);SAMPLER(sampler_SoilTex);
TEXTURE2D(_RoadTex); SAMPLER(sampler_RoadTex);
TEXTURE2D(_RoadNormal); SAMPLER(sampler_RoadNormal);
TEXTURE2D(_EarthTex); SAMPLER(sampler_EarthTex);
TEXTURE2D(_EarthNormal); SAMPLER(sampler_EarthNormal);
CBUFFER_START(UnityPerMaterial)
half4 _Color;
CBUFFER_END
struct Attr{float4 positionOS:POSITION;float3 normalOS:NORMAL;half4 color:COLOR;};
struct Var{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;half4 color:COLOR;half fog:TEXCOORD2;};
Var vert(Attr a){Var o;VertexPositionInputs p=GetVertexPositionInputs(a.positionOS.xyz);o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=TransformObjectToWorldNormal(a.normalOS);o.color=a.color;o.fog=ComputeFogFactor(p.positionCS.z);return o;}
half4 frag(Var i):SV_Target
{
    float2 uv = i.positionWS.xz;
    half3 stones = SAMPLE_TEXTURE2D(_StoneTex,sampler_StoneTex,uv*.18).rgb;
    half3 moss = SAMPLE_TEXTURE2D(_SoilTex,sampler_SoilTex,uv*.18).rgb;
    half3 road = SAMPLE_TEXTURE2D(_RoadTex,sampler_RoadTex,uv/2.4).rgb;
    half3 dirt = SAMPLE_TEXTURE2D(_EarthTex,sampler_EarthTex,uv/4.5).rgb;
    half roadWeight = saturate(i.color.g);
    half dirtWeight = saturate(i.color.b) * (1-roadWeight);
    half3 albedo = lerp(lerp(lerp(moss,stones,smoothstep(.2,.8,i.color.r)), dirt, dirtWeight),
        road, roadWeight) * _Color.rgb;
    half3 detail = UnpackNormal(SAMPLE_TEXTURE2D(_StoneNormal,sampler_StoneNormal,uv*.18));
    detail = lerp(detail, UnpackNormal(SAMPLE_TEXTURE2D(_EarthNormal,sampler_EarthNormal,uv/4.5)), dirtWeight);
    detail = lerp(detail, UnpackNormal(SAMPLE_TEXTURE2D(_RoadNormal,sampler_RoadNormal,uv/2.4)), roadWeight);
    half3 n = normalize(i.normalWS+half3(detail.x,0,detail.y)*.35);
    Light main=GetMainLight(TransformWorldToShadowCoord(i.positionWS));half3 light=SampleSH(n)*.85+main.color*(.08+.92*saturate(dot(n,main.direction)))*lerp(.28,1,main.shadowAttenuation);
#ifdef _ADDITIONAL_LIGHTS
uint count=GetAdditionalLightsCount();for(uint k=0;k<count;k++){Light l=GetAdditionalLight(k,i.positionWS);light+=l.color*saturate(dot(n,l.direction))*l.distanceAttenuation*l.shadowAttenuation;}
#endif
return half4(MixFog(albedo*light,i.fog),1);}
ENDHLSL
} UsePass "Universal Render Pipeline/Lit/ShadowCaster" UsePass "Universal Render Pipeline/Lit/DepthOnly" }
}
