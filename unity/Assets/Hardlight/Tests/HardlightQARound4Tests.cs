using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime;
using Metr0niks.Core;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Fix round from playtester run 3 (2026-11-03), one rule per test.
    public class HardlightQARound4Tests
    {
        static Raid Quiet() => new Raid(HlTune.Seed, 1, waves: false);

        // UX-1: the Netsight cursor reaches the far corner of the generated district (it was clamped to 190 m on a 400 x 336 m map).
        [Test]
        public void NetsightCursor_ReachesTheFarCorner_OfTheGeneratedDistrict()
        {
            var r = Quiet(); var g = r.District.Grid;
            var c = HlInput.ClampCursor(new Vector3(9999, 0, 9999), r);
            Assert.That(c.x, Is.EqualTo(g.W - 1)); Assert.That(c.z, Is.EqualTo(g.D - 1));
            Assert.That(g.W, Is.GreaterThan(190)); Assert.That(g.D, Is.GreaterThan(190));
            var low = HlInput.ClampCursor(new Vector3(-50, 0, -50), r);
            Assert.That(low.x, Is.EqualTo(1)); Assert.That(low.z, Is.EqualTo(1));
            var inside = HlInput.ClampCursor(new Vector3(300, 7, 250), r);
            Assert.That(inside, Is.EqualTo(new Vector3(300, 7, 250)));
        }

        // UX-2: the map pan stops a small margin past the district edge, wherever the mech stands.
        [Test]
        public void NetsightPan_StopsAtTheDistrictEdgePlusMargin()
        {
            var r = Quiet(); var g = r.District.Grid; var mech = new Vector2(100, 100);
            var east = HlInput.ClampPan(new Vector2(5000, 0), mech, r);
            Assert.That(mech.x + east.x, Is.EqualTo(g.W + HlInput.PanMargin).Within(0.01f));
            var south = HlInput.ClampPan(new Vector2(0, 5000), mech, r);
            Assert.That(mech.y + south.y, Is.EqualTo(g.D + HlInput.PanMargin).Within(0.01f));
            var west = HlInput.ClampPan(new Vector2(-5000, -5000), mech, r);
            Assert.That(mech.x + west.x, Is.EqualTo(-HlInput.PanMargin).Within(0.01f));
            Assert.That(mech.y + west.y, Is.EqualTo(-HlInput.PanMargin).Within(0.01f));
            Assert.That(HlInput.ClampPan(new Vector2(30, -20), mech, r), Is.EqualTo(new Vector2(30, -20)));
        }

        // UX-4: a pod tag next to the contract card is moved off it, and two tags never share a spot.
        [Test]
        public void PodTags_StayOffTheContractCard_AndOffEachOther()
        {
            var canvas = new Vector2(1920, 1080); var card = PodTagLayout.Card(canvas); float floor = -canvas.y * 0.5f + 330f;
            var tag = card.center + new Vector2(0, 10);
            var placed = new List<Vector2>();
            var p = PodTagLayout.Resolve(tag, canvas, floor, placed); placed.Add(p);
            Assert.That(new Rect(p.x - PodTagLayout.HalfW, p.y - PodTagLayout.Below, PodTagLayout.HalfW * 2, PodTagLayout.Above + PodTagLayout.Below).Overlaps(card), Is.False, "off the card");
            Assert.That(p.y, Is.GreaterThanOrEqualTo(floor));
            var q = PodTagLayout.Resolve(tag, canvas, floor, placed);
            Assert.That((q - p).magnitude, Is.GreaterThan(PodTagLayout.Above + PodTagLayout.Below - 1f), "the second tag does not print over the first");
        }

        // QA-1: the boss walks a route its own body fits. Where a deck or overhang is too low for its 16 m, the walker nodes are baked but the boss does not fit them.
        [Test]
        public void Boss_FitsFewerNodesThanAWalker()
        {
            var r = Quiet(); int fit = 0, total = 0;
            for (int n = 0; n < r.Nav.Count; n += 7) { if (!r.Nav.Alive[n]) continue; total++; if (r.Nav.Fits(n, Nav.FitBoss)) fit++; }
            Assert.That(total, Is.GreaterThan(500));
            Assert.That(fit, Is.GreaterThan(total / 3), "the boss can still use the streets");
            Assert.That(fit, Is.LessThan(total), "but not every walker node");
        }

        // QA-1 (the recurring wedge cells of run 3): a boss dropped there, with the mech standing 100 m or more away, keeps moving or is dropped in again near the mech;
        // it never stands 6 s at a wall more than 45 m from every mech.
        [TestCase(85, 167), TestCase(101, 77), TestCase(141, 277)]
        public void Boss_DoesNotWedge_AtTheRecurringCells(int x, int z)
        {
            var r = new Raid(HlTune.Seed, 1, waves: false); r.Dev.God = true;
            for (int i = 0; i < 200; i++) r.Step(new[] { default(PilotInput) });
            r.Enemies.Clear();
            var m = r.Mechs[0]; var b = r.SpawnAt(EnemyKind.Boss, false, x, z);
            float wx = b.X, wz = b.Z, still = 0, worst = 0;
            for (int k = 0; k < 90 * FixedClock.Hz && b.Alive; k++)
            {
                r.Step(new[] { default(PilotInput) }); r.Events.Clear();
                float dm = Mathf.Sqrt((b.X - m.X) * (b.X - m.X) + (b.Z - m.Z) * (b.Z - m.Z));
                if (b.Dropping || b.State != EState.Hunt || dm < 45f || (b.X - wx) * (b.X - wx) + (b.Z - wz) * (b.Z - wz) > 1.5f * 1.5f) { wx = b.X; wz = b.Z; still = 0; }
                else still += FixedClock.Dt;
                worst = Mathf.Max(worst, still);
            }
            Assert.That(worst, Is.LessThan(6f), $"the boss stood {worst:0.0} s at ({b.X:0},{b.Z:0})");
        }
    }
}
