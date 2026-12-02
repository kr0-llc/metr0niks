// SailOut: a soft light beam (relay and terminal beacons, droid repair beams). Unlit, alpha blended, both faces, no depth write.
// Alpha fades to 0 inside _FadeNear metres of the camera (full at _FadeFar) so a camera or mech standing in the beam is not washed,
// and fades toward the silhouette edge so the cylinder does not read as a hard flat shell. Colour and alpha come from _Color.
Shader "SailOut/Beam"
{
    Properties { [HDR] _Color("Color", Color) = (0.3,1,1,0.5) _FadeNear("Fade near (m)", Float) = 3 _FadeFar("Fade far (m)", Float) = 9 _Edge("Edge softness", Range(0,4)) = 1.5 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; float _FadeNear; float _FadeFar; float _Edge;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 nrm : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 wpos : TEXCOORD0; float3 wn : TEXCOORD1; };
            V vert(A a) { V v; v.pos = TransformObjectToHClip(a.pos.xyz); v.wpos = TransformObjectToWorld(a.pos.xyz); v.wn = TransformObjectToWorldNormal(a.nrm); return v; }
            half4 frag(V v) : SV_Target
            {
                float3 toCam = _WorldSpaceCameraPos - v.wpos;
                float d = length(toCam);
                float fade = smoothstep(_FadeNear, max(_FadeFar, _FadeNear + 0.01), d);
                float edge = saturate(abs(dot(normalize(v.wn), toCam / max(d, 1e-4))));
                edge = pow(edge, max(_Edge, 0.01));
                return half4(_Color.rgb, _Color.a * fade * lerp(0.35, 1.0, edge));
            }
            ENDHLSL
        }
    }
}
