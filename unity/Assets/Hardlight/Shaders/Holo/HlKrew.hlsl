// The Krew takeover timeline (GDD-D269, Undercity ads takeover slice 1), the GPU twin of Hardlight.Runtime.Dressing.KrewTakeover (Runtime/Dressing/Undercity/
// KrewTakeover.cs); change one, change both (HardlightKrewTakeoverTests pins the numbers and reads this file for the constants). Shared by Hardlight/Screen and
// Hardlight/Holo (the plaza State figure). All inputs are globals KrewTakeoverView sets each frame from the raid clock (Tick x Dt), so a pause, a catch-up and
// every peer agree; none of it is a rule. The front is called a front, never by another name.
#ifndef HL_KREW_INCLUDED
#define HL_KREW_INCLUDED
float4 _KrewRelay[4];   // x, z, spliced at (s, -1 none), 0
float4 _KrewUplink;     // x, z of the terminal, activated at (s, -1 none), taken at (s, -1 none)
float _KrewNow, _KrewShare, _KrewHeld, _KrewCalm, _KrewFrontT0;   // raid clock s; the zone's charge 0..1; 1 Krew-held; 1 reduced effects; the front's start (s, -1 none)

static const float KREW_SPLICE_R = 120.0, KREW_SPLICE_TEAR = 1.5, KREW_FLASH_FROM = 0.35, KREW_FLASH_TO = 1.25, KREW_SPLICE_JIT = 0.4, KREW_SPLICE_GAP = 1.5;
static const float KREW_FRONT_SPEED = 60.0, KREW_FRONT_CAP = 6.4, KREW_FRONT_JIT = 0.15, KREW_MOSH = 0.4;
static const float KREW_QUIET_TO = 14.0, KREW_MIN_SLOT = 3.0, KREW_MAX_SLOT = 6.0, KREW_TAKEN_SPREAD = 0.8, KREW_FADE = 0.5, KREW_LAMP = 0.6;
static const float KREW_SHARE_BASE = 0.5, KREW_SHARE_CAP = 0.85, KREW_RESTORED_MAX = 2.0, KREW_HOLD_TEAR = 0.4, KREW_HELD_MIN = 20.0, KREW_HELD_SPAN = 20.0;

uint KrewMix(uint x) { x ^= x >> 16; x *= 0x7feb352du; x ^= x >> 15; x *= 0x846ca68bu; x ^= x >> 16; return x; }
float KrewH(uint seed, uint k, uint salt) { return float(KrewMix(seed * 0x9E3779B1u + k * 0x85EBCA6Bu + salt * 0xC2B2AE35u + 0x27D4EB2Fu) >> 8) / 16777216.0; }

// face 0 State, 1 Krew, 2 SIGNAL RESTORED; blend the Krew face's strength (a reduced cross-fade); tear 0..1; mosh 0..1 while the datamosh runs, else -1
struct KrewR { float face; float blend; float tear; float mosh; };

float KrewArrival(float d, uint seed) { return min(d / KREW_FRONT_SPEED, KREW_FRONT_CAP) + KREW_FRONT_JIT * KrewH(seed, 0u, 2u); }

