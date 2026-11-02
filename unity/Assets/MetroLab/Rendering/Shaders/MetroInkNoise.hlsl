// Cheap hash and value noise shared by the ink shaders. No textures: everything is procedural.
#ifndef METRO_INK_NOISE_INCLUDED
#define METRO_INK_NOISE_INCLUDED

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

#endif
