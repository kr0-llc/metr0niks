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

        // kr0 2026-12-09 round 2: "requiring people to hop out of cover to start a vault makes sense": a glancing push (strafing along cover at
        // 30 degrees into it) never vaults; a push within about 45 degrees of straight in does.
        [Test]
        public void AGlancingPushAlongCover_NeverVaults()
        {
            var r = Yard(2, out var m);
            m.X += Wall - 2.6f;
            Walk(r, 120, 0.5f, 0.866f);   // 30 degrees into the face, mostly along it
            Assert.AreEqual(FloorY, m.Y, 0.01f); Assert.AreEqual(0, Vaults(r));
        }

        [Test]
        public void AFirmPushIntoTheLedge_Vaults()
        {
            var r = Yard(2, out var m);
            Walk(r, 180, 0.8f, 0.6f);   // about 37 degrees off straight in
            Assert.AreEqual(FloorY + 2, m.Y, 0.01f); Assert.AreEqual(1, Vaults(r));
        }

        // kr0 2026-12-09 round 2: "the windows don't count": a sill, balcony or parapet less than LedgeDepth deep is no ledge, with a wall above
        // it or open air behind it.
        [TestCase(1, true), TestCase(1, false), TestCase(2, false)]
        public void ASillOrBalcony_IsNoLedge(int depth, bool wallAbove)
        {
            var r = Yard(0, out var m);
            var g = r.District.Grid; int cx = (int)Math.Floor(m.X), cz = (int)Math.Floor(m.Z);
            g.FillBox(cx + Wall, FloorY, cz - 30, cx + Wall + depth, FloorY + 2, cz + 30, Ink.Stone);   // the sill: 2 m up, depth deep
            if (wallAbove) g.FillBox(cx + Wall + depth, FloorY, cz - 30, cx + 30, g.H, cz + 30, Ink.Stone);   // the building face behind it
            Walk(r, 180);
            if (depth < HlTune.LedgeDepth) { Assert.AreEqual(0, Vaults(r), "a sill"); Assert.AreEqual(FloorY, m.Y, 0.01f); }
            else Assert.AreEqual(1, Vaults(r), "a 2 m wall top holds the mech");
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

        // falling past a lip 1.2 m above the feet after a jet from the floor (a mistimed jet), pushing +x
        static void ShortJet(Mech m, int lip) { m.Grounded = false; m.JetReady = false; m.JetFromY = FloorY; m.Y = FloorY + lip - 1.2f; m.Vy = -2f; }

        [Test]
        public void OneVaultAnAirtime_ASpentVaultNeverFiresAgainBeforeLanding()
        {
            var r = Yard(12, out var m); Walk(r, 90);
            ShortJet(m, 12); m.LedgeReady = false;
            Walk(r, 120);
            Assert.AreEqual(0, Vaults(r)); Assert.AreEqual(FloorY, m.Y, 0.01f);
        }

        [Test]
        public void TheCooldown_HoldsTheNextVault()
        {
            var r = Yard(12, out var m); Walk(r, 90);
            ShortJet(m, 12); m.LedgeCd = 5f;
            Walk(r, 20);
            Assert.AreEqual(0, Vaults(r));
        }

        [Test]
        public void NoRoomOnTop_NoVault()
        {
            var r = Yard(2, out var m);
            var g = r.District.Grid; int cx = (int)Math.Floor(m.X), cz = (int)Math.Floor(m.Z);
            g.FillBox(cx + Wall, FloorY + 6, cz - 30, cx + 30, FloorY + 7, cz + 30, Ink.Stone);   // a slab 4 m over the ledge: a 6.5 m mech does not fit
            Walk(r, 180);
            Assert.AreEqual(0, Vaults(r)); Assert.AreEqual(FloorY, m.Y, 0.01f);
        }

        [Test]
        public void AVault_CostsNoHeat_AndKeepsTheJet()
        {
            var r = Yard(3, out var m); m.Heat = 0;
            for (int t = 0; t < 180 && Vaults(r) == 0; t++) Walk(r, 1);
            Assert.AreEqual(1, Vaults(r));
            Assert.AreEqual(0f, m.Heat, 1e-4f); Assert.IsTrue(m.JetReady, "the jet is still there for a jump off the top");
        }

        [Test]
        public void AShovedMech_NeverVaults()
        {
            var r = Yard(2, out var m);
            for (int t = 0; t < 120; t++) { m.ShoveT = 0.5f; m.ShoveX = 8f; m.ShoveZ = 0; Walk(r, 1); }
            Assert.AreEqual(0, Vaults(r));
        }

        [Test]
        public void ARevive_ReArmsTheVault()
        {
            var r = Yard(2, out var m); m.LedgeReady = false; m.LedgeCd = 0.3f;
            r.ReviveReset(m);
            Assert.IsTrue(m.LedgeReady); Assert.AreEqual(0f, m.LedgeCd);
        }

        // EX-1 (exploit-hunter 2026-12-09): the highest wall a jet climbs is the same with the vault on and off, so no roof tier opens
        [Test]
        public void TheVault_OpensNoHigherRoofThanTheJetAlone()
        {
            int Highest(bool vault)
            {
                int best = 0;
                for (int h = 13; h <= 20; h++)
                {
                    var r = Yard(h, out var m); r.NoLedgeVault = !vault;
                    Walk(r, 90);   // pressed against the face
                    m.Vy = HlTune.JetVy; m.JetT = HlTune.JetTime; m.JetReady = false; m.JetFromY = m.Y; m.Grounded = false;   // a jet fired against the wall
                    bool up = false;   // stood on the top at some tick (it walks on and off the block's far side later)
                    for (int t = 0; t < 120 && !up; t++) { Walk(r, 1); up = m.Grounded && m.Y >= FloorY + h - 0.01f; }
                    if (up) best = h;
                }
                return best;
            }
            int off = Highest(false), on = Highest(true);
            Assert.GreaterOrEqual(off, 15, "a jet climbs a 15 m wall");
            Assert.AreEqual(off, on, "the vault adds no tier");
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
