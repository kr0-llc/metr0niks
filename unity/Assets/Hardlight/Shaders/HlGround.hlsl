// The Foundry industrial floor (slice F1, tech-artist look paper 2026-11-22 section 4; GroundPlan.cs is the C# side and pins the twins).
// HlInkLit's street, pave, rail and water materials sample the channel-packed atlas G (ASSET-094, linear: R tone around the street,
// G paint coverage, B paint colour bone/hazard, A ink line) through a per-8 m-cell map (GroundPlan.Pack: 4 RGBA8 texels a cell, read with
// LOAD, no filtering). Albedo only: the depth and normal edge pass sees nothing new, so nothing on the floor boils. No keyword, no variant:
// a material float (_GroundParams.x) switches it, so every other material is unchanged. Cost on floor pixels only: 2 atlas samples (3 in an
// overlay cell, +1 a strip), about 40 ALU. Included by HlInkLit's ForwardLit pass, inside the frag (after HlInkLit's CBUFFER).
// Bytes are unpacked with float maths only (no uint or int casts): the GLSL translation of uint-to-int bitcasts failed on GLCore.
// F1b (2026-11-22): trenches get a darker pit, a lit lip and thick screen-safe edge ink; stains map R to tone and hue (they read under FLAT);
// bay numbers are a Numeral strip (2.4 x 6 m glyphs on a soot panel, placed in world metres before the door). +about 25 ALU on trench,
// numeral and stain pixels only, no new sample but the numeral's one glyph read. A vector ?: on && of compares also tripped GetBitcastOp:
// write selects as lerp/step here.
#ifndef HL_GROUND_INCLUDED
#define HL_GROUND_INCLUDED

float4 HlGB(int2 c, int k) { return round(LOAD_TEXTURE2D(_GroundMap, int2(c.x * 4 + k, c.y)) * 255.0); }
// count bits of byte v from bit s (as a float)
float HlBits(float v, float s, float count) { return fmod(floor(v / exp2(s) + 0.001), exp2(count)); }

float2 HlGRot(float2 p, float r) { return r < 0.5 ? p : (r < 1.5 ? float2(p.y, -p.x) : (r < 2.5 ? -p : float2(-p.y, p.x))); }
// cell-local metres (x east, z north) to tile metres (image axes, u right, v down) under turn r and mirror: GroundPlan.TileOf's twin
float2 HlTileOf(float2 l, float r, bool mir) { float2 q = HlGRot(l - 4.0, r); float2 t = float2(mir ? -q.x : q.x, -q.y); return t + 4.0; }
float2 HlTileD(float2 d, float r, bool mir) { float2 q = HlGRot(d, r); return float2(mir ? -q.x : q.x, -q.y); }

// one atlas cell (row * 4 + col) at tile metres t, with tile-metre screen gradients gx, gy (mip clamped to 4: the 16 px gutter keeps 1 px there)
float4 HlGA(float cell, float2 t, float2 gx, float2 gy)
{
    t = clamp(t, 0.0, 8.0);
    float row = floor(cell / 4.0 + 0.001), col = cell - row * 4.0;
    float2 uv = float2(col * 0.25 + (16.0 + t.x * 60.0) / 2048.0, 1.0 - (row * 0.25 + (16.0 + t.y * 60.0) / 2048.0));
    const float k = 60.0 / 2048.0;
    float2 ux = float2(gx.x, -gx.y) * k, uy = float2(gy.x, -gy.y) * k;
    float m = max(length(ux), length(uy)), cap = 16.0 / 2048.0;
    if (m > cap) { ux *= cap / m; uy *= cap / m; }
    return SAMPLE_TEXTURE2D_GRAD(_GroundAtlas, sampler_GroundAtlas, uv, ux, uy);
}

// the composite: tone around the street (R 0.5 is the street exactly; dark marks stop at 0.72 / 0.95), worn paint, the ink line
float3 HlGroundMix(float3 a, float4 s, float wear, float lineK, float toneK, float edgeK, float3 haz)
{
    a *= lerp(1.0, lerp(0.72, 1.18, s.r) / 0.95, toneK);
    float3 pc = lerp(_GroundPaint.rgb, haz, s.b);
    a = lerp(a, pc, saturate(s.g * wear) * toneK);
    return lerp(a, _GroundInk.rgb, saturate(s.a * lineK * edgeK));
}

