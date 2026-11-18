using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // The collections in the save (GDD-D139 posters, GDD-D140 bestiary, TDD-D45; Proposed, built behind these defaults). One rule per test.
    public class CollectionTests
    {
        static RulesProfile P => RulesProfile.Default;
        static Campaign Fresh() => new Campaign(CampaignSave.NewCampaign(7), P);
        static RaidResult Res(int cuts = 0, int seen = 0, int scrap = 0) => new RaidResult { Scrap = scrap, MaxArmor = 100f, PropCuts = cuts, Seen = seen, Present = true };

        [Test] public void TheTables_HaveTheirFixedSizes()
        {
            Assert.AreEqual(Collection.PosterCuts, Collection.PosterIds.Length);
            Assert.AreEqual(Collection.Monsters, Collection.MonsterIds.Length);
            Assert.AreEqual("warden", Collection.MonsterIds[Collection.Warden]); Assert.AreEqual("juggernaut", Collection.MonsterIds[Collection.Juggernaut]);
            Assert.AreEqual(7, Collection.PosterIndex("f-eye-truss")); Assert.AreEqual(-1, Collection.PosterIndex("b-grin"), "a megacorp ad is not a poster");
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
            c.Advance(Res(cuts: ~0, seen: ~0));
            Assert.AreEqual(Collection.PosterMaskAll, c.Save.Records.Posters); Assert.AreEqual(Collection.MonsterMaskAll, c.Save.Records.Bestiary);
            Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void AnExtract_OrsTheMonstersSeen_IntoTheBestiary_AndPaysNothingForThem()
        {
            var c = Fresh(); c.Save.Records.Bestiary = 1 << Collection.Drone; c.Save.Bank = 50;
            c.Advance(Res(seen: (1 << Collection.Walker) | (1 << Collection.Drone)));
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

        [Test] public void ANewCampaign_StartsBothCollectionsEmpty()
        {
            var s = CampaignSave.NewCampaign(7);
            Assert.AreEqual(0, s.Records.Posters); Assert.AreEqual(0, s.Records.Bestiary);
        }
    }
}
