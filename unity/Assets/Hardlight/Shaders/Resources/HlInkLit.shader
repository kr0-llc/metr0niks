// Hardlight/InkLit: InkPoc's ink-and-wash surface (copied, InkPoc stays untouched) tuned for the Hardlight boards,
// plus: the see-through stipple between the chase camera and the mech (HlInk.hlsl), optional vertex colour
// (set dressing meshes carry their colours per vertex) and a darker grime band at the foot of walls.
// Scene-wide knobs are InkPoc's InkLook globals; Hardlight's are set by Hardlight.Runtime.Feel.HlLook.
Shader "Hardlight/InkLit"
{
    Properties
    {
        _BaseColor ("Base colour", Color) = (0.8,0.78,0.72,1)
        _BaseMap ("Base map (optional)", 2D) = "white" {}
        [HDR] _EmissionColor ("Emission (HDR, blooms above 1)", Color) = (0,0,0,1)
        _NetColor ("Netsight fill (alpha 0 = none)", Color) = (0,0,0,0)
        _WashScale ("Wash scale (per metre)", Float) = 0.3
        _HatchDensity ("Hatch density multiplier", Float) = 1
        _UseVertexColor ("Multiply by vertex colour", Float) = 0
        _MapSaturation ("Base map saturation (baked ink textures)", Float) = 1
        _SeeThrough ("Fade out as a blocker between the camera and the mech (0 for actors)", Float) = 1
        _MapGamma ("Base map gamma (above 1 deepens the light areas of baked ink textures)", Float) = 1
        _Grime ("Grime band at the foot (m)", Float) = 0
        _GradeAmount ("Crew grade: gradient-map the baked texture (0 off)", Range(0,1)) = 0
        _GradeDark ("Grade dark", Color) = (0.28,0.19,0.2,1)
        _GradeMid ("Grade mid", Color) = (0.78,0.52,0.34,1)
        _GradeLight ("Grade light", Color) = (0.97,0.86,0.7,1)
        _GradeKeep ("Grade keeps saturated pink (0..1)", Range(0,1)) = 0.8
        _GradeKeepLo ("Grade keep: red-minus-green where it starts", Float) = 0.18
        _GradeKeepHi ("Grade keep: red-minus-green where it is full", Float) = 0.42
        _GradeGamma ("Grade: texture luma gamma (below 1 lifts)", Float) = 1
        _GradeGain ("Grade: texture luma gain", Float) = 1.15
        _Flash ("Hit flash", Range(0,1)) = 0
        _FlashColor ("Hit flash colour", Color) = (1,0.31,0.6,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Assets/InkPoc/InkRender/Shaders/InkNoise.hlsl"
        #include "HlInk.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float4 _BaseMap_ST;
            half4 _EmissionColor;
            half4 _NetColor;
            float _WashScale;
            float _HatchDensity;
            float _UseVertexColor;
            float _MapSaturation;
            float _MapGamma;
            float _SeeThrough;
            float _Grime;
            half _Flash;
            half4 _GradeDark; half4 _GradeMid; half4 _GradeLight; float _GradeAmount; float _GradeKeep; float _GradeKeepLo; float _GradeKeepHi; float _GradeGamma; float _GradeGain;
            half4 _FlashColor;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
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
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float _InkWash;
            float _InkHatch;
            float _InkHatchScale;
            float4 _InkRamp;
            float4 _InkShadowTint;
            float4 _InkHatchColor;
            float _InkNetsight;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float fog : TEXCOORD2; float2 uv : TEXCOORD3; float4 color : COLOR; };

            Varyings vert (Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.fog = ComputeFogFactor(p.positionCS.z);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.color = i.color;
                return o;
            }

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
                if (_SeeThrough > 0.5) HlClipColour(ws, i.positionCS.xy);
                float3 n = normalize(i.normalWS);

                float3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                tex = lerp(dot(tex, float3(0.299, 0.587, 0.114)).xxx, tex, _MapSaturation);
                tex = pow(max(tex, 0.0001), _MapGamma);
                if (_GradeAmount > 0.001)
                {
                    // the boards' mechs are warm tan and rust with pink lights: map the baked magenta-and-blue ink onto a tan ramp, keep the strongly pink bits
                    float gl = saturate(pow(max(dot(tex, float3(0.299, 0.587, 0.114)), 0.0001), _GradeGamma) * _GradeGain);
                    float3 gm = gl < 0.5 ? lerp(_GradeDark.rgb, _GradeMid.rgb, gl * 2) : lerp(_GradeMid.rgb, _GradeLight.rgb, (gl - 0.5) * 2);
                    float keep = smoothstep(_GradeKeepLo, _GradeKeepHi, tex.r - tex.g) * _GradeKeep;
                    tex = lerp(tex, lerp(gm, tex, keep), _GradeAmount);
                }
                float3 albedo = _BaseColor.rgb * tex * lerp(float3(1, 1, 1), i.color.rgb, _UseVertexColor);
                float w = InkFbm3(ws * _WashScale);
                float rim = smoothstep(0.28, 0.48, w) * (1 - smoothstep(0.48, 0.56, w));
                float gran = InkNoise3(ws * 9.0);
                float washMul = (0.84 + 0.32 * w) * (1 - 0.16 * rim) * (0.96 + 0.08 * gran);
                albedo *= lerp(1, washMul, _InkWash);
                // grime: the foot of a wall is darker and dirtier (the boards' streets), fading out over _Grime metres
                if (_Grime > 0 && abs(n.y) < 0.5) albedo *= lerp(0.62 + 0.12 * gran, 1.0, saturate((ws.y - 1.0) / _Grime + (w - 0.5) * 0.6));

                // facade ink detail: floor lines, pilasters and a window grid on plain walls (not on set dressing, which carries
                // its own vertex colours), faded out with distance so far towers stay clean
                float3 winGlow = 0;
                if (_UseVertexColor < 0.5 && abs(n.y) < 0.5 && _EmissionColor.r + _EmissionColor.g + _EmissionColor.b < 0.02)
                {
                    float u = abs(n.x) > abs(n.z) ? ws.z : ws.x;
                    float fv = ws.y / 3.6;
                    float fu = u / 4.2;
                    float2 cellId = floor(float2(fu, fv));
                    float cr = InkNoise2(cellId * 1.91 + 3.0);
                    float2 f = frac(float2(fu, fv));
                    float fw = fwidth(fu) + fwidth(fv);
                    float fade = saturate(1.5 - distance(ws, _WorldSpaceCameraPos) / 70.0);
                    float above = smoothstep(3.2, 4.0, ws.y);
                    float floorLine = 1 - smoothstep(0.02, 0.02 + fw * 1.5, f.y);
                    float pilaster = (1 - smoothstep(0.015, 0.015 + fw * 1.5, abs(f.x - 0.5 * step(0.5, cr)) )) * step(0.35, cr);
                    float2 win = abs(f - float2(0.5, 0.58));
                    float inWin = (1 - smoothstep(0.26, 0.26 + fw * 1.5, win.x)) * (1 - smoothstep(0.2, 0.2 + fw * 1.5, win.y)) * step(0.28, cr);
                    float frame = inWin * smoothstep(0.2, 0.26, max(win.x * 0.9, win.y * 1.2));
                    float3 ink = float3(0.08, 0.07, 0.15);
                    albedo = lerp(albedo, albedo * float3(0.42, 0.45, 0.66), inWin * above * fade * 0.8);
                    float k7 = frac(cr * 7.3);
                    winGlow = inWin * above * fade * step(0.87, k7) * (k7 > 0.95 ? float3(1.0, 0.31, 0.6) : (k7 > 0.91 ? float3(0.27, 0.88, 1.0) : float3(1.0, 0.78, 0.5))) * 1.1;
                    albedo = lerp(albedo, ink, saturate((floorLine * 0.75 + pilaster * 0.45 + frame * 0.6) * above * fade));
                }

                Light L = GetMainLight(TransformWorldToShadowCoord(ws));
                float ndl = saturate(dot(n, L.direction));
                float lit = ndl * L.shadowAttenuation;
                float wob = (InkNoise3(ws * 2.3) - 0.5) * _InkRamp.z;
                float band = lit > _InkRamp.x + wob ? 1.0 : (lit > _InkRamp.y + wob ? 0.5 : 0.0);

                float3 litCol = albedo * lerp(float3(1, 1, 1), L.color, 0.35);
                float3 shadowCol = albedo * _InkShadowTint.rgb;
                float3 c = lerp(shadowCol, litCol, band == 1.0 ? 1.0 : (band == 0.5 ? 0.62 : 0.0));

                float3 an = abs(n);
                float2 huv = an.y > an.x && an.y > an.z ? ws.xz : (an.x > an.z ? ws.zy : ws.xy);
                huv += (float2(InkNoise3(ws * 1.7), InkNoise3(ws * 1.7 + 11.0)) - 0.5) * 0.08;
                float hs = _InkHatchScale * _HatchDensity;
                float h1 = HatchLines((huv.x + huv.y) * 0.7071 * hs, 0.16);
                float h2 = HatchLines((huv.x - huv.y) * 0.7071 * hs * 1.1, 0.14);
                float hatch = band < 0.5 ? h1 : 0.0;
                hatch = max(hatch, (band < 0.5 && ndl < 0.06) ? h2 * 0.8 : 0.0);
                hatch *= saturate(1.6 - distance(ws, _WorldSpaceCameraPos) / 26.0);
                c = lerp(c, _InkHatchColor.rgb, saturate(hatch * _InkHatch));

                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                {
                    InputData inputData = (InputData)0;
                    inputData.positionWS = ws;
                    inputData.normalWS = n;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light l = GetAdditionalLight(lightIndex, ws, half4(1, 1, 1, 1));
                        float a = l.distanceAttenuation * saturate(dot(n, l.direction) * 0.7 + 0.3);
                        float pool = smoothstep(0.04, 0.07, a) * 0.55 + smoothstep(0.25, 0.3, a) * 0.45;
                        c += (albedo * 0.7 + 0.08) * l.color * pool;
                    LIGHT_LOOP_END
                }
                #endif

                c += _EmissionColor.rgb + winGlow;
                c = lerp(c, _FlashColor.rgb * 1.5, _Flash);
                c = MixFog(c, i.fog);

                if (_InkNetsight > 0.001)
                {
                    float3 net = float3(0.005, 0.02, 0.025);
                    float2 g = abs(frac(ws.xz / 4.0) - 0.5) * 2;
                    float gw = fwidth(ws.x / 4.0) + fwidth(ws.z / 4.0);
                    float grid = (1 - smoothstep(0.03, 0.03 + gw * 2, min(1 - g.x, 1 - g.y))) * saturate(n.y);
                    net += float3(0.05, 0.85, 0.9) * grid * 0.35;
                    net = _NetColor.a > 0 ? _NetColor.rgb * (0.7 + 0.5 * ndl) : net;
                    c = lerp(c, net, _InkNetsight);
                }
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
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };
            Varyings vert (Attributes i) { Varyings o; o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); return o; }
            half frag (Varyings i) : SV_Target { if (_SeeThrough > 0.5) HlClipDepth(i.positionWS); return 0; }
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
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings vert (Attributes i) { Varyings o; o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(i.normalOS); return o; }
            half4 frag (Varyings i) : SV_Target
            {
                if (_SeeThrough > 0.5) HlClipDepth(i.positionWS);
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
