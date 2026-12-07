using System.Collections.Generic;
using NUnit.Framework;
using Hardlight.Sim;

namespace Hardlight.Tests
{
    // Slice 1a of design/plans/2026-12-07-level-critique-fixes.md: the apron blocks round the plinth (9 m, file y 20) are breakable District Block
    // chunks, like a lot: the boss and the mechs can bring them down. Engine-free; the shipped Undercity map.
    public class HardlightUndercityPlinthApronBreakTests
    {
        [Test]
        public void EveryApronBlockCellIsAStandingBlockChunkWithHp()
        {
            var d = new District(1, new List<HlEvent>());
            var centres = new[] { new[] { 527, 233 }, new[] { 555, 233 }, new[] { 527, 177 }, new[] { 555, 177 } };
            foreach (var c in centres)
            {
                var ids = new HashSet<int>();
                for (int y = 21; y <= 29; y++) for (int z = c[1] - 4; z <= c[1] + 4; z++) for (int x = c[0] - 4; x <= c[0] + 4; x++)
                    ids.Add(d.ChunkOf[d.Grid.Index(x, y, z)]);
                Assert.IsFalse(ids.Contains(0) || ids.Contains(District.GroundId), $"block {c[0]},{c[1]} is empty or ground");
                foreach (var id in ids)
                {
                    var ch = d.Chunks[id];
                    Assert.AreEqual(ChunkKind.Block, ch.Kind); Assert.AreEqual(ChunkState.Standing, ch.State); Assert.Greater(ch.Hp, 0f);
                }
            }
        }
    }
}
