using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // The pure numbers behind the collapse warning (kr0 2026-11-07: "we need some juice for when something is going to
    // collapse the area under it"). A creaking chunk falls when its sim Timer runs out (HlTune.CreakTime 0.9 s, a span
    // at least HlTune.SpanCreakTime 1.2 s). The views read the Timer live and escalate across it: a rumble that grows
    // with how close the mech is and how little time is left, cracks spreading over the piece, dust and chips sifting
    // from its underside, a groan and a snap, and a pulsing outline when the mech is on it (or under it). Read-only.
    public static class CreakFeel
    {
        public const int MaxShown = 6;                  // creaking chunks that draw cracks and dust at once, nearest first
        public const float NearRange = 30f;             // metres from the chunk's box where the rumble fades to nothing
        public const float RumbleOnStart = 0.26f, RumbleOnEnd = 0.52f;   // held camera trauma on (or under) the piece: shake is trauma squared, so 0.07 to 0.27 of ShakeBudget.MaxOffset
        public const float RumbleNear = 0.2f;           // the most a creak you are not on can hold (shake 0.04 of max)
        public const float PulseHzStart = 1.2f, PulseHzEnd = 3f;          // the outline's pulse; never above 3 Hz (no strobe)
        public const float GroanAt = 0.45f, SnapAt = 0.85f;              // the escalation beats, as a fraction of the creak
        public const float DustGapStart = 0.22f, DustGapEnd = 0.07f;     // seconds between dust sifts from one piece
        public static readonly Color WarnAmber = new Color(1f, 0.62f, 0.18f), WarnRed = new Color(1f, 0.2f, 0.16f);

        public enum Beat : byte { None, Groan, Snap }

        // The line shown once per creak when the local mech is on the piece or under it (game-feel GF-1: during the creak, not at the fall).
        public static string WarningLine(ChunkKind k, bool on) =>
            on ? (k == ChunkKind.Span ? "Span giving way: get off!" : "Floor giving way: get off!")
               : (k == ChunkKind.Span ? "Span coming down: dash clear!" : "Coming down: dash clear!");

        // The warning fill's opacity. Standing on the piece the fill is under the lens and spreads over the lower screen, so it
        // is capped low (GF-3: no red wash); the outline carries the warning. Under it, on the street, it may be stronger.
        public const float FillOnMax = 0.08f, FillUnderMax = 0.28f;
        public static float FillAlpha(float progress, float outlineAlpha, bool on) =>
            Mathf.Min(on ? FillOnMax : FillUnderMax, (0.1f + 0.18f * Mathf.Clamp01(progress)) * Mathf.Clamp01(outlineAlpha));

        // How many of a broken chunk's shards to throw, by distance from the local mech (GF-2): a third close by, so the
        // burst cannot bury the mech and the new outline at the creak start; all of them from 30 m on.
        public const float ShardsNear = 10f, ShardsFull = 30f, ShardsNearShare = 0.35f;
        public static int BrokenShards(int count, float metres) =>
            Mathf.Max(1, Mathf.RoundToInt(count * Mathf.Lerp(ShardsNearShare, 1f, Mathf.InverseLerp(ShardsNear, ShardsFull, metres))));

        // How long this kind of chunk creaks in all (the sim's rule, read only).
        public static float Total(ChunkKind k) => k == ChunkKind.Span ? Mathf.Max(HlTune.CreakTime, HlTune.SpanCreakTime) : HlTune.CreakTime;

        // 0 as the creak starts, 1 as it lets go.
        public static float Progress(Chunk c) => c == null || c.State != ChunkState.Creaking ? (c != null && c.State == ChunkState.Falling ? 1f : 0f) : Progress(c.Timer, c.Kind);
        public static float Progress(float timer, ChunkKind k) => Mathf.Clamp01(1f - timer / Total(k));

        // The chunk the point stands on: the cell just under the feet (as the sim's boss and roster read it).
        public static Chunk Underfoot(District d, float x, float y, float z) =>
            d == null ? null : d.ChunkAtCell(Mathf.FloorToInt(x), Mathf.FloorToInt(y - 0.5f), Mathf.FloorToInt(z));

        // The mech is on the chunk if the cell under its centre, or under any corner of its footprint, belongs to it.
        public static bool IsOn(District d, Mech m, int chunk, float footR)
        {
            if (d == null || m == null || m.Dead || !m.Grounded) return false;
            if (Is(Underfoot(d, m.X, m.Y, m.Z), chunk)) return true;
            float r = footR * 0.7f;
            return Is(Underfoot(d, m.X - r, m.Y, m.Z - r), chunk) || Is(Underfoot(d, m.X + r, m.Y, m.Z - r), chunk)
                || Is(Underfoot(d, m.X - r, m.Y, m.Z + r), chunk) || Is(Underfoot(d, m.X + r, m.Y, m.Z + r), chunk);
        }
        static bool Is(Chunk c, int id) => c != null && c.Id == id;

        // The mech is under the chunk: inside its footprint and below it, where the piece will land.
        public static bool IsUnder(Chunk c, Mech m)
        {
            if (c == null || m == null || m.Dead) return false;
            return m.X >= c.MinX && m.X <= c.MaxX + 1 && m.Z >= c.MinZ && m.Z <= c.MaxZ + 1 && m.Y <= c.MinY;
        }

        // Metres from a point to the chunk's box (0 inside it).
        public static float BoxDistance(Chunk c, Vector3 p)
        {
            float dx = Mathf.Max(c.MinX - p.x, 0f, p.x - (c.MaxX + 1));
            float dy = Mathf.Max(c.MinY - p.y, 0f, p.y - (c.MaxY + 1));
            float dz = Mathf.Max(c.MinZ - p.z, 0f, p.z - (c.MaxZ + 1));
            return Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        // 1 at the piece, 0 at NearRange and beyond.
        public static float Proximity(float metres) => metres <= 0f ? 1f : Mathf.Clamp01(1f - metres / NearRange);

        // The trauma the rumble holds the camera at. On (or under) the piece it builds from RumbleOnStart to RumbleOnEnd as
        // the timer runs out; near it, it is smaller and fades with distance. Never above RumbleOnEnd, however many creak.
        public static float Rumble(bool danger, float proximity, float progress)
        {
            progress = Mathf.Clamp01(progress);
            if (danger) return Mathf.Lerp(RumbleOnStart, RumbleOnEnd, progress);
            return RumbleNear * Mathf.Clamp01(proximity) * (0.5f + 0.5f * progress);
        }

        // The outline's pulse rate (Hz): quickens as the creak runs out; 0 (steady) with reduced effects.
        public static float PulseHz(float progress, bool reduced) => reduced ? 0f : Mathf.Lerp(PulseHzStart, PulseHzEnd, Mathf.Clamp01(progress));

        // The pulse phase, in cycles, advanced by one frame at rate hz (kept in 0..1). Accumulated, never time x rate, so a
        // rising rate cannot sweep the phase faster than the rate itself (that would flicker).
        public static float Advance(float phase, float hz, float dt) { phase += hz * dt; return phase - Mathf.Floor(phase); }

        // The outline's opacity at a phase (cycles): rises with the creak and, without reduced effects, pulses between 0.55 and 1 of it.
        public static float WarnAlpha(float phase, float progress, bool reduced)
        {
            float baseA = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(progress));
            if (reduced) return baseA;
            return baseA * (0.775f + 0.225f * Mathf.Cos(phase * Mathf.PI * 2f));
        }

        // Amber as the creak starts, red as it lets go.
        public static Color WarnColour(float progress) => Color.Lerp(WarnAmber, WarnRed, Mathf.Clamp01(progress));

        // How far the cracks have spread (0..1 of their full length): a quick first split, then the rest.
        public static float CrackReach(float progress) => Mathf.Clamp01(0.2f + 0.8f * Mathf.Sqrt(Mathf.Clamp01(progress)));

        // Seconds between two dust sifts from one piece: faster as it nears the drop.
        public static float DustGap(float progress) => Mathf.Lerp(DustGapStart, DustGapEnd, Mathf.Clamp01(progress));

        // The beat crossed between two frames' progress (the groan, then the snap), at most one per frame.
        public static Beat Crossed(float prev, float now)
        {
            if (prev < SnapAt && now >= SnapAt) return Beat.Snap;
            if (prev < GroanAt && now >= GroanAt) return Beat.Groan;
            return Beat.None;
        }

        // The ids of the nearest `max` creaking chunks, nearest first (the rest still rumble, but draw nothing).
        // Insertion sort in place (a handful of entries; no comparer or delegate allocated per frame).
        public static void Nearest(List<(int id, float metres)> all, int max, List<int> into)
        {
            into.Clear();
            for (int i = 1; i < all.Count; i++)
            {
                var v = all[i]; int j = i - 1;
                while (j >= 0 && all[j].metres > v.metres) { all[j + 1] = all[j]; j--; }
                all[j + 1] = v;
            }
            for (int i = 0; i < all.Count && into.Count < max; i++) into.Add(all[i].id);
        }
    }
}
