using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The collections in the raid (GDD-D140 posters, GDD-D141 bestiary, TDD-D45; Proposed, built behind these defaults). The sim records
    // which cuts each pilot tore (Raid.PropagandaCuts) and which monsters each pilot killed (Raid.KilledMask); neither is hashed, and the bank pays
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

        // ---- the bestiary (GDD-D141; kr0 2026-11-20: "Monster needs a kill to count as discovered"): the kill files it for the last pilot to damage the unit (Enemy.LastBy), per pilot

        // the killing blow by pilot `by` (a collapse hit: no shield, no armour in the way)
        static void Kill(Raid r, Enemy e, int by) { r.hitEnemy(e, 1e9f, by, HitKind.Collapse, Grade.None, ignoreArmor: true); Assert.IsFalse(e.Alive, "killed"); }

        [Test] public void ASpawnAlone_DiscoversNothing()
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.SpawnAt(EnemyKind.Walker, false, m.X + 10f, m.Z); r.SpawnAt(EnemyKind.Boss, false, m.X + 20f, m.Z);
            Assert.AreEqual(0, r.KilledMask(0));
        }

        [Test] public void AKill_FilesItsKind_ForTheKiller()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Kill(r, r.SpawnAt(EnemyKind.Walker, false, m.X + 10f, m.Z), 0);
            Kill(r, r.SpawnAt(EnemyKind.Tick, false, m.X + 12f, m.Z), 0);
            Assert.AreEqual((1 << Collection.Walker) | (1 << Collection.Tick), r.KilledMask(0));
        }

        [Test] public void AnEarlierHit_FilesNothing_TheLastPilotToDamageItDoes()
        {
            var r = Quiet(2); var m = r.Mechs[0];
            var e = r.SpawnAt(EnemyKind.Walker, false, m.X + 10f, m.Z);
            r.hitEnemy(e, 1f, 0, HitKind.Collapse, Grade.None, ignoreArmor: true); Assert.IsTrue(e.Alive);
            Kill(r, e, 1);
            Assert.AreEqual(0, r.KilledMask(0)); Assert.AreEqual(1 << Collection.Walker, r.KilledMask(1));
        }

        [Test] public void InCoop_EachPilotFilesOnlyTheirOwnKills()
        {
            var r = Quiet(2); var m = r.Mechs[0];
            Kill(r, r.SpawnAt(EnemyKind.Drone, false, m.X + 10f, m.Z), 0);
            Kill(r, r.SpawnAt(EnemyKind.Bulwark, false, m.X + 14f, m.Z), 1);
            Assert.AreEqual(1 << Collection.Drone, r.KilledMask(0)); Assert.AreEqual(1 << Collection.Bulwark, r.KilledMask(1));
        }

        [Test] public void AnEnemyFinish_FilesForTheLastPilotToDamageIt()   // exploit-hunter 2026-11-20 EX-3: LastBy is never reset
        {
            var r = Quiet(2); var m = r.Mechs[0];
            var e = r.SpawnAt(EnemyKind.Walker, false, m.X + 10f, m.Z);
            r.hitEnemy(e, 1f, 1, HitKind.Collapse, Grade.None, ignoreArmor: true);
            r.hitEnemy(e, 1e9f, -1, HitKind.Collapse, Grade.None, ignoreArmor: true);
            Assert.IsFalse(e.Alive); Assert.AreEqual(1 << Collection.Walker, r.KilledMask(1)); Assert.AreEqual(0, r.KilledMask(0));
        }

        [Test] public void ADeathNoPilotEverDamaged_FilesNothing()
        {
            var r = Quiet(); var m = r.Mechs[0];
            var e = r.SpawnAt(EnemyKind.Walker, false, m.X + 10f, m.Z);
            r.hitEnemy(e, 1e9f, -1, HitKind.Collapse, Grade.None, ignoreArmor: true);
            Assert.IsFalse(e.Alive); Assert.AreEqual(0, r.KilledMask(0));
        }

        [Test] public void ABossKill_IsAJuggernaut_UnlessItIsAWarden()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Kill(r, r.SpawnAt(EnemyKind.Boss, false, m.X + 20f, m.Z), 0);
            Assert.AreEqual(1 << Collection.Juggernaut, r.KilledMask(0));
            Assert.AreEqual(Collection.Warden, Raid.MonsterBit(new Enemy { Kind = EnemyKind.Boss, W = new WardenState() }));
        }

        [Test] public void AWardenLegOrPlatform_IsNoMonster()
            => Assert.AreEqual(-1, Raid.MonsterBit(new Enemy { Kind = EnemyKind.Part }));

        [Test] public void ARiderSniper_FilesAsASniper()
        {
            var r = Quiet(); var m = r.Mechs[0];
            var e = r.SpawnAt(EnemyKind.Sniper, false, m.X + 10f, m.Z); e.Host = 99; e.Slot = 0;
            Kill(r, e, 0);
            Assert.AreEqual(1 << Collection.Sniper, r.KilledMask(0));
        }

        [Test] public void ACalledUnit_StillFiles()   // a boss-called unit pays nothing (EX-2), but discovery pays nothing either
        {
            var r = Quiet(); var m = r.Mechs[0];
            var e = r.SpawnAt(EnemyKind.Drone, false, m.X + 10f, m.Z); e.Called = true;
            Kill(r, e, 0);
            Assert.AreEqual(1 << Collection.Drone, r.KilledMask(0));
        }

        [Test] public void KilledMask_IsNotHashed()
        {
            var a = Quiet(); var b = Quiet();
            var ea = a.SpawnAt(EnemyKind.Walker, false, a.Mechs[0].X + 10f, a.Mechs[0].Z); var eb = b.SpawnAt(EnemyKind.Walker, false, b.Mechs[0].X + 10f, b.Mechs[0].Z);
            Kill(a, ea, 0); Kill(b, eb, 0);
            Assert.AreEqual(a.StateHash(), b.StateHash()); Assert.AreNotEqual(0, b.KilledMask(0));
        }

        // ---- what a pilot banks (CampaignExtensions.Collected)

        [Test] public void ADownedPilot_CollectsNothing()
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.SetPropaganda(new[] { Box(0, 0, -1, 1, 2, 1, cut: 1) }); Rake(r, 0, 1f, 0f);
            Kill(r, r.SpawnAt(EnemyKind.Walker, false, m.X + 10f, m.Z), 0);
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
            Kill(r, r.SpawnAt(EnemyKind.Walker, false, m.X + 10f, m.Z), 0);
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
            var w = r.SpawnAt(EnemyKind.Boss, false, m.X + 20f, m.Z); w.Boss = BossKind.Warden; w.W = new WardenState();
            Kill(r, w, 0);
            Assert.AreEqual(1 << Collection.Warden, r.KilledMask(0));
            CampaignExtensions.Collected(r, 0, out _, out int seen);
            Assert.AreEqual(WaveTable.WardenSwitch(RulesProfile.Default), (seen & (1 << Collection.Warden)) != 0);
        }

        [Test] public void AnExtract_BanksTheCutsAndTheMonsters_AndPaysTheNewPosterBonus()
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.SetPropaganda(new[] { Box(0, 0, -1, 1, 2, 1, cut: 0), Box(5, 0, -1, 6, 2, 1, cut: 7) }); Rake(r, 0, 1f, 0f);
            Kill(r, r.SpawnAt(EnemyKind.Drone, false, m.X + 10f, m.Z), 0);
            int carried = m.Scrap;   // the tears' 1s (the kill's cubes lie on the ground, not carried)
            var c = new Campaign(CampaignSave.NewCampaign(7)); c.Save.Records.Posters = 1;   // cut 0 already collected
            int bank = c.Save.Bank;
            c.Advance(r, 0);
            Assert.AreEqual(1 | (1 << 7), c.Save.Records.Posters);
            Assert.AreEqual(1 << Collection.Drone, c.Save.Records.Bestiary);
            Assert.AreEqual(bank + carried + Collection.NewPosterBonus, c.Save.Bank, "the raid's scrap (the two 1s in it) and one new cut's 9");
        }

        [Test] public void ADownedPilot_BanksNoMonster()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Kill(r, r.SpawnAt(EnemyKind.Walker, false, m.X + 10f, m.Z), 0);
            m.Dead = true;
            var c = new Campaign(CampaignSave.NewCampaign(7));
            c.Advance(r, 0);
            Assert.AreEqual(0, c.Save.Records.Bestiary);
        }

        // ---- collection round 2 (kr0 2026-11-20): megacorp ads are propaganda; they share the State boards' pay, cap and Crackdown noise

        [Test] public void AnAdTear_SetsItsBit_AndPaysTheTearsOne()
        {
            var r = Quiet(); int before = r.Mechs[0].Scrap;
            r.SetPropaganda(new[] { Box(0, 0, -1, 1, 2, 1, cut: 8), Box(5, 0, -1, 6, 2, 1, cut: 13) });
            Rake(r, 0, 1f, 0f);
            Assert.AreEqual((1 << 8) | (1 << 13), r.PropagandaCuts(0));
            Assert.AreEqual(before + 2 * HlTune.PropPay, r.Mechs[0].Scrap);
        }

        [Test] public void AnAdCut_PaysTheNineMoreAtTheBank()
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.SetPropaganda(new[] { Box(0, 0, -1, 1, 2, 1, cut: 10) }); Rake(r, 0, 1f, 0f);
            var c = new Campaign(CampaignSave.NewCampaign(7)); int bank = c.Save.Bank, carried = m.Scrap;
            c.Advance(r, 0);
            Assert.AreEqual(1 << 10, c.Save.Records.Posters);
            Assert.AreEqual(bank + carried + Collection.NewPosterBonus, c.Save.Bank);
        }

        [Test] public void StateBoardsAndAds_ShareTheCap()
        {
            var r = Quiet(); var list = new List<PropTarget>();
            for (int i = 0; i < HlTune.PropCap + 4; i++) list.Add(Box(i * 2, 0, -1, i * 2 + 1, 2, 1, cut: i % 2 == 0 ? 0 : 9));
            r.SetPropaganda(list); Rake(r, 0, 1f, 0f);
            Assert.AreEqual(HlTune.PropCap, r.PropagandaPaid(0));
            Assert.AreEqual(HlTune.PropCap + 4, r.Stats.Total(0).Propaganda, "past the cap a board still counts");
        }

        // ---- kr0 2026-11-23 (q-collection-at-tear: "Monsters follow posters too"): a kill files the monster at once (HlGame.CollectTorn via KillsFiled)

        static Campaign Save7() => new Campaign(CampaignSave.NewCampaign(7));

        [Test] public void AKill_JoinsTheBestiaryAtOnce_AndPaysNothing()
        {
            var r = Quiet(); var m = r.Mechs[0]; var c = Save7(); int bank = c.Save.Bank;
            Kill(r, r.SpawnAt(EnemyKind.Walker, false, m.X + 10f, m.Z), 0);
            Assert.IsTrue(c.CollectKilled(CampaignExtensions.KillsFiled(r, 0)));
            Assert.AreEqual(1 << Collection.Walker, c.Save.Records.Bestiary); Assert.AreEqual(bank, c.Save.Bank);
        }

        [Test] public void AKillBeforeThePilotGoesDown_StaysFiled()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Kill(r, r.SpawnAt(EnemyKind.Tick, false, m.X + 10f, m.Z), 0);
            m.Dead = true;
            Assert.AreEqual(1 << Collection.Tick, CampaignExtensions.KillsFiled(r, 0), "the kill was made; the fall does not take it back (the bank's Collected still banks no scrap)");
        }

        [Test] public void InCoop_EachMachineFilesOnlyItsOwnPilotsKills()
        {
            var r = Quiet(2); var m = r.Mechs[0]; var host = Save7(); var guest = Save7();
            Kill(r, r.SpawnAt(EnemyKind.Drone, false, m.X + 10f, m.Z), 0);
            Kill(r, r.SpawnAt(EnemyKind.Bulwark, false, m.X + 14f, m.Z), 1);
            host.CollectKilled(CampaignExtensions.KillsFiled(r, 0)); guest.CollectKilled(CampaignExtensions.KillsFiled(r, 1));
            Assert.AreEqual(1 << Collection.Drone, host.Save.Records.Bestiary); Assert.AreEqual(1 << Collection.Bulwark, guest.Save.Records.Bestiary);
        }

        [Test] public void TheWarden_IsFiledAtTheKill_OnlyOnceItsSwitchShips()
        {
            var r = Quiet(); var m = r.Mechs[0];
            var w = r.SpawnAt(EnemyKind.Boss, false, m.X + 20f, m.Z); w.Boss = BossKind.Warden; w.W = new WardenState();
            Kill(r, w, 0);
            Assert.AreEqual(WaveTable.WardenSwitch(RulesProfile.Default), (CampaignExtensions.KillsFiled(r, 0) & (1 << Collection.Warden)) != 0);
        }
    }

