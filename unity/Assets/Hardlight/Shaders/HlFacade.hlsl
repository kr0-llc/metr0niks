#ifndef HL_FACADE_INCLUDED
#define HL_FACADE_INCLUDED
// Kind-aware facades (tech-artist buildings pass, 2026-11-18; feedback/synthetic/tech-artist/2026-11-18-buildings-review.md item 1).
// HlInkLit calls HlFacade on plain walls whose material carries a building kind (_FacadeKind, set by DistrictView from
// Dressing.BuildingKinds.Of(band, wall byte)). The window grid stays the 4.2 m x 3.6 m cell HlWindow lights (HlNeonMath mirrors it), so
// the night schedule is unchanged; each kind draws its own rhythm inside the cell. Hash only, no clock: both co-op machines match.
//   1 noodle shack: small irregular windows, twin windows, balcony rails, a storefront band with a lintel at street level, brick
//   2 clinic or market: ribbon windows with 1.05 m mullions, a sill band, a pilaster every second cell
//   3 transit: louvre panels every third bay, big transom windows, a thick spandrel every second floor
//   4 State annex: three tall slits per bay, paired pilasters, a heavy cornice every third floor, a rusticated plinth
//   5 megacorp tower: curtain wall, 1.4 m mullions, a spandrel line, a reflection streak across the glass
//   6 Foundry hall (the kit's far match, tech-artist review 2026-11-20 item 6): the voxel face a kit hall drops to past the kit ring. The
//     kit's own rhythm in world metres, not the 4.2 x 3.6 cell: 4 m bay lines, the 8 m base 0.72 darker, a rust band on the base top
//     (8 to 8.8 m), the furnace strip on the first floor over it (9.4 to 10.8 m, glow), no storey cells and no window grid. Its bands
//     and shade are big shapes and are not faded with the facade ink, so they still read at 160 m and beyond. Kind 6 is set on a band's
//     Slate material, which other Slate walls share (the flank shed, the scale house, pipes), so HlInkLit asks HlHallFace first: only a
//     hall's long faces draw the furnace strip, its short faces draw kind 6 without it, and every other face falls back to the band's
//     own kind (_FacadeParams.w). Reviewer round 1 must-fix 2, city-planning section 13 ("on the long faces"; the shed has no band).
// Unlit glass varies per window (dark void, blinds, warm curtain, sky reflection); grime runs down from sills, more on the poor kinds.

// The Foundry halls (DistrictView.Kit feeds them while the kit stands; HlFacadeHalls.FaceAt is the C# twin, keep the two in step):
// world rects x0, z0, x1, z1 in metres, at most HL_HALL_MAX; a global array, no keyword. 0 halls: every face is "not a hall".
#define HL_HALL_MAX 16
#define HL_HALL_EDGE 0.25
float4 _HlHallRects[HL_HALL_MAX];
float _HlHallCount;

// 2 on a hall's long face, 1 on its short face, 0 on any face of no hall. A wall face lies on its rect's edge, so the test grows the
// rect by HL_HALL_EDGE; the facing picks the axis (a square hall: every face is long, as KitPlan's longLen does).
int HlHallFace(float3 ws, float3 n)
{
    int cnt = min((int)(_HlHallCount + 0.5), HL_HALL_MAX);
    bool facesZ = abs(n.z) > abs(n.x);
    for (int i = 0; i < cnt; i++)
    {
        float4 r = _HlHallRects[i];
        if (ws.x >= r.x - HL_HALL_EDGE && ws.x <= r.z + HL_HALL_EDGE && ws.z >= r.y - HL_HALL_EDGE && ws.z <= r.w + HL_HALL_EDGE)
        {
            float w = r.z - r.x, d = r.w - r.y;
            return (facesZ ? w >= d : d >= w) ? 2 : 1;
        }
    }
    return 0;
}

