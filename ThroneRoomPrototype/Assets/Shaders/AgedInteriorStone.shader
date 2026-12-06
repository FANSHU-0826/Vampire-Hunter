Shader "Vampire Hunter/Aged Interior Stone"
{
    Properties
    {
        _Color ("Stone Tint", Color) = (0.77,0.79,0.83,1)
        _MainTex ("Masonry", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.12
        _Metallic ("Metallic", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color;
        half _Glossiness;
        struct Input { float2 uv_MainTex; float3 worldPos; };
        float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
        float noise(float2 p)
        {
            float2 i=floor(p), f=frac(p);f=f*f*(3-2*f);
            return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
        }
        void surf(Input IN,inout SurfaceOutputStandard o)
        {
            fixed3 baseColor=tex2D(_MainTex,IN.uv_MainTex).rgb*_Color.rgb;
            float2 world=IN.worldPos.xz+IN.worldPos.y*float2(0.31,0.47);
            float broad=noise(world*0.38);
            float damp=lerp(0.70,1,smoothstep(0.15,2.0,IN.worldPos.y+noise(world*2.1)*0.45));
            o.Albedo=baseColor*lerp(0.89,1.045,broad)*damp;
            o.Metallic=0;
            o.Smoothness=_Glossiness*lerp(0.65,1.15,broad);
            o.Occlusion=lerp(0.83,1,damp);
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
