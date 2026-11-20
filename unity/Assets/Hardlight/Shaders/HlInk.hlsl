// Hardlight shared shader bits: the see-through stipple for anything between the chase camera and the mech
// (GF-3: blockers fade instead of the camera pulling in). Globals set each frame by Hardlight.Runtime.Feel.HlLook.
#ifndef HL_INK_INCLUDED
#define HL_INK_INCLUDED

float4 _HlFocus;   // xyz: the mech's chest in world space; w: the see-through radius at the mech, metres
float4 _HlFade;    // x: on (0/1); y: share of the stipple kept at full fade (0..1); z: metres short of the mech where it stops
float4 _HlFlat;        // flat look (HlLook.FlatGlobal, Settings Display FLAT, `look shader flat`): x on, y light steps 1..4, z shadow share, w share of the palette grade kept
float4 _HlFlatShadow;  // flat look: the shadow step's tint on the surface's own colour (HlLook.FlatShadowTint)
float _HlInkV2;    // ink look v2 (HlLook.InkV2, 2026-11-05 build): 1 = the new line, ramp, hatch and paper; 0 = the old look exactly

// 0 = draw, 1 = fully in the see-through cone (a cone from the camera that is _HlFocus.w wide at the mech)
float HlOcclusion(float3 ws)
{
    if (_HlFade.x < 0.5) return 0;
    float3 cam = _WorldSpaceCameraPos;
    float3 d = _HlFocus.xyz - cam;
    float L = length(d);
    if (L < 1.0) return 0;
    d /= L;
    float3 v = ws - cam;
    float t = dot(v, d);
    float stop = L - _HlFade.z;
    if (t <= 0.0 || t > stop) return 0;
    float perp = length(v - d * t);
    float r = _HlFocus.w * (0.12 + 0.88 * t / L);
    return smoothstep(r, r * 0.55, perp) * smoothstep(stop, stop - 3.0, t);
}

// ordered 4x4 dither: a printed halftone, which suits ink better than a soft alpha
float HlBayer(float2 pixel)
{
    uint2 p = uint2(pixel) & 3;
    const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    return (m[p.y * 4 + p.x] + 0.5) / 16.0;
}

// colour passes keep a halftone ghost of the blocker; depth passes cut a clean hole so the ink lines draw the
// mech's silhouette through it instead of scribbling over every dot
void HlClipColour(float3 ws, float2 pixel)
{
    float o = HlOcclusion(ws);
    if (o > 0.0) clip(HlBayer(pixel) - o * (1.0 - _HlFade.y) - 1e-4);
}

void HlClipDepth(float3 ws)
{
    if (HlOcclusion(ws) > 0.5) clip(-1);
}

#endif
