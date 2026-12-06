Shader "Vampire Hunter/Imported Weathered PBR"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0,2)) = 1
        _RoughnessMap ("Roughness", 2D) = "white" {}
        _OcclusionMap ("Occlusion", 2D) = "white" {}
        _MetallicMap ("Metallic", 2D) = "white" {}
        _Metallic ("Metallic Strength", Range(0,1)) = 0
        _Weathering ("Low Wall Damp", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        #include "UnityStandardUtils.cginc"
        sampler2D _MainTex, _BumpMap, _RoughnessMap, _OcclusionMap, _MetallicMap;
        fixed4 _Color;
        half _BumpScale, _Metallic, _Weathering;
        struct Input { float2 uv_MainTex; float3 worldPos; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 uv = IN.uv_MainTex;
            half damp = 1 - _Weathering * (1 - smoothstep(0, 2.1, IN.worldPos.y)) * 0.25;
            o.Albedo = tex2D(_MainTex, uv).rgb * _Color.rgb * damp;
            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, uv), _BumpScale);
            o.Smoothness = saturate(1 - tex2D(_RoughnessMap, uv).r);
            o.Occlusion = lerp(0.38, 1, tex2D(_OcclusionMap, uv).r);
            o.Metallic = tex2D(_MetallicMap, uv).r * _Metallic;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Standard"
}
