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
            half4 _NetCyan, _Base;
            float _LinePx;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = i.uv;
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float2 d = min(i.uv, 1 - i.uv) / max(fwidth(i.uv), 1e-5);   // distance to the quad edge in pixels
                float edge = 1 - smoothstep(_LinePx * 0.5, _LinePx, min(d.x, d.y));
                float3 c = _Base.rgb + _NetCyan.rgb * (0.06 + 0.1 * saturate(n.y * 0.5 + 0.5));
                c += _NetCyan.rgb * edge * 1.1;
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
