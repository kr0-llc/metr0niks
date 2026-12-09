using System;

namespace Hardlight.Sim
{
    // GDD-D284 (kr0 2026-12-09): the ledge vault, the guide's ledge forgiveness (research/2026-11-21-mech-map-camera-guide.md 3.5).
    // Deterministic, on the voxel grid like MoveBody: no Unity physics, so co-op peers vault on the same tick.
    public sealed partial class Raid
    {
        /// <summary>The highest the feet rise above the jet's start in one jet (burn at JetGravity for JetTime, then Gravity): about 15.4 m at the defaults,
        /// RelaySites.JetPeak on this raid's move tune (the Lab may change the jet). The stepped sim peaks 0.2 to 0.35 m lower; HardlightLedgeVaultTests pins that no tier opens.</summary>
        public float JetApex
        {
            get
            {
                float t = Move.JetTime, v = Move.JetVy - Move.JetGravity * t;
                return Move.JetVy * t - 0.5f * Move.JetGravity * t * t + (v > 0 ? v * v / (2f * Move.Gravity) : 0f);
            }
        }

        /// <summary>Tests only: per raid, never hashed: true turns the vault off, so a test can compare reach with and without it.</summary>
        internal bool NoLedgeVault;

        // Called after the mech's move. blocked: MoveBody's bits (1 x, 2 z). The pilot must push into the blocked side.
        void tryLedgeVault(Mech p, int blocked, float ix, float iz, float il, float dt)
        {
            if (p.LedgeCd > 0) p.LedgeCd = Math.Max(0, p.LedgeCd - dt);
            if (NoLedgeVault || blocked == 0 || il < 0.01f || !p.LedgeReady || p.LedgeCd > 0) return;
            if (p.Stats.NoDash || p.Over > 0 || p.ShoveT > 0 || p.Dead || p == TruckMech) return;
            if (p.Vy > 0.5f) return;   // still rising: the jet or the last hop carries it
            float sx = 0, sz = 0;      // one metre ahead on each blocked axis the pilot pushes into
            if ((blocked & 1) != 0 && Math.Abs(ix) >= HlTune.LedgePush * il) sx = Math.Sign(ix);
            if ((blocked & 2) != 0 && Math.Abs(iz) >= HlTune.LedgePush * il) sz = Math.Sign(iz);
            if (sx == 0 && sz == 0) return;
            float reach = p.Grounded ? HlTune.LedgeUp : HlTune.LedgeAir;
            float ax = p.X + sx, az = p.Z + sz, r = Move.MechRadius;
            float lip = FloorAt(ax, az, r, p.Y + reach - HlTune.StepUp);
            if (lip <= p.Y + HlTune.StepUp || lip > p.Y + reach) return;   // a step (MoveBody climbs it) or out of reach
            if (!p.Grounded && !p.JetReady && lip > p.JetFromY + JetApex) return;   // never past what this jet could reach
            // kr0 2026-12-09: a sill, a balcony or a 1 m parapet is no ledge: its top must run LedgeDepth in from the face at the lip's height
            // (the body's front cell is floor(X)+-1, the face cell floor(X)+-2, so LedgeDepth + 1 ahead is the ledge's last required cell).
            float deep = FloorAt(p.X + sx * (HlTune.LedgeDepth + 1), p.Z + sz * (HlTune.LedgeDepth + 1), 0, lip);
            if (deep < lip - 0.01f || deep > lip + HlTune.StepUp) return;
            if (Blocked(ax, az, lip, r, Move.MechHeight)) return;   // no room on top (a wall above the ledge, a low roof)
            if (Blocked(p.X, p.Z, lip + HlTune.LedgeLift, r, Move.MechHeight)) return;   // no headroom to rise where it stands
            float rise = lip + HlTune.LedgeLift - p.Y;
            p.Vy = (float)Math.Sqrt(2f * Move.Gravity * rise); p.JetT = 0;
            p.Grounded = false; p.LedgeReady = false; p.LedgeCd = HlTune.LedgeCd; p.LedgeUsed = true;
            Emit(HlEv.LedgeVault, p.Idx, sx != 0 ? (sx > 0 ? 1 : 2) : (sz > 0 ? 3 : 4), p.X, p.Y, p.Z, rise);
        }
    }
}
