Shader "Vampire Hunter/Vista Sky"
{
    Properties
    {
        _MoonDirection("Moon direction", Vector) = (1,.33,.20,0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _MoonDirection;
            struct Attributes { float4 positionOS : POSITION; };
            struct Interpolators { float4 positionCS : SV_POSITION; float3 directionOS : TEXCOORD0; };
            Interpolators Vert(Attributes input)
            {
                Interpolators output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.directionOS = input.positionOS.xyz;
                return output;
            }
            float Hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i+float2(1,0)), f.x),
                            lerp(Hash(i+float2(0,1)), Hash(i+1), f.x), f.y);
            }
            half4 Frag(Interpolators input) : SV_Target
            {
                float3 dir = normalize(input.directionOS);
                float height = saturate(dir.y);
                float3 moonDir = normalize(_MoonDirection.xyz);
                float moon = distance(dir, moonDir);
                half3 color = lerp(half3(.067,.093,.129),half3(.012,.019,.040),pow(height,.64));
                color += half3(.085,.086,.083) * exp(-moon*9.0);
                float2 sheet = dir.xz / max(.12, dir.y + .22);
                float2 flow = float2(sheet.x * 2.6 + 7.0, sheet.y * 5.5 - 2.0);
                float density = Noise(flow)*.61 + Noise(flow*2.23)*.27 + Noise(flow*5.4)*.12;
                float clouds = smoothstep(.39,.71,density) * smoothstep(-.03,.12,dir.y);
                float silver = smoothstep(.28,.60,density-Noise(flow+float2(.10,.20))*.24);
                float disc = 1.0 - smoothstep(.015,.017,moon);
                color += half3(.63,.67,.63) * disc * (.77 + .23 * Noise(sheet * 162.0));
                color = lerp(color, half3(.026,.038,.061)+half3(.067,.077,.089)*silver,
                             min(.89,clouds*.88));
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
