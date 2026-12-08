Shader "VampireHunter/CryptRitualCircle"
{
    Properties
    {
        [HDR] _MainColor ("Rune Color", Color) = (2.1, 0.12, 0.24, 0.92)
        [HDR] _AccentColor ("Accent Glow", Color) = (0.85, 0.04, 0.14, 0.35)
        _Speed ("Rotation Speed", Float) = 0.22
        _Pulse ("Pulse Strength", Range(0, 1)) = 0.32
        _RingCount ("Ring Density", Float) = 1.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
            float4 _MainColor;
            float4 _AccentColor;
            float _Speed;
            float _Pulse;
            float _RingCount;
            CBUFFER_END

            float RingLine(float r, float radius, float width)
            {
                return smoothstep(width, 0.0, abs(r - radius));
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 p = (input.uv - 0.5) * 2.0;
                float r = length(p);
                if (r > 1.0) discard;

                float angle = atan2(p.y, p.x);
                float t = _Time.y;

                // Delicate carved gothic rings (thin & refined so combat telegraphs pop clearly above them)
                float outerRing = RingLine(r, 0.955, 0.009) + RingLine(r, 0.90, 0.006) * 0.65;
                float midRing = RingLine(r, 0.72, 0.008) + RingLine(r, 0.68, 0.005) * 0.55;
                float innerRing = RingLine(r, 0.34, 0.007) * 0.65;

                // Fine arcane ticks between 0.90 and 0.955
                float aOuter = angle + t * _Speed;
                float runeBandOuter = smoothstep(0.902, 0.912, r) * (1.0 - smoothstep(0.945, 0.953, r));
                float runeTicks = smoothstep(0.55, 0.78, sin(aOuter * 36.0)) * smoothstep(-0.1, 0.3, cos(aOuter * 12.0 + 0.5));
                float outerRunes = runeBandOuter * runeTicks * 0.75;

                // Counter-rotating inner gothic notches between 0.68 and 0.72
                float aInner = angle - t * _Speed * 1.4;
                float runeBandInner = smoothstep(0.682, 0.69, r) * (1.0 - smoothstep(0.712, 0.72, r));
                float innerSegments = smoothstep(0.45, 0.72, sin(aInner * 18.0));
                float innerRunes = runeBandInner * innerSegments * 0.65;

                // Subtle 6-pointed ritual geometry lines
                float spokeWave = pow(saturate(abs(cos(angle * 3.0 + t * _Speed * 0.3))), 64.0);
                float spokes = spokeWave * smoothstep(0.34, 0.38, r) * (1.0 - smoothstep(0.88, 0.91, r)) * 0.42;

                // Organic weathered stone break-up so lines feel etched into masonry rather than flat neon
                float weather = 0.65 + 0.35 * sin(p.x * 23.0 + sin(p.y * 19.0) * 1.8);

                // Subtle mist glow
                float ambientFill = pow(saturate(1.0 - r), 2.0) * 0.14 + RingLine(r, 0.925, 0.06) * 0.12;

                float sweep = pow(saturate(sin(r * 5.0 - t * 2.1)), 5.0);
                float pulse = 1.0 - _Pulse + _Pulse * (0.68 + 0.32 * sin(t * 2.0) + 0.45 * sweep);

                float lineMask = saturate((outerRing + midRing + innerRing + outerRunes + innerRunes + spokes) * weather);
                float3 col = _AccentColor.rgb * ambientFill + _MainColor.rgb * lineMask * pulse;
                float alpha = saturate(ambientFill * _AccentColor.a + lineMask * _MainColor.a);
                alpha *= smoothstep(1.0, 0.96, r);

                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
