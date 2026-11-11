using System;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Tests.QA
{
    // Added by the playtester (2026-11-11), for workstream D (GDD-D101). The plain ace hands its feet to the autopilot once the
    // extraction point lights, and the autopilot never dodges, so it dies there. This ace keeps dodging in the zone: it walks to the
    // point with the mover's dashes, holds E inside the ring while moving, and during the charge kites inside a leash of ~10 m round the point.
    // It also logs a timeline of the extraction phases for the report.
    public sealed class ZoneAcePolicy : IQaPolicy, IQaReport
    {
        readonly QaMover mv; readonly OptimizerPolicy opt; readonly int idx; readonly HlAutopilot way;
        int pingAt = -9999, lastPhase = -1; int tOpen = -1, tAct = -1, tCharge = -1, tChargeDone = -1, deathTick = -1;
        string lastState = ""; float lastCharge, lastDist; JObj pre;
        public ZoneAcePolicy(int idx, int seed)
        {
            this.idx = idx; mv = new QaMover(idx, seed) { PodHunt = true, Engage = 16f }; way = new HlAutopilot(idx);
            opt = new OptimizerPolicy(idx, true) { CastGate = (r, p) => r.Phase == ExtractPhase.Waves && SafeToBrace(r, p) };
        }
        static bool SafeToBrace(Raid r, Mech p)
        {
            foreach (var e in r.Enemies)
            {
                if (!e.Alive) continue; float dx = e.X - p.X, dz = e.Z - p.Z; float lim = e.Kind == EnemyKind.Tick ? 26f : 20f;
                if (dx * dx + dz * dz < lim * lim) return false; if (e.Kind == EnemyKind.Sniper && e.Wind > 0) return false;
            }
            foreach (var q in r.Orbs) { float dx = q.X - p.X, dz = q.Z - p.Z; if (dx * dx + dz * dz < 25f * 25f) return false; }
            return true;
        }
        public PilotInput Next(Raid r)
        {
            var p = r.Mechs[idx];
            float cx = r.ExtractX - p.X, cz = r.ExtractZ - p.Z, dc = (float)Math.Sqrt(cx * cx + cz * cz);
            int ph = (int)r.Phase;
            if (ph != lastPhase)
            {
                lastPhase = ph;
                if (r.Phase == ExtractPhase.Approach && tOpen < 0) { tOpen = r.Tick; pre = new JObj(); foreach (var kv in mv.DamageBy) pre.Put(kv.Key, kv.Value); }
                if (r.Phase == ExtractPhase.Boss && tAct < 0) tAct = r.Tick;
                if (r.Phase == ExtractPhase.Charge && tCharge < 0) tCharge = r.Tick;
                if (r.Phase == ExtractPhase.Choose && tChargeDone < 0) tChargeDone = r.Tick;
            }
            if (p.Dead) { if (deathTick < 0) deathTick = r.Tick; return default; }
            lastCharge = r.Charge; lastDist = dc;
            var oi = opt.Next(r);
            if (r.Choosing) return oi;
            if (oi.Has(PilotInput.Netsight)) return oi;
            var m = mv.Next(r);
            byte b = (byte)(oi.Buttons & ~(PilotInput.Dash | PilotInput.Jet)); b |= m.Buttons;
            var o = PilotInput.Make(m.Mx, m.Mz, oi.AimXf, oi.AimYf, oi.AimZf, b);
            bool zonePhase = r.Phase == ExtractPhase.Approach || r.Phase == ExtractPhase.Charge;
            if (zonePhase)
            {
                var w = way.Next(r);
                float mx = m.Mx, mz = m.Mz;
                if (dc > 10f || (r.Phase == ExtractPhase.Approach && dc > 8f)) { mx = w.MoveXf; mz = w.MoveZf; }   // outside or on the rim: walk in
                else if (dc > 5f)
                {
                    float k = (dc - 5f) / 5f * 2.2f, l = Math.Max(0.1f, dc);
                    mx += cx / l * k; mz += cz / l * k;
                    float n = (float)Math.Sqrt(mx * mx + mz * mz); if (n > 1f) { mx /= n; mz /= n; }
                }
                o = PilotInput.Make(mx, mz, oi.AimXf, oi.AimYf, oi.AimZf, b);
                o.Ext = w.Ext;
            }
            if (p.PingCd <= 0 && p.Bw.Value >= HlTune.PingCost + 15f && r.Tick - pingAt > 60 * 6)
            {
                int n = 0; bool sn = false; foreach (var e in r.Enemies) if (e.Alive && !e.Dropping && !e.Marked) { n++; if (e.Kind == EnemyKind.Sniper) sn = true; }
                if (sn || n >= 5) { o = o.WithSlot(HlTune.PingSlot, p.X, p.Y, p.Z); pingAt = r.Tick; }
            }
            if (r.Tick % 60 == 0)
            {
                int dr = 0, wk = 0, bu = 0, sni = 0, ti = 0, bo = 0;
                foreach (var e in r.Enemies) if (e.Alive) { switch (e.Kind) { case EnemyKind.Drone: dr++; break; case EnemyKind.Walker: wk++; break; case EnemyKind.Bulwark: bu++; break; case EnemyKind.Sniper: sni++; break; case EnemyKind.Tick: ti++; break; case EnemyKind.Boss: bo++; break; } }
                lastState = "drone" + dr + " walker" + wk + " bulwark" + bu + " sniper" + sni + " tick" + ti + " boss" + bo + " armor" + (int)p.Armor;
            }
            return o;
        }
        static float S(int t) => t < 0 ? -1f : t * FixedClock.Dt;
        public JObj Report() => mv.Report()
            .Put("preExtractArmourLostBy", pre ?? new JObj()).Put("timeline", new JObj().Put("pointLitSec", S(tOpen)).Put("activatedSec", S(tAct)).Put("chargeStartSec", S(tCharge)).Put("chargeDoneSec", S(tChargeDone))
                .Put("lastCharge", lastCharge).Put("lastDistToPointM", lastDist).Put("deathSec", S(deathTick)).Put("lastEnemies", lastState));
    }

    public sealed class ZoneAcePersona : QaPersona
    {
        public override string Name => "zace";
        public override string Plays => "The ace, but in the extraction zone (GDD-D101) it keeps dodging: dashes, kites inside a 10 m leash round the point while holding E and during the 60 s charge.";
        public override void Garage(Campaign c, int mech, int seed) { new OptimizerPersona().Garage(c, mech, seed); }
        public override IQaPolicy Pilot(int mech, int seed) => new ZoneAcePolicy(mech, seed);
    }
}
