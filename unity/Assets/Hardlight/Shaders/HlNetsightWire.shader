// Netsight vision (HlNetsightVision): a world surface as a hacker wireframe. Navy fill, lines where the face normal changes (derivatives of
// positionWS, so it works on any mesh), a 4 m world grid on ground and walls (fades with distance), fake lit windows on tall walls (dim warm white-tan, so amber stays the cameras), scanlines.
// _Cat picks the category look: 0 world, 1 mech (solid bright contours), 2 mob (dashed contours, flicker), 3 vault (solid, slow pulse),
// 4 pod (white pulse), 5 camera body (dashed), 6 hazard (diagonal hatch). Colours come from HlNetsightVision.Palette (_Line, _Fill).
Shader "Hardlight/NetsightWire"
{
    Properties
    {
        _Line ("Line colour", Color) = (0.27, 0.88, 1, 1)
        _Fill ("Fill", Color) = (0.015, 0.03, 0.075, 1)
        _Glow ("Emissive amount 0..1 (windows)", Float) = 0
        _Cat ("0 world 1 mech 2 mob 3 vault 4 pod 5 camera 6 hazard", Float) = 0
        _LinePx ("Line width (px)", Float) = 1.2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "NetWire"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Line, _Fill; float _Glow, _Cat, _LinePx;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            float H21 (float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                return o;
            }
            // a line every `cell` metres along a coordinate, constant pixel width
            float Grid (float2 p, float cell, float px)
            {
                float2 q = p / cell, w = max(fwidth(q), 1e-5);
                float2 d = abs(frac(q + 0.5) - 0.5) / w;
                return 1 - smoothstep(px * 0.5, px, min(d.x, d.y));
            }
            half4 frag (Varyings i) : SV_Target
            {
                float3 ws = i.positionWS;
                float3 fn = normalize(cross(ddy(ws), ddx(ws)));   // flat face normal
                float3 n = normalize(i.normalWS);
                float3 v = normalize(_WorldSpaceCameraPos - ws);
                float tm = _Time.y;
                // crease: the face normal jumps across an edge
                float crease = saturate((length(fwidth(fn)) - 0.15) * 4.0);
                float ndv = saturate(dot(n, v));
                if (_Cat > 0.5)
                {
                    float3 c = _Line.rgb;   // category colour from the palette (mock: cyan mech, magenta enemy)
                    float cat = _Cat, pat = 1, pulse = 1, hatch = 1;
                    float along = ws.x + ws.z;
                    if (cat > 1.5 && cat < 2.5) { pat = 0.5 + 0.5 * step(0.5, frac(along * 1.6)); pulse = 0.88 + 0.12 * sin(tm * 7.0); }   // mob: dashed, flicker
                    if (cat > 4.5 && cat < 5.5) pat = 0.5 + 0.5 * step(0.5, frac(along * 1.2));                                          // camera: dashed
                    if (cat > 5.5) hatch = 0.35 + 0.65 * step(0.5, frac((ws.x + ws.z + ws.y) * 0.9 - tm * 0.25));                       // hazard: hatch
                    if (cat > 3.5 && cat < 4.5) pulse = 0.65 + 0.35 * sin(tm * 4.0);                                                      // pod pulse
                    if (cat > 2.5 && cat < 3.5) pulse = 0.75 + 0.25 * sin(tm * 1.6);                                                      // vault pulse
                    float rim = pow(1 - ndv, 2.2);
                    float band = Grid(float2(ws.y, ws.y), 0.45, 1.4);               // contour slices
                    float facet = saturate(length(fwidth(fn)) * 3.0);
                    float lit = saturate(dot(fn, normalize(float3(0.4, 0.8, 0.3))) * 0.5 + 0.5);
                    float3 col = (c * (0.10 + 0.22 * lit) + c * (rim * 0.9 + band * 0.55 + crease * 0.9 * pat + facet * 0.3)) * hatch * pulse;
                    col *= 1 - 0.18 * (0.5 + 0.5 * sin(i.positionCS.y * 2.2));
                    return half4(col, 1);
                }
                bool ground = abs(fn.y) > 0.9;
                float2 pl = ground ? ws.xz : (abs(fn.x) > abs(fn.z) ? ws.zy : ws.xy);
                float cell = ground ? 8.0 : 4.0;
                float g = Grid(pl, cell, _LinePx);
                float sub = ground ? Grid(pl, 1.0, 1.0) * 0.25 : 0;
                float dist = distance(ws, _WorldSpaceCameraPos);
                float fade = saturate(1.2 - dist / 220.0);
                float light = saturate(dot(fn, normalize(float3(0.3, 0.9, 0.2))) * 0.5 + 0.5);
                float3 fill = _Fill.rgb * (0.6 + 1.2 * light);
                // fake lit windows on tall faces: a 4 x 3.5 m cell grid, about a third lit, cyan to amber
                float3 win = 0;
                if (!ground && abs(fn.y) < 0.3 && ws.y > 2.5)
                {
                    float2 cid = floor(float2(pl.x / 4.0, ws.y / 3.5));
                    float2 f = frac(float2(pl.x / 4.0, ws.y / 3.5));
                    float on = step(0.66, H21(cid + floor(ws.xz * 0.01))) * step(0.15, f.x) * step(f.x, 0.85) * step(0.25, f.y) * step(f.y, 0.75);
                    float3 tint = lerp(float3(1.0, 0.7, 0.25), float3(0.3, 0.9, 1.0), H21(cid.yx + 7.0));
                    win = tint * on * 0.55 * (0.8 + 0.2 * sin(tm * 2 + H21(cid) * 6));
                }
                float ln = saturate(max(g * 0.55, crease)) * fade;
                float3 col = fill + _Line.rgb * (ln + sub * fade) + win * fade + _Line.rgb * _Glow * 0.6;
                col += _Line.rgb * 0.05 * pow(1 - ndv, 3.0);
                col *= 1 - 0.3 * (0.5 + 0.5 * sin(i.positionCS.y * 2.2));
                return half4(col, 1);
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 p : POSITION; };
            struct V { float4 p : SV_POSITION; };
            V vert (A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); return o; }
            half frag (V i) : SV_Target { return 0; }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 p : SV_POSITION; float3 n : TEXCOORD0; };
            V vert (A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag (V i) : SV_Target { return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
}
