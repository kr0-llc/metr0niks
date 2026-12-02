// SailOut: world text (legacy TextMesh) that the scene hides like any prop. The built-in GUI/Text Shader ignores depth and draws
// both faces, so a sign showed through the wall behind it (visual critic 2026-12-02, A-6). This one tests depth, culls the back,
// takes the glyph alpha from the font atlas (alpha-only texture) and the colour from the mesh.
Shader "SailOut/SignText"
{
    Properties { _MainTex("Font atlas", 2D) = "white" {} [HDR] _Boost("Boost", Float) = 1.6 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; float _Boost;
            CBUFFER_END
            struct A { float4 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
            V vert(A a) { V v; v.pos = TransformObjectToHClip(a.pos.xyz); v.col = a.col; v.uv = TRANSFORM_TEX(a.uv, _MainTex); return v; }
            half4 frag(V v) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, v.uv).a;
                return half4(v.col.rgb * _Boost, v.col.a * a);
            }
            ENDHLSL
        }
    }
}