// F1b: a stain quarter, read at the gameplay camera under FLAT: a stronger tone (R 0.5 the street, the oil core about 0.7 of it, the zones
// paper's -6 to -10 steps at the rim, a little past it in the core) and a hue by kind (oil and tyre brown-black, rust warm, a puddle cool), so it no longer needs wash or grime to show
float3 HlGroundStain(float3 a, float4 s, float kind, float toneK)
{
    float d = saturate((0.5 - s.r) * 0.9);
    float rust = step(0.5, kind) * step(kind, 1.5), pud = step(2.5, kind);
    float3 tint = lerp(lerp(float3(0.95, 0.85, 0.74), float3(1.0, 0.66, 0.45), rust), float3(0.78, 0.86, 1.0), pud);
    float3 st = a * lerp(float3(1.0, 1.0, 1.0), tint, saturate(d * 2.5)) * (1.0 - d);
    return lerp(a, st, toneK);
}

// F1b: a bay number before a loading door (GroundPlan.Doors, a Numeral strip): two stencil glyphs of 0.4 H x H (H 6 m, or 4 m on a
// shallow apron) from the digits cell, worn bone at full stencil strength on a soot-dark panel 0.35 m round them, the glyphs' bottom toward
// the approach. Paint value stays under the zones paper's 0.72 (Dust - 0.10): bone at 0.68 over the panel's 0.6 x street.
float3 HlGroundNumeral(float3 o, float4 sb, float2 l, float2 gx, float2 gy, float toneK)
{
    float rot = HlBits(sb.r, 4.0, 2.0);
    float H = HlBits(sb.r, 6.0, 1.0) > 0.5 ? 4.0 : 6.0, W = H * 0.8;
    float2 cc = float2(sb.g, sb.b) / 10.0 - 8.0;
    float2 q = HlGRot(l - cc, rot);
    float2 t = float2(q.x, -q.y) + float2(W, H) * 0.5;      // numeral metres: u along the wall, v down toward the approach
    float2 tx = HlTileD(gx, rot, false), ty = HlTileD(gy, rot, false);
    float aa = max(length(float2(tx.x, ty.x)) + length(float2(tx.y, ty.y)), 0.004);
    float2 dp = abs(t - float2(W, H) * 0.5) - (float2(W, H) * 0.5 + 0.35);
    float pad = 1.0 - smoothstep(0.0, aa, max(dp.x, dp.y));
    if (pad <= 0.0) return o;
    o *= lerp(1.0, 0.6, pad * toneK);
    if (t.x < 0.0 || t.y < 0.0 || t.x >= W || t.y >= H) return o;
    bool tens = t.x < W * 0.5;
    float n = sb.a, tn = floor(n / 10.0 + 0.001);
    float dg = tens ? tn : n - tn * 10.0;
    float dr = floor(dg / 5.0 + 0.001), dc = dg - dr * 5.0;
    float k = 4.0 / H;                                     // the atlas glyph is 1.6 x 4 tile metres
    float2 st = float2(dc * 1.6 + (t.x - (tens ? 0.0 : W * 0.5)) * k, dr * 4.0 + t.y * k);
    float4 s = HlGA(14.0, st, tx * k, ty * k);
    return lerp(o, _GroundPaint.rgb, saturate(s.g) * 0.68 * toneK);
}