#if UNITY_5_3_OR_NEWER
    // TDD-D45, collection round 2: Collection.PosterIds is every cut of BoardRefs.Cuts, in order (State 8, then the 6 megacorp ads),
    // and the list builder maps each cut onto its bit.
    public class HardlightCollectionPinTests
    {
        [Test] public void PosterIds_AreTheCutsOfBoardRefs_InOrder_StateThenAds()
        {
            var ids = new List<string>(); int state = 0;
            foreach (var c in Hardlight.Runtime.Dressing.BoardRefs.Cuts) { ids.Add(c.Id); if (c.Fac == Hardlight.Runtime.Dressing.Faction.State) Assert.AreEqual(state++, ids.Count - 1, "the State cuts come first"); }
            CollectionAssert.AreEqual(Collection.PosterIds, ids);
            Assert.AreEqual(Collection.StateCuts, state);
        }

        [Test] public void CutOf_MapsEveryCutToItsBit()
        {
            var cuts = Hardlight.Runtime.Dressing.BoardRefs.Cuts;
            for (int i = 0; i < cuts.Length; i++) Assert.AreEqual(Collection.PosterIndex(cuts[i].Id), Hardlight.Runtime.Dressing.PropagandaTargets.CutOf(i), cuts[i].Id);
        }
    }
