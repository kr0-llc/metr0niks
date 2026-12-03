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
                if (_Cat > 6.5) return half4(0, 0, 0, 1);   // 7: a warm see-through layer (ground light, glow) drawn as nothing
                float tm = _Time.y;
                float3 v = normalize(_WorldSpaceCameraPos - i.positionWS);
                float ndv = saturate(abs(dot(normalize(i.normalWS + 1e-5), v)));
                float rim = pow(1 - ndv, 1.5);
                float3 c = _Line.rgb; float a;
                if (_Cat > 5.5)
                {
                    float hatch = step(0.5, frac((i.positionWS.x + i.positionWS.z) * 0.7 - tm * 0.3));
                    a = (0.12 + 0.45 * hatch) * (0.75 + 0.25 * sin(tm * 3.0)) + rim * 0.35;
                }
                else if (_Cat > 4.5)
                {
                    // camera scan path: a hatched fan (diagonal stripes), bright rim, a hot ring where it reaches the ground
                    float z = saturate(i.positionOS.z);
                    float ang = atan2(i.positionOS.y, i.positionOS.x);
                    float hatch = step(0.5, frac(z * 9.0 + ang * 1.6 - tm * 0.5));
                    float ring = smoothstep(0.86, 1.0, z);
                    a = 0.03 + rim * 0.45 + hatch * 0.38 + ring * 0.9;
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
