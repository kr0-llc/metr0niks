using System.Linq;
using Hardlight.Sim;
using NUnit.Framework;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // Garage rework plan, commits 3a and 3b: contracts count only credited work, each one has a done and a fail case. One rule per test.
    public class HardlightContractTests
    {
        static LevelPlan PlanOf(Contract c, int level = 1, Condition k = Condition.HeatWave) => new LevelPlan { Level = level, Contract = c, Condition = k, Twist = Twist.Wave4Elite };
        static Raid Quiet(Contract c, int players = 1, int level = 1) =>
            new Raid(HlTune.Seed, players, false, HlTune.Seed, HlTune.MechSpeed, null, level, PlanOf(c, level));

        static PilotInput Idle(Mech m)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, 0);
        }
        static void Run(Raid r, int ticks)
        {
            var inp = new PilotInput[r.Mechs.Count];
            for (int t = 0; t < ticks; t++) { for (int i = 0; i < inp.Length; i++) inp[i] = Idle(r.Mechs[i]); r.Step(inp); }
        }

        // Breaks both pillars under one end of the first span, as `by` (-1: an enemy did it), and lets the span come down.
        static void DropASpan(Raid r, int by)
        {
            var d = r.District;
            var span = d.Chunks.First(c => c.Kind == ChunkKind.Span && c.State == ChunkState.Standing);
            var cap = d.Chunks[span.Holds[0]];
            foreach (int p in cap.Holds.ToList()) { var pillar = d.Chunks[p]; if (pillar.State != ChunkState.Standing) continue; pillar.LastBy = by; d.Break(pillar); }
            Run(r, FixedClock.Hz * 12);
        }

        static Chunk ABlock(Raid r, int min = 100) => r.District.Chunks.First(c => c.Kind == ChunkKind.Block && c.State == ChunkState.Standing && c.Cells.Count >= min && c.Cells.Count < r.Rules.ContractBlocks);

        // ---- 3a: credit

        [Test]
        public void BringItDown_ASpanAnEnemyBroughtDown_DoesNotCount()
        {
            var r = Quiet(Contract.BringItDown);
            DropASpan(r, -1);
            Assert.Greater(r.District.SpansFallen, 0, "the span fell");
            Assert.AreEqual(0, r.ContractProgress);
        }

        [Test]
        public void BringItDown_ASpanOnPillarsAMechBroke_Counts()
        {
            var r = Quiet(Contract.BringItDown);
            DropASpan(r, 0);
            Assert.Greater(r.ContractProgress, 0);
            Assert.AreEqual(r.ContractProgress, r.Stats.Total(0).Spans);
        }

        [Test]
        public void WreckingCrew_AChunkAnEnemyBroke_DoesNotCount()
        {
            var r = Quiet(Contract.WreckingCrew);
            var c = ABlock(r); c.LastBy = -1; r.District.Break(c);
            Run(r, 1);
            Assert.AreEqual(0, r.ContractProgress);
        }

        [Test]
        public void WreckingCrew_BlocksAreCreditedToTheBreaker()
        {
            var r = Quiet(Contract.WreckingCrew, 2);
            var c = ABlock(r); int cells = c.Cells.Count; c.LastBy = 1; r.District.Break(c);
            Run(r, 1);
            Assert.AreEqual(cells, r.Stats.Total(1).Blocks);
            Assert.AreEqual(0, r.Stats.Total(0).Blocks);
            Assert.AreEqual(cells, r.ContractProgress);
        }

        [Test]
        public void WreckingCrew_FailsOpenUntil400_ThenPays()
        {
            var r = Quiet(Contract.WreckingCrew);
            int blocks = 0;
            foreach (var c in r.District.Chunks.Where(c => c.Kind == ChunkKind.Block && c.State == ChunkState.Standing).ToList())
            {
                if (blocks >= r.Rules.ContractBlocks) break;
                blocks += c.Cells.Count; c.LastBy = 0; r.District.Break(c);
                Run(r, 1);
                Assert.AreEqual(blocks >= r.Rules.ContractBlocks, r.ContractDone, "done exactly at 400");
            }
            Assert.AreEqual(LevelPlan.Pay(r.Rules, 1), r.Mechs[0].Scrap);
        }

        [Test]
        public void FullCombo_ShowsTheBestCombo_AndPaysAtX4()
        {
            var r = Quiet(Contract.FullCombo);
            r.Stats.At(0, 1).BestCombo = 3; Run(r, 1);
            Assert.AreEqual(3, r.ContractProgress); Assert.IsFalse(r.ContractDone);
            r.Stats.At(0, 1).BestCombo = 4; Run(r, 1);
            Assert.IsTrue(r.ContractDone);
        }
    }
}
