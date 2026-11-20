using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // GDD-D153 (8), Unknown stops slice 2: Meet the Defector. The deals (Campaign.TakeWipe, TakePlans, WalkOnFromDefector), their prices, the
    // Wipe's life (a death keeps it, an extract or leaving the op drops it), the Plans' draw and cap, the rules a solo raid plays under
    // (Campaign.StopRules), and the two sim rules they switch on: RaidCrackdown's half-speed clock and RaidCombat.hitEnemy's x1.25 after Trace.
    // EditMode, no scene, one rule per test.
    public sealed class HardlightDefectorTests
    {
        const int Hz = FixedClock.Hz;
        static readonly RulesProfile P = RulesProfile.Default;
        GameObject root;

        [SetUp] public void EveryStopADefector() { Ops.ResetBuilt(); Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true); }
        [TearDown] public void Ship() { Ops.ResetBuilt(); Stops.ResetBuilt(); OpFlow.ResetViewsBuilt(); if (root != null) Object.DestroyImmediate(root); root = null; }

        static string Extract(Campaign c, float armourEnd = 60f)
        {
            var op = c.CurrentOp;
            return c.CompleteRaid(new RaidResult { MaxArmor = 100f, ArmorEnd = armourEnd, Present = true, OpId = op.Id, OpStep = c.Progress.Step, Kind = op.Route[c.Progress.Step] });
        }

        // op 2 (alert 2) at its first stop, a Defector, with a bank
        static Campaign AtDefector(int bank = 500)
        {
            var c = new Campaign(CampaignSave.NewCampaign(11), P); c.Progress.Take(1);
            Assert.IsNull(c.StartOp(2, 77)); Assert.IsNull(Extract(c));
            Assert.AreEqual(StopType.Defector, c.CurrentStop); c.Save.Bank = bank; return c;
        }

        // ---- the prices (40 and 60 x the alert's scrap scale)

        [Test] public void WipeTheFile_Costs40xTheScrapScale_48To72()
        {
            Assert.AreEqual(new[] { 40, 48, 56, 64, 72 }, new[] { Stops.WipePrice(P, 1), Stops.WipePrice(P, 2), Stops.WipePrice(P, 3), Stops.WipePrice(P, 4), Stops.WipePrice(P, 5) });
            Assert.AreEqual(48, AtDefector().WipePrice(), "op 2 runs at alert 2");
        }

        [Test] public void StolenOemPlans_Cost60xTheScrapScale_72To108()
        {
            Assert.AreEqual(new[] { 60, 72, 84, 96, 108 }, new[] { Stops.PlansPrice(P, 1), Stops.PlansPrice(P, 2), Stops.PlansPrice(P, 3), Stops.PlansPrice(P, 4), Stops.PlansPrice(P, 5) });
            Assert.AreEqual(72, AtDefector().PlansPrice());
        }

        // ---- the deals

        [Test] public void TakeWipe_PaysAndHoldsTheWipe_AndAnswersTheStop()
        {
            var c = AtDefector();
            Assert.IsNull(c.TakeWipe());
            Assert.AreEqual(500 - 48, c.Save.Bank); Assert.IsTrue(c.Progress.Wipe); Assert.IsTrue(c.Progress.StopAnswered(1));
        }

        [Test] public void TakePlans_PaysAndExposesTheNamedType_ForGood()
        {
            var c = AtDefector(); int unit = c.PlansUnit();
            Assert.That(unit, Is.InRange(0, Stops.ExposedTypes - 1));
            Assert.IsNull(c.TakePlans());
            Assert.AreEqual(500 - 72, c.Save.Bank); Assert.AreEqual(1 << unit, c.Progress.Exposed); Assert.IsTrue(c.Progress.StopAnswered(1));
            Assert.IsNull(c.LeaveOp()); Assert.AreEqual(1 << unit, c.Progress.Exposed, "the exposed types outlive the op");
        }

        [Test] public void OneDealAVisit_TheOtherIsRefusedAfter()
        {
            var c = AtDefector();
            Assert.IsNull(c.TakeWipe()); int bank = c.Save.Bank;
            Assert.IsNotNull(c.TakePlans()); Assert.AreEqual(0, c.Progress.Exposed); Assert.AreEqual(bank, c.Save.Bank);
        }

        [Test] public void ADealTheBankCannotPay_IsRefused_AndChangesNothing()
        {
            var c = AtDefector(47);
            Assert.AreEqual("not enough scrap", c.TakeWipe()); Assert.AreEqual("not enough scrap", c.TakePlans());
            Assert.AreEqual(47, c.Save.Bank); Assert.IsFalse(c.Progress.Wipe); Assert.IsTrue(c.DefectorOpen, "still open: walk on or come back richer");
        }

        [Test] public void WalkingOn_AnswersTheStop_WithNoDeal()
        {
            var c = AtDefector();
            Assert.IsNull(c.WalkOnFromDefector());
            Assert.IsFalse(c.DefectorOpen); Assert.IsNotNull(c.TakeWipe()); Assert.AreEqual(500, c.Save.Bank);
        }

        [Test] public void NoDealIsOffered_AtAChapelOrAMission()
        {
            Stops.ChapelOnly();
            var c = new Campaign(CampaignSave.NewCampaign(11), P); c.Progress.Take(1); c.Save.Bank = 500;
            Assert.IsNull(c.StartOp(2, 77)); Assert.IsNotNull(c.TakeWipe(), "a mission step");
            Assert.IsNull(Extract(c)); Assert.AreEqual(StopType.Chapel, c.CurrentStop);
            Assert.IsNotNull(c.TakeWipe()); Assert.IsNotNull(c.TakePlans()); Assert.AreEqual(-1, c.PlansUnit()); Assert.AreEqual(500, c.Save.Bank);
        }

        [Test] public void ADeathBackToTheDefector_ShowsTheSamePlans_AndRepeatsNoChoice()
        {
            var c = AtDefector(); int unit = c.PlansUnit();
            Assert.IsNull(c.QuitAtRestStop()); Assert.IsNull(c.StartOp(2), "resume");
            Assert.AreEqual(unit, c.PlansUnit(), "a quit never rerolls the Plans");
            Assert.IsNull(c.TakePlans()); Assert.IsNull(c.LeaveRestStop()); c.BeginRaid(); c.LoseRaid();
            Assert.AreEqual(1, c.Progress.Step); Assert.IsFalse(c.DefectorOpen); Assert.IsNotNull(c.TakeWipe());
        }

        // ---- the Wipe's life (GDD-D153 (8)): until the next mission is extracted; a death keeps it, leaving the op drops it

        [Test] public void TheWipe_SurvivesADeathInTheNextMission()
        {
            var c = AtDefector(); Assert.IsNull(c.TakeWipe()); Assert.IsNull(c.LeaveRestStop());
            c.BeginRaid(); c.LoseRaid();
            Assert.IsTrue(c.Progress.Wipe); Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void TheWipe_DropsWhenTheNextMissionIsExtracted()
        {
            var c = AtDefector(); Assert.IsNull(c.TakeWipe()); Assert.IsNull(c.LeaveRestStop());
            Assert.IsNull(Extract(c)); Assert.IsFalse(c.Progress.Wipe);
        }

        [Test] public void TheWipe_DropsWhenTheOpIsLeft()
        {
            var c = AtDefector(); Assert.IsNull(c.TakeWipe());
            Assert.IsNull(c.LeaveOp()); Assert.IsFalse(c.Progress.Wipe);
        }

        [Test] public void AWipeWithNoStopReached_IsRefusedByValidate()
        {
            var c = new Campaign(CampaignSave.NewCampaign(11), P); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 77));
            c.Progress.Wipe = true; Assert.IsNotNull(c.Save.Validate(P));
        }

        // ---- the Plans' draw and cap (at most 5 a campaign)

        [Test] public void ThePlansName_OnlyATypeNotYetExposed_FixedByTheDraw()
        {
            for (int run = 1; run <= 200; run++)
                for (int exposed = 0; exposed < Stops.ExposedMaskAll; exposed += 3)
                {
                    int u = Stops.PlansUnit(4242, run, 1, exposed);
                    Assert.That(u, Is.InRange(0, Stops.ExposedTypes - 1)); Assert.AreEqual(0, exposed >> u & 1, $"run {run} exposed {exposed}: {u} is exposed already");
                    Assert.AreEqual(u, Stops.PlansUnit(4242, run, 1, exposed));
                }
            var seen = new HashSet<int>(); for (int run = 1; run <= 200; run++) seen.Add(Stops.PlansUnit(4242, run, 1, 0));
            Assert.AreEqual(Stops.ExposedTypes, seen.Count, "every type comes up");
        }

        [Test] public void OnceAllFiveAreExposed_ThePlansAreNotOffered()
        {
            var c = AtDefector(); c.Progress.Exposed = Stops.ExposedMaskAll;
            Assert.AreEqual(-1, c.PlansUnit()); Assert.AreEqual(-1, Stops.PlansUnit(1, 1, 1, Stops.ExposedMaskAll));
            Assert.IsNotNull(c.TakePlans()); Assert.AreEqual(500, c.Save.Bank);
            Assert.IsNull(c.TakeWipe(), "the Wipe is still on offer");
        }

        [Test] public void TheUnitNames_AreTheFiveStateTypes_InSaveOrder()
        {
            Assert.AreEqual(new[] { "Police walker", "Bulwark", "Rooftop sniper", "Riot Captain", "Juggernaut" },
                new[] { Stops.UnitName(0), Stops.UnitName(1), Stops.UnitName(2), Stops.UnitName(3), Stops.UnitName(4) });
        }

        // ---- the solo raid's rules (Campaign.StopRules)

        [Test] public void NoDeal_LeavesTheRulesAsTheyWere()
        {
            var c = AtDefector();
            Assert.AreSame(P, c.StopRules(P)); Assert.AreSame(c.Rules, c.StopRules(null));
        }

        [Test] public void AWipe_SlowsTheCrackdownClock_AndThePlans_SetTheWeakPoints()
        {
            var c = AtDefector(); Assert.IsNull(c.TakeWipe()); c.Progress.Exposed = 0b00101;
            var r = c.StopRules(P);
            Assert.AreEqual(2, r.CrackTimeEvery); Assert.AreEqual(0b00101, r.WeakPoints);
            Assert.AreEqual(1, P.CrackTimeEvery, "Default is never edited"); Assert.AreEqual(0, P.WeakPoints);
        }

        [Test] public void OutsideAnOp_OnlyTheExposedTypesApply()
        {
            var c = AtDefector(); c.Progress.Exposed = 1; Assert.IsNull(c.LeaveOp());
            var r = c.StopRules(P); Assert.AreEqual(1, r.CrackTimeEvery); Assert.AreEqual(1, r.WeakPoints);
        }

        // ---- the sim: Wipe the file (RaidCrackdown)

        static Raid Quiet(RulesProfile rules)
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, rules);
            r.Dev.God = true; r.Dev.Freeze = true;
            r.Queue.Clear(); r.ClearEnemies(); r.Events.Clear();
            return r;
        }
        static void Run(Raid r, int ticks) { var inp = new PilotInput[r.Mechs.Count]; for (int t = 0; t < ticks && r.State == RaidState.Playing; t++) { r.Step(inp); r.Events.Clear(); } }
        static RulesProfile Wiped => P.With(p => p.CrackTimeEvery = 2);

        [Test] public void UnderAWipe_TimeAloneReachesTier1At5Minutes_Not2Minutes30()
        {
            var plain = Quiet(P); var wiped = Quiet(Wiped);
            Run(plain, 150 * Hz); Run(wiped, 150 * Hz);
            Assert.AreEqual(1, plain.CrackdownTier, "2:30 reaches tier 1 on the plain clock");
            Assert.AreEqual(0, wiped.CrackdownTier); Assert.AreEqual(plain.CrackdownPts - 75, wiped.CrackdownPts, "75 time points, not 150 (any noise is the same in both)");
            Assert.AreEqual(HlTune.CrackTiers[0], 2 * 150 * HlTune.CrackPerSecond, "so tier 1 waits for 5:00");
        }

        [Test] public void UnderAWipe_OnceWave4IsClear_ThePointComesEverySecond()
        {
            var r = Quiet(Wiped);
            r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            Run(r, 2); Assert.IsTrue(r.CrackdownLate);
            int before = r.CrackdownPts;
            Run(r, 10 * Hz);
            Assert.AreEqual(before + 10 * HlTune.CrackPerSecond, r.CrackdownPts, "half the plain late rate (2 a second)");
        }

        [Test] public void AWipe_LeavesNoiseUnchanged()
        {
            var r = Quiet(Wiped); int before = r.CrackdownPts;
            r.CrackdownNoise(HlTune.CrackSpan); Assert.AreEqual(before + HlTune.CrackSpan, r.CrackdownPts);
        }

        // ---- the sim: St0len OEM Plans (RaidCombat.hitEnemy)

        static Enemy Walker(Raid r) { var m = r.Mechs[0]; var e = r.SpawnAt(EnemyKind.Walker, false, m.X + 12f, m.Z); e.Hp = e.MaxHp = 100000f; return e; }

        [Test] public void AnExposedType_TakesX125FromEveryHit()
        {
            var plain = Quiet(P); var exposed = Quiet(P.With(p => p.WeakPoints = 1 << (int)Stops.Unit.Walker));
            Assert.AreEqual(100f, plain.hitEnemy(Walker(plain), 100f, -1, HitKind.Impact, Grade.None));
            Assert.AreEqual(125f, exposed.hitEnemy(Walker(exposed), 100f, -1, HitKind.Impact, Grade.None));
        }

        [Test] public void AnotherType_TakesNoMore()
        {
            var r = Quiet(P.With(p => p.WeakPoints = 1 << (int)Stops.Unit.Bulwark));
            Assert.AreEqual(100f, r.hitEnemy(Walker(r), 100f, -1, HitKind.Impact, Grade.None));
        }

        [Test] public void ThePlans_StackAfterTrace()
        {
            var r = Quiet(P.With(p => p.WeakPoints = 1 << (int)Stops.Unit.Walker));
            var e = Walker(r); e.Ping = 5f;
            Assert.AreEqual((float)System.Math.Round(100f * HlTune.PingDmg * Stops.PlansDamage), r.hitEnemy(e, 100f, -1, HitKind.Impact, Grade.None));
        }

        [Test] public void TheExposedBits_AreWalkerBulwarkSniperRiotCaptainJuggernaut_AndNothingElse()
        {
            Assert.AreEqual(1, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Walker }));
            Assert.AreEqual(2, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Bulwark }));
            Assert.AreEqual(4, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Sniper }));
            Assert.AreEqual(8, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Walker, Elite = true }), "the Riot Captain is the Elite walker");
            Assert.AreEqual(16, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Boss }), "the Juggernaut");
            Assert.AreEqual(0, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Boss, W = new WardenState() }), "not the Warden");
            Assert.AreEqual(0, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Drone })); Assert.AreEqual(0, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Tick }));
            Assert.AreEqual(0, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Part }));
        }

        // ---- the hash: the defaults hash nothing (every golden stays); a deal hashes its field

        [Test] public void TheDefaults_HashAsBefore_AndADealHashesItsField()
        {
            ulong plain = new Raid(HlTune.Seed, 1, true, HlTune.Seed).StateHash();
            Assert.AreEqual(plain, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, P.With(p => { p.CrackTimeEvery = 1; p.WeakPoints = 0; })).StateHash());
            Assert.AreNotEqual(plain, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, Wiped).StateHash());
            Assert.AreNotEqual(plain, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, P.With(p => p.WeakPoints = 1)).StateHash());
        }

        // ---- co-op (GDD-D153 (10)): solo raids only

        [Test] public void ACoOpVisit_OffersNoDeal()
        {
            var c = AtDefector(); root = new GameObject("game"); var g = root.AddComponent<HlGame>(); g.Campaign = c;
            g.ArriveAtStop(true);
            Assert.AreEqual(StopType.Chapel, g.CurrentStop);
            Assert.IsNotNull(g.TakeWipe()); Assert.IsNotNull(g.TakePlans()); Assert.IsNotNull(g.WalkOnFromDefector());
            Assert.AreEqual(500, c.Save.Bank); Assert.IsFalse(c.Progress.Wipe);
        }

        // exploit-hunter 2026-11-20 EX-1: a co-op visit closes the stop's solo choice, so a later solo return never reopens the deals
        [Test] public void ACoOpLeave_ClosesTheStopsSoloChoice()
        {
            var c = AtDefector();
            Assert.IsNull(c.LeaveRestStop(true)); c.BeginRaid(); c.LoseRaid();
            Assert.AreEqual(1, c.Progress.Step, "back at the stop");
            Assert.IsFalse(c.DefectorOpen, "the co-op visit used the stop: back solo, no deal"); Assert.IsNotNull(c.TakeWipe()); Assert.AreEqual(500, c.Save.Bank);
            Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void ACoOpRepair_ThenQuit_LeavesNoDealForASoloResume()
        {
            var c = AtDefector(); c.Progress.CarriedArmor = 30; c.Progress.CheckpointArmor = 30;
            int add = System.Math.Min(40, c.MaxArmorNow() - 30);
            Assert.IsNull(c.SafehouseRepair(40, coop: true), "the co-op Chapel repairs");
            Assert.AreEqual(500 - c.SafehouseRepairPrice(add), c.Save.Bank, "at the Chapel's rate");
            Assert.IsNull(c.QuitAtRestStop(true)); Assert.IsNull(c.StartOp(2), "resume solo");
            Assert.AreEqual(StopType.Defector, c.CurrentStop, "the same stop, its own type");
            Assert.IsFalse(c.DefectorOpen); Assert.IsNotNull(c.TakePlans());
        }

        [Test] public void ACoOpQuit_ClosesTheChoice_ASoloQuitDoesNot()
        {
            var solo = AtDefector(); Assert.IsNull(solo.QuitAtRestStop()); Assert.IsNull(solo.StartOp(2));
            Assert.IsTrue(solo.DefectorOpen, "a solo quit keeps the choice open");
            var coop = AtDefector(); Assert.IsNull(coop.QuitAtRestStop(true)); Assert.IsNull(coop.StartOp(2));
            Assert.IsFalse(coop.DefectorOpen);
        }

        [Test] public void ACoOpVisitThroughTheGame_RepairsAtTheChapelRate_AndClosesTheDeal()
        {
            var c = AtDefector(); c.Progress.CarriedArmor = 20; c.Progress.CheckpointArmor = 20;
            root = new GameObject("game"); var g = root.AddComponent<HlGame>(); g.Campaign = c;
            g.ArriveAtStop(true);
            int want = c.MaxArmorNow() - 20;
            Assert.IsNull(g.RepairAtSafehouse());
            Assert.AreEqual(500 - c.SafehouseRepairPrice(want), c.Save.Bank);
            g.ArriveAtStop(false); Assert.IsFalse(c.DefectorOpen, "solo again at the same stop: nothing to take");
        }

        // exploit-hunter 2026-11-20 EX-6: only a solo extract spends the Wipe (a co-op raid never played under it)
        [Test] public void ACoOpExtract_KeepsTheWipe_ASoloExtractSpendsIt()
        {
            var c = AtDefector(); Assert.IsNull(c.TakeWipe()); Assert.IsNull(c.LeaveRestStop());
            var op = c.CurrentOp;
            Assert.IsNull(c.CompleteRaid(new RaidResult { MaxArmor = 100f, ArmorEnd = 60f, Present = true, OpId = op.Id, OpStep = c.Progress.Step, Kind = op.Route[c.Progress.Step], Coop = true }));
            Assert.IsTrue(c.Progress.Wipe, "the co-op extract kept it"); Assert.IsNull(c.Save.Validate(P));
            Assert.IsNull(c.LeaveRestStop());
            Assert.IsNull(Extract(c)); Assert.IsFalse(c.Progress.Wipe, "the next solo extract spends it");
        }

        // ---- HlGame.SoloRaidRules (review 2026-11-20 S2): what DropIn hands the solo raid

        HlGame GameOn(Campaign c) { root = new GameObject("game"); var g = root.AddComponent<HlGame>(); g.Campaign = c; return g; }

        [Test] public void SoloRaidRules_VowsAndAWipe_BothApply()
        {
            var c = AtDefector(); c.Save.Vows = 1 << 0; Assert.IsNull(c.TakeWipe());   // Gardener: the pod heals more
            var r = GameOn(c).SoloRaidRules(null);
            Assert.IsNotNull(r); Assert.AreEqual((int)System.Math.Round(Stops.WipeTimeEvery), r.CrackTimeEvery, "the Wipe");
            Assert.AreEqual(Vows.GardenerPodHeal, r.PodHeal, "the vow"); Assert.AreNotEqual(P.PodHeal, r.PodHeal);
            Assert.AreEqual(0, r.WeakPoints, "nothing exposed");
            Assert.AreEqual(1, c.VowedRules.CrackTimeEvery, "the campaign's own vowed rules are untouched");
        }

        [Test] public void SoloRaidRules_NoVowNoDeal_IsNull_SoTheRaidKeepsItsDefault()
        {
            var c = AtDefector(); Assert.AreEqual(0, c.Save.Vows);
            var g = GameOn(c);
            Assert.IsNull(g.SoloRaidRules(null), "no vow, no deal: the run's own default");
            Assert.AreSame(P, g.SoloRaidRules(P), "a dev profile with no vow or deal comes back as itself");
        }

        [Test] public void SoloRaidRules_PlansAlone_ExposeOverTheDefault()
        {
            var c = AtDefector(); int unit = c.PlansUnit(); Assert.IsNull(c.TakePlans());
            var r = GameOn(c).SoloRaidRules(null);
            Assert.IsNotNull(r); Assert.AreEqual(1 << unit, r.WeakPoints); Assert.AreEqual(1, r.CrackTimeEvery, "no Wipe");
        }

        [Test] public void ACoOpHostStart_CarriesNoDeal_OnTheWire()
        {
            var c = AtDefector(); Assert.IsNull(c.TakeWipe()); c.Progress.Exposed = Stops.ExposedMaskAll;
            var solo = GameOn(c).SoloRaidRules(null);
            Assert.AreEqual(Stops.ExposedMaskAll, solo.WeakPoints, "the solo raid has them");
            Assert.IsNull(Hardlight.Netplay.RaidSetup.WireRules(solo), "the room's Setup normalises them away: a co-op raid plays the default");
            Assert.IsNull(Hardlight.Netplay.RaidSetup.WireRules(null), "the host's run keeps its own rules (null) for a co-op start");
        }

        // GDD-D153 (8): the exposed types are never carried to a new campaign (review 2026-11-20 S6)
        [Test] public void ANewCampaign_StartsWithNothingExposed()
        {
            var c = AtDefector(); Assert.IsNull(c.TakePlans()); Assert.AreNotEqual(0, c.Progress.Exposed);
            var g = GameOn(c);
            g.NewCampaign();
            Assert.AreNotSame(c, g.Campaign); Assert.AreEqual(0, g.Campaign.Progress.Exposed); Assert.IsFalse(g.Campaign.Progress.Wipe);
            Assert.AreEqual(0, CampaignSave.NewCampaign(11).OpState.Exposed);
        }
    }
}
