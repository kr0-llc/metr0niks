using System.Collections.Generic;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    /// <summary>
    /// GDD-D214 (S7 juice): the pure numbers behind a Liberation camera's break, so the EditMode tests read them. Views only (TDD-D16): the
    /// pop is read from HlEv.LibCamBroken and Raid.LibCameras and never writes back; the "hit-stop" on the last lens is HlFeel's client hold.
    /// Proportional: a camera is not a kill, so one pop is a small spark and glass puff with a hair of shake for the pilot who shot it; the
    /// last one ("they're blind") is a little louder, never a breach.
    /// </summary>
    public static class LibCamFeel
    {
        // ---- the pop (particles; halved with reduced effects, at least 1)
        public const int Sparks = 10, Glass = 8, Chips = 4, LastSparks = 6, MaxBurst = 30;
        // ---- the shake: the breaker always, a partner near it by distance; the last lens a little more. ShakeBudget caps and squares it.
        public const float OwnerTrauma = 0.06f, LastTrauma = 0.12f, NearTrauma = 0.04f, NearR = 12f, FarR = 60f;
        /// The last lens: a 40 ms client hold for the pilot who broke it (none with reduced effects: FeelSettings.HitStop).
        public const float LastHold = 0.04f;
        // ---- the voices (existing Sfx only: the RateGate table has one slot left): a glass tinkle, a low clunk; the last adds a power-down
        public const float GlassVol = 0.3f, GlassPitch = 2.3f, SnapVol = 0.35f, SnapPitch = 1.7f, ClunkVol = 0.45f, ClunkPitch = 0.55f, DeadVol = 0.5f, DeadPitch = 0.8f;
        // ---- the HUD marker's collapse (s): a squash to nothing at its last place; a short fade with reduced effects
        public const float Collapse = 0.22f, CollapseReduced = 0.08f;

        /// The Krew beat for a break with `standing` cameras left of `placed`: the last says they're blind, the first one down, any other the next.
        public static CommsBeat Beat(int standing, int placed)
            => standing <= 0 ? CommsBeat.LibCamsBlind : standing >= placed - 1 ? CommsBeat.LibCamFirst : CommsBeat.LibCamNext;

        /// A burst's count, halved with reduced effects (at least 1).
        public static int Count(int n, bool reduced) => reduced ? Mathf.Max(1, n / 2) : n;

        /// The particles one pop emits (sparks, glass, chips; the last adds LastSparks), always under MaxBurst.
        public static int Total(bool last, bool reduced) => Mathf.Min(MaxBurst, Count(Sparks, reduced) + Count(Glass, reduced) + Count(Chips, reduced) + (last ? Count(LastSparks, reduced) : 0));

        /// The trauma a pop adds for the local pilot: the breaker the owner's (the last lens more), anyone else by plan distance, none past FarR.
        public static float Trauma(bool mine, bool last, float dist)
        {
            if (mine) return last ? LastTrauma : OwnerTrauma;
            return NearTrauma * (1f - Mathf.Clamp01((dist - NearR) / (FarR - NearR)));
        }

        /// The client hold for a pop: only the breaker of the last lens.
        public static float Hold(bool mine, bool last) => mine && last ? LastHold : 0f;

        /// The marker's collapse time.
        public static float CollapseTime(bool reduced) => reduced ? CollapseReduced : Collapse;
        /// The marker's scale t seconds into its collapse: flattens to nothing (y first) and widens a hair; reduced effects keep the size and only fade.
        public static Vector2 CollapseScale(float t, bool reduced)
        {
            if (reduced) return Vector2.one;
            float u = Mathf.Clamp01(t / Collapse);
            return new Vector2(1f + 0.3f * Mathf.Sin(u * Mathf.PI) - u * 0.6f, 1f - u);
        }
        /// The marker's alpha t seconds into its collapse.
        public static float CollapseAlpha(float t, bool reduced) => 1f - Mathf.Clamp01(t / CollapseTime(reduced));

        // ---- GDD-D214 (2): the broken sector on the zone ring

        /// The sector of each broken Liberation camera (one entry per broken camera, in camera order), cleared first; none off a Liberation.
        /// Returns the count.
        public static int BrokenSectors(Raid r, List<int> into)
        {
            into.Clear();
            if (r == null || r.Spec == null || r.Spec.Kind != RaidKind.Liberation) return 0;
            var cs = r.LibCameras;
            for (int i = 0; i < cs.Count; i++) if (cs[i].Broken) into.Add(r.SectorOf(cs[i].X, cs[i].Z));
            return into.Count;
        }

        /// The broken arc's alpha t seconds after it first shows: a 0.35 s fade in, then steady (no pulse, ever); at once with reduced effects.
        public const float ArcFadeIn = 0.35f;
        public static float ArcAlpha(float t, bool reduced) => reduced ? 1f : Mathf.Clamp01(t / ArcFadeIn);
    }
}
