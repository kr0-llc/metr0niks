using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D121 (the uplink area, design/city-planning.md section 11) as the sim carves it: one rule per test. The layout's own checks are in
    // Gen/Tests/RaidGenTests (Uplink_*).
    public class HardlightUplinkAreaTests
    {
        static District Make(List<HlEvent> ev = null) => new District(HlTune.Seed, ev ?? new List<HlEvent>());

        static int PropVoxels(District d, Prop p)
        {
            int n = 0;
            for (int y = 1 + p.Y; y < 1 + p.Y + p.H; y++)
                for (int z = p.Z; z < p.Z + p.D; z++)
                    for (int x = p.X; x < p.X + p.W; x++) if (d.Grid.Get(x, y, z) != 0) n++;
            return n;
        }

        // Every breakable of the edge band is one Block chunk holding exactly its own voxels.
        [Test]
        public void EachBreakable_IsOneChunk()
        {
            var d = Make();
            Assert.AreEqual(31, d.Level.Props.Count);
            for (int k = 0; k < d.Level.Props.Count; k++)
            {
                var c = d.Chunks[d.PropChunk[k]]; var p = d.Level.Props[k];
                Assert.AreEqual(ChunkKind.Block, c.Kind, $"{p.Kind}");
                Assert.AreEqual(PropVoxels(d, p), c.Cells.Count, $"{p.Kind} at {p.X},{p.Z}");
            }
        }

        // ... and one blow of the boss's plow breaks any of them (HlTune.PropHpMax = HlRoster.BossPlow), the monument included.
        [Test]
        public void OneBlowOfThePlow_BreaksAnyBreakable()
        {
            Assert.AreEqual(HlRoster.BossPlow, HlTune.PropHpMax);
            var d = Make();
            for (int k = 0; k < d.Level.Props.Count; k++)
            {
                var c = d.Chunks[d.PropChunk[k]];
                Assert.LessOrEqual(c.MaxHp, HlRoster.BossPlow, $"{d.Level.Props[k].Kind}");
                int i = c.Cells[0], x = i % d.Grid.W, z = (i / d.Grid.W) % d.Grid.D, y = i / (d.Grid.W * d.Grid.D);
                Assert.IsTrue(d.Damage(x, y, z, HlRoster.BossPlow, -1), $"{d.Level.Props[k].Kind} breaks");
            }
        }

        // The station, the queue canopy and the colonnade stand on capped pillar pairs: each pillar cell is a Pillar chunk, its cap beam holds both
        // pillars of the pair, and the spans either side hold that cap.
        [Test]
        public void TheNewDecks_StandOnCappedPillarPairs()
        {
            var d = Make(); var lv = d.Level;
            Assert.AreEqual(4, lv.Decks.Count, "transit, station, queue canopy, colonnade");
            for (int k = 1; k < lv.Decks.Count; k++)
            {
                var dk = lv.Decks[k];
                foreach (int p in dk.Pairs)
                {
                    int u = p, w = dk.A0 + 2, y = 1 + dk.Floor + 1, capY = dk.Top - 2;   // a pillar cell one metre up; the cap beam's grid row
                    var pil = dk.AlongX ? d.ChunkAtCell(u, y, w) : d.ChunkAtCell(w, y, u);
                    var cap = dk.AlongX ? d.ChunkAtCell(u, capY, dk.A0 + 1) : d.ChunkAtCell(dk.A0 + 1, capY, u);
                    Assert.IsNotNull(pil, $"deck {k} pair {p}"); Assert.AreEqual(ChunkKind.Pillar, pil.Kind, $"deck {k} pair {p}");
                    Assert.IsNotNull(cap); Assert.AreEqual(ChunkKind.Cap, cap.Kind, $"deck {k} pair {p}");
                    Assert.AreEqual(2, cap.Holds.Count); CollectionAssert.Contains(cap.Holds, pil.Id);
                    int holders = 0; foreach (var c in d.Chunks) if (c.Kind == ChunkKind.Span && c.Holds.Contains(cap.Id)) holders++;
                    Assert.AreEqual(2, holders, $"deck {k} pair {p}: the spans either side");
                }
            }
        }

        // The stopped metroliner rides its spans: a train car's voxels belong to the span under it, so when that span's pillar pairs go, the car falls with it.
        [Test]
        public void TheStoppedTrain_FallsWithItsSpan()
        {
            var ev = new List<HlEvent>(); var d = Make(ev); var dk = d.Level.Decks[1];
            int x = dk.A0 + 9, y = 1 + RaidGen.StationTop + 1, z = d.Level.Extract[2];
            Assert.AreEqual(Ink.Tram, d.Grid.Get(x, y, z));
            var span = d.ChunkAtCell(x, y, z);
            Assert.AreEqual(ChunkKind.Span, span.Kind, "the car is part of its span");
            foreach (int capId in span.Holds) foreach (int pid in new List<int>(d.Chunks[capId].Holds)) if (d.Chunks[pid].State == ChunkState.Standing) d.Break(d.Chunks[pid]);
            Assert.AreEqual(ChunkState.Creaking, span.State, "with its pairs gone, the span creaks");
            for (int t = 0; t < 4 * 60; t++) d.Step(1f / 60f);
            Assert.AreEqual(0, d.Grid.Get(x, y, z), "the car fell with its span");
            Assert.Greater(d.SpansFallen, 0);
        }

        // Ten or more slam pillars (Pillar chunks under a standing cap) stand 58 to 90 m from the terminal (city-planner F1: none within 200 m before).
        [Test]
        public void TenSlamPillars_StandNearTheZone()
        {
            var d = Make(); int ex = d.Level.Extract[0], ez = d.Level.Extract[2], n = 0;
            var capped = new HashSet<int>();
            foreach (var c in d.Chunks) if (c.Kind == ChunkKind.Cap) foreach (int p in c.Holds) capped.Add(p);
            foreach (var c in d.Chunks)
            {
                if (c.Kind != ChunkKind.Pillar || !capped.Contains(c.Id)) continue;
                float dx = c.CentreX - ex, dz = c.CentreZ - ez, dist = (float)System.Math.Sqrt(dx * dx + dz * dz);
                if (dist >= 58f && dist <= 90f) n++;
            }
            Assert.GreaterOrEqual(n, 10);
        }

        // The landing pickers can ask the district for its pockets: PocketAt finds the pocket a node is in, -1 off them.
        [Test]
        public void ThePockets_AreOnTheLevelForTheLandingPickers()
        {
            var lv = Make().Level;
            Assert.GreaterOrEqual(lv.Pockets.Count, 4);
            var p = lv.Pockets[0];
            Assert.AreEqual(0, lv.PocketAt(p.X, p.Z));
            Assert.AreEqual(-1, lv.PocketAt(lv.Extract[0], lv.Extract[2]));
        }
    }
}
