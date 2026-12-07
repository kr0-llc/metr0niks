using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D278 (2): the field repair droids' fixed spots (ext.droids, MapDroids). The Undercity holds 6 (4 repair, 2 Overclock; 3 broken) in
    // bands 2 to 4; the Foundry 4 (3 repair, 1 Overclock; 2 broken); First Light none. Every spot stands on a nav node (its floor), 12 m or more
    // from every relay, vault door and the terminal, outside the Uplink's clear disc, 40 m or more from the others.
    public class HardlightDroidSpotsTests
    {
        const float Clear = 12f, Apart = 40f;

        static Raid Undercity() { var r = new Raid(HlTune.Seed, 1, false); r.Step(null); return r; }
        static Raid Foundry() { var r = new Raid(RaidSpec.Uplink(2).With(s => s.Profile = ProfileId.FoundryBelt), 77, 1, true, 4242); r.Step(null); return r; }

        static float Plan(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        static void Counts(Raid r, int n, int repair, int broken)
        {
            Assert.AreEqual(n, r.Droids.Count, "droids");
            int rep = 0, br = 0; foreach (var d in r.Droids) { if (d.Type == PodType.Repair) rep++; if (d.State == DroidState.Broken) br++; }
            Assert.AreEqual(repair, rep, "repair droids"); Assert.AreEqual(n - repair, n - rep, "Overclock droids");
            Assert.AreEqual(broken, br, "broken at the start");
        }

        static void Spots(Raid r)
        {
            var nav = r.Nav;
            foreach (var d in r.Droids)
            {
                string at = $"droid {d.Index} ({d.X}, {d.Floor}, {d.Z})";
                bool onNode = false;
                for (int n = 0; n < nav.Count && !onNode; n++)
                    onNode = nav.Alive[n] && nav.NY[n] == (int)d.Floor && Math.Abs(nav.NX[n] + 0.5f - d.X) <= 1.5f && Math.Abs(nav.NZ[n] + 0.5f - d.Z) <= 1.5f;
                Assert.IsTrue(onNode, at + ": on a nav node at its floor");
                foreach (var g in r.Relays) Assert.GreaterOrEqual(Plan(d.X, d.Z, g.X, g.Z), Clear, at + ": clear of relay " + g.Index);
                foreach (var v in r.Vaults) Assert.GreaterOrEqual(Plan(d.X, d.Z, v.X, v.Z), Clear, at + ": clear of vault " + v.Index);
                Assert.GreaterOrEqual(Plan(d.X, d.Z, r.ExtractX, r.ExtractZ), RaidGen.ClearR, at + ": outside the Uplink's clear disc");
                foreach (var o in r.Droids) if (o.Index > d.Index) Assert.GreaterOrEqual(Plan(d.X, d.Z, o.X, o.Z), Apart, at + ": apart from droid " + o.Index);
            }
        }

        [Test]
        public void TheUndercity_HoldsSix_FourRepair_ThreeBroken()
        {
            var r = Undercity(); Counts(r, 6, 4, 3);
        }

        [Test]
        public void TheUndercitysSpots_StandOnTheFloor_ClearOfTheObjectives_AndApart()
        {
            Spots(Undercity());
        }

        [Test]
        public void TheUndercitysDroids_StandInBandsTwoToFour()
        {
            var r = Undercity(); var b = AuthoredMap.LoadCached("undercity").Bands;
            foreach (var d in r.Droids) Assert.IsTrue(d.X >= b[0] && d.X < b[3], $"droid {d.Index} at x {d.X}: bands 2 to 4 are x {b[0]} to {b[3]}");
        }

        [Test]
        public void TheFoundry_HoldsFour_ThreeRepair_TwoBroken()
        {
            var r = Foundry(); Counts(r, 4, 3, 2);
        }

        [Test]
        public void TheFoundrysSpots_StandOnTheFloor_ClearOfTheObjectives_AndApart()
        {
            Spots(Foundry());
        }

        [Test]
        public void FirstLight_HasNone()
        {
            var r = new Raid(RaidSpec.FirstLightMission(1), 77, 1); r.Step(null);
            Assert.AreEqual(0, r.Droids.Count);
        }

        [Test]
        public void TheDroidsAreMarksAppendedLast_SoNoOlderMarkMoves()
        {
            foreach (var name in new[] { "undercity", "foundry" })
            {
                var r = name == "undercity" ? Undercity() : Foundry(); var marks = r.Level.Marks;
                int first = marks.FindIndex(m => m.Kind == MarkKind.Droid);
                Assert.GreaterOrEqual(first, 0, name);
                for (int i = first; i < marks.Count; i++) Assert.AreEqual(MarkKind.Droid, marks[i].Kind, name + ": nothing after the droids");
                Assert.AreEqual(MapDroids.Read(AuthoredMap.LoadCached(name)).Count, marks.Count - first, name);
            }
        }

        [Test]
        public void ABadRow_IsRefused()
        {
            var spec = new MapSpec { L = 100, D = 100, H = 40 };
            var bad = new MapExt(); bad.Ints["x"] = 10; bad.Ints["y"] = 0; bad.Ints["z"] = 10; bad.Strs["kind"] = "shield";
            spec.Ext[MapDroids.ExtName] = new List<MapExt> { bad };
            Assert.Throws<FormatException>(() => MapDroids.Read(spec), "an unknown kind");
            bad.Strs["kind"] = "repair"; bad.Ints["x"] = 100;
            Assert.Throws<FormatException>(() => MapDroids.Read(spec), "outside the map");
            bad.Ints["x"] = 10;
            Assert.AreEqual(1, MapDroids.Read(spec).Count);
        }
    }
}
