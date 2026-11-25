using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Enemy drop edges (lead 2026-11-25; playtest 2026-11-25): an enemy parked on the overpass deck or a roof more than NavMaxDrop above the street had no edge down
    // in the nav graph (Nav.Flow), so it stood there until a mech came up. Now an enemy whose node the ordinary flow does not reach asks the drop-edge field the scripted
    // pilot walks (Raid.FlowDrop, drop edges only, no jets) and walks off the edge. One with an ordinary path never reads it.
    public class HardlightEnemyDropEdgeTests
    {
        static Raid Level(out Mech m)
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1); r.Dev.God = true; r.WavesOn = false; m = r.Mechs[0];
            return r;
        }

        // A roof spot for the mech near (x, z): the nearest flat roof cell 12 m or more up, within 150 m, from which the ordinary flow does NOT reach the node (ex, ey, ez):
        // the case the playtest met (a mech on a roof, enemies on the deck with no ordinary way to it). Pure graph queries (Nav.Flow), no behaviour run.
        static bool RoofSpotWithNoOrdinaryPath(Raid r, float ex, float ey, float ez, out float sx, out float sz)
        {
            var nav = r.Nav; int en = nav.NodeAt(ex, ey, ez); var f = new Nav.Field();
            var cands = new List<(float d, float x, float z, float y)>();
            for (float z = 10; z < RaidGen.D - 10; z += 4) for (float x = 10; x < 520; x += 4)
            {
                float d = (float)Math.Sqrt((x - ex) * (x - ex) + (z - ez) * (z - ez)); if (d > 150f || d < 25f) continue;
                float fl = r.FloorAt(x, z, HlTune.MechRadius, 80f); if (fl < 12f || fl > 40f) continue;
                if (r.Blocked(x, z, fl, HlTune.MechRadius, HlTune.MechHeight)) continue;
                cands.Add((d, x, z, fl));
            }
            cands.Sort((a, b) => a.d.CompareTo(b.d));
            foreach (var c in cands)
            {
                int gn = nav.NodeAt(c.x, c.y, c.z); if (gn < 0) continue;
                nav.Flow(f, new List<int> { gn });
                if (en >= 0 && f.Dist[en] == int.MaxValue) { sx = c.x; sz = c.z; return true; }
            }
            sx = sz = 0; return false;
        }

        static Enemy Spawn(Raid r, EnemyKind kind, float x, float z)
        {
            var e = r.SpawnAt(kind, false, x, z); e.Dropping = false; e.Vy = 0; e.Y = r.FloorAt(x, z, e.R, 80); e.Hp = e.MaxHp = 9999; e.Cd = 99;
            if (kind == EnemyKind.Walker) { e.SprintCd = 99; e.StompCd = 99; }
            return e;
        }

        // Runs until the enemy is on the street (y 2.5 or less); returns the tick it got there, or -1. (`near` is kept for the report only.)
        static int Run(Raid r, Mech m, Enemy e, float near, int maxTicks, out float lowestY, out string end)
        {
            lowestY = e.Y; int arrived = -1;
            for (int t = 0; t < maxTicks && arrived < 0; t++)
            {
                m.CampN = 0; m.CampT = 0;
                r.Step(new[] { PilotInput.Make(0, 0, m.X + 40, m.Y + HlTune.EyeHeight, m.Z, 0) }); r.Events.Clear();
                if (!e.Alive) break;
                lowestY = Math.Min(lowestY, e.Y);
                float dx = e.X - m.X, dz = e.Z - m.Z;
                if (e.Y <= 2.5f) arrived = t;
            }
            end = $"enemy at {e.X:0},{e.Y:0},{e.Z:0} alive {e.Alive}, lowest y {lowestY:0}";
            return arrived;
        }

        static void Place(Raid r, Mech m, float x, float z) { m.X = x; m.Z = z; m.Y = r.FloorAt(x, z, HlTune.MechRadius, 80f); m.Vx = m.Vz = m.Vy = 0; m.Grounded = true; for (int k = 0; k < m.HistX.Length; k++) { m.HistX[k] = m.X; m.HistZ[k] = m.Z; } }

        [Test]
        public void ATickOnTheOverpassDeck_ReachesTheStreetAndClosesOnTheMech()
        {
            var r = Level(out var m); var e = Spawn(r, EnemyKind.Tick, 332, 308);
            Assert.GreaterOrEqual(e.Y, 14f, "the tick stands on the deck at (332, 15, 308)");
            Assert.IsTrue(RoofSpotWithNoOrdinaryPath(r, e.X, e.Y, e.Z, out float sx, out float sz), "a roof for the mech with no ordinary path to the deck");
            Place(r, m, sx, sz);
            int t = Run(r, m, e, 12f, 60 * 40, out _, out string end);
            Assert.GreaterOrEqual(t, 0, "the tick came down and closed on the mech: " + end);
            Assert.Less(t, 60 * 30, "within 30 s (ticks: " + t + ")");
            Assert.Pass($"TICK deck drop: {t} ticks, {end}");
        }

        // A Walker on the deck: its goal with no ordinary path is the mech straight, and the deck's rim holds it; the drop edges bring it to the street.
        [Test]
        public void AWalkerOnTheOverpassDeck_ReachesTheStreet()
        {
            var r = Level(out var m); var e = Spawn(r, EnemyKind.Walker, 332, 308);
            Assert.GreaterOrEqual(e.Y, 14f, "the walker stands on the deck");
            Assert.IsTrue(RoofSpotWithNoOrdinaryPath(r, e.X, e.Y, e.Z, out float sx, out float sz), "a roof for the mech with no ordinary path to the deck");
            Place(r, m, sx, sz);
            int t = Run(r, m, e, 12f, 60 * 60, out _, out string end);
            Assert.GreaterOrEqual(t, 0, "the walker came down to the street: " + end);
            Assert.Less(t, 60 * 40, "within 40 s (ticks: " + t + ")");
            Assert.Pass($"WALKER deck drop: {t} ticks, {end}");
        }

        // The guard: an enemy that has an ordinary path never uses a drop edge (the field is not even built while none is stranded).
        [Test]
        public void AnEnemyWithAnOrdinaryPath_NeverReadsTheDropEdges()
        {
            var r = Level(out var m); var e = Spawn(r, EnemyKind.Walker, 332, 308);
            Place(r, m, 9, 418);   // the insertion: the deck is reachable by the ordinary flow
            int n = r.Nav.NodeAt(e.X, e.Y, e.Z);
            for (int t = 0; t < 60 * 3; t++) { m.CampN = 0; m.CampT = 0; r.Step(new[] { PilotInput.Make(0, 0, m.X + 40, m.Y + HlTune.EyeHeight, m.Z, 0) }); r.Events.Clear(); }
            Assert.AreNotEqual(int.MaxValue, r.Flow.Dist[n], "the ordinary flow reaches the deck from the insertion");
            Assert.IsFalse(r.DropFlowBuilt, "no stranded enemy: the drop-edge field was not built");
        }
    }
}
