using System;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using Metr0niks.Core;
using static Hardlight.Tests.RaidFixtures;

namespace Hardlight.Tests
{
    // M2, the loop: one rule per test (BOARD.md "Hardlight M2, the loop: plan", Tests, EditMode).
    public class HardlightLoopTests
    {
        static Raid Quiet(Loadout l = null, int level = 1, LevelPlan plan = null) =>
            new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, l != null ? new[] { l } : null, level, plan);

        static void Run(Raid r, int ticks, byte b = 0) { for (int t = 0; t < ticks; t++) r.Step(new[] { Idle(r.Mechs[0], b) }); }
        static int Count(Raid r, HlEv type) { int n = 0; foreach (var e in r.Events) if (e.Type == type) n++; return n; }
        static Loadout With(params string[] ids) { var l = Loadout.Starter(); foreach (var id in ids) l.Fitted[(int)Parts.Get(id).Slot] = id; return l; }
        static LevelPlan PlanOf(Contract c, Condition k, Twist t, int level = 1) => new LevelPlan { Level = level, Contract = c, Condition = k, Twist = t };
        static Campaign Fresh(int bank = 0) { var s = CampaignSave.NewCampaign(7); s.Bank = bank; return new Campaign(s); }

        // ---- parts and stats

        [Test]
        public void StarterBuild_SitsOnTheBaselines()
        {
            var s = Loadout.Starter().Derive(RulesProfile.Default);
            Assert.AreEqual(100f, s.Weight); Assert.AreEqual(100f, s.MaxArmor); Assert.AreEqual(1f, s.TopSpeedMul, 1e-5f);
            Assert.AreEqual(1f, s.DmgMul, 1e-5f); Assert.AreEqual(RulesProfile.Default.HeatDrain, s.Drain, 1e-4f);
        }

        [Test]
        public void SlagPlating_Gives160ArmourAndTheFormulaSpeed()
        {
            var s = With("slag").Derive(RulesProfile.Default);
            Assert.AreEqual(160f, s.MaxArmor);
            Assert.AreEqual(0.8f / (1f + 40f * MechStats.WeightDrag), s.TopSpeedMul, 1e-5f);
        }

        [Test]
        public void ReactorMk3_FillsTheAtbIn6Over1point3Seconds()
        {
            Assert.AreEqual(RulesProfile.Default.AtbFill / 1.3f, RulesProfile.Default.AtbFill / With("mk3").Derive(RulesProfile.Default).AtbRate, 1e-4f);
        }

        [Test]
        public void Prices_AreTheGddCostTimesPriceScale()
        {
            foreach (var p in Parts.All) Assert.AreEqual((int)Math.Round(p.Cost * RulesProfile.Default.PriceScale), Parts.Price(p, RulesProfile.Default), p.Id);
            Assert.AreEqual(44, Parts.Price(Parts.Get("shotgun"), RulesProfile.Default));
        }

        [Test]
        public void BunkerBuster_StructuralDamageIs200100Or50ByGrade()
        {
            Assert.AreEqual(200f, HlTune.BusterStruct(Grade.Perfect)); Assert.AreEqual(100f, HlTune.BusterStruct(Grade.Good)); Assert.AreEqual(50f, HlTune.BusterStruct(Grade.Miss));
            var r = Quiet(With("buster")); var m = r.Mechs[0]; m.Atb = RulesProfile.Default.AtbFill;
            var aim = PilotInput.Make(0, 0, m.X + 6, m.Y + 5, m.Z + 30, 0);   // into the shack row beside the street
            for (int t = 0; t < 60; t++) { aim.Buttons = PilotInput.Heavy; r.Step(new[] { aim }); }
            r.Events.Clear(); aim.Buttons = 0; r.Step(new[] { aim });
            bool hit200 = false; foreach (var e in r.Events) if (e.Type == HlEv.ChunkDamaged && Math.Abs(e.V - 200f) < 1e-3f) hit200 = true;
            Assert.IsTrue(hit200, "a Perfect shell puts 200 into the chunk it hits");
        }