// Warm far halls (reviewer round 2 should-fix 2 on Foundry kit slice 2b; HlFacadeHalls.SyncWarm feeds it from `look kitwalls warm`,
// HlFacadeHalls.WarmAlbedo is the C# twin): rgb the kit's warm hall mass, a 1 when warm is on; the trim for the 8 to 8.8 m belt. Kind 6
// inside a hall rect swaps the Slate base colour for the mass (keeping the wall's texture, wash and grime), and the belt for the trim
// divided by the belt tint (1.12, 0.8, 0.74) so it lands on the trim after HlFacade's tint. Off: untouched. Globals, no keyword.
float4 _HlHallWarm;
float4 _HlHallWarmTrim;
float3 HlHallWarm(float3 albedo, float3 baseCol, float y)
{
    float belt = step(8.0, y) * step(y, 8.8);
    float3 c = lerp(_HlHallWarm.rgb, _HlHallWarmTrim.rgb / float3(1.12, 0.8, 0.74), belt);
    return albedo / max(baseCol, 1e-3) * c;
}

struct HlFacadeOut
{
    float lines;    // ink amount 0..1
    float win;      // glass mask: where lit rooms (HlWindow) and the glass tint show
    float3 glass;   // unlit glass colour multiplier
    float shade;    // albedo multiplier (grime, plinth)
    float3 tint;    // albedo tint (rust seep), 1 = none
    float glow;     // 0..1 furnace strip (kind 6): HlInkLit draws it in the kit glow's warm, on the kit's night gain
};

float HlFLine(float d, float wdt, float fw) { return 1.0 - smoothstep(wdt, wdt + fw * 1.5, d); }
float HlFBox(float2 p, float2 c, float2 h, float fw) { float2 d = abs(p - c) - h; return 1.0 - smoothstep(0.0, fw * 1.5, max(d.x, d.y)); }
// the ink outline of a box: 1 on its edge, wdt thick
float HlFFrame(float2 p, float2 c, float2 h, float wdt, float fw) { float2 d = abs(p - c) - h; float e = max(d.x, d.y); return HlFLine(abs(e), wdt, fw); }

// Unlit glass, picked per window: v is the window's hash, ly its local height 0..1, f the cell position.
float3 HlGlass(float v, float ly, float2 f)
{
    if (v < 0.36) return float3(0.30, 0.32, 0.50);                                                   // dark void
    if (v < 0.58) return float3(0.58, 0.58, 0.70) * (0.82 + 0.18 * step(0.45, frac(ly * 7.0)));      // blinds
    if (v < 0.78) return float3(0.66, 0.54, 0.52);                                                   // warm curtain
    return lerp(float3(0.34, 0.38, 0.62), float3(0.74, 0.76, 0.88), saturate(ly * 1.2 - 0.1 + 0.25 * step(0.5, frac(f.x * 2.0 + ly))));   // sky in the glass
}

