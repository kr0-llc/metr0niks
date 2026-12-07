using System;
using System.Linq;
using Hardlight.Gen;
using Hardlight.Netplay;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D187 (Proposed, ship-first, 2026-11-23): the Warden is the Foundry Uplink's boss. The op-2 Uplink spec carries Boss Warden and the
    // default tune; Raid swaps in a one-row boss table (wave 5, the Warden; no wave-3 Juggernaut); wave 5's minor cap is 4 round it; its card
    // fills by play there. One rule per test. Scripted PilotInput only (BossStage), no autopilot.
    public sealed class HardlightFoundryWardenTests
    {
        // GDD-D265: these tests pin the charge and the Extract prompt; the quiet Uplink ending has its own class (HardlightUplinkEndTests).
        [SetUp] public void OldUplinkEnd() => Raid.QuietUplinkEnd = false;
        [TearDown] public void QuietUplinkEndBack() => Raid.QuietUplinkEnd = true;

        const int Hz = BossStage.Hz;

        static OpStamp Op2Uplink() { var d = Ops.Get(2); return new OpStamp { OpId = 2, Step = d.Route.Length - 1, Kind = StepKind.Uplink, Alert = d.Alert }; }
        static RaidSpec Spec() => OpFlow.SpecFor(Op2Uplink());
        static Raid Make(int seed = 4242, int players = 1) => new Raid(Spec(), seed, players, true, HlTune.Seed);
        static void Kill(Raid r, Enemy e, int by) { r.hitEnemy(e, 1e9f, by, HitKind.Collapse, Grade.None, ignoreArmor: true); Assert.IsFalse(e.Alive, "killed"); }

        /// <summary>The Foundry Uplink at alert 2, wave 4 clear and the point lit (god on unless asked). The game's district seed (HlRunner: HlTune.Seed).</summary>
        internal static Raid AtApproach(int seed, int players = 1, Loadout[] loadouts = null, bool god = true)
        {
            var l = loadouts ?? Enumerable.Range(0, players).Select(_ => Loadout.Starter()).ToArray();
            var r = new Raid(OpFlow.FoundryUplink(2), seed, players, true, HlTune.Seed, HlTune.MechSpeed, l);
            r.Dev.God = god;
            r.DevSpliceRelays(); r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            r.Step(BossStage.Frame(r));
            Assert.AreEqual(ExtractPhase.Approach, r.Phase, "wave 4 is clear");
            r.Events.Clear();
            return r;
        }

        // ---- the spec

        [Test] public void TheOp2UplinkSpec_IsTheWarden_WithTheDefaultTune()
        {
            var s = Spec();
            Assert.AreEqual(RaidKind.Uplink, s.Kind); Assert.AreEqual(ProfileId.FoundryBelt, s.Profile); Assert.IsTrue(s.FurnaceDraftOn);
            Assert.AreEqual(BossKind.Warden, s.Boss);
            Assert.AreEqual(0, s.Tune.UplinkSnipers, "no D143 extra snipers"); Assert.AreEqual(0f, s.Tune.UplinkSniperRefill, "no refill"); Assert.IsTrue(s.Tune.IsDefault);
        }

        [Test] public void TheUndercityUplink_StillHasNoSpec()
        {
            Assert.IsNull(OpFlow.SpecFor(new OpStamp { OpId = 1, Step = 2, Kind = StepKind.Uplink, Alert = 1 }), "op 1's Uplink raid: the plain Undercity raid (the Juggernaut)");
        }

        [Test] public void Op2_NamesTheWarden_OnTheCityMap()
        {
            Assert.AreEqual(OpBoss.Warden, Ops.Get(2).Boss);
            Assert.AreEqual("the Warden", CityMapScreen.GuardName(OpBoss.Warden));
            Assert.AreEqual(4, (int)OpBoss.Warden, "appended: the older ids never move");
        }

        // ---- the boss table

        [Test] public void TheBuiltRaid_HasTheWardenOnWave5_AndNoBossOnWave3()
        {
            var r = Make();
            Assert.IsTrue(WaveTable.BossOf(r.Rules, 5, r.LevelNo, out var k)); Assert.AreEqual(BossKind.Warden, k);
            Assert.IsFalse(WaveTable.HasBoss(r.Rules, 3, r.LevelNo), "no wave-3 Juggernaut");
            Assert.IsFalse(WaveTable.DeckJuggernaut(r.Rules, 3, r.LevelNo), "no D134 deck smash");
            Assert.AreEqual(1, r.Rules.Bosses.Length, "one row");
        }

        [Test] public void Wave3_KeepsItsElite_AndDropsNoBoss()
        {
            var plain = new Raid(OpFlow.FoundryUplink(2).With(s => s.Boss = BossKind.Juggernaut), 4242, 1, true, HlTune.Seed);
            var r = Make();
            plain.DevJumpWave(3); r.DevJumpWave(3);
            Assert.AreEqual(0, r.Queue.Count(q => q == 6), "no boss slot on wave 3");
            Assert.AreEqual(plain.Queue.Count(q => q == 2), r.Queue.Count(q => q == 2), "the same Elites as the Juggernaut table's wave 3");
        }

        [Test] public void TheDevPreset_KeepsItsWave3Juggernaut()
        {
            var r = new Raid(RaidSpec.Uplink(2), 4242, 1, true, HlTune.Seed, null, null, null, RulesProfile.WardenUplink);
            Assert.IsTrue(WaveTable.DeckJuggernaut(r.Rules, 3, r.LevelNo), "`bosses warden` (D134 deck smash) is untouched");
        }

        // ---- health at alert 2

        [Test] public void AtAlert2_TheWardenHasHull2700_Legs918_Platforms405()
        {
            var r = AtApproach(4242);
            BossStage.Activate(r);
            var w = HardlightWardenTests.LandBoss(r);
            Assert.IsNotNull(w.W, "the Warden");
            Assert.AreEqual(HlWarden.HullHp * 0.9f, w.MaxHp, 0.6f);
            foreach (var l in w.W.Legs) Assert.AreEqual(HlWarden.LegHp * 0.9f, l.MaxHp, 0.6f);
            foreach (var p in w.W.Plats) Assert.AreEqual(HlWarden.PlatHp * 0.9f, p.MaxHp, 0.6f);
            Assert.AreEqual(2700f, w.MaxHp, 0.6f, "GDD-D187 hull"); Assert.AreEqual(918f, w.W.Legs[0].MaxHp, 0.6f, "GDD-D187 legs (850 +20% after the probe)"); Assert.AreEqual(405f, w.W.Plats[0].MaxHp, 0.6f);
        }

        // ---- the wave-5 cap

        [Test] public void TheWave5Cap_Is4_OnTheWardenWave_InAPair_And1_Solo()   // GDD-D200 (kr0 2026-11-24): a solo Warden fight gets 1
        {
            var pair = Make(4242, 2); pair.DevJumpWave(5);
            Assert.IsTrue(pair.WardenWave); Assert.IsFalse(pair.SoloWarden); Assert.AreEqual(HlTune.Wave5CapLow, pair.Wave5CapNow); Assert.AreEqual(4, pair.Wave5CapNow);
            var solo = Make(); solo.DevJumpWave(5);
            Assert.IsTrue(solo.SoloWarden); Assert.AreEqual(HlTune.WardenSoloCap, solo.Wave5CapNow); Assert.AreEqual(1, solo.Wave5CapNow);
        }

        [Test] public void TheWave5Cap_Is6_OnALevel2JuggernautWave()
        {
            var r = new Raid(RaidSpec.Uplink(2), 4242, 1, true, HlTune.Seed); r.DevJumpWave(5);
            Assert.IsFalse(r.WardenWave); Assert.AreEqual(6, r.Wave5CapNow); Assert.AreEqual(HlTune.Wave5Cap, r.Wave5CapNow);
        }

        // ---- the bestiary

        [Test] public void KillsFiled_KeepsTheWarden_AtTheFoundryUplink()
        {
            var r = Make(); var m = r.Mechs[0];
            var w = r.SpawnAt(EnemyKind.Boss, false, m.X + 20f, m.Z); w.Boss = BossKind.Warden; w.W = new WardenState();
            Kill(r, w, 0);
            Assert.AreNotEqual(0, CampaignExtensions.KillsFiled(r, 0) & (1 << Collection.Warden));
            Assert.IsTrue(CampaignExtensions.WardenFiled(r));
        }

        [Test] public void KillsFiled_StripsTheWarden_InTheDevPreset()
        {
            var r = new Raid(RaidSpec.Uplink(2), 4242, 1, true, HlTune.Seed, null, null, null, RulesProfile.WardenUplink); var m = r.Mechs[0];
            var w = r.SpawnAt(EnemyKind.Boss, false, m.X + 20f, m.Z); w.Boss = BossKind.Warden; w.W = new WardenState();
            Kill(r, w, 0);
            Assert.AreEqual(1 << Collection.Warden, r.KilledMask(0));
            Assert.AreEqual(0, CampaignExtensions.KillsFiled(r, 0) & (1 << Collection.Warden), "`bosses warden` never fills the card");
            Assert.IsFalse(CampaignExtensions.WardenFiled(r));
        }

        [Test] public void TheFoundryUplink_IsNotADevRaid_AndBanksTheWarden()
        {
            var r = Make(); var m = r.Mechs[0];
            Assert.IsFalse(HlGame.DevDrop(false, null, null), "the op hands the runner no rules: OpFlow's spec asks for the Warden");
            Assert.IsFalse(HlGame.CollectsNothing(r, true, false, false), "an op raid files");
            var w = r.SpawnAt(EnemyKind.Boss, false, m.X + 20f, m.Z); w.Boss = BossKind.Warden; w.W = new WardenState();
            Kill(r, w, 0);
            CampaignExtensions.Collected(r, 0, out _, out int killed);
            Assert.AreNotEqual(0, killed & (1 << Collection.Warden));
        }

        // ---- 20 op-2 seeds: the landing, the parts, the end

        [Test] public void TwentySeeds_TheWardenLandsInTheDisc_EveryPartPlaced_AndAKillReachesExtract()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var r = BossStage.Activate(AtApproach(seed));
                var w = HardlightWardenTests.LandBoss(r);
                string at = "seed " + seed;
                Assert.IsNotNull(w.W, at + ": the Warden");
                float d = (float)Math.Sqrt((w.X - r.ExtractX) * (w.X - r.ExtractX) + (w.Z - r.ExtractZ) * (w.Z - r.ExtractZ));
                Assert.LessOrEqual(d, Math.Max(r.ZoneFull - HlWarden.DiscInset, HlWarden.LandFrom) + 0.05f, at + ": inside the clear disc");
                Assert.IsTrue(float.IsFinite(w.X) && float.IsFinite(w.Y) && float.IsFinite(w.Z), at);
                foreach (var p in w.W.Legs.Concat(w.W.Plats))
                {
                    Assert.IsNotNull(p, at + ": a part is missing"); Assert.IsTrue(p.Alive, at);
                    Assert.IsTrue(float.IsFinite(p.X) && float.IsFinite(p.Y) && float.IsFinite(p.Z), at + ": part placed");
                    Assert.Less(Math.Abs(p.X - w.X) + Math.Abs(p.Z - w.Z), 40f, at + ": part by its hull");
                }
                Assert.AreEqual(2, w.W.RidersUp, at + ": both riders seated");
                Assert.AreEqual(w.Id, r.ChargeBossId, at + ": Extract waits on it");

                Kill(r, w, 0);
                for (int t = 0; t < 2 * Hz && r.Phase == ExtractPhase.Boss; t++) r.Step(BossStage.Frame(r));
                Assert.AreEqual(ExtractPhase.Charge, r.Phase, at + ": the charge starts at its death");
                r.Charge = 0.9999f; r.Step(BossStage.Frame(r));
                Assert.AreEqual(ExtractPhase.Choose, r.Phase, at + ": the choice opens");
                r.Step(new[] { BossStage.Idle(r.Mechs[0], false, 0, 0, PilotInput.Extract) });
                Assert.AreEqual(RaidState.Extracted, r.State, at + ": extracted, no softlock");
            }
        }

        // ---- co-op

        [Test] public void TheCoopSetup_GivesTheGuestTheSameOneRowTable()
        {
            var s = new RaidSetup { Seed = 9, DistrictSeed = HlTune.Seed, Level = 2, Players = 2, Plan = LevelPlan.For(9, 2), Loadouts = new[] { Loadout.Starter(), Loadout.Starter() }, Spec = Spec() };
            var back = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
            Assert.AreEqual(BossKind.Warden, back.Spec.Boss);
            Assert.IsNull(back.Rules, "no `bosses warden` bit: the spec asks for the Warden");
            var host = s.Build(); var guest = back.Build();
            Assert.AreEqual(1, guest.Rules.Bosses.Length);
            CollectionAssert.AreEqual(host.Rules.Bosses[0], guest.Rules.Bosses[0]);
            CollectionAssert.AreEqual(new[] { 5, 1, (int)BossKind.Warden }, guest.Rules.Bosses[0]);
            Assert.AreEqual(host.StateHash(), guest.StateHash());
        }
    }
}
