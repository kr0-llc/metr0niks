// One shader for every look: vertex-coloured voxels (alpha 0 = glows), lit by the main light with shadows,
// optional cel steps, face-edge lines from the UVs (each voxel face and each primitive face runs 0..1),
// and a saturation knob. The looks only change its properties.
// Grime Micro adds a lattice in object space (_Micro per metre, 20 for the 0.05 m look): every micro voxel has an
// integer hash that drives noise, chipped edges, grime, windows, tags, damage pits and the wet street. _Micro = 0
// takes the original path, so looks 1 to 4 render as before.
Shader "Metr0niks/Voxel"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Flash ("Hit flash", Range(0,1)) = 0
        _Ambient ("Ambient", Color) = (0.42,0.45,0.52,1)
        _ToonSteps ("Toon steps (0 = smooth)", Float) = 0
        _ShadowStrength ("Shadow strength", Range(0,1)) = 0.65
        _EdgeWidth ("Edge width", Range(0,0.3)) = 0.05
        _EdgeAmount ("Edge amount", Range(0,1)) = 0.25
        _EdgeColor ("Edge color", Color) = (0,0,0,1)
        _Glow ("Glow strength", Float) = 1.2
        _Saturation ("Saturation", Float) = 1
        _Emission ("Emission (whole object)", Float) = 0
        _Micro ("Micro voxels per metre (0 = off)", Float) = 0
        _MicroNoise ("Micro noise", Float) = 1
        _MicroChip ("Micro chipped edges", Float) = 1
        _MicroGrime ("Micro grime height", Float) = 1.4
        _MicroTag ("Micro tags", Float) = 1
        _MicroWet ("Micro wet street (ground only)", Float) = 0
        _MicroLine ("Micro lattice lines", Float) = 0.16
        _Baked ("Baked micro mesh (AO in uv.x)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half _Flash;
            half4 _Ambient;
            half _ToonSteps;
            half _ShadowStrength;
            half _EdgeWidth;
            half _EdgeAmount;
            half4 _EdgeColor;
            half _Glow;
            half _Saturation;
            half _Emission;
            float _Micro;
            float _MicroNoise;
            float _MicroChip;
            float _MicroGrime;
            float _MicroTag;
            float _MicroWet;
            float _MicroLine;
            float _Baked;
        CBUFFER_END
        // the cutaway (GDD camera): voxels between the camera and the mech, above head height, are cut in a circle
        float4 _CutCenter;
        float _CutRadius;
        void Cutaway(float3 ws)
        {
            if (_CutRadius <= 0) return;
            float3 fwd = -UNITY_MATRIX_V[2].xyz;
            float3 v = ws - _CutCenter.xyz;
            float along = dot(v, fwd);
            float3 perp = v - along * fwd;
            if (ws.y > _CutCenter.y + 0.6 && along < -0.6 && length(perp) < _CutRadius) clip(-1);
        }

        // The micro-voxel hash: the integer twin of MicroGrid.Hash in C#. Golden values (MicroTests reads this file and
        // checks them): MHash(1,2,3) = 2998343390, (-4,5,6) = 3945881588, (19,0,0) = 1732123203, (100,-3,7) = 4232569635, (0,0,1) = 2909368072.
        uint MHash(int3 p)
        {
            uint h = asuint(p.x * 73856093) ^ asuint(p.y * 19349663) ^ asuint(p.z * 83492791);
            h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
            return h;
        }
        // A window face has two floors of two panes (MicroGrid.Pane): -1 is frame or wall. m.x runs across the face, m.y up.
        int MPane(int2 m)
        {
            int col = (m.x >= 2 && m.x <= 8) ? 0 : ((m.x >= 11 && m.x <= 17) ? 1 : -1);
            int row = (m.y >= 2 && m.y <= 7) ? 0 : ((m.y >= 12 && m.y <= 17) ? 1 : -1);
            return (col < 0 || row < 0) ? -1 : row * 2 + col;
        }
        float MNoise(float2 p)
        {
            float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
            int2 ii = (int2)i;
            float a = (MHash(int3(ii.x, 0, ii.y)) & 1023u) / 1023.0, b = (MHash(int3(ii.x + 1, 0, ii.y)) & 1023u) / 1023.0;
            float c = (MHash(int3(ii.x, 0, ii.y + 1)) & 1023u) / 1023.0, d = (MHash(int3(ii.x + 1, 0, ii.y + 1)) & 1023u) / 1023.0;
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }
        // Grime Micro surface. Edits the vertex colour and glow in place; pud is the puddle amount on the wet street.
        // aux = (cell damage 0..1, exposed-edge mask of the face: bit 0 -u, 1 +u, 2 -v, 3 +v).
        void MicroSurface(float3 posOS, float3 nOS, float2 uv, float2 aux, inout float3 vcol, inout float vglow, out float pud)
        {
            pud = 0;
            float3 an = abs(nOS);
            float3 axis = (an.x > an.y && an.x > an.z) ? float3(sign(nOS.x), 0, 0) : ((an.y > an.z) ? float3(0, sign(nOS.y), 0) : float3(0, 0, sign(nOS.z)));
            float3 q = posOS * _Micro - axis * 0.25;
            int3 mv = (int3)floor(q);
            uint h = MHash(mv);
            float fp = max(max(fwidth(q.x), fwidth(q.y)), fwidth(q.z));   // micro voxels per pixel
            float fade = 1 - smoothstep(0.35, 0.6, fp);                   // noise and lines fade below about 2 px a voxel
            float fadeC = 1 - smoothstep(0.5, 0.9, fp);
            float3 fq = frac(q);
            float2 fa = axis.x != 0 ? fq.yz : (axis.y != 0 ? fq.xz : fq.xy);
            bool vertical = an.y < 0.5;
            bool glowFace = vglow > 0.5;
            float2 fuv = uv * _Micro;
            int2 fm = clamp((int2)floor(fuv), int2(0, 0), int2((int)_Micro - 1, (int)_Micro - 1));
            // the face's u axis is up on +x and back faces (WorldView.Face), so there v runs across: swap to (across, up)
            bool uUp = nOS.x > 0.5 || nOS.z < -0.5;
            int2 pm = uUp ? fm.yx : fm;
            int3 cell = (int3)floor(posOS - axis * 0.01);                 // x, sim z, -sim y - 1
            if (_MicroWet > 0.5)
            {
                // the wet street: low-frequency puddles, lattice noise on the asphalt
                float pn = MNoise(posOS.xz * 0.5) * 0.65 + MNoise(posOS.xz * 1.7) * 0.35;
                pud = smoothstep(0.5, 0.66, pn);
                vcol *= 1 + ((h & 3u) - 1.5) * 0.045 * _MicroNoise * fade;
                vcol *= lerp(1, 0.5, pud);
                float dd = min(min(fa.x, 1 - fa.x), min(fa.y, 1 - fa.y));
                vcol *= 1 - _MicroLine * 0.6 * fade * (1 - smoothstep(0, max(fp, 0.05), dd));
                return;
            }
            if (glowFace && vertical)
            {
                int pane = MPane(pm);
                if (pane < 0) { vcol = vcol * 0.14 + float3(0.03, 0.035, 0.045); vglow = 0; }
                else
                {
                    uint ph = MHash(int3(cell.x * 4 + pane, cell.y, cell.z));
                    vglow = 0.55 + 0.45 * ((ph >> 5) & 7u) / 7.0;
                    if ((ph & 3u) != 0u) vcol = float3(1.0, 0.72, 0.36);   // most panes are sodium-warm, one in four stays cold
                }
            }
            else if (!glowFace)
            {
                vcol *= 1 + ((h & 3u) - 1.5) * 0.055 * _MicroNoise * fade;
                // chipped edges: only exposed (convex) edges of the cell face
                int mask = (int)(aux.y + 0.5);
                if (mask > 0 && _MicroChip > 0)
                {
                    bool e0 = ((mask & 1) != 0 && fuv.x < 1) || ((mask & 2) != 0 && fuv.x > _Micro - 1) || ((mask & 4) != 0 && fuv.y < 1) || ((mask & 8) != 0 && fuv.y > _Micro - 1);
                    bool e1 = ((mask & 1) != 0 && fuv.x < 2) || ((mask & 2) != 0 && fuv.x > _Micro - 2) || ((mask & 4) != 0 && fuv.y < 2) || ((mask & 8) != 0 && fuv.y > _Micro - 2);
                    uint r = (h >> 4) & 7u;
                    if ((e0 && r < 4u) || (e1 && r < 1u)) vcol = lerp(vcol, float3(0.839, 0.808, 0.753), 0.5 * _MicroChip * fadeC);
                }
                // grime: dark at the street, fading out with height (posOS.y is sim height)
                float g = (1 - saturate(posOS.y / max(_MicroGrime, 0.001))) * 0.38 * (0.7 + ((h >> 8) & 3u) * 0.1);
                vcol = lerp(vcol, float3(0.18, 0.157, 0.125), g);
                // tag patches: pink or cyan strokes low on about 3 percent of street walls
                if (_MicroTag > 0 && vertical && cell.y < 3 && (MHash(int3(cell.x * 7 + 3, -cell.z * 5 - 4, cell.y * 11 + 9)) >> 3) % 33u == 0u)
                {
                    int2 t = fm - int2(3, 4);
                    if (t.x >= 0 && t.x < 14 && t.y >= 0 && t.y < 9 && ((uint)(t.x + 2 * t.y) % 7u < 2u || (t.y == 4 && (uint)t.x % 5u < 4u)) && (h & 7u) != 0u)
                    {
                        uint ch = MHash(int3(cell.x, cell.y, cell.z));
                        vcol = ((ch & 1u) != 0u) ? float3(1.0, 0.31, 0.60) : float3(0.25, 0.85, 1.0);
                        vglow = 0.25 * fadeC;
                    }
                }
                // damage pits: a micro voxel goes dark when its hash falls under the cell's damage
                if (aux.x > 0 && ((h >> 16) & 255u) / 255.0 < aux.x * 0.9) vcol = lerp(vcol, float3(0.07, 0.06, 0.05), 0.85);
                // lattice lines
                float dd = min(min(fa.x, 1 - fa.x), min(fa.y, 1 - fa.y));
                vcol *= 1 - _MicroLine * fade * (1 - smoothstep(0, max(fp, 0.05), dd));
            }
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float4 color : COLOR; float2 uv : TEXCOORD2; float fog : TEXCOORD3; float3 positionOS : TEXCOORD4; float3 normalOS : TEXCOORD5; float2 aux : TEXCOORD6; };

            Varyings vert (Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color;
                o.uv = i.uv;
                o.positionOS = i.positionOS.xyz; o.normalOS = i.normalOS; o.aux = i.uv1;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                Cutaway(i.positionWS);
                Light L = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 n = normalize(i.normalWS);
                float lit = saturate(dot(n, L.direction)) * lerp(1, L.shadowAttenuation, _ShadowStrength);
                if (_ToonSteps > 0.5) lit = floor(lit * _ToonSteps + 0.5) / _ToonSteps;

                float3 vcol = i.color.rgb;
                float vglow = 1 - i.color.a;
                float ao = 1, pud = 0;
                if (_Baked > 0.5) ao = i.uv.x;
                if (_Micro > 0.5) MicroSurface(i.positionOS, i.normalOS, i.uv, i.aux, vcol, vglow, pud);
                else if (_Baked > 0.5 && vglow < 0.5)
                {
                    // rig parts: the per-voxel noise comes from the same lattice hash (the mesh is built on the 0.05 m lattice)
                    float3 bn = abs(i.normalOS);
                    float3 bax = (bn.x > bn.y && bn.x > bn.z) ? float3(sign(i.normalOS.x), 0, 0) : ((bn.y > bn.z) ? float3(0, sign(i.normalOS.y), 0) : float3(0, 0, sign(i.normalOS.z)));
                    float3 bq = i.positionOS * 20 - bax * 0.25;
                    uint bh = MHash((int3)floor(bq));
                    float bfp = max(max(fwidth(bq.x), fwidth(bq.y)), fwidth(bq.z));
                    vcol *= 1 + ((bh & 3u) - 1.5) * 0.055 * _MicroNoise * (1 - smoothstep(0.35, 0.6, bfp));
                }

                float3 baseCol = vcol * _Tint.rgb;
                float grey = dot(baseCol, float3(0.299, 0.587, 0.114));
                baseCol = max(0, lerp(grey.xxx, baseCol, _Saturation));

                float3 c = baseCol * (_Ambient.rgb * ao + L.color * lit * lerp(1, ao, 0.6));

                if (_Micro > 0.5 && _MicroWet > 0.5)
                {
                    // wet asphalt: sky in the puddles and a glint of the low sun on the wet
                    float3 V = unity_OrthoParams.w > 0.5 ? UNITY_MATRIX_V[2].xyz : normalize(_WorldSpaceCameraPos - i.positionWS);
                    float wetness = lerp(0.3, 1, pud);
                    float3 R = reflect(-L.direction, n);
                    float sp = pow(saturate(dot(R, V)), lerp(18, 90, pud)) * wetness * lerp(1, L.shadowAttenuation, _ShadowStrength);
                    float fres = pow(1 - saturate(dot(n, V)), 3) * 0.35 + 0.06;
                    c = lerp(c, _Ambient.rgb * 0.8, pud * 0.45);
                    c += L.color * sp * 1.1 + _Ambient.rgb * fres * wetness * 0.6;
                }

                float2 e2 = min(i.uv, 1 - i.uv);
                float edge = 1 - smoothstep(_EdgeWidth * 0.5, _EdgeWidth, min(e2.x, e2.y));
                c = lerp(c, _EdgeColor.rgb, edge * _EdgeAmount);

                float glow = vglow * _Glow + _Emission;
                c += baseCol * glow;
                c = lerp(c, float3(1, 1, 1), _Flash);
                c = MixFog(c, i.fog);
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
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings vert (Attributes i) { Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(i.normalOS); return o; }
            half4 frag (Varyings i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
