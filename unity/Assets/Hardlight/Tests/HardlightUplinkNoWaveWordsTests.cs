using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D228 (5) (Accepted, kr0 2026-11-30): in an Uplink raid no HUD toast, breather strip, Netsight header, mission report or death card says
    // "wave". A scripted Uplink run (god on, the relays spliced by hand, the hack, the boss killed by the dev hook) reads every word source the
    // views use, tick by tick. The Krew's comms lines are the juicer's (HardlightKrewCommsTests).
    public class HardlightUplinkNoWaveWordsTests
    {
        // GDD-D265: these tests pin the charge and the Extract prompt; the quiet Uplink ending has its own class (HardlightUplinkEndTests).
        [SetUp] public void OldUplinkEnd() => Raid.QuietUplinkEnd = false;
        [TearDown] public void QuietUplinkEndBack() => Raid.QuietUplinkEnd = true;

        const int Hz = FixedClock.Hz;
        const byte God = DevOps.Set | DevOps.God;

        static Raid Uplink(int alert = 1) => new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, alert);

        static void NoWave(string s, string where)
        {
            if (s == null) return;
            StringAssert.DoesNotContain("wave", s.ToLowerInvariant(), where + ": \"" + s + "\"");
        }

        static void Words(Raid r, List<HlEvent> ev, string at)
        {
            foreach (var e in ev) NoWave(ObjectiveStrip.Toast(r, e, out _), at + " toast " + e.Type);
            NoWave(ObjectiveStrip.Line(r), at + " strip");
            NoWave(HudText.WaveLine(r), at + " top line (the Netsight header's too)");
            NoWave(NetsightView.Title(r), at + " Netsight header");
            Assert.IsFalse(LoopHud.BreatherShows(r, false), at + ": no breather strip");
            foreach (var e in ev)
            {
                if (e.Type == HlEv.WaveStart) NoWave(HudText.WaveToast(e.A, r.Rules.Waves.Length), at);
                Assert.AreNotEqual(HlEv.WaveStart, e.Type, at + ": no WaveStart"); Assert.AreNotEqual(HlEv.WaveCleared, e.Type, at + ": no WaveCleared");
            }
        }

        static void Run(Raid r, int ticks, string at, bool use = false)
        {
            var ev = new List<HlEvent>();
            for (int t = 0; t < ticks && r.State == RaidState.Playing; t++)
            {
                var inp = RaidFixtures.Idle(r.Mechs[0]).WithDev(God, 0, 0);
                if (use) inp = inp.WithUse(true);
                if (r.Choosing) inp.Buttons |= PilotInput.Extract;
                r.Step(new[] { inp });
                ev.Clear(); ev.AddRange(r.Events); r.Events.Clear();
                if (t % 15 == 0 || ev.Count > 0) Words(r, ev, at + " t" + r.Tick);
            }
        }

        [Test]
        public void AScriptedUplinkRun_SaysNoWave_FromTheDropToTheExtract()
        {
            var r = Uplink();
            Run(r, 40 * Hz, "the drop");
            for (int i = 0; i < r.RelaysPlaced; i++) { r.DevSpliceRelay(i, 0); Run(r, 10 * Hz, "splice " + (i + 1)); }
            r.DevTeleport(r.Mechs[0], r.ExtractX, r.ExtractZ);
            for (int k = 0; k < 240 && r.State == RaidState.Playing; k++) { r.DevTeleport(r.Mechs[0], r.ExtractX, r.ExtractZ); Run(r, Hz, "the boss", use: true); r.DevKillAll(); }
            Assert.AreEqual(RaidState.Extracted, r.State);
            var snap = ReportScreen.Snapshot(r, 0);
            Assert.IsTrue(snap.Uplink); Assert.AreEqual(5, snap.Stage);
        }

        [Test]
        public void ASpliceResponse_ToastsRESPONSE_INBOUND()
        {
            var r = Uplink(); Run(r, 2, "drop");
            var e = new HlEvent { Type = HlEv.SpliceResponse, A = 2, B = 0 };
            Assert.AreEqual(ObjectiveStrip.ResponseInbound, ObjectiveStrip.Toast(r, e, out bool own)); Assert.IsTrue(own);
        }

        [Test]
        public void TheDeathCard_SaysTheStage_RelayNOf3_TheHack_TheBossByKind()
        {
            Assert.AreEqual("YOU REACHED RELAY 1 OF 3", PlayerWords.DestroyedReachedStage(1, 3));
            Assert.AreEqual("YOU REACHED RELAY 3 OF 3", PlayerWords.DestroyedReachedStage(3, 3));
            Assert.AreEqual("YOU REACHED THE HACK", PlayerWords.DestroyedReachedStage(4, 3));
            Assert.AreEqual("YOU REACHED THE JUGGERNAUT", PlayerWords.DestroyedReachedStage(5, 3), "the boss by its kind: never a bare BOSS");
            Assert.AreEqual("YOU REACHED THE WARDEN", PlayerWords.DestroyedReachedStage(5, 3, "WARDEN"));
            Assert.AreEqual("YOU REACHED THE HACK", PlayerWords.DestroyedReachedStage(1, 0), "a map with no relay");
        }

        [Test]
        public void ADeathInAnUplinkRaid_ReadsByStage_InTheReport()
        {
            var r = Uplink(); Run(r, 2, "drop");
            r.DevSpliceRelay(0, 0); Run(r, 2, "splice 1");
            r.Mechs[0].Armor = 0; r.Mechs[0].Dead = true; r.Step(new PilotInput[1]);
            Assume.That(r.State, Is.EqualTo(RaidState.Lost));
            var snap = ReportScreen.Snapshot(r, 0);
            var lines = ReportScreen.DestroyedLines(snap, r.LevelNo, snap.Wave, 0);
            Assert.AreEqual("YOU REACHED RELAY 2 OF " + r.RelaysPlaced, lines.reached);
            NoWave(lines.lost, "lost"); NoWave(lines.kept, "kept");
        }

        [Test]
        public void ThePodLine_InTheBossStage_SaysWhenThePodsGo_WithNoWave()
        {
            var r = Uplink(); Run(r, 2, "drop");
            r.DevSetStage(r.Rules.Waves.Length); r.Breather = 0;
            r.Pods.Add(new Pod { Id = 77, X = r.Mechs[0].X + 10f, Y = r.Mechs[0].Y, Z = r.Mechs[0].Z, Landed = true });
            Assert.IsTrue(PodWatch.Expiring(r), "the boss stage's pods go with the charge");
            var line = PodWatch.Line(r);
            StringAssert.Contains("expire", line); NoWave(line, "the pod line");
        }

        [Test]
        public void TheReviveLines_WithTheRuleOn_SayTheNextSplice_NeverAWave()
        {
            var r = new Raid(HlTune.Seed, 2, true, HlTune.Seed, null, null, 1, null, RulesProfile.Default.With(p => p.ReviveAtClear = true));
            r.Step(new PilotInput[2]); r.Events.Clear();
            var when = ReviveText.When(r);
            Assert.AreEqual(ReviveWhen.Splice, when, "an Uplink raid revives at a splice");
            NoWave(ReviveText.Next(when, 40, 12), "the down banner"); NoWave(ReviveText.Card(when, 40, 12), "the partner card");
            NoWave(ReviveText.Banner("DZ33", when, 40, 12), "the banner");
            r.DevSpliceRelays(); Assert.AreEqual(ReviveWhen.Never, ReviveText.When(r), "no splice left: no revive");
        }
    }
}
