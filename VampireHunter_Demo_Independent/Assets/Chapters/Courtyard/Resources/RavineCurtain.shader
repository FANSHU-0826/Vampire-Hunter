Shader "Courtyard/RavineCurtain"
{
    Properties { _Color("Water tint",Color)=(.57,.77,.84,.46) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                output.uv=input.uv;
                return output;
            }

            half4 frag(Varyings input):SV_Target
            {
                float x=input.uv.x;
                float y=input.uv.y;
                float flow=y+_Time.y*.74;
                float channel=sin(x*161+sin(x*33)*2+flow*8)*.5+.5;
                float sheets=sin(x*47+sin(flow*11)*.8)*.5+.5;
                float beads=sin(flow*61+x*53)*.5+.5;
                float edge=smoothstep(0,.16,x)*smoothstep(0,.16,1-x);
                float opacity=edge*smoothstep(0,.11,y)*smoothstep(0,.06,1-y)*(.22+.44*channel+.23*sheets+.12*beads);
                return half4(_Color.rgb*(.78+.31*sheets+.16*beads),opacity*_Color.a);
            }
            ENDHLSL
        }
    }
}
