// Netsight vision post pass: the full-screen part of the look (transition glitch, subtle scanlines, silhouette edges). Reads camera colour, depth and normals.
// _NW0: x grade (0 keep the scene, 1 everything to dark navy by luminance), y edge lines from depth and normals, z scanlines, w chromatic offset (px)
// _NW1: x sweep band, y sky to navy (0/1), z time, w cover (0..1: the fade in/out, a navy glitch wipe that hides the material swap)
Shader "Hidden/Hardlight/NetsightPost"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off
        Pass
        {
            Name "NetsightPost"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            float4 _NW0, _NW1;
            float EyeD (float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }
            half4 frag (Varyings input) : SV_Target
            {
                float2 uv = input.texcoord, px = _ScreenParams.zw - 1;
                float ca = _NW0.w;
                float3 col;
                col.r = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(ca * px.x, 0)).r;
                col.g = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).g;
                col.b = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv - float2(ca * px.x, 0)).b;
                float d0 = EyeD(uv);
                bool sky = Linear01Depth(SampleSceneDepth(uv), _ZBufferParams) > 0.999;
                float lum = dot(col, float3(0.3, 0.59, 0.11));
                float3 navy = float3(0.02, 0.06, 0.16) * (0.4 + 2.2 * pow(saturate(lum), 0.75)) + float3(0.0, 0.03, 0.06) * lum;
                col = lerp(col, navy, _NW0.x);
                // edges: depth step relative to distance, and normal change (Roberts cross, 1 px)
                float2 o = px;
                float da = EyeD(uv + o), db = EyeD(uv - o), dc = EyeD(uv + float2(o.x, -o.y)), dd = EyeD(uv + float2(-o.x, o.y));
                float de = (abs(da - db) + abs(dc - dd)) / max(d0, 0.5);
                float3 na = SampleSceneNormals(uv + o), nb = SampleSceneNormals(uv - o), nc = SampleSceneNormals(uv + float2(o.x, -o.y)), nd = SampleSceneNormals(uv + float2(-o.x, o.y));
                float ne = length(na - nb) + length(nc - nd);
                float edge = saturate(max(smoothstep(0.04, 0.12, de), smoothstep(0.5, 1.1, ne)));
                edge *= saturate(1.3 - d0 / 200.0);
                float3 cyan = float3(0.27, 0.88, 1.0);
                col += cyan * edge * _NW0.y;
                if (sky && _NW1.y > 0.5) col = lerp(float3(0.01, 0.025, 0.07), float3(0.02, 0.07, 0.16), saturate(1 - uv.y)) * (1 + 0.2 * sin(uv.y * 400));
                // scanlines, one bright band sweeping down every 6 s
                float row = uv.y * _ScreenParams.y;
                col *= 1 - _NW0.z * 0.35 * (0.5 + 0.5 * sin(row * 2.2));
                float ph = frac(_NW1.z / 6.0);
                float band = exp(-pow((1 - uv.y - ph) * 14.0, 2.0));
                col += cyan * band * 0.08 * _NW1.x;
                col += float3(0, 0.02, 0.04) * _NW0.z * step(0.5, frac(_NW1.z * 8 + uv.y * 3)) * 0.2;
                float cover = _NW1.w;   // transition: navy with horizontal tears
                if (cover > 0.001)
                {
                    float tear = step(0.5, frac(sin(floor(uv.y * 40.0 + _NW1.z * 30.0) * 91.7) * 437.5));
                    float3 nv = float3(0.02, 0.07, 0.16) + cyan * 0.25 * tear * cover;
                    col = lerp(col, nv, saturate(cover));
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
