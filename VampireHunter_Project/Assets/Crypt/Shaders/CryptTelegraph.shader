Shader "VampireHunter/CryptTelegraph"
{
    Properties
    {
        [HDR] _EdgeColor ("Edge Color", Color) = (2.6, 0.24, 0.08, 1.0)
        [HDR] _FillColor ("Fill Color", Color) = (0.95, 0.05, 0.09, 0.34)
        _Progress ("Charge Progress", Range(0, 1)) = 0.0
        _HalfAngleRad ("Fan Half Angle Rad", Float) = 3.1415926
    }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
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
            float4 _EdgeColor;
            float4 _FillColor;
            float _Progress;
            float _HalfAngleRad;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // uv is mapped in [-1, 1] x [-1, 1] with +Y as forward direction
                float2 p = (input.uv - 0.5) * 2.0;
                float r = length(p);
                if (r > 1.0) discard;

                float angle = atan2(p.x, p.y); // 0 along +Y (forward)
                float absAngle = abs(angle);
                bool isFan = _HalfAngleRad < 3.05;
                if (isFan && absAngle > _HalfAngleRad) discard;

                // Outer crisp rim + fan side borders
                float outerRim = smoothstep(0.055, 0.0, abs(r - 0.965));
                float innerDash = smoothstep(0.025, 0.0, abs(r - 0.88)) * step(0.15, sin(angle * 20.0 + _Time.y * 3.5));
                float sideRim = 0.0;
                if (isFan)
                {
                    float angDist = (_HalfAngleRad - absAngle) * max(r, 0.15);
                    sideRim = smoothstep(0.05, 0.0, angDist);
                }

                // Expanding charge-up wave matching _Progress (0..1)
                float fillZone = smoothstep(_Progress + 0.03, _Progress - 0.08, r);
                float chargeFront = smoothstep(0.06, 0.0, abs(r - _Progress)) * step(0.02, _Progress);

                // Subtle radial hazard chevrons
                float stripes = 0.78 + 0.22 * sin(r * 28.0 - _Time.y * 8.0);
                // Urgent flash in final 25% of windup
                float urgent = smoothstep(0.75, 1.0, _Progress);
                float flash = 1.0 + urgent * (0.45 + 0.45 * sin(_Time.y * 28.0));

                float baseFill = (0.28 + 0.52 * fillZone) * stripes * (0.55 + 0.45 * r);
                float rimMask = saturate(outerRim + sideRim + innerDash * 0.65 + chargeFront * 1.15);

                float3 col = _FillColor.rgb * baseFill + _EdgeColor.rgb * rimMask * flash;
                float alpha = saturate(_FillColor.a * baseFill + _EdgeColor.a * rimMask * (0.85 + 0.15 * urgent));
                alpha *= smoothstep(1.0, 0.975, r);

                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
