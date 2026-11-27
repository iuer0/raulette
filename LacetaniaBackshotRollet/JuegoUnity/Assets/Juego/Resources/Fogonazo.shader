Shader "Raulette/Fogonazo"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend One One, Zero One
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2 - 1;
                float radius = length(p);
                float lobes = .78 + .17 * cos(5 * atan2(p.y, p.x + .0001));
                float shape = 1 - smoothstep(.18, lobes, radius);
                float core = 1 - smoothstep(0, .37, radius);
                half3 warm = lerp(half3(1.8, .46, .07), half3(3, 2, .8), core);
                return half4(warm * shape * input.color.a, 0);
            }
            ENDHLSL
        }
    }
}
