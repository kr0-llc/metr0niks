// Hardlight/Neon: sign faces, graffiti and cables. Where the mask (red channel) is set the vertex colour shines
// (times _Intensity; HDR above 1 blooms), elsewhere the dark backing shows. A slow hum, never a flicker:
// each sign breathes between 88% and 100% on its own phase (vertex alpha). Uses the see-through stipple too.
// The Undercity pass (UndercityDressing, SignGlyphs; 2026-11-22) adds, without a keyword or a property: uv1.z = -1 (Solid) lights the
// vertex colour with no mask (glyph strokes, tube rings, sign fields, shop-mouth glow), uv1.z = -2 (Line) is solid, fogged like a backing
// and leaves the depth prepass past 60 m (dithered from 45 m) so the ink pass draws no outline on a thin far line; vertex alpha 2 and up
// picks a flicker state: 2 + phase steady, 3 + phase hum, 4 + phase stutter, 5 + phase a dead segment. Alpha under 2 is the old hum.
// Holograms and ads change 8 (`look linenear`, global _HlLineNear set by UndercityLandmark): in the TopDown view (the lens pitched more than 30 degrees
// down) a Line (wires and the string bulbs on them) stipples out within 16 to 26 m of the lens and in the top band of the frame, where the HUD strip
// sits, in every pass. ALU only; no keyword.
Shader "Hardlight/Neon"
{
    Properties
    {
        _MainTex ("Mask (r)", 2D) = "white" {}
        _Back ("Backing colour", Color) = (0.07,0.06,0.12,1)
        _Intensity ("Intensity", Float) = 3
        _Hum ("Hum amount", Range(0,0.3)) = 0.12
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "HlInk.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _Back;
            float _Intensity;
            float _Hum;
        CBUFFER_END
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

        // The flicker states (vertex alpha a >= 2; SignGlyphs.FlickerAlpha). Pure ALU, no branch on a keyword.
        float HlUcHash(float x) { return frac(sin(x * 12.9898) * 43758.5453); }
        float HlUcFlicker(float a)
        {
            float mode = floor(a), ph = frac(a), t = _Time.y + ph * 37.0;
            if (mode < 2.5) return 1.0;                                                    // steady
            if (mode < 3.5) return 1.0 - 0.16 * (0.5 + 0.5 * sin(t * 2.3 + ph * 40.0));   // hum: a slow breathe, a little deeper than the old one
            float cyc = t / (3.0 + ph * 3.0), f = frac(cyc);
            float burst = step(0.86, f) * (1.0 - step(0.97, f));                            // about half a second in every 3 to 6
            float cut = step(0.4, HlUcHash(floor(t * 14.0) + floor(cyc) * 7.0 + ph * 91.0));
            if (mode < 4.5) return 1.0 - burst * cut * 0.88;                               // stutter: off-on bursts
            return 0.1 + 0.5 * burst * (1.0 - cut);                                        // dead segment: dark, catching now and then
        }
        // The Line flag's depth fade: 1 to 45 m, 0 past 60 m (HlDressing's thin cables and lines; SignGlyphs.LineFadeFrom, LineFar)
        void HlLineDepthClip(float flag, float3 ws, float2 pixel)
        {
            if (flag > -1.5) return;
            float f = smoothstep(45.0, 60.0, distance(ws, _WorldSpaceCameraPos));
            clip(HlBayer(pixel) - f - 1e-4);
        }
        float _HlLineNear;   // 1: the near-lens and top-band line fade (UndercityLandmark, `look linenear`); 0 or unset: off
        void HlLineNearClip(float flag, float3 ws, float2 pixel)
        {
            if (flag > -1.5 || _HlLineNear < 0.5) return;
            if (-UNITY_MATRIX_V[2].y > -0.5) return;                                   // the lens's forward: TopDown only (pitch past 30 degrees)
            float3 vs = mul(UNITY_MATRIX_V, float4(ws, 1.0)).xyz;
            float sy = vs.y / max(-vs.z, 1e-3) * abs(UNITY_MATRIX_P[1][1]);           // -1 at the frame's bottom edge, 1 at its top
            float f = max(1.0 - smoothstep(16.0, 26.0, length(vs)), smoothstep(0.5, 0.72, sy));
            clip(HlBayer(pixel) - f - 1e-4);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float3 uv1 : TEXCOORD1; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float3 positionWS : TEXCOORD1; float fog : TEXCOORD2; float3 uv1 : TEXCOORD3; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = TRANSFORM_TEX(i.uv, _MainTex);
                o.color = i.color; o.uv1 = i.uv1;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                HlClipColour(i.positionWS, i.positionCS.xy);
                HlLineNearClip(i.uv1.z, i.positionWS, i.positionCS.xy);
                float m = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).r;
                bool solid = i.uv1.z < -0.5;
                if (solid) m = 1.0;
                float hum = i.color.a < 1.99 ? 1.0 - _Hum * (0.5 + 0.5 * sin(_Time.y * 1.7 + i.color.a * 40.0)) : HlUcFlicker(i.color.a);
                float3 glow = i.color.rgb * _Intensity * hum;
                glow *= min(1.0, 1.18 / max(max(glow.r, max(glow.g, glow.b)), 0.001));     // look 5: signs stay flat pink or cyan; a clamp keeps them from blooming to white blobs
                float3 c;
                float keep = m;
                if (i.uv1.z > 0.01)
                {
                    // look 7: a proper sign panel (uv1 = panel 0..1 and aspect): ink frame, tinted lit field, cream-cored glyphs, soft glow
                    float2 p = i.uv1.xy; float A = i.uv1.z;
                    float2 q = (p - 0.5) / 0.84 + 0.5;
                    float inner = step(0.0, q.x) * step(q.x, 1.0) * step(0.0, q.y) * step(q.y, 1.0);
                    float g = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).r * inner;
                    float bl = SAMPLE_TEXTURE2D_BIAS(_MainTex, sampler_MainTex, i.uv, 3.0).r * inner;
                    float d = min(min(p.x * A, (1.0 - p.x) * A), min(p.y, 1.0 - p.y));
                    float aa = max(fwidth(d), 0.002) * 1.5;
                    float ring = smoothstep(0.045 - aa, 0.045 + aa, d) * (1.0 - smoothstep(0.078 - aa, 0.078 + aa, d));
                    float ring2 = smoothstep(0.115 - aa, 0.115 + aa, d) * (1.0 - smoothstep(0.13 - aa, 0.13 + aa, d)) * 0.55;
                    float3 col = glow;
                    float3 field = _Back.rgb + col * (0.2 + 0.12 * bl);
                    float3 core = lerp(col, float3(1.0, 0.93, 0.82) * 0.95, 0.32);
                    c = lerp(field, core, g);
                    c = lerp(c, col * 0.95, saturate(ring + ring2));
                    keep = saturate(g + ring + ring2 + 0.45);
                }
                else c = lerp(_Back.rgb, glow, m);
                if (i.uv1.z < -1.5) keep = 0.0;   // a line is a dark wire, fogged like a backing
                // fog only on the backing; the neon cuts through the haze like on the boards
                c = lerp(MixFog(c, i.fog), c, keep);
                return half4(c, 1);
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
            struct Attributes { float4 positionOS : POSITION; float3 uv1 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float flag : TEXCOORD1; };
            Varyings vert (Attributes i) { Varyings o; o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.flag = i.uv1.z; return o; }
            half frag (Varyings i) : SV_Target { HlClipDepth(i.positionWS); HlLineDepthClip(i.flag, i.positionWS, i.positionCS.xy); HlLineNearClip(i.flag, i.positionWS, i.positionCS.xy); return 0; }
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
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float3 uv1 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; float flag : TEXCOORD2; };
            Varyings vert (Attributes i) { Varyings o; o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(i.normalOS); o.flag = i.uv1.z; return o; }
            half4 frag (Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                HlClipDepth(i.positionWS);
                HlLineDepthClip(i.flag, i.positionWS, i.positionCS.xy);
                HlLineNearClip(i.flag, i.positionWS, i.positionCS.xy);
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
