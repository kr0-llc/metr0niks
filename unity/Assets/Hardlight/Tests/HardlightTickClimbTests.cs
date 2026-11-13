using System;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D104 (kr0, 2026-11-12): tick drones climb walls, slower than they run. One rule per test, on a cleared arena round the mech
    // (a flat stone floor, then a wall or a solid block built in the grid), no scene.
    public class HardlightTickClimbTests
    {
        const int Hz = 60;

        static Raid Quiet() => new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
        static PilotInput Stand(Mech m) { Raid.Forward(m.Aim, out float fx, out float fz); return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, 0); }
        static void Step(Raid r) => r.Step(new[] { Stand(r.Mechs[0]) });

        // Clears a 90 x 90 m box in the middle of the district down to a flat stone floor 8 m up and stands the mech in it; cx, cz is the mech's cell, fy its feet.
        static Raid Arena(out int cx, out int cz, out int fy)
        {
            var r = Quiet(); var m = r.Mechs[0]; var g = r.District.Grid;
            cx = g.W / 2; cz = g.D / 2; fy = 8;   // the middle of the district, whatever stood there
            for (int x = cx - 45; x <= cx + 45; x++)
                for (int z = cz - 45; z <= cz + 45; z++)
                {
                    g.Set(x, fy - 1, z, Hardlight.Gen.Ink.Stone);
                    for (int y = fy; y < g.H; y++) g.Set(x, y, z, 0);
                }
            r.DevTeleport(m, cx + 0.5f, cz + 0.5f);
            return r;
        }

        static void Box(Raid r, int x0, int x1, int z0, int z1, int y0, int y1)
        {
            var g = r.District.Grid;
            for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) for (int y = y0; y <= y1; y++) g.Set(x, y, z, Hardlight.Gen.Ink.Stone);
        }

        static Enemy Tick(Raid r, float x, float z, float y)
        {
            var e = r.SpawnAt(EnemyKind.Tick, false, x, z);
            e.Dropping = false; e.Y = y; e.Vy = 0; e.Head = 0;
            r.Events.Clear();
            return e;
        }

        static bool Until(Raid r, Func<bool> done, int max) { for (int i = 0; i < max; i++) { Step(r); if (done()) return true; } return false; }

        // A 10 m wall, 1 m thick, 8 m east of the mech; the tick 16 m east, running west at it.
        static Enemy AtTheWall(out Raid r, out int fy)
        {
            r = Arena(out int cx, out int cz, out fy);
            Box(r, cx + 8, cx + 8, cz - 12, cz + 12, fy, fy + 9);
            return Tick(r, cx + 16.5f, cz + 0.5f, fy);
        }

        [Test]
        public void ABlockedTick_ClimbsTheWall_AtTheClimbSpeed_NotTheGroundSpeed()
        {
            var t = AtTheWall(out var r, out int fy);
            Assert.IsTrue(Until(r, () => t.Climbing, 2 * Hz), "it ran into the wall and grabbed it");
            Assert.AreEqual(1, t.Nx); Assert.AreEqual(0, t.Nz);
            Step(r);
            float y0 = t.Y, x0 = t.X;
            for (int i = 0; i < Hz / 2; i++) Step(r);
            Assert.IsTrue(t.Climbing, "still on the face half a second later");
            Assert.AreEqual(HlRoster.TickClimbSpeed * 0.5f, t.Y - y0, 0.05f, "it goes up at TickClimbSpeed");
            Assert.AreEqual(x0, t.X, 1e-4f, "straight up the face");
            Assert.Less(HlRoster.TickClimbSpeed, HlRoster.TickSpeed * 0.75f, "slower than it runs");
        }

        [Test]
        public void ATick_GoesOverTheWall_AndStillLatches()
        {
            var t = AtTheWall(out var r, out int fy);
            Assert.IsTrue(Until(r, () => t.Latch == 0, 12 * Hz), "up, over, down and onto the mech");
            Assert.IsFalse(t.Climbing);
        }

        [Test]
        public void ATick_ReachesAMechStandingOnARoof()
        {
            var r = Arena(out int cx, out int cz, out int fy); var m = r.Mechs[0];
            Box(r, cx + 10, cx + 23, cz - 7, cz + 6, fy, fy + 11);
            r.DevTeleport(m, cx + 17.5f, cz + 0.5f);
            Assert.AreEqual(fy + 12, m.Y, 0.01f, "the mech stands on the roof");
            var t = Tick(r, cx + 0.5f, cz + 0.5f, fy);
            bool climbed = false;
            Assert.IsTrue(Until(r, () => { climbed |= t.Climbing; return t.Latch == 0; }, 12 * Hz), "it reached the mech on the roof");
            Assert.IsTrue(climbed, "by climbing the block's face");
            Assert.AreEqual(fy + 12, m.Y, 0.01f, "the mech never left the roof");
        }

        [Test]
        public void ATickOnARoof_ClimbsDownToAMechBelow()
        {
            var r = Arena(out int cx, out int cz, out int fy);
            Box(r, cx + 10, cx + 23, cz - 7, cz + 6, fy, fy + 11);
            var t = Tick(r, cx + 16.5f, cz + 0.5f, fy + 12);
            Assert.IsTrue(Until(r, () => t.Climbing, 3 * Hz), "it went over the edge onto the face");
            Assert.AreEqual(-1, t.Nx, "the block's west face");
            Step(r);
            float y0 = t.Y;
            for (int i = 0; i < Hz / 2; i++) Step(r);
            Assert.AreEqual(-HlRoster.TickClimbSpeed * 0.5f, t.Y - y0, 0.05f, "down at TickClimbSpeed, not a fall");
            Assert.IsTrue(Until(r, () => t.Latch == 0, 8 * Hz), "down and onto the mech");
        }

        [Test]
        public void ShotDownMidClimb_ItFallsAndGoesDownWhereItLands()
        {
            var t = AtTheWall(out var r, out int fy);
            Assert.IsTrue(Until(r, () => t.Climbing, 2 * Hz));
            for (int i = 0; i < Hz; i++) Step(r);
            Assert.Greater(t.Y, fy + 3f, "well up the face");
            r.Events.Clear();
            r.hitEnemy(t, 999f, 0, HitKind.Light, Grade.None, true);
            Assert.IsFalse(t.Alive); Assert.IsFalse(t.Climbing);
            Assert.AreEqual(fy, t.Y, 0.01f, "it fell to the floor under the face");
            HlEvent kill = default; bool found = false;
            foreach (var e in r.Events) if (e.Type == HlEv.EnemyKilled) { kill = e; found = true; }
            Assert.IsTrue(found);
            Assert.AreEqual(fy + t.H * 0.5f, kill.Y, 0.01f, "it goes down where it lands, not on the wall");
            foreach (var e in r.Events) Assert.AreNotEqual(HlEv.TickBoom, e.Type, "a shot-down tick does not blow up (GDD-D66, unchanged)");
        }

        [Test]
        public void Climbing_IsDeterministic_SameHashEveryTick()
        {
            var a = AtTheWall(out var ra, out _); var b = AtTheWall(out var rb, out _);
            bool climbed = false;
            for (int i = 0; i < 8 * Hz; i++)
            {
                Step(ra); Step(rb); climbed |= a.Climbing;
                Assert.AreEqual(ra.StateHash(), rb.StateHash(), $"tick {i}");
            }
            Assert.IsTrue(climbed);
        }
    }
}
