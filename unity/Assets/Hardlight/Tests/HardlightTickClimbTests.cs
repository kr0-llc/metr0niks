using System;
using System.Collections.Generic;
using System.Diagnostics;
using Hardlight.Sim;
using Metr0niks.Core;
using Hardlight.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // GDD-D104 (kr0, 2026-11-12): tick drones climb walls, slower than they run. One rule per test, on a walled arena in the middle of the
    // district (a flat stone floor, a perimeter no street crosses, then a wall or a block built in the grid and the nav rebaked), no scene.
    // The divider walls span the arena, so the flow field has no way round and the tick climbs only because its way is blocked.
    public class HardlightTickClimbTests
    {
        const int Hz = 60;
        const int Half = 45;   // the arena is 2 x Half + 1 cells across

        // View half (H3 plan items 9 and 10): the tick's views are built under a scratch parent, TripoKit on.
        bool tripoBefore; Transform viewParent;
        [SetUp] public void ViewBefore() { tripoBefore = TripoKit.Enabled; TripoKit.Set(true); viewParent = new GameObject("tick views").transform; }
        [TearDown]
        public void ViewAfter()
        {
            foreach (var t in viewParent.GetComponentsInChildren<TickView>(true)) TripoKit.Unregister(t);
            foreach (var v in viewParent.GetComponentsInChildren<EnemyView>(true)) TripoKit.Unregister(v);
            UnityEngine.Object.DestroyImmediate(viewParent.gameObject);
            TripoKit.Set(tripoBefore);
        }

        TickView ViewOf(Enemy e) { var v = EnemyView.Make(viewParent, e); v.Capture(e); var tv = v.GetComponent<TickView>(); tv.Animate(0.02f, 0f); return tv; }
        static Enemy Loose() => new Enemy { Id = 8, Kind = EnemyKind.Tick, R = HlRoster.TickRadius, H = HlRoster.TickHeight };

        static Raid Quiet() => new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
        static PilotInput Stand(Mech m) { Raid.Forward(m.Aim, out float fx, out float fz); return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, 0); }

        // Steps once and counts the climb events of that step (grabs up = B 1, grabs down = B 2), then clears the list.
        static int grabs;
        static void Step(Raid r)
        {
            r.Step(new[] { Stand(r.Mechs[0]) });
            foreach (var e in r.Events) if (e.Type == HlEv.TickClimb && e.B != 0) grabs++;
            r.Events.Clear();
        }

        static void Dirty(Raid r, int x0, int x1, int z0, int z1) => r.District.NavDirty.Add(new[] { x0 - 4, z0 - 4, x1 + 4, z1 + 4 });

        // Clears a box in the middle of the district down to a flat stone floor 8 m up, walls it in to the sky, and stands the mech in the
        // middle; cx, cz is the mech's cell, fy its feet.
        static Raid Arena(out int cx, out int cz, out int fy)
        {
            var r = Quiet(); var m = r.Mechs[0]; var g = r.District.Grid;
            cx = g.W / 2; cz = g.D / 2; fy = 8;
            for (int x = cx - Half; x <= cx + Half; x++)
                for (int z = cz - Half; z <= cz + Half; z++)
                {
                    bool rim = Math.Abs(x - cx) == Half || Math.Abs(z - cz) == Half;
                    for (int y = 0; y < g.H; y++) g.Set(x, y, z, y < fy || rim ? Hardlight.Gen.Ink.Stone : (byte)0);
                }
            Dirty(r, cx - Half, cx + Half, cz - Half, cz + Half);
            r.DevTeleport(m, cx + 0.5f, cz + 0.5f);   // rebakes the nav and the flow
            grabs = 0;
            return r;
        }

        static void Box(Raid r, int x0, int x1, int z0, int z1, int y0, int y1, byte c = Hardlight.Gen.Ink.Stone)
        {
            var g = r.District.Grid;
            for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) for (int y = y0; y <= y1; y++) g.Set(x, y, z, c);
            Dirty(r, x0, x1, z0, z1);
        }

        static Enemy Tick(Raid r, float x, float z, float y, float head = 0)
        {
            var e = r.SpawnAt(EnemyKind.Tick, false, x, z);
            e.Dropping = false; e.Y = y; e.Vy = 0; e.Head = head;
            r.Events.Clear();
            return e;
        }

        static bool Until(Raid r, Func<bool> done, int max) { for (int i = 0; i < max; i++) { Step(r); if (done()) return true; } return false; }

        // A 10 m wall, 1 m thick, right across the arena 8 m east of the mech; the tick 16 m east, facing west.
        static Enemy AtTheWall(out Raid r, out int fy, out int cx, out int cz)
        {
            r = Arena(out cx, out cz, out fy);
            Box(r, cx + 8, cx + 8, cz - Half + 1, cz + Half - 1, fy, fy + 9);
            return Tick(r, cx + 16.5f, cz + 0.5f, fy, -(float)Math.PI / 2);
        }
        static Enemy AtTheWall(out Raid r, out int fy) => AtTheWall(out r, out fy, out _, out _);

        static Enemy Climbing(out Raid r, out int fy)
        {
            var t = AtTheWall(out r, out fy);
            Assert.IsTrue(Until(r, () => t.Climbing, 2 * Hz), "it ran into the wall and grabbed it");
            for (int i = 0; i < 20; i++) Step(r);
            Assert.IsTrue(t.Climbing);
            return t;
        }

        [Test]
        public void TheClimbSpeed_IsHalfTheRunSpeed()
        {
            Assert.AreEqual(HlRoster.TickSpeed * 0.5f, HlRoster.TickClimbSpeed, 1e-5f);
        }

        [Test]
        public void ABlockedTick_ClimbsTheWall_AtHalfItsMeasuredRunSpeed()
        {
            var t = AtTheWall(out var r, out int fy);
            for (int i = 0; i < 10; i++) Step(r);
            float x0 = t.X; for (int i = 0; i < 20; i++) Step(r);
            float run = (x0 - t.X) * Hz / 20f;
            Assert.IsFalse(t.Climbing, "still running at the wall");
            Assert.IsTrue(Until(r, () => t.Climbing, 2 * Hz), "it ran into the wall and grabbed it");
            Assert.AreEqual(1, t.Nx); Assert.AreEqual(0, t.Nz);
            Step(r);
            float y0 = t.Y, xs = t.X;
            for (int i = 0; i < Hz / 2; i++) Step(r);
            float climb = (t.Y - y0) * 2f;
            Assert.IsTrue(t.Climbing, "still on the face half a second later");
            Assert.AreEqual(0.5f, climb / run, 0.03f, $"climb {climb:0.00} m/s against run {run:0.00} m/s");
            Assert.AreEqual(xs, t.X, 1e-4f, "straight up the face");
        }

        [Test]
        public void ATickWithAWayRound_TakesIt_AndNeverClimbs()
        {
            var r = Arena(out int cx, out int cz, out int fy);
            Box(r, cx + 8, cx + 8, cz - 10, cz + 10, fy, fy + 9);   // a short wall: the flow goes round its end
            var t = Tick(r, cx + 16.5f, cz + 0.5f, fy, -(float)Math.PI / 2);
            bool climbed = false;
            Assert.IsTrue(Until(r, () => { climbed |= t.Climbing; return t.Latch == 0; }, 20 * Hz), "it reached the mech");
            Assert.IsFalse(climbed, "it went round the wall");
        }

        [Test]
        public void ATick_GoesOverTheWall_AndStillLatches()
        {
            var t = AtTheWall(out var r, out int fy);
            Assert.IsTrue(Until(r, () => t.Latch == 0, 12 * Hz), "up, over, down and onto the mech");
            Assert.IsFalse(t.Climbing);
            Assert.LessOrEqual(grabs, 2, "one grab up, one down");
        }

        [Test]
        public void ATick_ReachesAMechStandingOnARoof()
        {
            var r = Arena(out int cx, out int cz, out int fy); var m = r.Mechs[0];
            Box(r, cx + 10, cx + 23, cz - 7, cz + 6, fy, fy + 11);
            r.DevTeleport(m, cx + 17.5f, cz + 0.5f);
            Assert.AreEqual(fy + 12, m.Y, 0.01f, "the mech stands on the roof");
            var t = Tick(r, cx + 0.5f, cz + 0.5f, fy, (float)Math.PI / 2);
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
            var t = Tick(r, cx + 16.5f, cz + 0.5f, fy + 12, -(float)Math.PI / 2);
            Assert.IsTrue(Until(r, () => t.Climbing, 3 * Hz), "it went over the edge onto the face");
            Assert.AreEqual(-1, t.Nx, "the block's west face");
            Step(r);
            float y0 = t.Y;
            for (int i = 0; i < Hz / 2; i++) Step(r);
            Assert.AreEqual(-HlRoster.TickClimbSpeed * 0.5f, t.Y - y0, 0.05f, "down at TickClimbSpeed, not a fall");
            Assert.IsTrue(Until(r, () => t.Latch == 0, 8 * Hz), "down and onto the mech");
        }

        [Test]
        public void AHoleInTheFace_IsGoneThrough_NotALoop()
        {
            var t = AtTheWall(out var r, out int fy, out int cx, out int cz);
            Box(r, cx + 8, cx + 8, cz - 1, cz + 1, fy + 4, fy + 5, 0);   // a 3 x 2 m window 4 m up
            Assert.IsTrue(Until(r, () => t.Latch == 0, 12 * Hz), "through the window and onto the mech");
            Assert.LessOrEqual(grabs, 2, "no climb, fall and grab again");
        }

        [Test]
        public void UnderAnOverhang_ItHolds_ThenUnstickDropsItInAgain()
        {
            var t = AtTheWall(out var r, out int fy, out int cx, out int cz);
            Box(r, cx + 9, cx + 11, cz - Half + 1, cz + Half - 1, fy + 6, fy + 6);   // a ledge 6 m up on the tick's side
            Assert.IsTrue(Until(r, () => t.Climbing, 2 * Hz));
            Assert.IsTrue(Until(r, () => t.Climbing && t.Vy == 0, 3 * Hz), "it reached the ledge and holds under it");
            float held = t.Y;
            for (int i = 0; i < Hz; i++) Step(r);
            Assert.IsTrue(t.Climbing); Assert.AreEqual(held, t.Y, 1e-4f, "it holds");
            Assert.IsTrue(Until(r, () => t.Dropping, 7 * Hz), "unstick drops it in again");
            Assert.IsFalse(t.Climbing, "a redeploy lets go of the face");
        }

        [Test] public void AKnock_LetsGoOfTheFace() { var t = Climbing(out var r, out _); t.KnockT = 0.3f; Step(r); Assert.IsFalse(t.Climbing); }
        [Test] public void ABlackout_LetsGoOfTheFace() { var t = Climbing(out var r, out _); t.Off = 2f; Step(r); Assert.IsFalse(t.Climbing); }
        [Test] public void AStun_LetsGoOfTheFace() { var t = Climbing(out var r, out _); t.Stag = 0.5f; Step(r); Assert.IsFalse(t.Climbing); }

        [Test]
        public void ALatch_LetsGoOfTheFace()
        {
            var t = Climbing(out var r, out _); var m = r.Mechs[0];
            r.DevTeleport(m, t.X + 2.6f, t.Z);   // on the tick's side of the wall, inside its latch range
            Step(r);
            Assert.AreEqual(0, t.Latch); Assert.IsFalse(t.Climbing);
        }

        [Test]
        public void APackOfSix_ClimbsOneFace_AndEachReachesTheMech_Cheaply()
        {
            var t0 = AtTheWall(out var r, out int fy, out int cx, out int cz);
            var pack = new List<Enemy> { t0 };
            for (int i = 1; i < 6; i++) pack.Add(Tick(r, cx + 16.5f, cz + 0.5f + (i - 3) * 1.5f, fy, -(float)Math.PI / 2));
            var sw = new Stopwatch(); int steps = 0, climbing = 0;
            bool done = false;
            for (int i = 0; i < 15 * Hz && !done; i++)
            {
                sw.Start(); Step(r); sw.Stop(); steps++;
                int c = 0; done = true;
                foreach (var t in pack) { if (t.Climbing) c++; if (t.Latch != 0) done = false; }
                climbing = Math.Max(climbing, c);
            }
            Assert.IsTrue(done, "all six latched");
            Assert.GreaterOrEqual(climbing, 4, "most of the pack was on the face at once");
            Assert.LessOrEqual(grabs, 12, "one grab up and one down each");
            double ms = sw.Elapsed.TotalMilliseconds / steps;
            TestContext.WriteLine($"{ms:0.000} ms a step with the pack");
            Assert.Less(ms, 10.0, "a step with six climbers stays cheap");
        }

        [Test]
        public void ShotDownMidClimb_ItFallsAndGoesDownWhereItLands()
        {
            var t = Climbing(out var r, out int fy);
            for (int i = 0; i < 40; i++) Step(r);
            Assert.Greater(t.Y, fy + 3f, "well up the face");
            r.Events.Clear();
            r.hitEnemy(t, 999f, 0, HitKind.Light, Grade.None, true);
            Assert.IsFalse(t.Alive); Assert.IsFalse(t.Climbing);
            Assert.AreEqual(fy, t.Y, 0.01f, "it fell to the floor under the face");
            HlEvent kill = default; bool found = false;
            foreach (var e in r.Events) if (e.Type == HlEv.EnemyKilled) { kill = e; found = true; }
            Assert.IsTrue(found);
            Assert.AreEqual(fy + t.H * 0.5f, kill.Y, 0.01f, "it goes down where it lands, not on the wall");
            // Hardlight's killBot has never set off a shot-down tick (no TickBoom, no blast); GDD-D104 keeps that build behaviour. The GDD's
            // tick row ("Shot down, it explodes where it is") is a known GDD/build mismatch, not changed here.
            foreach (var e in r.Events) Assert.AreNotEqual(HlEv.TickBoom, e.Type);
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

        [Test]
        public void TickHullAndLegs_CarryTheEnemyLayer_ForTheThinLine()
        {
            var t = ViewOf(Loose());
            Assert.That(t.Hull.GetComponent<Renderer>().renderingLayerMask & Hardlight.Runtime.Feel.HlLook.EnemyLayer, Is.Not.Zero, "hull");
            for (int i = 0; i < TickView.LegCount; i++)
                Assert.That(t.Leg(i).GetComponentInChildren<Renderer>().renderingLayerMask & Hardlight.Runtime.Feel.HlLook.EnemyLayer, Is.Not.Zero, "leg " + i);
        }

        [Test]
        public void TickStanding_IsAboutTwoPointTwoMetresTall()
        {
            var t = ViewOf(Loose());
            var bb = t.Hull.GetComponent<Renderer>().bounds;
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(false)) bb.Encapsulate(r.bounds);
            Assert.That(bb.size.y, Is.EqualTo(2.2f).Within(0.1f), $"{bb.size.y:0.00} m, min y {bb.min.y:0.00}");
        }

        [Test]
        public void TickStepRate_NeverPassesEightAStep_AtTheRunSpeed()
        {
            var e = Loose(); var t = ViewOf(e); e.Vx = HlRoster.TickSpeed;
            float prev = t.StepPhase, worst = 0f;
            for (int i = 0; i < 120; i++) { t.Animate(1f / 60f, i / 60f); worst = Mathf.Max(worst, (t.StepPhase - prev) * 60f); prev = t.StepPhase; }
            Assert.That(worst, Is.LessThanOrEqualTo(TickGait.StepRateCap + 1e-3f));
            Assert.That(worst, Is.GreaterThan(TickGait.StepRateCap - 0.1f), "and it does run at the cap");
        }

        [Test]
        public void TickStepRate_FollowsTheDistanceBelowTheCap()
        {
            var e = Loose(); var t = ViewOf(e); e.Vx = 2f;
            for (int i = 0; i < 60; i++) t.Animate(1f / 60f, i / 60f);
            Assert.That(t.StepPhase, Is.EqualTo(2f / TickGait.StrideM).Within(0.05f), "steps in a second at 2 m/s");
        }

        [Test]
        public void TickLeg_IsPlantedFortyPercentOfTheStep_EachTripodHalfAStepApart()
        {
            int n = 1000, planted = 0, both = 0;
            for (int i = 0; i < n; i++)
            {
                float g = i / (float)n;
                if (TickGait.Planted(TickGait.LegPhase(g, 0))) planted++;
                if (TickGait.Planted(TickGait.LegPhase(g, 0)) && TickGait.Planted(TickGait.LegPhase(g, 1))) both++;
                Assert.That(TickGait.LegPhase(g, 3), Is.EqualTo(TickGait.LegPhase(g, 0)), "tripod A: 0, 3, 4");
                Assert.That(TickGait.LegPhase(g, 2), Is.EqualTo(TickGait.LegPhase(g, 1)), "tripod B: 1, 2, 5");
            }
            Assert.That(planted / (float)n, Is.EqualTo(0.4f).Within(0.01f));
            Assert.That(both, Is.EqualTo(0), "the tripods plant in turn, never together, so one is always down");
        }

        [Test]
        public void TickBob_NeverExceedsBobM_AndIsZeroWithEachPlant()
        {
            float top = 0f;
            for (int i = 0; i <= 1000; i++) top = Mathf.Max(top, TickGait.BobAt(i / 1000f));
            Assert.That(top, Is.LessThanOrEqualTo(TickGait.BobM + 1e-5f), "the bob is capped");
            Assert.That(top, Is.GreaterThan(0.5f * TickGait.BobM), "and it does bob");
            Assert.That(TickGait.BobAt(0f), Is.EqualTo(0f).Within(1e-5f), "down as a tripod plants");
            Assert.That(TickGait.BobAt(0.5f), Is.EqualTo(0f).Within(1e-5f), "and as the other plants");
        }

        [Test]
        public void TickAtRest_StandsLevel_AndPitchesIntoTheRunOnlyWhenMoving()
        {
            var e = Loose(); var t = ViewOf(e);
            e.Vx = 0; e.Vz = 0; t.Animate(0.02f, 0f);
            var body = t.Hull.parent.parent;   // tripo -> Body
            Assert.That(Quaternion.Angle(body.localRotation, Quaternion.identity), Is.LessThan(0.01f), "level at rest");
            e.Vz = 10.9f; t.Animate(0.02f, 0f);
            float a = Quaternion.Angle(body.localRotation, Quaternion.identity);
            Assert.That(a, Is.GreaterThan(0.5f)); Assert.That(a, Is.LessThanOrEqualTo(TickGait.PitchDeg + 0.01f), "never more than PitchDeg into the run");
        }

        [Test]
        public void TickLegs_SwapToTheLodMeshWithHysteresis_NoFlickerNearTheLine()
        {
            Assert.That(TickGait.FarLodOut, Is.GreaterThan(TickGait.FarLodBack), "a gap, so a tick on the line does not flicker");
            // a tick pacing between 24 and 26 m never swaps, from either side
            foreach (bool start in new[] { false, true })
            {
                bool far = start; int swaps = 0;
                for (int i = 0; i < 200; i++) { bool f = TickGait.FarLodAt(25f + Mathf.Sin(i * 0.3f), far); if (f != far) swaps++; far = f; }
                Assert.That(swaps, Is.EqualTo(0), "start far " + start);
            }
            // walking out and back swaps once each way
            bool w = false; int outs = 0, backs = 0;
            for (float d = 10f; d <= 40f; d += 0.25f) { bool f = TickGait.FarLodAt(d, w); if (f && !w) outs++; w = f; }
            for (float d = 40f; d >= 10f; d -= 0.25f) { bool f = TickGait.FarLodAt(d, w); if (!f && w) backs++; w = f; }
            Assert.That(outs, Is.EqualTo(1)); Assert.That(backs, Is.EqualTo(1));
        }

        [Test]
        public void TickLodLeg_FillsTheSameSeat_SoTheSwapDoesNotPop()
        {
            var t = ViewOf(Loose());
            var mf = t.Leg(0).GetComponentInChildren<MeshFilter>();
            var tr = mf.transform; var pos = tr.localPosition; var rot = tr.localRotation; var sc = tr.localScale;
            Bounds full = TripoKit.Get(TripoPart.TickLeg).Mesh.bounds, far = TripoKit.Get(TripoPart.TickLegLod1).Mesh.bounds;
            t.SetFarLod(true);
            Assert.That(mf.sharedMesh, Is.EqualTo(TripoKit.Get(TripoPart.TickLegLod1).Mesh));
            Assert.That(tr.localPosition, Is.EqualTo(pos)); Assert.That(tr.localRotation, Is.EqualTo(rot)); Assert.That(tr.localScale, Is.EqualTo(sc));
            float size = full.size.magnitude;
            Assert.That((far.center - full.center).magnitude, Is.LessThan(0.03f * size), "the same place");
            Assert.That((far.size - full.size).magnitude, Is.LessThan(0.05f * size), "the same silhouette size");
            t.SetFarLod(false);
            Assert.That(mf.sharedMesh, Is.EqualTo(TripoKit.Get(TripoPart.TickLeg).Mesh));
        }

        [Test]
        public void TickView_ReadsTheCameraThroughTheHysteresis()
        {
            var e = Loose(); var t = ViewOf(e);
            try
            {
                TickView.Eye = t.transform.position + Vector3.forward * 26f; t.Animate(0.02f, 0f);
                Assert.That(t.FarLod, Is.False, "26 m: not yet");
                TickView.Eye = t.transform.position + Vector3.forward * 28f; t.Animate(0.02f, 0f);
                Assert.That(t.FarLod, Is.True, "past 27 m");
                TickView.Eye = t.transform.position + Vector3.forward * 24f; t.Animate(0.02f, 0f);
                Assert.That(t.FarLod, Is.True, "24 m: still far");
                TickView.Eye = t.transform.position + Vector3.forward * 22f; t.Animate(0.02f, 0f);
                Assert.That(t.FarLod, Is.False, "inside 23 m");
            }
            finally { TickView.Eye = null; }
        }

        [Test]
        public void TickView_StillReportsClimbingAndTheFaceNormal_OnAWall()
        {
            var t = Climbing(out var r, out _);
            var tv = ViewOf(t);
            tv.Animate(0.02f, 0f);
            Assert.That(tv.Climbing, Is.True);
            Assert.That(tv.SurfaceNormal, Is.EqualTo(new Vector3(t.Nx, 0, t.Nz)));
            Assert.That(t.Nx, Is.EqualTo(1));
        }
    }
}