#endif

#if UNITY_5_3_OR_NEWER
    // I3 (kr0's web report row I3): which raids file their tears into the collection at the tear (HlGame.CollectTorn). One rule per test.
    public class HardlightCollectAtTearTests
    {
        static Raid Plain() => new Raid(HlTune.Seed, 1, waves: false);

        [Test] public void APlainRaid_FilesItsTears() => Assert.IsFalse(Hardlight.Runtime.HlGame.CollectsNothing(Plain(), false, false, false));
        [Test] public void ADevCampaign_FilesNothing() => Assert.IsTrue(Hardlight.Runtime.HlGame.CollectsNothing(Plain(), false, true, false));
        [Test] public void ADevRoom_FilesNothing() => Assert.IsTrue(Hardlight.Runtime.HlGame.CollectsNothing(Plain(), false, false, true));
        [Test] public void ARaidAHostDevInputTouched_FilesNothing() { var r = Plain(); r.Dev.Used = true; Assert.IsTrue(Hardlight.Runtime.HlGame.CollectsNothing(r, false, false, false)); }
        [Test] public void ARaidADevSwitchWasOnInAndOffAgain_StillFilesNothing() => Assert.IsTrue(Hardlight.Runtime.HlGame.CollectsNothing(Plain(), false, false, false, devSeen: true));   // the HlGame latch (review finding 4): the switch is off now
        [Test] public void ARaidWithADevSwitchOn_FilesNothing() { var r = Plain(); r.Dev.God = true; Assert.IsTrue(Hardlight.Runtime.HlGame.CollectsNothing(r, false, false, false)); }

    }
