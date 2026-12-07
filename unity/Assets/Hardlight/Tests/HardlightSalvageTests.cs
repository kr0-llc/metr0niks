using Hardlight.Netplay;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The Elite's salvage crate gives one random item the pilot lacks (GDD-D88): the sim side. The pure pool, pick and apply rules are
    // in Core.Tests/SalvageRulesTests.cs. One rule per test; the sim is driven by hand (an Elite placed and killed, a mech stood on the crate).
    public class HardlightSalvageTests
    {
        // GDD-D265: these tests pin the charge and the Extract prompt; the quiet Uplink ending has its own class (HardlightUplinkEndTests).
        [SetUp] public void OldUplinkEnd() => Raid.QuietUplinkEnd = false;
        [TearDown] public void QuietUplinkEndBack() => Raid.QuietUplinkEnd = true;

        static readonly RulesProfile P = RulesProfile.Default;
        static ulong Needy => SalvageRules.Pool(CampaignSave.NewCampaign(7));
        static Loadout NeedyLoadout() { var l = Loadout.Starter(); l.CratePool = Needy; return l; }
        static Loadout FullLoadout()
        {
            var s = CampaignSave.NewCampaign(7);
            foreach (var item in SalvageRules.Items(SalvageRules.Pool(s))) SalvageRules.Apply(s, item);
            return new Campaign(s, P).ToLoadout();
        }
        static Raid RaidOf(params Loadout[] l) => new Raid(HlTune.Seed, l.Length, false, HlTune.Seed, HlTune.MechSpeed, l);
        static Raid WavesRaidOf(params Loadout[] l) => new Raid(HlTune.Seed, l.Length, true, HlTune.Seed, HlTune.MechSpeed, l);   // the wave director on: the Extract prompt can open
        static int Count(Raid r, HlEv t) { int n = 0; foreach (var e in r.Events) if (e.Type == t) n++; return n; }
        static HlEvent First(Raid r, HlEv t) { foreach (var e in r.Events) if (e.Type == t) return e; Assert.Fail("no " + t); return default; }

        static Enemy Elite(Raid r, float x, float y, float z, bool carrier = true)
        {
            var e = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Walker, Elite = true, X = x, Y = y, Z = z, Hp = 1000, MaxHp = 1000, R = HlTune.WalkerRadius, H = HlTune.WalkerHeight, Cd = 999 };
            r.Enemies.Add(e); if (carrier && r.CarrierId == 0) r.CarrierId = e.Id; return e;
        }
        static void Kill(Raid r, Enemy e) => r.hitEnemy(e, 99999f, 0, HitKind.Light, Grade.None);
        static void StandOn(Mech m, Crate c) { m.X = c.X; m.Y = c.Y; m.Z = c.Z; }

        // A crate dropped by a killed Elite, with the mechs left where they were.
        static Crate Dropped(Raid r)
        {
            var m = r.Mechs[0]; var e = Elite(r, m.X + 40, m.Y, m.Z + 20); Kill(r, e);
            Assert.AreEqual(1, r.Crates.Count); return r.Crates[0];
        }

        [Test]
        public void NoElite_NoCrate()
        {
            var r = RaidOf(NeedyLoadout()); var m = r.Mechs[0];
            var plain = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Walker, X = m.X + 20, Y = m.Y, Z = m.Z, Hp = 10, MaxHp = 10, R = HlTune.WalkerRadius, H = HlTune.WalkerHeight, Cd = 999 };
            r.Enemies.Add(plain); Kill(r, plain);
            Assert.AreEqual(0, r.Crates.Count); Assert.AreEqual(0, Count(r, HlEv.CrateDropped));
        }

        [Test]
        public void AnEmptyPool_NoCrate_NoEvent()
        {
            var r = RaidOf(Loadout.Starter()); var m = r.Mechs[0]; var e = Elite(r, m.X + 30, m.Y, m.Z); Kill(r, e);
            r.Step(null);
            Assert.AreEqual(0, r.Crates.Count);
            Assert.AreEqual(0, Count(r, HlEv.CrateDropped) + Count(r, HlEv.CratePicked) + Count(r, HlEv.CrateOpened) + Count(r, HlEv.CrateLost));
        }

        [Test]
        public void APilotWithEveryItem_GetsNoCrate()
        {
            var lo = FullLoadout(); Assert.AreEqual(0UL, lo.CratePool, "the campaign with everything has an empty pool");
            var r = RaidOf(lo); var m = r.Mechs[0]; var e = Elite(r, m.X + 30, m.Y, m.Z); Kill(r, e); r.Step(null);
            Assert.AreEqual(0, r.Crates.Count); Assert.AreEqual(0, Count(r, HlEv.CrateDropped)); Assert.AreEqual(0, m.CrateItem);
        }

        [Test]
        public void TheFirstEliteIsTheOnlyCarrier()
        {
            var r = RaidOf(NeedyLoadout()); var m = r.Mechs[0];
            var first = Elite(r, m.X + 40, m.Y, m.Z + 20); var second = Elite(r, m.X + 60, m.Y, m.Z + 30);
            Kill(r, second); Assert.AreEqual(0, r.Crates.Count, "the second Elite is not the carrier");
            Kill(r, first); Assert.AreEqual(1, r.Crates.Count); Assert.AreEqual(first.X, r.Crates[0].X); Assert.AreEqual(1, Count(r, HlEv.CrateDropped));
        }

        [Test]
        public void ACrate_IsPickedAtPickup_ForTheTaker_FromTheirOwnPool()
        {
            var r = RaidOf(NeedyLoadout()); var m = r.Mechs[0]; var c = Dropped(r); int id = c.Id; StandOn(m, c);
            r.Events.Clear(); r.Step(null);
            Assert.AreEqual(0, r.Crates.Count); Assert.AreNotEqual(0, m.CrateItem);
            Assert.IsTrue(SalvageRules.InPool(Needy, m.CrateItem));
            Assert.AreEqual(SalvageRules.Pick(Needy, r.Seed, m.Idx, id), m.CrateItem, "a fixed function of raid seed, pilot and crate number");
            Assert.AreEqual(m.Idx, First(r, HlEv.CrateOpened).A); Assert.AreEqual(m.CrateItem, First(r, HlEv.CrateOpened).B);
            Assert.AreEqual(1, Count(r, HlEv.CratePicked));
        }

        [Test]
        public void EnemiesCannotTakeIt()
        {
            var r = RaidOf(NeedyLoadout()); var m = r.Mechs[0]; var c = Dropped(r);
            m.X += 300; m.Z += 300;   // the mech is far away
            var walker = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Walker, X = c.X, Y = c.Y, Z = c.Z, Hp = 1000, MaxHp = 1000, R = HlTune.WalkerRadius, H = HlTune.WalkerHeight, Cd = 999 };
            r.Enemies.Add(walker);
            for (int i = 0; i < 30; i++) r.Step(null);
            Assert.AreEqual(1, r.Crates.Count); Assert.AreEqual(0, Count(r, HlEv.CratePicked));
        }

        [Test]
        public void ADownedMech_CannotTakeIt()
        {
            var r = RaidOf(NeedyLoadout(), NeedyLoadout()); var c = Dropped(r);
            r.Mechs[0].Dead = true; StandOn(r.Mechs[0], c); r.Mechs[1].X += 300; r.Mechs[1].Z += 300;
            r.Step(null); Assert.AreEqual(1, r.Crates.Count);
        }

        [Test]
        public void ACrate_BeyondSixMetresAbove_IsOutOfReach()
        {
            var r = RaidOf(NeedyLoadout()); var m = r.Mechs[0]; var c = Dropped(r);
            m.X = c.X; m.Z = c.Z; m.Y = c.Y + 9f; r.Step(null);
            Assert.AreEqual(1, r.Crates.Count, "|dy| over 6 m cannot touch it");
        }

        [Test]
        public void TheNearestMechThatLacksAnItemTakesIt()
        {
            var r = RaidOf(Loadout.Starter(), NeedyLoadout(), NeedyLoadout()); var c = Dropped(r);
            var full = r.Mechs[0]; var near = r.Mechs[1]; var far = r.Mechs[2];
            full.X = c.X; full.Y = c.Y; full.Z = c.Z;                       // closest of all, but has everything: it cannot take it
            near.X = c.X + 1f; near.Y = c.Y; near.Z = c.Z; far.X = c.X + 3f; far.Y = c.Y; far.Z = c.Z;
            r.Step(null);
            Assert.AreEqual(0, full.CrateItem); Assert.AreNotEqual(0, near.CrateItem); Assert.AreEqual(0, far.CrateItem);
        }

        [Test]
        public void InCoop_TheCrateDropsWhileAnyLivingPilotLacksAnItem_AndAFullPilotCannotTakeIt()
        {
            var r = RaidOf(FullLoadout(), NeedyLoadout()); var full = r.Mechs[0];
            var c = Dropped(r);   // dropped: the partner lacks items
            StandOn(full, c); r.Mechs[1].X += 300; r.Mechs[1].Z += 300;
            r.Step(null);
            Assert.AreEqual(1, r.Crates.Count, "the pilot with everything stands on it and gets nothing"); Assert.AreEqual(0, full.CrateItem);
        }

        [Test]
        public void InCoop_NoCrateIfTheOnlyNeedyPilotIsDown()
        {
            var r = RaidOf(FullLoadout(), NeedyLoadout()); r.Mechs[1].Dead = true;
            var m = r.Mechs[0]; var e = Elite(r, m.X + 30, m.Y, m.Z); Kill(r, e);
            Assert.AreEqual(0, r.Crates.Count);
        }

        [Test]
        public void InCoop_OnlyTheTakersResultCarriesTheItem()
        {
            var a = new Campaign(CampaignSave.NewCampaign(7), P); var b = new Campaign(CampaignSave.NewCampaign(8), P);
            var r = RaidOf(a.ToLoadout(), b.ToLoadout()); var c = Dropped(r);
            StandOn(r.Mechs[1], c); r.Mechs[0].X += 300; r.Mechs[0].Z += 300; r.Step(null);
            int item = r.Mechs[1].CrateItem; Assert.AreNotEqual(0, item); Assert.AreEqual(0, r.Mechs[0].CrateItem);
            a.Advance(r, 0); b.Advance(r, 1);
            int Held(Campaign cc) => cc.Save.Owned.Count + (cc.Save.HandOpen - 2) + (cc.Save.NetUnlocked[NetsightRules.Supply] ? 1 : 0);
            Assert.AreEqual(Held(new Campaign(CampaignSave.NewCampaign(7), P)), Held(a)); Assert.AreEqual(Held(new Campaign(CampaignSave.NewCampaign(8), P)) + 1, Held(b));
            Assert.AreEqual(0, a.Save.NewIds.Count); Assert.AreEqual(1, b.Save.NewIds.Count);
        }

        [Test]
        public void ADeath_LosesTheItem()
        {
            var camp = new Campaign(CampaignSave.NewCampaign(7), P); camp.BeginRaid();
            var r = RaidOf(camp.ToLoadout()); var m = r.Mechs[0]; var c = Dropped(r); StandOn(m, c); r.Step(null);
            Assert.AreNotEqual(0, m.CrateItem);
            m.Dead = true; r.Step(null); Assert.AreEqual(RaidState.Lost, r.State);
            camp.Lose();   // a lost raid never calls Advance: nothing reaches the save
            Assert.AreEqual(0, camp.Save.NewIds.Count); Assert.IsNull(camp.Save.Validate(P));
            Assert.AreEqual(CampaignSave.NewCampaign(7).Owned.Count, camp.Save.Owned.Count);
        }

        [Test]
        public void AnExtract_BanksTheItemInTheSave()
        {
            var camp = new Campaign(CampaignSave.NewCampaign(7), P); camp.BeginRaid();
            var r = RaidOf(camp.ToLoadout()); var m = r.Mechs[0]; var c = Dropped(r); StandOn(m, c); r.Step(null);
            int item = m.CrateItem; camp.Advance(r, 0);
            Assert.AreEqual(1, camp.Save.NewIds.Count); Assert.AreEqual(SalvageRules.NewId(item), camp.Save.NewIds[0]);
            Assert.IsFalse(SalvageRules.InPool(SalvageRules.Pool(camp.Save), item), "it is no longer in the pool");
        }

        [Test]
        public void AnUntouchedCrate_IsLostAtExtract_WithAnEvent()
        {
            var r = WavesRaidOf(NeedyLoadout()); var m = r.Mechs[0]; var c = Dropped(r); m.X += 300; m.Z += 300;
            r.Enemies.Clear(); r.Queue.Clear(); if (r.Responses) r.DevSetStage(P.Waves.Length); else r.Wave = P.Waves.Length; r.Breather = 0;   /* GDD-D228 */ r.Step(null);
            Assert.IsTrue(r.Choosing); r.Events.Clear();
            r.Step(new[] { PilotInput.Make(0, 0, m.X, m.Y + HlTune.EyeHeight, m.Z + 40, PilotInput.Extract) });
            Assert.AreEqual(RaidState.Extracted, r.State);
            Assert.AreEqual(1, Count(r, HlEv.CrateLost)); Assert.AreEqual(c.Id, First(r, HlEv.CrateLost).A); Assert.AreEqual(0, r.Crates.Count);
        }

        [Test]
        public void ACrateOpenedBeforeExtract_IsNotLost()
        {
            var r = WavesRaidOf(NeedyLoadout()); var m = r.Mechs[0]; var c = Dropped(r); StandOn(m, c); r.Step(null);
            r.Enemies.Clear(); r.Queue.Clear(); if (r.Responses) r.DevSetStage(P.Waves.Length); else r.Wave = P.Waves.Length; r.Breather = 0;   /* GDD-D228 */ r.Step(null); r.Events.Clear();
            r.Step(new[] { PilotInput.Make(0, 0, m.X, m.Y + HlTune.EyeHeight, m.Z + 40, PilotInput.Extract) });
            Assert.AreEqual(0, Count(r, HlEv.CrateLost));
        }

        [Test]
        public void TheHash_CoversTheCrateItem_AndThePool()
        {
            var a = RaidOf(NeedyLoadout()); var b = RaidOf(NeedyLoadout());
            Assert.AreEqual(a.StateHash(), b.StateHash()); b.Mechs[0].CrateItem = 5; Assert.AreNotEqual(a.StateHash(), b.StateHash());
            Assert.AreNotEqual(RaidOf(Loadout.Starter()).StateHash(), a.StateHash(), "the pool is part of the loadout hash");
        }

        [Test]
        public void TheNewEvents_AreAppendedAtTheEnd_NothingRenumbered()
        {
            Assert.AreEqual((int)HlEv.DroneDown + 1, (int)HlEv.CrateOpened); Assert.AreEqual((int)HlEv.CrateOpened + 1, (int)HlEv.CrateLost);
            Assert.AreEqual((int)HlEv.CrateLost + 1, (int)HlEv.ExtractOpen);   // the extraction events (GDD-D101) follow
        }

        [Test]
        public void ThePool_TravelsOnTheWire()
        {
            var lo = Loadout.Starter(); lo.CratePool = Needy;
            var s = new RaidSetup { Seed = 4242, DistrictSeed = HlTune.Seed, Level = 1, Players = 1, Plan = LevelPlan.For(4242, 1), Loadouts = new[] { lo } };
            var s2 = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
            Assert.AreEqual(lo.CratePool, s2.Loadouts[0].CratePool); Assert.AreEqual(lo.Hash(), s2.Loadouts[0].Hash());
            Assert.AreEqual(150, HlBuild.Protocol);   // 5 brought the crate pool; 6 (the crew Flag), 7 (the Ext byte), 8 (the boss switch bit) 9 (DetMath), 10 (the Warden) and 11 (the raid spec and MissionTune bits) keep it
        }

        [Test]
        public void ThePool_OnTheWire_IsMaskedToValidBits()
        {
            var lo = Loadout.Starter(); lo.CratePool = Needy | (1UL << 50);
            var s = new RaidSetup { Seed = 4242, DistrictSeed = HlTune.Seed, Level = 1, Players = 1, Plan = LevelPlan.For(4242, 1), Loadouts = new[] { lo } };
            var s2 = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
            Assert.AreEqual(Needy, s2.Loadouts[0].CratePool, "the junk bit is dropped on read");
            var junkOnly = Loadout.Starter(); junkOnly.CratePool = 1UL << 50; s.Loadouts = new[] { junkOnly };
            Assert.AreEqual(0UL, new R(new W(MsgKind.Start).Setup(s).Done()).Setup().Loadouts[0].CratePool);
        }

        [Test]
        public void AJunkOnlyPool_NeverThrowsInTheSim_AndDropsNoCrate()
        {
            var lo = Loadout.Starter(); lo.CratePool = 1UL << 50;
            var r = RaidOf(lo); var m = r.Mechs[0]; var e = Elite(r, m.X + 30, m.Y, m.Z);
            Assert.DoesNotThrow(() => { Kill(r, e); r.Step(null); });
            Assert.AreEqual(0, r.Crates.Count);
        }

        [Test]
        public void AJunkOnlyPool_CannotTakeACrate_ButANeedyPartnerCan()
        {
            var junk = Loadout.Starter(); junk.CratePool = 1UL << 50;
            var r = RaidOf(junk, NeedyLoadout()); var c = Dropped(r);
            StandOn(r.Mechs[0], c); r.Mechs[1].X += 300; r.Mechs[1].Z += 300;
            Assert.DoesNotThrow(() => r.Step(null)); Assert.AreEqual(1, r.Crates.Count); Assert.AreEqual(0, r.Mechs[0].CrateItem);
        }

        [Test]
        public void TheOnlyNeedyPilotDiedBeforeTheKill_NoCrateDrops()
        {
            var r = RaidOf(NeedyLoadout(), FullLoadout()); var needy = r.Mechs[0]; var e = Elite(r, needy.X + 30, needy.Y, needy.Z);
            needy.Dead = true; Kill(r, e);
            Assert.AreEqual(0, r.Crates.Count); Assert.AreEqual(0, Count(r, HlEv.CrateDropped));
        }

        [Test]
        public void ABossWaveSpawnsTheBossFirst_InAnEliteSlot_SoItIsTheCarrier()
        {
            // the rule as built: a boss takes the place of one Elite and drops first, so with a needy pilot it is the first carrier
            var rules = RulesProfile.Default; int wave = -1, level = 0;
            for (int lv = 1; lv <= rules.MaxLevel && wave < 0; lv++)
                for (int w = 1; w <= rules.Waves.Length; w++)
                { WaveTable.Counts(rules, w, lv, LevelPlan.For(1, lv), out _, out _, out int el); if (WaveTable.HasBoss(rules, w, lv) && el > 0) { wave = w; level = lv; break; } }
            Assert.Greater(wave, 0, "the profile has a boss wave that also has an Elite");
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { NeedyLoadout() }, level, LevelPlan.For(1, level));
            r.Enemies.Clear(); r.Queue.Clear(); r.DevJumpWave(wave); r.Enemies.Clear();   // GDD-D228: an Uplink raid's boss stage (no wave index)
            for (int i = 0; i < 400 && r.Enemies.Count == 0; i++) r.Step(null);
            Assert.AreEqual(1, r.Enemies.Count, "the first drop of the wave");
            Assert.AreEqual(EnemyKind.Boss, r.Enemies[0].Kind); Assert.AreEqual(r.Enemies[0].Id, r.CarrierId);
        }

        [Test]
        public void OneCratePerClimb_TheSecondRaidHasNoCarrierAndNoDrop_ANewClimbHasOneAgain()
        {
            var camp = new Campaign(CampaignSave.NewCampaign(7), P); camp.BeginRaid();
            var r1 = RaidOf(camp.ToLoadout()); var c = Dropped(r1); StandOn(r1.Mechs[0], c); r1.Step(null);
            camp.Advance(r1, 0);
            Assert.IsTrue(camp.Save.CrateTaken);
            var r2 = RaidOf(camp.ToLoadout()); var m = r2.Mechs[0]; var e = Elite(r2, m.X + 30, m.Y, m.Z); Kill(r2, e); r2.Step(null);
            Assert.AreEqual(0, r2.Crates.Count); Assert.AreEqual(0, Count(r2, HlEv.CrateDropped));
            camp.Save.Level = P.MaxLevel; camp.Save.Highest = P.MaxLevel; camp.BeginRaid();
            camp.Advance(new RaidResult { Scrap = 1, MaxArmor = 100 });   // the climb is finished
            var r3 = RaidOf(camp.ToLoadout()); var m3 = r3.Mechs[0]; var e3 = Elite(r3, m3.X + 30, m3.Y, m3.Z); Kill(r3, e3);
            Assert.AreEqual(1, r3.Crates.Count, "a new climb carries a crate again");
        }
    }
}
