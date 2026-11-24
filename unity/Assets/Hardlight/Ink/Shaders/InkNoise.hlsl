// Cheap hash and value noise shared by the ink shaders. No textures: everything is procedural.
#ifndef INK_NOISE_INCLUDED
#define INK_NOISE_INCLUDED

float InkHash13(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.zyx + 31.32);
    return frac((p.x + p.y) * p.z);
}

float InkHash12(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float InkNoise3(float3 p)
{
    float3 i = floor(p);
    float3 f = frac(p);
    f = f * f * (3 - 2 * f);
    float a = lerp(lerp(InkHash13(i), InkHash13(i + float3(1, 0, 0)), f.x),
                   lerp(InkHash13(i + float3(0, 1, 0)), InkHash13(i + float3(1, 1, 0)), f.x), f.y);
    float b = lerp(lerp(InkHash13(i + float3(0, 0, 1)), InkHash13(i + float3(1, 0, 1)), f.x),
                   lerp(InkHash13(i + float3(0, 1, 1)), InkHash13(i + float3(1, 1, 1)), f.x), f.y);
    return lerp(a, b, f.z);
}

float InkNoise2(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(InkHash12(i), InkHash12(i + float2(1, 0)), f.x),
                lerp(InkHash12(i + float2(0, 1)), InkHash12(i + float2(1, 1)), f.x), f.y);
}

float InkFbm3(float3 p)
{
    return 0.5 * InkNoise3(p) + 0.3 * InkNoise3(p * 2.03 + 7.1) + 0.2 * InkNoise3(p * 4.11 + 3.7);
}

float InkFbm2(float2 p)
{
    return 0.5 * InkNoise2(p) + 0.3 * InkNoise2(p * 2.03 + 7.1) + 0.2 * InkNoise2(p * 4.11 + 3.7);
}