HlFacadeOut HlFacade(int kind, float u, float y, float2 f, float fw, float2 cellId, float cr, float cr2, float grime)
{
    HlFacadeOut o;
    o.lines = 0; o.win = 0; o.glass = 1; o.shade = 1; o.tint = 1; o.glow = 0;
    float above = smoothstep(2.6, 3.6, y);
    float fine = saturate(1.4 - fw * 3.0);                   // thin lines go before they alias
    float floorLine = HlFLine(f.y, 0.02, fw);
    float gv = InkHash12(cellId * 3.7 + kind * 13.0);
    float ly = 0;
    float streakAmt = 1.0;
    float rust = 0;

    if (kind == 1)
    {
        // noodle shack: one small window, two small ones, or none; a balcony rail under some; brick on the rest
        float twin = step(0.6, cr2);
        float ww = 0.13 + 0.09 * cr, cx = 0.5 + (cr2 - 0.5) * 0.18;
        float w1 = twin > 0.5 ? max(HlFBox(f, float2(0.29, 0.56), float2(0.1, 0.17), fw), HlFBox(f, float2(0.71, 0.56), float2(0.1, 0.17), fw))
                              : HlFBox(f, float2(cx, 0.56), float2(ww, 0.18), fw);
        w1 *= step(0.22, cr);
        float fr = twin > 0.5 ? max(HlFFrame(f, float2(0.29, 0.56), float2(0.1, 0.17), 0.012, fw), HlFFrame(f, float2(0.71, 0.56), float2(0.1, 0.17), 0.012, fw))
                              : HlFFrame(f, float2(cx, 0.56), float2(ww, 0.18), 0.012, fw);
        fr *= step(0.22, cr);
        float mull = w1 * HlFLine(abs(f.y - 0.6), 0.01, fw) * fine;
        float rail = step(0.3, cr2) * step(cr2, 0.5) * step(0.22, cr);
        float railTop = HlFLine(abs(f.y - 0.3), 0.012, fw) * step(abs(f.x - 0.5), 0.34);
        float bal = HlFLine(abs(frac(f.x * 14.0) - 0.5), 0.08, fw * 14.0) * step(f.y, 0.3) * step(0.12, f.y) * step(abs(f.x - 0.5), 0.34) * fine;
        float2 bp = float2(u / 1.1, y / 0.55); bp.x += 0.5 * fmod(floor(bp.y), 2.0);
        float2 bf = abs(frac(bp) - 0.5) * 2; float bw = fwidth(bp.x) + fwidth(bp.y);
        float brick = (1 - smoothstep(0.0, 0.05 + bw * 1.5, min(1 - bf.x, 1 - bf.y))) * (1 - w1) * saturate(1.4 - bw * 3.0);
        o.win = w1 * above; ly = saturate((f.y - 0.38) / 0.36);
        o.lines = (floorLine * 0.6 + fr * 0.7 + mull * 0.5 + rail * (railTop * 0.7 + bal * 0.45) + brick * 0.24) * above;
        // the storefront band: a lintel at 4.5 m, shop glass between piers in most bays, a kick plate
        float shop = step(y, 4.4) * step(0.45, y);
        float bay = step(0.38, cr);
        float sx = abs(f.x - 0.5);
        float sg = shop * bay * step(sx, 0.4) * step(y, 3.9) * step(0.95, y);
        float lintel = HlFLine(abs(y - 4.5), 0.09, fwidth(y) * 1.5) + HlFLine(abs(y - 4.25), 0.03, fwidth(y) * 1.5) * 0.6;
        float smull = sg * HlFLine(abs(frac(f.x * 3.0) - 0.5), 0.04, fw * 3.0) * fine;
        float sframe = shop * bay * HlFLine(abs(sx - 0.4), 0.012, fw) * step(y, 3.9) * step(0.95, y);
        o.win = max(o.win, sg);
        if (sg > 0.5) ly = saturate((y - 0.95) / 2.95);
        o.lines = max(o.lines, saturate(lintel * 0.8 + smull * 0.6 + sframe * 0.7));
        streakAmt = 1.0; rust = 1.0;
    }
    else if (kind == 2)
    {
        // clinic: a ribbon of paired panes (two 1.8 m panes per bay, a 0.3 m mullion between) on a continuous sill and head band, a
        // pilaster every second bay. Review round 1: the hard-edged band and 1.05 m mullions turned to moire stripes at 40 m, so the band
        // edge is soft, the mullions are wide and every pane keeps an ink frame that fades later than the fine lines.
        float pil = step(fmod(abs(cellId.x), 2.0), 0.5);
        float pw = 0.05;
        float inPil = pil * step(f.x, pw);
        float2 pp = float2(frac(f.x * 2.0), f.y);
        float pane = HlFBox(pp, float2(0.5, 0.6), float2(0.42, 0.17), max(fw * 2.0, 0.02)) * (1 - inPil);
        o.win = pane * above; ly = saturate((f.y - 0.43) / 0.34);
        float mid = saturate(1.6 - fw * 1.2);              // the frames outlast the fine lines
        float frame = HlFFrame(pp, float2(0.5, 0.6), float2(0.42, 0.17), 0.02, fw * 2.0) * mid;
        float div = pane * HlFLine(abs(pp.x - 0.5), 0.012, fw * 2.0) * fine;
        float band = HlFLine(abs(f.y - 0.4), 0.018, fw) + HlFLine(abs(f.y - 0.8), 0.014, fw) * 0.7;
        float pline = pil * (HlFLine(abs(f.x - pw), 0.01, fw) + HlFLine(f.x, 0.01, fw));
        float spandrel = HlFLine(abs(f.y - 0.14), 0.008, fw) * fine * 0.6;
        o.lines = (floorLine * 0.5 + frame * 0.7 + div * 0.5 + band * 0.7 + pline * 0.6 + spandrel) * above;
        if (inPil > 0.5) o.shade = 1.06;
        streakAmt = 0.55;
    }
    else if (kind == 3)
    {
        // transit: a louvre bay every third cell, big windows with a transom between; a thick spandrel every second floor
        float louvre = step(fmod(abs(cellId.x), 3.0), 0.5);
        float panel = HlFBox(f, float2(0.5, 0.53), float2(0.4, 0.36), fw);
        float slats = louvre * panel * HlFLine(abs(frac(f.y * 16.0) - 0.5), 0.18, fw * 16.0) * fine;
        float glass = (1 - louvre) * panel;
        o.win = glass * above; ly = saturate((f.y - 0.17) / 0.72);
        float fr = HlFFrame(f, float2(0.5, 0.53), float2(0.4, 0.36), 0.014, fw);
        float tran = glass * HlFLine(abs(f.y - 0.7), 0.012, fw) + glass * HlFLine(abs(f.x - 0.5), 0.012, fw) * 0.7;
        float thick = step(fmod(abs(cellId.y), 2.0), 0.5) * HlFLine(f.y, 0.06, fw);
        o.lines = (floorLine * 0.5 + thick * 0.6 + fr * 0.7 + tran * 0.55 + slats * 0.55) * above;
        if (louvre > 0.5) o.shade = 0.9;
        streakAmt = 0.8; rust = 0.6;
    }
    else if (kind == 4)
    {
        // State annex: three tall slits per bay, paired pilasters, a cornice every third floor, a rusticated plinth below 3.6 m
        float sxl = frac(f.x * 3.0);
        float slit = HlFBox(float2(sxl, f.y), float2(0.5, 0.53), float2(0.11, 0.35), fw * 3.0);
        o.win = slit * above; ly = saturate((f.y - 0.18) / 0.7);
        float sfr = HlFFrame(float2(sxl, f.y), float2(0.5, 0.53), float2(0.11, 0.35), 0.03, fw * 3.0) * fine;
        float pil = HlFLine(f.x, 0.012, fw) + HlFLine(abs(f.x - 0.035), 0.008, fw) * fine;
        float cornice = step(fmod(abs(cellId.y), 3.0), 0.5) * (HlFLine(f.y, 0.05, fw) + HlFLine(abs(f.y - 0.08), 0.01, fw) * 0.7);
        o.lines = (floorLine * 0.45 + sfr * 0.6 + pil * 0.6 + cornice * 0.7) * above;
        // rusticated plinth: deep joints every 0.9 m, staggered blocks 1.8 m long
        float2 rp = float2(u / 1.8, y / 0.9); rp.x += 0.5 * fmod(floor(rp.y), 2.0);
        float2 rf = abs(frac(rp) - 0.5) * 2; float rw = fwidth(rp.x) + fwidth(rp.y);
        float joint = (1 - smoothstep(0.0, 0.06 + rw * 1.5, min(1 - rf.x, 1 - rf.y)));
        float plinth = 1 - above;
        o.lines = max(o.lines, joint * plinth * 0.6);
        o.shade = lerp(1.0, 0.82, plinth);
        streakAmt = 0.4;
    }
    else if (kind == 6)
    {
        // Foundry hall: bay lines every 4 m, a dark base, the rust base-top band with an ink line at each edge, the furnace strip per bay
        float bu = u / 4.0, bfx = frac(bu), fwb = fwidth(bu), fwy = fwidth(y);
        float base = 1.0 - step(8.0, y);
        float belt = step(8.0, y) * step(y, 8.8);
        float strip = step(9.4, y) * step(y, 10.8) * step(0.1, bfx) * step(bfx, 0.9);
        float bayLine = HlFLine(min(bfx, 1.0 - bfx), 0.02, fwb) * fine * (1.0 - belt);
        float beltLine = HlFLine(abs(y - 8.0), 0.04, fwy) + HlFLine(abs(y - 8.8), 0.03, fwy) * 0.6;
        o.lines = bayLine * 0.4 + beltLine * 0.6;
        o.shade = lerp(1.0, 0.72, base);
        o.tint = lerp(float3(1, 1, 1), float3(1.12, 0.8, 0.74), belt);
        o.glow = strip;
        streakAmt = 0.5; rust = 1.0;
    }
    else
    {
        // megacorp: a curtain wall; mullions every 1.4 m, a transom, a spandrel line; a reflection streak across the glass
        float cw = step(0.13, f.y) * (1 - smoothstep(0.0, fw * 1.5, 0.13 - f.y));
        o.win = cw * above; ly = saturate((f.y - 0.13) / 0.87);
        float mull = HlFLine(min(frac(f.x * 3.0), 1.0 - frac(f.x * 3.0)), 0.025, fw * 3.0) * fine;
        float tran = HlFLine(abs(f.y - 0.66), 0.008, fw) * fine * 0.6;
        float span = HlFLine(abs(f.y - 0.13), 0.012, fw);
        o.lines = (floorLine * 0.55 + mull * 0.5 + tran + span * 0.6) * above;
        float glint = smoothstep(0.86, 0.9, frac(u * 0.045 + y * 0.03)) * (1 - smoothstep(0.93, 0.97, frac(u * 0.045 + y * 0.03)));
        gv = 0.85 + 0.15 * gv;                           // mostly sky reflection, a few dark rooms
        if (InkHash12(cellId * 1.3 + 7.0) < 0.25) gv = 0.1;
        o.glass = HlGlass(gv, ly, f) * (1.0 + 0.35 * glint);
        streakAmt = 0.25;
    }
    if (kind != 5) o.glass = HlGlass(gv, ly, f);

    // grime: streaks down from every sill and unit, longer on the poor kinds; a rust seep on noodle shacks and transit
    float streakN = InkNoise2(float2(u * 3.1, y * 0.35) + cellId.x * 1.7);
    float below = smoothstep(0.42, 0.0, f.y) * step(0.22, cr);
    float streak = smoothstep(0.55, 0.85, streakN) * (below + 0.25 * step(0.88, cr2)) * streakAmt * grime;
    o.shade *= 1.0 - 0.32 * saturate(streak) * above;
    o.tint *= lerp(float3(1, 1, 1), float3(0.86, 0.68, 0.52), saturate(streak * rust * 0.6) * above);
    return o;
}

