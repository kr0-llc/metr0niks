using System;

namespace Hardlight.Runtime.Dressing
{
    // The Krew's takeover of the Undercity's screens (GDD-D269, Undercity ads takeover slice 1): the timeline, in plain floats. No Sim and no Unity object types,
    // so a test runs it on a table. It is the CPU twin of Shaders/Holo/HlKrew.hlsl, which every screen (and the plaza's State figure) runs per pixel from the
    // same globals; change one, change both (HardlightKrewTakeoverTests pins the numbers). View only: nothing here is a rule.
    //
    // Per screen, seeded by its id (Seed): (a) a splice within SpliceRadius metres: a tear of SpliceTear s with a Krew flash, back to State; (b) the front
    // leaves the terminal at the activation at FrontSpeed m/s: a screen it passes datamoshes MoshTime s and flips Krew (a far screen is capped so the front is
    // across the whole map by 7 s); (c) hold: from QuietTo s Krew or SIGNAL RESTORED (at most RestoredMax s of a slot, a short tear on each change) by seeded timers, the Krew share min(0.85, 0.5 + 0.5 x the zone's charge), and no
    // flip at all between QuietFrom and QuietTo (the boss lands at 8 s); (d) taken: all Krew; Krew-held (op 1 done): the normal faces with a seeded glitch into the Krew face every HeldMin to HeldMin + HeldSpan s. Reduced effects: no tear, no mosh, no
    // hold flips, no splice flash; a 0.5 s cross-fade to Krew.
    public static class KrewTakeover
    {
        public enum Face : byte { Normal, Krew, Restored }

        public const float SpliceRadius = 120f, SpliceTear = 1.5f, SpliceFlashFrom = 0.35f, SpliceFlashTo = 1.25f, SpliceJitter = 0.4f, SpliceGap = 1.5f;
        public const float FrontSpeed = 60f, FrontCap = 6.4f, FrontJitter = 0.15f, MoshTime = 0.4f;
        public const float LampBeat = 0.15f, BlockRate = 3f, BlockShare = 0.28f;
        public const float QuietFrom = 7f, QuietTo = 14f, MinSlot = 3f, MaxSlot = 6f, TakenSpread = 0.8f, FadeTime = 0.5f, LampTime = 0.6f;
        public const float ShareBase = 0.5f, ShareCap = 0.85f, RestoredMax = 2f, HoldTear = 0.4f;   // hold: Krew share = min(ShareCap, ShareBase + (1 - ShareBase) x charge); SIGNAL RESTORED up to RestoredMax s of a slot; a HoldTear s tear on each side change
        public const float HeldMin = 20f, HeldSpan = 20f;   // Krew-held revisit: each screen glitches into its Krew face once every HeldMin..HeldMin+HeldSpan s (seeded), a splice-style tear and flash
        public const int MaxRelays = 4;

        /// What the view sets each frame (the shader reads the same numbers through its globals). Times are seconds of raid clock (Tick x Dt); -1 = not yet.
        public sealed class Frame
        {
            public float Now, UpX, UpZ, Activated = -1f, Taken = -1f, Share;
            public bool Held, Reduced;
            /// x, z, spliced-at seconds (-1 none), 0 for each of the four relays.
            public readonly float[] Relays = new float[MaxRelays * 4];
            public Frame() { for (int i = 0; i < MaxRelays; i++) Relays[i * 4 + 2] = -1f; }
            public void Relay(int i, float x, float z, float at) { Relays[i * 4] = x; Relays[i * 4 + 1] = z; Relays[i * 4 + 2] = at; Relays[i * 4 + 3] = 0f; }
        }

        /// What a screen shows now. Face: the settled face (Krew faces fade in over Blend 0..1 when reduced); Mosh: 0..1 while the front's datamosh runs, else -1;
        /// Tear: 0..1 glitch strength (splice tear, mosh).
        public struct Result { public Face Face; public float Blend, Tear, Mosh; }

