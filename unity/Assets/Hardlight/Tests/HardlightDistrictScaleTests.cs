using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // The district is big and open enough for a 6.5 m mech, walkers, Bulwarks and the boss (kr0, 2026-11-03: "less dense and physically
    // bigger. we need more room for the mech, enemy, runners to run. right now they collide with things"). The generator's own layout
    // tests (lanes, slots, size) are in Gen/Tests/RaidGenTests.cs; these are the ones that need the sim: nav, spawns, pods, first contact.
    public class HardlightDistrictScaleTests
    {
        [Test]
        public void LogDistrictStats()
        {
            var d = new District(HlTune.Seed, null); var g = d.Grid;
            int blocks = 0, solid = 0;
            foreach (var c in d.Chunks) if (c.Kind == ChunkKind.Block) blocks++;
            foreach (var b in g.Cells) if (b != 0) solid++;
            var items = HlDressing.Place(d, HlTune.Seed);
            var byKind = new Dictionary<HlDressing.Kind, int>();
            foreach (var it in items) { byKind.TryGetValue(it.Kind, out int n); byKind[it.Kind] = n + 1; }
            var s = ""; foreach (var kv in byKind) s += $" {kv.Key}={kv.Value}";
            var nav = new Nav(g);
            int px = d.Level.PodX, cov = 0, comps = 0; var seen = new bool[px * g.D];
            for (int z = 0; z < g.D; z++) for (int x = 0; x < px; x++) if (g.Get(x, 2, z) != 0) cov++;
            var st = new Stack<int>();
            for (int z0 = 0; z0 < g.D; z0++) for (int x0 = 0; x0 < px; x0++)
            {
                if (g.Get(x0, 2, z0) == 0 || seen[z0 * px + x0]) continue;
                comps++; seen[z0 * px + x0] = true; st.Push(z0 * px + x0);
                while (st.Count > 0)
                {
                    int i = st.Pop(), x = i % px, z = i / px;
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), nz = z + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (nx < 0 || nz < 0 || nx >= px || nz >= g.D || seen[nz * px + nx] || g.Get(nx, 2, nz) == 0) continue;
                        seen[nz * px + nx] = true; st.Push(nz * px + nx);
                    }
                }
            }
            Debug.Log($"DISTRICT STATS grid {g.W}x{g.D}x{g.H} solid {solid} chunks {d.Chunks.Count} blocks {blocks} dressing {items.Count}:{s} nav nodes {nav.LiveCount} street-level coverage west of the podium {100.0 * cov / (px * g.D):0.0} % footprints {comps} AvA {d.Level.AvA} DeckX {d.Level.DeckX} AvB {d.Level.AvB} PodX {d.Level.PodX}");
        }

        // Nav, from the insertion, for a walker-sized agent (the nav's 5 x 5 m foot and 11 m of air; the mech itself is 3 x 3): the whole route, the podium plaza,
        // the vault and the pad, and the spawn bands all path.
        [Test]
        public void ANavWalkerReachesTheRouteTheBandsAndThePodiumFromTheInsertion()
        {
            foreach (int seed in new[] { 4, 5 })
            {
                var r = new Raid(seed, 1, false, seed);
                var f = new Nav.Field(); var m = r.Mechs[0];
                r.Nav.Flow(f, new[] { r.Nav.NodeAt(m.X, m.Y, m.Z) });
                for (int i = 0; i < r.Level.Route.Length; i++)
                {
                    var p = r.Level.Route[i]; int n = r.Nav.NodeAt(p[0], p[1], p[2]);
                    Assert.GreaterOrEqual(n, 0, $"seed {seed} route point {i} has a nav node");
                    Assert.AreNotEqual(float.MaxValue, r.Nav.PathMetres(f, n), $"seed {seed} route point {i} {p[0]},{p[1]},{p[2]} is reachable on foot");
                }
                // every band has street-level (or deck or podium) ground a walker can reach, and most of the floor in it is reachable
                for (int band = 1; band <= 5; band++)
                {
                    int total = 0, reach = 0;
                    for (int n = 0; n < r.Nav.Count; n++)
                    {
                        if (!r.Nav.Alive[n] || !r.InBand(band, n)) continue;
                        int y = r.Nav.NY[n]; if (y != 1 && y != RaidGen.DeckY + 1 && y != RaidGen.PodY + 1) continue;   // a floor, not a roof
                        total++; if (r.Nav.PathMetres(f, n) != float.MaxValue) reach++;
                    }
                    Assert.Greater(total, 50, $"seed {seed} band {band} has floor");
                    Assert.GreaterOrEqual(reach, total * 0.9f, $"seed {seed} band {band}: {reach} of {total} floor nodes reachable");
                }
                // the pods: 40 to 85 m along the flow from the mech, always one to find at the start of each band
                for (int w = 0; w <= 5; w++)
                {
                    r.Wave = w;
                    int pn = r.podNode();
                    Assert.GreaterOrEqual(pn, 0, $"seed {seed} wave {w}: a pod finds a node");
                    float path = r.Nav.PathMetres(r.Flow, pn);
                    Assert.That(path, Is.InRange(HlTune.PodPathLo, HlTune.PodPathHi), $"seed {seed} wave {w}: the pod is {HlTune.PodPathLo} to {HlTune.PodPathHi} m along the flow");
                }
            }
        }

        // A spawn never lands in a wall: a walker, a Bulwark and the boss each drop in on every band, step until they land, and their whole body
        // (radius, height) is air; and the node a walker is dropped on is one the flow links to a mech.
        [Test]
        public void NoSpawnInsideGeometry()
        {
            foreach (var (code, kind) in new[] { ((byte)1, EnemyKind.Walker), ((byte)5, EnemyKind.Bulwark), ((byte)6, EnemyKind.Boss) })
                for (int band = 1; band <= 5; band++)
                    for (int i = 0; i < 3; i++)
                    {
                        var r = new Raid(4 + i, 1, false, 4); r.Wave = band;
                        if (kind == EnemyKind.Boss) Raid.BossTrace = l => Debug.Log($"HLBOSS band {band} i{i} {l}");
                        int before = r.Enemies.Count; r.Spawn(code); Raid.BossTrace = null;
                        Assert.AreEqual(before + 1, r.Enemies.Count, $"{kind} band {band}");
                        var e = r.Enemies[r.Enemies.Count - 1];
                        var inp = new PilotInput[1]; var m = r.Mechs[0];
                        for (int t = 0; t < 60 * 6 && e.Dropping; t++) { inp[0] = PilotInput.Make(0, 0, m.X + 40, m.Y + HlTune.EyeHeight, m.Z, 0); r.Step(inp); r.Events.Clear(); }
                        Assert.IsFalse(e.Dropping, $"{kind} band {band} landed");
                        Assert.IsFalse(r.Blocked(e.X, e.Z, e.Y, e.R, e.H), $"{kind} band {band}: landed inside geometry at {e.X:0},{e.Y:0},{e.Z:0}");
                    }
        }

        // The boss's drop is a pure function of the seed and the wave: the same raid built twice picks the same spot, and the spot fits the whole body
        // (checked on every band; Mono and .NET must agree, see the HLBOSS trace in NoSpawnInsideGeometry).
        [Test]
        public void TheBossDropIsDeterministicAndFitsItsBody()
        {
            for (int band = 1; band <= 5; band++)
                for (int i = 0; i < 3; i++)
                {
                    float[] at = new float[3];
                    for (int rep = 0; rep < 2; rep++)
                    {
                        var r = new Raid(4 + i, 1, false, 4); r.Wave = band; r.Spawn(6);
                        var e = r.Enemies[r.Enemies.Count - 1];
                        Assert.IsFalse(r.Blocked(e.X, e.Z, r.FloorAt(e.X, e.Z, e.R, e.Y), e.R, e.H), $"band {band} seed {4 + i}: the spawn spot at {e.X:0},{e.Z:0} is inside geometry");
                        if (rep == 0) { at[0] = e.X; at[1] = e.Y; at[2] = e.Z; }
                        else { Assert.AreEqual(at[0], e.X); Assert.AreEqual(at[1], e.Y); Assert.AreEqual(at[2], e.Z, $"band {band} seed {4 + i}: same seed, same drop"); }
                    }
                }
        }

        // The boss (3.7 m round, 2.5 mech heights) has room to charge across the podium plaza: the biggest empty square at its height.
        [Test]
        public void ThePlazaIsOpenForTheBossToCharge()
        {
            foreach (int seed in new[] { 4, 5, 6 })
            {
                var lv = RaidGen.Generate(seed); var g = lv.Grid;
                int pc = lv.PlazaSt + RaidGen.St / 2, plX = lv.PodX, plZ = System.Math.Max(2, System.Math.Min(RaidGen.D - 80 - 2, pc - 40));
                int best = 0; var prev = new int[80 + 1];
                for (int j = 0; j < 80; j++)
                {
                    var cur = new int[80 + 1];
                    for (int i = 0; i < 80; i++)
                    {
                        bool free = true;
                        for (int k = 1; k <= 12 && free; k++) if (g.Get(plX + i, RaidGen.PodY + k, plZ + j) != 0) free = false;
                        if (free) { cur[i + 1] = 1 + System.Math.Min(System.Math.Min(prev[i], prev[i + 1]), cur[i]); best = System.Math.Max(best, cur[i + 1]); }
                    }
                    prev = cur;
                }
                Assert.GreaterOrEqual(best, 24, $"seed {seed}: the biggest empty square on the plaza floor");
            }
        }

        // The dressing stays off the lanes: every crate, bin and dumpster stands at a wall foot where the street across is open for at
        // least LaneWidth; counts are capped.
        [Test]
        public void ClutterStaysOffTheWalkingLanes()
        {
            var d = new District(HlTune.Seed, null); var g = d.Grid;
            var items = HlDressing.Place(d, HlTune.Seed);
            int crates = 0;
            foreach (var it in items)
            {
                if (it.Kind != HlDressing.Kind.Crate) continue;
                crates++;
                int dx = it.Dir == 0 ? 1 : it.Dir == 1 ? -1 : 0, dz = it.Dir == 2 ? 1 : it.Dir == 3 ? -1 : 0;
                int x = Mathf.FloorToInt(it.Pos.x - dx * 0.9f), z = Mathf.FloorToInt(it.Pos.z - dz * 0.9f), y = Mathf.FloorToInt(it.Pos.y - it.Size.y * 0.5f);
                Assert.GreaterOrEqual(HlDressing.FreeRun(g, x, y, z, it.Dir), (int)HlDressing.LaneWidth, $"a crate at {it.Pos} has a clear lane across from it");
            }
            Assert.LessOrEqual(crates, HlDressing.MaxCrates);
            Assert.Greater(crates, 20, "a street is still dressed");
            Assert.LessOrEqual(HlDressing.MaxDumpsters, 14);
        }

        // First contact in a scripted run: an idle mech at the insertion sees a landed enemy within 12 s of the raid start, on several seeds.
        [Test]
        public void FirstContactComesWithin12SecondsOfTheDrop()
        {
            foreach (int seed in new[] { 4, 5, 6, 7 })
            {
                var r = new Raid(seed, 1, true, 4); var m = r.Mechs[0]; float first = -1;
                var inp = new PilotInput[1];
                for (int t = 0; t < 60 * 30 && first < 0; t++)
                {
                    inp[0] = PilotInput.Make(0, 0, m.X + 40, m.Y + HlTune.EyeHeight, m.Z, 0);
                    r.Step(inp); r.Events.Clear();
                    foreach (var e in r.Enemies)
                    {
                        if (!e.Alive || e.Dropping) continue;
                        float dx = e.X - m.X, dz = e.Z - m.Z;
                        if (dx * dx + dz * dz < 220f * 220f && r.Los(m.X, m.Y + HlTune.EyeHeight, m.Z, e.X, e.CentreY, e.Z)) { first = r.Clock; break; }
                    }
                }
                Debug.Log($"HLFIRST seed {seed}: first contact {first:0.0} s");
                Assert.GreaterOrEqual(first, 0f, $"seed {seed}: an enemy came into view");
                Assert.Less(first, DirTune.FirstA1 + 4f, $"seed {seed}: first contact at {first:0.0} s");   // GDD-D228, D229: no roster at the drop; the alert-1 opener lands at FirstA1 (was 12 s with wave 1's roster)
            }
        }
    }
}
