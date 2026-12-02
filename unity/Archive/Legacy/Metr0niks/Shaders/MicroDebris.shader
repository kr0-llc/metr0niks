// Micro-cube debris of Grime Micro: one instanced cube mesh, a colour per instance, lit by the main light.
Shader "Metr0niks/MicroDebris"
{
    Properties { _Ambient ("Ambient", Color) = (0.4,0.42,0.55,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Ambient;
            CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Col)
            UNITY_INSTANCING_BUFFER_END(Props)
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float4 col : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            Varyings vert (Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.col = UNITY_ACCESS_INSTANCED_PROP(Props, _Col);
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                Light L = GetMainLight();
                float lit = saturate(dot(normalize(i.normalWS), L.direction));
                // a little lifted so specks read against the dark street
                return half4(i.col.rgb * (_Ambient.rgb * 1.6 + L.color * lit * 1.4 + 0.12), 1);
            }
            ENDHLSL
        }
    }
}
