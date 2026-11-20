// Hardlight/StreetFog: the Foundry Belt's street fog and the sodium lamps' glow through it (Foundry kit step C, tech-artist; HlLookFog).
// Drawn by HlLookFogPass after the ink pass and before the post stack (like ZoneFieldPass): the ink pass paints every pixel with no
// depth as sky, which would erase a halo seen against the sky, and the bloom still catches the halo cores.
// Pass 0 "Fog": one full-screen triangle. Height and distance fog from the camera depth texture: density falls off exponentially with
// height above _HlFogB.x and is integrated along the view ray (closed form, no march), so the street floor sinks into the haze and
// rooftops stay clear. Premultiplied: rgb = fog colour x a, alpha = a x extinction share, so a bright sign loses less than it gains
// (neon still cuts through). Sky pixels (no depth) are left to the ink pass's horizon.
// Pass 1 "Glow": one mesh for every lamp (HlWeather.GlowMesh), four corners per sprite, billboarded here: a halo facing the camera at
// the lamp head and a cone turned about the vertical under it, drawn as two flat ink bands (a soft outer wash, a brighter core), with
// rain flecks falling through it when it rains. Each sprite fades in from the lens and out with distance (beyond its range its four
// corners collapse to one point: no pixels), and fades against the scene depth (a soft edge where a cone meets the street).
// No keyword, no variant: two passes, material values only. ALU: fog about 30 per pixel, one depth tap; glow about 25, one depth tap.
Shader "Hardlight/StreetFog"
{
    Properties
    {
        _HlFogA ("Fog: density, falloff, start, max opacity", Vector) = (0.006, 0.12, 14, 0.8)
        _HlFogB ("Fog: base height, extinction share", Vector) = (0, 0.8, 0, 0)
        _HlFogColor ("Fog colour (linear)", Color) = (0.2, 0.16, 0.34, 1)
        _HlGlowA ("Glow: intensity, halo range, cone range, near fade", Vector) = (1, 160, 100, 6)
        _HlGlowB ("Glow: cone length, cone top r, cone bottom r, rain", Vector) = (7.2, 0.35, 2.4, 0)
        _HlGlowC ("Glow: halo size, halo gain, cone gain", Vector) = (2.4, 1.4, 0.32, 0)
        _HlGlowColor ("Sodium (linear)", Color) = (1, 0.45, 0.07, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Cull Off ZWrite Off ZTest Always

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _HlFogA, _HlFogB, _HlFogColor, _HlGlowA, _HlGlowB, _HlGlowC, _HlGlowColor;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Fog"
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { uint id : SV_VertexID; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionCS = GetFullScreenTriangleVertexPosition(i.id);
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float raw = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    if (raw <= 0.000001) return 0;
                #else
                    if (raw >= 0.999999) return 0;
                    raw = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, raw);
                #endif
                float3 wp = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
                float3 cam = _WorldSpaceCameraPos;
                float d = length(wp - cam);
                float k = _HlFogA.y;
                float y0 = max(cam.y - _HlFogB.x, 0.0), y1 = max(wp.y - _HlFogB.x, 0.0);
                float kd = k * (y1 - y0);
                // the mean of exp(-k y) along the ray, relative to the camera's height: (1 - e^-kd) / kd, its series near kd = 0
                float shape = abs(kd) > 0.001 ? (1.0 - exp(-kd)) / kd : 1.0 - 0.5 * kd;
                float od = _HlFogA.x * exp(-k * y0) * shape * max(d - _HlFogA.z, 0.0);
                float a = (1.0 - exp(-od)) * _HlFogA.w;
                return half4(_HlFogColor.rgb * a, a * _HlFogB.y);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Glow"
            Blend One One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            // positionOS: the lamp head (world: the mesh is drawn with the identity); uv0: the corner (x -1..1 across, y 0..1 down);
            // uv1: x 0 halo, 1 cone; y the lamp's seed 0..1
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 info : TEXCOORD1; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                float3 head = i.positionOS.xyz;
                float3 toCam = _WorldSpaceCameraPos - head;
                float dist = max(length(toCam), 0.001);
                float3 v = toCam / dist;
                bool cone = i.uv1.x > 0.5;
                float range = cone ? _HlGlowA.z : _HlGlowA.y;
                float fade = saturate((range - dist) / (range * 0.35)) * saturate((dist - _HlGlowA.w) / _HlGlowA.w);
                float3 p;
                if (cone)
                {
                    // turned about the vertical to face the camera; thinner as the view looks down on it (a cone seen from above is a disc)
                    float3 side = cross(float3(0, 1, 0), v); float sl = length(side);
                    side = sl > 0.001 ? side / sl : float3(1, 0, 0);
                    float r = lerp(_HlGlowB.y, _HlGlowB.z, i.uv.y);
                    p = head + float3(0, -_HlGlowB.x * i.uv.y, 0) + side * (i.uv.x * r);
                    fade *= saturate(sl * 1.4);
                }
                else
                {
                    // camera facing, pulled 1 m toward the lens so the lamp hood does not cut it
                    float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                    p = head + v * 1.0 + (right * i.uv.x + up * (i.uv.y * 2.0 - 1.0)) * _HlGlowC.x;
                }
                if (fade <= 0.0) p = head;   // all four corners on one point: nothing rasterised
                o.positionCS = TransformWorldToHClip(p);
                o.uv = i.uv;
                o.info = float4(fade, cone ? 1.0 : 0.0, i.uv1.y, -TransformWorldToView(p).z);
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                float fade = i.info.x;
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                float sceneEye = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                fade *= saturate((sceneEye - i.info.w) / 1.2);   // behind a wall: gone; meeting the street: a soft edge
                float a;
                if (i.info.y > 0.5)
                {
                    float x = abs(i.uv.x), y = i.uv.y;
                    float outer = 1.0 - smoothstep(0.78, 1.0, x), core = 1.0 - smoothstep(0.30, 0.42, x);   // two flat bands with short soft edges: drawn, not airbrushed
                    float along = smoothstep(0.0, 0.06, y) * (1.0 - y) * (1.0 - 0.5 * y);
                    float band = 0.5 * outer + 0.5 * core;
                    // rain flecks: 16 columns, each with its own phase, falling through the light
                    float colm = floor((i.uv.x * 0.5 + 0.5) * 16.0);
                    float ph = frac(sin(colm * 12.9898 + i.info.z * 78.233) * 43758.5453);
                    float st = frac(y * 5.0 - _Time.y * 2.6 + ph);
                    float fleck = smoothstep(0.88, 1.0, st) * outer * _HlGlowB.w;
                    a = (band + fleck * 0.9) * along * _HlGlowC.z;
                }
                else
                {
                    float r = length(float2(i.uv.x, i.uv.y * 2.0 - 1.0));
                    float wash = 1.0 - smoothstep(0.35, 1.0, r), core = 1.0 - smoothstep(0.12, 0.22, r);
                    a = (0.35 * wash * wash + 0.65 * core) * _HlGlowC.y;
                }
                return half4(_HlGlowColor.rgb * (a * fade * _HlGlowA.x), 0);
            }
            ENDHLSL
        }
    }
}
