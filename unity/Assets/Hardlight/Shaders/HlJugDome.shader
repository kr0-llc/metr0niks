// Hardlight/JugDome: the Juggernaut V5's block as an energy dome (kr0 2026-12-07 "the shield is like an energy field now"; kr0 2026-12-09
// "a government slogan or ad surface", "a forcefield colour, not straight up red"). A spherical band in front of the boss covering the
// block's front 120 degrees (HlRoster.BlockHalfAngle), driven by the sim's block (JuggernautV5Dome, view only). Drawn after the ink pass by a
// ZoneFieldPass of its own, so it does its own depth test against the camera depth texture like Hardlight/ZoneField: hidden behind what
// stands in front of it, a bright seam where it cuts the floor. No depth write and a low fill: a mech behind it still reads.
//   _Colour   the field (HDR): State violet, off the crew's cyan, Krew pink and the boss's red      _Hot   the ricochet block's warning (sodium amber)
//   _Show     0 folded, 1 up (the tell grows it from the floor)       _Heat   0..1 the ricochet block       _Flash  0..1 a hit ripple
//   _Words    the slogan strip (R8, repeats in u)                     _WordsAspect  its width over height   _ArcM, _BandM  the arc's length and the band's height (m)
//   _Drift    scan, shimmer and the scrolling words move (0: still, reduced effects)
Shader "Hardlight/JugDome"
{
    Properties
    {
        [HDR] _Colour ("Colour", Color) = (0.55, 0.36, 1.7, 1)
        [HDR] _Hot ("Ricochet colour", Color) = (1.9, 0.95, 0.25, 1)
        _Ink ("Ink", Color) = (0.10, 0.09, 0.16, 1)
        _Show ("Show 0..1", Range(0,1)) = 1
        _Heat ("Ricochet 0..1", Range(0,1)) = 0
        _Flash ("Hit flash 0..1", Range(0,1)) = 0
        _Words ("Slogan strip", 2D) = "black" {}
        _WordsAspect ("Strip width / height", Float) = 32
        _ArcM ("Arc length m", Float) = 23
        _VM ("Metres per v", Float) = 22
        _BandM ("Word band height m", Float) = 2.4
        _BandLo ("Word band bottom (v)", Range(0,1)) = 0.34
        _Drift ("Drift (0 still)", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Name "JugDome"
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_Words); SAMPLER(sampler_Words);
            CBUFFER_START(UnityPerMaterial)
                half4 _Colour; half4 _Hot; half4 _Ink;
                float _Show, _Heat, _Flash, _WordsAspect, _ArcM, _VM, _BandM, _BandLo, _Drift;
                float4 _Words_ST;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;        // u across the arc (0 at the boss's left as seen from in front), v up the band (0 at the floor side)
                float eye : TEXCOORD3;
            };

            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = i.uv;
                o.eye = -TransformWorldToView(o.positionWS).z;
                return o;
            }

            float HexEdge (float2 p)
            {
                const float2 s = float2(1.0, 1.7320508);
                float4 c = floor(float4(p, p - float2(0.5, 1.0)) / s.xyxy) + 0.5;
                float4 h = float4(p - c.xy * s, p - (c.zw + 0.5) * s);
                float2 q = dot(h.xy, h.xy) < dot(h.zw, h.zw) ? h.xy : h.zw;
                q = abs(q);
                return 0.5 - max(dot(q, s * 0.5), q.x);
            }

            half4 frag (Varyings i) : SV_Target
            {
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                float sceneEye = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                clip(sceneEye - i.eye + 0.05);
                float cut = 1.0 - saturate((sceneEye - i.eye) / 0.6);           // the seam where it meets the floor, a wall or a body

                // the tell grows it up from the floor: v above _Show is not there yet, with a hot rising edge
                float grow = _Show * 1.08;
                clip(grow - i.uv.y);
                float front = 1.0 - smoothstep(0.0, 0.06, grow - i.uv.y);
                float t = _Time.y * _Drift * (1.0 + 1.5 * _Heat);

                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                float facing = dot(normalize(i.normalWS), v);
                float ndv = abs(facing);
                float rim = 1.0 - ndv; rim *= rim;
                float sides = 1.0 - smoothstep(0.0, 0.035, min(i.uv.x, 1.0 - i.uv.x));   // the arc's two ends: where the cover stops
                float top = 1.0 - smoothstep(0.0, 0.04, 1.0 - i.uv.y);

                // hex skin, about 1.6 m cells
                float2 hp = float2(i.uv.x * _ArcM, i.uv.y * _VM) / 1.6;
                float hex = 1.0 - smoothstep(0.02, 0.08, HexEdge(hp));
                float shimmer = 0.55 + 0.45 * sin(i.uv.y * 14.0 - t * 2.0 + i.uv.x * 9.0);
                float scan = step(0.92, frac(i.uv.y * 9.0 - t * 0.5));

                // the slogan band: State words scrolling round the arc, read from in front
                float bandV = (i.uv.y - _BandLo) * _VM / max(_BandM, 0.1);
                float inBand = step(0.0, bandV) * step(bandV, 1.0);
                float wu = i.uv.x * _ArcM / max(_BandM, 0.1) / max(_WordsAspect, 1.0) + t * 0.035;
                float word = SAMPLE_TEXTURE2D(_Words, sampler_Words, float2(wu, saturate(bandV))).r * inBand * saturate((_Show - 0.85) / 0.15) * step(0.0, facing);   // the words light once the dome is up, on its outside only (never mirrored through it)
                float rule = inBand * (1.0 - smoothstep(0.0, 0.045, min(bandV, 1.0 - bandV)));   // a thin line above and below the words
                float flick = 0.85 + 0.15 * sin(t * 23.0 + i.uv.x * 40.0);

                float3 base = lerp(_Colour.rgb, _Hot.rgb, _Heat);
                float3 col = lerp(base, _Ink.rgb, 0.1);
                col += base * (rim * 0.6 + sides * 0.8 + top * 0.5) + float3(1, 1, 1) * (front * 1.2 + _Flash * 0.8);
                col = lerp(col, float3(1.0, 0.97, 1.0) * 1.7, saturate(word * flick));   // the words white-hot on the field
                col += base * cut * 0.8;
                float a = 0.13 + rim * 0.4 + hex * (0.1 + 0.22 * rim) * shimmer + scan * 0.05 + sides * 0.45 + top * 0.25;
                a += word * 0.65 * flick + rule * 0.25 + front * 0.6 + cut * 0.3 + _Flash * 0.25;
                a *= 1.0 + 0.5 * _Heat * (0.5 + 0.5 * sin(t * 9.0));
                a = min(a, 0.82) * saturate(_Show * 3.0);
                return half4(col, a);
            }
            ENDHLSL
        }
    }
}
