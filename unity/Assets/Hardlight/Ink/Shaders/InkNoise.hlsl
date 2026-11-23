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
void InkKitShade(inout float3 albedo, out float3 emis, float3 ws, float3 n, float4 amt, float windows, float night, float dist, float wallFlag, float2 faceUV)
{
    emis = 0;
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
        // bright saturated colours are State red, crew pink and cyan and neon: never touched
        float prot = smoothstep(0.62, 0.82, sat) * smoothstep(0.3, 0.55, mx);
        float h = saturate((InkNoise2(ws.xz * 0.025 + 5.3) - 0.5) * 2.6 + 0.5);
        float h2 = InkNoise2(ws.xz * 0.025 + 17.9);
        float3 gun = float3(0.82, 0.95, 1.12), conc = float3(1.02, 0.99, 0.93), ochre = float3(1.25, 1.0, 0.65), rust = float3(1.55, 0.88, 0.55) * 0.68;
        // soft transitions: a hard step in h would cut a seam up one wall
        float3 tint = lerp(lerp(lerp(gun * 0.85, conc, smoothstep(0.22, 0.42, h)), ochre, smoothstep(0.52, 0.72, h)), conc * 0.8, smoothstep(0.78, 0.9, h));
        float warm = saturate((albedo.r - albedo.b) / max(mx, 1e-4) * 2.0);   // terracotta and tan faces go rust, never toward State red
        tint = lerp(tint, rust, warm * 0.8);
        float3 mapped = lerp(lum.xxx * tint * (0.82 + 0.36 * h2), albedo, 0.15);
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
        albedo *= 1.0 + q * 0.12 * saturate(amt.w) * wall * saturate(1.6 - dist / 90.0);
    }

    // 5. lit window slots and light strips, on real wall panels only (wallFlag is the vertex alpha UndercityKitView sets on big flat faces; faceUV is
    // that face's own bay and floor coordinate, whole numbers at the cell edges, so slots sit in rows and columns and never touch a corner).
    // About 30% of cells light at full night, warm sodium and tungsten most, some white, a few teal; steady; cells come on one by one as night rises.
    if (windows > 0.001 && night > 0.001 && wallFlag > 0.5 && wall > 0.001 && ws.y > 2.5)
    {
        float2 id = floor(faceUV), f = frac(faceUV);
        float face = an.x > an.z ? ws.x : ws.z;
        float2 hid = id + frac(face * 0.37) * 57.0;
        float r = InkHash12(hid * 1.77 + 3.1), r2 = InkHash12(hid * 2.91 + 9.7);
        float share = 0.3 * smoothstep(0.0, 0.7, night);
        float on = step(1.0 - share, r);
        bool strip = r2 > 0.93;
        float2 lo = strip ? float2(0.06, 0.47) : float2(0.2, 0.4), hi = strip ? float2(0.94, 0.53) : float2(0.8, 0.58);
        float m = smoothstep(lo.x - fwUV.x, lo.x, f.x) * (1.0 - smoothstep(hi.x, hi.x + fwUV.x, f.x)) * smoothstep(lo.y - fwUV.y, lo.y, f.y) * (1.0 - smoothstep(hi.y, hi.y + fwUV.y, f.y));
        float k = frac(r2 * 7.31);
        float3 col = strip ? float3(1.0, 0.93, 0.8)
                   : (k < 0.3 ? float3(1.0, 0.45, 0.06) : (k < 0.68 ? float3(1.0, 0.7, 0.3) : (k < 0.88 ? float3(1.0, 0.95, 0.85) : float3(0.2, 0.62, 0.55))));   // sodium, tungsten, white, teal
        emis = col * (m * on * saturate(windows) * 2.4 * saturate(1.5 - dist / 130.0));
    }
}

#endif
