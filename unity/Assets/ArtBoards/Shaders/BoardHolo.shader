// Art boards only (Hardlight): additive hologram voxels with scan lines and a fresnel edge.
Shader "Metr0niks/ArtBoards/BoardHolo"
{
    Properties
    {
        _Gain ("Gain", Float) = 1.6
        _Lines ("Scan lines per metre", Float) = 24
        _Fill ("Fill", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Name "Holo"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Gain, _Lines, _Fill;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float4 color : COLOR; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS; o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color;
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                float3 base = SRGBToLinear(i.color.rgb);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float fres = pow(1 - saturate(abs(dot(normalize(i.normalWS), v))), 2);
                float scan = step(0.5, frac(i.positionWS.y * _Lines));
                float k = (_Fill + (1 - _Fill) * scan) * (0.6 + 0.4 * i.color.a) + fres;
                return half4(base * k * _Gain, 1);
            }
            ENDHLSL
        }
    }
}
