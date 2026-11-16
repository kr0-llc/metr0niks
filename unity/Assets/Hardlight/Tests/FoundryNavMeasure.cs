using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Hardlight.Gen;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // A measure, not a rule (TDD-D38; review 2026-11-16, round 1, finding 4): what the Foundry Belt costs the sim next to the Undercity on
    // the same seeds. Generate, mesh, the real Nav bake (node count), one flow field from the uplink terminal, and a flow refresh (a
    // rebake of 32 m round the terminal, then the flow again, as a breach does). Nothing asserts; it reports through Assert.Pass.
    // Run: unity command test run --mode EditMode --filter FoundryNavMeasure.
    public class FoundryNavMeasure
    {
        const int Refresh = 32;   // metres of rebake round the terminal for the refresh timing

        [Explicit("a measure for TDD-D38: run by name"), Test]
        public void FoundryAgainstUndercity()
        {
            var s = new StringBuilder();
            foreach (int seed in new[] { 4, 42 })
            {
                var sw = Stopwatch.StartNew();
                var u = RaidGen.Generate(seed); long ug = sw.ElapsedMilliseconds;
                Line(s, "undercity", seed, ug, u.Grid, u.Extract);
                sw.Restart();
                var f = FoundryGen.Generate(seed); long fg = sw.ElapsedMilliseconds;
                Line(s, "foundry", seed, fg, f.Level.Grid, f.T);
            }
            Assert.Pass(s.ToString());
        }

        static void Line(StringBuilder s, string name, int seed, long gen, VoxelGrid g, int[] t)
        {
            var sw = Stopwatch.StartNew();
            var b = new MeshBuffers();
            for (int cz = 0; cz < g.ChunksZ; cz++) for (int cx = 0; cx < g.ChunksX; cx++) GreedyMesher.MeshChunk(g, cx, cz, b);
            long mesh = sw.ElapsedMilliseconds;
            sw.Restart();
            var nav = new Nav(g); long bake = sw.ElapsedMilliseconds;
            int goal = nav.NodeAt(t[0], t[1], t[2]);
            var field = new Nav.Field(); var goals = new List<int> { goal };
            sw.Restart(); nav.Flow(field, goals); long flow = sw.ElapsedMilliseconds;
            int reached = 0; for (int i = 0; i < nav.Count; i++) if (field.Dist[i] != int.MaxValue) reached++;
            sw.Restart();
            nav.Rebake(t[0] - Refresh, t[2] - Refresh, t[0] + Refresh, t[2] + Refresh);
            nav.Flow(field, goals); long refresh = sw.ElapsedMilliseconds;
            s.AppendLine($"{name} seed {seed}: generate {gen} ms, mesh {mesh} ms, nav bake {bake} ms, nodes {nav.Count} (live {nav.LiveCount}), " +
                         $"goal node {goal}, flow {flow} ms reaching {reached}, refresh {refresh} ms");
        }
    }
}
