// InkOutline: the full-screen ink pass. Depth + normals edge detection drawn as wobbly, boiling pen lines,
// a watercolour night sky where nothing was drawn, cream paper grain over everything, and an optional
// comic-panel frame. In Netsight the lines turn cyan on black. Globals come from InkLook.
Shader "Hardlight/Kit/InkOutline"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "InkOutline"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            #include "InkNoise.hlsl"

            float4 _InkLine;        // x width px, y boil 0..1, z boil fps, w line darkness 0..1
            float4 _InkEdge;        // x depth sensitivity, y normal sensitivity, z depth threshold, w normal threshold
            float4 _InkLineColor;
            float4 _InkNetLineColor;
            float4 _InkPaper;       // x grain, y paper tint amount, z fibre amount, w panel frame px (0 = off)
            float4 _InkPaperColor;
            float4 _InkSkyTop;
            float4 _InkSkyBottom;
            float _InkNetsight;

            float EyeDepth(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }

            // edge strength at uv for a ring of radius r (in uv units)
            float Edge(float2 uv, float2 r, float centreDepth)
            {
                float2 o1 = float2( r.x,  r.y), o2 = float2(-r.x,  r.y);
                float d1 = EyeDepth(uv + o1), d2 = EyeDepth(uv + o2), d3 = EyeDepth(uv - o1), d4 = EyeDepth(uv - o2);
                float dz = (abs(d1 - d3) + abs(d2 - d4)) / max(centreDepth, 0.5);
                float3 n1 = SampleSceneNormals(uv + o1), n2 = SampleSceneNormals(uv + o2);
                float3 n3 = SampleSceneNormals(uv - o1), n4 = SampleSceneNormals(uv - o2);
                float dn = length(n1 - n3) + length(n2 - n4);
                float e = max((dz * _InkEdge.x - _InkEdge.z), (dn * _InkEdge.y - _InkEdge.w));
                return saturate(e * 4);
            }

            half4 frag (Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 px = 1.0 / _ScreenParams.xy;
                float2 pxPos = uv * _ScreenParams.xy;
                float t = floor(_Time.y * _InkLine.z);             // line boil steps a few times a second, like redrawn frames

                // boil: lines shift and swell with stepped noise so they read as hand-inked, frame by frame
                float nA = InkNoise2(pxPos / 38.0 + t * 13.17);
                float nB = InkNoise2(pxPos / 38.0 + t * 7.31 + 19.0);
                float2 jitter = (float2(nA, nB) - 0.5) * 2.0 * _InkLine.y * 1.4 * px;
                float widthMul = lerp(1.0, 0.45 + 1.1 * InkNoise2(pxPos / 90.0 + t * 3.1), _InkLine.y);
                float2 r = px * max(0.5, _InkLine.x * widthMul);
                float2 suv = uv + jitter;

                float raw = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    bool sky = raw <= 0.000001;
                #else
                    bool sky = raw >= 0.999999;
                #endif
                float cd = EyeDepth(suv);
                float edge = Edge(suv, r, cd);
                // a thinner inner pass catches small creases; dry-brush breaks thin the line in places
                edge = max(edge, Edge(suv, r * 0.5, cd) * 0.8);
                edge *= lerp(1.0, smoothstep(0.12, 0.32, InkNoise2(pxPos / 7.0 + t * 5.0)), 0.35 * _InkLine.y);
                // fade lines into the night haze far away so the city doesn't turn into scribble
                edge *= saturate(1.25 - cd / 140.0);

                float3 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
                if (sky)
                {
                    float w = InkFbm2(uv * float2(3.0, 1.6) + float2(0.0, 0.1));
                    float3 skyCol = lerp(_InkSkyBottom.rgb, _InkSkyTop.rgb, saturate(uv.y * 1.3 - 0.15 + (w - 0.5) * 0.5));
                    float bloomRim = frac(w * 3.0);
                    skyCol *= 1 - 0.12 * smoothstep(0.8, 0.95, bloomRim);
                    col = lerp(skyCol, float3(0, 0, 0), _InkNetsight);
                }

                float3 lineCol = lerp(_InkLineColor.rgb, _InkNetLineColor.rgb, _InkNetsight);
                col = lerp(col, lineCol, edge * _InkLine.w);

                // paper: cream tint, fine grain, and long fibres; lighter in Netsight so the hologram stays clean
                float paperAmt = 1 - 0.75 * _InkNetsight;
                float grain = InkNoise2(pxPos / 1.6) * 0.6 + InkNoise2(pxPos / 4.0) * 0.4;
                float fibre = InkNoise2(float2(pxPos.x / 60.0, pxPos.y / 2.5)) * InkNoise2(pxPos / 25.0);
                float paperMul = 1 - _InkPaper.x * (grain - 0.5) - _InkPaper.z * smoothstep(0.35, 0.6, fibre);
                col *= lerp(1, paperMul, paperAmt);
                col = lerp(col, col * _InkPaperColor.rgb, _InkPaper.y * paperAmt);

                // comic-panel frame: cream margin and a rough black border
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