        // ---- garage

        [Test]
        public void Buy_FailsShortOfScrap_AndSwappingBackIsFree()
        {
            var c = Fresh(40);
            Assert.AreEqual("not enough scrap", c.Buy("shotgun"));
            c.Save.Bank = 50; Assert.IsNull(c.Buy("shotgun")); Assert.AreEqual(6, c.Save.Bank);
            Assert.IsNull(c.Fit(Slot.ArmR, "minigun")); Assert.AreEqual(6, c.Save.Bank);
            Assert.IsNull(c.Fit(Slot.ArmR, "shotgun")); Assert.AreEqual(6, c.Save.Bank);
        }

        [Test]
        public void MkII_DealsTenPercentMore_AndNothingGoesPastMkIII()
        {
            var c = Fresh(1000);
            Assert.IsNull(c.Upgrade("minigun"));
            Assert.AreEqual(1.1f, c.ToLoadout().Derive(RulesProfile.Default).GunUp, 1e-5f);
            Assert.IsNull(c.Upgrade("minigun"));
            Assert.AreEqual("already Mk III", c.Upgrade("minigun"));
            Assert.AreEqual(3, c.Owned("minigun").Mk);
        }

        // ---- wear and repair

        [Test]
        public void ExtractWear_FollowsTheFormula_AndSkipsStarterParts()
        {
            var c = Fresh(200); c.Buy("shotgun"); c.Fit(Slot.ArmR, "shotgun");   // GDD-D184: a buy no longer fits
            var r = Quiet(c.ToLoadout()); var m = r.Mechs[0]; m.Taken = 50;
            c.Advance(r, 0);
            Assert.AreEqual(RulesProfile.Default.WearShare * 50f / 100f, c.Owned("shotgun").Wear, 1e-5f);
            Assert.AreEqual(0f, c.Owned("pile").Wear);
        }

        [Test]
        public void ADeath_AddsNoWear()
        {
            var c = Fresh(200); c.Buy("shotgun"); c.Fit(Slot.ArmR, "shotgun");   // GDD-D184: a buy no longer fits
            c.Lose();
            Assert.AreEqual(0f, c.Owned("shotgun").Wear);
        }

        [Test]
        public void Wear_ScalesOnlyTheHelpfulChanges()
        {
            var l = With("slag"); l.Wear["slag"] = 0.5f;
            var s = l.Derive(RulesProfile.Default);
            Assert.AreEqual(130f, s.Armor, 1e-4f);    // +60 armour at half
            Assert.AreEqual(80f, s.Speed, 1e-4f);     // -20 speed stays whole
        }

        [Test]
        public void RepairAll_PricesByRarity_AndSkipsWhatTheScrapCantCover()
        {
            var c = Fresh(500); c.Buy("shotgun"); c.Buy("mk3");
            c.Owned("shotgun").Wear = 0.4f; c.Owned("mk3").Wear = 0.4f;
            Assert.AreEqual((int)Math.Ceiling(44 * 0.4f * 0.5f), c.RepairPrice("shotgun"));
            Assert.AreEqual((int)Math.Ceiling(210 * 0.4f * 0.75f), c.RepairPrice("mk3"));
            c.Save.Bank = 40;                          // covers the shotgun (9), not the reactor (63)
            int spent = c.RepairAll();
            Assert.AreEqual(9, spent); Assert.AreEqual(0f, c.Owned("shotgun").Wear); Assert.AreEqual(0.4f, c.Owned("mk3").Wear);
        }

        // ---- levels and the plan

