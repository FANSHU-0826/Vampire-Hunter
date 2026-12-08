Shader "Courtyard/ReflectiveWater" {
Properties {
  _DeepColor("Deep water",Color)=(0.02,0.05,0.06,1)
  _ShallowColor("Shallow water",Color)=(0.08,0.15,0.16,1)
  _NormalMap("Ripple normal",2D)="bump"{}
  _NormalScale("Ripple strength",Range(0,2))=1
  _Scale("Ripple tiling",Float)=0.08
  _Smoothness("Reflection smoothness",Range(0,1))=0.9
  _Gloss("Moon highlight",Float)=1.2
}
SubShader {
  Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry"}
  Pass {
    Name "ForwardLit"
    Tags {"LightMode"="UniversalForward"}
    HLSLPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
    #pragma multi_compile_fragment _ _SHADOWS_SOFT
    #pragma multi_compile_fog
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GlobalIllumination.hlsl"
    TEXTURE2D(_NormalMap);SAMPLER(sampler_NormalMap);
    CBUFFER_START(UnityPerMaterial)
      half4 _DeepColor;half4 _ShallowColor;float _NormalScale;float _Scale;float _Smoothness;float _Gloss;
    CBUFFER_END
    struct Attr{float4 positionOS:POSITION;float3 normalOS:NORMAL;};
    struct Var{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;half fog:TEXCOORD2;};
    Var vert(Attr a){Var o;VertexPositionInputs p=GetVertexPositionInputs(a.positionOS.xyz);o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=TransformObjectToWorldNormal(a.normalOS);o.fog=ComputeFogFactor(p.positionCS.z);return o;}
    half4 frag(Var i):SV_Target{
      float2 uv=i.positionWS.xz*_Scale;
      half3 n1=UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap,sampler_NormalMap,uv+_Time.y*float2(.008,.006)),_NormalScale);
      half3 n2=UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap,sampler_NormalMap,uv*1.9-_Time.y*float2(.005,.009)),_NormalScale);
      half3 nt=normalize(half3(n1.x+n2.x,n1.z+n2.z,2));
      half3 normalWS=normalize(half3(nt.x,nt.z,nt.y));
      half3 viewDir=normalize(_WorldSpaceCameraPos.xyz-i.positionWS);
      half fresnel=pow(1-saturate(dot(normalWS,viewDir)),4);
      half3 reflection=GlossyEnvironmentReflection(reflect(-viewDir,normalWS),i.positionWS,1-_Smoothness,1);
      half3 base=lerp(_DeepColor.rgb,_ShallowColor.rgb,saturate(normalWS.y*.5+.5));
      half3 color=lerp(base,reflection,saturate(fresnel*.85+.1));
      Light main=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
      half3 halfDir=normalize(main.direction+viewDir);
      color+=main.color*pow(saturate(dot(normalWS,halfDir)),240)*_Gloss*main.shadowAttenuation;
      return half4(MixFog(color,i.fog),1);
    }
    ENDHLSL
  }
}
}
