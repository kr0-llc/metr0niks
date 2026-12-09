using Hardlight.Netplay;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using NUnit.Framework;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // GDD-D153 slice 1: the Unknown stop ("?") in the op flow. Core's draw is StopsTests; these check the Runtime wiring: the step's name,
    // where a solo Drop in lands, the room's op, the op kind byte, and the stop screen titling itself by the drawn type. EditMode, no scene.
    public sealed class HardlightUnknownStopTests
    {
        GameObject root;

        [SetUp] public void Ship() { Ops.ResetBuilt(); Stops.ResetBuilt(); OpFlow.ResetViewsBuilt(); }
        [TearDown] public void Drop() { Ops.ResetBuilt(); Stops.ResetBuilt(); OpFlow.ResetViewsBuilt(); if (root != null) Object.DestroyImmediate(root); root = null; }

        // op 2 at its first stop (route step 1), seed base 77
        static Campaign AtFirstStop()
        {
            var c = new Campaign(CampaignSave.NewCampaign(11)); c.Progress.Take(1);
            Assert.IsNull(c.StartOp(2, 77));
            Assert.AreEqual(OpFlow.Drop.Raid, OpFlow.SoloDrop(c, 77, out var s));
            c.BeginRaid(OpFlow.RaidSeed(c.Progress.OpSeed, s.Step));
            var res = new RaidResult { Scrap = 30, MaxArmor = RulesProfile.Default.MechArmor, ArmorEnd = 50, OpId = s.OpId, OpStep = s.Step, Kind = s.Kind, Present = true };
            Assert.AreEqual(OpAfter.RestStop, OpFlow.Extracted(c, s, res, true, out _), "the stop's screen follows the report");
            Assert.AreEqual(StepKind.Unknown, c.CurrentStep); return c;
        }

        HlGame Game(Campaign c) { root = new GameObject("game"); var g = root.AddComponent<HlGame>(); g.Campaign = c; return g; }

        // ---- the slow intro (kr0 2026-11-23): the picture rises out of black, then the panel; Space brings the panel, never also pressing a button

        [Test] public void TheIntro_HidesThePanel_UntilThePictureIsUp_ThenFadesItIn()
        {
            var g = Game(AtFirstStop()); var sh = SafehouseScreen.Create(g); sh.ForceIntro = true; sh.Show(true);
            Assert.IsTrue(sh.Introducing); Assert.AreEqual(0f, sh.PanelAlphaShown); Assert.AreEqual(1f, sh.VeilShown, 1e-3f, "black first"); Assert.IsFalse(sh.PanelLive);
            for (int i = 0; i < 15; i++) sh.TickIntro(0.1f);   // 1.5 s
            Assert.AreEqual(0f, sh.PanelAlphaShown, "the panel waits"); Assert.Less(sh.VeilShown, 0.9f); Assert.Greater(sh.VeilShown, 0.1f, "the picture is half up");
            while (sh.Introducing && sh.PanelAlphaShown < 1f) sh.TickIntro(0.1f);
            Assert.AreEqual(1f, sh.PanelAlphaShown); Assert.AreEqual(0f, sh.VeilShown, 0.02f);
        }

        [Test] public void Space_BringsThePanelAtOnce_ButTheSkipFrameTakesNoPress()
        {
            var g = Game(AtFirstStop()); var sh = SafehouseScreen.Create(g); sh.ForceIntro = true; sh.Show(true);
            sh.TickIntro(0.5f); sh.SkipIntro(); sh.TickIntro(StopFeel.PanelFade);
            Assert.AreEqual(1f, sh.PanelAlphaShown, "the panel is up after its short fade, not after the full wait");
            Assert.IsFalse(sh.PanelLive, "the frame Space skipped on presses nothing (CONTINUE stays shut)");
        }

        [Test] public void InBatchMode_TheStopOpensWithoutTheIntro_UnlessForced()
        {
            if (!Application.isBatchMode) Assert.Ignore("batch mode only (the Editor's Test Runner plays the intro)");
            var g = Game(AtFirstStop()); var sh = SafehouseScreen.Create(g); sh.Show(true);
            Assert.IsFalse(sh.Introducing); Assert.AreEqual(1f, sh.PanelAlphaShown); Assert.IsTrue(sh.PanelLive);
        }

        [Test] public void TheUnknownStep_IsNamedUnknown_OnTheRouteAndInCaps()
        {
            Assert.AreEqual("Unknown", OpFlow.Name(StepKind.Unknown));
            Assert.AreEqual("UNKNOWN", PlayerWords.MissionKindCaps(StepKind.Unknown));
        }

        [Test] public void TheOpKindByte_Renumbered_AndTheProtocolMovedWithIt()
        {
            Assert.AreEqual(0, (int)(byte)StepKind.Uplink); Assert.AreEqual(1, (int)(byte)StepKind.Strike); Assert.AreEqual(2, (int)(byte)StepKind.Convoy);
            Assert.AreEqual(3, (int)(byte)StepKind.Unknown); Assert.AreEqual(4, (int)(byte)StepKind.Hold);
            Assert.AreEqual(155, HlBuild.Protocol);   // 30: the Foundry structure pass (kit slice 4a; 29 is main's pile bunker push)
        }

        [Test] public void ASoloDropIn_AtAnUnknownStop_StandsAtTheStop()
        {
            var c = AtFirstStop();
            Assert.AreEqual(OpFlow.Drop.RestStop, OpFlow.SoloDrop(c, 77, out var s)); Assert.IsFalse(s.IsOp);
            Assert.IsFalse(OpFlow.Current(c).IsOp, "a stop is no mission to drop into");
        }

        [Test] public void TheRoomsOp_SkipsTheStop_ToTheNextMission()
        {
            var c = AtFirstStop(); var room = OpFlow.RoomOp(c);
            Assert.AreEqual(2, room.OpId); Assert.AreEqual(2, room.Step); Assert.AreEqual(StepKind.Strike, room.Kind);
            Assert.IsFalse(OpFlow.CheckRoomStamp(2, 1, (byte)StepKind.Unknown, 2, 2, RulesProfile.Default).IsOp, "a stop is never a room's mission");
        }

        [Test] public void TheGamesStop_IsTheCampaignsDraw_AndNoneAtAMission()
        {
            var c = AtFirstStop(); var g = Game(c);
            Assert.IsNotNull(g.CurrentStop, "a stop has a type: Chapel, Night Bazaar or the Defector");
            Assert.AreEqual(c.CurrentStop, g.CurrentStop);
            Assert.IsNull(c.LeaveRestStop()); Assert.IsNull(g.CurrentStop, "the Sabotage step is a mission");
        }

        [Test] public void TheStopScreen_TitlesAChapel_CHAPEL_WithVowsAndRepair()
        {
            Stops.ChapelOnly();
            var c = AtFirstStop(); var g = Game(c);
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            Assert.AreEqual("CHAPEL", sh.Title.text);
            Assert.IsTrue(sh.Cards[0].gameObject.activeSelf, "the Chapel offers its vows"); Assert.IsFalse(sh.Repair.gameObject.activeSelf, "77e888aa: the vow comes first");
            Assert.IsNull(sh.DoWalkOn()); Assert.IsTrue(sh.Repair.gameObject.activeSelf, "then the Repair card");
        }

        [Test] public void TheStopScreen_OnADrawnDefector_TitlesIt_ShowsThreeCards_AndNoRepair()
        {
            Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true);   // forced for the wiring
            var c = AtFirstStop(); c.Save.Bank = 500; var g = Game(c);
            Assert.AreEqual(StopType.Defector, g.CurrentStop);
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            Assert.AreEqual("THE DEFECTOR", sh.Title.text);
            Assert.IsTrue(sh.Cards[0].gameObject.activeSelf); Assert.IsTrue(sh.Cards[1].gameObject.activeSelf); Assert.IsTrue(sh.Cards[2].gameObject.activeSelf, "Expunge records and two Stolen plans");
            StringAssert.Contains(StopText.ExpungeName, sh.Cards[0].GetComponentInChildren<UnityEngine.UI.Text>().text);
            StringAssert.Contains(StopText.PlansName, sh.Cards[1].GetComponentInChildren<UnityEngine.UI.Text>().text);
            StringAssert.Contains(StopText.PlansName, sh.Cards[2].GetComponentInChildren<UnityEngine.UI.Text>().text);
            Assert.IsFalse(sh.WalkOn.gameObject.activeSelf, "77e888aa: CONTINUE walks on, no second link"); Assert.IsFalse(sh.Repair.gameObject.activeSelf, "the Defector never repairs");
            Assert.IsTrue(sh.Continue.interactable, "a deal never holds Continue back: leaving walks on");
        }

        [Test] public void TheStopScreen_AtADefector_TakesADeal_ThenShowsWhatWasTaken()
        {
            Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true);
            var c = AtFirstStop(); c.Save.Bank = 500; c.Progress.Crack = 2900; var g = Game(c);
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            Assert.IsNull(sh.DoTake(0)); Assert.IsNull(sh.DoTake(0), "the second press pays");
            Assert.AreEqual(1900, c.Progress.Crack, "Expunge records: -1,000 off this op's meter"); Assert.AreEqual(500 - c.WipePrice(), c.Save.Bank);
            Assert.IsFalse(sh.Cards[0].gameObject.activeSelf, "one deal a visit"); Assert.IsFalse(sh.WalkOn.gameObject.activeSelf);
            Assert.IsTrue(sh.VowsLine.gameObject.activeSelf); StringAssert.StartsWith("ALERT LEVEL 3", sh.VowsLine.text, "the line says where the meter stands now");
            Assert.IsNotNull(sh.DoTake(1), "the Plans are gone with the officer");
        }

        // GDD-D153 (8) reworked: every deal is two presses, and the card names the mob, 1 in 10, x1.5, the Crackdown cost and the price first
        [Test] public void TheFirstPress_OnlySelectsADeal_ShowingThePrice_TheSecondPays()
        {
            Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true);
            var c = AtFirstStop(); c.Save.Bank = 500; var g = Game(c);
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            var unit = c.PlansOffer()[0]; int price = c.PlansPrice();
            Assert.AreEqual(-1, sh.PendingDeal);
            Assert.IsNull(sh.DoTake(1)); Assert.AreEqual(1, sh.PendingDeal);
            Assert.AreEqual(500, c.Save.Bank, "nothing paid yet"); Assert.AreEqual(0, c.Progress.Exposed); Assert.AreEqual(0, c.Progress.Crack); Assert.IsTrue(c.DefectorOpen);
            StringAssert.Contains($"PAY {price} SCRAP", sh.Prompt.text); StringAssert.Contains("again", sh.Prompt.text); StringAssert.DoesNotContain("Esc", sh.Prompt.text, "77e888aa: no key names in the words");
            Assert.IsNull(sh.DoTake(1)); Assert.AreEqual(-1, sh.PendingDeal);
            Assert.AreEqual(500 - price, c.Save.Bank); Assert.AreEqual(1 << unit, c.Progress.Exposed); Assert.AreEqual(Stops.PlansCrack, c.Progress.Crack);
            StringAssert.Contains("ALERT LEVEL 2", sh.VowsLine.text, "after the buy the line says what it cost");
        }

        // GDD-D154, GF-6 (kr0: the player must understand the trade-off): the first press puts the card's Crackdown line in the confirm prompt
        [Test] public void TheFirstPress_OnStolenPlans_RepeatsTheRedWarning_InTheConfirmLine()
        {
            Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true);
            var c = AtFirstStop(); c.Save.Bank = 500; c.Progress.Crack = 2000; var g = Game(c);
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            Assert.IsNull(sh.DoTake(1));
            StringAssert.Contains(StopText.Red("WARNING: Alert Level 3 -> 4 (+1,250) for this op."), sh.Prompt.text);
            Assert.IsTrue(sh.CancelDeal());
            Assert.IsNull(sh.DoTake(0));
            StringAssert.Contains("Alert Level 3 -> 1 (-1,000).", sh.Prompt.text, "Expunge mirrors it");
        }

        [Test] public void TheExpungeCard_IsGreyedAtZero_AndSaysWhy()
        {
            Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true);
            var c = AtFirstStop(); c.Save.Bank = 500; var g = Game(c);
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            Assert.IsFalse(sh.Cards[0].interactable); sh.HoverCard(0);   // 77e888aa: the reason is a detail: it opens on hover
            StringAssert.Contains(StopText.ExpungeNone, sh.Cards[0].GetComponentInChildren<UnityEngine.UI.Text>().text);
            Assert.IsNotNull(sh.DoTake(0)); Assert.AreEqual(-1, sh.PendingDeal, "a greyed card never selects");
        }

        [Test] public void AnotherCardMovesTheSelection_EscCancelsIt_AndWalkingOnDropsIt_NothingPaid()
        {
            Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true);
            var c = AtFirstStop(); c.Save.Bank = 500; c.Progress.Crack = 1000; var g = Game(c);
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            Assert.IsNull(sh.DoTake(1)); Assert.IsNull(sh.DoTake(2)); Assert.AreEqual(2, sh.PendingDeal, "the other card took the selection");
            Assert.AreEqual(500, c.Save.Bank); Assert.AreEqual(0, c.Progress.Exposed);
            Assert.IsTrue(sh.CancelDeal()); Assert.AreEqual(-1, sh.PendingDeal); Assert.IsFalse(sh.CancelDeal(), "nothing left to cancel");
            Assert.IsNull(sh.DoTake(0)); Assert.AreEqual(0, sh.PendingDeal); Assert.AreEqual(1000, c.Progress.Crack, "Expunge too: one press selects");
            Assert.IsNull(sh.DoWalkOn()); Assert.AreEqual(-1, sh.PendingDeal); Assert.AreEqual(500, c.Save.Bank); Assert.AreEqual(1000, c.Progress.Crack);
        }

        // kr0 2026-11-30: the stop panel's two CTAs are pink CONTINUE and dark SAVE & QUIT; no Quit-here or save-code button; the title's CONTINUE names the next step
        [Test] public void TheStopPanel_HasContinueAndSaveAndQuit_NoSaveCodeButton()
        {
            var c = AtFirstStop(); var g = Game(c);
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            Assert.AreEqual("SAVE & QUIT", sh.Quit.GetComponentInChildren<UnityEngine.UI.Text>(true).text);
            StringAssert.StartsWith("CONTINUE: ", sh.Continue.GetComponentInChildren<UnityEngine.UI.Text>(true).text);
            foreach (var b in sh.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                var t = b.GetComponentInChildren<UnityEngine.UI.Text>(true); if (t == null) continue;
                StringAssert.DoesNotContain("CODE", t.text); StringAssert.DoesNotContain("QUIT HERE", t.text);
            }
            string next = g.NextStepLabel();
            Assert.IsNotNull(next); Assert.AreEqual(sh.Continue.GetComponentInChildren<UnityEngine.UI.Text>(true).text, "CONTINUE: " + next, "the title and the stop name the same step");
            Assert.AreEqual(TitleScreen.PrimaryLabel(1) + ": " + next, TitleScreen.PrimaryLabelAt(1, next));
            Assert.AreEqual(TitleScreen.PrimaryLabel(1), TitleScreen.PrimaryLabelAt(1, null), "away from a stop it stays CONTINUE");
            Assert.AreEqual(TitleScreen.PrimaryLabel(0), TitleScreen.PrimaryLabelAt(0, next), "no campaign: NEW CAMPAIGN");
        }

        [Test] public void APlansCard_NamesTheMob_OneInTen_X15_TheTierWarning_AndThePrice_BeforeTheChoice()
        {
            Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true);
            var c = AtFirstStop(); c.Save.Bank = 500; c.Progress.Crack = 2000; var g = Game(c);
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            var offer = c.PlansOffer();
            for (int i = 0; i < offer.Length; i++)
            {
                var label = sh.Cards[1 + i].GetComponentInChildren<UnityEngine.UI.Text>();
                StringAssert.Contains(Stops.UnitName(offer[i]).ToUpperInvariant(), label.text); StringAssert.Contains($"{c.PlansPrice()} scrap", label.text);
                StringAssert.DoesNotContain("WARNING", label.text, "77e888aa: closed, the card is its name and price only");
                sh.HoverCard(1 + i); var t = label.text;   // the details open on hover
                bool boss = offer[i] == (int)Stops.Unit.Juggernaut || offer[i] == (int)Stops.Unit.Warden;   // a boss has one weak point of its own: not "1 in 10"
                if (boss) StringAssert.Contains("weak point", t); else StringAssert.Contains("1 in 10", t);
                StringAssert.Contains("x1.5", t); StringAssert.Contains("WARNING: Alert Level 3 -> 4 (+1,250) for this op.", t);
            }
            sh.HoverCard(-1);
        }

        [Test] public void EveryPlansCard_FitsItsCard()
        {
            Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true);
            var c = AtFirstStop(); c.Save.Bank = 500; var g = Game(c);
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            UnityEngine.Canvas.ForceUpdateCanvases();
            var t = sh.Cards[1].GetComponentInChildren<UnityEngine.UI.Text>();
            for (int u = 0; u < Stops.ExposedTypes; u++)
            {
                foreach (int now in new[] { 0, 2000, 9050 }) { t.text = StopText.PlansCard(u, 108, now); Assert.LessOrEqual(t.preferredHeight, t.rectTransform.rect.height, Stops.UnitName(u) + " at " + now + " overflows its card"); }
                t.text = StopText.ExpungeCard(72, 2900);
                Assert.LessOrEqual(t.preferredHeight, t.rectTransform.rect.height, "the Expunge card overflows");
            }
        }

        [Test] public void ABossPlansCard_SaysItsOwnWeakPoint_NotOneInThree()
        {
            StringAssert.DoesNotContain("1 in 10", StopText.PlansLine((int)Stops.Unit.Juggernaut)); StringAssert.Contains("x1.5", StopText.PlansLine((int)Stops.Unit.Warden));
            StringAssert.Contains("Alert Level 3 -> 4", StopText.PlansCard((int)Stops.Unit.Juggernaut, 108, 2000), "the card carries the tier warning");
        }

        [Test] public void TheStopScreen_AtADefector_GreysADealTheBankCannotPay()
        {
            Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true);
            var c = AtFirstStop(); var g = Game(c);
            c.Save.Bank = c.WipePrice(); c.Progress.Crack = 2000;   // pays Expunge, not the Plans
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            Assert.IsTrue(sh.Cards[0].interactable); Assert.IsFalse(sh.Cards[1].interactable); Assert.IsFalse(sh.Cards[2].interactable);
            Assert.IsNotNull(sh.DoTake(1), "a deal the bank cannot pay does not even select"); Assert.AreEqual(-1, sh.PendingDeal);
        }

        [Test] public void TheStopScreen_PlaysTheDefectorsAlley_NotAChapel()
        {
            Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true);
            var c = AtFirstStop(); var g = Game(c);
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            Assert.AreEqual(10 + (int)StopType.Defector, sh.ChapelScene, "the ASSET-084 alley poster (Resources/Ui/Safehouse/stop-defector-poster)");
            Assert.IsNotNull(ChapelLoops.StopClipFor(StopType.Defector), "the alley loop is in ChapelLoops.StopScenes");
            Assert.IsNull(ChapelLoops.StopClipFor(StopType.Chapel)); Assert.IsNull(ChapelLoops.StopPosterPath(StopType.Chapel));
        }

        [Test] public void ContinuingFromADefector_WalksOn_AndADeathAfterLosesTheOp_AsANewRun()
        {
            Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true);
            var c = AtFirstStop(); c.Save.Bank = 500; var g = Game(c); int run = c.Progress.Run;
            Assert.IsTrue(c.DefectorOpen);
            Assert.IsNull(c.LeaveRestStop()); Assert.IsFalse(c.DefectorOpen, "walking on answers the stop");
            c.BeginRaid(); c.LoseOp();
            Assert.AreEqual(0, c.Progress.Step, "GDD-D158: a lost mission loses the op, no stop is a checkpoint");
            Assert.AreEqual(run + 1, c.Progress.Run); Assert.AreEqual(0, c.Progress.StopDone, "the new run's stops are unanswered");
            Assert.AreEqual(500, c.Save.Bank, "the bank is kept");
        }

        // GDD-D153 (10): a co-op visit is a Chapel with repair and no vows, decided on arrival (review 2026-11-20 items 1 and 2)
        [Test] public void ACoOpVisit_IsAChapel_WithRepairAndNoVows_AndNothingWaitsOnAVow()
        {
            Stops.ChapelOnly();   // the solo offer below needs a Chapel
            var c = AtFirstStop(); c.Save.Bank = 500; var g = Game(c);
            int solo = c.VowOffer()[0].Id;
            g.ArriveAtStop(true);
            Assert.IsTrue(g.StopIsCoop); Assert.AreEqual(StopType.Chapel, g.CurrentStop); Assert.IsNull(g.StopVowOffer());
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            Assert.AreEqual("CHAPEL", sh.Title.text);
            Assert.IsFalse(sh.Cards[0].gameObject.activeSelf, "no vow cards"); Assert.IsFalse(sh.WalkOn.gameObject.activeSelf);
            Assert.IsTrue(sh.Repair.interactable, "repair is live: nothing to answer first"); Assert.IsTrue(sh.Continue.interactable);
            Assert.IsNotNull(g.TakeVow(solo)); Assert.IsNotNull(g.SkipVow()); Assert.AreEqual(0, c.Save.Vows);
            Assert.IsNull(sh.DoRepair()); Assert.AreEqual(c.MaxArmorNow(), c.Progress.CarriedArmor);
        }

        [Test] public void TheStopsCoOpFlag_IsFixedOnArrival_NotReadFromTheLink()
        {
            Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true);
            var c = AtFirstStop(); var g = Game(c);
            Assert.IsFalse(g.StopIsCoop, "solo until an arrival says otherwise"); Assert.AreEqual(StopType.Defector, g.CurrentStop);
            g.ArriveAtStop(true); Assert.AreEqual(StopType.Chapel, g.CurrentStop);
            Assert.AreEqual(StopType.Chapel, g.CurrentStop, "read again, the same visit stays a Chapel");
        }

        // GDD-D153 (1): an op in progress in an unbuilt district (a hand-made code) never drops into a mission (review 2026-11-20 item 4)
        [Test] public void AnOpInProgressInAnUnbuiltDistrict_GoesToTheMap_AndPickOpRefusesIt()
        {
            Ops.BuildEverything();
            var c = new Campaign(CampaignSave.NewCampaign(11)); c.Progress.Take(1); c.Progress.Take(2); Assert.IsNull(c.StartOp(3, 7));
            Ops.ResetBuilt();
            Assert.AreEqual(OpFlow.Drop.CityMap, OpFlow.SoloDrop(c, 77, out var s)); Assert.IsFalse(s.IsOp);
            var g = Game(c);
            Assert.AreEqual("not built yet (the Ministry Core district)", g.PickOp(3));
            Assert.AreEqual(0, c.Progress.Step); Assert.IsFalse(c.Save.InRaid, "no mission began");
        }

        [Test] public void AnOpWhoseDistrictIsNotBuilt_ReadsNotBuiltYet_ByDistrict()
        {
            Assert.AreEqual("not built yet (the Glass Quarter district)", OpFlow.NotBuiltLine(4));
            Assert.IsFalse(OpFlow.Playable(4)); Assert.IsTrue(OpFlow.Playable(2));
        }
    }
}