// Day grime on a kind's wall (LookProfile.Grime, 0..2): desaturate a little, darken a little, soot and water-stain patches several
// metres across, and long vertical rain streaks. Hash and world position only.
float3 HlDayGrime(float3 albedo, float u, float y, float kind, float grime)
{
    float soot = InkFbm2(float2(u * 0.07, y * 0.11) + kind * 3.1);
    float rain = smoothstep(0.55, 0.8, InkNoise2(float2(u * 1.7, y * 0.045) + kind * 7.0));
    float lum = dot(albedo, float3(0.299, 0.587, 0.114));
    albedo = lerp(lum.xxx, albedo, 1.0 - 0.2 * grime);
    return albedo * (1.0 - 0.08 * grime) * (1.0 - 0.3 * grime * smoothstep(0.45, 0.75, soot)) * (1.0 - 0.16 * grime * rain);
}

// Sodium street lamps on the first metres of a wall at night: two hard-edged steps (ink pools, not a gradient), a lamp every 16 m.
float HlSodiumPool(float u, float y)
{
    float k = floor(u / 16.0);
    float d = abs(frac(u / 16.0) - 0.5) * 16.0 + (InkHash12(float2(k, 3.0)) - 0.5) * 3.0;
    float p = (1.0 - smoothstep(1.0, 7.5, d)) * (1.0 - smoothstep(0.8, 6.5, y));
    p *= step(0.2, InkHash12(float2(k, 9.0)));      // one lamp in five is out
    return smoothstep(0.18, 0.24, p) * 0.55 + smoothstep(0.5, 0.56, p) * 0.45;
}
#endif
