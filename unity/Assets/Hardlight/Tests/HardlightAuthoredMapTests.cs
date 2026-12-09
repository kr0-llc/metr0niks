using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The authored map's validity (design/plans/2026-11-23-authored-maps.md, Validation; Undercity pass C push 1): the one Undercity map
    // parses, its shapes resolve, its lots sit in bounds without overlaps, its slum streets stay clear, and the walk reaches the terminal,
    // every vault and every relay from the insertion. One map, so no seed sweeps.
    public class HardlightAuthoredMapTests
    {
        static MapSpec Spec => AuthoredMap.LoadCached("undercity");

        [Test]
        public void TheUndercityMapParsesAndItsShapesResolve()
        {
            Assert.IsTrue(AuthoredMap.Has("undercity"));
            var s = Spec;
            Assert.AreEqual("undercity", s.Map);
            Assert.AreEqual((RaidGen.L, RaidGen.D, RaidGen.H), (s.L, s.D, s.H));
            Assert.AreEqual(4, s.Bands.Length);
            for (int i = 1; i < 4; i++) Assert.Greater(s.Bands[i], s.Bands[i - 1], "bands rise");
            foreach (var l in s.Lots)
            {
                Assert.IsTrue(UcKitShapes.Provider.TryGet(l.Shape, out var k), l.Shape);
                Assert.AreEqual(k.Hash, KitStamp.Hash(k), l.Shape);
            }
        }

        // Lots overlap in the plan only as a stack (Undercity look S6): the upper lot stands on the roof of the lower one, its footprint inside the
        // lower footprint, starting at or above three fifths of the lower body's height (only roof spikes pass into it).
        [Test]
        public void LotsSitInBoundsWithoutOverlaps()
        {
            var s = Spec; var rects = new List<int[]>();   // x, z, w, d, y, top
            int stacked = 0;
            foreach (var l in s.Lots)
            {
                UcKitShapes.Provider.TryGet(l.Shape, out var k);
                int w = KitStamp.WX(k, l.Rot, l.ScalePct), d = KitStamp.WZ(k, l.Rot, l.ScalePct), top = KitStamp.Top(k, l.ScalePct);
                Assert.That(l.X >= 0 && l.Z >= 0 && l.X + w <= s.L && l.Z + d <= s.D && l.Y + top <= s.H, $"{l.Shape} at {l.X},{l.Z}");
                foreach (var r in rects)
                {
                    if (!(l.X < r[0] + r[2] && r[0] < l.X + w && l.Z < r[1] + r[3] && r[1] < l.Z + d)) continue;
                    bool on = l.Y >= r[4] + r[5] * 3 / 5 && l.X >= r[0] && l.Z >= r[1] && l.X + w <= r[0] + r[2] && l.Z + d <= r[1] + r[3];
                    Assert.IsTrue(on, $"{l.Shape} at {l.X},{l.Z} overlaps a lot at {r[0]},{r[1]} and does not stand on its roof");
                    stacked++;
                }
                rects.Add(new[] { l.X, l.Z, w, d, l.Y, top });
            }
            Assert.Greater(stacked, 0, "the map has stacked composites");
            foreach (var p in s.Prims) Assert.That(p.X >= 0 && p.Z >= 0 && p.X + p.W <= s.L && p.Z + p.D <= s.D && p.Y + p.H <= s.H, $"prim at {p.X},{p.Z}");
        }

        // Building types (lead 2026-11-23): a stacked composite, or a piece at another scale, is its own type; no type is over 8 % of the buildings, no bare
        // base piece (any scale) is over 8 % at street level, every lot has its own recolour index, and the slum bands hold 190 buildings or more.
        [Test]
        public void NoBuildingTypeIsOverEightPercentAndEveryBuildingHasATint()
        {
            var s = Spec; var types = new Dictionary<string, int>(); var bare = new Dictionary<string, int>(); var tints = new HashSet<int>(); int n = 0, slum = 0;
            foreach (var l in s.Lots)
            {
                Assert.That(l.Tint, Is.InRange(1, 255), $"{l.Shape} at {l.X},{l.Z}");
                if (s.Lots.Count < 255) Assert.IsTrue(tints.Add(l.Tint), $"tint {l.Tint} is on two buildings");
                if (l.X < s.Bands[1]) slum++;   // a stacked upper is a building too
                if (l.Y != 0) continue;
                UcKitShapes.Provider.TryGet(l.Shape, out var k);
                int w = KitStamp.WX(k, l.Rot, l.ScalePct), d = KitStamp.WZ(k, l.Rot, l.ScalePct);
                var ups = new List<string>();
                foreach (var u in s.Lots)
                {
                    if (u.Y == 0) continue;
                    UcKitShapes.Provider.TryGet(u.Shape, out var uk);
                    if (u.X >= l.X && u.Z >= l.Z && u.X + KitStamp.WX(uk, u.Rot, u.ScalePct) <= l.X + w && u.Z + KitStamp.WZ(uk, u.Rot, u.ScalePct) <= l.Z + d) ups.Add(u.Shape + "@" + u.ScalePct + ":" + u.Y);
                }
                string type = l.Shape + "@" + l.ScalePct + (ups.Count > 0 ? " + " + string.Join(",", ups) : "");
                types[type] = (types.TryGetValue(type, out int c) ? c : 0) + 1; n++;
                if (ups.Count == 0) bare[l.Shape] = (bare.TryGetValue(l.Shape, out int b) ? b : 0) + 1;
            }
            foreach (var kv in types) Assert.LessOrEqual(kv.Value * 100, 8 * n, $"type {kv.Key} is {kv.Value} of {n} buildings");
            foreach (var kv in bare) Assert.LessOrEqual(kv.Value * 100, 8 * n, $"bare {kv.Key} is {kv.Value} of {n} buildings");
            Assert.GreaterOrEqual(slum, 190, "the slum bands hold at least 190 buildings");
        }

        // S6b (lead 2026-11-23): a real mix of narrow and wide streets. At least 3 of the map's 14 to 16 m lanes (kind alley, running along z) are walled on both
        // sides for 60 m or more: clear air in the lane at 7 m up, and a building (solid somewhere 2 to 9 m up) within 5 m of each edge, on a run of 60 or more z (a seam of 2 m or less between buildings does not break it).
        [Test]
        public void ThreeLanesAreWalledOnBothSidesFor60mOrMore()
        {
            var s = Spec; var g = AuthoredMap.Build(s, UcKitShapes.Provider, 1).Grid; int y = 8, lanes = 0; string report = "";
            foreach (var r in s.Streets)
            {
                if (r.Kind != "alley" || r.W < 14 || r.W > 16 || r.D < r.W) continue;
                int run = 0, best = 0, gap = 0;
                for (int z = r.Z; z <= r.Z + r.D; z++)
                {
                    bool ok = z < r.Z + r.D;
                    for (int x = r.X; x < r.X + r.W && ok; x++) if (g.Get(x, y, z) != 0) ok = false;
                    bool west = false, east = false;
                    for (int k = 1; k <= 5 && ok; k++)
                        for (int yy = 3; yy <= 10; yy++) { if (g.Get(r.X - k, yy, z) != 0) west = true; if (g.Get(r.X + r.W - 1 + k, yy, z) != 0) east = true; }
                    if (ok && west && east) { run += 1 + gap; gap = 0; best = System.Math.Max(best, run); } else if (run > 0 && ++gap > 2) { run = 0; gap = 0; }   // a seam of up to 2 m between two buildings does not break a wall
                }
                report += $" lane x {r.X} z {r.Z}..{r.Z + r.D}: {best} m;";
                if (best >= 60) lanes++;
            }
            Assert.GreaterOrEqual(lanes, 3, "lanes walled both sides for 60 m or more:" + report);
        }

        // Streets west of the avenue's kerb: nothing at street level and 12 m of headroom over every cell, but the crew hazards' props
        // (GDD-D206 slice C): U1's gas cage stands on the kerb by design, in its trigger's 3 m box (UndercityMapHazardLintTests).
        [Test]
        public void SlumStreetsStayClear()
        {
            var s = Spec; var lv = AuthoredMap.Build(s, UcKitShapes.Provider, 1); var g = lv.Grid;
            int kerb = lv.AvA - 4;
            var props = FoundryMapMissions.Hazards(s);
            foreach (var r in s.Streets)
            {
                if (r.Kind != "street" && r.Kind != "plaza") continue;
                for (int z = r.Z; z < r.Z + r.D; z++)
                    for (int x = r.X; x < System.Math.Min(r.X + r.W, kerb); x++)
                    {
                        if (x >= lv.AvA - 4 && x < lv.AvA + 14 && lv.WestRampZ >= 0) continue;
                        if (props.Exists(h => System.Math.Abs(x - h.Trigger[0]) <= 1 && System.Math.Abs(z - h.Trigger[2]) <= 1)) continue;
                        for (int y = 1; y <= 12; y++) Assert.AreEqual(0, g.Get(x, y, z), $"{r.Kind} at {x},{z} is built over at y {y}");
                    }
            }
        }

        // The walk (the nav a walker uses) reaches the terminal, every vault door and every relay from the insertion.
        [Test]
        public void TheInsertionReachesTheTerminalTheVaultsAndTheRelays()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed); var lv = r.Level;
            var goals = new List<int> { r.Nav.NodeAt(r.Mechs[0].X, r.Mechs[0].Y, r.Mechs[0].Z) };
            Assert.GreaterOrEqual(goals[0], 0, "a node at the insertion");
            r.Nav.Flow(r.Flow, goals);
            int t = r.Nav.NodeAt(lv.Extract[0] + 0.5f, lv.Extract[1] + 1, lv.Extract[2] + 0.5f);
            Assert.That(t >= 0 && r.Flow.Dist[t] != int.MaxValue, "the terminal");
            int vaults = 0;
            foreach (var m in lv.Marks)
            {
                if (m.Kind != MarkKind.Vault && m.Kind != MarkKind.Relay) continue;
                if (m.Kind == MarkKind.Vault) vaults++;
                bool ok = false;
                for (int dz = -6; dz <= 6 && !ok; dz += 2)
                    for (int dx = -6; dx <= 6 && !ok; dx += 2)
                    {
                        int n = r.Nav.NodeAt(m.X + dx + 0.5f, m.Y + 1, m.Z + dz + 0.5f);
                        ok = n >= 0 && r.Flow.Dist[n] != int.MaxValue;
                    }
                Assert.IsTrue(ok, $"{m.Kind} at {m.X},{m.Y},{m.Z} is off the walk");
            }
            Assert.AreEqual(4, vaults, "four vaults");
        }

        // GDD-D197 (kr0 2026-11-23): the map's relays are the level's, every one at every alert, all of them needed; ids unique; each one
        // reached by a walk or one jet from the terminal, outside the clear disc.
        [Test]
        public void TheRelaysAreTheMapsAndAllAreNeeded()
        {
            var s = Spec; var lv = AuthoredMap.Build(s, UcKitShapes.Provider, 1);
            Assert.AreEqual(3, s.Relays.Count, "exactly 3 relays (GDD-D197, kr0 2026-11-23 16:34Z: 'Let's make it 3 relays to activate for all uplink missions')");
            var ids = new HashSet<string>();
            foreach (var r in s.Relays) Assert.IsTrue(r.Id == null || ids.Add(r.Id), $"relay id {r.Id} twice");
            Assert.AreEqual(s.Relays.Count, lv.Marks.FindAll(m => m.Kind == MarkKind.Relay).Count);
            foreach (var r in s.Relays) Assert.IsTrue(lv.Marks.Exists(m => m.Kind == MarkKind.Relay && m.X == r.X && m.Z == r.Z), $"relay {r.Id}");
            var bad = RelaySites.AuthoredViolations(lv);
            Assert.IsEmpty(bad, string.Join("; ", bad));
            foreach (int alert in new[] { 1, 2, 3 })
            {
                var raid = new Raid(HlTune.Seed, 1, false, HlTune.Seed, null, null, alert);
                Assert.AreEqual(s.Relays.Count, raid.RelaysPlaced, $"alert {alert}: every relay stands");
                Assert.AreEqual(s.Relays.Count, raid.RelaysRequired, $"alert {alert}: every relay is needed");
            }
        }

        // Roof routes (kr0 2026-11-23: "We'd expect to jump on roofs too"): the map's roofstep landmarks, in order per route (R). Every step is a flat
        // roof a mech stands on (a 3 x 3 floor at its height, 8 m of air), every rise (the first from the street) within one jet (RelaySites.JetPeak
        // less GenMargin), every gap between two steps' footprints 6 m or less; so each route's top is reachable by jets from the street.
        [Test]
        public void EveryRoofRouteClimbsFromTheStreetOneJetAtATime()
        {
            var s = Spec; var g = AuthoredMap.Build(s, UcKitShapes.Provider, 1).Grid;
            float rise = RelaySites.JetPeak() - RelaySites.GenMargin;
            var routes = new SortedDictionary<int, List<MapMark>>();
            foreach (var m in s.Landmarks) if (m.Kind == "roofstep") { if (!routes.TryGetValue(m.R, out var l)) routes[m.R] = l = new List<MapMark>(); l.Add(m); }
            Assert.GreaterOrEqual(routes.Count, 3, "three roof routes");
            foreach (var kv in routes)
            {
                int prev = 0; MapMark? last = null;
                foreach (var m in kv.Value)
                {
                    bool stand = false;   // somewhere on the roof (spikes and tanks are cover): a 3 x 3 floor at the step's height with 8 m of air
                    for (int cz = m.Z + 1; cz < m.Z + m.D - 1 && !stand; cz++)
                        for (int cx = m.X + 1; cx < m.X + m.W - 1 && !stand; cx++)
                        {
                            bool ok = true;
                            for (int dz = -1; dz <= 1 && ok; dz++) for (int dx = -1; dx <= 1 && ok; dx++)
                            {
                                if (g.Get(cx + dx, m.Y, cz + dz) == 0) ok = false;
                                for (int k = 1; k <= 8 && ok; k++) if (g.Get(cx + dx, m.Y + k, cz + dz) != 0) ok = false;
                            }
                            stand = ok;
                        }
                    Assert.IsTrue(stand, $"route {kv.Key}: no standing room on the roof at {m.X},{m.Z} (y {m.Y})");
                    int pad = TightRoof(m) ? 1 : LandPad;
                    Assert.IsTrue(CleanPad(g, m, pad), $"route {kv.Key}: no clean {2 * pad + 1} m landing pad on the roof at {m.X},{m.Z} (y {m.Y}): keep roof clutter at the edges");
                    Assert.LessOrEqual(m.Y - prev, rise, $"route {kv.Key}: the rise to {m.X},{m.Z}");
                    if (last.HasValue)
                    {
                        var a = last.Value;
                        int gx = System.Math.Max(0, System.Math.Max(a.X - (m.X + m.W), m.X - (a.X + a.W))), gz = System.Math.Max(0, System.Math.Max(a.Z - (m.Z + m.D), m.Z - (a.Z + a.D)));
                        Assert.LessOrEqual(System.Math.Max(gx, gz), 6, $"route {kv.Key}: the gap to {m.X},{m.Z}");
                    }
                    prev = m.Y; last = m;
                }
            }
        }

        // GDD-D284 / the mech map guide 3.4 (kr0 2026-12-09, step-up skyline): a route roof keeps its clutter (tanks, vents, crates) at the edges,
        // so its middle is a clean landing: a (2 LandPad + 1) m square of floor at the step's height with 8 m of air, inside the roof's own footprint.
        // Measured 2026-12-09: every route roof has a 5 m pad or more (7 to 9 m from the third step on) except the first roof of routes 1 and 3,
        // an 8 x 8 m Narrow Ramen Shop at 100% with a 3 m pad (the mech's own footprint). Pinned here so they do not shrink; widening them is a map
        // change for kr0 (undercity_compose.py, the route's first piece at 150%).
        const int LandPad = 2;
        static bool TightRoof(MapMark m) => (m.X == 194 && m.Z == 395) || (m.X == 294 && m.Z == 280);
        internal static bool CleanPad(Hardlight.Gen.VoxelGrid g, MapMark m, int k)
        {
            for (int cz = m.Z + k; cz < m.Z + m.D - k; cz++)
                for (int cx = m.X + k; cx < m.X + m.W - k; cx++)
                {
                    bool ok = true;
                    for (int dz = -k; dz <= k && ok; dz++) for (int dx = -k; dx <= k && ok; dx++)
                    {
                        if (g.Get(cx + dx, m.Y, cz + dz) == 0) ok = false;   // the floor (as the standing check above reads it)
                        for (int y = m.Y + 1; y <= m.Y + 8 && ok; y++) if (g.Get(cx + dx, y, cz + dz) != 0) ok = false;
                    }
                    if (ok) return true;
                }
            return false;
        }

        [Test]
        public void TheSameMapBuildsTheSameGridForAnySeed()
        {
            var a = AuthoredMap.Build(Spec, UcKitShapes.Provider, 1).Grid.Hash();
            var b = AuthoredMap.Build(Spec, UcKitShapes.Provider, 99).Grid.Hash();
            Assert.AreEqual(a, b);
        }
    }
}
