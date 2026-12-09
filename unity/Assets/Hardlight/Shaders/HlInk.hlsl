// Hardlight shared shader bits: the see-through stipple for anything between the chase camera and the mech
// (GF-3: blockers fade instead of the camera pulling in). Globals set each frame by Hardlight.Runtime.Feel.HlLook.
#ifndef HL_INK_INCLUDED
#define HL_INK_INCLUDED

float4 _HlFocus;   // xyz: the mech's chest in world space; w: the see-through radius at the mech, metres
float4 _HlFade;    // x: on (0/1); y: share of the stipple kept at full fade (0..1); z: metres short of the mech where it stops; w: the occlusion
                   // fade (`look fade`, Undercity pass C): 0 today's cone only; above 0, the wider cone, the floor guard at w - 1 (world y: the
                   // feet plus FloorGuard, so the street between the lens and the mech never cuts) and the second cone on _HlFocus2
float _HlKitNearDim;   // District 1 item 3 (HlLook, `look ucwindim`): 1 dims kit panes near the lens and lets the see-through cone take panes above the mech's chest
float4 _HlFocus2;  // the occlusion fade's second cone: xyz the chest of the enemy nearest my mech that can hit it; w its radius (0 none)
float4 _HlRoofCut;   // the Convoy's furnace bay roof fade (ConvoyLevelDressing, deep playtest 2026-11-23): x0, z0, x1, z1 of the roof in world metres
float4 _HlRoofCutY;  // its world y span (x bottom, y top) and z the share faded (0 off: every scene but a Convoy with the truck or a pilot under the roof)
float4 _HlFlat;        // flat look (HlLook.FlatGlobal, Settings Display FLAT, `look shader flat`): x on, y light steps 1..4, z shadow share, w share of the palette grade kept
float _HlSoftCel;    // soft cel look (LookProfile SoftCel, the default): with _HlFlat on, the Flat Kit style cel replaces the flat steps
float4 _HlFlatShadow;  // flat look: the shadow step's tint on the surface's own colour (HlLook.FlatShadowTint)
float4 _HlNear;    // the near-lens fade (HlLook.NearGlobal, kr0 2026-12-09): x on, y metres from the lens where it starts, z where it is full
float _HlInkV2;    // ink look v2 (HlLook.InkV2, 2026-11-05 build): 1 = the new line, ramp, hatch and paper; 0 = the old look exactly

// One see-through cone from the camera to focus (xyz) that is radius wide at the focus. near: its radius share at the camera (today
// 0.12; the occlusion fade opens it to 0.45 so a wall right behind the lens cuts too). 0 = draw, 1 = fully in the cone.
float HlCone(float3 ws, float3 focus, float radius, float near, float stopShort)
{
    float3 cam = _WorldSpaceCameraPos;
    float3 d = focus - cam;
    float L = length(d);
    if (L < 1.0 || radius <= 0.0) return 0;
    d /= L;
    float3 v = ws - cam;
    float t = dot(v, d);
    float stop = L - stopShort;
    if (t <= 0.0 || t > stop) return 0;
    float perp = length(v - d * t);
    float r = radius * (near + (1.0 - near) * t / L);
    return smoothstep(r, r * 0.55, perp) * smoothstep(stop, stop - 3.0, t);
}

// The roof fade: the share faded inside the roof's box, 0 outside it or when off.
float HlRoof(float3 ws)
{
    if (_HlRoofCutY.z <= 0.0) return 0;
    if (ws.x < _HlRoofCut.x || ws.x > _HlRoofCut.z || ws.z < _HlRoofCut.y || ws.z > _HlRoofCut.w) return 0;
    if (ws.y < _HlRoofCutY.x || ws.y > _HlRoofCutY.y) return 0;
    return _HlRoofCutY.z;
}

// The near-lens fade: 0 past _HlNear.y metres from the lens, 1 at _HlNear.z or closer (0 when off).
float HlNearLens(float3 ws)
{
    if (_HlNear.x < 0.5) return 0;
    return smoothstep(_HlNear.y, _HlNear.z, distance(ws, _WorldSpaceCameraPos));
}

// 0 = draw, 1 = fully in the see-through (today's cone; with the occlusion fade on, the wider cone, the attacker's cone and the floor guard;
// the Convoy's roof fade and the near-lens fade on top of either)
float HlOcclusion(float3 ws)
{
    float roof = max(HlRoof(ws), HlNearLens(ws));
    if (_HlFade.x < 0.5) return roof;
    if (_HlFade.w <= 0.0) return max(roof, HlCone(ws, _HlFocus.xyz, _HlFocus.w, 0.12, _HlFade.z));
    if (ws.y < _HlFade.w - 1.0) return HlNearLens(ws);   // the floor guard: the street, kerbs and the deck the mech stands on never cut (but the lens itself never sits in them)
    float o = HlCone(ws, _HlFocus.xyz, _HlFocus.w, 0.45, _HlFade.z);
    o = max(o, HlCone(ws, _HlFocus2.xyz, _HlFocus2.w, 0.45, 2.0));
    return max(o, roof);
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
