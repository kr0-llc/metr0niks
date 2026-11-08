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

        // Damage that breaks the chunk, as `by` (-1: an enemy), through the district's damage path.
        static void Shoot(Raid r, Chunk c, int by)
        {
            int i = c.Cells[0], W = r.District.Grid.W, D = r.District.Grid.D;
            r.District.Damage(i % W, i / (W * D), (i / W) % D, c.Hp + 1f, by);
        }

        [Test]
        public void WreckingCrew_AChunkAnEnemyBroke_DoesNotCount()
        {
            var r = Quiet(Contract.WreckingCrew);
            Shoot(r, ABlock(r), -1);
            Run(r, 1);
            Assert.AreEqual(0, r.ContractProgress);
        }

        [Test]
        public void WreckingCrew_CountsTheBlocksAMechShotOut_NotTheWholeChunk()
        {
            var r = Quiet(Contract.WreckingCrew, 2);
            var c = ABlock(r); int cells = c.Cells.Count;
            Shoot(r, c, 1);
            Run(r, 1);
            int want = (int)(cells * HlTune.BlocksAtBreak);
            Assert.AreEqual(want, r.Stats.Total(1).Blocks, "a chunk breaks at 20% of its blocks lost: those are the ones shot out");
            Assert.AreEqual(0, r.Stats.Total(0).Blocks);
            Assert.AreEqual(want, r.ContractProgress);
        }

        [Test]
        public void WreckingCrew_HalfAChunksHealth_IsHalfItsShare()
        {
            var r = Quiet(Contract.WreckingCrew);
            var c = ABlock(r); int cells = c.Cells.Count; int i = c.Cells[0], W = r.District.Grid.W, D = r.District.Grid.D;
            r.District.Damage(i % W, i / (W * D), (i / W) % D, c.MaxHp * 0.5f, 0);
            Assert.AreEqual((int)(cells * HlTune.BlocksAtBreak * 0.5f), r.Stats.Total(0).Blocks);
        }

        [Test]
        public void WreckingCrew_StaysOpenUntil400_ThenPays()
        {
            var r = Quiet(Contract.WreckingCrew);
            int blocks = 0;
            foreach (var c in r.District.Chunks.Where(c => c.Kind == ChunkKind.Block && c.State == ChunkState.Standing && c.Cells.Count > 0).ToList())
            {
                if (blocks >= r.Rules.ContractBlocks) break;
                if (c.State != ChunkState.Standing) continue;
                Shoot(r, c, 0);
                Run(r, 1);
                blocks = r.Stats.Total(0).Blocks;
                Assert.AreEqual(blocks >= r.Rules.ContractBlocks, r.ContractDone, "done exactly at 400");
            }
            Assert.AreEqual(LevelPlan.Pay(r.Rules, 1), r.Mechs[0].Scrap);
        }

        [Test]
        public void TheContractIsShared_TwoPilotsOneSpanEach_DropTwo()
        {
            var r = Quiet(Contract.BringItDown, 2);
            r.Stats.At(0, 1).Spans = 1; r.Stats.At(1, 1).Spans = 1;
            Run(r, 1);
            Assert.IsTrue(r.ContractDone);
            Assert.AreEqual(LevelPlan.Pay(r.Rules, 1), r.Mechs[0].Scrap); Assert.AreEqual(LevelPlan.Pay(r.Rules, 1), r.Mechs[1].Scrap);
        }

        [Test]
        public void ThePay_GoesOnlyToTheLivingMechs()
        {
            var r = Quiet(Contract.BringItDown, 2); r.Dev.God = true;
            r.Mechs[1].Dead = true;
            r.Stats.At(0, 1).Spans = 2;
            Run(r, 1);
            Assert.IsTrue(r.ContractDone);
            Assert.AreEqual(LevelPlan.Pay(r.Rules, 1), r.Mechs[0].Scrap);
            Assert.AreEqual(0, r.Mechs[1].Scrap);
        }

        [Test]
        public void TheHash_CoversContractGoal()
        {
            var a = Quiet(Contract.BringItDown); var b = Quiet(Contract.BringItDown);
            Assert.AreEqual(a.StateHash(), b.StateHash());
            b.ContractGoal = 99;
            Assert.AreNotEqual(a.StateHash(), b.StateHash());
        }

        [Test]
        public void HardlightsCheck_KnowsTheDistrictHasSpans_AndANoSpanDistrictDrawsNoBringItDown()
        {
            var r = Quiet(Contract.FullCombo);
            Assert.Greater(r.District.SpanCount, 0);
            Assert.IsTrue(r.District.ContractCheck(r.Rules)(1, Contract.BringItDown));
            for (int seed = 1; seed <= 200; seed++)
                for (int lv = 1; lv <= 5; lv++)
                    Assert.AreNotEqual(Contract.BringItDown, LevelPlan.For(seed, lv, (l, c) => LevelPlan.Feasible(r.Rules, l, c, false)).Contract);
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
