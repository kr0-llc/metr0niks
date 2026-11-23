using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The collection's feel layer (GDD-D140 posters, GDD-D141 monsters, TDD-D45; Proposed): the NEW chips in the raid, the report's NEW row and
    // strip, and the collection screen's deal. Pure numbers and maps, one rule per test; the rules are HardlightCollectionTests and CollectionTests.
    public class HardlightCollectionFeelTests
    {
        // ---- the NEW POSTER chip (EX-5)

        [Test] public void ACutNotInTheSaveIsNew() { Assert.IsTrue(PropagandaFeel.IsNewPoster(2, 0b0001, 0)); }
        [Test] public void ACutInTheSaveIsNotNew() { Assert.IsFalse(PropagandaFeel.IsNewPoster(0, 0b0001, 0)); }
        [Test] public void ASecondTearOfANewCutInOneRaidIsNotNewAgain() { Assert.IsFalse(PropagandaFeel.IsNewPoster(3, 0, 1 << 3), "EX-5: the raid's own earlier tear counts"); }
        [Test] public void ABoardWithNoCollectionCutIsNeverNew() { Assert.IsFalse(PropagandaFeel.IsNewPoster(255, 0, 0)); Assert.IsFalse(PropagandaFeel.IsNewPoster(Collection.PosterCuts, 0, 0)); }
        [Test] public void TheNewChipSaysTheWholePayAndPastTheCapOnlyTheBonus()
        {
            Assert.AreEqual("NEW POSTER +" + HlTune.PropNewPay, PropagandaFeel.NewPayText(1f));
            Assert.AreEqual("NEW POSTER +" + Collection.NewPosterBonus, PropagandaFeel.NewPayText(0f));
        }
        [Test] public void TheNewChipIsBiggerAndLongerThanARepeatsButStillShort()
        {
            Assert.Greater(PropagandaFeel.NewChipScale, 1f); Assert.Greater(PropagandaFeel.NewChipLife, PropagandaFeel.ChipLife); Assert.LessOrEqual(PropagandaFeel.NewChipLife, 2f);
        }

        // ---- I3 and U4: the cut is filed at the tear; the card says so, the pay chip still follows the bonus

        [Test] public void ACutNotInTheCollectionIsAddedToIt() { Assert.IsTrue(PropagandaFeel.AddsToCollection(4, 0b1, 0)); }
        [Test] public void ARepeatIsNeverAddedToTheCollection()
        {
            Assert.IsFalse(PropagandaFeel.AddsToCollection(0, 0b1, 0), "already in the save");
            Assert.IsFalse(PropagandaFeel.AddsToCollection(4, 0, 1 << 4), "torn earlier this raid");
            Assert.IsFalse(PropagandaFeel.AddsToCollection(255, 0, 0), "no collection cut");
        }
        [Test] public void ACutFiledInALostRaidIsNotAddedAgainButStillPaysTheNewBonus()
        {
            Assert.IsFalse(PropagandaFeel.AddsToCollection(2, 0b100, 0));
            Assert.IsTrue(PropagandaFeel.PaysNewBonus(2, 0b100, 0b100, 0), "owed: the NEW POSTER +10 chip shows again");
            Assert.IsFalse(PropagandaFeel.PaysNewBonus(2, 0b100, 0, 0), "paid: a plain +1");
        }
        [Test] public void TheAddedCardNamesTheFamilyAndTheCount()
        {
            Assert.AreEqual("STATE POSTER · 3 OF 14", PropagandaFeel.AddedLine(1, 0b111));
            Assert.AreEqual("MEGACORP AD · 1 OF 14", PropagandaFeel.AddedLine(Collection.StateCuts, 1 << Collection.StateCuts));
        }
        [Test] public void TheAddedCardSitsUnderTheMonsterCardAndOnScreen()
        {
            Assert.Less(PropagandaFeel.AddedAt.y + PropagandaFeel.AddedSize.y / 2, PropagandaFeel.MonsterAt.y - PropagandaFeel.MonsterSize.y / 2, "stacked under the bestiary card, no overlap");
            Assert.Greater(PropagandaFeel.AddedAt.y - PropagandaFeel.AddedSize.y / 2, 60f, "off the crosshair");
            Assert.Less(PropagandaFeel.AddedSize.x / 2, 960f);
        }

        // ---- the NEW MONSTER card

        [Test] public void AMonsterKilledAndNotInTheBestiaryIsAnnounced() { Assert.AreEqual(1 << Collection.Walker, PropagandaFeel.MonstersToAnnounce(1 << Collection.Walker, 0, 0, true)); }
        [Test] public void AMonsterAlreadyInTheBestiaryIsNot() { Assert.AreEqual(0, PropagandaFeel.MonstersToAnnounce(1 << Collection.Drone, 1 << Collection.Drone, 0, true)); }
        [Test] public void AKindIsAnnouncedOncePerRaid() { Assert.AreEqual(0, PropagandaFeel.MonstersToAnnounce(1 << Collection.Tick, 0, 1 << Collection.Tick, true)); }
        [Test] public void TheWardenIsNotAnnouncedWhileItsSwitchIsOff()
        {
            Assert.AreEqual(0, PropagandaFeel.MonstersToAnnounce(1 << Collection.Warden, 0, 0, false));
            Assert.AreEqual(1 << Collection.Warden, PropagandaFeel.MonstersToAnnounce(1 << Collection.Warden, 0, 0, true));
        }
        [Test] public void TheMonsterCardEasesInAndOutAndNeverFlashes()
        {
            Assert.AreEqual(0f, PropagandaFeel.MonsterAlpha(0f)); Assert.AreEqual(0f, PropagandaFeel.MonsterAlpha(PropagandaFeel.MonsterLife));
            Assert.AreEqual(1f, PropagandaFeel.MonsterAlpha(PropagandaFeel.MonsterLife * 0.5f), 1e-4f);
            int turns = 0; float prev = 0f; int dir = 1;
            for (float t = 0f; t <= PropagandaFeel.MonsterLife; t += 0.02f) { float a = PropagandaFeel.MonsterAlpha(t); int d = a > prev + 1e-5f ? 1 : a < prev - 1e-5f ? -1 : dir; if (d != dir) { turns++; dir = d; } prev = a; }
            Assert.LessOrEqual(turns, 1, "one rise and one fall: no strobe");
        }
        [Test] public void TheMonsterCardSitsInsideTheHudAndOffTheCrosshair()
        {
            Assert.Greater(PropagandaFeel.MonsterAt.y, 150f); Assert.Less(PropagandaFeel.MonsterAt.y + PropagandaFeel.MonsterSize.y / 2, 540f - 120f, "under the top bars");
        }
        [Test] public void TheBestiaryCardNamesTheMonsterAndTheCount()
        {
            Assert.AreEqual("ADDED TO BESTIARY", PropagandaFeel.BestiaryText);
            Assert.AreEqual(CollectionScreen.MonsterName(Collection.Walker).ToUpperInvariant() + " · 3 OF " + Collection.Monsters,
                PropagandaFeel.BestiaryLine(Collection.Walker, (1 << Collection.Walker) | (1 << Collection.Drone) | (1 << Collection.Tick)));
        }
        [Test] public void AMonsterFiledThisRaidIsStillAnnouncedOnce()   // the kill files it into the save at once; the card compares with the bestiary at the drop
        {
            int atDrop = 0, shown = 0;
            Assert.AreEqual(1 << Collection.Walker, PropagandaFeel.MonstersToAnnounce(1 << Collection.Walker, atDrop, shown, true));
            shown |= 1 << Collection.Walker;
            Assert.AreEqual(0, PropagandaFeel.MonstersToAnnounce(1 << Collection.Walker, atDrop, shown, true), "never twice");
        }

        // ---- the report

        [Test] public void TheNewRowAddsTheBonusSoTheReceiptStillAddsUp()
        {
            var snap = new ReportScreen.Snap { Total = new WaveStats { ScrapKills = 10, Propaganda = 2, ScrapPropaganda = 2 } };
            int bank = 10 + 2 + 2 * Collection.NewPosterBonus;
            var r = ReportScreen.Receipt(snap, bank, 0, 0, 2);
            var row = r.Lines.Find(l => l.Label == ReportScreen.NewPostersLine(2));
            Assert.AreEqual("+" + 2 * Collection.NewPosterBonus, row.Value); Assert.IsFalse(r.NotBanked); Assert.AreEqual(bank, ReportScreen.Sum(r));
        }
        [Test] public void NoNewPostersNoNewRow()
        {
            var r = ReportScreen.Receipt(new ReportScreen.Snap { Total = new WaveStats { ScrapKills = 10 } }, 10, 0, 0, 0);
            Assert.IsFalse(r.Lines.Exists(l => l.Label != null && l.Label.StartsWith("NEW")));
        }
        [Test] public void TheReceiptLineSaysThePosterBonusPaid() { Assert.AreEqual("POSTER BONUS ×1", ReportScreen.NewPostersLine(1)); Assert.AreEqual("POSTER BONUS ×3", ReportScreen.NewPostersLine(3)); }
        [Test] public void TheCollectionLineCountsTheSave() { Assert.AreEqual("Collection: 3 of 14", ReportScreen.CollectionLine(0b10101, 0, 1)); }
        [Test] public void AQuietRaidHasNoCollectionLine() { Assert.IsNull(ReportScreen.CollectionLine(0b10101, 0, 0)); }
        [Test] public void TheStripPinsOneAfterAnotherAfterTheCount()
        {
            Assert.AreEqual(0f, ReportScreen.StripIn(ReportScreen.CountTime, 0, false), "nothing before the count lands");
            Assert.Greater(ReportScreen.StripIn(ReportScreen.StripDelay + ReportScreen.StripSlide, 0, false), ReportScreen.StripIn(ReportScreen.StripDelay + ReportScreen.StripSlide, 1, false));
            Assert.AreEqual(1f, ReportScreen.StripIn(0f, 5, true), "reduced effects: pinned at once");
        }
        [Test] public void TheStripStaysOnTheScreenBesideTheReceipt()
        {
            for (int j = 0; j < ReportScreen.StripMax; j++)
            {
                var p = ReportScreen.StripPos(j);
                Assert.Greater(p.x - ReportScreen.StripW / 2, 310f, "right of the receipt"); Assert.Less(p.x + ReportScreen.StripW / 2 + ReportScreen.StripFrom, 960f);
                Assert.Less(Mathf.Abs(p.y) + ReportScreen.StripH / 2, 540f);
            }
        }

        // ---- the collection screen (layout and deal)

        [Test] public void EveryTileAndCardFitsTheReferenceScreen()
        {
            for (int i = 0; i < Collection.PosterCuts; i++) { var p = CollectionScreen.TilePos(i); Assert.Less(Mathf.Abs(p.x) + CollectionScreen.TileW / 2, 960f); Assert.Less(Mathf.Abs(p.y) + CollectionScreen.TileH / 2, 540f); }
            for (int i = 0; i < Collection.Monsters; i++) { var p = CollectionScreen.CardPos(i); Assert.Less(Mathf.Abs(p.x) + CollectionScreen.CardW / 2, 960f); Assert.Less(Mathf.Abs(p.y) + CollectionScreen.CardH / 2, 540f); }
        }
        [Test] public void NoTwoTilesOverlap()
        {
            for (int a = 0; a < Collection.PosterCuts; a++) for (int b = a + 1; b < Collection.PosterCuts; b++)
            {
                var d = CollectionScreen.TilePos(a) - CollectionScreen.TilePos(b);
                Assert.IsTrue(Mathf.Abs(d.x) >= CollectionScreen.TileW || Mathf.Abs(d.y) >= CollectionScreen.TileH, $"{a} and {b}");
            }
        }
        [Test] public void TheDealStaggersAndReducedEffectsSkipIt()
        {
            Assert.Greater(CollectionScreen.Deal(CollectionScreen.DealTime * 0.5f, 0, false), CollectionScreen.Deal(CollectionScreen.DealTime * 0.5f, 3, false));
            Assert.AreEqual(1f, CollectionScreen.Deal(0f, 7, true));
            Assert.AreEqual(1f, CollectionScreen.DealScale(1f), 1e-5f); Assert.AreEqual(CollectionScreen.DealFrom, CollectionScreen.DealScale(0f), 1e-5f);
        }
        [Test] public void TheTabsCountTheSave()
        {
            Assert.AreEqual("POSTERS 2 OF 14", CollectionScreen.TabLabel(CollectionScreen.Tab.Posters, 0b11));
            Assert.AreEqual("MONSTERS 0 OF 6", CollectionScreen.TabLabel(CollectionScreen.Tab.Monsters, 0), "GDD-D190: Bulwarks off, none filed");
            Assert.AreEqual("MONSTERS 1 OF 7", CollectionScreen.TabLabel(CollectionScreen.Tab.Monsters, 1 << Collection.Bulwark), "a filed Bulwark still counts");
        }
        // ---- collection round 2 (kr0 2026-11-20): the megacorp ads in their own section; a monster is filed by a kill
        [Test] public void TheAdsSitInTheirOwnRowUnderTheStateCuts()
        {
            for (int i = 0; i < Collection.StateCuts; i++) for (int j = Collection.StateCuts; j < Collection.PosterCuts; j++)
                Assert.Greater(CollectionScreen.TilePos(i).y - CollectionScreen.TileH / 2, CollectionScreen.TilePos(j).y + CollectionScreen.TileH / 2, $"{i} over {j}");
            Assert.Greater(CollectionScreen.SectionPos(false).y, CollectionScreen.TilePos(0).y + CollectionScreen.TileH / 2, "STATE over its row");
            Assert.Greater(CollectionScreen.SectionPos(true).y, CollectionScreen.TilePos(Collection.StateCuts).y + CollectionScreen.TileH / 2, "MEGACORP over its row");
            Assert.Less(CollectionScreen.SectionPos(true).y + 20f, CollectionScreen.TilePos(0).y - CollectionScreen.TileH / 2, "MEGACORP under the State row");
        }
        [Test] public void ThePostersTabCountsFourteen() => Assert.AreEqual("POSTERS 14 OF 14", CollectionScreen.TabLabel(CollectionScreen.Tab.Posters, Collection.PosterMaskAll));
        [Test] public void AnUndiscoveredMonsterAsksForAKill() { Assert.AreEqual("???", CollectionScreen.UnknownName); Assert.AreEqual("Defeat one to file it.", CollectionScreen.UndiscoveredLine); Assert.AreEqual(CollectionScreen.UndiscoveredLine, CollectionScreen.Hint); }
        [Test] public void TheDaoLineAndTheBarkAreLeftToTheLoreWriter() { Assert.AreEqual("", CollectionScreen.DaoLine); Assert.AreEqual("", PropagandaFeel.NewPosterBark); }
    }
}
