using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // The collections in the save (GDD-D140 posters, GDD-D141 bestiary, TDD-D45; Proposed, built behind these defaults). One rule per test.
    public class CollectionTests
    {
        static RulesProfile P => RulesProfile.Default;
        static Campaign Fresh() => new Campaign(CampaignSave.NewCampaign(7), P);
        static RaidResult Res(int cuts = 0, int killed = 0, int scrap = 0) => new RaidResult { Scrap = scrap, MaxArmor = 100f, PropCuts = cuts, Killed = killed, Present = true };

        [Test] public void TheTables_HaveTheirFixedSizes()
        {
            Assert.AreEqual(Collection.PosterCuts, Collection.PosterIds.Length);
            Assert.AreEqual(Collection.Monsters, Collection.MonsterIds.Length);
            Assert.AreEqual("warden", Collection.MonsterIds[Collection.Warden]); Assert.AreEqual("juggernaut", Collection.MonsterIds[Collection.Juggernaut]);
            Assert.AreEqual(7, Collection.PosterIndex("f-eye-truss")); Assert.AreEqual(-1, Collection.PosterIndex("nutrient-plus"), "an unknown cut has no bit");
        }

        [Test] public void AnExtract_PaysTheBonusPerNewCut_AndAddsTheCuts()
        {
            var c = Fresh(); c.Save.Bank = 100;
            c.Advance(Res(cuts: 0b101, scrap: 30));
            Assert.AreEqual(100 + 30 + 2 * Collection.NewPosterBonus, c.Save.Bank);
            Assert.AreEqual(0b101, c.Save.Records.Posters);
        }

        [Test] public void ACutAlreadyCollected_PaysNoBonus()
        {
            var c = Fresh(); c.Save.Records.Posters = 0b001; c.Save.Bank = 100;
            c.Advance(Res(cuts: 0b011));
            Assert.AreEqual(100 + Collection.NewPosterBonus, c.Save.Bank, "only cut 1 is new");
            Assert.AreEqual(0b011, c.Save.Records.Posters);
            c.Save.Level = 1; c.Advance(Res(cuts: 0b011));
            Assert.AreEqual(100 + Collection.NewPosterBonus, c.Save.Bank, "never twice");
        }

        [Test] public void TheBonus_IsClampedAtMaxBank()
        {
            var c = Fresh(); c.Save.Bank = P.MaxBank - 3;
            c.Advance(Res(cuts: Collection.PosterMaskAll));
            Assert.AreEqual(P.MaxBank, c.Save.Bank);
        }

        [Test] public void UnknownBits_AreDropped()
        {
            var c = Fresh();
            c.Advance(Res(cuts: ~0, killed: ~0));
            Assert.AreEqual(Collection.PosterMaskAll, c.Save.Records.Posters); Assert.AreEqual(Collection.MonsterMaskAll, c.Save.Records.Bestiary);
            Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void AnExtract_OrsTheMonstersKilled_IntoTheBestiary_AndPaysNothingForThem()
        {
            var c = Fresh(); c.Save.Records.Bestiary = 1 << Collection.Drone; c.Save.Bank = 50;
            c.Advance(Res(killed: (1 << Collection.Walker) | (1 << Collection.Drone)));
            Assert.AreEqual((1 << Collection.Drone) | (1 << Collection.Walker), c.Save.Records.Bestiary);
            Assert.AreEqual(50, c.Save.Bank);
        }

        [Test] public void ADeath_ChangesNeitherCollection()
        {
            var c = Fresh(); c.Save.Records.Posters = 3; c.Save.Records.Bestiary = 5; c.Save.InRaid = true;
            c.Lose();
            Assert.AreEqual(3, c.Save.Records.Posters); Assert.AreEqual(5, c.Save.Records.Bestiary);
        }

        [Test] public void ASweepPayExtract_PaysTheBonusAtSweepPay()   // exploit-hunter EX-3: no op in progress banks at Sweep pay
        {
            var c = Fresh(); c.Save.Bank = 0;
            Assert.IsNotNull(c.CompleteRaid(Res(cuts: 0b11)));
            int want = (int)System.Math.Floor(2 * Collection.NewPosterBonus * P.SweepPay + 0.5f);
            Assert.AreEqual(want, c.Save.Bank);
            Assert.AreEqual(0b11, c.Save.Records.Posters, "the cuts are still collected");
        }

        [Test] public void AFirstRunOpStep_PaysTheBonusInFull()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(Ops.FirstLight)); c.Save.Bank = 0;
            var op = c.CurrentOp; var res = Res(cuts: 0b11);
            res.OpId = op.Id; res.OpStep = c.Progress.Step; res.Kind = op.Route[c.Progress.Step]; res.ArmorEnd = 50f;
            c.CompleteRaid(res);
            Assert.AreEqual(2 * Collection.NewPosterBonus, c.Save.Bank);
        }

        [Test] public void Validate_RefusesStrayBits()
        {
            var s = CampaignSave.NewCampaign(7);
            s.Records.Posters = 1 << Collection.PosterCuts; Assert.IsNotNull(s.Validate(P));
            s.Records.Posters = Collection.PosterMaskAll; Assert.IsNull(s.Validate(P));
            s.Records.Bestiary = 1 << Collection.Monsters; Assert.IsNotNull(s.Validate(P));
        }

        // ---- I3 (kr0's web report, 2026-11-22): a torn cut is collected at once and stays; its bonus still pays only on a bank

        [Test] public void ATornCut_JoinsTheCollectionAtOnce_WithItsBonusOwed()
        {
            var c = Fresh(); c.Save.Bank = 100;
            Assert.IsTrue(c.CollectTorn(0b101));
            Assert.AreEqual(0b101, c.Save.Records.Posters); Assert.AreEqual(0b101, c.Save.Records.PostersOwed);
            Assert.AreEqual(100, c.Save.Bank, "no scrap in the raid beyond the tear's own 1");
        }

        [Test] public void ACutAlreadyCollected_IsNotCollectedAgain_NorOwed()
        {
            var c = Fresh(); c.Save.Records.Posters = 0b001;
            Assert.IsFalse(c.CollectTorn(0b001));
            Assert.IsTrue(c.CollectTorn(0b011));
            Assert.AreEqual(0b011, c.Save.Records.Posters); Assert.AreEqual(0b010, c.Save.Records.PostersOwed);
        }

        [Test] public void ADeathAfterATear_KeepsTheCut()
        {
            var c = Fresh(); c.Save.InRaid = true; c.CollectTorn(0b100);
            c.Lose();
            Assert.AreEqual(0b100, c.Save.Records.Posters);
        }

        [Test] public void ALostOpRaidAfterATear_KeepsTheCut()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(Ops.FirstLight)); c.Save.InRaid = true; c.CollectTorn(0b100);
            c.LoseOp();   // GDD-D158: a lost op raid loses the op; the collection stays
            Assert.AreEqual(0b100, c.Save.Records.Posters);
        }

        [Test] public void AnExtract_PaysTheOwedBonusOnce_AndClearsIt()
        {
            var c = Fresh(); c.Save.Bank = 0; c.CollectTorn(0b101);
            c.Advance(Res(cuts: 0b101));
            Assert.AreEqual(2 * Collection.NewPosterBonus, c.Save.Bank);
            Assert.AreEqual(0, c.Save.Records.PostersOwed); Assert.AreEqual(0b101, c.Save.Records.Posters);
            Assert.AreEqual(0b101, c.LastBonusCuts);
            c.Save.Level = 1; c.Advance(Res(cuts: 0b101));
            Assert.AreEqual(2 * Collection.NewPosterBonus, c.Save.Bank, "never twice");
            Assert.AreEqual(0, c.LastBonusCuts);
        }

        [Test] public void ACutCollectedInALostRaid_PaysItsBonusWhenALaterExtractCarriesIt()
        {
            var c = Fresh(); c.Save.Bank = 0; c.Save.InRaid = true; c.CollectTorn(0b10);
            c.Lose();
            c.Advance(Res(cuts: 0b01));
            Assert.AreEqual(Collection.NewPosterBonus, c.Save.Bank, "only the cut this extract carried pays");
            Assert.AreEqual(0b10, c.Save.Records.PostersOwed, "the lost raid's cut is still owed");
            c.Save.Level = 1; c.Advance(Res(cuts: 0b10));
            Assert.AreEqual(2 * Collection.NewPosterBonus, c.Save.Bank);
            Assert.AreEqual(0, c.Save.Records.PostersOwed);
        }

        [Test] public void ADevCampaign_CollectsNothingByTearing()
        {
            var c = Fresh(); c.Save.Dev = true;
            Assert.IsFalse(c.CollectTorn(0b1));
            Assert.AreEqual(0, c.Save.Records.Posters);
        }

        [Test] public void Validate_RefusesABonusOwedForACutNotCollected()
        {
            var s = CampaignSave.NewCampaign(7);
            s.Records.Posters = 0b01; s.Records.PostersOwed = 0b10; Assert.IsNotNull(s.Validate(P));
            s.Records.PostersOwed = 0b01; Assert.IsNull(s.Validate(P));
        }

        [Test] public void TheResumeCode_CarriesTheOwedBonuses()
        {
            var c = Fresh(); c.CollectTorn((1 << 13) | 1); c.Save.Records.Posters |= 1 << 5;
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(c.Save), P, out var b));
            Assert.AreEqual((1 << 13) | (1 << 5) | 1, b.Records.Posters); Assert.AreEqual((1 << 13) | 1, b.Records.PostersOwed);
        }

        [Test] public void TheOwedBits_FitAboveThePosterBits()
        {
            Assert.LessOrEqual(Collection.PosterCuts, CampaignCode.OwedShift);
            Assert.LessOrEqual(Collection.PosterCuts + CampaignCode.OwedShift, 31, "the owed mask stays clear of the sign bit");
        }

        // ---- kr0 2026-11-23 (q-collection-at-tear: "Monsters follow posters too"): a kill files the monster at once and it stays; no bonus

        [Test] public void AKill_JoinsTheBestiaryAtOnce()
        {
            var c = Fresh(); c.Save.Bank = 100;
            Assert.IsTrue(c.CollectKilled(1 << Collection.Walker));
            Assert.AreEqual(1 << Collection.Walker, c.Save.Records.Bestiary); Assert.AreEqual(100, c.Save.Bank, "a monster carries no bonus");
        }

        [Test] public void AMonsterAlreadyInTheBestiary_IsNotFiledAgain()
        {
            var c = Fresh(); c.Save.Records.Bestiary = 1 << Collection.Drone;
            Assert.IsFalse(c.CollectKilled(1 << Collection.Drone));
            Assert.IsTrue(c.CollectKilled((1 << Collection.Drone) | (1 << Collection.Tick)));
            Assert.AreEqual((1 << Collection.Drone) | (1 << Collection.Tick), c.Save.Records.Bestiary);
        }

        [Test] public void ADeathAfterAKill_KeepsTheMonster()
        {
            var c = Fresh(); c.Save.InRaid = true; c.CollectKilled(1 << Collection.Sniper);
            c.Lose();
            Assert.AreEqual(1 << Collection.Sniper, c.Save.Records.Bestiary);
        }

        [Test] public void ALostOpRaidAfterAKill_KeepsTheMonster()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(Ops.FirstLight)); c.Save.InRaid = true; c.CollectKilled(1 << Collection.Bulwark);
            c.LoseOp();   // GDD-D158: a lost op raid loses the op; the collection stays
            Assert.AreEqual(1 << Collection.Bulwark, c.Save.Records.Bestiary);
        }

        [Test] public void AnExtractAfterAKillFiledAtOnce_PaysNothingMoreForIt()
        {
            var c = Fresh(); c.Save.Bank = 0; c.CollectKilled(1 << Collection.Walker);
            c.Advance(Res(killed: 1 << Collection.Walker, scrap: 20));
            Assert.AreEqual(20, c.Save.Bank, "only the raid's scrap banks"); Assert.AreEqual(1 << Collection.Walker, c.Save.Records.Bestiary);
        }

        [Test] public void ADevCampaign_FilesNoKill()
        {
            var c = Fresh(); c.Save.Dev = true;
            Assert.IsFalse(c.CollectKilled(1 << Collection.Walker));
            Assert.AreEqual(0, c.Save.Records.Bestiary);
        }

        [Test] public void AnUnknownMonsterBit_IsNeverFiled()
        {
            var c = Fresh();
            Assert.IsFalse(c.CollectKilled(1 << Collection.Monsters));
            Assert.AreEqual(0, c.Save.Records.Bestiary);
        }

        // ---- collection round 2 (kr0 2026-11-20): the megacorp ads are propaganda and join the collection

        [Test] public void ThePosterSet_IsFourteenCuts_StateThenAds()
        {
            Assert.AreEqual(14, Collection.PosterCuts); Assert.AreEqual(0x3FFF, Collection.PosterMaskAll);
            Assert.AreEqual(8, Collection.StateCuts); Assert.AreEqual(6, Collection.AdCuts);
            Assert.AreEqual(8, Collection.PosterIndex("b-exec-smile")); Assert.AreEqual(13, Collection.PosterIndex("b-umbrella-family"));
        }

        [Test] public void AnAdCut_PaysTheNewPosterBonus_LikeAStateCut()
        {
            var c = Fresh(); c.Save.Bank = 0;
            c.Advance(Res(cuts: (1 << 8) | (1 << 13)));
            Assert.AreEqual(2 * Collection.NewPosterBonus, c.Save.Bank);
            Assert.AreEqual((1 << 8) | (1 << 13), c.Save.Records.Posters);
        }

        [Test] public void EveryCut_PaysAtMost126AtTheBank_OverALifetime()   // 14 x 9; the tear's 1 each is paid in the raid
        {
            var c = Fresh(); c.Save.Bank = 0;
            c.Advance(Res(cuts: Collection.PosterMaskAll));
            c.Save.Level = 1; c.Advance(Res(cuts: Collection.PosterMaskAll));
            Assert.AreEqual(126, c.Save.Bank);
        }

        [Test] public void ANewCampaign_StartsBothCollectionsEmpty()
        {
            var s = CampaignSave.NewCampaign(7);
            Assert.AreEqual(0, s.Records.Posters); Assert.AreEqual(0, s.Records.Bestiary);
        }
        // ---- the Vows tab (GDD-D144 revised, kr0 2026-11-20): every vow shown and every chapel art seen, the moment it is shown

        static Campaign AtFirstSafehouse()
        {
            Ops.BuildEverything(); Stops.ChapelOnly();   // every stop is a Chapel
            var c = Fresh(); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 4321));
            var op = c.CurrentOp;
            Assert.IsNull(c.CompleteRaid(new RaidResult { MaxArmor = 100f, ArmorEnd = 80f, Present = true, OpId = op.Id, OpStep = c.Progress.Step, Kind = op.Route[c.Progress.Step] }));
            Assert.AreEqual(StepKind.Unknown, c.CurrentStep); Assert.AreEqual(StopType.Chapel, c.CurrentStop); return c;
        }
        static int Mask(VowDef[] o) { int m = 0; foreach (var v in o) m |= v.Bit; return m; }

        [TearDown] public void ShipTheTable() { Ops.ResetBuilt(); Stops.ResetBuilt(); }

        [Test] public void SeeingASafehouse_CollectsEveryVowShown_AndItsChapel()
        {
            var c = AtFirstSafehouse(); int shown = Mask(c.VowOffer());
            Assert.IsTrue(c.SeeSafehouse());
            Assert.AreEqual(shown, c.Save.Records.VowsSeen); Assert.AreEqual(1 << Collection.ChapelFor(2), c.Save.Records.Chapels);
            Assert.IsFalse(c.SeeSafehouse(), "a second look adds nothing");
        }

        [Test] public void AVowShownButNotTaken_StaysCollected()
        {
            var c = AtFirstSafehouse(); var o = c.VowOffer(); int shown = Mask(o);
            Assert.IsNull(c.TakeVow(o[0].Id));
            Assert.AreEqual(shown, c.Save.Records.VowsSeen, "the two passed over are cards too");
            Assert.AreEqual(1 << o[0].Id, c.Save.Vows);
        }

        [Test] public void WalkingOn_CollectsTheVowsShown()
        {
            var c = AtFirstSafehouse(); int shown = Mask(c.VowOffer());
            Assert.IsNull(c.SkipVow());
            Assert.AreEqual(shown, c.Save.Records.VowsSeen); Assert.AreEqual(1, c.Save.Records.Chapels);
        }

        [Test] public void AnAnsweredSafehouse_StillCountsItsChapel_ButShowsNoVows()
        {
            var c = AtFirstSafehouse(); Assert.IsNull(c.SkipVow());
            c.Save.Records.VowsSeen = 0; c.Save.Records.Chapels = 0;
            Assert.IsTrue(c.SeeSafehouse());
            Assert.AreEqual(0, c.Save.Records.VowsSeen); Assert.AreEqual(1, c.Save.Records.Chapels);
        }

        [Test] public void ADevCampaign_CollectsNoVowsAndNoChapel()   // TDD-D50
        {
            var c = AtFirstSafehouse(); c.MarkDev();
            Assert.IsFalse(c.SeeSafehouse());
            Assert.IsNull(c.TakeVow(c.VowOffer()[0].Id));
            Assert.AreEqual(0, c.Save.Records.VowsSeen); Assert.AreEqual(0, c.Save.Records.Chapels);
        }

        [Test] public void OutsideASafehouse_NothingIsCollected()
        {
            var c = Fresh(); Assert.IsFalse(c.SeeSafehouse());
            Assert.IsNull(c.StartOp(Ops.FirstLight)); Assert.IsFalse(c.SeeSafehouse(), "at a raid step");
            Assert.AreEqual(0, c.Save.Records.VowsSeen); Assert.AreEqual(0, c.Save.Records.Chapels);
        }

        [Test] public void ANewCampaign_StartsTheVowsAndChapelsEmpty()
        {
            var c = AtFirstSafehouse(); c.SeeSafehouse(); Assert.AreNotEqual(0, c.Save.Records.VowsSeen);
            var s = CampaignSave.NewCampaign(8);
            Assert.AreEqual(0, s.Records.VowsSeen); Assert.AreEqual(0, s.Records.Chapels);
        }

        [Test] public void Validate_RefusesAnUnknownSeenVowOrChapel()
        {
            var s = CampaignSave.NewCampaign(7);
            s.Records.VowsSeen = Vows.AllMask; s.Records.Chapels = Collection.ChapelMaskAll; Assert.IsNull(s.Validate(P));
            s.Records.VowsSeen = 1 << Vows.All.Length; Assert.IsNotNull(s.Validate(P));
            s.Records.VowsSeen = 0; s.Records.Chapels = 1 << Collection.ChapelArts; Assert.IsNotNull(s.Validate(P));
        }

        [Test] public void AVersion5Save_MigratesWithNothingSeen()
        {
            var s = CampaignSave.NewCampaign(7); s.Version = 5; s.Records.VowsSeen = 3; s.Records.Chapels = 1;
            s.Migrate();
            Assert.AreEqual(CampaignSave.CurrentVersion, s.Version); Assert.AreEqual(0, s.Records.VowsSeen); Assert.AreEqual(0, s.Records.Chapels);
        }

        [Test] public void TheChapelTable_HasOneArtToday() { Assert.AreEqual(Collection.ChapelArts, Collection.ChapelIds.Length); Assert.AreEqual(1, Collection.ChapelArts); }
    }
}
