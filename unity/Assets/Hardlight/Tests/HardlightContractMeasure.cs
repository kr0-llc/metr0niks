using System.Text;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // A measure, not a rule (garage rework plan, question c): credited blocks per autopilot raid on seeds 4 to 8, before Wrecking crew's goal is set.
    public class HardlightContractMeasure
    {
        [Explicit("a measure for the plan")]
        [Test]
        public void ChunkSizesByKind()
        {
            var r = new Raid(4, 1, false);
            var sb = new StringBuilder();
            foreach (ChunkKind k in System.Enum.GetValues(typeof(ChunkKind)))
            {
                var l = new System.Collections.Generic.List<int>();
                foreach (var c in r.District.Chunks) if (c.Kind == k && c.Cells.Count > 0) l.Add(c.Cells.Count);
                if (l.Count == 0) continue;
                l.Sort(); int below = 0; foreach (var n in l) if (n < 400) below++;
                sb.AppendLine($"{k}: n={l.Count} min={l[0]} p25={l[l.Count / 4]} median={l[l.Count / 2]} p75={l[l.Count * 3 / 4]} max={l[l.Count - 1]} under400={below}");
            }
            Debug.Log("[ContractMeasure]\n" + sb);
            Assert.Pass(sb.ToString());
        }

        [Explicit("a measure for the plan, about a minute a seed")]
        [Test]
        public void BlocksPerRaid_Seeds4To8()
        {
            var sb = new StringBuilder();
            foreach (int level in new[] { 1, 3 })
                for (int seed = 4; seed <= 8; seed++)
                {
                    var r = new Raid(seed, 1, true, HlTune.Seed, HlTune.MechSpeed, null, level, LevelPlan.For(seed, level));
                    var pilot = new HlAutopilot(0); var inp = new PilotInput[1];
                    int fallVox = 0, chunkCells = 0, chunks = 0, broken = 0;
                    r.District.OnFall += c => { if (c.LastBy >= 0) fallVox += c.Cells.Count; };
                    for (int t = 0; t < FixedClock.Hz * 900 && r.State == RaidState.Playing; t++) { inp[0] = pilot.Next(r); r.Step(inp); r.Events.Clear(); }
                    foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Block) { chunks++; chunkCells += c.Cells.Count; }
                    var tot = r.Stats.Total(0);
                    sb.AppendLine($"L{level} seed {seed}: {r.State} wave {r.Wave} t={r.Clock:0}s blocks(broken, credited)={tot.Blocks} chunks={tot.Chunks} spans={tot.Spans} fallVoxCredited={fallVox} districtBroken={r.District.Broken} standingBlockAvgCells={(chunks > 0 ? chunkCells / chunks : 0)}");
                }
            Debug.Log("[ContractMeasure]\n" + sb);
            Assert.Pass(sb.ToString());
        }
    }
}