// ---- Kit shading (Undercity look S5): palette remap, base grime, rain streaks, panel steps and lit window slots, all procedural in world
// space (no textures, no clock: both co-op machines draw the same pixels, and nothing swims when the camera moves). Each feature has its own
// amount (0 = off, 1 = full): amt.x palette, amt.y grime, amt.z streaks, amt.w panels; windows is the sixth. night is the global night
// blend (0 when unset). albedo is the linear surface colour in and out; emis is the HDR light to add after lighting (zero by day).
// Palette: red, gunmetal, white, grey and sodium orange only. No pink, no cyan. Rust is browner and darker than State red.
void InkKitShade(inout float3 albedo, float3 ws, float3 n, float4 amt, float dist, float wallEnc, float2 faceUV, float ground)
{
    float2 fwUV = fwidth(faceUV) + 1e-4;   // derivatives stay outside the branches
    float3 an = abs(n);
    float wall = 1.0 - smoothstep(0.25, 0.5, an.y);
    float u = an.x > an.z ? ws.z : ws.x;
    float axis = an.x > an.z ? 31.7 : 0.0;

    // 1. palette remap: desaturate, then tint toward gunmetal, concrete, sodium-lit ochre or rust, by a smooth ~40 m hash of the position
    if (amt.x > 0.001)
    {
        float lum = dot(albedo, float3(0.2126, 0.7152, 0.0722));
        float mx = max(albedo.r, max(albedo.g, albedo.b)), mn = min(albedo.r, min(albedo.g, albedo.b));
        float sat = (mx - mn) / max(mx, 1e-4);
        // only State red is kept: this runs on the kit buildings' material alone (their neon is a separate mesh), so a saturated teal, cyan or pink wall is
        // an off-palette kit colour to pull in, not a sign to protect
        float prot = step(0.35, albedo.r) * (1.0 - smoothstep(0.1, 0.3, max(albedo.g, albedo.b) / max(albedo.r, 1e-4)));
        float h = saturate((InkNoise2(ws.xz * 0.025 + 5.3) - 0.5) * 2.6 + 0.5);
        float h2 = InkNoise2(ws.xz * 0.025 + 17.9);
        float3 gun = float3(0.92, 0.98, 1.06), conc = float3(1.03, 1.0, 0.96), ochre = float3(1.1, 1.0, 0.82), rust = float3(1.5, 0.9, 0.6) * 0.7;   // S3's night grade tips cool tones green, so gunmetal is near neutral and the ochre is pale
        // soft transitions: a hard step in h would cut a seam up one wall
        float3 tint = lerp(lerp(lerp(gun * 0.85, conc, smoothstep(0.3, 0.5, h)), ochre, smoothstep(0.82, 0.92, h)), conc * 0.8, smoothstep(0.7, 0.8, h) * (1.0 - smoothstep(0.82, 0.92, h)));
        float warm = saturate((albedo.r - albedo.b) / max(mx, 1e-4) * 2.0);   // terracotta and tan faces go rust, never toward State red
        tint = lerp(tint, rust, warm * 0.8);
        // a bright kit face (a blank sign board, a cream wall) is compressed toward concrete so it never reads as a lit white block at night
        float lumC = lum < 0.4 ? lum : 0.4 + (lum - 0.4) * 0.35;
        float3 mapped = lerp(lumC.xxx * tint * (0.82 + 0.36 * h2), albedo * (lumC / max(lum, 1e-4)), 0.15);
        albedo = lerp(albedo, mapped, saturate(amt.x) * (1.0 - prot));
    }

    // 2. grime gradient: darker and dirtier toward the base, strongest in the first 6 m, two ink steps with a ragged edge
    if (amt.y > 0.001)
    {
        float gh = saturate((ws.y - 1.0) / 6.0 + (InkNoise2(float2(u * 0.5, ws.y * 0.35)) - 0.5) * 0.5);
        float dirt = 0.55 * smoothstep(0.12, 0.3, 1.0 - gh) + 0.45 * smoothstep(0.62, 0.8, 1.0 - gh);
        float3 soot = albedo * float3(0.34, 0.33, 0.34);
        albedo = lerp(albedo, soot, dirt * saturate(amt.y) * (1.0 - 0.5 * (1.0 - wall)));
    }

    // 3. rain streaks: vertical, world-space noise stretched on y, on walls only, faded out with distance
    if (amt.z > 0.001 && wall > 0.001)
    {
        float sn = InkNoise2(float2(u * 1.7, ws.y * 0.09));
        float sg = smoothstep(0.35, 0.55, InkNoise2(float2(u * 0.4 + 9.0, ws.y * 0.03 + axis)));
        float s = smoothstep(0.64, 0.7, sn) * sg * saturate(1.5 - dist / 70.0);
        albedo *= 1.0 - 0.3 * s * saturate(amt.z) * wall;
    }

    // 4. panel steps: three value steps per 3 m x 3.2 m panel, low contrast, fading out where the cells would shimmer
    if (amt.w > 0.001 && wall > 0.001)
    {
        float2 pc = floor(float2(u / 3.0, ws.y / 3.2));
        float q = floor(InkHash12(pc * 1.31 + axis) * 3.0) / 2.0 - 0.5;
        float nearK = 1.0 + 0.7 * ground * (1.0 - smoothstep(4.0, 12.0, ws.y - 1.0));   // street level: bigger steps, where a mech's eye is
        albedo *= 1.0 + q * 0.12 * saturate(amt.w) * nearK * wall * saturate(1.6 - dist / 90.0);
    }

    // 6. street level (ground > 0.5): a darker plinth for the first 1.4 m, dark glass panes and door slots on the wall's own bay grid within 12 m,
    // so a lane wall is never a blank slab. Crisp flat steps; panes and doors only on real wall faces (wallEnc > 0).
    if (ground > 0.5 && wall > 0.001)
    {
        float h = ws.y - 1.0;
        float plinth = 1.0 - smoothstep(1.35, 1.45, h);
        albedo *= 1.0 - 0.5 * plinth * wall * saturate(1.5 - dist / 60.0) * ground;
        if (wallEnc > 0.002 && h < 12.0 && faceUV.y >= 0.0 && faceUV.y < 4.0)
        {
            float2 id = floor(faceUV), f = frac(faceUV);
            float floors = round(wallEnc * 128.0);
            float fseed = dot(floor(n.xz * 16.0 + 0.5), float2(0.37, 0.61)) + floors * 0.173;
            float2 hid = id + frac(fseed * 0.37) * 57.0;
            float r = InkHash12(hid * 1.77 + 3.1), r2 = InkHash12(hid * 2.91 + 9.7);
            bool door = id.y < 0.5 && r2 < 0.12;
            float2 lo = door ? float2(0.3, 0.0) : float2(0.2, 0.3), hi = door ? float2(0.7, 0.63) : float2(0.8, 0.757);
            float m = smoothstep(lo.x - fwUV.x, lo.x, f.x) * (1.0 - smoothstep(hi.x, hi.x + fwUV.x, f.x)) * smoothstep(lo.y - fwUV.y, lo.y, f.y) * (1.0 - smoothstep(hi.y, hi.y + fwUV.y, f.y));
            float has = (door || r < 0.55) ? 1.0 : 0.0;
            float fade = saturate(1.6 - dist / 70.0);
            albedo = lerp(albedo, door ? albedo * 0.3 : float3(0.025, 0.04, 0.075), m * has * fade * ground);
            float sill = smoothstep(0.2 - fwUV.y, 0.2, f.y) * (1.0 - smoothstep(0.27, 0.27 + fwUV.y, f.y)) * smoothstep(0.1 - fwUV.x, 0.1, f.x) * (1.0 - smoothstep(0.9, 0.9 + fwUV.x, f.x));
            albedo = lerp(albedo, albedo * 1.7 + 0.015, sill * (door ? 0.0 : has) * fade * ground);
        }
    }
}

