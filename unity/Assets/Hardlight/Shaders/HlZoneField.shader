// Hardlight/ZoneField: the extraction zone as a 3D field (kr0, 2026-11-13: "it should be 3 dimensional like it's not just on the floor. the
// edge of the extraction zone is a translucent field. like in risk of rain 2"). A dome over the zone, grown out of the uplink terminal with the
// sim's Raid.ZoneR (DistrictView.Field). Drawn by ZoneFieldPass after the ink pass (the ink pass paints every pixel with no depth as night sky,
// which would cut the dome off wherever the sky is behind it), so it does its own depth test against the camera depth texture: hidden behind
// what stands in front of it, brighter where it cuts through the floor and the buildings. No depth write, low alpha: an enemy always reads.
//   _Colour  crew cyan (HDR), white-hot once ready       _Fade   strength: 1 outside while it wants you in, 0.45 inside
//   _Fill    the charge 0..1, rising from the floor       _Grow   1 at the activation, 0 once grown: the emerge glow
//   _Drift   scan lines and hex shimmer move (0: still, reduced effects)   _Pulse   0..1 breath (a slow pulse while the charge is paused)
//   _Radius  the dome's radius now (metres), so the hex cells stay about 2.4 m whatever its size
Shader "Hardlight/ZoneField"
{
    Properties
    {
        [HDR] _Colour ("Colour", Color) = (0.22, 0.88, 1, 1)
        _Ink ("Ink", Color) = (0.10, 0.09, 0.16, 1)
        _Fade ("Fade", Range(0,1)) = 1
        _Fill ("Fill 0..1", Range(0,1)) = 0
        _Grow ("Emerge 0..1", Range(0,1)) = 0
        _Drift ("Drift (0 still)", Float) = 1
        _Pulse ("Pulse", Range(0,1)) = 0.8
        _Radius ("Radius m", Float) = 30
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Name "ZoneField"
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Colour;
                half4 _Ink;
                float _Fade;
                float _Fill;
                float _Grow;
                float _Drift;
                float _Pulse;
                float _Radius;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 unit : TEXCOORD2;      // the point on the unit hemisphere (y up, 0 at the floor)
                float eye : TEXCOORD3;        // eye depth in metres
            };

            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.unit = i.positionOS.xyz;
                o.eye = -TransformWorldToView(o.positionWS).z;
                return o;
            }

            // distance to the nearest hex cell edge, 0 on the edge, about 0.5 in the cell's centre (pointy-top hexes of unit size)
            float HexEdge (float2 p)
            {
                const float2 s = float2(1.0, 1.7320508);
                float4 c = floor(float4(p, p - float2(0.5, 1.0)) / s.xyxy) + 0.5;
                float4 h = float4(p - c.xy * s, p - (c.zw + 0.5) * s);
                float2 q = dot(h.xy, h.xy) < dot(h.zw, h.zw) ? h.xy : h.zw;
                q = abs(q);
                return 0.5 - max(dot(q, s * 0.5), q.x);
            }

            half4 frag (Varyings i) : SV_Target
            {
                // its own depth test against the scene (the pass runs after the ink, with no depth attachment)
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                float sceneEye = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                clip(sceneEye - i.eye + 0.05);
                // where it meets the floor, a wall, a mech: a thin seam (0.5 m band), kept only near the floor so it never washes over an enemy or a
                // mech standing at the dome's edge (review 2026-11-13 should-fix 1); the floor line below carries the foot
                float cut = 1.0 - saturate((sceneEye - i.eye) / 0.5);

                float h = saturate(i.unit.y);
                cut *= 1.0 - smoothstep(0.0, 0.08, h);                           // gone above about 2.4 m on a 30 m dome
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                float ndv = abs(dot(normalize(i.normalWS), v));
                float rim = (1.0 - ndv); rim *= rim;                              // soft fresnel: the silhouette glows, face-on stays thin
                float t = _Time.y * _Drift;

                // the hex skin, in metres round and up the dome (cells about 2.4 m), faint except at the rim and the seam
                float az = atan2(i.unit.x, i.unit.z);
                float el = asin(h);
                float around = max(6.0, round(6.2831853 * max(_Radius, 1.0) / 2.4));   // a whole number of cells round, so no seam at the back
                float2 hp = float2(az / 6.2831853 * around, el * max(_Radius, 1.0) / 2.4);
                float edge = HexEdge(hp);
                float hex = 1.0 - smoothstep(0.02, 0.07, edge);
                // a slow shimmer runs over the cells (held still with reduced effects)
                float shimmer = 0.55 + 0.45 * sin(el * 9.0 - t * 1.6 + az * 3.0);
                // scan lines climbing the dome
                float scan = step(0.9, frac(el * max(_Radius, 1.0) / 3.0 - t * 0.35));
                float foot = 1.0 - smoothstep(0.0, 0.035, h);                     // a bright line on the floor
                float filled = step(0.001, _Fill) * (1.0 - smoothstep(_Fill - 0.02, _Fill, h));   // the charge, rising from the floor up

                float3 col = lerp(_Colour.rgb, _Ink.rgb, 0.25);
                col = lerp(col, _Colour.rgb * 1.35, filled);
                col += _Colour.rgb * (cut * 0.7 + foot * 0.8);                    // HDR seams for the bloom
                col = lerp(col, float3(1, 1, 1) * 1.6, _Grow * 0.45);              // white-hot while it emerges
                float a = 0.025 + rim * 0.24 + hex * (0.05 + 0.18 * rim) * shimmer + scan * 0.045 + filled * 0.07;
                a = a * (0.6 + 0.4 * _Pulse) + cut * 0.12 + foot * 0.35;
                a *= 1.0 + 1.0 * _Grow;
                a = min(a, 0.4) * _Fade;                                          // the emerge no longer hits a high cap round the whole rim
                return half4(col, a);
            }
            ENDHLSL
        }
    }
}
