// Hardlight/PodBeacon: the light column and the ground ring that mark a drop pod on the floor (kr0, 2026-11-02: "more
// obvious where they are"). Inked, not smooth: the column is a ladder of hatch strokes climbing the shaft, edged in ink.
// One shader, two kinds of material (HlPodFx sets the state):
//   near  (_Cutout 1 for the column): opaque cutout in the Geometry queue, so it writes depth and normals. That matters:
//         the ink pass paints any pixel with no depth as night sky, which would erase a column seen against the sky.
//         The ring is a plain alpha blend on the floor.
//   ghost (_Ghost 1): alpha blended, ZTest Greater, so it only shows where a building hides the pod, as a dim checker
//         pattern: a pod can be found through the district.
// _Ring = 1 turns the same shader into the flat ring (the pickup radius, dashed like a printed stencil).
// _Wall = 1 turns it into the extraction zone's wall (DistrictView.Extract): an open cylinder, uv.y 0 at the floor, a soft rim that
// shows at the silhouette and stays thin face-on, a bright foot line, faint scan lines drifting up (_Drift 0 holds them), and _Fill 0..1
// filling it from the floor up in full colour. Low alpha by design: an enemy behind it always reads. _Fade is its strength.
// _Pulse 0..1 is the breathing or warning flash (HlPodFx, never faster than 3 Hz); _Flash 0..1 whitens it (the fizzle).
Shader "Hardlight/PodBeacon"
{
    Properties
    {
        [HDR] _Colour ("Colour", Color) = (0.27, 0.88, 1, 1)
        _Ink ("Ink rim", Color) = (0.10, 0.09, 0.16, 1)
        _Pulse ("Pulse", Range(0,1)) = 1
        _Flash ("Flash", Range(0,1)) = 0
        _Fade ("Fade", Range(0,1)) = 1
        _Base ("Base world y", Float) = 0
        _Height ("Column height", Float) = 70
        _Ring ("Ring (0 column, 1 ring)", Float) = 0
        _Wall ("Zone wall (1 wall)", Float) = 0
        _Fill ("Wall fill 0..1", Range(0,1)) = 0
        _Drift ("Scan, ladder and dash drift (0 still: reduced effects)", Float) = 1
        _Cutout ("Opaque cutout (column)", Float) = 0
        _Ghost ("Occluded ghost", Float) = 0
        _GhostAmount ("Occluded amount", Range(0,1)) = 0.55
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
        [Enum(Off,0,On,1)] _ZWrite ("ZWrite", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Src", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "HlInk.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Colour;
            half4 _Ink;
            float _Pulse;
            float _Flash;
            float _Fade;
            float _Base;
            float _Height;
            float _Ring;
            float _Wall;
            float _Fill;
            float _Drift;
            float _Cutout;
            float _Ghost;
            float _GhostAmount;
        CBUFFER_END

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; };

        Varyings vert (Attributes i)
        {
            Varyings o;
            o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(i.normalOS);
            o.uv = i.uv;
            return o;
        }

        // coverage 0..1 and the colour of this pixel. Cutout materials clip on it, blended ones use it as alpha.
        float Shade (Varyings i, out float3 col)
        {
            col = _Colour.rgb;
            float a;
            if (_Ring > 0.5)
            {
                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);
                float ang = atan2(p.y, p.x) / 6.2831853 + 0.5;
                // outer band: dashed stencil ticks that turn slowly; inner band: a thin solid line; a faint hatched disc
                float dash = step(0.5, frac(ang * 28.0 + _Time.y * 0.08 * _Drift));
                float band = smoothstep(0.78, 0.80, r) * (1.0 - smoothstep(0.97, 0.99, r));
                float thin = smoothstep(0.70, 0.71, r) * (1.0 - smoothstep(0.725, 0.735, r));
                float hatch = step(0.5, frac((p.x + p.y) * 7.0)) * (1.0 - smoothstep(0.66, 0.70, r)) * 0.22;
                a = saturate(band * (0.55 + 0.45 * dash) + thin * 0.9 + hatch);
                // ink edge on the outer band so it shows on a pale deck
                float rim = band * (1.0 - smoothstep(0.80, 0.83, r)) + band * smoothstep(0.95, 0.97, r);
                col = lerp(col, _Ink.rgb, saturate(rim) * 0.85);
                a *= _Fade;
            }
            else if (_Wall > 0.5)
            {
                float h = saturate(i.uv.y);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                float ndv = abs(dot(normalize(i.normalWS), v));
                float rim = (1.0 - ndv) * (1.0 - ndv);                              // soft fresnel: strong at the silhouette, thin face-on
                float top = 1.0 - smoothstep(0.3, 1.0, h);                          // fades out toward the top: a bubble, not a box
                float foot = 1.0 - smoothstep(0.0, 0.05, h);                        // a bright line where it meets the floor
                float scan = step(0.86, frac(h * 5.0 - _Time.y * 0.12 * _Drift));   // faint lines drifting slowly up
                float filled = 1.0 - smoothstep(_Fill - 0.02, _Fill, h);            // the charge, from the floor up
                filled *= step(0.001, _Fill);
                col = lerp(lerp(_Colour.rgb, _Ink.rgb, 0.35), _Colour.rgb * 1.3, filled);
                a = (0.04 + rim * 0.26 + scan * 0.06 + filled * 0.08) * top + foot * 0.45;
                a = min(a, 0.5) * _Fade;
            }
            else
            {
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                float ndv = abs(dot(normalize(i.normalWS), v));
                float h = saturate((i.positionWS.y - _Base) / max(_Height, 1.0));
                // a ladder of strokes climbing the shaft, edged in ink where the shaft turns away
                float b = frac(i.positionWS.y * 0.11 - _Time.y * 0.45 * _Drift);
                float stroke = step(0.42, b);
                col = lerp(_Ink.rgb, col, smoothstep(0.12, 0.34, ndv));
                float rail = 1.0 - smoothstep(0.10, 0.22, ndv);                  // the two edges of the shaft always show
                a = saturate(max(stroke, rail));
                float fall = 1.0 - h * h;                                         // thins out toward the top, as a halftone when cut out
                a *= fall * _Fade;
                a = max(a, (1.0 - smoothstep(0.0, 0.02, h)) * _Fade);            // a solid foot where the shaft meets the pad
            }
            col = lerp(col, float3(1.0, 0.98, 0.94) * 3.0, _Flash);
            col *= lerp(0.7, 1.6, _Pulse);
            return a;
        }

        // the cut: a printed halftone (HlBayer) so the fade reads as ink dots, not a soft alpha
        void Cut (Varyings i)
        {
            float3 c;
            float a = Shade(i, c);
            if (_Cutout > 0.5) clip(a - HlBayer(i.positionCS.xy) * 0.98);
        }
        ENDHLSL

        Pass
        {
            Name "Beacon"
            Tags { "LightMode"="UniversalForward" }
            ZTest [_ZTest] ZWrite [_ZWrite] Blend [_Src] [_Dst]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag (Varyings i) : SV_Target
            {
                float3 col;
                float a = Shade(i, col);
                if (_Cutout > 0.5) { clip(a - HlBayer(i.positionCS.xy) * 0.98); return half4(col, 1); }
                if (_Ghost > 0.5)
                {
                    // behind a building: a checker ghost, dimmer, so it reads as "through the wall"
                    float2 px = floor(i.positionCS.xy);
                    a *= _GhostAmount * fmod(px.x + px.y, 2.0) * 1.4;
                }
                a *= lerp(0.5, 1.0, _Pulse);
                return half4(col, saturate(a));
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
            half frag (Varyings i) : SV_Target { Cut(i); return 0; }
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
            half4 frag (Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                Cut(i);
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
