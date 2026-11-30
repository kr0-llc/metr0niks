using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // GDD-D158 (Accepted, kr0 2026-11-21): the game side of the op's Crackdown meter (HlGame.Ops). A mission's end meter becomes the op's
    // (BankCrackdown, first in OnExtracted and EndByDeath after EndDevRaid: extract, death and a quit through Abandon); a lost op starts it
    // over at 0 (LoseOp); a mission someone else ended keeps the op as it was at its start (KeepOpAfterRoomEnd: no loss, no meter); a free
    // raid in a climb room touches neither meter; PushPilot sends the op and its meter fresh from the save. EditMode, no scene.
    public sealed class HardlightCampaignCrackdownTests
    {
        static readonly RulesProfile P = RulesProfile.Default;
        GameObject root;

        [SetUp] public void BuildEveryKind() { Ops.BuildEverything(); Stops.ChapelOnly(); }
        [TearDown] public void Ship() { Ops.ResetBuilt(); Stops.ResetBuilt(); if (root != null) Object.DestroyImmediate(root); root = null; }

        HlGame GameOn(Campaign c) { root = new GameObject("game"); var g = root.AddComponent<HlGame>(); g.Campaign = c; return g; }

        // op 2 started (op 1 taken), its meter set: Convoy, ?, Strike, ?, Uplink
        static Campaign InOp2(int crack)
        {
            var c = new Campaign(CampaignSave.NewCampaign(7), P); c.Progress.Take(1);
            Assert.IsNull(c.StartOp(2, 77)); c.Progress.Crack = crack; return c;
        }
        static OpStamp Stamp(Campaign c) { var op = c.CurrentOp; return new OpStamp { OpId = op.Id, Step = c.Progress.Step, Kind = op.Route[c.Progress.Step], Alert = op.Alert }; }
        static OpStamp Stamp(int opId, int step) { var op = Ops.Get(opId); return new OpStamp { OpId = opId, Step = step, Kind = op.Route[step], Alert = op.Alert }; }
        static string Extract(Campaign c)
        {
            var op = c.CurrentOp;
            return c.CompleteRaid(new RaidResult { MaxArmor = 100f, ArmorEnd = 60f, Present = true, OpId = op.Id, OpStep = c.Progress.Step, Kind = op.Route[c.Progress.Step] });
        }
        static Raid Started(int start) => new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, P.With(q => q.CrackStart = start));

        // ---- which meter a raid ends into

        [Test] public void CrackOpFor_IsTheOp_TheClimb_OrNone()
        {
            Assert.AreEqual(2, HlGame.CrackOpFor(Stamp(2, 0), false)); Assert.AreEqual(2, HlGame.CrackOpFor(Stamp(2, 0), true), "a guest in an op room: the op's id");
            Assert.AreEqual(-1, HlGame.CrackOpFor(OpStamp.None, false), "a solo or hosted climb raid: the climb's clock");
            Assert.AreEqual(0, HlGame.CrackOpFor(OpStamp.None, true), "a guest in a climb room: a free raid touches neither");
        }

        // ---- a mission's end

        [Test] public void AnExtract_SetsTheOpsMeter_ToTheRaidsEnd_AndCarriesItToTheNextMission()
        {
            var c = InOp2(1000); var g = GameOn(c); g.BeginRaidMark(Stamp(c), 9);
            var r = Started(1000); r.CrackdownNoise(240);
            Assert.AreEqual(240, g.BankCrackdown(r), "the report's +N");
            Assert.AreEqual(1240, c.Progress.Crack);
            Assert.IsNull(Extract(c)); Assert.AreEqual(1240, c.Progress.Crack, "the stop keeps it");
            Assert.IsNull(c.LeaveRestStop());
            Assert.AreEqual(1240, g.SoloRaidRules(null).CrackStart, "the next mission starts where the last ended");
        }

        [Test] public void TheEndMeter_IsTheRoomsEnd_NotThisPilotsStartPlusGain()   // co-op: every pilot of the room's op takes the same end meter
        {
            var c = InOp2(500); var g = GameOn(c); g.BeginRaidMark(Stamp(c), 9);
            var r = Started(3000); r.CrackdownNoise(100);   // the room started at a partner's higher meter
            Assert.AreEqual(100, g.BankCrackdown(r));
            Assert.AreEqual(3100, c.Progress.Crack);
        }

        [Test] public void ADeath_LosesTheOp_AndItsMeter()
        {
            var c = InOp2(1000); var g = GameOn(c); var s = Stamp(c); g.BeginRaidMark(s, 9);
            var r = Started(1000); r.CrackdownNoise(600);
            Assert.AreEqual(600, g.BankCrackdown(r), "the report still shows the death's +N");
            Assert.AreEqual(OpAfter.CityMap, OpFlow.Lost(c, s));
            Assert.AreEqual(0, c.Progress.Crack, "a lost op starts over at 0"); Assert.AreEqual(0, c.Progress.Step);
            Assert.AreEqual(0, (g.SoloRaidRules(null) ?? c.Rules).CrackStart, "a null means the campaign's own rules: a meter of 0 adds nothing");
        }

        [Test] public void AForeignOpRaid_MovesNothing()   // EX-2: only a pilot whose own op is the room's op takes its meter
        {
            var c = InOp2(700); var g = GameOn(c); g.BeginRaidMark(Stamp(3, 0), 9);
            var r = Started(2000); r.CrackdownNoise(400);
            Assert.AreEqual(0, g.BankCrackdown(r)); Assert.AreEqual(700, c.Progress.Crack); Assert.AreEqual(0, c.Save.ClimbCrack);
            Assert.AreEqual(OpAfter.Garage, OpFlow.Lost(c, Stamp(3, 0)), "a death in another pilot's op");
            Assert.AreEqual(700, c.Progress.Crack, "never loses this pilot's own op"); Assert.IsTrue(c.Progress.InOp);
        }

        [Test] public void AClimbRaid_EndsIntoTheClimbsClock_AndLeavesTheOpAlone()
        {
            var c = InOp2(900); var g = GameOn(c); c.Save.Level = 3; g.BeginRaidMark(OpStamp.None, 9);
            var r = Started(0); r.CrackdownNoise(350);
            Assert.AreEqual(350, g.BankCrackdown(r));
            Assert.AreEqual(350, c.Save.ClimbCrack); Assert.AreEqual(900, c.Progress.Crack);
        }

        [Test] public void ARaidThatBanksNothing_KeepsNoMeter()   // EndDevRaid returns before BankCrackdown
        {
            var c = InOp2(1000); var g = GameOn(c); c.Save.Dev = true; g.BeginRaidMark(Stamp(c), 9);
            var r = Started(1000); r.CrackdownNoise(300);
            Assert.IsTrue(g.EndBankingNothing(r, false, false));
            Assert.AreEqual(1000, c.Progress.Crack);
        }

        // ---- co-op endings someone else caused (GDD-D158 (4), EX-1)

        [Test] public void AMissionSomeoneElseEnded_KeepsTheOpAsAtItsStart_NoLossNoMeter()   // NetEnded (the host left), and RoomEndedWithoutMe with no recorded result
        {
            var c = InOp2(1000); var g = GameOn(c); g.BeginRaidMark(Stamp(c), 9); int deaths = c.Save.Records.Deaths, run = c.Progress.Run;
            g.KeepOpAfterRoomEnd();
            Assert.IsFalse(c.Save.InRaid, "the mark clears: a restart is no crash");
            Assert.IsFalse(c.ResolveInterrupted());
            Assert.AreEqual(1000, c.Progress.Crack, "no meter"); Assert.AreEqual(0, c.Progress.Step); Assert.AreEqual(run, c.Progress.Run, "no loss");
            Assert.AreEqual(deaths, c.Save.Records.Deaths, "no death");
        }

        [Test] public void TheQuitterOrCrasher_LosesTheirOwnOp()
        {
            var c = InOp2(1000); var g = GameOn(c); g.BeginRaidMark(Stamp(c), 9); int run = c.Progress.Run;
            var after = new Campaign(c.Save, P);   // the game died here; the next start resolves the left raid
            Assert.IsTrue(after.ResolveInterrupted());
            Assert.AreEqual(0, after.Progress.Crack); Assert.AreEqual(run + 1, after.Progress.Run, "a crash loses this pilot's own op");
        }

        [Test] public void AFreeRaid_NeverLosesTheGuestsOp()   // a guest in a climb room: stamped as the climb, its death is the climb's
        {
            var c = InOp2(1000); var g = GameOn(c); c.Save.Level = 2; g.BeginRaidMark(OpStamp.None, 9); int run = c.Progress.Run;
            Assert.AreEqual(OpAfter.Garage, OpFlow.Lost(c, OpStamp.None));
            Assert.IsTrue(c.Progress.InOp); Assert.AreEqual(1000, c.Progress.Crack); Assert.AreEqual(run, c.Progress.Run);
            g.BeginRaidMark(OpStamp.None, 9);
            Assert.IsTrue(new Campaign(c.Save, P).ResolveInterrupted());
            Assert.AreEqual(1000, c.Progress.Crack, "nor its crash");
        }

        // ---- PushPilot's payload (EX-2)

        [Test] public void PilotCrack_SendsTheOpAndItsMeter_FreshAfterABank()
        {
            var c = InOp2(400); var g = GameOn(c);
            HlGame.PilotCrack(c, out int op, out int crack); Assert.AreEqual(2, op); Assert.AreEqual(400, crack);
            g.BeginRaidMark(Stamp(c), 9);
            var r = Started(400); r.CrackdownNoise(800); g.BankCrackdown(r);
            HlGame.PilotCrack(c, out op, out crack); Assert.AreEqual(2, op); Assert.AreEqual(1200, crack, "the next lobby push carries the new meter");
            Assert.IsNull(Extract(c), "the mission ends (the raid mark clears) before the pilot can leave the op");
            Assert.IsNull(c.LeaveOp());
            HlGame.PilotCrack(c, out op, out crack); Assert.AreEqual(0, op); Assert.AreEqual(0, crack, "no op, no meter");
            HlGame.PilotCrack(null, out op, out crack); Assert.AreEqual(0, op);
        }

        // ---- a drop or a crash takes the host's recorded result (GDD-D158 round 4; exploit-hunter EX-1, EX-2; review 1, 2)

        static Campaign CutOff(Campaign c, int op, int step) { c.BeginRaid(9, op, step); c.MarkCoopRaid(); Assert.IsFalse(c.ResolveInterrupted(true), "held"); return c; }

        [Test] public void AGuestWhoUnplugged_ThenRejoinsAfterAWipe_LosesTheOp()   // EX-1: no dodging the wipe
        {
            var c = InOp2(900); Assert.IsNull(Extract(c)); Assert.IsNull(c.LeaveRestStop());   // own op 2 at the Strike, step 2
            CutOff(c, 2, 2); int run = c.Progress.Run, deaths = c.Save.Records.Deaths;
            Assert.IsTrue(OpFlow.RoomEnd(c, Hardlight.Netplay.NetHost.EndLost, 2, 2, 0, out var note));
            Assert.AreEqual(0, c.Progress.Step, "the op is lost"); Assert.AreEqual(run + 1, c.Progress.Run); Assert.AreEqual(0, c.Progress.Crack);
            Assert.AreEqual(deaths + 1, c.Save.Records.Deaths); Assert.IsFalse(c.Save.InRaid); Assert.IsFalse(c.CoopEndPending);
            StringAssert.Contains("op is lost", note);
        }

        [Test] public void AGuestWhoCrashed_WhileTheTeamExtracted_CountsAsExtracted_AndBanksNothing()   // review 2, EX-2: GDD-D158 (4) and D136
        {
            var c = InOp2(900); CutOff(c, 2, 0); int bank = c.Save.Bank, deaths = c.Save.Records.Deaths;
            Assert.IsTrue(OpFlow.RoomEnd(c, Hardlight.Netplay.NetHost.EndExtracted, 2, 0, 0, out var note));
            Assert.AreEqual(1, c.Progress.Step, "the op moves on to its stop"); Assert.IsTrue(c.Progress.InOp);
            Assert.AreEqual(bank, c.Save.Bank, "down at the extract: nothing banked"); Assert.AreEqual(deaths, c.Save.Records.Deaths, "no death");
            Assert.AreEqual(900, c.Progress.Crack); Assert.IsFalse(c.Save.InRaid); Assert.IsNotNull(note);
        }

        // ---- GDD-D208 (EX-5/GF-5), S1 review minor 1: First Light's LIBERATED extract resets the op's meter through the real end paths

        // A Liberation (op 1's First Light) played to LIBERATED and extracted (the HardlightLiberationTests dev path: frozen, god, jumped to wave 5).
        static Raid LiberatedAndExtracted(int crack)
        {
            var r = new Raid(RaidSpec.Liberation(1), 77, 1); r.Dev.God = true; r.Dev.Freeze = true;
            r.DevLibCamBreak(); r.DevLibJump(5); r.DevLibFill(1f); r.DevCrackdown(crack);   // GDD-D214: the cameras down, so the end is LIBERATED
            for (int t = 0; t < 120 * 60 && !r.Liberated; t++) { r.Step(new PilotInput[1]); r.Events.Clear(); if (t % 60 == 0) foreach (var e in r.Enemies.ToArray()) if (e.Alive && !e.Dropping) r.DevKill(e); }
            Assert.IsTrue(r.Liberated, "LIBERATED");
            var go = new PilotInput[1]; go[0].Buttons = PilotInput.Extract;
            for (int t = 0; t < 6 && r.State == RaidState.Playing; t++) r.Step(go);
            Assert.AreEqual(RaidState.Extracted, r.State); return r;
        }

        [Test] public void FirstLightsExtract_BankCrackdown_ResetsTheOpsMeterToZero()
        {
            var c = new Campaign(CampaignSave.NewCampaign(7), P); Assert.IsNull(c.StartOp(1, 77)); c.Progress.Crack = 400;
            var g = GameOn(c); g.BeginRaidMark(Stamp(c), 9);
            var r = LiberatedAndExtracted(3000);
            g.BankCrackdown(r);
            Assert.IsTrue(g.LastCrackReset, "the report stamps CRACKDOWN RESET (GF-3)");
            Assert.AreEqual(0, c.Progress.Crack); Assert.IsNull(Extract(c)); Assert.AreEqual(0, c.CrackNow, "the stop and the Uplink raid start fresh");
        }

        [Test] public void AGuestOnAnotherOp_TakesNoReset_AndGetsNoStamp()   // review minor 1: the stamp follows this pilot's meter
        {
            var c = InOp2(700); var g = GameOn(c); g.BeginRaidMark(Stamp(1, 0), 9);   // the room plays the host's First Light; this pilot's op is 2
            g.BankCrackdown(LiberatedAndExtracted(3000));
            Assert.IsFalse(g.LastCrackReset); Assert.AreEqual(700, c.Progress.Crack);
        }

        [Test] public void FirstLightsExtract_ForAPilotCutOff_ResetsTheOpsMeterToo()   // OpFlow.RoomEnd, the co-op stay-on path
        {
            var c = new Campaign(CampaignSave.NewCampaign(7), P); Assert.IsNull(c.StartOp(1, 77)); c.Progress.Crack = 400;
            CutOff(c, 1, 0);
            Assert.IsTrue(OpFlow.RoomEnd(c, Hardlight.Netplay.NetHost.EndExtracted, 1, 0, 2500, out _));
            Assert.AreEqual(1, c.Progress.Step, "on to the stop"); Assert.AreEqual(0, c.Progress.Crack);
        }

        [Test] public void AResultForAnotherRaid_ChangesNothing()
        {
            var c = InOp2(900); CutOff(c, 2, 0);
            Assert.IsFalse(OpFlow.RoomEnd(c, Hardlight.Netplay.NetHost.EndLost, 2, 2, 0, out _), "another step");
            Assert.IsFalse(OpFlow.RoomEnd(c, Hardlight.Netplay.NetHost.EndLost, 3, 0, 0, out _), "another op");
            Assert.IsFalse(OpFlow.RoomEnd(c, Hardlight.Netplay.NetHost.EndLost, 0, 0, 0, out _), "a climb room");
            Assert.IsFalse(OpFlow.RoomEnd(c, Hardlight.Netplay.NetHost.EndNone, 2, 0, 0, out _), "no result");
            Assert.IsTrue(c.CoopEndPending, "still held"); Assert.AreEqual(0, c.Progress.Step);
            var none = InOp2(0); Assert.IsFalse(OpFlow.RoomEnd(none, Hardlight.Netplay.NetHost.EndLost, 2, 0, 0, out _), "no mark at all");
        }

        [Test] public void AWipeInAnotherPilotsOp_IsADeath_ThatKeepsTheGuestsOwnOp()
        {
            var c = InOp2(900); CutOff(c, 3, 0); int deaths = c.Save.Records.Deaths;
            Assert.IsTrue(OpFlow.RoomEnd(c, Hardlight.Netplay.NetHost.EndLost, 3, 0, 0, out _));
            Assert.AreEqual(deaths + 1, c.Save.Records.Deaths); Assert.IsTrue(c.Progress.InOp); Assert.AreEqual(900, c.Progress.Crack);
        }

        [Test] public void AClimbRoom_LostIsTheClimbsDeath_AndAnExtractBanksNothing()   // a free raid never loses the guest's op
        {
            var c = InOp2(900); c.Save.Level = 3; c.Save.Highest = 3; CutOff(c, -1, 0);
            Assert.IsTrue(OpFlow.RoomEnd(c, Hardlight.Netplay.NetHost.EndLost, 0, 0, 0, out _));
            Assert.AreEqual(RulesProfile.Default.DeathResetLevel, c.Save.Level); Assert.IsTrue(c.Progress.InOp); Assert.AreEqual(900, c.Progress.Crack);
            c.Save.Level = 3; int bank = c.Save.Bank; CutOff(c, -1, 0);
            Assert.IsTrue(OpFlow.RoomEnd(c, Hardlight.Netplay.NetHost.EndExtracted, 0, 0, 0, out _));
            Assert.AreEqual(3, c.Save.Level); Assert.AreEqual(bank, c.Save.Bank); Assert.IsFalse(c.Save.InRaid);
        }

        [Test] public void ACutOffExtract_TakesTheRoomsEndMeter()   // review round 2 item 1: unplugging before the extract never dodges the gain
        {
            var c = InOp2(900); CutOff(c, 2, 0);
            Assert.IsTrue(OpFlow.RoomEnd(c, Hardlight.Netplay.NetHost.EndExtracted, 2, 0, 1700, out _));
            Assert.AreEqual(1700, c.Progress.Crack, "the room's end meter, as for a pilot who stayed"); Assert.AreEqual(1, c.Progress.Step);
            var low = InOp2(2000); CutOff(low, 2, 0);
            Assert.IsTrue(OpFlow.RoomEnd(low, Hardlight.Netplay.NetHost.EndExtracted, 2, 0, 1200, out _));
            Assert.AreEqual(2000, low.Progress.Crack, "never lower (EX-3)");
            var foreign = InOp2(500); CutOff(foreign, 3, 0);
            Assert.IsTrue(OpFlow.RoomEnd(foreign, Hardlight.Netplay.NetHost.EndExtracted, 3, 0, 4000, out _));
            Assert.AreEqual(500, foreign.Progress.Crack, "another pilot's op never moves this one's meter");
        }

        [Test] public void AHeldMark_IsResolvedAsLost_ByAPickOrLeavingTheOp()   // review round 2 item 3: it never blocks the city map
        {
            var c = InOp2(900); var g = GameOn(c); CutOff(c, 2, 0); int run = c.Progress.Run;
            Assert.IsNull(g.LeaveCurrentOp(), "leaving works with a held mark");
            Assert.IsFalse(c.Save.InRaid); Assert.IsFalse(c.Progress.InOp); StringAssert.Contains("counts as lost", g.Toast);
            Assert.IsFalse(g.ResolveHeldCoop(), "nothing left to resolve");
            var d = InOp2(900); var g2 = GameOn(d); CutOff(d, 2, 0);
            Assert.IsTrue(g2.ResolveHeldCoop()); Assert.AreEqual(run + 1, d.Progress.Run, "resolved as the crash rule: the op is lost");
        }

        [Test] public void KeepOpAfterRoomEnd_ClearsBothMarks()
        {
            var c = InOp2(900); var g = GameOn(c); CutOff(c, 2, 0);
            g.KeepOpAfterRoomEnd();
            Assert.IsFalse(c.Save.InRaid); Assert.IsFalse(c.Save.InRaidCoop); Assert.IsFalse(c.CoopEndPending); Assert.AreEqual(900, c.Progress.Crack);
        }

        [Test] public void TheGame_AppliesTheHostsResult_AndSaysSo()
        {
            var c = InOp2(900); var g = GameOn(c); CutOff(c, 2, 0);
            Assert.IsTrue(g.ApplyRoomEnd(Hardlight.Netplay.NetHost.EndLost, 2, 0));
            Assert.AreEqual(0, c.Progress.Step); Assert.IsFalse(c.Save.InRaid); StringAssert.Contains("cut off", g.Toast);
            Assert.IsFalse(g.ApplyRoomEnd(Hardlight.Netplay.NetHost.EndLost, 2, 0), "once: the mark is gone");
        }

        // ---- stops add nothing

        [Test] public void TheStops_AddNothing()
        {
            var c = InOp2(1000); Assert.IsNull(Extract(c));
            Assert.IsTrue(c.AtRestStop);
            c.Save.Bank = 500; c.Progress.CarriedArmor = 10;
            c.SafehouseRepair(20); c.SkipVow(); Assert.IsNull(c.QuitAtRestStop()); Assert.IsNull(c.StartOp(2)); Assert.IsNull(c.LeaveRestStop());
            Assert.AreEqual(1000, c.Progress.Crack, "repair, vows, a quit, a resume and Continue move nothing");
        }
    }
}