// a strip through the cell: a rail track (the rail-band tile on its centreline, two steel heads at the 1.5 m gauge) or a wall trench
float3 HlGroundStrip(float3 a, float3 street, float4 sb, float2 l, float2 cam, float2 gx, float2 gy, float lineK, float toneK, float wear)
{
    float kind = HlBits(sb.r, 0.0, 3.0); bool trench = HlBits(sb.r, 3.0, 1.0) > 0.5;
    if (kind > 3.5) return HlGroundNumeral(a, sb, l, gx, gy, toneK);
    float along, across, camAcross; float2 ga, gc;   // screen gradients (d/dx, d/dy) of along and across; camAcross: the eye's across
    if (kind < 2.5)
    {
        bool ax = kind < 1.5;
        float al = ax ? l.x : l.y;
        if (al < sb.b / 16.0 || al > sb.a / 16.0) return a;
        across = (ax ? l.y : l.x) - (sb.g / 10.0 - 8.0);
        camAcross = (ax ? cam.y : cam.x) - (sb.g / 10.0 - 8.0);
        along = al;
        ga = ax ? float2(gx.x, gy.x) : float2(gx.y, gy.y); gc = ax ? float2(gx.y, gy.y) : float2(gx.x, gy.x);
    }
    else
    {
        float2 cc = float2(sb.g, sb.b) / 10.0 - 8.0; float R = sb.a / 16.0;
        float2 d = l - cc; float r = length(d);
        float q = HlBits(sb.r, 4.0, 2.0);
        float sx = (q < 0.5 || q > 2.5) ? 1.0 : -1.0, sz = q < 1.5 ? 1.0 : -1.0;
        if (d.x * sx < 0.0 || d.y * sz < 0.0) return a;
        float2 rad = d / max(r, 1e-3), tg = float2(-rad.y, rad.x);
        across = r - R; along = atan2(d.y, d.x) * R; camAcross = length(cam - cc) - R;
        ga = float2(dot(tg, gx), dot(tg, gy)); gc = float2(dot(rad, gx), dot(rad, gy));
    }
    float hw = trench ? 1.35 : 1.95;
    float aa = max(length(gc), 0.004) * 1.5;
    float win = 1.0 - smoothstep(hw - aa, hw, abs(across));
    if (win <= 0.0) return a;
    float2 t = float2(frac(along / 8.0) * 8.0, 4.0 + across);
    float4 s = HlGA(trench ? 4.0 : 9.0, t, float2(ga.x, gc.x), float2(ga.y, gc.y));
    float3 m = HlGroundMix(street, s, wear, lineK, toneK, 1.0, _GroundHazard.rgb);
    if (trench)
    {
        // F1b: the recess reads at 19 m and under FLAT: the pit (inside the 0.75 m inner lip) darker again, a lit steel lip, and thick ink on
        // the outer edges (0.14 m, never under about 2.4 px) that holds past the atlas's mips
        float ac = abs(across);
        float pit = 1.0 - smoothstep(0.75 - aa, 0.75, ac);
        float wl = max(0.07, aa * 0.8);
        float lip = (1.0 - pit) * (1.0 - smoothstep(1.0 - wl - aa, 1.0 - wl, ac));
        m *= lerp(1.0, 0.62, pit * toneK);
        m = lerp(m, _GroundSteel.rgb * 0.8, lip * 0.35 * toneK);
        // F2 fix pass: the rim nearer the eye is the edge it looks over into the cut, so its ink is thicker (about 3 px at the resting
        // pitch 12, where the cut is a sliver): depth reads at p12, not only from above
        float nearK = step(0.0, across * camAcross);
        wl = lerp(wl, max(0.16, aa * 2.2), nearK);
        float edge = 1.0 - smoothstep(wl, wl + aa, abs(ac - 1.0));
        m = lerp(m, _GroundInk.rgb, edge * max(lineK, 0.6));
    }
    else
    {
        float dr = abs(abs(across) - 0.75);
        float groove = 1.0 - smoothstep(0.13, 0.13 + aa, dr), head = 1.0 - smoothstep(0.06, 0.06 + aa, dr);
        m = lerp(m, _GroundInk.rgb, groove * max(lineK, 0.5));
        m = lerp(m, _GroundSteel.rgb, head);
    }
    return lerp(a, m, win);
}

