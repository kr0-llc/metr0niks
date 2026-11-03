// Hardlight/Neon: sign faces, graffiti and cables. Where the mask (red channel) is set the vertex colour shines
// (times _Intensity; HDR above 1 blooms), elsewhere the dark backing shows. A slow hum, never a flicker:
// each sign breathes between 88% and 100% on its own phase (vertex alpha). Uses the see-through stipple too.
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
                float m = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).r;
                float hum = 1.0 - _Hum * (0.5 + 0.5 * sin(_Time.y * 1.7 + i.color.a * 40.0));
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
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };
            Varyings vert (Attributes i) { Varyings o; o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); return o; }
            half frag (Varyings i) : SV_Target { HlClipDepth(i.positionWS); return 0; }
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
            half4 frag (Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                HlClipDepth(i.positionWS);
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
