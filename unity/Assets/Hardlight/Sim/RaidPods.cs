using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    public enum PodType : byte { Repair, Overclock }

    public sealed class Pod
    {
        public int Id; public PodType Type;
        public float X, Y, Z, Drop, T;                    // T: time to landing (the 3 s marker), then 0
        public bool Landed;
    }

    // Drop pods (sim.js randomPod / updatePods, M2 plan): one a wave plus a second at 40% (always from level 3), landing
    // 1.5 to 6 s into the wave after a 3 s marker, 25 to 55 m along the path from a mech in the wave's band (in sight when
    // it can be), only where a mech on foot can walk. 70% Field repair (40% of max armour), 30% Overclock (ATB x2 for 15 s).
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
            podAt.Clear();
            int n = 1 + (LevelNo >= HlTune.PodTwoFrom || Rng.Float() < HlTune.PodExtra ? 1 : 0);
            for (int k = 0; k < n; k++) podAt.Add(HlTune.PodWindowLo + Rng.Float() * (HlTune.PodWindowHi - HlTune.PodWindowLo));
            podAt.Sort();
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
                    if (!e.Alive || e.Dropping) continue;
                    if (e.Kind == EnemyKind.Drone && e.PodId != o.Id) continue;   // a drone only takes the pod it is going for
                    float reach = e.Kind == EnemyKind.Walker ? e.R : HlTune.PodTake;
                    float dy = e.Kind == EnemyKind.Drone ? e.Y - HlTune.DroneHover - o.Y : e.Y - o.Y;
                    if (Math.Abs(dy) > 6 || Dist2(e.X, e.Z, o.X, o.Z) > reach * reach) continue;
                    applyPodEnemy(o, e); Pods.RemoveAt(i); break;
                }
            }
        }

        void dropPod()
        {
            int n = podNode();
            if (n < 0) return;
            var o = new Pod { Id = ++podIds, Type = Rng.Float() < HlTune.PodRepairOdds ? PodType.Repair : PodType.Overclock, X = Nav.NX[n], Y = Nav.NY[n], Z = Nav.NZ[n], T = HlTune.PodMarker };
            Pods.Add(o); PodsDropped++;
            Emit(HlEv.PodMarker, o.Id, (int)o.Type, o.X, o.Y, o.Z, o.T);
        }

        readonly List<int> podCands = new List<int>();

        // 25 to 55 m along the flow from a mech, on a node the flow links to a mech on foot (so treads reach it), in the
        // wave's band if it can, in sight of a mech if it can.
        public int podNode()
        {
            for (int pass = 0; pass < 3; pass++)
            {
                podCands.Clear();
                for (int n = 0; n < Nav.Count; n++)
                {
                    if (!Nav.Alive[n]) continue;
                    float path = Nav.PathMetres(Flow, n);
                    if (path < HlTune.PodPathLo || path > HlTune.PodPathHi) continue;
                    if (pass < 2 && !InBand(BandOf(Wave), n)) continue;
                    if (pass == 0)
                    {
                        bool seen = false;
                        foreach (var q in Mechs) if (!q.Dead && Los(q.X, q.Y + HlTune.EyeHeight, q.Z, Nav.NX[n] + .5f, Nav.NY[n] + 1.5f, Nav.NZ[n] + .5f)) { seen = true; break; }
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
                float got = Math.Min(q.MaxArmor - q.Armor, q.MaxArmor * HlTune.PodHeal);
                q.Armor += got;
                Emit(HlEv.Repaired, q.Idx, 0, q.X, q.Y, q.Z, got);
            }
            else { q.Overclock = HlTune.OverclockTime; Emit(HlEv.Overclock, q.Idx, 0, q.X, q.Y, q.Z, HlTune.OverclockTime); }
            PodsTakenByMechs++; Stats.At(q.Idx, Wave).PodsTaken++;
            Emit(HlEv.PodTaken, o.Id, (int)o.Type, o.X, o.Y, o.Z, q.Idx);
        }

        // An enemy that takes a pod: a repair heals it 40%, an Overclock makes it fire twice as often for the rest of its life.
        void applyPodEnemy(Pod o, Enemy e)
        {
            if (o.Type == PodType.Repair) e.Hp = Math.Min(e.MaxHp, e.Hp + e.MaxHp * HlTune.PodHeal);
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
            foreach (var o in Pods) { h.U((ulong)o.Id); h.U((ulong)o.Type); h.F(o.X); h.F(o.Y); h.F(o.Z); h.F(o.T); h.B(o.Landed); }
        }

        // ---- the contract (M2 plan): progress, a toast at each step, and the pay on completion

        void updateContract()
        {
            if (Plan == null || ContractDone) return;
            int p = 0;
            switch (Plan.Contract)
            {
                case Contract.BringItDown: p = District.SpansFallen; break;
                case Contract.WreckingCrew: p = District.Broken; break;
                case Contract.FullCombo: foreach (var q in Mechs) p = Math.Max(p, q.Combo); if (p <= 1) p = 0; break;
            }
            int goal = LevelPlan.Goal(Plan.Contract);
            p = Math.Min(p, goal);
            if (p <= ContractProgress) return;
            ContractProgress = p;
            Emit(HlEv.ContractStep, p, goal);
            if (p < goal) return;
            ContractDone = true;
            int pay = (int)Math.Round(HlTune.ContractPay * LevelScale.Scrap(LevelNo));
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
