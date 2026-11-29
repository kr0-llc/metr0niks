using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    public sealed class Pod
    {
        public int Id; public PodType Type;
        public float X, Y, Z, Drop, T;                    // T: time to landing (the 3 s marker), then 0
        public bool Landed;
        public float TruckShare;                          // Convoy: a pod laid for the truck also repairs this share of its armour (hashed only when set)
    }

    // Drop pods (sim.js randomPod / updatePods, M2 plan): one a wave plus a second at 40% (always from level 3), landing
    // 1.5 to 6 s into the wave after a 3 s marker, 25 to 55 m along the path from a mech in the wave's band (in sight when
    // it can be), only where a mech on foot can walk. 70% Field repair (40% of max armour), 30% Overclock (GDD-D107: 15 s of attack speed x1.5, damage x1.25,
    // heat x1.5).
    // A mech takes one within 4.4 m and wins a tie; a drone below half health, or nearer to it than any mech, goes for it.
    // Also the contract and the collapse scrap.
    public sealed partial class Raid
    {
        public readonly List<Pod> Pods = new List<Pod>();
        readonly List<float> podAt = new List<float>();
        int podIds;
        public int PodsDropped, PodsTakenByMechs, PodsStolen;

        void planPods(int wave)
        {
            PodRules.PlanTimes(Rules, LevelNo, ref Rng, podAt);
        }

        public int PodsDue => podAt.Count;

        void updatePods(float dt)
        {
            // a pod due after the wave clears never drops (the queue is empty and nobody is alive, or the prompt is open)
            if (!Choosing && Breather <= 0 && !Done && Wave > 0)
                while (podAt.Count > 0 && WaveT >= podAt[0]) { podAt.RemoveAt(0); dropPod(); }
            if (Breather > 0 || Choosing || Done) podAt.Clear();
            for (int i = Pods.Count - 1; i >= 0; i--)
            {
                var o = Pods[i];
                if (!o.Landed)
                {
                    if ((o.T -= dt) > 0) continue;
                    o.Landed = true; o.T = 0;
                    Emit(HlEv.PodLanded, o.Id, (int)o.Type, o.X, o.Y, o.Z);
                }
                // mechs first: a mech wins a tie
                Mech taker = null; float best = HlTune.PodTake * HlTune.PodTake;
                foreach (var q in Mechs)
                {
                    if (q.Dead || Math.Abs(q.Y - o.Y) > 6) continue;
                    float d = Dist2(q.X, q.Z, o.X, o.Z);
                    if (d <= best) { best = d; taker = q; }
                }
                if (taker != null) { applyPod(o, taker); Pods.RemoveAt(i); continue; }
                foreach (var e in Enemies)
                {
                    if (!e.Alive || e.Dropping || e.Off > 0) continue;   // a shut-off enemy takes no pod
                    if (e.Kind == EnemyKind.Drone && e.PodId != o.Id) continue;   // a drone only takes the pod it is going for
                    if (e.Kind == EnemyKind.Sniper || e.Kind == EnemyKind.Tick || e.Fixed) continue;   // a sniper holds its roof, a tick has no hands; GDD-D133: the Warden never takes pods
                    float reach = e.Armored ? e.R : HlTune.PodTake;
                    float dy = e.Kind == EnemyKind.Drone ? e.Y - HlTune.DroneHover - o.Y : e.Y - o.Y;
                    if (Math.Abs(dy) > 6 || Dist2(e.X, e.Z, o.X, o.Z) > reach * reach) continue;
                    applyPodEnemy(o, e); Pods.RemoveAt(i); break;
                }
            }
        }

        internal void dropPod()
        {
            int n = podNode();
            if (n < 0) return;
            var o = new Pod { Id = ++podIds, Type = PodRules.RollType(Rules, ref Rng), X = Nav.NX[n], Y = Nav.NY[n], Z = Nav.NZ[n], T = HlTune.PodMarker };
            Pods.Add(o); PodsDropped++;
            Emit(HlEv.PodMarker, o.Id, (int)o.Type, o.X, o.Y, o.Z, o.T);
        }

        readonly List<int> podCands = new List<int>();

        // 25 to 55 m along the flow from a mech, on a node the flow links to a mech on foot (so treads reach it), in the
        // wave's band if it can, in sight of a mech if it can.
        public int podNode()
        {
            if (Spec.Kind == RaidKind.Liberation) { int ln = libPodNode(); if (ln >= 0) return ln; }   // GDD-D208: a Liberation's pods land 15 to 40 m from the zone's centre
            for (int pass = 0; pass < 3; pass++)
            {
                podCands.Clear();
                for (int n = 0; n < Nav.Count; n++)
                {
                    if (!Nav.Alive[n] || !nodeClearOfMechs(n)) continue;
                    float path = Nav.PathMetres(Flow, n);
                    if (path < HlTune.PodPathLo || path > HlTune.PodPathHi) continue;
                    if (pass < 2 && !InBand(BandOf(Wave), n)) continue;
                    if (pass == 0)
                    {
                        bool seen = false;
                        foreach (var q in Mechs) if (!q.Dead && Los(q.X, q.Y + Move.EyeHeight, q.Z, Nav.NX[n] + .5f, Nav.NY[n] + 1.5f, Nav.NZ[n] + .5f)) { seen = true; break; }
                        if (!seen) continue;
                    }
                    podCands.Add(n);
                    if (pass == 0 && podCands.Count >= 64) break;
                }
                if (podCands.Count > 0) return podCands[Rng.Range(0, podCands.Count)];
            }
            return -1;
        }

        void applyPod(Pod o, Mech q)
        {
            if (o.Type == PodType.Repair)
            {
                float got = Math.Min(q.MaxArmor - q.Armor, q.MaxArmor * Rules.PodHeal);
                q.Armor += got;
                Emit(HlEv.Repaired, q.Idx, 0, q.X, q.Y, q.Z, got);
            }
            else
            {
                if (q.Over > 0) { q.Over = 0; Emit(HlEv.Cooled, q.Idx); }   // GDD-D189: taking an Overclock ends a lockout at once
                q.Overclock = Rules.OverclockTime; Emit(HlEv.Overclock, q.Idx, 0, q.X, q.Y, q.Z, Rules.OverclockTime);
            }
            if (o.TruckShare > 0 && Truck != null) repairTruck(o.TruckShare);
            PodsTakenByMechs++; Stats.At(q.Idx, Wave).PodsTaken++;
            Emit(HlEv.PodTaken, o.Id, (int)o.Type, o.X, o.Y, o.Z, q.Idx);
        }

        // An enemy that takes a pod: a repair heals it 40%, an Overclock makes a drone fire EnemyOverclockMul as often for the rest of its
        // life (a walker gains nothing).
        void applyPodEnemy(Pod o, Enemy e)
        {
            if (o.Type == PodType.Repair) e.Hp = Math.Min(e.MaxHp, e.Hp + e.MaxHp * HlTune.EnemyPodHeal);
            else e.Overclocked = true;
            e.PodId = -1; PodsStolen++;
            var near = nearestPlayer(o.X, o.Z); if (near != null) Stats.At(near.Idx, Wave).PodsStolen++;
            Emit(HlEv.PodTaken, o.Id, (int)o.Type, o.X, o.Y, o.Z, -1 - e.Id);
        }

        void clearPods()
        {
            foreach (var o in Pods) Emit(HlEv.PodGone, o.Id);
            if (Pods.Count > 0) Emit(HlEv.PodsCleared, Pods.Count);
            Pods.Clear(); podAt.Clear();
        }

        // A drone's pod: below half health, or when a landed pod is nearer to it than to any mech.
        internal Pod podFor(Enemy e)
        {
            if (e.Kind != EnemyKind.Drone) return null;
            Pod best = null; float bd = float.MaxValue;
            foreach (var o in Pods)
            {
                if (!o.Landed) continue;
                float d = Dist2(e.X, e.Z, o.X, o.Z);
                bool want = e.Hp < e.MaxHp * HlTune.PodSeekHp;
                if (!want && d < HlTune.PodGrabNear * HlTune.PodGrabNear) { var q = nearestPlayer(o.X, o.Z); want = q == null || d < Dist2(q.X, q.Z, o.X, o.Z); }
                if (want && d < bd) { bd = d; best = o; }
            }
            return best;
        }

        void HashPods(ref StateHasher h)
        {
            h.U((ulong)podIds); h.U((ulong)podAt.Count); foreach (var a in podAt) h.F(a);
            foreach (var o in Pods) { h.U((ulong)o.Id); h.U((ulong)o.Type); h.F(o.X); h.F(o.Y); h.F(o.Z); h.F(o.T); h.B(o.Landed); if (o.TruckShare > 0) h.F(o.TruckShare); }
        }

        // ---- the contract (sim.js contractTick / contractDone; garage rework 3a): progress counts only work credited to a mech,
        // a toast at each step, and the pay on completion

        int sumStat(Func<WaveStats, int> f) { int n = 0; foreach (var l in Stats.Players) foreach (var w in l) n += f(w); return n; }
        int maxStat(Func<WaveStats, int> f) { int n = 0; foreach (var l in Stats.Players) foreach (var w in l) n = Math.Max(n, f(w)); return n; }

        public int ContractProgressNow()
        {
            if (Plan == null) return 0;
            switch (Plan.Contract)
            {
                case Contract.BringItDown: return sumStat(w => w.Spans);       // spans whose fall a mech is credited with, not District.SpansFallen
                case Contract.WreckingCrew: return sumStat(w => w.Blocks);     // blocks of chunks a mech broke
                case Contract.FullCombo: { int c = maxStat(w => w.BestCombo); return c <= 1 ? 0 : c; }
                default: return 0;
            }
        }

        void contractTick()
        {
            if (Plan == null || ContractDone) return;
            int goal = LevelPlan.Goal(Rules, Plan.Contract); ContractGoal = goal;
            int p = Math.Min(ContractProgressNow(), goal);
            if (p <= ContractProgress) return;
            ContractProgress = p;
            Emit(HlEv.ContractStep, p, goal);
            if (p >= goal) contractDone();
        }

        void contractDone()
        {
            ContractDone = true;
            int pay = LevelPlan.Pay(Rules, LevelNo);
            foreach (var q in Mechs) if (!q.Dead) { q.Scrap += pay; Stats.At(q.Idx, Wave).ScrapContract += pay; }
            Emit(HlEv.ContractDone, pay);
        }

        // ---- collapse scrap (EX-4): a big landed piece scatters 2 to 4 cubes (x2 when Reinforced)
        void collapseScrap(Landing l)
        {
            if (l.Voxels < HlTune.CollapseScrapVoxels) return;
            int n = HlTune.CollapseScrapMin + Rng.Range(0, HlTune.CollapseScrapMax - HlTune.CollapseScrapMin + 1);
            if (Has(Condition.Reinforced)) n = (int)Math.Round(n * HlTune.ReinforcedCollapseScrap);
            float cx = (l.MinX + l.MaxX + 1) * 0.5f, cz = (l.MinZ + l.MaxZ + 1) * 0.5f;
            for (int k = 0; k < n; k++)
                Scraps.Add(new ScrapCube { X = cx, Y = l.TopY + 1, Z = cz, Vx = (Rng.Float() - .5f) * 12, Vz = (Rng.Float() - .5f) * 12, Vy = 8 + Rng.Float() * 4, Worth = 1, Source = RaidStats.SrcCollapse });
            Emit(HlEv.ScrapDropped, n, 1, cx, l.TopY + 1, cz);
        }
    }
}
