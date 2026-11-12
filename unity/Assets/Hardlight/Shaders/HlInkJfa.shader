// Hardlight/InkJfa: the actor silhouette for ink look v2 (finding 1 of feedback/synthetic/tech-artist/2026-11-04-ink-look-review.md),
// after Ben Golus' jump flood outlines. Hardlight.InkKit.InkJumpFlood records the passes:
//   0 ActorMask: drawn as an override material on the renderers in the actor rendering layer; 1 where an actor is visible
//      (a wall in front of it, nearer in the camera depth, cuts it out)
//   3 EnemyMask: the same, drawn second over the enemy rendering layer with 0.6 in the mask, so enemies can carry a thinner line
//   1 JfaInit: mask -> the pixel position of every mask pixel, -1 elsewhere (an enemy seed is nudged +0.25 px in x: frac(x) .75, not .5)
//   2 JfaStep: one flood step at _HlJfaStep pixels; run with steps N, N/2, ... 1
// The composite (the constant-width line) is in Hardlight/InkOutline. Look only; no rule reads any of it.
Shader "Hardlight/InkJfa"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ActorMask"
            ZWrite Off ZTest Always Cull Back Blend Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float sceneEye = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float fragEye = LinearEyeDepth(i.positionCS.z, _ZBufferParams);
                // the actor itself is in the depth texture, so only something nearer (a wall, a pillar) cuts it
                clip(sceneEye + 0.3 + 0.01 * fragEye - fragEye);
                return half4(1, 0, 0, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "JfaInit"
            ZWrite Off ZTest Always Cull Off Blend Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 frag (Varyings input) : SV_Target
            {
                float m = LOAD_TEXTURE2D_X(_BlitTexture, int2(input.positionCS.xy)).r;
                float2 at = input.positionCS.xy + float2(m < 0.8 ? 0.25 : 0.0, 0.0);   // 0.6 = enemy, 1 = mech
                return m > 0.3 ? float4(at, 0, 1) : float4(-1, -1, 0, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "JfaStep"
            ZWrite Off ZTest Always Cull Off Blend Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 _HlJfaSize;   // the field's size: w, h, 1/w, 1/h
            float _HlJfaStep;    // this step's reach in pixels

            float4 frag (Varyings input) : SV_Target
            {
                int2 p = int2(input.positionCS.xy);
                int2 maxP = int2(_HlJfaSize.xy) - 1;
                int s = (int)_HlJfaStep;
                float best = 1e20;
                float2 bestSeed = float2(-1, -1);
                [unroll] for (int y = -1; y <= 1; y++)
                {
                    [unroll] for (int x = -1; x <= 1; x++)
                    {
                        int2 q = clamp(p + int2(x, y) * s, int2(0, 0), maxP);
                        float2 seed = LOAD_TEXTURE2D_X(_BlitTexture, q).rg;
                        if (seed.x >= 0.0)
                        {
                            float2 d = seed - input.positionCS.xy;
                            float dd = dot(d, d);
                            if (dd < best) { best = dd; bestSeed = seed; }
                        }
                    }
                }
                return float4(bestSeed, 0, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "EnemyMask"
            ZWrite Off ZTest Always Cull Back Blend Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float sceneEye = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float fragEye = LinearEyeDepth(i.positionCS.z, _ZBufferParams);
                // the actor itself is in the depth texture, so only something nearer (a wall, a pillar) cuts it
                clip(sceneEye + 0.3 + 0.01 * fragEye - fragEye);
                return half4(0.6, 0, 0, 1);
            }
            ENDHLSL
        }
    }
}
