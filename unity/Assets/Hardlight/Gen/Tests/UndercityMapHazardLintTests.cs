using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Hardlight.Gen.Maps;

namespace Hardlight.Gen.Tests
{
    // GDD-D206 slice C (Proposed), design/plans/2026-11-25-shootable-hazards.md sections 4 and 5: the Undercity's crew hazards U1 to U6
    // (undercity.json ext.hazards, written by tools/maps/undercity_compose.py) against the plan's lint rules, on AuthoredMap.Build of the file
    // (one layout: AuthoredMap.MapSeed). One rule per test. Coordinates are file metres; the grid's y is the file's y + 1 (the street's top is
    // grid y 1), and a trigger's y is the grid's own, as the sim's trigger box reads it (FoundryMapLintTests.ShotStands, L13).
    // The sim's numbers this file mirrors (Gen tests cannot see Hardlight.Sim; HardlightUndercityHazardTests checks U4 and U5 in the real sim):
    // RelayTune.PostOff 6, Reach 4, the post angle index x 1.3 + k x pi, HlTune.DroneHover 8, MechRadius 1.56, Raid.BurstUp 2,
    // MissionTune.HazBurstR 10, HazDropDroneY 20, HazDropReachY 6, HazDropShove 8, VaultTune.Reach 4, HlTune.TerminalReach 4.
    public class UndercityMapHazardLintTests
    {
        const double PostOff = 6, DroneHover = 8, RelayReach = 4, MechRadius = 2.4 * 0.65, BurstUp = 2, DropDroneY = 20, DropReachY = 6, Shove = 8;
        const double HoldRing = RelayReach + MechRadius + 2;   // EX-3: the hold ring a splicer, a vault holder or a terminal holder stands in, plus 2 m

        RaidLevel L; MapSpec spec; List<MapHazard> hz;

        [OneTimeSetUp]
        public void Load()
        {
            var file = AuthoredMap.FileSource("undercity");
            Assume.That(file, Is.Not.Null, "Resources/Maps/undercity.json is missing (run from unity/)");
            spec = AuthoredMap.Parse(file);
            L = AuthoredMap.Build(spec, UcKitShapes.Provider, AuthoredMap.MapSeed);
            hz = FoundryMapMissions.Hazards(spec);
        }

        [OneTimeTearDown]
        public void Drop() { L = null; spec = null; hz = null; }

        // What each record serves (plan section 4): a wave band, a relay's approach (ground units) or a relay's posted guards (drones at alert 1).
        enum Serves { Wave, Approach, RelayGuards }
        static readonly Dictionary<string, (Serves what, string relay)> Role = new Dictionary<string, (Serves, string)>
        {
            ["U1"] = (Serves.Wave, null), ["U2"] = (Serves.Wave, null), ["U3"] = (Serves.Approach, "overpass"),
            ["U4"] = (Serves.RelayGuards, "overpass"), ["U5"] = (Serves.RelayGuards, "megablocks"), ["U6"] = (Serves.Wave, null),
        };

        // ---- geometry helpers

        static double Sq(double v) => v * v;
        static Rect2 RectOf(MapHazard h, int k = 0) => new Rect2(Math.Min(h.Rects[4 * k], h.Rects[4 * k + 2]), Math.Min(h.Rects[4 * k + 1], h.Rects[4 * k + 3]), Math.Max(h.Rects[4 * k], h.Rects[4 * k + 2]), Math.Max(h.Rects[4 * k + 1], h.Rects[4 * k + 3]));
        static double RectToPoint(Rect2 r, double x, double z) { double dx = Math.Max(Math.Max(r.X0 - x, 0), x - r.X1), dz = Math.Max(Math.Max(r.Z0 - z, 0), z - r.Z1); return Math.Sqrt(dx * dx + dz * dz); }
        // The plan distance from a hazard's area (its rects, or a burst's disc) to a point: 0 inside.
        static double AreaToPoint(MapHazard h, double x, double z)
        {
            if (h.Kind == "burst") return Math.Max(0, Math.Sqrt(Sq(h.Disc[0] - x) + Sq(h.Disc[1] - z)) - h.Disc[2]);
            double d = double.MaxValue;
            for (int k = 0; 4 * k + 3 < h.Rects.Length; k++) d = Math.Min(d, RectToPoint(RectOf(h, k), x, z));
            return d;
        }
        static double AreaToRect(MapHazard h, Rect2 o)
        {
            if (h.Kind == "burst") return Math.Max(0, RectToPoint(o, h.Disc[0], h.Disc[1]) - h.Disc[2]);
            double d = double.MaxValue;
            for (int k = 0; 4 * k + 3 < h.Rects.Length; k++)
            {
                var r = RectOf(h, k);
                double dx = Math.Max(Math.Max(r.X0 - o.X1, 0), o.X0 - r.X1), dz = Math.Max(Math.Max(r.Z0 - o.Z1, 0), o.Z0 - r.Z1);
                d = Math.Min(d, Math.Sqrt(dx * dx + dz * dz));
            }
            return d;
        }

