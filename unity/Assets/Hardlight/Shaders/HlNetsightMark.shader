// Netsight vision overlays (HlNetsightVision): the see-through marks of the categories whose own material is transparent. Additive, no depth write.
// _Cat 5 camera scan cone (bright rim, dashes running down the beam, a hot ring where it reaches the ground), 6 hazard field (diagonal hatch, pulse),
// 4 pod glow (soft white pulse). Colour from HlNetsightVision.Palette (_Line). The cone mesh runs 0..1 along z in object space.
Shader "Hardlight/NetsightMark"
{
    Properties
    {
        _Line ("Colour", Color) = (1, 0.7, 0.1, 1)
        _Cat ("4 pod, 5 camera cone, 6 hazard", Float) = 5
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" }
        Pass
        {
            Name "NetMark"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Line; float _Cat;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 positionOS : TEXCOORD2; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                float3 nos = _Cat > 4.5 && _Cat < 5.5 ? float3(i.positionOS.xy, 0.001) : i.normalOS;   // the cone mesh has no normals: radial
                o.normalWS = TransformObjectToWorldNormal(nos);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionOS = i.positionOS.xyz;
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                float tm = _Time.y;
                float3 v = normalize(_WorldSpaceCameraPos - i.positionWS);
                float ndv = saturate(abs(dot(normalize(i.normalWS + 1e-5), v)));
                float rim = pow(1 - ndv, 1.5);
                float3 c = _Line.rgb; float a;
                if (_Cat > 5.5)
                {
                    float hatch = step(0.5, frac((i.positionWS.x + i.positionWS.z) * 0.7 - tm * 0.3));
                    a = (0.10 + 0.40 * hatch) * (0.75 + 0.25 * sin(tm * 3.0)) + rim * 0.35;
                }
                else if (_Cat > 4.5)
                {
                    float z = saturate(i.positionOS.z);
                    float dash = step(0.5, frac(z * 7.0 - tm * 1.5));            // dashes run out along the beam
                    float ring = smoothstep(0.88, 1.0, z);                       // the footprint where it reaches the ground
                    a = 0.07 + rim * 0.55 + dash * 0.14 + ring * 0.75;
                }
                else
                {
                    a = (0.15 + rim * 0.7) * (0.65 + 0.35 * sin(tm * 4.0));
                }
                return half4(c * a, 1);
            }
            ENDHLSL
        }
    }
}
