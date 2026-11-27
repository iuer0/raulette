Shader "Raulette/Retro"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float Noise(float2 p)
            {
                return frac(52.9829189 * frac(dot(p, float2(.06711056, .00583715))));
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float2 grid = float2(_ScreenParams.x / _ScreenParams.y, 1) * 420;
                float2 pixel = floor(uv * grid);
                float2 snapped = (pixel + .5) / grid;
                // A fraction of a pixel of unstable raster alignment, confined to the world.
                snapped.x += sin(floor(_Time.y * 7) * 1.71 + floor(pixel.y / 28)) * .13 / grid.x;
                float3 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, lerp(uv, snapped, .8)).rgb;
                float luminance = dot(color, float3(.2126, .7152, .0722));
                color = lerp(luminance.xxx, color, .90);
                float distance = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float background = smoothstep(1.45, 5.2, distance);
                // Additive sparks have no depth of their own. Keep their hot highlights
                // legible when the opaque surface behind them is in shadow.
                float hot = smoothstep(.46, .92, color.r) * smoothstep(.15, .48, color.r - color.b);
                background *= 1 - .82 * hot;
                // Cool separation in the distant mids, with no artificial lift in black.
                color *= lerp(float3(1.045, 1.00, .93), float3(.46, .50, .54), background);
                float grain = Noise(pixel) - .5;
                grain = .76 * grain + .24 * (Noise(pixel + floor(_Time.y * 8) * float2(19, 7)) - .5);
                float strength = .017 * smoothstep(.035, .26, luminance) * (1 - .50 * saturate(luminance));
                color += grain * strength * lerp(1, .36, background);
                float2 edge = uv - .5;
                color *= 1 - .54 * dot(edge, edge);
                return half4(max(0, color), 1);
            }
            ENDHLSL
        }
    }
}
