// Hardlight/InkOutline: the full-screen ink pass, after InkPoc's (copied; InkPoc stays untouched), with the board's
// line weights: heavy brush silhouettes where depth jumps (things against what is behind them) and fine pen lines
// on interior creases (normal changes on one surface). Lines thin with distance. A deep indigo night sky with a
// low neon haze over the skyline, and a lighter paper than the PoC so the mid-tones stay deep.
// Globals: InkPoc's InkLook (_InkLine, _InkEdge, _InkPaper, colours) plus Hardlight's _HlLine and _HlSky.
Shader "Hardlight/InkOutline"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "HlInkOutline"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            #include "Assets/InkPoc/InkRender/Shaders/InkNoise.hlsl"

            float4 _InkLine;        // x (unused here), y boil 0..1, z boil fps, w line darkness
            float4 _InkEdge;        // x depth sensitivity, y normal sensitivity, z depth threshold, w normal threshold
            float4 _InkLineColor;
            float4 _InkNetLineColor;
            float4 _InkPaper;       // x grain, y paper tint, z fibre, w panel frame px
            float4 _InkPaperColor;
            float4 _InkSkyTop;
            float4 _InkSkyBottom;
            float _InkNetsight;
            float4 _HlLine;         // x silhouette px, y interior px, z interior darkness, w metres where lines start thinning
            float4 _HlSky;          // rgb neon haze over the horizon, a its strength

            float EyeDepth(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }

            // depth jump across a ring of radius r: a silhouette against what is behind
            float DepthEdge(float2 uv, float2 r, float cd)
            {
                float2 o1 = float2(r.x, r.y), o2 = float2(-r.x, r.y);
                float d1 = EyeDepth(uv + o1), d2 = EyeDepth(uv + o2), d3 = EyeDepth(uv - o1), d4 = EyeDepth(uv - o2);
                // the nearer side owns the line, so a thick stroke sits on the object, not on the far wall
                float dz = (max(abs(d1 - d3), abs(d2 - d4))) / max(min(min(d1, d3), min(d2, d4)), 0.5);
                return saturate((dz * _InkEdge.x - _InkEdge.z) * 4);
            }

            float NormalEdge(float2 uv, float2 r)
            {
                float2 o1 = float2(r.x, r.y), o2 = float2(-r.x, r.y);
                float3 n1 = SampleSceneNormals(uv + o1), n2 = SampleSceneNormals(uv + o2);
                float3 n3 = SampleSceneNormals(uv - o1), n4 = SampleSceneNormals(uv - o2);
                float dn = length(n1 - n3) + length(n2 - n4);
                return saturate((dn * _InkEdge.y - _InkEdge.w) * 4);
            }

            half4 frag (Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 px = 1.0 / _ScreenParams.xy;
                float2 pxPos = uv * _ScreenParams.xy;
                float t = floor(_Time.y * _InkLine.z);

                float nA = InkNoise2(pxPos / 38.0 + t * 13.17);
                float nB = InkNoise2(pxPos / 38.0 + t * 7.31 + 19.0);
                float2 jitter = (float2(nA, nB) - 0.5) * 2.0 * _InkLine.y * 1.2 * px;
                float2 suv = uv + jitter;

                float raw = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    bool sky = raw <= 0.000001;
                #else
                    bool sky = raw >= 0.999999;
                #endif
                float cd = EyeDepth(suv);
                // brush pressure: the heavy line swells and thins along its length; both lines thin with distance
                float far = 1.0 / (1.0 + max(0.0, cd - _HlLine.w) / 45.0);
                float press = lerp(1.0, 0.55 + 0.9 * InkNoise2(pxPos / 70.0 + t * 2.3), _InkLine.y);
                float2 rSil = px * max(0.6, _HlLine.x * press * far);
                float2 rIn = px * max(0.5, _HlLine.y * lerp(1.0, far, 0.5));

                float sil = max(DepthEdge(suv, rSil, cd), DepthEdge(suv, rSil * 0.5, cd));
                float inner = NormalEdge(suv, rIn) * _HlLine.z;
                // dry-brush breaks on the fine lines only
                inner *= lerp(1.0, smoothstep(0.12, 0.32, InkNoise2(pxPos / 6.0 + t * 5.0)), 0.45 * _InkLine.y);
                float edge = max(sil, inner);
                edge *= saturate(1.3 - cd / 200.0);

                float3 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
                if (sky)
                {
                    float w = InkFbm2(uv * float2(3.0, 1.6) + float2(0.0, 0.1));
                    float h = saturate(uv.y * 1.25 - 0.1 + (w - 0.5) * 0.45);
                    float3 skyCol = lerp(_InkSkyBottom.rgb, _InkSkyTop.rgb, h);
                    // the city's neon bleeding into low cloud
                    skyCol += _HlSky.rgb * _HlSky.a * pow(saturate(1.0 - h * 1.6), 2.0) * (0.7 + 0.6 * w);
                    float bloomRim = frac(w * 3.0);
                    skyCol *= 1 - 0.14 * smoothstep(0.8, 0.95, bloomRim);
                    col = lerp(skyCol, float3(0, 0, 0), _InkNetsight);
                }

                float3 lineCol = lerp(_InkLineColor.rgb, _InkNetLineColor.rgb, _InkNetsight);
                col = lerp(col, lineCol, edge * _InkLine.w);

                float paperAmt = 1 - 0.75 * _InkNetsight;
                float grain = InkNoise2(pxPos / 1.6) * 0.6 + InkNoise2(pxPos / 4.0) * 0.4;
                float fibre = InkNoise2(float2(pxPos.x / 60.0, pxPos.y / 2.5)) * InkNoise2(pxPos / 25.0);
                float paperMul = 1 - _InkPaper.x * (grain - 0.5) - _InkPaper.z * smoothstep(0.35, 0.6, fibre);
                col *= lerp(1, paperMul, paperAmt);
                col = lerp(col, col * _InkPaperColor.rgb, _InkPaper.y * paperAmt);

                if (_InkPaper.w > 0.5)
                {
                    float2 d2 = min(pxPos, _ScreenParams.xy - pxPos);
                    float d = min(d2.x, d2.y) + (InkNoise2(pxPos / 30.0) - 0.5) * 3.0;
                    float3 paper = _InkPaperColor.rgb * (1 - 0.06 * (grain - 0.5));
                    if (d < _InkPaper.w) col = paper;
                    float border = 1 - smoothstep(2.0, 3.5, abs(d - _InkPaper.w - 1.5));
                    col = lerp(col, _InkLineColor.rgb, border);
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