// water: the dock's water ink deepened to the past-edge strip's shade, static swell dashes (a hash, no clock), the quay face's shadow and ink line
float3 HlGroundWater(float2 l, float2 w, float land, float lineK, float2 gx, float2 gy)
{
    float3 c = _GroundWater.rgb;
    bool ns = HlBits(land, 0.0, 2.0) < 0.5;   // no east or west quay: swell runs along x
    float2 p = ns ? w : w.yx;
    float2 id = floor(float2(p.x / 3.0, p.y / 1.3));
    float h = frac(sin(dot(id, float2(12.9898, 78.233))) * 43758.5453);
    float h2 = frac(h * 7.31);
    float fx = p.x / 3.0 - id.x, fy = p.y / 1.3 - id.y;
    float aa = max(length(ns ? float2(gx.y, gy.y) : float2(gx.x, gy.x)) / 1.3, 0.004) * 1.5;
    float dash = (1.0 - smoothstep(0.05, 0.05 + aa, abs(fy - (0.3 + 0.4 * h)))) * step(h2 * 0.4, fx) * step(fx, h2 * 0.4 + 0.45);
    c = lerp(c, c * 1.9 + 0.02, dash * 0.55 * lineK);
    float d = 99.0;
    if (HlBits(land, 0.0, 1.0) > 0.5) d = min(d, 8.0 - l.x);
    if (HlBits(land, 1.0, 1.0) > 0.5) d = min(d, l.x);
    if (HlBits(land, 2.0, 1.0) > 0.5) d = min(d, 8.0 - l.y);
    if (HlBits(land, 3.0, 1.0) > 0.5) d = min(d, l.y);
    c *= lerp(0.5, 1.0, smoothstep(0.25, 1.8, d));
    float da = max(length(gx) + length(gy), 0.004);
    return lerp(c, _GroundInk.rgb, (1.0 - smoothstep(0.1, 0.1 + da, d)) * lineK);
}

// slice F2: an open trench length is a real 1 m cut (Gen's FoundryGround), so it has no floor top for the strip's pit; its walls and the
// bottom DistrictView meshes at y 0 (street ink, below the street top) read as a pit darker than the grates' (F2 fix pass: x 0.34 on the
// bottom and a wall that darkens from x 0.6 at the rim to 0.3), faded with the floor's tone. Street material only (mode 1); a few ALU.
float3 HlGroundPit(float3 a, float wy, float ny, float distC)
{
    float toneK = 1.0 - smoothstep(_GroundParams.w, _GroundParams.w + _GroundTile.w, distC);
    float depth = saturate(_GroundParams.y - wy);            // 0 at the rim, 1 at the bottom (the cut is 1 m deep)
    // F2 fix pass: darker, so the far wall (the face the eye sees at pitch 12) reads as a pit from the rim down, under the grates' 0.62
    float k = lerp(lerp(0.6, 0.3, depth), 0.34, step(0.7, ny));
    return lerp(a, _GroundStreet.rgb * k, toneK);
}

