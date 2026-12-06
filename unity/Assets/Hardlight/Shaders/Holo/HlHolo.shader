// Hardlight/Holo: the Undercity's State holograms (the skyline figure and the street projectors) and, under `look adpics off`, its tall ad screens
// (S9, undercity look swarm; holograms and ads pass 2026-11-30). One transparent pass, no grab pass, no texture, no keyword: the vertex colour is the
// picture (linear, alpha = how solid), uv1 = (opacity, scanline sweep strength, rim, height up the figure 0..1), uv2 = (pivot xyz, billboard flag).
// Flat-shaded scanlines slide up the figure; only where a line is bright does the colour climb past 1, so only those lines meet the bloom threshold.
// _Dim 1 fades the whole figure toward _DimMin as the camera comes inside _DimFar metres, so it never hides a fight. _HlNightBlend (global, 0 when
// unset) lifts the glow at night. No depth write in the colour pass, no outline, no collision.
//
// _Canon 1 (`look holocanon`, the canon Health-Link hologram of megacorp-ads-v1): a see-through core (_CoreAlpha) inside a bright edge ring (rim
// vertices, uv1.z 1), fine horizontal lines fixed in world y (_FineRate per metre), a fade into the projector at the base (_BaseFade of the height),
// and a glitch every few seconds (_Glitch 1: for 0.12 to 0.2 s a few of nine bands jump sideways by up to _GlitchAmt local metres and dip in alpha).
// uv2.w 1 (the street projectors, one mesh for all): the vertex is a local offset from the pivot uv2.xyz, turned in the vertex stage to face the
// camera about the vertical axis and leaned back up to _LeanMax degrees toward a high camera; _MechDim 1 also fades it near the line from the lens to
// the mech (_HlFocus), so a projector never stands over the crew. uv1.z 2: the puck's light cone (no core fade, no base fade).
//
// P3 look (Undercity polish round, `look holocap`; deep playtest DP-20: "a white-pink blob with spark cubes"): _CoreCap > 0 holds the core's
// brightest channel at _CoreCap, under the night bloom's knee (threshold 1.1, knee from 0.55), so only the edge ring and the cone bloom (held at
// 2.2x the cap) and the fine lines read through; _StripDim > 0 takes the figure to _StripDim of its strength inside the objective strip's screen box (_HlStripBox,
// viewport xMin, yMin, xMax, yMax, set by the HUD; all zero, the strip down, dims nothing). ALU only, no keyword.
//
// Krew takeover (GDD-D269, HlKrew.hlsl): the plaza figure's head is two layers in one mesh, one draw. uv2.x 1 marks the State eye, 2 the Krew's pink slashed 0;
// uv2.yz is the figure's world x, z. KrewEval (seed 0xF16) says whether the front has reached it: the eye tears by its rows (a vertex jump while tear > 0) and
// gives way to the slashed 0, and comes back with SIGNAL RESTORED. Street projectors (uv2.w 1) and every other vertex have role 0: untouched.
Shader "Hardlight/Holo"
{
    Properties
    {
        _Dim ("Dim near the camera (1 on, 0 off)", Float) = 0
        _DimNear ("Fully dim inside (m)", Float) = 24
        _DimFar ("Full strength past (m)", Float) = 60
        _DimMin ("Strength when dim", Range(0,1)) = 0.07
        _Glow ("Scanline glow", Float) = 2.2
        _Rate ("Scanline lines per metre", Float) = 0.45
        _Base ("Resting brightness", Float) = 0.85
        _WhiteBoost ("Extra glow on white parts", Float) = 0
        _Canon ("Canon hologram look (1 on)", Float) = 0
        _CoreAlpha ("Core opacity (canon)", Range(0,1)) = 0.62
        _FineRate ("Fine lines per metre (canon)", Float) = 0.6
        _FineDepth ("Fine line depth (canon)", Range(0,1)) = 0.45
        _BaseFade ("Base fade, share of the height (canon)", Range(0,0.5)) = 0.15
        _Glitch ("Glitch (canon, 1 on)", Float) = 0
        _GlitchAmt ("Glitch jump (local m)", Float) = 1
        _LeanMax ("Lean toward a high camera (deg)", Float) = 30
        _LeanH ("Lean pivot height (m)", Float) = 6
        _MechDim ("Fade near the lens-to-mech line (1 on)", Float) = 0
        _CoreCap ("Core peak cap, linear (0 off)", Float) = 0
        _StripDim ("Strength inside the HUD strip box (0 off)", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Dim, _DimNear, _DimFar, _DimMin, _Glow, _Rate, _Base, _WhiteBoost;
            float _Canon, _CoreAlpha, _FineRate, _FineDepth, _BaseFade, _Glitch, _GlitchAmt, _LeanMax, _LeanH, _MechDim, _CoreCap, _StripDim;
        CBUFFER_END
        float4 _HlStripBox;   // the objective strip's viewport box (P2's HUD, ObjectiveStrip.StripBoxId); all zero while the strip is down: no dim
        // _StripDim inside the strip box (soft 2% edge), 1 outside or when off; cs: the clip-space position
        float HoloStrip(float4 cs)
        {
            if (_StripDim <= 0.0) return 1.0;
            float4 b = _HlStripBox;
            if (b.z <= b.x || b.w <= b.y) return 1.0;
            float2 vp = cs.xy / max(cs.w, 1e-4); vp.y *= _ProjectionParams.x; vp = vp * 0.5 + 0.5;
            float2 inn = smoothstep(b.xy - 0.02, b.xy, vp) * (1.0 - smoothstep(b.zw, b.zw + 0.02, vp));
            return lerp(1.0, _StripDim, inn.x * inn.y);
        }
        #include "HlKrew.hlsl"
        float _HlNightBlend;
        float4 _HlFocus;   // the mech's chest (HlLook), xyz
        // 1 past _DimFar from the camera, _DimMin inside _DimNear
        float HoloDim(float3 ws) { float d = distance(ws, _WorldSpaceCameraPos); return _Dim > 0.5 ? lerp(_DimMin, 1.0, smoothstep(_DimNear, _DimFar, d)) : 1.0; }
        float HoloHash(float x) { return frac(sin(x * 12.9898) * 43758.5453); }
        // 1 while a glitch is on: one in every 6 s slot, starting 0.5 to 5 s in, 0.12 to 0.2 s long; id names the slot
        float HoloGlitchOn(float seed, out float id)
        {
            float t = _Time.y + seed * 3.7, slot = floor(t / 6.0), u = t - slot * 6.0;
            float start = 0.5 + HoloHash(slot + seed * 1.37) * 4.5, len = 0.12 + 0.08 * HoloHash(slot * 1.7 + 3.1);
            id = slot; return step(start, u) * step(u, start + len);
        }
        // The vertex in world space (the glitch jump, then the street billboard or the object transform); ga: the glitch's alpha share
        float3 HoloWorld(float3 posOS, float4 uv1, float4 uv2, out float ga)
        {
            ga = 1.0; float3 p = posOS; bool bb = uv2.w > 0.5;
            float seed = bb ? uv2.x * 0.13 + uv2.z * 0.07 : 0.0;
            if (_Canon > 0.5 && _Glitch > 0.5 && uv1.z < 1.5)
            {
                float id; float on = HoloGlitchOn(seed, id);
                float band = floor(saturate(uv1.w) * 9.0);
                float hit = on * step(0.62, HoloHash(band * 7.13 + id * 1.31 + seed));
                p.x += hit * (HoloHash(band + id * 3.7 + seed) - 0.5) * 2.0 * _GlitchAmt;
                ga = 1.0 - hit * 0.55;
            }
            if (!bb && uv2.x > 0.5)   // the figure's head: the takeover's tear jumps its rows sideways
            {
                KrewR kr = KrewEval(uv2.y, uv2.z, 0xF16u);
                float row = floor(saturate(uv1.w) * 80.0);
                p.x += kr.tear * (KrewH(0xF16u, (uint)row + 61u * (uint)floor(_KrewNow * 14.0), 21u) - 0.5) * 2.0 * 3.0;
            }
            if (!bb) return TransformObjectToWorld(p);
            float3 piv = uv2.xyz;
            float2 f = _WorldSpaceCameraPos.xz - piv.xz; float fl = max(length(f), 1e-3); f /= fl;
            float3 fwd = float3(-f.x, 0.0, -f.y), right = float3(fwd.z, 0.0, -fwd.x);   // the figure's front (-z local) faces the lens
            float a = clamp(atan2(_WorldSpaceCameraPos.y - (piv.y + _LeanH), fl), 0.0, radians(_LeanMax));
            float s = sin(a), c = cos(a);
            return piv + right * p.x + float3(0.0, p.y * c - p.z * s, 0.0) + fwd * (p.y * s + p.z * c);
        }
        // 1 away from the line from the lens to the mech's chest, 0.15 on it (street projectors only)
        float HoloMechDim(float3 ws)
        {
            if (_MechDim < 0.5 || dot(_HlFocus.xyz, _HlFocus.xyz) < 1.0) return 1.0;
            float3 a = _WorldSpaceCameraPos, ab = _HlFocus.xyz - a; float t = saturate(dot(ws - a, ab) / max(dot(ab, ab), 1e-3));
            return lerp(0.15, 1.0, smoothstep(3.0, 10.0, distance(ws, a + ab * t)));
        }
        ENDHLSL

        Pass
        {
            Name "Holo"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float4 uv1 : TEXCOORD1; float4 uv2 : TEXCOORD2; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float4 uv1 : TEXCOORD1; float3 positionWS : TEXCOORD2; float ga : TEXCOORD3; float4 clip : TEXCOORD4; nointerpolation float3 role : TEXCOORD5; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionWS = HoloWorld(i.positionOS.xyz, i.uv1, i.uv2, o.ga);
                o.positionCS = TransformWorldToHClip(o.positionWS); o.clip = o.positionCS;
                o.color = i.color; o.uv1 = i.uv1; o.role = i.uv2.w > 0.5 ? float3(0, 0, 0) : i.uv2.xyz;
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                float dim = HoloDim(i.positionWS) * HoloMechDim(i.positionWS);
                float t = frac(i.positionWS.y * _Rate - _Time.y * 0.35);
                float edge = pow(saturate(1.0 - t), 12.0);              // a bright leading edge that trails off below it
                float gap = lerp(1.0, smoothstep(0.0, 0.3, frac(i.positionWS.y * _Rate * 2.0 + 0.5)), i.uv1.y * 0.45);   // the dark seams between lines
                float night = 1.0 + 0.6 * saturate(_HlNightBlend);
                float lift = _Base + _Glow * i.uv1.y * edge;            // _Base at rest, more on a bright line
                float white = smoothstep(0.45, 0.75, min(i.color.r, min(i.color.g, i.color.b)));   // white parts glow past the bloom threshold
                lift *= 1.0 + white * _WhiteBoost;
                float rimFlick = lerp(1.0, 0.72 + 0.28 * sin(_Time.y * 1.1 + i.positionWS.y * 0.04 + i.positionWS.x * 0.03), saturate(i.uv1.z));   // the outer rays and outline breathe slowly; the core (uv1.z 0) stays opaque
                float a = i.color.a * i.uv1.x * gap * dim * rimFlick * (1.0 + 0.5 * i.uv1.y * edge);
                if (i.role.x > 0.5)   // the head: the State's eye (1) or the Krew's slashed 0 (2), by the takeover
                {
                    KrewR kr = KrewEval(i.role.y, i.role.z, 0xF16u);
                    float krew = (kr.face > 0.5 && kr.face < 1.5) ? kr.blend : 0.0;
                    if (kr.mosh >= 0.0) krew = step(KrewH(0xF16u, (uint)floor(i.positionWS.y * 1.5), 22u), kr.mosh);
                    a *= i.role.x < 1.5 ? 1.0 - krew : krew;
                }
                if (_Canon > 0.5)
                {
                    float core = i.uv1.z < 0.5 ? 1.0 : 0.0, light = i.uv1.z > 1.5 ? 1.0 : 0.0;
                    float fl = 0.5 + 0.5 * cos(6.2831853 * i.positionWS.y * _FineRate);                // fine lines fixed in world y
                    a *= lerp(1.0, _CoreAlpha, core) * (1.0 - _FineDepth * smoothstep(0.55, 0.95, fl));
                    a *= lerp(smoothstep(0.0, _BaseFade, i.uv1.w), 1.0, light);                        // the figure fades into its projector
                    a *= i.ga;
                    lift *= lerp(1.0, 1.25, (1.0 - core) * (1.0 - light));                             // the edge ring is the brightest line
                }
                float3 col = i.color.rgb * lift * night;
                if (_CoreCap > 0.0)   // the core under the bloom knee; the edge ring and the cone bloom, but at most 2.2x that (no white-out halo)
                    col *= min(1.0, _CoreCap * (i.uv1.z < 0.5 ? 1.0 : 2.2) / max(max(col.r, max(col.g, col.b)), 1e-4));
                return half4(col, saturate(a * HoloStrip(i.clip)));
            }
            ENDHLSL
        }

        // The ink pass reads the depth prepass to tell sky from geometry (it paints the sky over every far pixel): the skyline figure must be in it,
        // or the sky wash covers the figure. Clipped while dimmed, so a dimmed figure over a fight is not an ink surface. The street projectors'
        // material turns both depth passes off (UndercityLandmark.Mount): a see-through figure in front of a wall must not draw ink edges.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; float4 uv1 : TEXCOORD1; float4 uv2 : TEXCOORD2; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };
            Varyings vert (Attributes i) { Varyings o; float ga; o.positionWS = HoloWorld(i.positionOS.xyz, i.uv1, i.uv2, ga); o.positionCS = TransformWorldToHClip(o.positionWS); return o; }
            half frag (Varyings i) : SV_Target { clip(HoloDim(i.positionWS) - 0.5); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 uv1 : TEXCOORD1; float4 uv2 : TEXCOORD2; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings vert (Attributes i) { Varyings o; float ga; o.positionWS = HoloWorld(i.positionOS.xyz, i.uv1, i.uv2, ga); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(i.normalOS); return o; }
            half4 frag (Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                clip(HoloDim(i.positionWS) - 0.5);
                float3 n = normalize(i.normalWS) * (front ? 1 : -1);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(n);
                    return half4(PackFloat2To888(saturate(oct * 0.5 + 0.5)), 0);
                #else
                    return half4(n, 0);
                #endif
            }
            ENDHLSL
        }
    }
}