        // Raid.FloorAt in the grid's frame: the top of the highest solid under the footprint (a square of half-side r) at or below `from`.
        int FloorAt(double x, double z, double r, double from)
        {
            var g = L.Grid; int top = 0;
            for (int cx = (int)Math.Floor(x - r); cx <= (int)Math.Floor(x + r); cx++)
                for (int cz = (int)Math.Floor(z - r); cz <= (int)Math.Floor(z + r); cz++)
                    for (int y = Math.Min(g.H - 1, (int)Math.Floor(from)); y >= 0; y--)
                        if (g.Get(cx, y, cz) != 0) { top = Math.Max(top, y + 1); break; }
            return top;
        }

        List<MapRelay> Relays => spec.Relays;
        MapRelay Relay(string id) => spec.Relays.First(q => q.Id == id);
        int RelayIndex(string id) => spec.Relays.FindIndex(q => q.Id == id);

        // The relay's alert-1 guards: 2 riot drones on posts PostOff out at angle index x 1.3 + k x pi, hovering DroneHover over the floor there.
        List<(double x, double y, double z)> DronePosts(string id)
        {
            var r = Relay(id); int i = RelayIndex(id); double floor = r.Y + 1;
            var o = new List<(double, double, double)>();
            for (int k = 0; k < 2; k++)
            {
                double a = i * 1.3 + k * Math.PI, x = r.X + Math.Cos(a) * PostOff, z = r.Z + Math.Sin(a) * PostOff;
                o.Add((x, FloorAt(x, z, 1.6, floor + 3) + DroneHover, z));
            }
            return o;
        }

        // ---- the records

        [Test]
        public void TheUndercityArmsSixHazards_U1ToU6_InTheUplinkOnly()
        {
            CollectionAssert.AreEqual(new[] { "U1", "U2", "U3", "U4", "U5", "U6" }, hz.Select(h => h.Id).ToArray());
            CollectionAssert.AreEqual(new[] { "burst", "drop", "live", "burst", "drop", "live" }, hz.Select(h => h.Kind).ToArray());
            foreach (var h in hz) Assert.AreEqual("uplink", h.Missions, h.Id);
        }

        // The drone posts hang on the relay's index: the map's order is slum-roof 0, overpass 1, megablocks 2 (the plan's post coordinates assume it).
        [Test]
        public void TheRelayOrderIsSlumRoofOverpassMegablocks()
        {
            CollectionAssert.AreEqual(new[] { "slum-roof", "overpass", "megablocks" }, Relays.Select(q => q.Id).ToArray());
            var marks = L.Marks.Where(m => m.Kind == MarkKind.Relay).ToList();
            Assert.AreEqual(3, marks.Count);
            for (int i = 0; i < 3; i++) Assert.AreEqual((Relays[i].X, Relays[i].Z), (marks[i].X, marks[i].Z), "relay mark " + i + " is the file's relay " + i);
        }

        // ---- kind matches its targets (GF-1, EX-4)

