using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The collections in the raid (GDD-D140 posters, GDD-D141 bestiary, TDD-D45; Proposed, built behind these defaults). The sim records
    // which cuts each pilot tore (Raid.PropagandaCuts) and which monsters spawned (Raid.SeenMask); neither is hashed, and the bank pays
    // the new-poster bonus (Core CollectionTests). One rule per test.
    public class HardlightCollectionTests
    {
        static PropTarget Box(float x0, float y0, float z0, float x1, float y1, float z1, int cut, int chunk = 0) => new PropTarget
        {
            Lx = (int)System.Math.Floor(x0 * 10), Ly = (int)System.Math.Floor(y0 * 10), Lz = (int)System.Math.Floor(z0 * 10),
            Hx = (int)System.Math.Ceiling(x1 * 10), Hy = (int)System.Math.Ceiling(y1 * 10), Hz = (int)System.Math.Ceiling(z1 * 10),
            Chunk = chunk, By = -1, Cut = (byte)cut,
        };

        static Raid Quiet(int players = 1) => new Raid(HlTune.Seed, players, waves: false);

        static Chunk AStandingBlock(Raid r)
        {
            foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Block && c.State == ChunkState.Standing) return c;
            Assert.Fail("no standing block"); return null;
        }

        // a ray from far west to far east along the line z, at height y (crosses every box straddling that line)
        static void Rake(Raid r, int by, float y, float z) => r.propRay(by, -1000f, y, z, 1f, 0f, 0f, 3000f);

        [Test] public void ANewPoster_PaysPropNewPay_InAll()
        {
            Assert.AreEqual(10, HlTune.PropNewPay);
            Assert.AreEqual(HlTune.PropNewPay - HlTune.PropPay, Collection.NewPosterBonus, "the 9 over the tear's 1 bank on extract");
        }

        [Test] public void ATear_SetsTheTearersCutBit()
        {
            var r = Quiet();
            r.SetPropaganda(new[] { Box(0, 0, -1, 1, 2, 1, cut: 3), Box(5, 0, -1, 6, 2, 1, cut: 5) });
            Rake(r, 0, 1f, 0f);
            Assert.AreEqual((1 << 3) | (1 << 5), r.PropagandaCuts(0));
        }

        [Test] public void InCoop_EachPilotGetsOnlyTheCutsTheyTore()
        {
            var r = Quiet(2);
            r.SetPropaganda(new[] { Box(0, 0, -1, 1, 2, 1, cut: 1), Box(0, 0, 9, 1, 2, 11, cut: 2) });
            Rake(r, 0, 1f, 0f); Rake(r, 1, 1f, 10f);
            Assert.AreEqual(1 << 1, r.PropagandaCuts(0)); Assert.AreEqual(1 << 2, r.PropagandaCuts(1));
        }

        [Test] public void AChunkBreak_GivesItsCutsToLastBy()   // exploit-hunter EX-6: the last hit on the chunk takes all its cuts
        {
            var r = Quiet(2); var c = AStandingBlock(r);
            r.SetPropaganda(new[] { Box(0, 0, 0, 1, 1, 1, cut: 4, chunk: c.Id), Box(2, 0, 0, 3, 1, 1, cut: 6, chunk: c.Id) });
            c.LastBy = 1; r.District.Break(c);
            Assert.AreEqual((1 << 4) | (1 << 6), r.PropagandaCuts(1)); Assert.AreEqual(0, r.PropagandaCuts(0));
        }

        [Test] public void AnEnemysCollapse_GivesNobodyACut()
        {
            var r = Quiet(); var c = AStandingBlock(r);
            r.SetPropaganda(new[] { Box(0, 0, 0, 1, 1, 1, cut: 2, chunk: c.Id) });
            c.LastBy = -1; r.District.Break(c);
            Assert.AreEqual(0, r.PropagandaCuts(0));
        }

        [Test] public void ACutOutsideTheCollection_SetsNoBit()
        {
            var r = Quiet();
            r.SetPropaganda(new[] { Box(0, 0, -1, 1, 2, 1, cut: 255) });
            Rake(r, 0, 1f, 0f);
            Assert.IsTrue(r.Propaganda[0].Down); Assert.AreEqual(0, r.PropagandaCuts(0));
        }

        [Test] public void TheCut_IsInTheListHash()
        {
            var a = Quiet(); var b = Quiet();
            a.SetPropaganda(new[] { Box(0, 0, -1, 1, 2, 1, cut: 1) }); b.SetPropaganda(new[] { Box(0, 0, -1, 1, 2, 1, cut: 2) });
            Assert.AreNotEqual(a.StateHash(), b.StateHash());
        }

        [Test] public void TheCutsMask_IsNotHashed()
        {
            var a = Quiet(); var b = Quiet(); var t = Box(0, 0, -1, 1, 2, 1, cut: 1);
            a.SetPropaganda(new[] { t }); b.SetPropaganda(new[] { t });
            Rake(a, 0, 1f, 0f); Rake(b, 0, 1f, 0f);
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }

        // ---- the bestiary (GDD-D141)

        [Test] public void ASpawn_MarksItsKindSeen()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Assert.AreEqual(0, r.SeenMask);
            r.SpawnAt(EnemyKind.Walker, false, m.X + 10f, m.Z);
            r.SpawnAt(EnemyKind.Tick, false, m.X + 12f, m.Z);
            Assert.AreEqual((1 << Collection.Walker) | (1 << Collection.Tick), r.SeenMask);
        }

        [Test] public void ABoss_IsAJuggernaut_UnlessItIsAWarden()
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.SpawnAt(EnemyKind.Boss, false, m.X + 20f, m.Z);
            Assert.AreEqual(1 << Collection.Juggernaut, r.SeenMask);
            var w = Quiet(); var wm = w.Mechs[0];
            var e = w.SpawnAt(EnemyKind.Boss, false, wm.X + 20f, wm.Z);
            e.Boss = BossKind.Warden;   // as RaidWarden.spawnWarden sets it, after dropIn
            Assert.AreEqual(1 << Collection.Warden, w.SeenMask);
        }

        [Test] public void SeenMask_SurvivesTheEnemysDeath()
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.SpawnAt(EnemyKind.Drone, false, m.X + 10f, m.Z);
            r.ClearEnemies();
            Assert.AreEqual(1 << Collection.Drone, r.SeenMask);
        }

        [Test] public void SeenMask_IsNotHashed()
        {
            var a = Quiet(); var b = Quiet();
            ulong h = a.StateHash();
            b.SpawnAt(EnemyKind.Walker, false, b.Mechs[0].X + 10f, b.Mechs[0].Z); b.ClearEnemies();
            Assert.AreEqual(h, a.StateHash()); Assert.AreNotEqual(0, b.SeenMask);
        }

        // ---- what a pilot banks (CampaignExtensions.Collected)

        [Test] public void ADownedPilot_CollectsNothing()
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.SetPropaganda(new[] { Box(0, 0, -1, 1, 2, 1, cut: 1) }); Rake(r, 0, 1f, 0f);
            r.SpawnAt(EnemyKind.Walker, false, m.X + 10f, m.Z);
            CampaignExtensions.Collected(r, 0, out int cuts, out int seen);
            Assert.AreEqual(1 << 1, cuts); Assert.AreEqual(1 << Collection.Walker, seen);
            m.Dead = true;
            CampaignExtensions.Collected(r, 0, out cuts, out seen);
            Assert.AreEqual(0, cuts); Assert.AreEqual(0, seen);
        }

        [Test] public void ADevRaid_CollectsNothing()   // exploit-hunter EX-2
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.SetPropaganda(new[] { Box(0, 0, -1, 1, 2, 1, cut: 1) }); Rake(r, 0, 1f, 0f);
            r.SpawnAt(EnemyKind.Walker, false, m.X + 10f, m.Z);
            r.Dev.God = true;
            CampaignExtensions.Collected(r, 0, out int cuts, out int seen);
            Assert.AreEqual(0, cuts); Assert.AreEqual(0, seen);
            r.Dev.God = false; r.Dev.Used = true;
            CampaignExtensions.Collected(r, 0, out cuts, out seen);
            Assert.AreEqual(0, cuts); Assert.AreEqual(0, seen);
        }

        [Test] public void TheWarden_IsCollectedByPlay_OnlyOnceItsSwitchShips()   // exploit-hunter EX-2: `bosses warden` never fills its card
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.SpawnAt(EnemyKind.Boss, false, m.X + 20f, m.Z).Boss = BossKind.Warden;
            CampaignExtensions.Collected(r, 0, out _, out int seen);
            Assert.AreEqual(WaveTable.WardenSwitch(RulesProfile.Default), (seen & (1 << Collection.Warden)) != 0);
        }

        [Test] public void AnExtract_BanksTheCutsAndTheMonsters_AndPaysTheNewPosterBonus()
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.SetPropaganda(new[] { Box(0, 0, -1, 1, 2, 1, cut: 0), Box(5, 0, -1, 6, 2, 1, cut: 7) }); Rake(r, 0, 1f, 0f);
            r.SpawnAt(EnemyKind.Drone, false, m.X + 10f, m.Z);
            var c = new Campaign(CampaignSave.NewCampaign(7)); c.Save.Records.Posters = 1;   // cut 0 already collected
            int bank = c.Save.Bank;
            c.Advance(r, 0);
            Assert.AreEqual(1 | (1 << 7), c.Save.Records.Posters);
            Assert.AreEqual(1 << Collection.Drone, c.Save.Records.Bestiary);
            Assert.AreEqual(bank + m.Scrap + Collection.NewPosterBonus, c.Save.Bank, "the raid's scrap (the two 1s in it) and one new cut's 9");
        }
    }

#if UNITY_5_3_OR_NEWER
    // TDD-D45: Collection.PosterIds is the State cuts of BoardRefs.Cuts, in order, and the list builder maps each State cut onto its bit.
    public class HardlightCollectionPinTests
    {
        [Test] public void PosterIds_AreTheStateCutsOfBoardRefs_InOrder()
        {
            var ids = new List<string>();
            foreach (var c in Hardlight.Runtime.Dressing.BoardRefs.Cuts) if (c.Fac == Hardlight.Runtime.Dressing.Faction.State) ids.Add(c.Id);
            CollectionAssert.AreEqual(Collection.PosterIds, ids);
        }

        [Test] public void CutOf_MapsStateCutsToTheirBit_AndAdsToNone()
        {
            var cuts = Hardlight.Runtime.Dressing.BoardRefs.Cuts;
            for (int i = 0; i < cuts.Length; i++)
            {
                byte k = Hardlight.Runtime.Dressing.PropagandaTargets.CutOf(i);
                if (cuts[i].Fac == Hardlight.Runtime.Dressing.Faction.State) Assert.AreEqual(Collection.PosterIndex(cuts[i].Id), k);
                else Assert.AreEqual(255, k);
            }
        }
    }
#endif
}