// ---- Kit windows (Undercity look S5, night): crisp flat rectangles on real wall panels, steady, emissive only. wallEnc is the vertex alpha UndercityKitView
// sets on a big flat face: floors / 128 (0 = not a wall). faceUV is that face's coordinate: x in bays (whole numbers at the cell edges, about 2 m
// across), y in floors of exactly 3.5 m from the face's foot. Each window is 1.2 m x 1.6 m with a dark mullion down the middle, a flat colour, a
// brighter one in five; 35 to 40% of cells lit at full night; tall faces (megablocks, 8 floors or more) light whole rows as long strips of small
// panes. style 1 (the far ring) is sparse (14%), sodium and warm white only, no mullion. No dither: this is added after the see-through fade.
float3 InkKitWindows(float3 ws, float3 n, float2 faceUV, float wallEnc, float night, float amount, float style, float dist, float ground)
{
    float3 an = abs(n);
    float floors = round(wallEnc * 128.0);
    float2 fw = fwidth(faceUV) + 1e-4;
    if (amount < 0.001 || night < 0.001 || floors < 0.5 || an.y > 0.4 || (ground < 0.5 && ws.y < 2.5)) return 0;
    float2 id = floor(faceUV), f = frac(faceUV);
    if (id.y < 0.0 || id.y >= floors || id.x < 0.0) return 0;
    // a per-face seed that is constant over the face (the wall's normal and floor count); the plane coordinate is not, on a wall off the axes, and made the panes noise
    float face = dot(floor(n.xz * 16.0 + 0.5), float2(0.37, 0.61)) + floors * 0.173;
    float2 hid = id + frac(face * 0.37) * 57.0;
    float r = InkHash12(hid * 1.77 + 3.1), r2 = InkHash12(hid * 2.91 + 9.7), rr = InkHash12(float2(id.y, 5.0) + frac(face * 0.37) * 91.0);
    bool ring = style > 0.5;
    bool stripRow = !ring && floors >= 8.0 && rr > 0.72;
    float share = (ring ? 0.14 : 0.38) * smoothstep(0.0, 0.7, night);
    bool door = ground > 0.5 && id.y < 0.5 && r2 < 0.12;
    float on = door ? step(0.4, r) : stripRow ? step(1.0 - 0.9 * smoothstep(0.0, 0.7, night), r) : step(1.0 - share, r);
    float2 lo = door ? float2(0.42, 0.03) : stripRow ? float2(0.25, 0.4) : float2(0.23, 0.3), hi = door ? float2(0.58, 0.62) : stripRow ? float2(0.75, 0.6) : float2(0.77, 0.757);
    float m = smoothstep(lo.x - fw.x, lo.x, f.x) * (1.0 - smoothstep(hi.x, hi.x + fw.x, f.x)) * smoothstep(lo.y - fw.y, lo.y, f.y) * (1.0 - smoothstep(hi.y, hi.y + fw.y, f.y));
    if (!ring && !door)
    {
        float gap = stripRow ? 0.07 : 0.05;                                   // a dark mullion: down the middle of a window, between the panes of a strip
        float c = stripRow ? abs(f.x - 0.5) : abs(f.x - 0.5);
        m *= smoothstep(gap * 0.5, gap * 0.5 + fw.x, c);
    }
    float k = frac(r2 * 7.31);
    // about 50% warm yellow, 35% sodium, 15% white (the white one a little lower, so it does not clip to a pure white block)
    float3 col = ring ? (k < 0.55 ? float3(1.0, 0.45, 0.06) : float3(1.0, 0.9, 0.7))
               : (k < 0.5 ? float3(1.0, 0.78, 0.32) : (k < 0.85 ? float3(1.0, 0.45, 0.06) : float3(0.9, 0.84, 0.72)));
    float bright = r2 > 0.8 ? 1.2 : 1.0;
    return col * (m * on * saturate(amount) * 1.9 * bright * saturate(1.5 - dist / (ring ? 420.0 : 130.0)));
}

