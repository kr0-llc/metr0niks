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
        static void DropASpan(Raid r, int by, Chunk span = null)
        {
            var d = r.District;
            if (span == null) span = d.Chunks.First(c => c.Kind == ChunkKind.Span && c.State == ChunkState.Standing);
            var cap = d.Chunks[span.Holds[0]];
            foreach (int p in cap.Holds.ToList()) { var pillar = d.Chunks[p]; if (pillar.State != ChunkState.Standing) continue; pillar.LastBy = by; d.Break(pillar); }
            Run(r, FixedClock.Hz * 12);
        }

// a span clear of the map edge, so the street under it is open
        static Chunk MidSpan(Raid r) => r.District.Chunks.First(c => c.Kind == ChunkKind.Span && c.State == ChunkState.Standing && c.MinZ > 16 && c.MinX > 16 && c.MaxZ < r.District.Grid.D - 16);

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

        // ---- 3b: the GDD's other seven, a failed state, no repeat in a climb

        [Test]
        public void ACountContract_StillOpenAtExtract_Fails()
        {
            var r = Quiet(Contract.Crush);
            r.contractEnd();
            Assert.IsTrue(r.ContractFailed); Assert.IsFalse(r.ContractDone);
            Assert.AreEqual(0, r.Mechs[0].Scrap, "failing costs nothing and pays nothing");
        }

        [Test]
        public void Crush_ThreeKillsUnderOneCollapse_AreCreditedAndPay()
        {
            var r = Quiet(Contract.Crush); r.Dev.Freeze = true; r.Dev.God = true;
            var span = MidSpan(r);
            for (int k = 0; k < 3; k++)
            {
                var e = r.SpawnAt(EnemyKind.Walker, false, span.CentreX + (k - 1) * 3f, span.CentreZ);
                e.Dropping = false; e.Y = r.FloorAt(e.X, e.Z, 0.5f, span.MinY - 4);
            }
            var es = r.Enemies.ToList();
            string before = string.Join("; ", es.Select(e => $"{e.X:0},{e.Y:0},{e.Z:0} hp{e.Hp:0}"));
            DropASpan(r, 0, span);
            string after = string.Join("; ", es.Select(e => $"{e.Alive} {e.X:0},{e.Y:0},{e.Z:0} by{e.LastBy} {e.LastKind}"));
            Assert.GreaterOrEqual(r.Stats.Total(0).BestCrush, 3, $"span {span.MinX}-{span.MaxX},{span.MinY}-{span.MaxY},{span.MinZ}-{span.MaxZ} state {span.State} by {span.LastBy}; before {before}; after {after}");
            Assert.IsTrue(r.ContractDone);
        }

        [Test]
        public void Crush_KillsUnderACollapseAnEnemyStarted_DoNotCount()
        {
            var r = Quiet(Contract.Crush); r.Dev.Freeze = true; r.Dev.God = true;
            var span = MidSpan(r);
            for (int k = 0; k < 3; k++)
            {
                var e = r.SpawnAt(EnemyKind.Walker, false, span.CentreX + (k - 1) * 3f, span.CentreZ);
                e.Dropping = false; e.Y = r.FloorAt(e.X, e.Z, 0.5f, span.MinY - 4);
            }
            DropASpan(r, -1, span);
            Assert.AreEqual(0, r.ContractProgress);
        }

        // A sniper stood on a roof with nothing above, stunned so it holds still; returns it and its roof.
        static (Enemy, Chunk) SniperOnARoof(Raid r)
        {
            var d = r.District;
            var roof = d.Chunks.First(c => c.Kind == ChunkKind.Block && c.State == ChunkState.Standing && c.MinY >= 8 && c.Cells.Count > 200
                && d.ChunkAtCell((int)c.CentreX, c.MaxY + 1, (int)c.CentreZ) == null && d.ChunkAtCell((int)c.CentreX, c.MaxY, (int)c.CentreZ) == c);
            var s = r.SpawnAt(EnemyKind.Sniper, false, (int)roof.CentreX + 0.5f, (int)roof.CentreZ + 0.5f);
            s.Dropping = false; s.Y = roof.MaxY + 1; s.Perch = roof.Id; s.Stag = 999f;
            Run(r, 2);
            return (s, roof);
        }

        [Test]
        public void Eviction_BreakingTheRoofUnderASniper_CountsForTheBreaker()
        {
            var r = Quiet(Contract.Eviction); r.Dev.God = true;
            var (s, roof) = SniperOnARoof(r);
            roof.LastBy = 0; r.District.Break(roof);
            Run(r, FixedClock.Hz * 4);
            Assert.AreEqual(1, r.Stats.Total(0).Evictions);
            Assert.AreEqual(1, r.ContractProgress);
        }

        [Test]
        public void Eviction_ARoofAnEnemyBroke_DoesNotCount()
        {
            var r = Quiet(Contract.Eviction); r.Dev.God = true;
            var (s, roof) = SniperOnARoof(r);
            roof.LastBy = -1; r.District.Break(roof);
            Run(r, FixedClock.Hz * 4);
            Assert.AreEqual(0, r.Stats.Total(0).Evictions);
        }

        [Test]
        public void CleanSweep_EveryPodTaken_PaysAtExtract()
        {
            var r = Quiet(Contract.CleanSweep);
            r.PodsDropped = 5; r.PodsTakenByMechs = 5; Run(r, 1);
            Assert.IsFalse(r.ContractDone, "decided at extract");
            r.contractEnd();
            Assert.IsTrue(r.ContractDone);
        }

        [Test]
        public void CleanSweep_OnePodAnEnemyTook_Fails()
        {
            var r = Quiet(Contract.CleanSweep);
            r.PodsDropped = 2; r.PodsTakenByMechs = 1; r.PodsStolen = 1; Run(r, 1);
            Assert.IsTrue(r.ContractFailed);
            Assert.IsTrue(r.Events.Any(e => e.Type == HlEv.ContractFailed));
        }

        [Test]
        public void Untouchable_Wave3UnderTwentyPercentLost_Passes_ElseFails()
        {
            var r = Quiet(Contract.Untouchable); r.Wave = 3; r.Stats.At(0, 3).Taken = 19;
            r.contractWave(3);
            Assert.IsTrue(r.ContractDone);
            var f = Quiet(Contract.Untouchable); f.Wave = 3; f.Stats.At(0, 3).Taken = 21;
            f.contractWave(3);
            Assert.IsTrue(f.ContractFailed);
        }

        [Test]
        public void CloseShave_ExtractUnder15Percent_Passes_ElseFails()
        {
            var r = Quiet(Contract.CloseShave); r.Mechs[0].Armor = r.Mechs[0].MaxArmor * 0.14f;
            r.contractEnd();
            Assert.IsTrue(r.ContractDone);
            var f = Quiet(Contract.CloseShave); f.Mechs[0].Armor = f.Mechs[0].MaxArmor * 0.5f;
            f.contractEnd();
            Assert.IsTrue(f.ContractFailed);
        }

        [Test]
        public void Blitz_Wave2ClearedInTime_Passes_LateFails()
        {
            var r = Quiet(Contract.Blitz); r.BlitzFrom = 0; r.Tick = FixedClock.Hz * 70;
            r.contractWave(2);
            Assert.IsTrue(r.ContractDone);
            var f = Quiet(Contract.Blitz); f.BlitzFrom = 0; f.Tick = FixedClock.Hz * 76;
            Run(f, 1);
            Assert.IsTrue(f.ContractFailed, "it fails the moment the clock passes 75 s");
        }

        [Test]
        public void RepoMan_APodThiefAMechKills_Counts_OneNobodyKilled_DoesNot()
        {
            var r = Quiet(Contract.RepoMan); r.Dev.Freeze = true;
            var a = r.SpawnAt(EnemyKind.Drone, false, r.Mechs[0].X + 30, r.Mechs[0].Z); a.TookPod = true;
            var b = r.SpawnAt(EnemyKind.Drone, false, r.Mechs[0].X - 30, r.Mechs[0].Z); b.TookPod = true;
            r.hitEnemy(a, 99999, 0, HitKind.Light, Grade.None);
            r.hitEnemy(b, 99999, -1, HitKind.Collapse, Grade.None);
            Run(r, 2);
            Assert.AreEqual(1, r.Stats.Total(0).Repo);
            Assert.AreEqual(1, r.ContractProgress);
        }

        [Test]
        public void ThePlan_NeverRepeatsAContractInAClimb()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                var seen = new System.Collections.Generic.HashSet<Contract>();
                for (int lv = 1; lv <= 5; lv++) Assert.IsTrue(seen.Add(LevelPlan.For(seed, lv).Contract), $"seed {seed} level {lv}");
            }
        }

        [Test]
        public void Eviction_IsNotDrawnWhereNoSniperComes()
        {
            var none = RulesProfile.Default.With(p => { for (int i = 0; i < p.Roster.Length; i++) p.Roster[i][0] = 0; });
            Assert.IsFalse(LevelPlan.Feasible(none, 1, Contract.Eviction));
            Assert.IsTrue(LevelPlan.Feasible(RulesProfile.Default, 1, Contract.Eviction));
            for (int seed = 1; seed <= 200; seed++)
                for (int lv = 1; lv <= 5; lv++)
                    Assert.AreNotEqual(Contract.Eviction, LevelPlan.For(seed, lv, (l, c) => LevelPlan.Feasible(none, l, c)).Contract);
        }

        [Test]
        public void TheHash_CoversTheFailedState()
        {
            var a = Quiet(Contract.Blitz); var b = Quiet(Contract.Blitz);
            Assert.AreEqual(a.StateHash(), b.StateHash());
            b.ContractFailed = true;
            Assert.AreNotEqual(a.StateHash(), b.StateHash());
        }

        [Test]
        public void ContractFailed_IsTheLastEvent()
        {
            Assert.AreEqual((int)HlEv.ContractFailed, System.Enum.GetValues(typeof(HlEv)).Cast<HlEv>().Max(e => (int)e));
        }
    }
}
