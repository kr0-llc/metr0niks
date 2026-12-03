using System;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Tests.QA
{
    // A pilot strategy for one mech: reads the raid, answers one PilotInput per tick. Built on HlAutopilot, the way a
    // player would use the controls; no Sim changes. Deterministic (its own seeded System.Random).
    public interface IQaPolicy { PilotInput Next(Raid r); }

    // The plain autopilot (the Feel critic's pilot: the same inputs F9 sends, with event timing captured by the recorder).
    public sealed class AutopilotPolicy : IQaPolicy
    {
        readonly HlAutopilot ap;
        public AutopilotPolicy(int idx) { ap = new HlAutopilot(idx); }
        public PilotInput Next(Raid r) => ap.Next(r);
    }

    // Walks away from the keyboard at a tick: the mech stands idle (a co-op drop-out).
    public sealed class DropOutPolicy : IQaPolicy
    {
        readonly IQaPolicy inner; readonly int atTick; readonly int idx;
        public DropOutPolicy(IQaPolicy inner, int idx, int atTick) { this.inner = inner; this.idx = idx; this.atTick = atTick; }
        public PilotInput Next(Raid r)
        {
            if (r.Tick < atTick) return inner.Next(r);
            var p = r.Mechs[idx];
            return PilotInput.Make(0, 0, p.AimX, p.AimY, p.AimZ, r.Choosing ? (byte)0 : (byte)0);
        }
    }

    // A new player: stands still for 10 s, aims slowly, never dashes, mashes the heavy at random lengths, misses the
    // Extract prompt for a few seconds, taps Tab now and then without casting.
    public sealed class RookiePolicy : IQaPolicy
    {
        readonly HlAutopilot ap; readonly int idx; readonly Random rng;
        float sx, sy, sz; bool aimInit; float holdHeavy, fireBurst = 1.5f, fireRest, tabIn, tabHold, chooseWait = -1;
        public const int StandStillTicks = 600;
        public RookiePolicy(int idx, int seed) { this.idx = idx; ap = new HlAutopilot(idx); rng = new Random(seed * 31 + idx); tabIn = 15f + (float)rng.NextDouble() * 20f; }

        public PilotInput Next(Raid r)
        {
            var p = r.Mechs[idx]; float dt = FixedClock.Dt;
            if (p.Dead) return default;
            if (!aimInit) { sx = p.AimX; sy = p.AimY; sz = p.AimZ; aimInit = true; }
            if (r.Choosing)
            {
                if (chooseWait < 0) chooseWait = 1f + (float)rng.NextDouble() * 8f;      // reads the prompt late; the timer may extract for it
                chooseWait -= dt;
                return PilotInput.Make(0, 0, sx, sy, sz, chooseWait <= 0 ? PilotInput.Extract : (byte)0);
            }
            chooseWait = -1;
            if (r.Tick < StandStillTicks) return PilotInput.Make(0, 0, sx, sy, sz, 0);
            var i = ap.Next(r);
            // slow aim: the cursor trails the autopilot's aim point
            float k = Math.Min(1f, 2.5f * dt);
            sx += (i.AimXf - sx) * k; sy += (i.AimYf - sy) * k; sz += (i.AimZf - sz) * k;
            byte b = (byte)(i.Buttons & ~(PilotInput.Dash | PilotInput.Heavy | PilotInput.Fire));
            // fires in bursts, not steady
            if (i.Has(PilotInput.Fire))
            {
                if (fireRest > 0) fireRest -= dt;
                else { b |= PilotInput.Fire; if ((fireBurst -= dt) <= 0) { fireRest = 0.6f + (float)rng.NextDouble(); fireBurst = 1f + (float)rng.NextDouble() * 1.5f; } }
            }
            // the heavy: pressed when the ATB is full and an enemy is near, released at a random moment (so any grade)
            if (holdHeavy > 0) { b |= PilotInput.Heavy; holdHeavy -= dt; }
            else if (p.Ring < 0 && p.Over <= 0 && rng.NextDouble() < 0.02 && p.Atb >= RulesProfile.Default.AtbFill) holdHeavy = 0.3f + (float)rng.NextDouble() * 1.4f;
            // Tab taps with no power cast (braced for a moment)
            if (tabHold > 0) { tabHold -= dt; b |= PilotInput.Netsight; }
            else if ((tabIn -= dt) <= 0) { tabHold = 0.8f + (float)rng.NextDouble(); tabIn = 15f + (float)rng.NextDouble() * 25f; }
            var o = PilotInput.Make(i.MoveXf * 0.7f, i.MoveZf * 0.7f, sx, sy, sz, b);
            o.Ext = i.Ext;   // E at the extraction point (GDD-D101): the autopilot's hold
            return o;
        }
    }

    // The min-maxer: the autopilot plus a heavy on every near enemy when the ATB is full (Perfect-chasing, so combos and
    // Bandwidth), and Bandwidth spent where it pays: Blackout over a cluster, Structural mark on a pillar near the fight.
    // Casting needs the map open: Tab is held half a second, the power fires, then Tab is released.
    public sealed class OptimizerPolicy : IQaPolicy
    {
        readonly HlAutopilot ap; readonly int idx; readonly bool powers;
        public Func<Raid, Mech, bool> CastGate;   // playtester: the ace casts only when this says it is safe to brace
        public Func<Raid, Mech, bool> HeavyGate;  // flair: replaces NearEnemy (a per-heavy effective range, QaFlairBrain.HeavyGate); null: the old pile-reach test
        public bool Loose;                        // flair: the looser Netsight plan (Decoy and Supply at 60% armour, no Bandwidth cushion above the cost)
        int castStep = -1; Power castPower; int castSlot; float cx, cy, cz;
        public OptimizerPolicy(int idx, bool powers = true) { this.idx = idx; this.powers = powers; ap = new HlAutopilot(idx); }

        public PilotInput Next(Raid r)
        {
            var p = r.Mechs[idx];
            if (p.Dead) return default;
            if (r.Choosing) return ap.Next(r);
            var i = ap.Next(r);
            if (castStep >= 0)
            {
                // inside a cast: map open, then the press tick, then release
                var o = PilotInput.Make(0, 0, i.AimXf, i.AimYf, i.AimZf, 0).WithVision(true);   // GDD-D267: powers cast from Netsight vision
                if (castStep == 30) o = o.WithSlot(castSlot, cx, cy, cz);   // the hand slot that holds the power (QA pass 2026-11-03: Ping, Decoy and Supply are cast too)
                castStep = castStep >= 32 ? -1 : castStep + 1;
                return o;
            }
            byte b = i.Buttons;
            if (p.Ring < 0 && p.Over <= 0 && p.Retract <= 0 && p.Atb >= RulesProfile.Default.AtbFill && (HeavyGate != null ? HeavyGate(r, p) : NearEnemy(r, p))) b |= PilotInput.Heavy;
            var o2 = PilotInput.Make(i.MoveXf, i.MoveZf, i.AimXf, i.AimYf, i.AimZf, b); o2.Ext = i.Ext;
            if (powers && r.Tick % 30 == idx && (CastGate == null || CastGate(r, p)) && PlanCast(r, p)) { castStep = 0; }
            return o2;
        }

        bool NearEnemy(Raid r, Mech p)
        {
            float reach = p.Stats.Heavy == HeavyKind.Buster ? 50f : r.Move.PileReach + 3f;
            foreach (var e in r.Enemies)
            {
                if (!e.Alive || e.Dropping) continue;
                float dx = e.X - p.X, dz = e.Z - p.Z;
                if (dx * dx + dz * dz < (reach + e.R) * (reach + e.R)) return true;
            }
            return false;
        }

        int SlotOf(Mech p, Power w)
        {
            if (w == Power.Trace) return p.PingCd <= 0 ? HlTune.PingSlot : 0;   // R, not in the hand
            var h = p.Loadout.Hand; if (!Loadout.HandValid(h)) h = Loadout.DefaultHand();
            for (int k = 0; k < h.Length; k++) if (h[k] == (byte)w) return k + 1;
            return 0;
        }

        bool Pick(Mech p, Power w, float x, float y, float z) { int s = SlotOf(p, w); if (s == 0) return false; castPower = w; castSlot = s; cx = x; cy = y; cz = z; return true; }

        bool PlanCast(Raid r, Mech p)
        {
            float bw = p.Bw.Value;   // the pilot's own meter (GDD-D79)
            float sx = 0, sz = 0; int n = 0; bool sniper = false;
            foreach (var e in r.Enemies)
            {
                if (!e.Alive || e.Dropping) continue;
                if (e.Kind == EnemyKind.Sniper) sniper = true;
                float dx = e.X - p.X, dz = e.Z - p.Z;
                if (dx * dx + dz * dz < 28f * 28f) { sx += e.X; sz += e.Z; n++; }
            }
            // a cluster of three or more within 28 m: centre the circle on it
            if (bw >= HlTune.BlackoutCost && n >= 3 && Pick(p, Power.Blackout, sx / n, p.Y, sz / n)) return true;
            float arm = p.Armor / Math.Max(1f, p.MaxArmor);
            if (bw >= HlTune.PingCost + (Loose ? 10f : 20f) && (sniper || n >= 4) && Pick(p, Power.Trace, n > 0 ? sx / n : p.X, p.Y, n > 0 ? sz / n : p.Z)) return true;
            if (bw >= HlTune.DecoyCost + (Loose ? 0f : 20f) && arm < (Loose ? 0.6f : 0.5f) && n >= 2 && Pick(p, Power.Decoy, p.X + (sx / n - p.X) * 0.6f, p.Y, p.Z + (sz / n - p.Z) * 0.6f)) return true;
            if (bw >= HlTune.SupplyCost + (Loose ? 0f : 30f) && arm < 0.6f && Pick(p, Power.Supply, p.X, p.Y, p.Z)) return true;
            return false;
        }
    }
}
