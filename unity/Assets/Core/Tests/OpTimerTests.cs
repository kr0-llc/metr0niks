using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // GDD-D234 (kr0 2026-12-01 00:05Z, "whole op timer"): the Alert Level panel's timer runs across the whole op, Risk of Rain 2 style.
    // OpProgress.OpTicks banks each finished mission's Raid.Tick (Campaign.EndOpTime, called with EndCrack); the ? stop's screen does not
    // count (mission time only). It starts over with every new run of the op: a fresh start, a lost op, a won op. Save 15, code 20.
    // Engine-free, one rule per test.
    public class OpTimerTests
    {
        static readonly RulesProfile P = RulesProfile.Default;
        const int Min = 60 * 60;   // one minute of sim ticks (FixedClock.Hz 60)

        [SetUp] public void BuildEveryKind() { Ops.BuildEverything(); Stops.ChapelOnly(); }
        [TearDown] public void ShipTheTables() { Ops.ResetBuilt(); Stops.ResetBuilt(); }

        static Campaign Fresh() => new Campaign(CampaignSave.NewCampaign(7), P);
        static string Extract(Campaign c)
        {
            var op = c.CurrentOp;
            return c.CompleteRaid(new RaidResult { MaxArmor = 100f, ArmorEnd = 60f, Present = true, OpId = op.Id, OpStep = c.Progress.Step, Kind = op.Route[c.Progress.Step] });
        }
        // a mission of this pilot's op played for this long (the Runtime's BankCrackdown banks it before the extract or the loss)
        static void Played(Campaign c, int ticks) => Assert.IsTrue(c.EndOpTime(c.Progress.Op, ticks));
        // op 1 (Liberation, ?, Uplink): First Light played and extracted, the ? stop left; now at the Uplink raid
        static Campaign AtOp1Uplink(int libTicks)
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(1));
            Played(c, libTicks); Assert.IsNull(Extract(c)); Assert.IsNull(c.LeaveRestStop());
            Assert.AreEqual(StepKind.Uplink, c.CurrentStep); return c;
        }

        [Test] public void TheTimer_TicksAtTheSimsRate()
        {
            Assert.AreEqual(60, FixedClock.Hz);
            var p = OpProgress.Fresh(); p.OpTicks = 90; Assert.AreEqual(1.5, p.OpSeconds, 1e-9);
        }

        [Test] public void AFreshOp_StartsTheTimerAtZero()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(1));
            Assert.AreEqual(0, c.Progress.OpTicks); Assert.AreEqual(0, c.OpTicksFor(1));
        }

        [Test] public void EachMissionsTime_IsBankedIntoTheOp_AcrossTheStop()
        {
            var c = AtOp1Uplink(5 * Min);
            Assert.AreEqual(5 * Min, c.Progress.OpTicks, "the Liberation's time carries past the ? stop into the Uplink raid");
            Played(c, 2 * Min); Assert.AreEqual(7 * Min, c.Progress.OpTicks);
        }

        [Test] public void TheStop_AddsNoTime()   // mission time only, like Risk of Rain 2's timer pausing between stages
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(1)); Played(c, 3 * Min); Assert.IsNull(Extract(c));
            Assert.AreEqual(3 * Min, c.Progress.OpTicks, "at the stop");
            Assert.IsNull(c.SkipVow()); Assert.IsNull(c.LeaveRestStop());
            Assert.AreEqual(3 * Min, c.Progress.OpTicks, "walking on from the stop");
        }

        [Test] public void TheNextMissionsRules_CarryTheBankedTime()
        {
            var c = AtOp1Uplink(4 * Min);
            Assert.AreEqual(4 * Min, c.StopRules(P).OpTicksStart);
            Assert.AreEqual(0, Fresh().StopRules(P).OpTicksStart, "no op: no banked time");
        }

        [Test] public void EndOpTime_BanksOnlyThisPilotsOwnOp()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(1));
            Assert.IsFalse(c.EndOpTime(2, Min), "another pilot's op"); Assert.IsFalse(c.EndOpTime(-1, Min), "a climb raid"); Assert.IsFalse(c.EndOpTime(0, Min));
            Assert.AreEqual(0, c.Progress.OpTicks);
            Assert.AreEqual(0, c.OpTicksFor(2)); Assert.AreEqual(0, c.OpTicksFor(-1));
            var free = Fresh(); Assert.IsFalse(free.EndOpTime(1, Min), "not in an op");
        }

        [Test] public void ALostOp_StartsTheTimerOver()   // kr0 2026-11-30: a lost mission loses the op run
        {
            var c = AtOp1Uplink(6 * Min);
            c.BeginRaid(9, 1, c.Progress.Step); Played(c, Min); c.LoseOp();
            Assert.AreEqual(0, c.Progress.Step); Assert.AreEqual(0, c.Progress.OpTicks); Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void AWonOp_ClearsTheTimer()
        {
            var c = AtOp1Uplink(6 * Min); Played(c, Min); Assert.IsNull(Extract(c));   // the Uplink raid takes the op
            Assert.IsFalse(c.Progress.InOp); Assert.AreEqual(0, c.Progress.OpTicks); Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void ANewRunOfTheOp_StartsTheTimerOver()
        {
            var c = AtOp1Uplink(6 * Min);
            Assert.IsNull(c.LeaveOp()); Assert.AreEqual(0, c.Progress.OpTicks, "left");
            Assert.IsNull(c.StartOp(1)); Assert.AreEqual(0, c.Progress.OpTicks, "started again");
        }

        [Test] public void AQuitAtTheStop_KeepsTheTimer()   // a resume of the op in progress is not a new run
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(1)); Played(c, 2 * Min); Assert.IsNull(Extract(c));
            Assert.IsNull(c.StartOp(1)); Assert.AreEqual(2 * Min, c.Progress.OpTicks);
        }

        [Test] public void TheTimer_IsRangeChecked()
        {
            var c = AtOp1Uplink(Min);
            c.Progress.OpTicks = -1; StringAssert.Contains("op timer", c.Save.Validate(P));
            c.Progress.OpTicks = OpProgress.MaxOpTicks + 1; StringAssert.Contains("op timer", c.Save.Validate(P));
            var idle = Fresh(); idle.Progress.OpTicks = 5; StringAssert.Contains("op timer", idle.Save.Validate(P), "no op timer outside an op");
        }

        [Test] public void TheTimer_ClampsAtTheGuard()
        {
            var c = AtOp1Uplink(Min); c.Progress.OpTicks = OpProgress.MaxOpTicks - 10;
            Played(c, 1000); Assert.AreEqual(OpProgress.MaxOpTicks, c.Progress.OpTicks);
        }

        // ---- the code (version 20); the save's JSON (version 15) is in OpTimerSaveTests (JsonUtility: the Unity tier)

        [Test] public void TheCode_RoundTripsTheTimer()
        {
            var c = AtOp1Uplink(5 * Min + 17);
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(c.Save), P, out var back));
            Assert.AreEqual(5 * Min + 17, back.OpState.OpTicks);
        }

        [Test] public void AVersion19Code_ReadsWithTheTimerAtZero()
        {
            var c = AtOp1Uplink(5 * Min);
            var code = CampaignCode.Encode(c.Save);
            var b64 = code.Substring(CampaignCode.Prefix.Length).Replace('-', '+').Replace('_', '/'); b64 = b64.PadRight((b64.Length + 3) / 4 * 4, '=');
            var body = new System.Collections.Generic.List<byte>(System.Convert.FromBase64String(b64));
            body.RemoveRange(body.Count - 4 - CampaignCode.OpTimeBytes, 4 + CampaignCode.OpTimeBytes);   // the checksum and the version 20 timer
            body[0] = 19;
            uint h = 2166136261u; foreach (var x in body) { h ^= x; h *= 16777619u; }
            for (int i = 0; i < 4; i++) body.Add((byte)(h >> (8 * i)));
            var old = CampaignCode.Prefix + System.Convert.ToBase64String(body.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            Assert.IsNull(CampaignCode.Decode(old, P, out var s));
            Assert.AreEqual(0, s.OpState.OpTicks); Assert.IsTrue(s.OpState.InOp); Assert.AreEqual(c.Progress.Step, s.OpState.Step);
        }
    }
}
