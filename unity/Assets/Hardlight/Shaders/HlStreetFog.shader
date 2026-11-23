// Hardlight/StreetFog: the Foundry Belt's street fog and the sodium lamps' glow through it (Foundry kit step C, tech-artist; HlLookFog).
// Drawn by HlLookFogPass after the ink pass and before the post stack (like ZoneFieldPass): the ink pass paints every pixel with no
// depth as sky, which would erase a halo seen against the sky, and the bloom still catches the halo cores.
// Pass 0 "Fog": one full-screen triangle. Height and distance fog from the camera depth texture: density falls off exponentially with
// height above _HlFogB.x and is integrated along the view ray (closed form, no march), so the street floor sinks into the haze and
// rooftops stay clear. Warm low, cool high (tech-artist slice 2b change 3): under _HlFogB.z metres the colour is _HlFogColorLow (the
// horizon toward the sodium dusk), back to _HlFogColor (the horizon) by _HlFogB.w. The cover is capped at _HlFogC.x out to _HlFogC.y
// metres, rising to the full cap by _HlFogC.z, so units at fight range stay readable and only the street end sinks. Premultiplied:
// rgb = fog colour x a, alpha = a x extinction share, so a bright sign loses less than it gains (neon still cuts through). Sky pixels
// (no depth) are left to the ink pass's horizon. HlFogRules.CoverAt and WarmAt are the C# twins.
// Pass 1 "Glow": one mesh for every lamp (HlWeather.GlowMesh), four corners per sprite, placed here: a halo facing the camera at the
// lamp head, a cone turned about the vertical under it, and a ground pool on the street under the head. Halo and cone are two flat
// ink bands (a soft outer wash, a brighter core), with rain flecks falling through the cone when it rains; the halo core goes toward
// warm white so it reads amber over the indigo, and halo and cone cover a share of what is behind them (premultiplied), so the sky
// under a halo turns amber instead of salmon. The pool is a two-band ellipse lit onto the scene's own surface (reconstructed from the
// depth texture: it lights the street and a kerb, never a wall or a mech's body above it); it covers _HlGlowE.w of its own share
// (premultiplied, as the halo: s2c issue 3), so the indigo street under it turns amber rather than salmon. Each sprite fades in from the
// lens and out with distance (beyond its range its corners collapse to one point: no pixels).
// The map edge (fix round W, item f; HlFogRules.EdgeCover is the twin): past the grid's rect _HlFogD (x0, z0, x1, z1) the cover rises
// to _HlFogE.y over _HlFogE.x metres, so HlOutskirts' skyline and ground sink into the haze. There the warm low layer fades out
// over the same span (no lamps past the edge; slice C fix pass: the empty ground before the furnace read maroon). Fog from above (item d) is material values
// only (HlLookFog eases the cap and the high colour with the camera's height).
// No keyword, no variant: two passes, material values only. ALU: fog about 44 per pixel, one depth tap; glow about 25 (pool about 35),
// one depth tap.
Shader "Hardlight/StreetFog"
{
    Properties
    {
        _HlFogA ("Fog: density, falloff, start, max opacity", Vector) = (0.006, 0.12, 14, 0.8)
        _HlFogB ("Fog: base height, extinction share, warm below m, cool above m", Vector) = (0, 0.8, 6, 25)
        _HlFogC ("Fog: near cap, near to m, full cap from m", Vector) = (0.25, 100, 180, 0)
        _HlFogD ("Map edge: grid rect x0, z0, x1, z1 (m)", Vector) = (0, 0, 0, 0)
        _HlFogE ("Map edge: span m, max cover", Vector) = (300, 0, 0, 0)
        _HlFogF ("Haze (Undercity): max cover, start m, density per m", Vector) = (0, 140, 0.0028, 0)
        _HlFogColor ("Fog colour high (linear)", Color) = (0.2, 0.16, 0.34, 1)
        _HlFogColorLow ("Fog colour low (linear)", Color) = (0.32, 0.18, 0.2, 1)
        _HlGlowA ("Glow: intensity, halo range, cone range, near fade", Vector) = (1, 160, 100, 6)
        _HlGlowB ("Glow: cone length, cone top r, cone bottom r, rain", Vector) = (7.2, 0.35, 2.4, 0)
        _HlGlowC ("Glow: halo size, halo gain, cone gain, halo core white", Vector) = (2.2, 1.3, 0.55, 0.45)
        _HlGlowD ("Pool: half long m, half short m, gain, depth band m", Vector) = (5.5, 3.5, 0.6, 0.8)
        _HlGlowE ("Glow: halo cover, cone cover, head height over the street, pool cover", Vector) = (0.5, 0.2, 7, 0.5)
        _HlGlowColor ("Sodium (linear)", Color) = (1, 0.45, 0.07, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Cull Off ZWrite Off ZTest Always

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _HlFogA, _HlFogB, _HlFogC, _HlFogD, _HlFogE, _HlFogF, _HlFogColor, _HlFogColorLow, _HlGlowA, _HlGlowB, _HlGlowC, _HlGlowD, _HlGlowE, _HlGlowColor;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Fog"
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { uint id : SV_VertexID; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionCS = GetFullScreenTriangleVertexPosition(i.id);
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float raw = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    if (raw <= 0.000001) return 0;
                #else
                    if (raw >= 0.999999) return 0;
                    raw = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, raw);
                #endif
                float3 wp = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
                float3 cam = _WorldSpaceCameraPos;
                float d = length(wp - cam);
                float k = _HlFogA.y;
                float y0 = max(cam.y - _HlFogB.x, 0.0), y1 = max(wp.y - _HlFogB.x, 0.0);
                float kd = k * (y1 - y0);
                // the mean of exp(-k y) along the ray, relative to the camera's height: (1 - e^-kd) / kd, its series near kd = 0
                float shape = abs(kd) > 0.001 ? (1.0 - exp(-kd)) / kd : 1.0 - 0.5 * kd;
                float od = _HlFogA.x * exp(-k * y0) * shape * max(d - _HlFogA.z, 0.0);
                float cap = lerp(_HlFogC.x, _HlFogA.w, saturate((d - _HlFogC.y) / max(_HlFogC.z - _HlFogC.y, 1.0)));
                float a = min((1.0 - exp(-od)) * _HlFogA.w, cap);
                // the height-free distance haze (Undercity, look swarm S4; HlFogRules.HazeAt): layers the far city whatever the camera height
                float hz = _HlFogF.x * (1.0 - exp(-_HlFogF.z * max(d - _HlFogF.y, 0.0)));
                a = 1.0 - (1.0 - a) * (1.0 - hz);
                // past the map edge the haze thickens (HlFogRules.EdgeCover): the outskirts sink into it
                float2 ex = max(max(_HlFogD.xy - wp.xz, wp.xz - _HlFogD.zw), 0.0);
                float eu = saturate(length(ex) / max(_HlFogE.x, 1.0));
                a = max(a, _HlFogE.y * eu * eu * (3.0 - 2.0 * eu));
                // warm low only where the lamps are: past the edge the low warmth fades with the edge term's distance (HlFogRules.WarmPastEdge),
                // so the outskirts' ground and the heroes' feet sink into the cool horizon, not a maroon wash (slice C fix pass)
                float3 col = lerp(_HlFogColor.rgb, _HlFogColorLow.rgb, (1.0 - smoothstep(_HlFogB.z, _HlFogB.w, y1)) * (1.0 - eu));
                return half4(col * a, a * _HlFogB.y);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Glow"
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            // positionOS: the lamp head (world: the mesh is drawn with the identity); uv0: the corner (x -1..1 across, y 0..1 down);
            // uv1: x 0 halo, 1 cone, 2 pool long along x, 3 pool long along z; y the lamp's seed 0..1
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 info : TEXCOORD1; float4 pool : TEXCOORD2; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                float3 head = i.positionOS.xyz;
                float3 toCam = _WorldSpaceCameraPos - head;
                float dist = max(length(toCam), 0.001);
                float3 v = toCam / dist;
                bool cone = i.uv1.x > 0.5 && i.uv1.x < 1.5, pool = i.uv1.x > 1.5;
                float range = cone || pool ? _HlGlowA.z : _HlGlowA.y;
                float fade = saturate((range - dist) / (range * 0.35)) * saturate((dist - _HlGlowA.w) / _HlGlowA.w);
                float3 p;
                o.pool = float4(head.x, head.y - _HlGlowE.z, head.z, i.uv1.x > 2.5 ? 1.0 : 0.0);
                if (pool)
                {
                    // flat on the street under the head, 15 % over the ellipse so a kerb a little above the street is still covered
                    float2 hl = (o.pool.w > 0.5 ? _HlGlowD.yx : _HlGlowD.xy) * 1.15;
                    p = float3(head.x + i.uv.x * hl.x, o.pool.y + 0.05, head.z + (i.uv.y * 2.0 - 1.0) * hl.y);
                }
                else if (cone)
                {
                    // turned about the vertical to face the camera; thinner as the view looks down on it (a cone seen from above is a disc)
                    float3 side = cross(float3(0, 1, 0), v); float sl = length(side);
                    side = sl > 0.001 ? side / sl : float3(1, 0, 0);
                    float r = lerp(_HlGlowB.y, _HlGlowB.z, i.uv.y);
                    p = head + float3(0, -_HlGlowB.x * i.uv.y, 0) + side * (i.uv.x * r);
                    fade *= saturate(sl * 1.4);
                }
                else
                {
                    // camera facing, pulled 1 m toward the lens so the lamp hood does not cut it
                    float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                    p = head + v * 1.0 + (right * i.uv.x + up * (i.uv.y * 2.0 - 1.0)) * _HlGlowC.x;
                }
                if (fade <= 0.0) p = head;   // all four corners on one point: nothing rasterised
                o.positionCS = TransformWorldToHClip(p);
                o.uv = i.uv;
                o.info = float4(fade, pool ? 2.0 : (cone ? 1.0 : 0.0), i.uv1.y, -TransformWorldToView(p).z);
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                float fade = i.info.x;
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                float rawD = SampleSceneDepth(suv);
                if (i.info.y > 1.5)
                {
                    // the ground pool: lit onto the scene's own surface where it lies within the depth band of the street under the head
                    #if !UNITY_REVERSED_Z
                        rawD = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawD);
                    #endif
                    float3 wp = ComputeWorldSpacePosition(suv, rawD, UNITY_MATRIX_I_VP);
                    float2 rel = wp.xz - i.pool.xz;
                    float2 e = i.pool.w > 0.5 ? float2(rel.x / _HlGlowD.y, rel.y / _HlGlowD.x) : float2(rel.x / _HlGlowD.x, rel.y / _HlGlowD.y);
                    float r = length(e);
                    float band = 1.0 - smoothstep(0.0, _HlGlowD.w, abs(wp.y - i.pool.y) - 0.2);
                    float outer = 1.0 - smoothstep(0.86, 1.0, r), core = 1.0 - smoothstep(0.48, 0.56, r);   // two flat bands: drawn, not airbrushed
                    float pa = (0.45 * outer + 0.55 * core) * band * _HlGlowD.z * fade * _HlGlowA.x;
                    return half4(_HlGlowColor.rgb * pa, saturate(pa * _HlGlowE.w));   // covers its share: amber, not salmon, over the indigo
                }
                float sceneEye = LinearEyeDepth(rawD, _ZBufferParams);
                fade *= saturate((sceneEye - i.info.w) / 1.2);   // behind a wall: gone; meeting the street: a soft edge
                float a, cover;
                float3 col = _HlGlowColor.rgb;
                if (i.info.y > 0.5)
                {
                    float x = abs(i.uv.x), y = i.uv.y;
                    float outer = 1.0 - smoothstep(0.78, 1.0, x), core = 1.0 - smoothstep(0.30, 0.42, x);   // two flat bands with short soft edges: drawn, not airbrushed
                    float along = smoothstep(0.0, 0.06, y) * (1.0 - y) * (1.0 - 0.5 * y);
                    float band = 0.5 * outer + 0.5 * core;
                    // rain flecks: 16 columns, each with its own phase, falling through the light
                    float colm = floor((i.uv.x * 0.5 + 0.5) * 16.0);
                    float ph = frac(sin(colm * 12.9898 + i.info.z * 78.233) * 43758.5453);
                    float st = frac(y * 5.0 - _Time.y * 2.6 + ph);
                    float fleck = smoothstep(0.88, 1.0, st) * outer * _HlGlowB.w;
                    a = (band + fleck * 0.9) * along * _HlGlowC.z;
                    cover = _HlGlowE.y;
                }
                else
                {
                    // a tight wash and a core toward warm white: amber over the indigo, never salmon
                    float r = length(float2(i.uv.x, i.uv.y * 2.0 - 1.0));
                    float wash = 1.0 - smoothstep(0.3, 0.75, r), core = 1.0 - smoothstep(0.12, 0.22, r);
                    a = (0.3 * wash * wash + 0.7 * core) * _HlGlowC.y;
                    col = lerp(col, float3(1.0, 0.78, 0.45), _HlGlowC.w * core);
                    cover = _HlGlowE.x;
                }
                float k = a * fade * _HlGlowA.x;
                return half4(col * k, saturate(k * cover));
            }
            ENDHLSL
        }
    }
}
