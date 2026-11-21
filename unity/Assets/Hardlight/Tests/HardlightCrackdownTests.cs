using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D137 Crackdown (RaidCrackdown): an always-on State pressure meter. Time and noise raise it, it never falls, its tiers send patrols
    // that are not the wave, pay half and survive the activation, and wave 4's clear doubles its clock. GDD-D154: the meter is the campaign's
    // (8 tiers, one every 1,250 from 300); a raid starts at RulesProfile.CrackStart silently, no patrol in its first 30 s, and a retry hold
    // (RulesProfile.CrackHold) caps the patrols, never the meter.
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
            r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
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
            r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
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
        public void BelowTierOne_ARaidHashesAsWithCrackdownOff()
        {
            var a = Quiet(); Run(a, 20 * Hz);
            HlTune.CrackdownOn = false;
            try { var b = Quiet(); Run(b, 20 * Hz); Assert.AreEqual(0, b.CrackdownPts); Assert.AreEqual(b.StateHash(), a.StateHash()); }
            finally { HlTune.CrackdownOn = true; }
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

        // ---- GDD-D154: the campaign meter's tiers, start and hold

        static Raid Started(int start, int hold = -1)
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, RulesProfile.Default.With(q => { q.CrackStart = start; q.CrackHold = hold; }));
            r.Dev.God = true;
            r.Queue.Clear(); r.ClearEnemies(); r.Events.Clear();
            return r;
        }

        [Test]
        public void TheTiers_AreEight_From300_EveryOne1250()
        {
            CollectionAssert.AreEqual(new[] { 300, 1550, 2800, 4050, 5300, 6550, 7800, 9050 }, HlTune.CrackTiers);
            for (int i = 1; i < HlTune.CrackTiers.Length; i++) Assert.AreEqual(1250, HlTune.CrackTiers[i] - HlTune.CrackTiers[i - 1]);
        }

        [Test]
        public void ThePatrolRows_RepeatTier5_ForTiers6To8_AndOnlyTheGapShortens()
        {
            CollectionAssert.AreEqual(new[] { 0f, 40f, 30f, 24f, 18f, 12f, 10f, 8f, 6f }, HlTune.CrackEvery);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 2, 3, 3, 3, 3, 3 }, HlTune.CrackGroup);
            CollectionAssert.AreEqual(new[] { 0, 2, 3, 4, 5, 6, 6, 6, 6 }, HlTune.CrackCap);
            Assert.AreEqual(30f, HlTune.CrackFirstMin);
        }

        [Test]
        public void TheMeterCap_IsTheSavesCap()
        {
            Assert.AreEqual(CampaignSave.MaxCrackdown, HlTune.CrackMax);
        }

        [Test]
        public void CrackTierOf_CountsTheThresholdsReached()
        {
            Assert.AreEqual(0, HlTune.CrackTierOf(0)); Assert.AreEqual(0, HlTune.CrackTierOf(299)); Assert.AreEqual(1, HlTune.CrackTierOf(300));
            Assert.AreEqual(1, HlTune.CrackTierOf(1549)); Assert.AreEqual(2, HlTune.CrackTierOf(1550)); Assert.AreEqual(4, HlTune.CrackTierOf(5000));
            Assert.AreEqual(8, HlTune.CrackTierOf(9050)); Assert.AreEqual(8, HlTune.CrackTierOf(HlTune.CrackMax));
        }

        [Test]
        public void CrackTierShare_IsTheWayToTheNextTier()
        {
            Assert.AreEqual(0f, HlTune.CrackTierShare(0), 1e-5f); Assert.AreEqual(0.5f, HlTune.CrackTierShare(150), 1e-5f);
            Assert.AreEqual(0f, HlTune.CrackTierShare(300), 1e-5f); Assert.AreEqual(0.5f, HlTune.CrackTierShare(925), 1e-5f);
            Assert.AreEqual(1f, HlTune.CrackTierShare(9050), 1e-5f); Assert.AreEqual(1f, HlTune.CrackTierShare(HlTune.CrackMax), 1e-5f, "the top tier is full");
        }

        [Test]
        public void AStartOf2000_IsTier2_WithNoTierEvent()
        {
            var r = Started(2000);
            var ev = Run(r, 2);
            Assert.AreEqual(2, r.CrackdownTier); Assert.AreEqual(0, Count(ev, HlEv.CrackdownTier), "the start tier is silent: no siren, no comms");
            Assert.AreEqual(2000, r.CrackdownStart);
        }

        [Test]
        public void AStartOf2000_SendsItsFirstPatrolAt30s()
        {
            var r = Started(2000);
            var ev = Run(r, 30 * Hz - 2);
            Assert.AreEqual(0, Count(ev, HlEv.CrackdownDrop), "nothing lands inside 30 s");
            ev = Run(r, 4);
            Assert.Greater(Count(ev, HlEv.CrackdownDrop), 0, "the first patrol at 30 s");
        }

        [Test]
        public void AStartOf9100_IsTier8_AndStillWaits30s_Not6()
        {
            var r = Started(9100);
            var ev = Run(r, 30 * Hz - 2);
            Assert.AreEqual(8, r.CrackdownTier); Assert.AreEqual(0, Count(ev, HlEv.CrackdownTier));
            Assert.AreEqual(0, Count(ev, HlEv.CrackdownDrop), "not at 6 s");
            ev = Run(r, 4);
            Assert.Greater(Count(ev, HlEv.CrackdownDrop), 0);
        }

        [Test]
        public void FromAStartOf2000_Reaching2800_SaysSoOnce()
        {
            var r = Started(2000); Run(r, 2);
            r.CrackdownNoise(800);
            var ev = Run(r, 2);
            Assert.AreEqual(1, Count(ev, HlEv.CrackdownTier)); Assert.AreEqual(3, r.CrackdownTier);
            Assert.AreEqual(0, Count(Run(r, Hz), HlEv.CrackdownTier), "once");
        }

        [Test]
        public void AtATier8Start_TheUplinkCapHoldsTwoPatrolUnits_BeforeWave4Clears()   // GDD-D155
        {
            var r = Started(9100);
            int most = 0, came = 0;
            for (int s = 0; s < 90; s++)
            {
                var ev = Run(r, Hz); came += Count(ev, HlEv.CrackdownDrop);
                if (r.CrackdownLate) break;
                int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Crack) n++;
                most = System.Math.Max(most, n);
            }
            Assert.Greater(came, 0, "patrols came");
            Assert.LessOrEqual(most, HlTune.CrackWaveCap);
        }

        [Test]
        public void AHoldOf300_AtA5000Meter_SendsTier1Patrols_WhileTheMeterAndItsTierClimb()
        {
            var r = Started(5000, 300);
            Assert.AreEqual(1, HlTune.CrackTierOf(300));
            var all = new List<HlEvent>();
            all.AddRange(Run(r, 2));
            Assert.AreEqual(4, r.CrackdownTier, "the HUD tier is the meter's"); Assert.AreEqual(1, r.CrackdownPatrolTier, "the patrols are held");
            r.CrackdownNoise(400);
            all.AddRange(Run(r, 90 * Hz));
            Assert.AreEqual(5, r.CrackdownTier, "the meter climbs past the hold"); Assert.Greater(r.CrackdownPts, 5400);
            Assert.AreEqual(1, Count(all, HlEv.CrackdownTier), "and says so");
            Assert.AreEqual(1, r.CrackdownPatrolTier);
            int drops = 0;
            foreach (var e in all) if (e.Type == HlEv.CrackdownDrop) { drops++; Assert.AreEqual(1, e.B, "every patrol at tier 1"); }
            Assert.Greater(drops, 0);
            foreach (var e in r.Enemies) if (e.Crack) Assert.AreEqual(EnemyKind.Drone, e.Kind, "tier 1 leads with a drone, never a walker or an Elite");
        }

        [Test]
        public void AHoldBelowTier1_SendsNoPatrol()
        {
            var r = Started(5000, 100);
            Assert.AreEqual(0, Count(Run(r, 60 * Hz), HlEv.CrackdownDrop));
            Assert.AreEqual(4, r.CrackdownTier);
        }

        [Test]
        public void CrackdownGained_IsTheMeterLessTheStart_NeverBelowZero()
        {
            var r = Started(2000); r.Dev.Freeze = true;
            Run(r, 10 * Hz);
            Assert.AreEqual(10 * HlTune.CrackPerSecond, r.CrackdownGained);
            r.DevCrackdown(100); Assert.AreEqual(0, r.CrackdownGained, "a dev drop below the start gains nothing");
            Assert.AreEqual(0, Quiet().CrackdownStart);
        }

        [Test]
        public void TheStartAndHold_HashWhenSet_AndTheDefaultsHashAsBefore()
        {
            ulong plain = new Raid(HlTune.Seed, 1, true, HlTune.Seed).StateHash();
            Assert.AreEqual(plain, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, RulesProfile.Default.With(q => { q.CrackStart = 0; q.CrackHold = -1; })).StateHash());
            Assert.AreNotEqual(plain, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, RulesProfile.Default.With(q => q.CrackStart = 2000)).StateHash());
            Assert.AreNotEqual(plain, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, RulesProfile.Default.With(q => q.CrackHold = 300)).StateHash());
        }
    }
}