        [Test]
        public void Level3_ScalesEachRole_AndTheDroneCapHolds()
        {
            var wave4 = RulesProfile.Default.Waves[3];
            WaveTable.Counts(RulesProfile.Default, 4, 3, null, out int d, out int w, out int e);
            Assert.AreEqual((int)Math.Round(wave4[1] * 1.7f), w);
            Assert.AreEqual(Math.Min(RulesProfile.Default.DroneCap, (int)Math.Round(wave4[0] * 1.3f)), d);   // drones x 1.3, under the cap
            Assert.AreEqual(1f + 2 * RulesProfile.Default.LvWalkerHp, LevelScale.WalkerHp(RulesProfile.Default, 3), 1e-5f);
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, HlTune.MechSpeed, null, 3); r.Wave = 1; r.Spawn(0);
            Assert.AreEqual(HlTune.DroneHp * LevelScale.DroneHp(RulesProfile.Default, 3) * HlTune.CrackHpMul(r.CrackdownScaleTier), r.Enemies[0].MaxHp, 1e-3f);   // GDD-D179: low-Crackdown landing health
        }

        [Test]
        public void ThePlan_IsDeterministic_AndNeverRepeatsAContract()   // GDD-D215: the climb draws no condition for now
        {
            for (int seed = 1; seed < 40; seed++)
                for (int lv = 2; lv <= 5; lv++)
                {
                    var a = LevelPlan.For(seed, lv); var b = LevelPlan.For(seed, lv); var p = LevelPlan.For(seed, lv - 1);
                    Assert.AreEqual(a.Contract, b.Contract); Assert.AreEqual(a.Twist, b.Twist);
                    Assert.AreNotEqual(p.Contract, a.Contract);
                }
        }

        // ---- pods

        [Test]
        public void Pods_TwoAWave()
        {
            var r = new Raid(HlTune.Seed, 1, false); r.DevJumpWave(1);   // GDD-D228: a raid that counts waves (an Uplink raid's pods ride its responses: HardlightUplinkResponseTests)
            Assert.AreEqual(1, r.Wave); Assert.AreEqual(RulesProfile.Default.PodTwoFrom <= 1 ? 2 : 1, r.PodsDue, "PodTwoFrom is 1 (tuned)");
        }

        [Test]
        public void Pods_LandAfterTheMarker_25To55mAlongTheFlow_OnFoot()
        {
            var r = new Raid(HlTune.Seed, 1); var m = r.Mechs[0];
            r.Step(new[] { Idle(m) }); r.DevJumpWave(2);   // GDD-D228: no pod at the drop (the stream drops none); the first splice's response brings its two
            Pod p = null; int marked = -1, landed = -1;
            for (int t = 0; t < 60 * 60 && landed < 0; t++)
            {
                r.Step(new[] { Idle(m) });
                foreach (var e in r.Events) { if (e.Type == HlEv.PodMarker && marked < 0) { marked = t; p = r.Pods[0]; } if (e.Type == HlEv.PodLanded && p != null && e.A == p.Id) landed = t; }
                r.Events.Clear();
            }
            Assert.That(marked, Is.GreaterThanOrEqualTo(0), "a pod marker");
            Assert.AreEqual(HlTune.PodMarker, (landed - marked) * FixedClock.Dt, 2 * FixedClock.Dt);
            int n = r.Nav.NodeAt(p.X, p.Y, p.Z);
            Assert.That(r.Nav.PathMetres(r.Flow, n), Is.InRange(HlTune.PodPathLo - 4, HlTune.PodPathHi + 4));
        }

        static Pod LandPod(Raid r, PodType type, float dx)
        {
            var m = r.Mechs[0];
            var p = new Pod { Id = 77, Type = type, X = m.X + dx, Y = m.Y, Z = m.Z, Landed = true };
            r.Pods.Add(p); return p;
        }

        [Test]
        public void FieldRepair_RestoresItsShareOfMaxArmour_AndAMechWinsATie()
        {
            var r = Quiet(); var m = r.Mechs[0]; m.Armor = 20;
            LandPod(r, PodType.Repair, 1f);
            var d = new Enemy { Id = 5, Kind = EnemyKind.Drone, X = m.X + 1, Y = m.Y + HlTune.DroneHover, Z = m.Z, Hp = 10, MaxHp = 60, R = 1.6f, H = 2, Cd = 99, Stag = 99, PodId = 77 };
            r.Enemies.Add(d);
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(20 + RulesProfile.Default.MechArmor * RulesProfile.Default.PodHeal, m.Armor, 1e-3f);
            Assert.AreEqual(0, r.PodsStolen);
        }

        [Test]
        public void Overclock_FillsTheAtbOneAndAHalfTimesAsFast()
        {
            var r = Quiet(); var m = r.Mechs[0];
            LandPod(r, PodType.Overclock, 1f);
            Run(r, 60);
            Assert.AreEqual(1.5f, m.Atb, 0.05f);
        }

        [Test]
        public void Pods_OnTheFloorDespawnWhenThePromptOpens()
        {
            var r = new Raid(HlTune.Seed, 1); LandPod(r, PodType.Repair, 30f);
            r.Breather = 0; r.UplinkStage = RulesProfile.Default.Waves.Length; r.Queue.Clear();   // GDD-D228: the boss stage
            r.Step(new[] { Idle(r.Mechs[0]) });
            Assert.IsTrue(r.Choosing); Assert.AreEqual(0, r.Pods.Count);
        }

        [Test]
        public void AHurtDrone_GoesForAPod()
        {
            var r = Quiet(); var m = r.Mechs[0];
            var p = LandPod(r, PodType.Repair, 30f);
            var d = new Enemy { Id = 6, Kind = EnemyKind.Drone, X = m.X + 50, Y = m.Y + HlTune.DroneHover, Z = m.Z, Hp = 20, MaxHp = 60, R = 1.6f, H = 2, Cd = 99 };
            r.Enemies.Add(d);
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(p.Id, d.PodId);
        }

        // ---- contracts and conditions

        [Test]
        public void AContract_PaysItsScaledScrapToEveryLivingMech()
        {
            var r = Quiet(null, 3, PlanOf(Contract.WreckingCrew, Condition.HeatWave, Twist.Wave4Elite, 3));
            int W = r.District.Grid.W, D = r.District.Grid.D;
            foreach (var c in new System.Collections.Generic.List<Chunk>(r.District.Chunks))
            {
                if (c.Kind != ChunkKind.Block || c.State != ChunkState.Standing || c.Cells.Count == 0 || r.Stats.Total(0).Blocks >= RulesProfile.Default.ContractBlocks) continue;
                int i = c.Cells[0]; r.District.Damage(i % W, i / (W * D), (i / W) % D, c.Hp + 1f, 0);      // shot out by the mech
            }
            r.Step(new[] { Idle(r.Mechs[0]) });
            Assert.IsTrue(r.ContractDone);
            Assert.AreEqual(18, LevelPlan.Pay(RulesProfile.Default, 3));
            Assert.AreEqual(LevelPlan.Pay(RulesProfile.Default, 3), r.Mechs[0].Scrap);
        }

        [Test]
        public void Reinforced_PillarsX115_OtherChunksX15()
        {
            var plain = Quiet(); var hard = Quiet(null, 1, PlanOf(Contract.FullCombo, Condition.Reinforced, Twist.Wave4Elite));
            for (int i = 2; i < 60; i++)
            {
                var a = plain.District.Chunks[i]; var b = hard.District.Chunks[i];
                float k = a.Kind == ChunkKind.Pillar ? HlTune.ReinforcedPillar : HlTune.ReinforcedHp;
                Assert.AreEqual(a.MaxHp * k, b.MaxHp, 1e-2f, a.Kind.ToString());
            }
        }

        [Test]
        public void HeatWave_DrainsHeat30PercentSlower()
        {
            var r = Quiet(null, 1, PlanOf(Contract.FullCombo, Condition.HeatWave, Twist.Wave4Elite)); var m = r.Mechs[0];
            m.Heat = 50; Run(r, 60);
            Assert.AreEqual(50 - RulesProfile.Default.HeatDrain * RulesProfile.Default.HeatWaveDrain, m.Heat, 0.2f);
        }

        [Test]
        public void ScrapStorm_AddsADroneAWave()
        {
            WaveTable.Counts(RulesProfile.Default, 1, 1, null, out int d0, out _, out _);
            WaveTable.Counts(RulesProfile.Default, 1, 1, PlanOf(Contract.FullCombo, Condition.ScrapStorm, Twist.Wave4Elite), out int d1, out _, out _);
            Assert.AreEqual(d0 + 1, d1);
        }

        [Test]
        public void ALandedSpan_ScattersScrapCubes()
        {
            var r = Quiet(); Chunk cap = null; int k = 0;
            foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Cap && k++ == 3) cap = c;
            foreach (int p in cap.Holds) r.District.Break(r.District.Chunks[p]);
            int cubes = 0;
            for (int t = 0; t < 240; t++) { r.Step(new[] { Idle(r.Mechs[0]) }); foreach (var e in r.Events) if (e.Type == HlEv.ScrapDropped && e.B == 1) cubes += e.A; r.Events.Clear(); }
            Assert.That(cubes, Is.GreaterThanOrEqualTo(HlTune.CollapseScrapMin));
        }

        // ---- Extract (GDD-D102: no Overtime)

        static Raid AtPrompt(int scrap = 0)
        {
            var r = new Raid(HlTune.Seed, 1); r.Mechs[0].Scrap = scrap;
            r.Breather = 0; r.UplinkStage = RulesProfile.Default.Waves.Length; r.Queue.Clear();   // GDD-D228: the boss stage
            r.Step(new[] { Idle(r.Mechs[0]) });
            return r;
        }

        [Test]
        public void ThePromptTimer_Extracts()
        {
            var r = AtPrompt(); Assert.IsTrue(r.Choosing);
            Run(r, (int)(RulesProfile.Default.ChooseTime * FixedClock.Hz) + 2);
            Assert.AreEqual(RaidState.Extracted, r.State);
        }

        [Test]
        public void Enter_Extracts_AtOnce()
        {
            var r = AtPrompt(); r.Step(new[] { Idle(r.Mechs[0], PilotInput.Extract) });
            Assert.AreEqual(RaidState.Extracted, r.State);
        }

        const byte OldOvertimeBit = 32;   // F's bit until GDD-D102; protocol 7 keeps it, the sim never reads it

        [Test]
        public void F_DoesNothingAtThePrompt_TheTimerStillExtracts()   // GDD-D102: Overtime is gone
        {
            var r = AtPrompt(); int wave = r.Row;
            r.Step(new[] { Idle(r.Mechs[0], OldOvertimeBit) });
            Assert.IsTrue(r.Choosing, "the prompt stays open"); Assert.AreEqual(wave, r.Row, "no wave 6");
            Run(r, (int)(RulesProfile.Default.ChooseTime * FixedClock.Hz) + 2);
            Assert.AreEqual(RaidState.Extracted, r.State); Assert.AreEqual(wave, r.Row);
        }

        [Test]
        public void NoOvertimePath_ExistsInTheSim()   // GDD-D102
        {
            // GDD-D161 (Accepted 2026-11-21): Raid.Overtime is the Convoy race's IMPOUND overtime (RaidConvoyRace), never the Uplink extraction's; a raid with no truck never runs the race
            Assert.AreEqual(typeof(bool), typeof(Raid).GetField("Overtime").FieldType, "Raid.Overtime is only the Convoy race's flag");
            var plain = new Raid(HlTune.Seed, 1); plain.DevRace(0f); Assert.IsFalse(plain.Overtime, "a raid with no truck has no race, so no overtime");
            Assert.IsFalse(Enum.IsDefined(typeof(ExtractPhase), "Overtime"), "no Overtime phase");
            Assert.IsNull(typeof(PilotInput).GetField("Overtime"), "no Overtime button");
            Assert.IsNull(typeof(RulesProfile).GetField("OvertimeScrap"), "no Overtime scrap multiplier");
        }

        // ---- death

        [Test]
        public void ADeath_GoesToTheResetLevel_KeepingPartsAndBank()
        {
            var c = Fresh(300); c.Buy("shotgun"); c.Save.Level = 3; int bank = c.Save.Bank;
            c.Lose();
            Assert.AreEqual(RulesProfile.Default.DeathResetLevel, c.Save.Level); Assert.IsTrue(c.Owns("shotgun")); Assert.AreEqual(bank, c.Save.Bank);
        }

        // ---- save

        static string TempDir() { var d = Path.Combine(Path.GetTempPath(), "hardlight-tests-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }

        [Test]
        public void TheSave_RoundTrips()
        {
            var c = Fresh(321); c.Buy("composite"); c.Owned("composite").Wear = 0.25f; c.Save.Level = 4; c.Save.Highest = 4;
            var store = new HlSaveStore(TempDir());
            store.Write(c.Save);
            var back = store.Load();
            Assert.IsNotNull(back, store.LastError);
            Assert.AreEqual(JsonUtility.ToJson(c.Save), JsonUtility.ToJson(back));
        }

        [Test]
        public void Validate_RejectsEachBadRange()
        {
            Func<Action<CampaignSave>, string> bad = f => { var s = CampaignSave.NewCampaign(7); f(s); return s.Validate(RulesProfile.Default); };
            Assert.IsNull(bad(s => { }));
            Assert.IsNotNull(bad(s => s.Owned.Add(new OwnedPart { Id = "laser" })));
            Assert.IsNotNull(bad(s => s.Fitted[(int)Slot.Core] = "slag"));
            Assert.IsNotNull(bad(s => s.Owned[0].Mk = 4));
            Assert.IsNotNull(bad(s => s.Owned[0].Wear = 1.5f));
            Assert.IsNotNull(bad(s => s.Bank = -1));
            Assert.IsNotNull(bad(s => s.Bank = RulesProfile.Default.MaxBank + 1));
            Assert.IsNotNull(bad(s => s.Level = 6));
            Assert.IsNotNull(bad(s => { s.Level = 4; s.Highest = 2; }));
            Assert.IsNotNull(bad(s => s.ClimbSeed = 0));
        }

        [Test]
        public void ARaidLeftWithoutAnEnd_LoadsAsADeath()
        {
            var c = Fresh(50); c.Save.Level = 3; c.Save.Highest = 3; c.BeginRaid();
            var store = new HlSaveStore(TempDir()); store.Write(c.Save);
            var loaded = new Campaign(store.Load());
            Assert.IsTrue(loaded.ResolveInterrupted());
            Assert.AreEqual(RulesProfile.Default.DeathResetLevel, loaded.Save.Level); Assert.IsFalse(loaded.Save.InRaid);
        }

        [Test]
        public void TheBank_IsOnDiskAtExtracted()
        {
            var c = Fresh(10); var store = new HlSaveStore(TempDir());
            c.BeginRaid(); store.Write(c.Save);
            var r = AtPrompt(42); r.Step(new[] { Idle(r.Mechs[0], PilotInput.Extract) });
            Assert.AreEqual(RaidState.Extracted, r.State);
            c.Advance(r, 0); store.Write(c.Save);     // the one write HlGame makes on Extracted, before the report counts up
            var back = store.Load();
            Assert.AreEqual(52, back.Bank); Assert.AreEqual(2, back.Level); Assert.IsFalse(back.InRaid);
        }

        [Test]
        public void ALeftoverTempFile_NeverReplacesTheSave()
        {
            var c = Fresh(77); var store = new HlSaveStore(TempDir());
            store.Write(c.Save);
            File.WriteAllText(store.TempPath, "{ half a write");
            var back = store.Load();
            Assert.IsNotNull(back); Assert.AreEqual(77, back.Bank);
        }

        // GDD-D136 (kr0 2026-11-18): on the climb too, a pilot down at the team's extract moves up a level but banks nothing.
        [Test]
        public void ADownedPilot_OnTheClimb_MovesUpButBanksNothing()
        {
            var r = new Raid(HlTune.Seed, 2); r.Mechs[0].Scrap = 10; r.Mechs[1].Scrap = 25; r.Mechs[1].Dead = true; r.Mechs[1].CrateItem = 1;
            var a = Fresh(0); var b = Fresh(0); int lvA = a.Save.Level, lvB = b.Save.Level, ownedB = b.Save.Owned.Count;
            a.Advance(r, 0); b.Advance(r, 1);
            Assert.AreEqual(10, a.Save.Bank, "the living pilot banks its wallet");
            Assert.AreEqual(0, b.Save.Bank, "the downed pilot banks no scrap");
            Assert.AreEqual(ownedB, b.Save.Owned.Count, "nor the crate item");
            Assert.AreEqual(0, b.Save.NewIds.Count);
            Assert.AreEqual(lvA + 1, a.Save.Level); Assert.AreEqual(lvB + 1, b.Save.Level, "the team's win still moves the downed pilot up");
        }

        [Test]
        public void TwoMechs_BankTheirOwnWalletsIntoTheirOwnFiles()
        {
            var dir = TempDir();
            var r = new Raid(HlTune.Seed, 2); r.Mechs[0].Scrap = 10; r.Mechs[1].Scrap = 25;
            var a = Fresh(0); var b = Fresh(0);
            a.Advance(r, 0); b.Advance(r, 1);
            new HlSaveStore(dir, 0).Write(a.Save); new HlSaveStore(dir, 1).Write(b.Save);
            Assert.AreEqual(10, new HlSaveStore(dir, 0).Load().Bank);
            Assert.AreEqual(25, new HlSaveStore(dir, 1).Load().Bank);
        }

        // ---- stats and replay

        [Test]
        public void TheStats_MatchAScriptedRun()
        {
            var r = new Raid(HlTune.Seed, 1); var ap = new HlAutopilot(0); int kills = 0;
            for (int t = 0; t < 60 * 60; t++) { r.Step(new[] { ap.Next(r) }); foreach (var e in r.Events) if (e.Type == HlEv.EnemyKilled) kills++; r.Events.Clear(); }
            Assert.That(kills, Is.GreaterThan(0));
            Assert.AreEqual(kills, r.Stats.Total(0).Kills);
            Assert.AreEqual(r.Mechs[0].Kills, r.Stats.Total(0).Kills);
        }

        [Test]
        public void AReplayWithAPartLoadoutAndACondition_GivesTheSameHash()
        {
            var lo = With("shotgun", "strider", "fusion"); var plan = PlanOf(Contract.WreckingCrew, Condition.HeatWave, Twist.DeeperInsertion, 2);
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { lo }, 2, plan);
            var log = new InputLog(HlTune.Seed, 1, new[] { lo }, 2, plan); var ap = new HlAutopilot(0); var inp = new PilotInput[1];
            for (int t = 0; t < 60 * 25; t++) { inp[0] = ap.Next(r); log.Record(inp); r.Step(inp); r.Events.Clear(); }
            Assert.AreEqual(r.StateHash(), log.Replay().StateHash());
        }

        // ---- runtime

        [Test]
        public void TheGaragePreview_EqualsTheDerivedStats()
        {
            var c = Fresh(500); c.Buy("treads"); c.Fit(Slot.Legs, "treads");   // GDD-D184: a buy no longer fits
            var preview = c.ToLoadout().Derive(RulesProfile.Default); var raid = Quiet(c.ToLoadout());
            Assert.AreEqual(preview.MaxArmor, raid.Mechs[0].MaxArmor);
            Assert.IsTrue(raid.Mechs[0].Stats.NoDash && raid.Mechs[0].Stats.Immune);
        }

        [Test]
        public void NewCampaign_KeepsTheOldSaveAsABak()
        {
            bool was = HlGame.PersistCampaign; HlGame.PersistCampaign = true;   // off by default (kr0 2026-11-18: resume code only); this EX-1 rule is the opt-in disk save, on a temp folder
            try { NewCampaignBakBody(); } finally { HlGame.PersistCampaign = was; }
        }

        [Test]
        public void WithPersistenceOff_TheGameLoopWritesNoSaveFile()
        {
            var dir = Path.Combine(Path.GetTempPath(), "hl-test-" + Guid.NewGuid().ToString("N"));
            var go = new GameObject("hl-test-game");
            bool was = HlGame.PersistCampaign; HlGame.PersistCampaign = false;   // the default: nothing is written
            try
            {
                var g = go.AddComponent<HlGame>(); g.Store = new HlSaveStore(dir);
                g.NewCampaign();
                Assert.IsTrue(g.Save(g.Campaign.Save), "a save call is a no-op that succeeds");
                Assert.IsFalse(Directory.Exists(dir) && Directory.GetFiles(dir).Length > 0, "nothing on disk");
            }
            finally { HlGame.PersistCampaign = was; UnityEngine.Object.DestroyImmediate(go); if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        [Test]
        public void ResumeFromCode_LoadsTheCampaignAndRefusesABadCode()
        {
            var go = new GameObject("hl-test-game");
            try
            {
                var g = go.AddComponent<HlGame>();
                var src = CampaignSave.NewCampaign(8); src.Bank = 250; src.Level = 2; src.Highest = 2;
                Assert.IsNull(g.ResumeFromCode(CampaignCode.Encode(src)));
                Assert.AreEqual(250, g.Campaign.Save.Bank); Assert.AreEqual(2, g.Campaign.Save.Level);
                Assert.AreEqual(CampaignCode.Encode(g.Campaign.Save), g.ResumeCode(), "the code is the campaign");
                Assert.IsNotNull(g.ResumeFromCode("HL1-nonsense")); Assert.AreEqual(250, g.Campaign.Save.Bank, "a bad code changes nothing");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        static void NewCampaignBakBody()
        {
            var dir = Path.Combine(Path.GetTempPath(), "hl-test-" + Guid.NewGuid().ToString("N"));
            var go = new GameObject("hl-test-game");
            try
            {
                var store = new HlSaveStore(dir);
                var old = CampaignSave.NewCampaign(7); old.Bank = 123;
                Assert.IsTrue(store.Write(old));
                var oldText = File.ReadAllText(store.Path);
                var g = go.AddComponent<HlGame>(); g.Store = store;
                g.NewCampaign();
                Assert.IsTrue(File.Exists(store.BackupPath));
                Assert.AreEqual(oldText, File.ReadAllText(store.BackupPath));
                Assert.AreNotEqual(oldText, File.ReadAllText(store.Path));
            }
            finally { UnityEngine.Object.DestroyImmediate(go); if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        [Test]
        public void SaveWrite_IntoAnInvalidDir_ReturnsFalseAndSetsLastError()
        {
            var file = Path.Combine(Path.GetTempPath(), "hl-test-" + Guid.NewGuid().ToString("N"));
            File.WriteAllText(file, "x");                        // a file where the save folder should be: CreateDirectory fails
            try
            {
                var store = new HlSaveStore(file);
                bool ok = true;
                Assert.DoesNotThrow(() => ok = store.Write(CampaignSave.NewCampaign(7)));
                Assert.IsFalse(ok);
                Assert.IsNotNull(store.LastError);
            }
            finally { File.Delete(file); }
        }
    }
}
