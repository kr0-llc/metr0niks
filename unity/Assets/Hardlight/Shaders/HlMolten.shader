// Hardlight/Molten: the Foundry's molten light under `look smog` (F3, tech-artist 2026-11-24, feedback/synthetic/tech-artist/2026-11-24-foundry-megafactory-look.md
// P3; HlMoltenGlow). ONE mesh, one transparent draw, four flat quad kinds told apart by uv1.x:
//   0 pool    a soft, flat, unrimmed ellipse laid on the street under a real slag hazard (never a rim: the hazard keeps its own outline)
//   1 shaft   a flat sodium trapezoid card hung in open air, faded by view angle so it never goes edge-on, and by distance to the lens
//   2 face    a hot face (vat mouth, tap hole, slag crust, ladle lip): two flat bands, a white-yellow core in an orange band (uv1.y = the corner exponent)
//   4 glow    a hot face that stands up and turns to the lens about the vertical (a ladle mouth seen over its rim: the lower half hides behind the rim)
//   3 pour    a stream: yaw-billboarded about the vertical, two bands across, bright streaks scrolling down on the sim clock _HlSkyT
// Premultiplied alpha (Blend One OneMinusSrcAlpha) with an additive share, so a core is HDR and the bloom catches it. Drawn by HlMoltenPass AFTER the
// ink pass (the ink pass paints every pixel with no depth as sky, which would erase a card against the sky) and before the post stack, so the bloom
// still catches it; it tests the camera depth itself (ZTest Always, a soft edge where scene geometry stands in front), like the street fog's glow.
// Colours come from the material as linear values (HlMoltenGlow.MakeMaterial).
Shader "Hardlight/Molten"
{
    Properties
    {
        _MoltenCore ("Core (linear)", Color) = (1, 0.63, 0.25, 1)
        _MoltenBand ("Band (linear)", Color) = (1, 0.19, 0.013, 1)
        _MoltenShaft ("Shaft tint (linear)", Color) = (1, 0.45, 0.1, 1)
        _MoltenGain ("Gain: x core, y band, z pool cover, w shaft cover", Vector) = (2.2, 1.3, 0.5, 0.3)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
        Pass
        {
            Name "Molten"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MoltenCore;
                float4 _MoltenBand;
                float4 _MoltenShaft;
                float4 _MoltenGain;
            CBUFFER_END
            float _HlSkyT;   // the sim Tick / 60 (HlLook): photo mode and a paused raid freeze it, both co-op machines show the same pour

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 k : TEXCOORD1; float3 positionWS : TEXCOORD2; float3 normalWS : TEXCOORD3; float4 color : COLOR; float eye : TEXCOORD4; };

            Varyings vert (Attributes i)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                if (abs(i.uv1.x - 3.0) < 0.5)
                {
                    // the pour: widen along the camera's right, flattened to the horizontal, so the stream is always seen face on
                    float3 r = float3(UNITY_MATRIX_V[0].x, 0.0, UNITY_MATRIX_V[0].z);
                    r = r / max(length(r), 1e-4);
                    ws += r * (i.uv.x * i.uv1.y);
                }
                else if (abs(i.uv1.x - 4.0) < 0.5)
                {
                    // a hot glow over a ladle's mouth: a card about the vertical, facing the lens, uv1.z half width and uv1.w half height
                    float3 r = float3(UNITY_MATRIX_V[0].x, 0.0, UNITY_MATRIX_V[0].z);
                    r = r / max(length(r), 1e-4);
                    ws += r * (i.uv.x * i.uv1.z) + float3(0.0, i.uv.y * i.uv1.w, 0.0);
                }
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = i.uv; o.k = i.uv1; o.color = i.color;
                o.eye = -TransformWorldToView(ws).z;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float kind = i.k.x;
                float seed = i.color.g;                  // a per-quad phase 0..1
                float cover = i.color.a;                 // the quad's share (0..1), 0 hides it (a hazard that has fired)
                float3 core = _MoltenCore.rgb * _MoltenGain.x, band = _MoltenBand.rgb * _MoltenGain.y;
                float3 rgb; float a;
                // behind a wall or a roof: gone, with a soft edge (and 0.5 m of give, so a pool lying on the street is not cut by the street itself)
                float sceneEye = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)), _ZBufferParams);
                float occ = saturate((sceneEye - i.eye + 0.5) / 1.0);
                if (kind < 0.5)
                {
                    // pool: soft and flat, no rim, a slow breath
                    float d = length(i.uv);
                    float f = saturate(1.0 - d); f *= f;
                    float breath = 0.93 + 0.07 * sin(_HlSkyT * 0.9 + seed * 6.2831853);
                    float3 c = lerp(core, band, smoothstep(0.05, 0.75, d));
                    a = f * _MoltenGain.z * cover * breath;
                    rgb = c * a; a *= 0.55;
                }
                else if (kind < 1.5)
                {
                    // shaft: v 0 at the source to 1 at the far end; tapers by its own sides; gone edge-on and under the lens
                    float3 V = normalize(_WorldSpaceCameraPos - i.positionWS);
                    float face = abs(dot(normalize(i.normalWS), V));
                    float view = smoothstep(0.12, 0.5, face);
                    float near = smoothstep(14.0, 40.0, distance(_WorldSpaceCameraPos, i.positionWS));
                    float side = 1.0 - smoothstep(0.35, 1.0, abs(i.uv.x));
                    float along = pow(saturate(1.0 - i.uv.y), 0.8);
                    a = side * along * view * near * _MoltenGain.w * cover;
                    rgb = _MoltenShaft.rgb * a * 1.25; a *= 0.5;
                }
                else if (kind < 2.5 || kind > 3.5)
                {
                    // hot face: two flat bands, the core white-yellow, the band orange, a hard edge
                    float e = max(i.k.y, 1.0);
                    float d = pow(pow(abs(i.uv.x), e) + pow(abs(i.uv.y), e), 1.0 / e);
                    float coreMask = 1.0 - smoothstep(0.50, 0.58, d);
                    float edge = 1.0 - smoothstep(kind > 3.5 ? 0.55 : 0.93, 1.0, d);   // a glow over a rim fades out; a face on a wall has a hard edge
                    float flick = 0.94 + 0.06 * sin(_HlSkyT * 1.3 + seed * 6.2831853);
                    rgb = lerp(band, core, coreMask) * flick * edge * cover;
                    a = edge * cover;
                }
                else
                {
                    // pour: two bands across, streaks scrolling down; v 0 at the lip, 1 at the splash
                    float x = abs(i.uv.x);
                    float s = frac(i.uv.y * 3.0 - _HlSkyT * 0.9 + seed);
                    float streak = smoothstep(0.25, 0.5, s) * (1.0 - smoothstep(0.7, 0.95, s));
                    float coreMask = (1.0 - smoothstep(0.38, 0.46, x)) * (0.55 + 0.45 * streak);
                    float edge = 1.0 - smoothstep(0.86, 1.0, x);
                    float top = 1.0 - smoothstep(0.0, 0.06, i.uv.y);   // a soft start at the lip
                    float tail = 1.0 - smoothstep(0.9, 1.0, i.uv.y);
                    rgb = lerp(band, core, coreMask) * edge * (1.0 - top) * tail * cover;
                    a = edge * (1.0 - top) * tail * cover;
                }
                return half4(rgb, a) * occ;
            }
            ENDHLSL
        }
    }
}
