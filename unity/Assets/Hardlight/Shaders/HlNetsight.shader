// Copy of RaidLab/Netsight for the Hardlight M3 overlay (RaidLab is read-only).
// Raid Lab Netsight hologram for the district chunks, after the web lab (level-concepts/ink-raid/ink.js):
// near-black faces with a faint cyan wash by facing, and cyan lines along every greedy quad's edge.
// The mesher's UVs run 0..1 per quad, so fwidth keeps the lines a constant pixel width at any distance.
Shader "Hardlight/Netsight"
{
    Properties
    {
        _NetCyan ("Line colour", Color) = (0.27, 0.88, 1, 1)
        _Base ("Background", Color) = (0.02, 0.03, 0.07, 1)
        _LinePx ("Line width (px)", Float) = 1.2
        _Reveal ("Reveal (0 off, 1 on; eased by NetsightView)", Range(0,1)) = 1
        _Scan ("Scanline strength", Range(0,1)) = 0.35
        _Boil ("Line boil", Range(0,1)) = 0.5
        _Ground ("Ground tint", Color) = (0.03, 0.1, 0.12, 1)
        _GridCell ("Ground grid cell (m)", Float) = 8
        _GridTop ("Ground grid below this height (m)", Float) = 2.2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Netsight"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _NetCyan, _Base, _Ground;
            float _LinePx, _Reveal, _Scan, _Boil, _GridCell, _GridTop;
            CBUFFER_END
            float _HlCalm;     // global, set by NetsightView: 1 with reduced effects (no boil, no sweep)
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; float3 positionWS : TEXCOORD2; };
            float Hash21 (float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = i.uv;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float calm = _HlCalm, tm = _Time.y;
                // boil: the quad edges shimmer a fraction of a pixel and breathe in brightness, each quad on its own phase
                float2 cell = floor(i.uv * 4.0);
                float ph = Hash21(floor(i.positionCS.xy / 90.0)) * 6.2831;
                float wob = (1 - calm) * _Boil * (sin(tm * 3.1 + ph + i.uv.y * 40.0) * 0.6 + sin(tm * 5.3 + ph) * 0.3);
                float2 d = min(i.uv, 1 - i.uv) / max(fwidth(i.uv), 1e-5) + wob;   // distance to the quad edge in pixels
                float edge = 1 - smoothstep(_LinePx * 0.5, _LinePx, min(d.x, d.y));
                edge *= 1 - (1 - calm) * _Boil * 0.25 * (0.5 + 0.5 * sin(tm * 7.0 + ph * 3.0));
                // scanlines: fine horizontal bars in screen space, and one soft bright band sweeping down every 4 s
                float row = i.positionCS.y;
                float bars = 1 - _Scan * 0.5 * (0.5 + 0.5 * sin(row * 2.2));
                float sweepY = frac(tm * 0.25) * _ScreenParams.y;
                float band = (1 - calm) * exp(-pow((row - sweepY) / 28.0, 2.0)) * _Scan;
                float3 c = _Base.rgb + _NetCyan.rgb * (0.06 + 0.1 * saturate(n.y * 0.5 + 0.5));
                // the ground: a tinted wash with a faint survey grid, heavier every fourth cell (the paper map's ground)
                float gnd = step(0.85, n.y) * step(i.positionWS.y, _GridTop);
                float2 gp = i.positionWS.xz / _GridCell;
                float2 gw = max(fwidth(gp) * 1.2, 1e-4);
                float2 gl = 1 - smoothstep(0.0, gw, abs(frac(gp - 0.5) - 0.5));
                float2 gq = gp * 0.25;
                float2 gm = 1 - smoothstep(0.0, gw * 0.375, abs(frac(gq - 0.5) - 0.5));
                float grid = max(gl.x, gl.y) * 0.22 + max(gm.x, gm.y) * 0.3;
                c = lerp(c, _Ground.rgb + _NetCyan.rgb * grid, gnd * 0.92);
                c += _NetCyan.rgb * edge * 1.1 * (1 - gnd * 0.6);
                c = c * bars + _NetCyan.rgb * band * 0.35;
                c *= _Reveal;
                return half4(c, 1);
            }
            ENDHLSL
        }

        // Depth and normals so the ink outline pass sees these surfaces (without them Netsight reads them as sky).
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 vert (float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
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
