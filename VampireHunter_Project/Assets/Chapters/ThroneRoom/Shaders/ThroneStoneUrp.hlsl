#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);
#ifdef WEATHERED_PBR
TEXTURE2D(_BumpMap);
TEXTURE2D(_RoughnessMap);
TEXTURE2D(_OcclusionMap);
TEXTURE2D(_MetallicMap);
#endif

CBUFFER_START(UnityPerMaterial)
float4 _MainTex_ST;
half4 _Color;
half _Glossiness, _BumpScale, _Metallic, _Weathering;
CBUFFER_END

struct StoneVertex
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float4 tangentOS : TANGENT;
    float2 uv : TEXCOORD0;
};

struct StoneInterpolators
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    half3 normalWS : TEXCOORD1;
    half4 tangentWS : TEXCOORD2;
    float2 uv : TEXCOORD3;
    half fog : TEXCOORD4;
};

StoneInterpolators StoneVert(StoneVertex input)
{
    StoneInterpolators output;
    VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
    VertexNormalInputs normal = GetVertexNormalInputs(input.normalOS, input.tangentOS);
    output.positionCS = position.positionCS;
    output.positionWS = position.positionWS;
    output.normalWS = normal.normalWS;
    output.tangentWS = half4(normal.tangentWS, input.tangentOS.w * GetOddNegativeScale());
    output.uv = TRANSFORM_TEX(input.uv, _MainTex);
    output.fog = ComputeFogFactor(position.positionCS.z);
    return output;
}

#ifndef WEATHERED_PBR
float StoneHash(float2 coordinate) { return frac(sin(dot(coordinate, float2(127.1, 311.7))) * 43758.5453); }

float StoneNoise(float2 coordinate)
{
    float2 cell = floor(coordinate), weight = frac(coordinate);
    weight *= weight * (3 - 2 * weight);
    return lerp(lerp(StoneHash(cell), StoneHash(cell + float2(1, 0)), weight.x),
        lerp(StoneHash(cell + float2(0, 1)), StoneHash(cell + 1), weight.x), weight.y);
}
#endif

half4 StoneFrag(StoneInterpolators input) : SV_Target
{
    SurfaceData surface = (SurfaceData)0;
    surface.alpha = 1;
    surface.albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).rgb * _Color.rgb;
    half3 normal = NormalizeNormalPerPixel(input.normalWS);
#ifdef WEATHERED_PBR
    surface.albedo *= 1 - _Weathering * (1 - smoothstep(0, 2.1, input.positionWS.y)) * .25;
    half3 bump = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_MainTex, input.uv), _BumpScale);
    half3 bitangent = cross(normal, input.tangentWS.xyz) * input.tangentWS.w;
    normal = NormalizeNormalPerPixel(TransformTangentToWorld(bump, half3x3(input.tangentWS.xyz, bitangent, normal)));
    surface.smoothness = 1 - SAMPLE_TEXTURE2D(_RoughnessMap, sampler_MainTex, input.uv).r;
    surface.occlusion = lerp(.38, 1, SAMPLE_TEXTURE2D(_OcclusionMap, sampler_MainTex, input.uv).r);
    surface.metallic = SAMPLE_TEXTURE2D(_MetallicMap, sampler_MainTex, input.uv).r * _Metallic;
#else
    float2 world = input.positionWS.xz + input.positionWS.y * float2(.31, .47);
    half broad = StoneNoise(world * .38);
    half damp = lerp(.70, 1, smoothstep(.15, 2, input.positionWS.y + StoneNoise(world * 2.1) * .45));
    surface.albedo *= lerp(.89, 1.045, broad) * damp;
    surface.smoothness = saturate(_Glossiness * lerp(.65, 1.15, broad));
    surface.occlusion = lerp(.83, 1, damp);
#endif
    InputData lighting = (InputData)0;
    lighting.positionWS = input.positionWS;
    lighting.normalWS = normal;
    lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
    lighting.bakedGI = SampleSH(normal);
    lighting.fogCoord = input.fog;
    lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
    lighting.shadowMask = 1;
    half4 result = UniversalFragmentPBR(lighting, surface);
    result.rgb = MixFog(result.rgb, input.fog);
    return result;
}