        [Test]
        public void AHazardThatServesARelaysGuards_IsABurstOrADrop_AndPourAndLiveServeOnlyGround()
        {
            var bad = new List<string>();
            foreach (var h in hz)
            {
                Assert.IsTrue(Role.ContainsKey(h.Id), h.Id + " names what it serves in Role");
                var (what, _) = Role[h.Id];
                if (what == Serves.RelayGuards && h.Kind != "burst" && h.Kind != "drop") bad.Add($"{h.Id} ({h.Kind}) serves relay guards (drones at alert 1)");
            }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // A relay hazard can hit a posted guard at alert 1: a drone post inside the burst's sphere (its disc's floor + 2 m, radius r) or over the
        // drop's rect lower than HazDropDroneY.
        [Test]
        public void EachRelayHazard_HitsAPostedAlert1DroneGuard()
        {
            var bad = new List<string>();
            foreach (var h in hz)
            {
                var (what, relay) = Role[h.Id];
                if (what != Serves.RelayGuards) continue;
                bool any = false;
                foreach (var (px, py, pz) in DronePosts(relay))
                {
                    if (h.Kind == "burst")
                    {
                        double cy = FloorAt(h.Disc[0], h.Disc[1], 0.5, h.Trigger[1] + 3) + BurstUp, r = h.Disc[2] - 0.25;   // a quarter metre under the edge
                        if (Sq(px - h.Disc[0]) + Sq(py - cy) + Sq(pz - h.Disc[1]) <= r * r) any = true;
                    }
                    else
                        for (int k = 0; 4 * k + 3 < h.Rects.Length; k++)
                        {
                            var a = RectOf(h, k); double fy = FloorAt(a.X0 + a.W * 0.5, a.Z0 + a.D * 0.5, 0.5, 4);
                            if (px >= a.X0 + 0.25 && px <= a.X1 - 0.25 && pz >= a.Z0 + 0.25 && pz <= a.Z1 - 0.25 && py - fy < DropDroneY) any = true;
                        }
                }
                if (!any) bad.Add($"{h.Id} reaches none of relay {relay}'s drone posts " + string.Join(" ", DronePosts(relay).Select(p => $"({p.x:0.0},{p.y:0.0},{p.z:0.0})")));
            }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // ---- a burst blows up where it stands

        [Test]
        public void ABurstsTriggerIsWithin4mOfItsDiscCentre()
        {
            foreach (var h in hz.Where(q => q.Kind == "burst"))
                Assert.LessOrEqual(Math.Sqrt(Sq(h.Trigger[0] - h.Disc[0]) + Sq(h.Trigger[2] - h.Disc[1])), 4.0, h.Id);
        }

        // Every trigger's 3 m box holds a voxel of its prop (the prim the compose script writes): the shot lands on a thing, not on air.
        [Test]
        public void EveryTriggerBoxHoldsItsProp()
        {
            var g = L.Grid;
            foreach (var h in hz)
            {
                bool solid = false;
                for (int x = h.Trigger[0] - 1; x <= h.Trigger[0] + 1 && !solid; x++)
                    for (int y = Math.Max(1, h.Trigger[1] - 1); y <= h.Trigger[1] + 1 && !solid; y++)
                        for (int z = h.Trigger[2] - 1; z <= h.Trigger[2] + 1 && !solid; z++)
                            if (g.Get(x, y, z) != 0) solid = true;
                Assert.IsTrue(solid, h.Id + ": no prop voxel in the trigger's box");
            }
        }

        // ---- the area on walkable floor

        // A drop's or a live floor's every cell is street a mech stands on (floor, then MechHeight of air); a burst's centre too, on the street
        // (not on its own prop or a roof), so the sim's disc floor is the street the wave walks.
        [Test]
        public void EveryAreaIsOnWalkableStreet()
        {
            var g = L.Grid; var bad = new List<string>();
            bool Stand(int x, int z) { if (g.Get(x, 0, z) == 0) return false; for (int y = 1; y <= 7; y++) if (g.Get(x, y, z) != 0) return false; return true; }
            foreach (var h in hz)
            {
                if (h.Kind == "burst")
                {
                    if (!Stand(h.Disc[0], h.Disc[1]) || FloorAt(h.Disc[0], h.Disc[1], 0.5, h.Trigger[1] + 3) != 1) bad.Add($"{h.Id} disc centre not on the street");
                    continue;
                }
                for (int k = 0; 4 * k + 3 < h.Rects.Length; k++)
                {
                    var a = RectOf(h, k); int n = 0;
                    for (int x = a.X0; x < a.X1; x++) for (int z = a.Z0; z < a.Z1; z++) if (!Stand(x, z)) n++;
                    if (n > 0) bad.Add($"{h.Id} rect {k}: {n} of {a.W * a.D} cells not walkable");
                }
            }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // ---- line of sight (GF-6)

        // The places a pilot shoots from, with the feet's grid y: every Route vertex and the route segments between them (every 2 m), the relay
        // spots, and each relay's approach (the relays' "site entry"): the straight walk, every 2 m, from the Route sample nearest the relay to its
        // spot, the feet on the highest floor at or under the relay's floor + 3 m (the street for a street relay).
        List<(double x, int feet, double z)> Viewpoints()
        {
            var o = new List<(double, int, double)>(); var route = new List<(double x, double y, double z)>();
            var r = L.Route;
            for (int i = 0; i < r.Length; i++)
            {
                route.Add((r[i][0], r[i][1], r[i][2]));
                if (i + 1 == r.Length) break;
                double len = Math.Sqrt(Sq(r[i + 1][0] - r[i][0]) + Sq(r[i + 1][2] - r[i][2])); int n = (int)(len / 2);
                for (int k = 1; k < n; k++) { double t = (double)k / n; route.Add((r[i][0] + (r[i + 1][0] - r[i][0]) * t, r[i][1] + (r[i + 1][1] - r[i][1]) * t, r[i][2] + (r[i + 1][2] - r[i][2]) * t)); }
            }
            foreach (var (x, y, z) in route) o.Add((x, 1 + (int)Math.Round(y), z));
            foreach (var q in Relays)
            {
                o.Add((q.X, q.Y + 1, q.Z));
                var near = route.OrderBy(p => Sq(p.x - q.X) + Sq(p.z - q.Z)).First();
                double len = Math.Sqrt(Sq(q.X - near.x) + Sq(q.Z - near.z)); int n = Math.Max(1, (int)(len / 2));
                for (int k = 0; k < n; k++)
                {
                    double t = (double)k / n, x = near.x + (q.X - near.x) * t, z = near.z + (q.Z - near.z) * t;
                    o.Add((x, FloorAt(x, z, 0, q.Y + 1 + 3), z));
                }
            }
            return o;
        }

        // A real shot at a trigger, as FoundryMapLintTests.ShotStands models RaidCombat.Muzzle (feet + 7 x 0.65 - 1.2 x 0.65 up, 4 x 0.65 forward and
        // 2.8 x 0.65 right of a mech facing the aim) into the trigger's 3 m box padded 0.3 m, with the feet at the viewpoint's grid y,
        // stood at the point or 3 or 6 m off it along x or z. True when the box is reached before any voxel.
        bool Sees(double px, int feet, double pz, int[] trigger)
        {
            const double S = 0.65, MuzzleUp = 7 * S - 1.2 * S, Fwd = 4 * S, Side = 2.8 * S, Half = 1.5 + 0.3;
            var g = L.Grid; double cx = trigger[0], cy = trigger[1], cz = trigger[2];
            var aims = new[] { (0.0, 0.0, 0.0), (1.2, 0.0, 0.0), (-1.2, 0.0, 0.0), (0.0, 0.0, 1.2), (0.0, 0.0, -1.2), (0.0, 1.2, 0.0), (0.0, -1.2, 0.0) };
            for (int off = -6; off <= 6; off += 3)
                foreach (var (ox, oz) in new[] { (off, 0), (0, off) })
                {
                    if (off == 0 && oz != 0) continue;
                    double fx = Math.Floor(px) + ox + 0.5, fz = Math.Floor(pz) + oz + 0.5;
                    int ix = (int)Math.Floor(fx), iz = (int)Math.Floor(fz);
                    if (g.Get(ix, feet - 1, iz) == 0 || g.Get(ix, feet, iz) != 0) continue;   // floor under, air at the feet
                    foreach (var (ax, ay, az) in aims)
                    {
                        double tx = cx + ax, ty = cy + ay, tz = cz + az, hx = tx - fx, hzz = tz - fz, hl = Math.Sqrt(hx * hx + hzz * hzz);
                        if (hl < 1e-6) continue;
                        double ux = hx / hl, uz = hzz / hl;
                        double mx = fx + ux * Fwd - uz * Side, my = feet + MuzzleUp, mz = fz + uz * Fwd + ux * Side;
                        double dx = tx - mx, dy = ty - my, dz = tz - mz, len = Math.Sqrt(dx * dx + dy * dy + dz * dz); int n = (int)(len / 0.1) + 1;
                        for (int k = 1; k <= n; k++)
                        {
                            double t = (double)k / n, x = mx + dx * t, y = my + dy * t, z = mz + dz * t;
                            if (Math.Abs(x - cx) <= Half && Math.Abs(y - cy) <= Half && Math.Abs(z - cz) <= Half) return true;
                            if (g.Get((int)Math.Floor(x), (int)Math.Floor(y), (int)Math.Floor(z)) != 0) break;
                        }
                    }
                }
            return false;
        }

        // From 2 or more viewpoints 20 to 60 m out (in plan), a shot from gun height reaches the trigger before any solid (GF-6).
        [Test, Timeout(600000)]
        public void EveryTriggerIsSeenFromTwoViewpoints20To60mOut()
        {
            var bad = new List<string>(); var vp = Viewpoints();
            foreach (var h in hz)
            {
                int n = 0;
                foreach (var (x, feet, z) in vp)
                {
                    double d = Math.Sqrt(Sq(x - h.Trigger[0]) + Sq(z - h.Trigger[2]));
                    if (d < 20 || d > 60) continue;
                    if (Sees(x, feet, z, h.Trigger) && ++n >= 2) break;
                }
                if (n < 2) bad.Add($"{h.Id} seen from {n}");
            }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // ---- hold rings (EX-3), vault doors and the terminal

        // An area stays HoldRing (relay Reach + MechRadius + 2 m) from every relay spot, every vault door and the terminal; a drop adds its 8 m
        // shove. A hazard that serves a relay's posted guards cannot: the posts stand PostOff 6 m from the spot, inside that ring, so the hazard
        // that reaches one reaches the ring too (U4's disc edge is 3.6 m from the overpass relay, U5's rect 2 m from the megablocks relay). Those
        // keep only the spot itself clear (MechRadius: a pilot standing on the relay is never in the area); the sim's EX-3 rule (no shove while
        // holding E) carries the rest, so a partner's trip costs a splicer at most a burst's 20 to 22 or a drop's 60, never the hold. Flagged for the
        // architect (plan section 5 and the hand-off of slice C).
        [Test]
        public void EveryAreaKeepsClearOfTheHoldRings()
        {
            var bad = new List<string>();
            var holds = new List<(string name, double x, double z)>();
            foreach (var q in Relays) holds.Add(("relay " + q.Id, q.X, q.Z));
            foreach (var m in L.Marks) if (m.Kind == MarkKind.Vault) holds.Add(($"vault {m.X},{m.Z}", m.X + 0.5, m.Z + 0.5));
            holds.Add(("terminal", L.Extract[0], L.Extract[2]));
            foreach (var h in hz)
                foreach (var (name, x, z) in holds)
                {
                    double d = AreaToPoint(h, x, z), need = HoldRing + (h.Kind == "drop" ? Shove : 0);
                    var (what, relay) = Role[h.Id];
                    if (what == Serves.RelayGuards && name == "relay " + relay) need = MechRadius;
                    if (d < need) bad.Add($"{h.Id} is {d:0.0} m from {name}, needs {need:0.0}");
                }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // Every area and every trigger 12 m from every vault door (plan section 4).
        [Test]
        public void EveryAreaAndTriggerIs12mFromEveryVaultDoor()
        {
            var bad = new List<string>(); int doors = 0;
            foreach (var m in L.Marks)
            {
                if (m.Kind != MarkKind.Vault) continue;
                doors++;
                foreach (var h in hz)
                {
                    double a = AreaToPoint(h, m.X + 0.5, m.Z + 0.5), t = Math.Sqrt(Sq(h.Trigger[0] - m.X - 0.5) + Sq(h.Trigger[2] - m.Z - 0.5));
                    if (a < 12 || t < 12) bad.Add($"{h.Id} area {a:0.0} m, trigger {t:0.0} m from the vault door at {m.X},{m.Y},{m.Z}");
                }
            }
            Assert.Greater(doors, 0, "the map has vault doors");
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // ---- drop-ins (EX-2)

        // An area stays 15 m from every wave drop-in anchor: the level's spawn pockets and the two insertion spots (the Route's start and its second
        // point, where the Deeper insertion twist lands the crew). The relay response ring (40 to 70 m round each site) is not linted: that annulus
        // would rule out 25 to 85 m round every guard site, and the sim already spares an enemy still dropping in (EX-2).
        [Test]
        public void EveryAreaIs15mFromTheDropInAnchors()
        {
            var bad = new List<string>();
            var anchors = new List<(string, double, double)>();
            foreach (var p in L.Pockets) anchors.Add(($"pocket {p.X},{p.Z}", p.X, p.Z));
            anchors.Add(("insertion", L.Route[0][0], L.Route[0][2])); anchors.Add(("insertion +6", L.Route[0][0] + 6, L.Route[0][2]));
            anchors.Add(("Deeper insertion", L.Route[1][0], L.Route[1][2]));
            foreach (var h in hz) foreach (var (name, x, z) in anchors) { double d = AreaToPoint(h, x, z); if (d < 15) bad.Add($"{h.Id} is {d:0.0} m from the {name}"); }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // ---- bosses (EX-1)

        // An area stays 20 m (in plan) from every band-3 deck span (the deck Juggernaut's span on wave 3), outside the extraction's clear disc and
        // off the podium. The overpass relay stands under the deck, so its two hazards (U3 on its approach, U4 on its drone post) sit under the
        // spans: for them the rule is the floor band instead: their floor reaches no span's top (a body on the deck is never in their band), and the
        // sim's HazBossMul 0.25 (no BossWeakMul) covers the Juggernaut once it rides its span down to the street. Flagged for the architect.
        [Test]
        public void EveryAreaKeepsOffTheDeckSpansTheClearDiscAndThePodium()
        {
            var bad = new List<string>(); int spans = 0;
            foreach (var s in L.Spans)
            {
                if (s.X < L.DeckX - 2 || s.X >= L.AvB + 10 || s.Y < RaidGen.DeckY) continue;   // Raid.SpanInBand: band 3, the deck's top
                spans++;
                var r = new Rect2(s.X, s.Z0, s.X + s.W, s.Z1);
                foreach (var h in hz)
                {
                    double d = AreaToRect(h, r);
                    if (d >= 20) continue;
                    var (what, relay) = Role[h.Id];
                    if (relay == "overpass")
                    {
                        double floor = h.Kind == "burst" ? FloorAt(h.Disc[0], h.Disc[1], 0.5, h.Trigger[1] + 3) : FloorAt(RectOf(h).X0 + RectOf(h).W * 0.5, RectOf(h).Z0 + RectOf(h).D * 0.5, 0.5, 4);
                        if (floor + DropReachY < s.Y + 1) continue;   // the span's top is grid y s.Y + 1
                    }
                    bad.Add($"{h.Id} is {d:0.0} m from the deck span {s.X},{s.Z0}..{s.Z1}");
                }
            }
            Assert.Greater(spans, 0, "the deck has band-3 spans");
            foreach (var h in hz)
            {
                double d = AreaToPoint(h, L.Extract[0], L.Extract[2]);
                if (d < RaidGen.ClearR) bad.Add($"{h.Id} is {d:0.0} m from the terminal, inside the clear disc");
                double x1 = h.Kind == "burst" ? h.Disc[0] + h.Disc[2] : Enumerable.Range(0, h.Rects.Length / 4).Max(k => RectOf(h, k).X1);
                if (x1 > L.PodX) bad.Add($"{h.Id} reaches the podium (x {x1} past {L.PodX})");
            }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }
    }
}
