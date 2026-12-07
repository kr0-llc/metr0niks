using System;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D265 (kr0 accepted 2026-12-07, report 5e11fbab, "risk of rain 2"): the quiet Uplink ending. The boss down, nothing lands; the Alert Level climbs on;
    // the team leaves by holding E at the Uplink (ExtractHold 3 s, no kill count), then a shared 5 s countdown. No charge, no prompt, Enter does nothing.
    // One rule per test.
    public class HardlightUplinkEndTests
    {
        const int Hz = FixedClock.Hz;

        static PilotInput In(Mech m, bool use = false, byte buttons = 0)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            var p = PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, buttons);
            return use ? p.WithUse(true) : p;
        }

        static void Run(Raid r, int ticks, bool[] use = null, byte buttons = 0)
        {
            for (int t = 0; t < ticks && r.State == RaidState.Playing; t++)
            {
                var f = new PilotInput[r.Mechs.Count];
                for (int i = 0; i < f.Length; i++) f[i] = In(r.Mechs[i], use != null && i < use.Length && use[i], buttons);
                r.Step(f);
            }
        }

        static bool[] All(int n, bool v = true) { var a = new bool[n]; for (int i = 0; i < n; i++) a[i] = v; return a; }

        // The boss landed and killed: the raid is Secure, the pilots at the terminal.
        static Raid Secured(int players = 1)
        {
            Assert.IsTrue(Raid.QuietUplinkEnd);
            var r = HardlightExtractTests.Activated(players);
            Assert.IsTrue(r.Responses, "the default raid is an Uplink");
            Run(r, HardlightExtractTests.Staged + 10);
            Enemy boss = null; foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Boss) boss = e;
            Assert.IsNotNull(boss, "the boss landed");
            r.DevKill(boss);
            for (int i = 0; i < players; i++) r.DevTeleport(r.Mechs[i], r.ExtractX + i * 2, r.ExtractZ);
            Assert.AreEqual(ExtractPhase.Secure, r.Phase);
            r.Events.Clear();
            return r;
        }

        [Test]
        public void InAnUplinkRaid_TheBossFightCharges_Nothing()
        {
            var r = HardlightExtractTests.Activated();
            Run(r, HardlightExtractTests.Staged + 20 * Hz);
            Assert.AreEqual(0f, r.Charge); Assert.IsFalse(r.Charging); Assert.IsFalse(r.ChargedHold);
            Assert.IsFalse(r.Events.Exists(e => e.Type == HlEv.ChargeStart));
        }

        [Test]
        public void TheBossDown_NothingLandsFromThen_TheZoneStaysAsAMarker()
        {
            var r = Secured();
            Assert.IsTrue(r.Events.Count == 0 || !r.Events.Exists(e => e.Type == HlEv.EnemySpawn));
            int spawns = 0;
            for (int t = 0; t < 90 * Hz; t++) { Run(r, 1); foreach (var e in r.Events) if (e.Type == HlEv.EnemySpawn) spawns++; r.Events.Clear(); }
            Assert.AreEqual(0, spawns, "no stream, trickle, response, pod or patrol");
            Assert.AreEqual(0, r.Queue.Count); Assert.AreEqual(0, r.PodsDue);
            Assert.AreEqual(r.ZoneFull, r.ZoneR, 1e-4f, "the ring stays");
            Assert.AreEqual(ExtractPhase.Secure, r.Phase, "nothing extracts on its own");
            Assert.AreEqual(RaidState.Playing, r.State);
        }

        [Test]
        public void TheAlertLevel_KeepsClimbing_WithNothingLanding()
        {
            var r = Secured();
            float was = r.CrackdownPts;
            Run(r, 10 * Hz);
            Assert.Greater(r.CrackdownPts, was);
            Assert.IsTrue(r.BossFightUp, "no patrol joins");
        }

        [Test]
        public void HoldingE_ThreeSeconds_StartsTheCountdown_ThenEveryoneExtracts()
        {
            var r = Secured();
            Assert.IsTrue(r.ExtractArmed);
            Run(r, (int)(HlTune.ExtractHold * Hz) - 2, All(1));
            Assert.AreEqual(-1, r.ExtractLingerAt, "not yet");
            Run(r, 4, All(1));
            Assert.Greater(r.ExtractLingerAt, 0, "the countdown runs");
            Assert.AreEqual(HlTune.ExtractLinger, r.ExtractLingerLeft, 0.1f);
            Run(r, (int)(HlTune.ExtractLinger * Hz) - 5);
            Assert.AreEqual(RaidState.Playing, r.State, "not cancellable, not early");
            Run(r, 10);
            Assert.AreEqual(RaidState.Extracted, r.State);
        }

        [Test]
        public void ALetGo_KeepsTheProgress()
        {
            var r = Secured();
            Run(r, Hz, All(1)); float kept = r.ExtractHoldFill;
            Assert.Greater(kept, 0.2f);
            Run(r, Hz);
            Assert.AreEqual(kept, r.ExtractHoldFill, 1e-4f);
            Run(r, (int)((HlTune.ExtractHold - 1f) * Hz) + 2, All(1));
            Assert.Greater(r.ExtractLingerAt, 0);
        }

        [Test]
        public void EnterDoesNothing_AndNoPromptOpens()
        {
            var r = Secured();
            Run(r, 30 * Hz, null, 0);
            Run(r, 10, null, PilotInput.Extract);
            Assert.IsFalse(r.Choosing); Assert.AreEqual(RaidState.Playing, r.State);
        }

        [Test]
        public void OutOfReach_TheHoldDoesNothing()
        {
            var r = Secured();
            var w = r.Level.Route[r.Level.Route.Length - 4]; r.DevTeleport(r.Mechs[0], w[0], w[2]);
            Assert.IsFalse(r.InReach(r.Mechs[0]));
            Run(r, 5 * Hz, All(1));
            Assert.AreEqual(0f, r.ExtractHoldFill); Assert.AreEqual(-1, r.ExtractLingerAt);
        }

        [Test]
        public void CoOp_OneHold_ExtractsTheTeam_ADownPilotBanksNothing()
        {
            var r = Secured(2);
            r.Mechs[0].Scrap = 10; r.Mechs[1].Scrap = 7;
            r.Dev.God = false; r.Mechs[1].Dead = true;
            Run(r, (int)(HlTune.ExtractHold * Hz) + 2, new[] { true, false });
            Assert.Greater(r.ExtractLingerAt, 0);
            Run(r, (int)(HlTune.ExtractLinger * Hz) + 5);
            Assert.AreEqual(RaidState.Extracted, r.State);
            Assert.AreEqual(r.Mechs[0].Scrap, r.Banked, "the down pilot banks nothing (GDD-D136)"); Assert.Greater(r.Mechs[1].Scrap, 0);
        }

        [Test]
        public void TwoMachines_EndTheSame()
        {
            ulong H()
            {
                var r = Secured(2);
                Run(r, Hz, new[] { false, true }); Run(r, 3 * Hz, new[] { true, false });
                return r.StateHash();
            }
            Assert.AreEqual(H(), H());
        }
    }
}