        // ---- the seeded hash both sides share: integer ops only, so the CPU and the GPU agree
        public static uint Mix(uint x) { x ^= x >> 16; x *= 0x7feb352du; x ^= x >> 15; x *= 0x846ca68bu; x ^= x >> 16; return x; }
        /// 0..1 from a screen's seed, a counter and a salt (24 bits, exact in a float).
        public static float H(uint seed, uint k, uint salt) => (Mix(seed * 0x9E3779B1u + k * 0x85EBCA6Bu + salt * 0xC2B2AE35u + 0x27D4EB2Fu) >> 8) / 16777216f;
        /// A screen's seed from its look index: a whole number under 2^24 (the mesh carries it as a float).
        public static uint Seed(int look) => Mix((uint)look + 1u) & 0xFFFFFFu;

        static float Dist(float ax, float az, float bx, float bz) { float dx = ax - bx, dz = az - bz; return (float)Math.Sqrt(dx * dx + dz * dz); }
        static float Sat(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// Seconds after the activation that the front reaches a point d metres from the terminal (the far end is capped, so no flip lands in the quiet window).
        public static float Arrival(float d, uint seed) => Math.Min(d / FrontSpeed, FrontCap) + FrontJitter * H(seed, 0, 2);

        /// The screen (or figure) at (cx, cz) with the given seed, at the frame's time.
        public static Result Eval(Frame f, float cx, float cz, uint seed)
        {
            var r = new Result { Face = Face.Normal, Blend = 0f, Tear = 0f, Mosh = -1f };
            if (f.Held)   // Krew-held (kr0 2026-12-06): the normal faces, and now and then a screen glitches into its Krew face for a moment and back; none when reduced
            {
                if (f.Reduced) return r;
                float len = HeldMin + HeldSpan * H(seed, 0, 7), p = f.Now + len * H(seed, 0, 8);
                uint k = (uint)Math.Floor(p / len);
                float u = p - k * len - (len - SpliceTear) * 0.5f;   // one beat every len s, so no gap runs past 40 s
                if (u >= 0f && u < SpliceTear)
                {
                    r.Tear = 1f - u / SpliceTear;
                    if (u >= SpliceFlashFrom && u < SpliceFlashTo) { r.Face = Face.Krew; r.Blend = 1f; }
                }
                return r;
            }
            float now = f.Now, d = Dist(cx, cz, f.UpX, f.UpZ);
            if (f.Taken >= 0f)
            {
                float at = f.Taken + TakenSpread * H(seed, 0, 1);
                if (now >= at) { r.Face = Face.Krew; r.Blend = f.Reduced ? Sat((now - at) / FadeTime) : 1f; return r; }
            }
            if (f.Activated >= 0f)
            {
                float ar = f.Activated + Arrival(d, seed);
                if (now >= ar)
                {
                    float u = now - ar;
                    if (f.Reduced) { r.Face = Face.Krew; r.Blend = Sat(u / FadeTime); return r; }
                    if (u < MoshTime) { r.Tear = 1f; r.Mosh = u / MoshTime; return r; }
                    r.Face = Face.Krew; r.Blend = 1f;
                    float q = f.Activated + QuietTo;
                    if (now < q) return r;
                    float len = MinSlot + (MaxSlot - MinSlot) * H(seed, 0, 3), s0 = q + len * H(seed, 0, 4);
                    if (now < s0) return r;
                    uint k = (uint)Math.Floor((now - s0) / len);
                    float share = Math.Min(ShareCap, ShareBase + (1f - ShareBase) * f.Share);   // until taken (handled above) the Krew hold at least half
                    if (H(seed, k, 5) >= share)
                    {
                        float st = now - s0 - k * len;   // seconds into the slot: the State cuts in at once and never settles past RestoredMax
                        if (st < RestoredMax) { r.Face = Face.Restored; r.Blend = 0f; }
                        if (st < HoldTear) r.Tear = 1f - st / HoldTear;
                        else if (st >= RestoredMax && st < RestoredMax + HoldTear) r.Tear = 1f - (st - RestoredMax) / HoldTear;
                    }
                    return r;
                }
            }
            if (!f.Reduced)
            {
                float best = -1f;
                for (int i = 0; i < MaxRelays; i++)
                {
                    float ai = f.Relays[i * 4 + 2];
                    if (ai < 0f || ai > now || Dist(cx, cz, f.Relays[i * 4], f.Relays[i * 4 + 1]) > SpliceRadius) continue;
                    bool hushed = false;   // a splice within SpliceGap s after an earlier one in reach adds nothing: no strobing from two relays cut together
                    for (int j = 0; j < MaxRelays && !hushed; j++)
                    {
                        if (j == i) continue;
                        float aj = f.Relays[j * 4 + 2];
                        if (aj < 0f || aj > now || Dist(cx, cz, f.Relays[j * 4], f.Relays[j * 4 + 1]) > SpliceRadius) continue;
                        if ((aj < ai || (aj == ai && j < i)) && ai - aj < SpliceGap) hushed = true;
                    }
                    if (!hushed && ai > best) best = ai;
                }
                if (best >= 0f)
                {
                    float u = now - best - SpliceJitter * H(seed, 0, 6);
                    if (u >= 0f && u < SpliceTear)
                    {
                        r.Tear = 1f - u / SpliceTear;
                        if (u >= SpliceFlashFrom && u < SpliceFlashTo) { r.Face = Face.Krew; r.Blend = 1f; }
                    }
                }
            }
            return r;
        }

        /// The lamps' stutter (0..1: 1 lit, down to 0.15 at the front's first flicker) at (x, z): one LampTime s window as the front passes, none when reduced or before the activation.
        public static float Lamp(Frame f, float x, float z, uint seed = 0)
        {
            if (f.Reduced || f.Activated < 0f) return 1f;
            float u = f.Now - (f.Activated + Arrival(Dist(x, z, f.UpX, f.UpZ), seed));
            if (u < 0f || u >= LampTime) return 1f;
            int beat = (int)Math.Floor(u / LampBeat);
            return beat == 0 || beat == 2 ? 0.15f : 1f;   // two dark beats in the 0.6 s window, never more
        }

        /// The tear's pirate-frame blocks (the pink and grey patches between the rows): row 0..9 of a face is covered when this is true. Re-rolled BlockRate (3) times a second at most,
        /// so the luminance never flashes faster than kr0's 3 a second; the share shrinks with the tear. The shader's KrewBlock is the twin. The row shift itself may stay fast.
        public static bool BlockOn(uint seed, int row, float now, float tear)
        {
            uint kb = (uint)Math.Floor(now * BlockRate);
            return tear > 0f && H(seed, (uint)row + 53u * kb, 14u) >= 1f - BlockShare * tear;
        }

        /// The per-screen Krew mix (0 none .. 1 all Krew) the wet-street spill reads, and whether the State's SIGNAL RESTORED card is up.
        public static float KrewMix(in Result r) => r.Face == Face.Krew ? r.Blend : (r.Mosh >= 0f ? r.Mosh : 0f);

        /// Per-screen mixes (index = the screen's Look) the view fills each frame and HlNightPools' spill reads (UndercityLandmark.AdSpill). Static, preallocated.
        public const int MaxScreens = 256;   // the screens the takeover carries: the stacks and clusters of the Neon ads (slice 3b) go past 64; the GPU twin reads each screen's seed from its vertices, so no shader array has this size
        public static readonly float[] ScreenMix = new float[MaxScreens];
        public static readonly bool[] ScreenRestored = new bool[MaxScreens];
        public static void ClearMix() { Array.Clear(ScreenMix, 0, MaxScreens); Array.Clear(ScreenRestored, 0, MaxScreens); }
    }
}
