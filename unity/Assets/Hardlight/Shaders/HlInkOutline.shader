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
            #include "Assets/Hardlight/Ink/Shaders/InkNoise.hlsl"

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
            float4 _HlGrade;        // x S-curve, y saturation, z gain, w lift (perceptual space)
            float4 _HlHatch;        // x hatch starts below this perceptual luma, y fully dark below, z strength
            float4 _HlSky;          // rgb neon haze over the horizon, a its strength

            float EyeDepth(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }

            // depth jump across a ring of radius r: a silhouette against what is behind
            float DepthEdge(float2 uv, float2 r, float cd, float thr)
            {
                float2 o1 = float2(r.x, r.y), o2 = float2(-r.x, r.y);
                float d1 = EyeDepth(uv + o1), d2 = EyeDepth(uv + o2), d3 = EyeDepth(uv - o1), d4 = EyeDepth(uv - o2);
                // the nearer side owns the line, so a thick stroke sits on the object, not on the far wall
                float dz = (max(abs(d1 - d3), abs(d2 - d4))) / max(min(min(d1, d3), min(d2, d4)), 0.5);
                return saturate((dz * _InkEdge.x - thr) * 4);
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
                float2 suv0 = uv;

                float raw = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    bool sky = raw <= 0.000001;
                #else
                    bool sky = raw >= 0.999999;
                #endif
                float cd0 = EyeDepth(suv0);
                // distance taper (QA fix round 1, kr0: far enemies vanished under thick lines and the far end flickered): past FarStart metres the
                // brush thins to a 1 px line over FarSpan, the boil and dry-brush noise settle, the pen creases fade out, and the depth threshold rises
                // so oblique ground and walls stop shimmering
                float taper = saturate((cd0 - 40.0) / 160.0);
                float2 jitter = (float2(nA, nB) - 0.5) * 2.0 * _InkLine.y * 1.2 * px * (1.0 - taper);
                float2 suv = uv + jitter;
                float cd = EyeDepth(suv);
                // brush pressure: the heavy line swells and thins along its length; both lines thin with distance
                float far = lerp(max(0.72, 1.0 / (1.0 + max(0.0, cd - _HlLine.w) / 160.0)), 0.0, taper);   // look 3 kept it near full width; the taper now takes it to the 1 px floor
                float press = lerp(1.0, 0.45 + 1.25 * InkNoise2(pxPos / 55.0 + t * 2.3), _InkLine.y * (1.0 - taper));
                float2 rSil = px * max(1.0, _HlLine.x * press * far);
                float2 rIn = px * max(0.5, _HlLine.y * lerp(1.0, far, 0.5));
                float thr = _InkEdge.z * lerp(1.0, 2.5, taper);

                float sil = max(DepthEdge(suv, rSil, cd, thr), max(DepthEdge(suv, rSil * 0.5, cd, thr), DepthEdge(suv, rSil * 1.6, cd, thr) * 0.85));
                // dry brush: the thick stroke breaks into bristle streaks where the pressure is light
                sil *= lerp(1.0, smoothstep(0.06, 0.28, InkNoise2(float2(pxPos.x / 3.0, pxPos.y / 9.0) + t * 3.1)), 0.3 * _InkLine.y * (1.0 - taper) * saturate(2.0 - press));
                float inner = NormalEdge(suv, rIn) * _HlLine.z * (1.0 - smoothstep(30.0, 90.0, cd));   // no pen creases beyond about 90 m
                // dry-brush breaks on the fine lines only
                inner *= lerp(1.0, smoothstep(0.12, 0.32, InkNoise2(pxPos / 6.0 + t * 5.0)), 0.45 * _InkLine.y * (1.0 - taper));
                float edge = saturate(max(sil, inner) * 1.15);
                edge *= saturate(1.6 - cd / 420.0);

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

                if (!sky)
                {
                    // look 4: graded in perceptual (gamma) space, so the thresholds mean what they say. The board is a quiet slate:
                    // mid values, muted colour, near-black ink only in lines and the deepest recesses (HlGrade knobs below).
                    float3 pc = pow(max(col, 0.0), 0.4545);
                    float plum = dot(pc, float3(0.299, 0.587, 0.114));
                    pc = lerp(pc, smoothstep(0.0, 1.0, pc), _HlGrade.x);                 // S-curve amount
                    pc = lerp(plum.xxx, pc, _HlGrade.y);                                   // saturation
                    pc = lerp(pc, pc * float3(0.9, 0.94, 1.06), smoothstep(0.4, 0.0, plum) * 0.45);   // darks lean slate-blue
                    pc = lerp(pc, pc * float3(1.06, 1.02, 0.94), smoothstep(0.55, 0.95, plum) * 0.5); // lights lean cream
                    pc = pc * _HlGrade.z + _HlGrade.w;                                     // gain, lift
                    pc *= 1.0 - 0.22 * smoothstep(0.6, 1.0, pc);                           // the boards have no pure white: a soft shoulder
                    // hatching in the deepest shadows only: pen strokes in screen space
                    float dark = smoothstep(_HlHatch.x, _HlHatch.y, plum) * (1.0 - _InkNetsight);
                    float hs = 7.0 + 3.0 * step(plum, 0.18);
                    float hd = (pxPos.x + pxPos.y) / hs + InkNoise2(pxPos / 31.0 + t * 1.7) * 1.4;
                    float stroke = 1.0 - smoothstep(0.16, 0.30, abs(frac(hd) - 0.5) * 2.0);
                    float cross = 1.0 - smoothstep(0.14, 0.26, abs(frac((pxPos.x - pxPos.y) / (hs * 1.3) + 0.37) - 0.5) * 2.0);
                    float hh = max(stroke, cross * step(plum, _HlHatch.y + 0.04));
                    pc = lerp(pc, pow(_InkLineColor.rgb, 0.4545) * 1.4, hh * dark * _HlHatch.z * saturate(1.6 - cd / 140.0));
                    col = pow(max(pc, 0.0), 2.2);
                }
                else
                {
                    // layered towers behind the street: two skyline bands, the far one hazed, the near one dark with lit windows
                    float3 wpos = ComputeWorldSpacePosition(uv, UNITY_NEAR_CLIP_VALUE, UNITY_MATRIX_I_VP);
                    float3 dir = normalize(wpos - _WorldSpaceCameraPos);
                    float az = atan2(dir.x, dir.z);
                    float el = dir.y;
                    float3 hazeCol = lerp(_InkSkyBottom.rgb, _HlSky.rgb, 0.35);
                    float colF = floor(az * 22.0), colN = floor(az * 41.0 + 7.0);
                    float hF = 0.07 + 0.16 * InkNoise2(float2(colF, 3.0)) + 0.10 * step(0.82, InkNoise2(float2(colF, 9.0)));
                    float hN = 0.025 + 0.12 * InkNoise2(float2(colN, 5.0)) + 0.07 * step(0.8, InkNoise2(float2(colN, 1.0)));
                    float colM = floor(az * 31.0 + 3.0);
                    float hM = 0.045 + 0.15 * InkNoise2(float2(colM, 7.0)) + 0.08 * step(0.85, InkNoise2(float2(colM, 2.0)));
                    float midB = step(el, hM) * step(0.0, el + 0.05);
                    float far = step(el, hF) * step(0.0, el + 0.05);
                    float nearB = step(el, hN) * step(0.0, el + 0.05);
                    col = lerp(col, lerp(hazeCol, _InkSkyTop.rgb, 0.3) * 0.86, far * (1.0 - _InkNetsight));                               // far band: pale haze
                    col = lerp(col, lerp(hazeCol, _InkSkyTop.rgb, 0.6) * 0.62 * float3(1.04, 0.97, 1.0), midB * (1.0 - _InkNetsight));    // mid band: a step darker, a touch of mauve between the bands
                    float3 nearCol = _InkLineColor.rgb * 2.5 + _InkSkyTop.rgb * 0.5;
                    col = lerp(col, nearCol, nearB * (1.0 - _InkNetsight));
                    // look 7: ink on the rooflines, a window grid with dark mullions on the mid band, a slow cloud wash across the haze
                    float ew = 0.0045;
                    float lnN = (1.0 - step(el, hN - ew)) * nearB;
                    float lnM = (1.0 - step(el, hM - ew * 0.8)) * midB * (1.0 - nearB);
                    float lnF = (1.0 - step(el, hF - ew * 0.6)) * far * (1.0 - midB) * 0.5;
                    col = lerp(col, _InkLineColor.rgb * 1.6, saturate(lnN + lnM * 0.8 + lnF) * (1.0 - _InkNetsight));
                    float2 mw = float2(az * 31.0 * 7.0, el * 150.0);
                    float2 mcell = floor(mw);
                    float mlit = step(0.82, InkNoise2(mcell * 1.71 + 2.0)) * step(0.3, frac(mw.x)) * step(0.3, frac(mw.y)) * midB * (1.0 - nearB);
                    col = lerp(col, lerp(float3(1.0, 0.8, 0.6), float3(0.5, 0.85, 1.0), step(0.5, InkNoise2(mcell + 5.0))) * 0.8, mlit * 0.65 * (1.0 - _InkNetsight));
                    col *= 1.0 - 0.06 * step(0.5, frac(el * 90.0 + InkNoise2(float2(az * 6.0, 1.0)) * 3.0)) * (1.0 - nearB);
                    float2 wc = float2(az * 41.0 * 9.0, el * 190.0);
                    float2 cell = floor(wc);
                    float lit = step(0.9, InkNoise2(cell * 1.37 + 4.0)) * step(0.35, frac(wc.x)) * step(0.35, frac(wc.y));
                    float3 winCol = lerp(float3(1.0, 0.82, 0.55), lerp(float3(1.0, 0.31, 0.6), float3(0.27, 0.88, 1.0), step(0.5, InkNoise2(cell + 9.0))), step(0.5, InkNoise2(cell * 0.7 + 2.0)));
                    col = lerp(col, winCol, lit * nearB * (1.0 - _InkNetsight) * 0.9);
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
