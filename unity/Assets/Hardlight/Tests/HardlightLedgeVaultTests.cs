using System;
using Hardlight.Gen;
using Hardlight.Sim;
using NUnit.Framework;
using static Hardlight.Tests.RaidFixtures;

namespace Hardlight.Tests
{
    // GDD-D284 (kr0 2026-12-09): the ledge vault (Raid.tryLedgeVault, HlTune.Ledge*). Each test clears a 60 x 60 m yard round the mech
    // in a quiet raid, lays a floor at FloorY and builds a block east of the mech; the mech walks +x into it. One rule per test.
    public class HardlightLedgeVaultTests
    {
        const int FloorY = 10, X0 = 0, Wall = 12;   // the block's west face is Wall metres east of the mech's start

        static Raid Yard(int ledge, out Mech m)
        {
            var r = Quiet(); m = r.Mechs[0];
            var g = r.District.Grid;
            int cx = (int)Math.Floor(m.X), cz = (int)Math.Floor(m.Z);
            g.FillBox(cx - 30, 0, cz - 30, cx + 30, g.H, cz + 30, 0);
            g.FillBox(cx - 30, 0, cz - 30, cx + 30, FloorY, cz + 30, Ink.Street);
            if (ledge > 0) g.FillBox(cx + Wall, FloorY, cz - 30, cx + 30, FloorY + ledge, cz + 30, Ink.Stone);
            m.X = cx + 0.5f; m.Z = cz + 0.5f; m.Y = FloorY; m.Vx = m.Vz = m.Vy = 0; m.Grounded = true; m.Leg = (float)Math.PI / 2; m.Aim = m.Leg;
            r.Events.Clear();
            return r;
        }

        static void Walk(Raid r, int ticks, float mx = 1, float mz = 0, byte b = 0) { for (int t = 0; t < ticks; t++) r.Step(new[] { Idle(r.Mechs[0], b, mx, mz) }); }
        static int Vaults(Raid r) { int n = 0; foreach (var e in r.Events) if (e.Type == HlEv.LedgeVault) n++; return n; }

        [TestCase(2), TestCase(3)]
        public void WalkingIntoALedgeOfOneStorey_ClimbsOntoIt(int h)
        {
            var r = Yard(h, out var m); Walk(r, 180);
            Assert.AreEqual(FloorY + h, m.Y, 0.01f, "on top of the ledge"); Assert.IsTrue(m.Grounded);
            Assert.AreEqual(1, Vaults(r));
        }

        [Test]
        public void ALedgeTallerThanAStorey_StopsTheMech()
        {
            var r = Yard(4, out var m); Walk(r, 180);
            Assert.AreEqual(FloorY, m.Y, 0.01f); Assert.AreEqual(0, Vaults(r));
        }

        [Test]
        public void StandingAgainstALedge_WithoutPushingIntoIt_NeverVaults()
        {
            var r = Yard(2, out var m);
            m.X += Wall - 2.6f;   // touching the face
            Walk(r, 120, 0, 1);   // slides along the face (+z), never into it
            Assert.AreEqual(FloorY, m.Y, 0.01f); Assert.AreEqual(0, Vaults(r));
        }

        [Test]
        public void SiegeTreads_NeverVault()
        {
            var r = Yard(2, out var m); m.Stats.NoDash = true; Walk(r, 180);
            Assert.AreEqual(FloorY, m.Y, 0.01f); Assert.AreEqual(0, Vaults(r));
        }

        [Test]
        public void AnOverheatedMech_NeverVaults()
        {
            var r = Yard(2, out var m);
            for (int t = 0; t < 180; t++) { m.Over = 1f; Walk(r, 1); }
            Assert.AreEqual(0, Vaults(r));
        }

        [Test]
        public void AJetThatComesUpShortOfTheLip_IsLiftedOntoIt()
        {
            var r = Yard(12, out var m);
            Walk(r, 90);   // pressed against the 12 m face
            // falling past the lip 1.2 m below it after a jet from the floor (a mistimed jet): within LedgeAir and the jet's own apex
            m.Grounded = false; m.JetReady = false; m.JetFromY = FloorY; m.Y = FloorY + 12 - 1.2f; m.Vy = -2f;
            Walk(r, 120);
            Assert.AreEqual(FloorY + 12, m.Y, 0.01f); Assert.AreEqual(1, Vaults(r));
        }

        [Test]
        public void AnAirVault_NeverLandsAboveTheJetsOwnApex()
        {
            var r = Yard(17, out var m);
            Walk(r, 90);
            Assert.Greater(FloorY + 17f, FloorY + r.JetApex, "the lip is past the apex (about 15.4 m)");
            m.Grounded = false; m.JetReady = false; m.JetFromY = FloorY; m.Y = FloorY + 17 - 1.2f; m.Vy = -2f;
            Walk(r, 120);
            Assert.AreEqual(0, Vaults(r), "roof camping: no roof the jets could not already reach");
            Assert.AreEqual(FloorY, m.Y, 0.01f);
        }

        [Test]
        public void OneVaultAnAirtime_NoClimbingAWallByChaining()
        {
            var r = Yard(3, out var m);
            var g = r.District.Grid; int cx = (int)Math.Floor(m.X), cz = (int)Math.Floor(m.Z);
            g.FillBox(cx + Wall, FloorY + 3, cz - 30, cx + Wall + 1, FloorY + 5, cz + 30, Ink.Stone);   // a second, 1.5 m-ish step on the face itself: a 5 m wall in all
            Walk(r, 240);
            Assert.AreEqual(FloorY, m.Y, 0.01f, "5 m is past a storey, and the hop does not chain");
            Assert.AreEqual(0, Vaults(r));
        }

        [Test]
        public void JetApex_IsAboutFifteenMetres()
        {
            var r = Quiet(); Assert.AreEqual(15.4f, r.JetApex, 0.1f);
        }

        [Test]
        public void AVault_IsDeterministic_AndHashed()
        {
            var a = Yard(2, out _); var b = Yard(2, out _); var c = Yard(0, out _);
            Walk(a, 150); Walk(b, 150); Walk(c, 150);
            Assert.AreEqual(a.StateHash(), b.StateHash());
            Assert.IsTrue(a.Mechs[0].LedgeUsed); Assert.IsFalse(c.Mechs[0].LedgeUsed);
        }
    }
}
