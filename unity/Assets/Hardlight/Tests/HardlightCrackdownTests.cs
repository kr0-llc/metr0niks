using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D137 Crackdown (RaidCrackdown): an always-on State pressure meter. Time and noise raise it, it never falls, its tiers send patrols
    // that are not the wave, pay half and survive the activation, and wave 4's clear doubles its clock.
    public class HardlightCrackdownTests
    {
        const int Hz = FixedClock.Hz;

        static Raid Quiet(int players = 1, int seed = HlTune.Seed)
        {
            var r = new Raid(seed, players, true, seed, null, null, 1);
            r.Dev.God = true;
            r.Queue.Clear(); r.ClearEnemies(); r.Events.Clear();
            return r;
        }

        static List<HlEvent> Run(Raid r, int ticks)
        {
            var ev = new List<HlEvent>();
            var inp = new PilotInput[r.Mechs.Count];
            for (int t = 0; t < ticks && r.State == RaidState.Playing; t++) { r.Step(inp); ev.AddRange(r.Events); r.Events.Clear(); }
            return ev;
        }

        static int Count(List<HlEvent> ev, HlEv type) { int n = 0; foreach (var e in ev) if (e.Type == type) n++; return n; }

        [Test]
        public void TheMeter_ClimbsOnePointASecond_AndNeverFalls()
        {
            var r = Quiet(); r.Dev.Freeze = true;
            int start = r.CrackdownPts;
            Run(r, 20 * Hz);
            Assert.AreEqual(start + 20 * HlTune.CrackPerSecond, r.CrackdownPts);
            Assert.AreEqual(0, r.CrackdownTier);
            r.CrackdownNoise(-50);
            Assert.AreEqual(start + 20 * HlTune.CrackPerSecond, r.CrackdownPts, "noise never lowers it");
        }

        [Test]
        public void AfterWaveFour_TheClockRunsAtTheLateRate()
        {
            var r = Quiet(); r.Dev.Freeze = true;
            r.DevSpliceRelays(); r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            Run(r, 2);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase);
            Assert.IsTrue(r.CrackdownLate);
            int before = r.CrackdownPts;
            Run(r, 10 * Hz);
            Assert.AreEqual(before + 10 * HlTune.CrackPerSecond * HlTune.CrackLateMul, r.CrackdownPts);
        }

        [Test]
        public void Noise_ByKindAndEvent()
        {
            var r = Quiet(); r.Dev.Freeze = true;
            r.Spawn(1);   // a walker, for the Elite lookup (not an Elite)
            int id = 0; foreach (var e in r.Enemies) id = e.Id;
            HlEvent Ev(HlEv t, int a = 0, int b = 0) => new HlEvent { Type = t, A = a, B = b };
            Assert.AreEqual(HlTune.CrackKillDrone, r.noiseOf(Ev(HlEv.EnemyKilled, 0, (int)EnemyKind.Drone)));
            Assert.AreEqual(HlTune.CrackKillDrone, r.noiseOf(Ev(HlEv.EnemyKilled, 0, (int)EnemyKind.Tick)));
            Assert.AreEqual(HlTune.CrackKillWalker, r.noiseOf(Ev(HlEv.EnemyKilled, id, (int)EnemyKind.Walker)));
            foreach (var e in r.Enemies) e.Elite = true;
            Assert.AreEqual(HlTune.CrackKillElite, r.noiseOf(Ev(HlEv.EnemyKilled, id, (int)EnemyKind.Walker)));
            Assert.AreEqual(HlTune.CrackKillHeavy, r.noiseOf(Ev(HlEv.EnemyKilled, 0, (int)EnemyKind.Bulwark)));
            Assert.AreEqual(0, r.noiseOf(Ev(HlEv.EnemyKilled, 0, (int)EnemyKind.Boss)), "the boss fight is its own pressure");
            Assert.AreEqual(HlTune.CrackChunk, r.noiseOf(Ev(HlEv.ChunkBroken)));
            Assert.AreEqual(HlTune.CrackSpan, r.noiseOf(Ev(HlEv.ChunkFall, 0, (int)ChunkKind.Span)));
            Assert.AreEqual(0, r.noiseOf(Ev(HlEv.ChunkFall, 0, (int)ChunkKind.Block)));
            Assert.AreEqual(HlTune.CrackAlert, r.noiseOf(Ev(HlEv.SiteAlert)));
            Assert.AreEqual(HlTune.CrackBoard, r.noiseOf(Ev(HlEv.PropagandaDown)));
        }

        [Test]
        public void ATier_SaysSo_AndSendsAPatrolThatIsNotTheWave()
        {
            var r = Quiet();
            r.CrackdownNoise(HlTune.CrackTiers[0]);
            var ev = Run(r, 1);
            Assert.AreEqual(1, r.CrackdownTier);
            Assert.AreEqual(1, Count(ev, HlEv.CrackdownTier));
            ev = Run(r, (int)(HlTune.CrackEvery[1] * Hz) + 2);
            Assert.AreEqual(1, Count(ev, HlEv.CrackdownDrop), "one patrol of one at tier 1");
            Enemy p = null; foreach (var e in r.Enemies) if (e.Crack) p = e;
            Assert.IsNotNull(p);
            Assert.IsTrue(p.Trickle, "not the wave, never marked, half scrap");
            Assert.AreEqual(EnemyKind.Drone, p.Kind);
        }

        [Test]
        public void AtTheTopTier_PatrolsStayUnderTheirCap_AndBringAnElite()
        {
            var r = Quiet();
            r.CrackdownNoise(HlTune.CrackMax);
            int most = 0; bool elite = false, walker = false;
            for (int s = 0; s < 120; s++)
            {
                Run(r, Hz);
                int n = 0, el = 0;
                foreach (var e in r.Enemies) if (e.Alive && e.Crack) { n++; if (e.Elite) { elite = true; el++; } else if (e.Kind == EnemyKind.Walker) walker = true; }
                Assert.LessOrEqual(el, 1, "one patrol Elite at a time");
                if (n > most) most = n;
            }
            Assert.AreEqual(HlTune.CrackTiers.Length, r.CrackdownTier);
            Assert.LessOrEqual(most, HlTune.CrackCap[HlTune.CrackTiers.Length]);
            Assert.Greater(most, 1);
            Assert.IsTrue(elite, "an Elite came with a patrol");
            Assert.IsTrue(walker || elite, "walkers lead patrols from tier 2");
        }

        [Test]
        public void TheActivation_LeavesPatrolsBe()
        {
            var r = Quiet();
            r.DevSpliceRelays(); r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            Run(r, 2);
            r.CrackdownNoise(HlTune.CrackTiers[0]);
            Run(r, (int)(HlTune.CrackEvery[1] * Hz) + 2);
            int patrol = 0; foreach (var e in r.Enemies) if (e.Alive && e.Crack) patrol = e.Id;
            Assert.AreNotEqual(0, patrol, "a patrol landed");
            foreach (var e in r.Enemies) if (e.Id == patrol) { e.X = r.ExtractX + 80; e.Z = r.ExtractZ; }   // in the leash of the mechs at the terminal
            foreach (var q in r.Mechs) r.DevTeleport(q, r.ExtractX, r.ExtractZ);
            var use = new PilotInput[r.Mechs.Count];
            for (int t = 0; t < 4 * Hz && r.Phase == ExtractPhase.Approach; t++)
            {
                for (int i = 0; i < use.Length; i++) use[i] = PilotInput.Make(0, 0, r.ExtractX + 40, r.ExtractY + HlTune.EyeHeight, r.ExtractZ, 0).WithUse(true);
                r.Step(use); r.Events.Clear();
            }
            Assert.AreEqual(ExtractPhase.Boss, r.Phase);
            bool still = false; foreach (var e in r.Enemies) if (e.Id == patrol && e.Alive) still = true;
            Assert.IsTrue(still, "the recall takes the approach trickle only: the patrol is still on the field");
        }

        [Test]
        public void TwoRaids_WithTheSameNoise_HashTheSame()
        {
            var a = Quiet(); var b = Quiet();
            a.CrackdownNoise(HlTune.CrackTiers[2]); b.CrackdownNoise(HlTune.CrackTiers[2]);
            Run(a, 60 * Hz); Run(b, 60 * Hz);
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }

        [Test]
        public void BelowTierOne_NoPatrolLands()
        {   // GDD-D179: below tier 1 a raid no longer hashes as with Crackdown off (its mobs land at 70% health), but nothing of Crackdown's own lands
            var a = Quiet(); Run(a, 20 * Hz);
            Assert.AreEqual(0, a.CrackdownTier);
            foreach (var e in a.Enemies) Assert.IsFalse(e.Crack, "no patrol below tier 1");
        }

        [Test]
        public void TheDevOp_SetsTheMeter_OnEveryMachine()
        {
            var r = Quiet();
            var inp = new PilotInput[1];
            inp[0] = inp[0].WithDev(DevOps.Set, DevOps.Crackdown, (short)HlTune.CrackTiers[3]);
            r.Step(inp);
            bool said = false; foreach (var e in r.Events) if (e.Type == HlEv.CrackdownTier && e.A == 4) said = true;
            Assert.IsTrue(said);
            Assert.AreEqual(4, r.CrackdownTier);
            r.DevCrackdown(0);
            Assert.AreEqual(0, r.CrackdownTier); Assert.AreEqual(0, r.CrackdownPts);
        }

        [Test]
        public void TheTunables_RiseByTier()
        {
            int n = HlTune.CrackTiers.Length;
            Assert.AreEqual(n + 1, HlTune.CrackEvery.Length); Assert.AreEqual(n + 1, HlTune.CrackGroup.Length); Assert.AreEqual(n + 1, HlTune.CrackCap.Length);
            for (int i = 1; i < n; i++) Assert.Greater(HlTune.CrackTiers[i], HlTune.CrackTiers[i - 1]);
            for (int t = 2; t <= n; t++)
            {
                Assert.LessOrEqual(HlTune.CrackEvery[t], HlTune.CrackEvery[t - 1], "patrols come more often");
                Assert.GreaterOrEqual(HlTune.CrackCap[t], HlTune.CrackCap[t - 1]);
                Assert.GreaterOrEqual(HlTune.CrackGroup[t], HlTune.CrackGroup[t - 1]);
            }
            Assert.LessOrEqual(HlTune.CrackCap[n], HlTune.Wave5Cap, "never more patrol units than wave 5's cap");
            Assert.GreaterOrEqual(HlTune.CrackMax, HlTune.CrackTiers[n - 1]);
        }

        [Test]
        public void ATornMegacorpAd_IsAsLoudAsAStateBoard()   // collection round 2 (kr0 2026-11-20): ads are propaganda; Crackdown +2 comes from HlEv.PropagandaDown
        {
            var r = Quiet();
            r.SetPropaganda(new[] { new PropTarget { Lx = 0, Ly = 0, Lz = -10, Hx = 10, Hy = 20, Hz = 10, Cut = (byte)Collection.StateCuts, By = -1 } });
            r.propRay(0, -1000f, 1f, 0f, 1f, 0f, 0f, 3000f);
            var down = r.Events.Find(e => e.Type == HlEv.PropagandaDown);
            Assert.AreEqual(HlEv.PropagandaDown, down.Type, "the ad came down");
            Assert.AreEqual(HlTune.CrackBoard, r.noiseOf(down));
        }
    }
}