// The floor's albedo at a floor pixel. mode (_GroundParams.x): 1 the street material, 2 a material recoloured only in flagged cells (pave,
// rail), 3 the water material in water cells. Returns a unchanged where the cell says nothing to this material.
float3 HlGround(float3 a, float3 ws, float distC, float2 gx, float2 gy)
{
    float2 w = ws.xz; float2 cf = floor(w / 8.0);
    if (cf.x < 0.0 || cf.y < 0.0 || cf.x >= _GroundTile.x || cf.y >= _GroundTile.y) return a;
    int2 c = int2(cf);
    float4 t0 = HlGB(c, 0), t1 = HlGB(c, 1);
    float mode = _GroundParams.x;
    float base = HlBits(t0.r, 0.0, 4.0);
    bool water = base > 14.5;
    if (mode > 2.5) { if (!water) return a; }
    else if (water || (mode > 1.5 && HlBits(t0.r, 7.0, 1.0) < 0.5)) return a;
    float2 l = w - cf * 8.0;
    float lineK = 1.0 - smoothstep(_GroundParams.z, _GroundParams.w, distC);
    float toneK = 1.0 - smoothstep(_GroundParams.w, _GroundParams.w + _GroundTile.w, distC);
    if (water) return HlGroundWater(l, w, t1.b, lineK, gx, gy);
    float3 street = _GroundStreet.rgb * (1.0 + (t0.a - 128.0) / 8.0 * 0.03 * toneK);
    float rot = HlBits(t0.r, 4.0, 2.0); bool mir = HlBits(t0.r, 6.0, 1.0) > 0.5;
    float wear = t1.g / 255.0 * 0.6;   // GroundPlan.PaintMax
    float edgeK = 1.0;
    if (HlBits(t1.r, 0.0, 1.0) > 0.5 && l.x > 7.65) edgeK = 0.0;
    if (HlBits(t1.r, 1.0, 1.0) > 0.5 && l.x < 0.35) edgeK = 0.0;
    if (HlBits(t1.r, 2.0, 1.0) > 0.5 && l.y > 7.65) edgeK = 0.0;
    if (HlBits(t1.r, 3.0, 1.0) > 0.5 && l.y < 0.35) edgeK = 0.0;
    float3 o = HlGroundMix(street, HlGA(base, HlTileOf(l, rot, mir), HlTileD(gx, rot, mir), HlTileD(gy, rot, mir)), wear, lineK, toneK, edgeK, _GroundHazard.rgb);
    float ok = HlBits(t0.g, 0.0, 3.0);
    if (ok > 0.5 && _GroundTile.z > 0.5)
    {
        float orot = HlBits(t0.g, 3.0, 2.0); float sub = t0.b;
        float2 ot = HlTileOf(l, orot, false), st = ot;
        float cell = 12.0; bool inWin = true;
        if (ok > 1.5 && ok < 2.5)   // the bay line's window, in step maths: the old bool ?: (sub < 0.5 ? ot.y > 6.2 : ...) became a select on a
        {                           // bool that the GLCore translator wrote as "GetBitcastOp" in the no-fog variant; Netsight turns fog off, so the
                                    // first frame of Netsight on the Foundry floor failed that variant and crashed the SRP Batcher (2026-11-23)
            cell = 13.0;
            float wTop = 1.0 - step(ot.y, 6.2);                                    // ot.y > 6.2
            float wCorner = (1.0 - step(4.0, ot.x)) * (1.0 - step(4.0, ot.y));     // ot.x < 4 and ot.y < 4
            float s0 = 1.0 - step(0.5, sub), s1 = 1.0 - step(1.5, sub);            // sub < 0.5, sub < 1.5
            inWin = s0 * wTop + (1.0 - s0) * (s1 * wCorner + (1.0 - s1)) > 0.5;
        }
        else if (ok > 2.5 && ok < 3.5)   // F1's cell digits: no plan emits them since F1b (Numeral strips); kept, as dropping the branch
        {                                // tripped the GLCore translator's GetBitcastOp error on this shader
            cell = 14.0; bool tens = ot.x < 4.0;
            float tn = floor(sub / 10.0 + 0.001);
            float dg = tens ? tn : sub - tn * 10.0;
            float dr = floor(dg / 5.0 + 0.001), dc = dg - dr * 5.0;
            inWin = ot.x >= 2.4 && ot.x < 5.6 && ot.y >= 2.0 && ot.y < 6.0;
            st = float2(dc * 1.6 + (ot.x - (tens ? 2.4 : 4.0)), dr * 4.0 + (ot.y - 2.0));
        }
        else if (ok > 3.5)
        {
            cell = 15.0; float qd = HlBits(sub, 2.0, 2.0), kd = HlBits(sub, 0.0, 2.0);
            float2 qo = float2(HlBits(qd, 0.0, 1.0), HlBits(qd, 1.0, 1.0)) * 4.0, so = float2(HlBits(kd, 0.0, 1.0), HlBits(kd, 1.0, 1.0)) * 4.0;
            inWin = ot.x >= qo.x && ot.y >= qo.y && ot.x < qo.x + 4.0 && ot.y < qo.y + 4.0;
            st = ot - qo + so;
        }
        if (inWin)
        {
            float4 os = HlGA(cell, st, HlTileD(gx, orot, false), HlTileD(gy, orot, false));
            if (ok > 3.5) o = HlGroundStain(o, os, HlBits(sub, 0.0, 2.0), toneK);   // F1b: stains by tone and hue (HlGroundStain)
            else o = HlGroundMix(o, os, wear, lineK, toneK, 1.0, HlBits(t0.g, 5.0, 1.0) > 0.5 ? _GroundGov.rgb : _GroundHazard.rgb);
        }
    }
    float2 cam = _WorldSpaceCameraPos.xz - cf * 8.0;   // the eye in cell-local metres (a trench's near rim)
    float4 s0 = HlGB(c, 2);
    if (s0.r > 0.5) o = HlGroundStrip(o, street, s0, l, cam, gx, gy, lineK, toneK, wear);
    float4 s1 = HlGB(c, 3);
    if (s1.r > 0.5) o = HlGroundStrip(o, street, s1, l, cam, gx, gy, lineK, toneK, wear);
    return o;
}

#endif