// Street-level breakup for the Undercity's voxel walls, which are axis aligned: world bays of 2 m, floors of 3.5 m from the street (y 1), within 12 m
// of it. A darker plinth to 1.4 m, dark glass panes in 55% of the cells (1.2 x 1.6 m) and a door slot in 12% of the ground-floor cells, crisp flat steps.
void InkWallGrid(inout float3 albedo, float3 ws, float3 n, float dist)
{
    float3 an = abs(n);
    float u = an.x > an.z ? ws.z : ws.x, plane = an.x > an.z ? ws.x : ws.z;
    float h = ws.y - 1.0;
    float2 cell = float2(u / 2.0, h / 3.5);
    float2 fw = fwidth(cell) + 1e-4;
    float plinth = 1.0 - smoothstep(1.35, 1.45, h);
    albedo *= 1.0 - 0.5 * plinth * saturate(1.5 - dist / 60.0);
    if (h < 0.0 || h > 12.0) return;
    float2 id = floor(cell), f = frac(cell);
    float2 hid = id + frac(floor(plane + 0.5) * 0.37) * 57.0;
    float r = InkHash12(hid * 1.77 + 3.1), r2 = InkHash12(hid * 2.91 + 9.7);
    bool door = id.y < 0.5 && r2 < 0.12;
    float2 lo = door ? float2(0.3, 0.0) : float2(0.2, 0.3), hi = door ? float2(0.7, 0.63) : float2(0.8, 0.757);
    float m = smoothstep(lo.x - fw.x, lo.x, f.x) * (1.0 - smoothstep(hi.x, hi.x + fw.x, f.x)) * smoothstep(lo.y - fw.y, lo.y, f.y) * (1.0 - smoothstep(hi.y, hi.y + fw.y, f.y));
    float has = (door || r < 0.55) ? 1.0 : 0.0;
    albedo = lerp(albedo, door ? albedo * 0.3 : float3(0.025, 0.04, 0.075), m * has * saturate(1.6 - dist / 70.0));
    float sill = smoothstep(0.2 - fw.y, 0.2, f.y) * (1.0 - smoothstep(0.27, 0.27 + fw.y, f.y)) * smoothstep(0.1 - fw.x, 0.1, f.x) * (1.0 - smoothstep(0.9, 0.9 + fw.x, f.x));
    albedo = lerp(albedo, albedo * 1.7 + 0.015, sill * (door ? 0.0 : has) * saturate(1.6 - dist / 70.0));
}

#endif
