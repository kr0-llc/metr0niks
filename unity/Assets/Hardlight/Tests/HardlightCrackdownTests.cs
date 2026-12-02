using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D137 Crackdown (RaidCrackdown): an always-on State pressure meter. Time and noise raise it, it never falls, its tiers send patrols
    // that are not the wave, pay half and survive the activation, and wave 4's clear doubles its clock. GDD-D158: the meter is the op's (tier 1
    // at 300, then one every 750, no top); a raid starts at RulesProfile.CrackStart silently, no patrol in its first 30 s; a budget buys at most
    // 3 patrol units, stronger from tier 5; from tier 5 every enemy but the boss lands tougher and waves field extra mobs.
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
            r.CrackdownNoise(HlTune.CrackFirst);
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
        public void AtTheTableTop_PatrolsStayUnderTheirCaps_AndBringElites()
        {
            var r = Quiet();
            r.CrackdownNoise(HlTune.CrackTierAt(HlTune.CrackTableTop));
            int most = 0, mostEl = 0;
            for (int s = 0; s < 120; s++)
            {
                Run(r, Hz);
                int n = 0, el = 0;
                foreach (var e in r.Enemies) if (e.Alive && e.Crack) { n++; if (e.Elite) el++; }
                most = System.Math.Max(most, n); mostEl = System.Math.Max(mostEl, el);
            }
            Assert.AreEqual(HlTune.CrackTableTop, r.CrackdownTier);
            Assert.LessOrEqual(most, HlTune.CrackCap[HlTune.CrackTableTop]); Assert.LessOrEqual(mostEl, HlTune.CrackElites[HlTune.CrackTableTop]);
            Assert.Greater(most, 1); Assert.Greater(mostEl, 0, "Elites came with the patrols");
        }

        [Test]
        public void TheActivation_LeavesPatrolsBe()
        {
            var r = Quiet();
            r.DevSpliceRelays(); r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            Run(r, 2);
            r.CrackdownNoise(HlTune.CrackFirst);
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

        // kr0 2026-12-02: an Uplink boss fight holds only the boss and its adds; the Crackdown lands nothing in it.
        [Test]
        public void TheBossFight_LandsNoPatrol_AtTheTopTier()
        {
            var r = BossStage.AtApproach(freeze: false);
            r.DevCrackdown(HlTune.CrackMax);
            BossStage.Activate(r);
            r.Events.Clear();
            Assume.That(r.BossFightUp, "the boss stage is up");
            int drops = 0, crack = 0;
            for (int t = 0; t < 40 * Hz && r.Phase == ExtractPhase.Boss; t++)
            {
                r.Step(BossStage.Frame(r)); drops += Count(r.Events, HlEv.CrackdownDrop); r.Events.Clear();
                foreach (var e in r.Enemies) if (e.Alive && e.Crack) crack++;
            }
            Assert.AreEqual(ExtractPhase.Boss, r.Phase, "the boss is still up");
            Assert.AreEqual(0, drops, "no CrackdownDrop in the boss fight");
            Assert.AreEqual(0, crack, "no patrol unit on the field");
            Assert.AreEqual(HlTune.CrackMax, r.CrackdownPts, "the meter keeps counting");
        }

        [Test]
        public void TheBossStageRoster_CarriesNoCrackdownExtraMobs()
        {
            var lo = BossStage.AtApproach(freeze: false); BossStage.Activate(lo);
            var hi = BossStage.AtApproach(freeze: false); hi.DevCrackdown(HlTune.CrackMax); BossStage.Activate(hi);
            Assert.AreEqual(lo.Queue.Count + lo.Held.Count, hi.Queue.Count + hi.Held.Count, "the same adds at tier 0 and at the top tier");
            Assert.IsTrue(hi.CrackdownScaleTier > 0, "the scale tier reads normally again once the stage is built");
        }

        [Test]
        public void BeforeTheBossFight_PatrolsStillLand_InAnUplinkRaid()
        {
            var r = BossStage.AtApproach(freeze: false);
            r.DevCrackdown(HlTune.CrackMax);
            Assert.IsFalse(r.BossFightUp);
            int drops = 0;
            for (int t = 0; t < 40 * Hz; t++) { r.Step(BossStage.Frame(r)); drops += Count(r.Events, HlEv.CrackdownDrop); r.Events.Clear(); }
            Assert.Greater(drops, 0, "the approach still gets patrols");
        }

        [Test]
        public void TwoRaids_WithTheSameNoise_HashTheSame()
        {
            var a = Quiet(); var b = Quiet();
            a.CrackdownNoise(HlTune.CrackTierAt(3)); b.CrackdownNoise(HlTune.CrackTierAt(3));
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
            inp[0] = inp[0].WithDev(DevOps.Set, DevOps.Crackdown, (short)HlTune.CrackTierAt(4));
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
            int n = HlTune.CrackTableTop;
            Assert.AreEqual(n + 1, HlTune.CrackEvery.Length); Assert.AreEqual(n + 1, HlTune.CrackCredits.Length);
            Assert.AreEqual(n + 1, HlTune.CrackCap.Length); Assert.AreEqual(n + 1, HlTune.CrackElites.Length);
            for (int t = 2; t <= n; t++)
            {
                Assert.LessOrEqual(HlTune.CrackEvery[t], HlTune.CrackEvery[t - 1], "patrols come more often");
                Assert.GreaterOrEqual(HlTune.CrackCap[t], HlTune.CrackCap[t - 1]);
                Assert.Greater(HlTune.CrackCredits[t], HlTune.CrackCredits[t - 1]);
                Assert.GreaterOrEqual(HlTune.CrackElites[t], HlTune.CrackElites[t - 1]);
            }
            Assert.LessOrEqual(HlTune.CrackCap[n], 8, "never more than 8 patrol units alive (GDD-D158 (3))");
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

        // ---- GDD-D158: the op meter's tiers, start, director, scale and extra wave mobs

        static Raid Started(int start)
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, RulesProfile.Default.With(q => q.CrackStart = start));
            r.Dev.God = true;
            r.Queue.Clear(); r.ClearEnemies(); r.Events.Clear();
            return r;
        }
        static readonly string[] Code = { "drone", "walker", "Elite", "", "", "Bulwark" };
        static string Group(int tier, int room = 3, int elitesAlive = 0)
        {
            var k = new byte[3]; int n = HlTune.CrackGroupPlan(tier, room, elitesAlive, k);
            var s = new List<string>(); for (int i = 0; i < n; i++) s.Add(Code[k[i]]); return string.Join(", ", s);
        }

        [Test]
        public void TheTiers_Are300_ThenEvery750_WithNoTop()
        {
            Assert.AreEqual(300, HlTune.CrackFirst); Assert.AreEqual(750, HlTune.CrackStep);
            Assert.AreEqual(0, HlTune.CrackTierOf(0)); Assert.AreEqual(0, HlTune.CrackTierOf(299)); Assert.AreEqual(1, HlTune.CrackTierOf(300));
            Assert.AreEqual(1, HlTune.CrackTierOf(1049)); Assert.AreEqual(2, HlTune.CrackTierOf(1050));
            Assert.AreEqual(40, HlTune.CrackTierOf(300 + 39 * 750)); Assert.AreEqual(39, HlTune.CrackTierOf(300 + 39 * 750 - 1));
            Assert.AreEqual(300 + 39 * 750, HlTune.CrackTierAt(40)); Assert.Greater(HlTune.CrackTierOf(HlTune.CrackMax), 1000000, "no top tier");
        }

        [Test]
        public void TheMeterGuard_IsTheSavesGuard()
        {
            Assert.AreEqual(CampaignSave.MaxCrack, HlTune.CrackMax);
        }

        [Test]
        public void CrackTierShare_IsTheWayToTheNextTier()
        {
            Assert.AreEqual(0f, HlTune.CrackTierShare(0), 1e-5f); Assert.AreEqual(0.5f, HlTune.CrackTierShare(150), 1e-5f);
            Assert.AreEqual(0f, HlTune.CrackTierShare(300), 1e-5f); Assert.AreEqual(0.5f, HlTune.CrackTierShare(675), 1e-5f);
            Assert.AreEqual(0f, HlTune.CrackTierShare(1050), 1e-5f, "a new tier starts its bar empty");
        }

        [Test]
        public void ThePatrolTable_IsTheArchitectsRows()
        {
            CollectionAssert.AreEqual(new[] { 0f, 40f, 30f, 24f, 18f, 12f, 10f, 10f, 10f, 10f, 10f, 10f, 10f }, HlTune.CrackEvery);
            CollectionAssert.AreEqual(new[] { 0, 1, 4, 6, 10, 12, 15, 18, 21, 24, 27, 30, 33 }, HlTune.CrackCredits);
            CollectionAssert.AreEqual(new[] { 0, 2, 3, 4, 5, 6, 6, 7, 7, 8, 8, 8, 8 }, HlTune.CrackCap);
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 3 }, HlTune.CrackElites);
            Assert.AreEqual(30f, HlTune.CrackFirstMin); Assert.AreEqual(3, HlTune.CrackMaxGroup);
            Assert.AreEqual(HlTune.CrackTableTop, HlTune.CrackRow(40), "past tier 12 the row repeats");
        }

        [Test]
        public void TheCredits_BuyTheTablesPatrols_StrongestFirst()
        {
            Assert.AreEqual("", Group(0));
            Assert.AreEqual("drone", Group(1));
            Assert.AreEqual("walker, drone", Group(2));
            Assert.AreEqual("walker, walker", Group(3));
            Assert.AreEqual("Elite, walker, drone", Group(4));
            Assert.AreEqual("Elite, walker, walker", Group(5));
            Assert.AreEqual("Elite, Bulwark, Bulwark", Group(6));
            Assert.AreEqual("Elite, Elite, Bulwark", Group(7)); Assert.AreEqual("Elite, Elite, Bulwark", Group(8)); Assert.AreEqual("Elite, Elite, Bulwark", Group(9));
            Assert.AreEqual("Elite, Elite, Elite", Group(10)); Assert.AreEqual("Elite, Elite, Elite", Group(12)); Assert.AreEqual("Elite, Elite, Elite", Group(40));
        }

        [Test]
        public void APatrol_IsNeverMoreThan3_NorPastTheRoom()
        {
            var k = new byte[3];
            for (int tier = 1; tier <= 40; tier++) Assert.LessOrEqual(HlTune.CrackGroupPlan(tier, 99, 0, k), 3, "tier " + tier);
            Assert.AreEqual("Elite", Group(5, room: 1), "room for one: the strongest it can buy");
            Assert.AreEqual("", Group(9, room: 0));
        }

        [Test]
        public void ElitesAlive_AreCappedByTier()
        {
            Assert.AreEqual("walker, walker, walker", Group(4, elitesAlive: 1), "tier 4 holds one patrol Elite: the next patrol brings none, and its 10 credits buy walkers strongest first (9)");
            Assert.AreEqual("Bulwark, Bulwark, Bulwark", Group(7, elitesAlive: 2), "tier 7 holds two: the credits buy Bulwarks");
            Assert.AreEqual("Elite, Bulwark, Bulwark", Group(10, elitesAlive: 2), "tier 10 holds three");
        }

        [Test]
        public void TheScale_StartsAtTier5()
        {
            Assert.AreEqual(0.7f, HlTune.CrackHpMul(0), 1e-6f); Assert.AreEqual(0.8f, HlTune.CrackHpMul(1), 1e-6f); Assert.AreEqual(0.9f, HlTune.CrackHpMul(2), 1e-6f);   // GDD-D179: lighter below tier 3
            Assert.AreEqual(1f, HlTune.CrackHpMul(3)); Assert.AreEqual(1f, HlTune.CrackDmgMul(2));
            Assert.AreEqual(1f, HlTune.CrackHpMul(4)); Assert.AreEqual(1f, HlTune.CrackDmgMul(4));
            Assert.AreEqual(1.08f, HlTune.CrackHpMul(5), 1e-5f); Assert.AreEqual(1.06f, HlTune.CrackDmgMul(5), 1e-5f);
            Assert.AreEqual(1.40f, HlTune.CrackHpMul(9), 1e-5f); Assert.AreEqual(1.30f, HlTune.CrackDmgMul(9), 1e-5f);
        }

        static Enemy WaveWalker(Raid r) { r.Spawn(1); Enemy w = null; foreach (var e in r.Enemies) if (e.Kind == EnemyKind.Walker && !e.Crack) w = e; return w; }

        [Test]
        public void AWaveUnit_LandsTougher_FromTier5_ByItsDropInTier()
        {
            var plain = WaveWalker(Started(0));
            foreach (int tier in new[] { 4, 5, 9 })
            {
                var w = WaveWalker(Started(HlTune.CrackTierAt(tier)));
                Assert.AreEqual(plain.MaxHp / HlTune.CrackHpMul(0) * HlTune.CrackHpMul(tier), w.MaxHp, 1e-3f, "tier " + tier);   // plain lands at tier 0: GDD-D179's 70%
                Assert.AreEqual(plain.DmgMul * HlTune.CrackDmgMul(tier), w.DmgMul, 1e-5f, "tier " + tier);
            }
        }

        [Test]
        public void AnyDropIn_ScalesToo_AGuardSiteOrAPatrolUnit_ButNeverTheBoss()   // sites, objectives and patrols all land through dropIn
        {
            var a = Started(0); var b = Started(HlTune.CrackTierAt(9));
            float x = a.ExtractX, z = a.ExtractZ;
            Assert.AreEqual(a.SpawnAt(EnemyKind.Bulwark, false, x, z).MaxHp / HlTune.CrackHpMul(0) * HlTune.CrackHpMul(9), b.SpawnAt(EnemyKind.Bulwark, false, x, z).MaxHp, 1e-2f);
            Assert.AreEqual(a.SpawnAt(EnemyKind.Boss, false, x, z).MaxHp, b.SpawnAt(EnemyKind.Boss, false, x, z).MaxHp, 1e-3f, "the boss is unscaled");
            Assert.AreEqual(a.SpawnAt(EnemyKind.Boss, false, x, z).DmgMul, b.SpawnAt(EnemyKind.Boss, false, x, z).DmgMul, 1e-6f);
            Run(b, 31 * Hz);
            Enemy p = null; foreach (var e in b.Enemies) if (e.Crack) p = e;
            Assert.IsNotNull(p, "a patrol landed"); Assert.AreEqual(HlTune.CrackDmgMul(9), p.DmgMul / (LevelScale.Dmg(RulesProfile.Default, 1) * HlTune.Alert1UplinkDamage * (p.Elite ? HlTune.EliteDmg : 1f)), 1e-4f);   // GDD-D226 (4): an alert-1 Uplink's enemies hit for x0.75
        }

        [Test]
        public void ExtraWaveMobs_AreNoneThen1_2_3()
        {
            Assert.AreEqual(0, HlTune.CrackWaveExtra(5)); Assert.AreEqual(1, HlTune.CrackWaveExtra(6)); Assert.AreEqual(1, HlTune.CrackWaveExtra(7));
            Assert.AreEqual(2, HlTune.CrackWaveExtra(8)); Assert.AreEqual(2, HlTune.CrackWaveExtra(9)); Assert.AreEqual(3, HlTune.CrackWaveExtra(10));
            Assert.AreEqual(3, HlTune.CrackWaveExtra(40), "never more than 3 a wave");
        }

        static int Of(List<byte> q, byte code) { int n = 0; foreach (var b in q) if (b == code) n++; return n; }

        [Test]
        public void AWave_FieldsItsExtras_DronesThenWalkersFromTier8()
        {
            var a = Started(0); a.DevJumpWave(2); var b = Started(HlTune.CrackTierAt(6)); b.DevJumpWave(2);
            Assert.AreEqual(a.Queue.Count + 1, b.Queue.Count); Assert.AreEqual(Of(a.Queue, 0) + 1, Of(b.Queue, 0), "a drone at tier 6");
            var c = Started(HlTune.CrackTierAt(10)); c.DevJumpWave(2);
            Assert.AreEqual(a.Queue.Count + 3, c.Queue.Count); Assert.AreEqual(Of(a.Queue, 1) + 3, Of(c.Queue, 1), "walkers from tier 8");
            var d = Started(HlTune.CrackTierAt(5)); d.DevJumpWave(2); Assert.AreEqual(a.Queue.Count, d.Queue.Count, "none at tier 5");
        }

        [Test]
        public void Wave4sExtras_JoinItsLastGroup()   // GDD-D155's groups stay as they were
        {
            var a = Started(0); a.DevJumpWave(4); var b = Started(HlTune.CrackTierAt(8)); b.DevJumpWave(4);
            CollectionAssert.AreEqual(a.Queue, b.Queue, "the first group is unchanged");
            Assert.AreEqual(a.Held.Count + 2, b.Held.Count);
            Assert.AreEqual(1, b.Held[b.Held.Count - 1]); Assert.AreEqual(1, b.Held[b.Held.Count - 2]);
            CollectionAssert.AreEqual(a.Held, b.Held.GetRange(0, a.Held.Count));
        }

        [Test]
        public void AStartOf1800_IsTier3_WithNoTierEvent()
        {
            var r = Started(1800);
            var ev = Run(r, 2);
            Assert.AreEqual(3, r.CrackdownTier); Assert.AreEqual(0, Count(ev, HlEv.CrackdownTier), "the start tier is silent: no siren, no comms");
            Assert.AreEqual(1800, r.CrackdownStart);
        }

        [Test]
        public void AStartOf1800_SendsItsFirstPatrolAt30s()
        {
            var r = Started(1800);
            var ev = Run(r, 30 * Hz - 2);
            Assert.AreEqual(0, Count(ev, HlEv.CrackdownDrop), "nothing lands inside 30 s");
            ev = Run(r, 4);
            Assert.Greater(Count(ev, HlEv.CrackdownDrop), 0, "the first patrol at 30 s");
        }

        [Test]
        public void AStartAtTier12_StillWaits30s_Not10()
        {
            var r = Started(HlTune.CrackTierAt(12));
            var ev = Run(r, 30 * Hz - 2);
            Assert.AreEqual(12, r.CrackdownTier); Assert.AreEqual(0, Count(ev, HlEv.CrackdownTier));
            Assert.AreEqual(0, Count(ev, HlEv.CrackdownDrop), "not at 10 s");
            ev = Run(r, 4);
            Assert.Greater(Count(ev, HlEv.CrackdownDrop), 0);
        }

        [Test]
        public void FromAStartOf1800_Reaching2550_SaysSoOnce()
        {
            var r = Started(1800); Run(r, 2);
            r.CrackdownNoise(750);
            var ev = Run(r, 2);
            Assert.AreEqual(1, Count(ev, HlEv.CrackdownTier)); Assert.AreEqual(4, r.CrackdownTier);
            Assert.AreEqual(0, Count(Run(r, Hz), HlEv.CrackdownTier), "once");
        }

        [Test]
        public void AtATier12Start_AnUplinkRaid_RunsTheTiersPatrolCap_NotTwo_BeforeTheThirdSplice()   // GDD-D155's cap of 2 is Liberation's now; GDD-D209 (3): the Uplink's full table from the drop
        {
            var r = Started(HlTune.CrackTierAt(12));
            int most = 0, came = 0;
            for (int s = 0; s < 90; s++)
            {
                var ev = Run(r, Hz); came += Count(ev, HlEv.CrackdownDrop);
                foreach (var e in r.Enemies) if (e.Stream != 0) { e.Alive = false; e.Hp = 0; }   // GDD-D229: the stream shares the hunter cap; this reads the patrols' own cap
                if (r.CrackdownLate) break;
                int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Crack) n++;
                most = System.Math.Max(most, n);
            }
            Assert.Greater(came, 0, "patrols came");
            Assert.Greater(most, HlTune.CrackWaveCap, "past the old cap of 2");
            Assert.LessOrEqual(most, HlTune.CrackCap[HlTune.CrackRow(12)], "the tier's own cap");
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
        public void TheStart_HashesWhenSet_AndTheDefaultHashesAsBefore()
        {
            ulong plain = new Raid(HlTune.Seed, 1, true, HlTune.Seed).StateHash();
            Assert.AreEqual(plain, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, RulesProfile.Default.With(q => q.CrackStart = 0)).StateHash());
            Assert.AreNotEqual(plain, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, RulesProfile.Default.With(q => q.CrackStart = 2000)).StateHash());
        }

        [Test]
        public void TwoRaids_AtTier9_WithTheSameSeed_HashTheSame()   // the director, the scale and the extras draw only in tick order
        {
            var a = Started(HlTune.CrackTierAt(9)); var b = Started(HlTune.CrackTierAt(9));
            a.DevJumpWave(2); b.DevJumpWave(2);
            Run(a, 60 * Hz); Run(b, 60 * Hz);
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }
    }
}
