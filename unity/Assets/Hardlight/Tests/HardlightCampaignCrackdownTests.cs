using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // GDD-D154 (Accepted, kr0 2026-11-21): the game side of the campaign Crackdown meter (HlGame.Ops). The raid's gain banks into the save
    // (BankCrackdown, run first in OnExtracted and EndByDeath after EndDevRaid, so an extract, a death and a quit through Abandon all bank it and
    // a raid that banks nothing banks no Crackdown either); the in-raid gain is written every 60 s and on each tier event so a crash banks it
    // (exploit-hunter EX-5); a retry of an op step after a death plays under the first try's hold (q-crack-retry). EditMode, no scene.
    public sealed class HardlightCampaignCrackdownTests
    {
        const int Hz = FixedClock.Hz;
        static readonly RulesProfile P = RulesProfile.Default;
        GameObject root;

        [SetUp] public void BuildEveryKind() { Ops.BuildEverything(); Stops.ChapelOnly(); }
        [TearDown] public void Ship() { Ops.ResetBuilt(); Stops.ResetBuilt(); if (root != null) Object.DestroyImmediate(root); root = null; }

        HlGame GameOn(Campaign c) { root = new GameObject("game"); var g = root.AddComponent<HlGame>(); g.Campaign = c; return g; }

        // op 2 started (op 1 taken) with this meter: Convoy, ?, Strike, ?, Uplink
        static Campaign InOp2(int crack)
        {
            var c = new Campaign(CampaignSave.NewCampaign(7), P); c.Save.Crackdown = crack; c.Progress.Take(1);
            Assert.IsNull(c.StartOp(2, 77)); return c;
        }
        static OpStamp Stamp(Campaign c) { var op = c.CurrentOp; return new OpStamp { OpId = op.Id, Step = c.Progress.Step, Kind = op.Route[c.Progress.Step], Alert = op.Alert }; }
        static string Extract(Campaign c)
        {
            var op = c.CurrentOp;
            return c.CompleteRaid(new RaidResult { MaxArmor = 100f, ArmorEnd = 60f, Present = true, OpId = op.Id, OpStep = c.Progress.Step, Kind = op.Route[c.Progress.Step] });
        }
        static Raid Started(int start) => new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, P.With(q => q.CrackStart = start));

        // ---- banking

        [Test] public void TheRaidsGain_BanksIntoTheCampaignMeter()   // the extract, the death and the quit (Abandon runs EndByDeath) all call this
        {
            var c = InOp2(1000); var g = GameOn(c);
            var r = Started(1000); r.CrackdownNoise(240);
            c.Save.InRaidCrack = 120;
            Assert.AreEqual(240, g.BankCrackdown(r));
            Assert.AreEqual(1240, c.Save.Crackdown); Assert.AreEqual(0, c.Save.InRaidCrack, "the in-raid write is spent");
        }

        [Test] public void TheGain_IsCountedFromTheRaidsOwnStart_NotTheCampaignsMeter()   // co-op: the room's start, each machine banks the same gain
        {
            var c = InOp2(500); var g = GameOn(c);
            var r = Started(3000); r.CrackdownNoise(100);   // a room that started at a partner's higher meter
            Assert.AreEqual(100, g.BankCrackdown(r));
            Assert.AreEqual(600, c.Save.Crackdown);
        }

        [Test] public void ARaidThatBanksNothing_BanksNoCrackdown()   // EndDevRaid returns before BankCrackdown
        {
            var c = InOp2(1000); var g = GameOn(c); c.Save.Dev = true; c.BeginRaid(9, -1, 0);
            var r = Started(1000); r.CrackdownNoise(300);
            Assert.IsTrue(g.EndBankingNothing(r, false, false));
            Assert.AreEqual(1000, c.Save.Crackdown);
            Assert.IsFalse(g.WriteInRaidCrack(r), "and no in-raid write on a dev campaign");
        }

        // ---- the crash write (exploit-hunter EX-5)

        [Test] public void TheWrite_IsDueEvery60sOfRaid()
        {
            Assert.AreEqual(60, HlGame.CrackWriteEvery);
            Assert.IsFalse(HlGame.CrackWriteDue(60 * Hz - 1, 0)); Assert.IsTrue(HlGame.CrackWriteDue(60 * Hz, 0));
            Assert.IsFalse(HlGame.CrackWriteDue(100 * Hz, 50 * Hz)); Assert.IsTrue(HlGame.CrackWriteDue(110 * Hz, 50 * Hz));
        }

        [Test] public void ACrashAtPlus500_WithNoTierCrossed_BanksThe60sWrite()
        {
            var c = InOp2(1000); var g = GameOn(c);
            g.BeginRaidMark(Stamp(c), 9);
            var r = Started(1000); r.CrackdownNoise(500);   // 1,500: still tier 1, so no tier event wrote it
            Assert.AreEqual(1, HlTune.CrackTierOf(1500));
            Assert.IsTrue(g.WriteInRaidCrack(r), "the 60 s write");
            Assert.AreEqual(500, c.Save.InRaidCrack);
            var after = new Campaign(c.Save, P);   // the game died here; the next start resolves the left raid
            Assert.IsTrue(after.ResolveInterrupted());
            Assert.AreEqual(1500, after.Save.Crackdown); Assert.AreEqual(0, after.Save.InRaidCrack);
        }

        [Test] public void TheWrite_SkipsADevRaid_AndAnUnchangedGain()
        {
            var c = InOp2(1000); var g = GameOn(c); g.BeginRaidMark(Stamp(c), 9);
            var r = Started(1000);
            Assert.IsFalse(g.WriteInRaidCrack(r), "no gain yet: nothing to write");
            r.CrackdownNoise(50); r.Dev.Used = true;
            Assert.IsFalse(g.WriteInRaidCrack(r), "a raid a dev input touched banks nothing"); Assert.AreEqual(0, c.Save.InRaidCrack);
        }

        // ---- the retry hold through the game (q-crack-retry)

        [Test] public void ARetryAfterADeath_PlaysUnderTheFirstTrysHold()
        {
            var c = InOp2(1000); var g = GameOn(c);
            g.BeginRaidMark(Stamp(c), 9);
            Assert.AreEqual(-1, g.RaidHold, "the first try has no hold"); Assert.AreEqual(-1, g.SoloRaidRules(null).CrackHold);
            c.AddCrackdown(600); c.LoseRaid();   // the death banked its 600
            g.BeginRaidMark(Stamp(c), 9);
            Assert.AreEqual(1000, g.RaidHold);
            var r = g.SoloRaidRules(null);
            Assert.AreEqual(1600, r.CrackStart, "the meter keeps the dead try's points"); Assert.AreEqual(1000, r.CrackHold, "the patrols stay at the first try's");
        }

        [Test] public void ANewStep_HasNoHold()
        {
            var c = InOp2(1000); var g = GameOn(c);
            g.BeginRaidMark(Stamp(c), 9); c.LoseRaid();
            g.BeginRaidMark(Stamp(c), 9); Assert.AreEqual(1000, g.RaidHold);
            Assert.IsNull(Extract(c)); Assert.IsNull(c.LeaveRestStop());   // on to step 2, the Strike
            g.BeginRaidMark(Stamp(c), 9);
            Assert.AreEqual(-1, g.RaidHold);
        }

        [Test] public void AClimbRaid_HasNoHold()
        {
            var c = InOp2(1000); var g = GameOn(c);
            g.BeginRaidMark(OpStamp.None, 9); Assert.AreEqual(-1, g.RaidHold);
            Assert.AreEqual(-1, c.Progress.StepCrack, "and records none");
        }

        // ---- stops add nothing

        [Test] public void TheStops_AddNothing()
        {
            var c = InOp2(1000); Assert.IsNull(Extract(c));
            Assert.IsTrue(c.AtRestStop);
            c.Save.Bank = 500; c.Progress.CarriedArmor = 10;
            c.SafehouseRepair(20); c.SkipVow(); Assert.IsNull(c.QuitAtRestStop()); Assert.IsNull(c.StartOp(2)); Assert.IsNull(c.LeaveRestStop());
            Assert.AreEqual(1000, c.Save.Crackdown, "repair, vows, a quit, a resume and Continue move nothing");
        }
    }
}
