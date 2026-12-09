// Hardlight/Screen: the Undercity's megacorp ad screens and the lit board faces (holograms and ads pass, tech-artist 2026-11-30; `look adpics`).
// No keyword, no grab pass, one texture: the ASSET-042 commerce atlas (Art/Boards, already shipped for the boards).
//
// _Mode 0, the ad screens (UndercityLandmark.ScreensMesh, one mesh, transparent): uv1.x picks what a vertex is.
//   0 a flat self-lit colour (glass, frame, ink edge, mast, the vertical word, the plaza rims): vertex colour times the day or night level.
//   1 the picture: uv0 0..1 over the picture box, uv2, uv3, uv4 the atlas rects of its cuts (x, y, w, h), uv1 = (1, phase s, period s, cut count),
//     uv5.z the box's aspect. _Motion 1 (`look admotion`) cycles the cuts (index floor((t + phase) / period) mod count, UndercityLandmark.Cycle is
//     the CPU twin) with a 0.2 s cut of eight rows that jump and flip from the old picture to the new. The picture is a whole ASSET-107 face
//     (letterboxed on the dark glass, never cropped, so no slogan is cut) from the Hardlight atlas (Resources/Screens/HlScreens.png).
//     Krew takeover (GDD-D269, HlKrew.hlsl, the CPU twin KrewTakeover.cs): uv6 = (centre x, centre z, seed) and uv7 = the Krew face's atlas rect
//     feed KrewEval, which says per screen whether it shows its State or megacorp face, the Krew face (after a splice flash, or the front's datamosh),
//     or the State's SIGNAL RESTORED card (_RestoredRect); tear > 0 tears the picture in rows over the Pirate() backdrop; Krew-held and taken all Krew.
//   2 the scrolling word band: uv0.x the glyph's place along the band (m), uv5 = (right.x, right.z, band width, 0); the word is drawn twice, one
//     band width apart, slides along `right` at _Scroll m/s and is clipped to the band, so it loops with no seam.
//   Everything self-lit: picture times _Day by day, times _Glow at night (_HlNightBlend), with fine scanlines fixed in world y (_ScanRate per m).
//   uv5.w 1 (a mast's panel): it fades to 20% near the line from the lens to the mech (_HlFocus), so an ad over the street never hides the crew.
// _Mode 1, a lit board face (Billboards.Mesh, opaque, its material's own blend): the atlas at uv0 times _BaseColor and the vertex colour, lit
// by day and glowing with its picture at night (_Level, the sign schedule), in place of the flat grey flood.
// P3 look (Undercity polish round, `look adread`; deep playtest DP-21: "a dim grey crop", "T MKT NIGH"): _Punch > 0 lifts the picture's
// saturation (1 + 0.35 _Punch) and contrast (1 + 0.2 _Punch) and holds its peak at _PeakCap, so a pale cut no longer blooms to a lavender-grey
// sheet; the material's _Scroll 0 holds the word band still and centred (it fits the band, so no word is cut). _StripDim > 0 (`look holocap`)
// takes the screens to _StripDim inside the HUD strip box (_HlStripBox; all zero dims nothing), as Hardlight/Holo.
Shader "Hardlight/Screen"
{
    Properties
    {
        _BaseMap ("Atlas", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Mode ("0 ad screens, 1 board face", Float) = 0
        _Day ("Brightness by day", Float) = 0.9
        _Glow ("Brightness at night", Float) = 1.35
        _Level ("Board glow level (mode 1)", Range(0,1)) = 0
        _Motion ("Cycle, cut and scroll (1 on)", Float) = 1
        _RestoredRect ("SIGNAL RESTORED face (Wide): atlas x, y, w, h", Vector) = (0,0,0,0)
        _RestoredRectV ("SIGNAL RESTORED face (Vertical)", Vector) = (0,0,0,0)
        _RestoredRectS ("SIGNAL RESTORED face (Square)", Vector) = (0,0,0,0)
        _PirateCol ("Pirate colour", Color) = (1,0.08,0.32,1)
        _Scan ("Scanline depth", Range(0,1)) = 0.22
        _ScanRate ("Scanlines per metre", Float) = 2
        _Scroll ("Word band scroll (m/s)", Float) = 0.9
        _Punch ("Picture punch: saturation and contrast (0 off)", Range(0,1)) = 0
        _PeakCap ("Picture peak cap, linear (with punch)", Float) = 1
        _StripDim ("Strength inside the HUD strip box (0 off)", Range(0,1)) = 0
        [HideInInspector] _SrcBlend ("Src", Float) = 5
        [HideInInspector] _DstBlend ("Dst", Float) = 10
        [HideInInspector] _ZWrite ("ZWrite", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Cull Off ZTest LEqual
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half4 _PirateCol; float4 _RestoredRect, _RestoredRectV, _RestoredRectS;
            float _Mode, _Day, _Glow, _Level, _Motion, _Scan, _ScanRate, _Scroll, _SrcBlend, _DstBlend, _ZWrite, _Punch, _PeakCap, _StripDim;
        CBUFFER_END
        float4 _HlStripBox;   // P2's strip box; all zero while the strip is down: no dim
        float ScStrip(float4 cs)
        {
            if (_StripDim <= 0.0) return 1.0;
            float4 b = _HlStripBox;
            if (b.z <= b.x || b.w <= b.y) return 1.0;
            float2 vp = cs.xy / max(cs.w, 1e-4); vp.y *= _ProjectionParams.x; vp = vp * 0.5 + 0.5;
            float2 inn = smoothstep(b.xy - 0.02, b.xy, vp) * (1.0 - smoothstep(b.zw, b.zw + 0.02, vp));
            return lerp(1.0, _StripDim, inn.x * inn.y);
        }
        #include "HlKrew.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        float _HlNightBlend;
        float4 _HlFocus;   // the mech's chest (HlLook)
        // a mast's panel (uv5.w 1) fades near the line from the lens to the mech, so an ad over the street never stands over the crew
        float ScMechFade(float3 ws, float mast)
        {
            if (mast < 0.5 || dot(_HlFocus.xyz, _HlFocus.xyz) < 1.0) return 1.0;
            float3 a = _WorldSpaceCameraPos, ab = _HlFocus.xyz - a; float t = saturate(dot(ws - a, ab) / max(dot(ab, ab), 1e-3));
            return lerp(0.2, 1.0, smoothstep(2.5, 7.0, distance(ws, a + ab * t)));
        }
        float ScHash(float x) { return frac(sin(x * 12.9898) * 43758.5453); }
        struct ScIn { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1; float4 uv2 : TEXCOORD2; float4 uv3 : TEXCOORD3; float4 uv4 : TEXCOORD4; float4 uv5 : TEXCOORD5; float4 uv6 : TEXCOORD6; float4 uv7 : TEXCOORD7; };
        // the band word's slide along the screen (m, 0 when still)
        float ScShift(float4 uv1, float4 uv5) { return (_Mode < 0.5 && _Motion > 0.5 && uv1.x > 1.5) ? -frac(_Time.y * _Scroll / max(uv5.z, 0.1)) * uv5.z : 0.0; }
        float3 ScWorld(ScIn i, out float shift)
        {
            shift = ScShift(i.uv1, i.uv5);
            float3 ws = TransformObjectToWorld(i.positionOS.xyz);
            return ws + float3(i.uv5.x, 0.0, i.uv5.y) * shift;
        }
        // a band glyph outside its band is clipped
        void ScBandClip(float4 uv1, float x, float w) { if (_Mode < 0.5 && uv1.x > 1.5) clip(min(x, w - x)); }
        // the near-lens fade (HlLook.NearGlobal, kr0 2026-12-09, as HlInk.hlsl's HlNearLens): a board within _HlNear.y metres of the lens
        // stipples out with the see-through's 4 x 4 halftone, fully by _HlNear.z; depth passes cut it past half so no ink edge outlines it
        float4 _HlNear;
        float ScNear(float3 ws) { return _HlNear.x < 0.5 ? 0.0 : smoothstep(_HlNear.y, _HlNear.z, distance(ws, _WorldSpaceCameraPos)); }
        void ScNearClip(float3 ws, float2 pixel)
        {
            float o = ScNear(ws);
            if (o <= 0.0) return;
            uint2 p = uint2(pixel) & 3;
            const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            clip((m[p.y * 4 + p.x] + 0.5) / 16.0 - o - 1e-4);
        }
        ENDHLSL

        Pass
        {
            Name "Screen"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1;
                float4 uv2 : TEXCOORD2; float4 uv3 : TEXCOORD3; float4 uv4 : TEXCOORD4; float4 uv5 : TEXCOORD5; float3 positionWS : TEXCOORD6; float bandX : TEXCOORD7; float4 clip : TEXCOORD8; nointerpolation float4 uv6 : TEXCOORD9; nointerpolation float4 uv7 : TEXCOORD10; nointerpolation float3 nWS : TEXCOORD11;
            };
            Varyings vert (ScIn i)
            {
                Varyings o; float shift;
                o.positionWS = ScWorld(i, shift); o.positionCS = TransformWorldToHClip(o.positionWS); o.clip = o.positionCS;
                o.color = i.color; o.uv0 = i.uv0; o.uv1 = i.uv1; o.uv2 = i.uv2; o.uv3 = i.uv3; o.uv4 = i.uv4; o.uv5 = i.uv5; o.uv6 = i.uv6; o.uv7 = i.uv7; o.bandX = i.uv0.x + shift; o.nWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }
            float4 Rect(float k, float4 a, float4 b, float4 c) { return k < 0.5 ? a : (k < 1.5 ? b : c); }
            half3 Pirate(float2 uv, float aspect, float cyc)
            {
                float2 p = uv * 2.0 - 1.0; p.x *= aspect;
                float r = length(p * float2(1.0, 0.8));
                float ring = step(abs(r - 0.5 * min(aspect, 1.0)), 0.1 * min(aspect, 1.0));
                float slash = step(abs(p.x * 0.8 - p.y * 0.6), 0.06 * min(aspect, 1.0)) * step(r, 0.68 * min(aspect, 1.0));
                float row = floor(uv.y * 14.0), k = floor(_KrewNow * 3.0);
                float block = step(0.82, ScHash(row * 3.3 + floor(uv.x * 5.0 + ScHash(row + k) * 5.0) * 1.7 + k));
                half3 c = half3(0.025, 0.02, 0.035);
                c = lerp(c, half3(0.9, 0.9, 0.95) * 0.5, block * 0.6);
                return lerp(c, _PirateCol.rgb * 1.4, saturate(ring + slash));
            }
            // a face fitted whole into the picture box (letterboxed: the dark glass round it), uv 0..1 over the box, boxA the box's aspect; the atlas is square, so rect w/h is the face's aspect
            half3 Letter(float4 R, float2 uv, float boxA)
            {
                float fa = R.z / max(R.w, 1e-4);
                float2 p = uv - 0.5;
                if (fa > boxA) p.y *= fa / boxA; else p.x *= boxA / fa;
                float2 q = p + 0.5;
                if (any(q < 0.0) || any(q > 1.0)) return half3(0.03, 0.022, 0.018);
                return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, R.xy + q * R.zw).rgb * _BaseColor.rgb;
            }
            half4 frag (Varyings i) : SV_Target
            {
                ScNearClip(i.positionWS, i.positionCS.xy);
                // two-sided boards (blades, mast boards): each face shows only from its own side, whatever the quad winding (the mesh normal is the face's outward direction)
                if (_Mode < 0.5) { float3 toCam = unity_OrthoParams.w > 0.5 ? -UNITY_MATRIX_V[2].xyz : _WorldSpaceCameraPos - i.positionWS; if (dot(i.nWS, toCam) < 0.0) discard; }
                float night = saturate(_HlNightBlend);
                float fl = 0.5 + 0.5 * cos(6.2831853 * i.positionWS.y * _ScanRate);
                float scan = 1.0 - _Scan * smoothstep(0.55, 0.95, fl);
                if (_Mode > 0.5)
                {
                    half3 alb = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv0).rgb * _BaseColor.rgb * i.color.rgb;
                    float lit = lerp(_Day, _Glow, _Level);
                    return half4(alb * lit * lerp(1.0, scan, _Level), 1.0);
                }
                float light = lerp(_Day, _Glow, night), fade = ScMechFade(i.positionWS, i.uv5.w) * ScStrip(i.clip);
                if (i.uv1.x < 0.5)
                {   // a kit screen's strip carries its screen's seed in uv6: it goes the pirate pink with the face (the front, the hold and taken; HlKrew.hlsl)
                    half3 fc = i.color.rgb;
                    if (i.uv6.z > 0.5) { KrewR ks = KrewEval(i.uv6.x, i.uv6.y, (uint)(i.uv6.z + 0.5)); float pk = (ks.face > 0.5 && ks.face < 1.5) ? ks.blend : 0.0; if (ks.mosh >= 0.0) pk = max(pk, 1.0 - ks.mosh * 0.5); fc = lerp(fc, _PirateCol.rgb * 1.3, pk); }
                    return half4(fc * light, i.color.a * fade);
                }
                if (i.uv1.x > 1.5) { ScBandClip(i.uv1, i.bandX, i.uv5.z); return half4(i.color.rgb * light * 1.1, i.color.a * fade); }
                // the picture
                KrewR kr = KrewEval(i.uv6.x, i.uv6.y, (uint)(i.uv6.z + 0.5));   // the takeover: which face this screen shows now, how torn it is, how far its datamosh is
                float n = max(i.uv1.w, 1.0), tt = _Time.y + i.uv1.y, period = max(i.uv1.z, 1.0);
                float cyc = floor(tt / period), since = tt - cyc * period;
                float moving = _Motion > 0.5 ? 1.0 : 0.0;
                float idx = moving * fmod(cyc, n), prev = moving * fmod(cyc + n * 64.0 - 1.0, n);
                float2 uv = saturate(i.uv0); float flash = 1.0; float useOld = 0.0;
                if (moving > 0.5 && since < 0.2 && kr.face < 0.5 && kr.tear <= 0.0)   // no cycle cut while the takeover plays: one change at a time, 3 a second at most
                {
                    float row = floor(uv.y * 8.0);
                    useOld = step(since / 0.2, ScHash(row * 1.91 + cyc * 13.0));
                    uv.x = frac(uv.x + (ScHash(row * 3.1 + floor(since * 15.0) + cyc) - 0.5) * 0.14);
                    flash = 1.15;
                }
                float4 R = Rect(useOld > 0.5 ? prev : idx, i.uv2, i.uv3, i.uv4);
                float boxA = max(i.uv5.z, 0.05);
                float tk = floor(_KrewNow * 14.0), row8 = floor(uv.y * 10.0);
                float2 tuv = uv;
                if (kr.tear > 0.0)
                {
                    float rh = KrewH((uint)(i.uv6.z + 0.5), (uint)row8 + 977u * (uint)tk, 11u);
                    tuv.x = frac(tuv.x + (rh - 0.5) * 0.3 * kr.tear * step(0.35, rh));
                }
                half3 pic = Letter(R, tuv, boxA);
                if (kr.face > 0.5 && kr.face < 1.5) pic = lerp(pic, Letter(i.uv7, tuv, boxA), kr.blend);
                else if (kr.face > 1.5)   // SIGNAL RESTORED in the face of the screen's nearest shape (log-aspect midpoints 0.707 and 1.414), Wide when that one is not packed
                {
                    float4 rr = _RestoredRect;
                    if (boxA < 0.7071 && _RestoredRectV.z > 0.0) rr = _RestoredRectV;
                    else if (boxA >= 0.7071 && boxA < 1.4142 && _RestoredRectS.z > 0.0) rr = _RestoredRectS;
                    pic = Letter(rr, tuv, boxA);
                }
                if (kr.mosh >= 0.0)   // the front's datamosh: rows of the Krew face tear in over the old one, more as it runs
                {
                    float rh = KrewH((uint)(i.uv6.z + 0.5), (uint)row8, 12u);
                    float2 muv = float2(frac(uv.x + (KrewH((uint)(i.uv6.z + 0.5), (uint)row8 + 31u * (uint)tk, 13u) - 0.5) * 0.4), uv.y);
                    half3 kp = Letter(i.uv7, muv, boxA);
                    pic = lerp(pic, kp, step(rh, kr.mosh));
                }
                if (kr.tear > 0.0 && KrewBlock((uint)(i.uv6.z + 0.5), (uint)row8, kr.tear))   // the tear's backdrop: blocks of the pirate frame between the rows, re-rolled 3 times a second at most
                    pic = Pirate(uv, boxA, 0.0);
                half3 outc = pic * light * flash * scan;
                if (_Punch > 0.0)
                {
                    float l = dot(pic, float3(0.2126, 0.7152, 0.0722));
                    half3 p2 = saturate((lerp(l.xxx, pic, 1.0 + 0.35 * _Punch) - 0.5) * (1.0 + 0.2 * _Punch) + 0.5);
                    outc = p2 * light * flash * scan;
                    outc *= min(1.0, _PeakCap * flash / max(max(outc.r, max(outc.g, outc.b)), 1e-4));   // the cut's flash still flares past it
                }
                return half4(outc, fade);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Varyings { float4 positionCS : SV_POSITION; float4 uv1 : TEXCOORD0; float2 band : TEXCOORD1; float3 ws : TEXCOORD2; };
            Varyings vert (ScIn i) { Varyings o; float s; float3 ws = ScWorld(i, s); o.positionCS = TransformWorldToHClip(ws); o.uv1 = i.uv1; o.band = float2(i.uv0.x + s, i.uv5.z); o.ws = ws; return o; }
            half frag (Varyings i) : SV_Target { ScBandClip(i.uv1, i.band.x, i.band.y); if (ScNear(i.ws) > 0.5) clip(-1); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float4 uv1 : TEXCOORD1; float2 band : TEXCOORD2; float3 ws : TEXCOORD3; };
            Varyings vert (ScIn i) { Varyings o; float s; float3 ws = ScWorld(i, s); o.positionCS = TransformWorldToHClip(ws); o.normalWS = TransformObjectToWorldNormal(i.normalOS); o.uv1 = i.uv1; o.band = float2(i.uv0.x + s, i.uv5.z); o.ws = ws; return o; }
            half4 frag (Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                ScBandClip(i.uv1, i.band.x, i.band.y); if (ScNear(i.ws) > 0.5) clip(-1);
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