#endif

#if UNITY_5_3_OR_NEWER
    // GDD-D144 revised (kr0 2026-11-20): the collection's Vows tab; and kr0's note on GDD-D140 ("note this in the raid receipt"): the
    // receipt's NEW IN BESTIARY line. EditMode, no scene, one rule per test.
    public class HardlightVowsTabTests
    {
        UnityEngine.GameObject root; Hardlight.Runtime.HlGame g;
        [TearDown] public void Drop() { if (root != null) UnityEngine.Object.DestroyImmediate(root); root = null; }

        Hardlight.Runtime.Ui.CollectionScreen OpenVows(int vowsSeen, int chapels)
        {
            var c = new Campaign(CampaignSave.NewCampaign(7)); c.Save.Records.VowsSeen = vowsSeen; c.Save.Records.Chapels = chapels;
            root = new UnityEngine.GameObject("game"); g = root.AddComponent<Hardlight.Runtime.HlGame>(); g.Campaign = c;
            var cs = Hardlight.Runtime.Ui.CollectionScreen.Create(g); cs.Show(true); cs.SetTab(Hardlight.Runtime.Ui.CollectionScreen.Tab.Vows);
            return cs;
        }

        [Test] public void AClickOnAPoster_OpensTheDetail_CollectedOrNot()   // kr0 2026-12-02 (367b2e00): a tile not collected yet opens its shadow and says so
        {
            var cs = OpenVows(0, 0); cs.SetTab(Hardlight.Runtime.Ui.CollectionScreen.Tab.Posters);
            Assert.IsTrue(cs.OpenDetail(3), "an uncollected poster still opens");
            Assert.IsTrue(cs.DetailOpen); StringAssert.Contains("NOT COLLECTED", cs.DetailName.text);
            Assert.IsTrue(cs.CloseDetail());
        }

        // kr0 report 82cb9409: blur undiscovered art more; a click on a monster card opens a details view
        [Test] public void UndiscoveredArt_IsBlurredToAFewPixels_NeverReadable()
        {
            Assert.LessOrEqual(Hardlight.Runtime.Ui.CollectionScreen.BlurSide, 16, "a handful of pixels: a soft shape only");
            var src = new UnityEngine.Texture2D(64, 64); var uv = new UnityEngine.Rect(0, 0, 1, 1);
            try
            {
                var b = Hardlight.Runtime.Ui.CollectionScreen.Blurred("test", src, uv, 1f);
                if (b != null) Assert.LessOrEqual(b.width, Hardlight.Runtime.Ui.CollectionScreen.BlurSide);   // null only with no GPU (batch -nographics)
            }
            finally { UnityEngine.Object.DestroyImmediate(src); }
        }

        [Test] public void AClickOnAMonsterCard_OpensItsDetails_AndBackClosesIt()
        {
            var cs = OpenVows(0, 0); cs.SetTab(Hardlight.Runtime.Ui.CollectionScreen.Tab.Monsters);
            var card = cs.CardRect(0).GetComponent<UnityEngine.UI.Button>();
            Assert.IsNotNull(card, "the card is clickable");
            if (!cs.OpenMonsterDetail(0)) { Assert.Ignore("no portrait art in this run"); }
            Assert.IsTrue(cs.DetailOpen);
            Assert.AreEqual(Hardlight.Runtime.Ui.CollectionScreen.UnknownName, cs.DetailName.text, "undiscovered: locked card");
            Assert.AreEqual(Hardlight.Runtime.Ui.CollectionScreen.Hint, cs.DetailLine.text, "with its hint");
            cs.DetailBack.onClick.Invoke();
            Assert.IsFalse(cs.DetailOpen);
        }

        [Test] public void ADiscoveredMonster_OpensItsNameAndLineInTheDetails()
        {
            var c = new Campaign(CampaignSave.NewCampaign(7)); c.Save.Records.Bestiary = 1;
            root = new UnityEngine.GameObject("game"); g = root.AddComponent<Hardlight.Runtime.HlGame>(); g.Campaign = c;
            var cs = Hardlight.Runtime.Ui.CollectionScreen.Create(g); cs.Show(true); cs.SetTab(Hardlight.Runtime.Ui.CollectionScreen.Tab.Monsters);
            if (!cs.OpenMonsterDetail(0)) Assert.Ignore("no portrait art in this run");
            Assert.AreEqual(cs.CardName(0), cs.DetailName.text); Assert.AreEqual(cs.CardLine(0), cs.DetailLine.text);
            Assert.IsTrue(cs.CloseDetail());
        }

        [Test] public void TheVowsTab_CountsTheVowsSeen()
            => Assert.AreEqual("VOWS 2 OF 10", Hardlight.Runtime.Ui.CollectionScreen.TabLabel(Hardlight.Runtime.Ui.CollectionScreen.Tab.Vows, (1 << 0) | (1 << 7)));

        [Test] public void ASeenVow_ShowsItsNameKindAndExactText()
        {
            var cs = OpenVows((1 << 0) | (1 << 2), 0);
            Assert.AreEqual(10, cs.VowCount);
            Assert.IsTrue(cs.VowShown(0)); Assert.AreEqual("GARDENER", cs.VowName(0)); Assert.AreEqual("BUFF", cs.VowKindText(0)); Assert.AreEqual(Vows.All[0].Text, cs.VowText(0));
            Assert.IsTrue(cs.VowShown(2)); Assert.AreEqual("PRICE", cs.VowKindText(2)); Assert.AreEqual(Vows.All[2].Text, cs.VowText(2));
        }

        [Test] public void AnUnseenVow_IsAQuestionMarkCard_WithNoWords()
        {
            var cs = OpenVows(1 << 0, 0);
            for (int i = 1; i < cs.VowCount; i++)
            {
                Assert.IsFalse(cs.VowShown(i)); Assert.AreEqual("?", cs.VowMark(i));
                Assert.AreEqual("", cs.VowName(i)); Assert.AreEqual("", cs.VowText(i)); Assert.AreEqual("", cs.VowKindText(i));
            }
        }

        [Test] public void TheChapelArt_ShowsOnceSeen_ElseAQuestionMark()
        {
            Assert.IsFalse(OpenVows(0, 0).ChapelShown(0)); Drop();
            Assert.IsTrue(OpenVows(0, 1).ChapelShown(0));
        }

        [Test] public void EveryVowCardAndChapel_SitsInsideTheWall_AndTheChapelRowIsAboveTheCards()
        {
            var w = Hardlight.Runtime.Ui.CollectionScreen.WallSize * 0.5f; var c0 = Hardlight.Runtime.Ui.CollectionScreen.WallCentre;
            var vh = new UnityEngine.Vector2(Hardlight.Runtime.Ui.CollectionScreen.VowW, Hardlight.Runtime.Ui.CollectionScreen.VowH) * 0.5f;
            var ch = new UnityEngine.Vector2(Hardlight.Runtime.Ui.CollectionScreen.ChapelW, Hardlight.Runtime.Ui.CollectionScreen.ChapelH) * 0.5f;
            float topOfCards = float.MinValue;
            for (int i = 0; i < Vows.All.Length; i++)
            {
                var p = Hardlight.Runtime.Ui.CollectionScreen.VowPos(i) - c0;
                Assert.LessOrEqual(UnityEngine.Mathf.Abs(p.x) + vh.x, w.x, "vow " + i); Assert.LessOrEqual(UnityEngine.Mathf.Abs(p.y) + vh.y, w.y, "vow " + i);
                topOfCards = UnityEngine.Mathf.Max(topOfCards, p.y + vh.y);
            }
            for (int i = 0; i < Collection.ChapelArts; i++)
            {
                var p = Hardlight.Runtime.Ui.CollectionScreen.ChapelPos(i) - c0;
                Assert.LessOrEqual(UnityEngine.Mathf.Abs(p.x) + ch.x, w.x); Assert.LessOrEqual(UnityEngine.Mathf.Abs(p.y) + ch.y, w.y);
                Assert.Greater(p.y - ch.y, topOfCards, "the chapel row sits above the vow cards");
            }
        }

        [Test] public void EveryVowText_FitsItsCard()
        {
            var cs = OpenVows(Vows.AllMask, 1); UnityEngine.Canvas.ForceUpdateCanvases();
            for (int i = 0; i < cs.VowCount; i++)
            {
                var texts = new System.Collections.Generic.List<UnityEngine.UI.Text>();
                if (Vows.Kept(i)) { var f = cs.VowFace(i); texts.Add(f.Lore); for (int j = 0; j < Vows.All[i].Stats.Length; j++) texts.Add(f.Stats[j]); }   // GDD-D233 (4): lore and stat rows
                else foreach (var x in cs.VowRect(i).GetComponentsInChildren<UnityEngine.UI.Text>()) if (x.text == Vows.All[i].Text) texts.Add(x);
                Assert.IsNotEmpty(texts, Vows.All[i].Name);
                foreach (var t in texts) Assert.LessOrEqual(t.preferredHeight, t.rectTransform.rect.height + 0.5f, Vows.All[i].Name + ": '" + t.text + "' overflows its card");
            }
        }

        // GDD-D233 (4): a seen kept vow reads lore first, then its icon stat rows; its plain line stays empty
        [Test] public void ASeenKeptVow_ShowsItsLoreAndStatRows()
        {
            var cs = OpenVows(1 << 9, 0); var f = cs.VowFace(9); var v = Vows.All[9];
            Assert.IsTrue(f.Root.gameObject.activeSelf); Assert.AreEqual(v.Lore, f.Lore.text); Assert.AreEqual("", cs.VowText(9));
            for (int j = 0; j < v.Stats.Length; j++) { Assert.AreEqual(v.Stats[j].Text, f.Stats[j].text); Assert.AreEqual(v.Stats[j].Icon, f.IconKeys[j]); }
            Assert.IsFalse(cs.VowFace(0).Root.gameObject.activeSelf, "an unseen vow shows no face");
        }

        // ---- the raid receipt (kr0 2026-11-20 on GDD-D140: "Make sure to note this in the raid receipt")

        static Hardlight.Runtime.Ui.ReportScreen.Snap Snap() => new Hardlight.Runtime.Ui.ReportScreen.Snap { Total = new WaveStats { KillsDrone = 3, ScrapKills = 10, Propaganda = 1, ScrapPropaganda = 1 } };

        [Test] public void ANewMonster_GetsANonScrapReceiptLine_AndTheReceiptStillAddsUp()
        {
            int bank = 10 + 1 + Collection.NewPosterBonus;
            var r = Hardlight.Runtime.Ui.ReportScreen.Receipt(Snap(), bank, 0, 0, 1, 2);
            var row = r.Lines.Find(l => l.Label == "NEW IN BESTIARY · 2");
            Assert.IsNotNull(row.Label, "the bestiary line"); Assert.IsFalse(row.Summed); Assert.AreEqual(0, row.Signed);
            Assert.IsNotNull(r.Lines.Find(l => l.Label == Hardlight.Runtime.Ui.ReportScreen.NewPostersLine(1)).Label, "the posters line too");
            Assert.AreEqual(bank, Hardlight.Runtime.Ui.ReportScreen.Sum(r)); Assert.IsFalse(r.NotBanked);
        }

        [Test] public void NoNewMonster_NoBestiaryLine()
        {
            var r = Hardlight.Runtime.Ui.ReportScreen.Receipt(Snap(), 11, 0, 0, 0, 0);
            Assert.IsFalse(r.Lines.Exists(l => l.Label.StartsWith("NEW IN BESTIARY")));
        }

        [Test] public void AFullReceipt_DropsTheFloorAndCrateLinesBeforeTheBestiaryLine_AndNeverAScrapLine()
        {
            var s = new Hardlight.Runtime.Ui.ReportScreen.Snap { Total = new WaveStats { KillsDrone = 3, ScrapKills = 10, Spans = 1, ScrapCollapse = 4, ScrapPay = 5, Propaganda = 1, ScrapPropaganda = 1 } };
            int bank = 10 + 4 + 5 + 1 + Collection.NewPosterBonus;   // five scrap lines
            var r = Hardlight.Runtime.Ui.ReportScreen.Receipt(s, bank, 7, 0, 1, 1);
            Assert.AreEqual(Hardlight.Runtime.Ui.ReportScreen.MaxLines, r.Lines.Count);
            Assert.AreEqual("NEW IN BESTIARY · 1", r.Lines[r.Lines.Count - 1].Label, "the floor line went first");
            Assert.AreEqual(bank, Hardlight.Runtime.Ui.ReportScreen.Sum(r));
        }
    }
#endif
}