KrewR KrewEval(float cx, float cz, uint seed)
{
    KrewR r; r.face = 0.0; r.blend = 0.0; r.tear = 0.0; r.mosh = -1.0;
    float now = _KrewNow; bool red = _KrewCalm > 0.5;
    if (_KrewHeld > 0.5)   // Krew-held: normal faces and a seeded glitch into the Krew face now and then; none when reduced
    {
        if (red) return r;
        float len = KREW_HELD_MIN + KREW_HELD_SPAN * KrewH(seed, 0u, 7u), p = now + len * KrewH(seed, 0u, 8u);
        uint k = (uint)floor(p / len);
        float u = p - float(k) * len - (len - KREW_SPLICE_TEAR) * 0.5;
        if (u >= 0.0 && u < KREW_SPLICE_TEAR)
        {
            r.tear = 1.0 - u / KREW_SPLICE_TEAR;
            if (u >= KREW_FLASH_FROM && u < KREW_FLASH_TO) { r.face = 1.0; r.blend = 1.0; }
        }
        return r;
    }
    float d = distance(float2(cx, cz), _KrewUplink.xy);
    if (_KrewUplink.w >= 0.0)
    {
        float at = _KrewUplink.w + KREW_TAKEN_SPREAD * KrewH(seed, 0u, 1u);
        if (now >= at) { r.face = 1.0; r.blend = red ? saturate((now - at) / KREW_FADE) : 1.0; return r; }
    }
    if (_KrewFrontT0 >= 0.0)
    {
        float ar = _KrewFrontT0 + KrewArrival(d, seed);
        if (now >= ar)
        {
            float u = now - ar;
            if (red) { r.face = 1.0; r.blend = saturate(u / KREW_FADE); return r; }
            if (u < KREW_MOSH) { r.tear = 1.0; r.mosh = u / KREW_MOSH; return r; }
            r.face = 1.0; r.blend = 1.0;
            float q = _KrewFrontT0 + KREW_QUIET_TO;
            if (now < q) return r;
            float len = KREW_MIN_SLOT + (KREW_MAX_SLOT - KREW_MIN_SLOT) * KrewH(seed, 0u, 3u), s0 = q + len * KrewH(seed, 0u, 4u);
            if (now < s0) return r;
            uint k = (uint)floor((now - s0) / len);
            float share = min(KREW_SHARE_CAP, KREW_SHARE_BASE + (1.0 - KREW_SHARE_BASE) * _KrewShare);
            if (KrewH(seed, k, 5u) >= share)
            {
                float st = now - s0 - float(k) * len;
                if (st < KREW_RESTORED_MAX) { r.face = 2.0; r.blend = 0.0; }
                if (st < KREW_HOLD_TEAR) r.tear = 1.0 - st / KREW_HOLD_TEAR;
                else if (st >= KREW_RESTORED_MAX && st < KREW_RESTORED_MAX + KREW_HOLD_TEAR) r.tear = 1.0 - (st - KREW_RESTORED_MAX) / KREW_HOLD_TEAR;
            }
            return r;
        }
    }
    if (!red)
    {
        float best = -1.0;
        [unroll] for (int i = 0; i < 4; i++)
        {
            float ai = _KrewRelay[i].z;
            if (ai < 0.0 || ai > now || distance(float2(cx, cz), _KrewRelay[i].xy) > KREW_SPLICE_R) continue;
            bool hushed = false;
            [unroll] for (int j = 0; j < 4; j++)
            {
                if (j == i) continue;
                float aj = _KrewRelay[j].z;
                if (aj < 0.0 || aj > now || distance(float2(cx, cz), _KrewRelay[j].xy) > KREW_SPLICE_R) continue;
                if ((aj < ai || (aj == ai && j < i)) && ai - aj < KREW_SPLICE_GAP) hushed = true;
            }
            if (!hushed && ai > best) best = ai;
        }
        if (best >= 0.0)
        {
            float u = now - best - KREW_SPLICE_JIT * KrewH(seed, 0u, 6u);
            if (u >= 0.0 && u < KREW_SPLICE_TEAR)
            {
                r.tear = 1.0 - u / KREW_SPLICE_TEAR;
                if (u >= KREW_FLASH_FROM && u < KREW_FLASH_TO) { r.face = 1.0; r.blend = 1.0; }
            }
        }
    }
    return r;
}

// the lamps' stutter as the front passes (1 lit, 0.15 on the dark beats); seed 0 like KrewTakeover.Lamp
float KrewLamp(float x, float z)
{
    if (_KrewCalm > 0.5 || _KrewFrontT0 < 0.0) return 1.0;
    float u = _KrewNow - (_KrewFrontT0 + KrewArrival(distance(float2(x, z), _KrewUplink.xy), 0u));
    if (u < 0.0 || u >= KREW_LAMP) return 1.0;
    int beat = (int)floor(u / 0.15);
    return (beat == 0 || beat == 2) ? 0.15 : 1.0;   // two dark beats in the 0.6 s window
}

// the tear's pirate-frame blocks over a row: re-rolled 3 times a second at most (the row shift may stay fast); twin of KrewTakeover.BlockOn
bool KrewBlock(uint seed, uint row, float tear)
{
    uint kb = (uint)floor(_KrewNow * 3.0);
    return tear > 0.0 && KrewH(seed, row + 53u * kb, 14u) >= 1.0 - 0.28 * tear;
}
#endif
