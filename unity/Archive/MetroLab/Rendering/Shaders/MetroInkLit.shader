// MetroLab/InkLit: Metro Lab's ink-and-wash surface. Three flat tone bands per face (lit, mid, shadow) with a slow
// pigment bloom and a little granulation, hatching on the shadow faces (world space near, screen space far, so it
// fades into the haze and never aliases), and windows that are not a grid of bright quads: a sparse hashed subset
// is lit in warm sodium (a few cyan or pink signs), the rest is dark glass, and every pane gets an ink frame.
// Colour roles (Showcase Street only, _MWinGate.x = 1, set by MetroStreetLights from MetroPlan.Gallery): a per-8 m-cell
// mask says where brand pink and cyan windows may show (r: Slum, Market, Undercity lots, the Bazaar and the Chop Shop)
// and where glass is a lit transit hall (g: the Junction and terminal glass at deck height). Elsewhere the pink subset
// stays warm and the cyan subset turns cool office white. Gate 0 (the procedural city) draws exactly as before.
// The black outline, pigment pooling, haze and paper come from the MetroInkOutline pass. Globals: MetroInkLook.
Shader "MetroLab/InkLit"
{
    Properties
    {
        _BaseColor ("Base colour", Color) = (0.8,0.78,0.72,1)
        [HDR] _EmissionColor ("Emission (HDR, blooms above 1)", Color) = (0,0,0,1)
        _WindowMode ("Window: 0 none, 1 glass, 2 lit warm, 3 lit cyan", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "MetroInkNoise.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _EmissionColor;
            float _WindowMode;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4 _MRamp;        // x lit threshold, y mid threshold, z wobble
            float4 _MShadowTint;
            float4 _MHatch;       // x amount, y world lines per metre, z screen px between lines, w metres where world hatch hands over
            float4 _MHatchColor;
            float4 _MWin;         // x lit fraction, y frame metres, z frame fade from m, w frame fade to m
            float4 _MWinWarm, _MWinGlass, _MLineColor;
            float4 _MWinGate;     // x 1 = colour roles on, y 1 / cell metres, z transit deck height (m), w unused
            float4 _MWinMaskSize; // x cells along x, y cells along z
            TEXTURE2D(_MWinMask); // r crew or shop colour allowed, g transit glass

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings vert (Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }

            // ink coverage 0..1 of one set of lines along coordinate u (period 1), faded out where they get too dense
            float HatchLines(float u, float width)
            {
                float w = fwidth(u);
                float d = abs(frac(u) - 0.5) * 2;
                float stroke = 1 - smoothstep(width, width + w * 1.5, d);
                return stroke * saturate(1.3 - w * 5.0);
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 ws = i.positionWS;
                float3 n = normalize(i.normalWS);
                float dist = distance(ws, _WorldSpaceCameraPos);
                float scale = _ScreenParams.y / 1080.0;

                // ---- wash: slow pigment bloom + faint granulation, flat otherwise
                float bloom = InkFbm3(ws * 0.11);
                float gran = InkNoise3(ws * 7.0);
                float3 albedo = _BaseColor.rgb * (0.88 + 0.24 * bloom) * (0.97 + 0.06 * gran);
                if (abs(n.y) < 0.5) albedo *= lerp(0.74, 1.0, smoothstep(0.0, 36.0, ws.y));   // walls darken toward the street, like pooled grime

                // ---- three flat bands from the moon
                Light L = GetMainLight();
                float ndl = saturate(dot(n, L.direction));
                float wob = (InkNoise3(ws * 0.35) - 0.5) * _MRamp.z * 6.0;
                float band = ndl > _MRamp.x + wob ? 1.0 : (ndl > _MRamp.y + wob ? 0.5 : 0.0);
                float3 litCol = albedo * lerp(float3(1, 1, 1), L.color, 0.35) * 0.86;
                float3 shadowCol = albedo * _MShadowTint.rgb;
                float3 c = lerp(shadowCol, litCol, band == 1.0 ? 1.0 : (band == 0.5 ? 0.72 : 0.0));

                // ---- windows: sparse lit subset, dark glass, ink frames
                float winMode = _WindowMode;
                if (winMode > 0.5 && abs(n.y) < 0.5)
                {
                    bool zWall = abs(n.z) > abs(n.x);
                    float u = zWall ? ws.x : ws.z;
                    float2 cellF = float2(u * 0.5, ws.y * 0.25);
                    float2 cell = floor(cellF);
                    float2 loc = frac(cellF);
                    float uM = loc.x * 2.0, vM = (loc.y - 0.5) * 4.0;     // metres inside the 2 x 2 m pane
                    float wall = floor(((zWall ? ws.z : ws.x) + 0.5) * 0.5);
                    float h = InkHash13(float3(cell, wall));
                    float h2 = InkHash13(float3(cell + 17.0, wall + 5.0));
                    float h3 = InkHash13(float3(cell + 41.0, wall + 9.0));
                    // colour roles: what this pane's 8 m cell allows (sampled 1 m inside the face, so a face on the lot's edge reads its own lot)
                    float crew = 1.0, transit = 0.0;
                    if (_MWinGate.x > 0.5)
                    {
                        int2 mc = clamp(int2(floor((ws.xz - n.xz) * _MWinGate.y)), int2(0, 0), int2(_MWinMaskSize.xy) - 1);
                        float4 m = LOAD_TEXTURE2D(_MWinMask, mc);
                        crew = m.r > 0.5 ? 1.0 : 0.0;
                        transit = m.g > 0.5 && ws.y > _MWinGate.z - 2.0 ? 1.0 : 0.0;
                    }
                    float3 pane = _MWinGlass.rgb * (0.85 + 0.45 * saturate(vM * 0.5)) * lerp(0.7, 1.2, band);
                    // a lit glass hall (canon junction-station-v1): pale cyan-slate wash, lighter toward the top of each pane, still under the ink frames
                    if (transit > 0.5) pane = lerp(float3(0.42, 0.55, 0.68), float3(0.70, 0.84, 0.90), saturate(vM * 0.5)) * lerp(0.86, 1.04, band);
                    if (winMode > 1.5 && (h < _MWin.x || (transit > 0.5 && winMode > 2.5)))
                    {
                        float3 warm = lerp(_MWinWarm.rgb * 0.8, float3(1.0, 0.82, 0.5), h2 * h2);
                        float3 lit = warm;
                        if (winMode > 2.5)
                        {
                            if (transit > 0.5) lit = float3(0.48, 0.90, 1.0);                         // the hall's lit band: transit signage cyan
                            else if (h3 < 0.28) lit = crew > 0.5 ? float3(0.22, 0.86, 0.98) : float3(0.80, 0.86, 0.90);   // cyan only where allowed, else office white
                        }
                        else if (h3 < 0.035 && crew > 0.5) lit = float3(1.0, 0.31, 0.6);
                        lit *= 0.82 + 0.18 * saturate(vM * 0.5 + 0.2);       // curtain: brighter at the sill
                        pane = lit;
                    }
                    float fwid = fwidth(u) + fwidth(ws.y);
                    float dEdge = min(min(uM, 2.0 - uM), min(vM, 2.0 - vM));
                    float frame = 1 - smoothstep(_MWin.y, _MWin.y + fwid * 1.2 + 0.001, dEdge);
                    float mull = 1 - smoothstep(0.05, 0.05 + fwid * 1.2 + 0.001, abs(uM - 1.0));
                    frame = max(frame, mull * 0.9);
                    frame *= 1 - smoothstep(_MWin.z, _MWin.w, dist);
                    c = lerp(pane, _MLineColor.rgb, saturate(frame));
                }
                else
                {
                    // ---- hatching on the shadow faces: world-space lines near, screen-space lines far
                    float3 an = abs(n);
                    float2 huv = an.y > an.x && an.y > an.z ? ws.xz : (an.x > an.z ? ws.zy : ws.xy);
                    huv += (float2(InkNoise3(ws * 0.7), InkNoise3(ws * 0.7 + 11.0)) - 0.5) * 0.6;
                    float hn1 = HatchLines((huv.x + huv.y) * 0.7071 * _MHatch.y, 0.16);
                    float2 sp = i.positionCS.xy / (_MHatch.z * scale);
                    float dir = an.x > an.z ? 1.0 : -1.0;
                    float hf1 = HatchLines((sp.x * dir + sp.y) * 0.7071, 0.2);
                    float hf2 = HatchLines((sp.x * dir - sp.y) * 0.7071, 0.18);
                    float far = smoothstep(_MHatch.w * 0.7, _MHatch.w * 1.5, dist);
                    float h1 = lerp(hn1, hf1, far);
                    float hatch = band < 0.5 ? h1 : 0.0;
                    if (false) hatch = max(hatch, lerp(HatchLines((huv.x - huv.y) * 0.7071 * _MHatch.y * 1.1, 0.14), hf2, far) * 0.8);
                    c = lerp(c, _MHatchColor.rgb, saturate(hatch * _MHatch.x));

                    // ---- inked panel seams and rain streaks on walls: floor slabs every 4 m, bays every 8 m
                    if (an.y < 0.5)
                    {
                        float u = an.z > an.x ? ws.x : ws.z;
                        float fwid = fwidth(u) + fwidth(ws.y);
                        float fy = frac(ws.y * 0.25), fu = frac(u * 0.125);
                        float seamY = 1 - smoothstep(0.06, 0.06 + fwid * 1.1 + 0.001, min(fy, 1 - fy) * 4.0);
                        float seamU = 1 - smoothstep(0.05, 0.05 + fwid * 1.1 + 0.001, min(fu, 1 - fu) * 8.0);
                        float seam = max(seamY, seamU * 0.7) * (1 - smoothstep(60.0, 220.0, dist)) * (_EmissionColor.r + _EmissionColor.g + _EmissionColor.b < 0.01 ? 1.0 : 0.0);
                        c = lerp(c, _MLineColor.rgb, seam * 0.38);
                        c = lerp(c, float3(1.0, 0.62, 0.30) * albedo * 1.5, 0.22 * (1 - smoothstep(0.0, 16.0, ws.y)));   // sodium bounce from the street on the lower floors
                        float streak = InkNoise2(float2(u * 1.7, ws.y * 0.04 + floor((an.z > an.x ? ws.z : ws.x) * 0.1) * 3.7));
                        c *= 1 - 0.2 * smoothstep(0.6, 0.85, streak) * saturate(1.2 - ws.y / 80.0);
                    }
                }

                c += _EmissionColor.rgb;
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float3 _LightDirection;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            float4 vert (Attributes i) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                float3 nw = TransformObjectToWorldNormal(i.normalOS);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, nw, _LightDirection));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }
            half4 frag () : SV_Target { return 0; }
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
            struct Attributes { float4 positionOS : POSITION; };
            float4 vert (Attributes i) : SV_POSITION { return TransformObjectToHClip(i.positionOS.xyz); }
            half frag () : SV_Target { return 0; }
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
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings vert (Attributes i) { Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(i.normalOS); return o; }
            half4 frag (Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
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
