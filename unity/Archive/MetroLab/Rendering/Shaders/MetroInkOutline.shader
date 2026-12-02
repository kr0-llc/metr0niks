// MetroLab/InkOutline: Metro Lab's full-screen ink pass.
//  1. Sobel outline on normals plus a depth second-difference (the slope-proof cousin of Sobel on depth). Width is
//     in pixels at 1080p, thick near and thin far, from steady taps: nothing boils or shimmers.
//  2. Pigment pooling: the rim of a nearer surface and every crease darkens a few pixels inwards, like wash drying.
//  3. Indigo night haze that thickens with distance and height, a watercolour sky, cream paper grain.
// Globals come from MetroInkLook.
Shader "MetroLab/InkOutline"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "MetroInkOutline"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            #include "MetroInkNoise.hlsl"

            float4 _MLine;        // x width near px, y width far px, z thin from m, w thin to m
            float4 _MEdge;        // x depth threshold (relative), y normal low, z normal high
            float4 _MLineColor;
            float4 _MPool;        // x amount, y width px
            float4 _MPaper;       // x grain, y tint
            float4 _MPaperColor;
            float4 _MHazeLow, _MHazeHigh;
            float4 _MHaze;        // x per metre, y height gain, z height metres
            float4 _MSkyTop, _MSkyBottom;

            float Z(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }

            half4 frag (Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 px = rcp(_ScreenParams.xy);
                float2 pxPos = uv * _ScreenParams.xy;
                float scale = _ScreenParams.y / 1080.0;

                float raw = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    bool sky = raw <= 0.000001;
                #else
                    bool sky = raw >= 0.999999;
                #endif
                float z0 = LinearEyeDepth(raw, _ZBufferParams);
                float3 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;

                float3 wp = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
                float height = sky ? 0.4 : saturate(wp.y / _MHaze.z);
                float3 hazeCol = lerp(_MHazeLow.rgb, _MHazeHigh.rgb, height);
                float hz = 0;
                if (sky)
                {
                    float w = InkFbm2(uv * float2(3.0, 1.6) + float2(0.0, 0.1));
                    col = lerp(_MSkyBottom.rgb, _MSkyTop.rgb, saturate(uv.y * 1.3 - 0.15 + (w - 0.5) * 0.5));
                    col *= 1 - 0.12 * smoothstep(0.8, 0.95, frac(w * 3.0));
                }
                else
                {
                    float dist = length(wp - _WorldSpaceCameraPos);
                    hz = 1 - exp(-dist * _MHaze.x * (1 + _MHaze.y * height));
                    col = lerp(col, hazeCol, saturate(hz));
                }

                // ---- ink outline: width in px, thick near, thin far
                float zc = sky ? 4000.0 : z0;
                float thin = smoothstep(_MLine.z, _MLine.w, zc);
                float wpx = lerp(_MLine.x, _MLine.y, thin) * scale;
                float r = max(1.0, ceil(wpx * 0.5 - 0.01));
                float cover = saturate(wpx / (2.0 * r) * 1.35);
                float2 o = px * r;

                float dW = Z(uv + float2(-o.x, 0)), dE = Z(uv + float2(o.x, 0)), dN = Z(uv + float2(0, o.y)), dS = Z(uv + float2(0, -o.y));
                float dNW = Z(uv + float2(-o.x, o.y)), dNE = Z(uv + float2(o.x, o.y)), dSW = Z(uv + float2(-o.x, -o.y)), dSE = Z(uv + float2(o.x, -o.y));
                float s = max(max(abs(dW + dE - 2 * z0), abs(dN + dS - 2 * z0)), max(abs(dNW + dSE - 2 * z0), abs(dNE + dSW - 2 * z0)));
                float depthEdge = smoothstep(_MEdge.x, _MEdge.x * 3.0, s / max(z0, 0.5));

                float3 nW = SampleSceneNormals(uv + float2(-o.x, 0)), nE = SampleSceneNormals(uv + float2(o.x, 0));
                float3 nN = SampleSceneNormals(uv + float2(0, o.y)), nS = SampleSceneNormals(uv + float2(0, -o.y));
                float3 nNW = SampleSceneNormals(uv + float2(-o.x, o.y)), nNE = SampleSceneNormals(uv + float2(o.x, o.y));
                float3 nSW = SampleSceneNormals(uv + float2(-o.x, -o.y)), nSE = SampleSceneNormals(uv + float2(o.x, -o.y));
                float3 gx = (nNE + 2 * nE + nSE) - (nNW + 2 * nW + nSW);
                float3 gy = (nNW + 2 * nN + nNE) - (nSW + 2 * nS + nSE);
                float normalEdge = smoothstep(_MEdge.y, _MEdge.z, sqrt(dot(gx, gx) + dot(gy, gy)) * 0.25);
                float edge = max(depthEdge, normalEdge) * cover;

                // ---- pigment pooling: darker just inside the rim of a nearer surface and at creases
                if (!sky && _MPool.x > 0)
                {
                    float R = lerp(_MPool.y, 1.5, thin) * scale;
                    float2 q = px * R;
                    float zN = Z(uv + float2(0, q.y)), zS = Z(uv + float2(0, -q.y)), zW = Z(uv + float2(-q.x, 0)), zE = Z(uv + float2(q.x, 0));
                    float nearer = saturate(((zN + zS + zW + zE) * 0.25 - z0) / max(z0, 0.5) * 10.0);
                    float3 mN = SampleSceneNormals(uv + float2(0, q.y)) + SampleSceneNormals(uv + float2(0, -q.y))
                              + SampleSceneNormals(uv + float2(-q.x, 0)) + SampleSceneNormals(uv + float2(q.x, 0));
                    float3 n0 = SampleSceneNormals(uv);
                    float crease = saturate((1.0 - dot(normalize(mN + 1e-4), n0)) * 3.0);
                    float p = saturate(max(nearer, crease * 0.7)) * _MPool.x * (0.7 + 0.5 * InkNoise2(pxPos / 23.0));
                    col *= lerp(float3(1, 1, 1), float3(0.62, 0.6, 0.8), p);
                }

                float3 lineCol = lerp(_MLineColor.rgb, hazeCol * 0.4, saturate(hz) * 0.35);
                col = lerp(col, lineCol, edge);

                // ---- paper: cream tint and fine grain, static in screen space
                float grain = InkNoise2(pxPos / 1.6) * 0.6 + InkNoise2(pxPos / 4.0) * 0.4;
                col *= 1 - _MPaper.x * (grain - 0.5);
                col = lerp(col, col * _MPaperColor.rgb, _MPaper.y);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
