using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // Slice 6b: the city map, the safehouse screen and Dao's counter (BOARD.md "Garage hub and city map: plan"). EditMode, no scene, one rule per test.
    // The digit keys' body is a node click, driven here; the key reads themselves are in CityMapScreen.Update. GDD-D172: four districts in story order.
    public sealed class HardlightCityMapViewTests
    {
        GameObject root; HlGame g; CityMapScreen map;

        static Campaign Fresh() => new Campaign(CampaignSave.NewCampaign(11));
        static Campaign WithDone(params int[] ids) { var c = Fresh(); foreach (int id in ids) c.Progress.Take(id); return c; }

        void Open(Campaign c)
        {
            root = new GameObject("game"); g = root.AddComponent<HlGame>(); g.Campaign = c;
            map = CityMapScreen.Create(g); map.Show(true);
        }

        // The shipped build has every kind's views (2026-11-19, op 2 playable); these tests of the gate close it by hand, as the mechanism still works.
        [SetUp] public void CloseTheGate() { OpFlow.SetViewsBuilt(StepKind.Convoy, false); OpFlow.SetViewsBuilt(StepKind.Strike, false); }

        [Test] public void TheShippedDefault_HasEveryKindsViews_SoOp2IsPlayable()
        {
            OpFlow.ResetViewsBuilt();
            Assert.IsTrue(OpFlow.Playable(2)); Assert.IsNull(OpFlow.FirstViewless(2), "no viewless kind on op 2's route");
            Assert.AreEqual(DistrictId.FoundryBelt, OpFlow.DistrictPlayed(DistrictId.FoundryBelt));
        }

        [TearDown] public void Drop() { Ops.ResetBuilt(); Stops.ResetBuilt(); OpFlow.ResetViewsBuilt(); if (root != null) Object.DestroyImmediate(root); root = null; }

        // Op 2's rules and its views (the release gate: OpFlow.ViewsBuilt is off for Convoy and Strike until the Foundry slice V-c lands).
        static void BuildFoundry()
        {
            Ops.SetBuilt(StepKind.Convoy, true); Ops.SetBuilt(StepKind.Strike, true);
            OpFlow.SetViewsBuilt(StepKind.Convoy, true); OpFlow.SetViewsBuilt(StepKind.Strike, true);
        }

        // ---- the release gate on views (playtester run 2, finding 1)

        [Test]
        public void ReleaseGate_Op2IsComingSoon_WhileConvoyAndStrikeHaveNoViews()
        {
            Assert.IsTrue(Ops.Startable(2), "the rules are built"); Assert.IsFalse(OpFlow.Playable(2), "the views are not");
            Open(WithDone(1)); map.Select(2); Assert.AreEqual(2, map.Selected);
            Assert.AreEqual(CityMapScreen.ComingSoonLabel, map.StartButton.GetComponentInChildren<Text>().text);
            Assert.IsFalse(map.StartEnabled); Assert.AreEqual(CityMapScreen.SoonGunmetal, map.StartButton.image.color); Assert.IsTrue(map.StartLockShown);
            StringAssert.Contains("Coming soon", map.Note.text);
            StringAssert.Contains("COMING SOON", map.NodeLabel(2)); StringAssert.DoesNotContain("CURRENT", map.NodeLabel(2));
            StringAssert.Contains("COMING SOON", map.Sub.text, "the card's state word agrees with the node"); StringAssert.DoesNotContain("CURRENT", map.Sub.text);
            StringAssert.StartsWith("Coming soon", g.PickOp(2), "PickOp refuses it too");
            Assert.IsFalse(g.Campaign.Progress.InOp, "nothing started");
        }

        [Test]
        public void TheMapsStartAndResume_GoThroughTheDropSplash_ForASoloRaid_NotInCoop()
        {
            Assert.IsTrue(HlGame.PickShowsSplash(false, true), "solo, a raid is next: the splash shows the contract, condition and twist");
            Assert.IsFalse(HlGame.PickShowsSplash(true, true), "co-op stays as it was");
            Assert.IsFalse(HlGame.PickShowsSplash(false, false), "no raid next: DropIn opens the map or the stop");
        }

        [Test]
        public void ReleaseGate_FlippingTheViewsFlag_UnlocksOp2()
        {
            OpFlow.SetViewsBuilt(StepKind.Convoy, true); OpFlow.SetViewsBuilt(StepKind.Strike, true);
            Assert.IsTrue(OpFlow.Playable(2));
            Open(WithDone(1)); map.Select(2);
            Assert.AreEqual("START", map.StartButton.GetComponentInChildren<Text>().text); Assert.IsTrue(map.StartEnabled);
            Assert.AreEqual(Hardlight.InkKit.Ink.Pink, map.StartButton.image.color);
            StringAssert.Contains("CURRENT", map.NodeLabel(2));
        }

        [Test]
        public void ReleaseGate_TheDevBypass_PlaysOp2()
        {
            OpFlow.DevViewsBypass = true;
            Assert.IsTrue(OpFlow.Playable(2), "`op 2` still reaches the Convoy for the Foundry thread");
            OpFlow.ResetViewsBuilt(); Assert.IsFalse(OpFlow.DevViewsBypass);
        }

        [Test]
        public void ReleaseGate_AResumeIntoOp2_OpensTheMap_WithTheLockedNote_NotAnEmptyConvoy()
        {
            var c = WithDone(1); Assert.IsNull(c.StartOp(2, 7), "a save or resume code can carry op 2 in progress");
            Assert.AreEqual(OpFlow.Drop.CityMap, OpFlow.SoloDrop(c, 77, out var s)); Assert.IsFalse(s.IsOp);
            Open(c); Assert.AreEqual(2, map.Selected);
            Assert.IsFalse(map.StartEnabled); Assert.AreEqual(CityMapScreen.ComingSoonLabel, map.StartButton.GetComponentInChildren<Text>().text);
            StringAssert.Contains("Coming soon", map.Note.text); Assert.IsTrue(map.LeaveButton.gameObject.activeSelf, "the op can still be left");
            StringAssert.StartsWith("Coming soon", g.PickOp(2));
        }

        [Test]
        public void ReleaseGate_AnOp2ResumeAtItsRestStop_GoesToTheMapNote_NotTheSafehouse()
        {
            var c = AtFoundrySafehouse();                 // op 2 played its Convoy with the views on, then stood at the Safehouse
            OpFlow.SetViewsBuilt(StepKind.Convoy, false); OpFlow.SetViewsBuilt(StepKind.Strike, false);   // the gate closed by hand
            Assert.IsTrue(c.AtRestStop);
            Assert.AreEqual(OpFlow.Drop.CityMap, OpFlow.SoloDrop(c, 77, out var s), "straight to the map note"); Assert.IsFalse(s.IsOp);
            Open(c); Assert.AreEqual(2, map.Selected); Assert.IsFalse(map.StartEnabled);
            StringAssert.Contains("Coming soon", map.Note.text);
        }

        [Test]
        public void ReleaseGate_PickOp_RefusesAnOp2InProgress_AndChangesNothing()
        {
            var c = WithDone(1); Assert.IsNull(c.StartOp(2, 7)); Open(c);
            int step = c.Progress.Step;
            StringAssert.StartsWith("Coming soon", g.PickOp(2));
            Assert.IsTrue(c.Progress.InOp); Assert.AreEqual(2, c.Progress.Op); Assert.AreEqual(step, c.Progress.Step); Assert.IsFalse(c.Save.InRaid, "no raid began");
        }

        [Test]
        public void TheInProgressComingSoonCard_HasATwoLineSubHead_AndLeaveSaysWhatIsKept()
        {
            var c = WithDone(1); Assert.IsNull(c.StartOp(2, 7)); Open(c);
            Assert.AreEqual(2, map.Sub.text.Split('\n').Length); StringAssert.Contains("COMING SOON · STEP 1 OF 5", map.Sub.text);
            var leave = map.LeaveButton.GetComponentInChildren<Text>().text;
            foreach (var w in new[] { "scrap", "unlocks", "paid steps" }) StringAssert.Contains(w, leave);
        }

        [Test]
        public void AnUnbuiltOpsNode_SaysComingSoon_NotOpen()
        {
            Open(WithDone(1, 2));
            StringAssert.Contains("COMING SOON", map.NodeLabel(3)); StringAssert.DoesNotContain("CURRENT", map.NodeLabel(3));
            Assert.AreEqual(CityMapScreen.NodeState.Open, map.ShownState(3), "still selectable, to read its card");
        }

        [Test]
        public void WhileOp2Runs_Op3sButton_IsGunmetalAndDisabled()
        {
            BuildFoundry();
            var c = WithDone(1, 2); Assert.IsNull(c.StartOp(2, 7)); Open(c); Assert.IsTrue(map.Select(3));   // op 2 again as a Sweep; op 3 open
            Assert.AreEqual("OP 2 IN PROGRESS", map.StartButton.GetComponentInChildren<Text>().text);
            Assert.IsFalse(map.StartEnabled); Assert.AreEqual(CityMapScreen.SoonGunmetal, map.StartButton.image.color);
            Assert.AreEqual(CityMapScreen.LockGlyph, map.StartButton.GetComponentInChildren<Text>().color, "grey words on a dead button");
        }

        // ---- the states: done, open, locked per done subset

        [Test]
        public void StateOf_FollowsTheDoneSubset_ForEveryUnlockStep()
        {
            var subsets = new[] { new int[0], new[] { 1 }, new[] { 1, 2 }, new[] { 1, 2, 3 }, new[] { 1, 2, 3, 4 } };
            foreach (var done in subsets)
            {
                var p = WithDone(done).Progress;
                for (int id = 1; id <= Ops.Count; id++)
                {
                    var want = System.Array.IndexOf(done, id) >= 0 ? CityMapScreen.NodeState.Done : Ops.Unlockable(id, p.Done) ? CityMapScreen.NodeState.Open : CityMapScreen.NodeState.Locked;
                    Assert.AreEqual(want, CityMapScreen.StateOf(p, id), $"done {{{string.Join(",", done)}}} op {id}");
                }
            }
        }

        [Test]
        public void AnUnlockedBit_StaysUnlocked_EvenWhenItsRequirementsAreNoLongerMet_GddD127()
        {
            var c = Fresh(); c.Progress.Unlocked |= Ops.Bit(4);   // op 4 needs 3, which is not done
            Assert.IsFalse(Ops.Unlockable(4, c.Progress.Done));
            Assert.AreEqual(CityMapScreen.NodeState.Open, CityMapScreen.StateOf(c.Progress, 4));
            Open(c); Assert.AreEqual(CityMapScreen.NodeState.Open, map.ShownState(4)); Assert.IsTrue(map.Select(4));
        }

        [Test]
        public void Hits_UseTheDrawnOutline_EachDistrictsCentreIsInItAndNoOther()
        {
            Open(WithDone(1, 2, 3));
            for (int id = 1; id <= Ops.Count; id++)
                for (int other = 1; other <= Ops.Count; other++)
                    Assert.AreEqual(id == other, map.Contains(other, CityMapScreen.MapPos(id)), $"centre of {id} in outline of {other}");
        }

        [Test]
        public void ARouteEndingOnARestStep_DoesNotBreakTheSafehouseScreen()
        {
            var op = Ops.Get(2); var last = op.Route.Length - 1;
            Assert.IsTrue(Ops.IsRaid(op.Route[last]), "Core: every route ends on the uplink raid; the screen clamps anyway");
        }

        [Test]
        public void ANewSave_ShowsOp1Open_AndTheRestLocked()
        {
            Open(Fresh());
            Assert.AreEqual(CityMapScreen.NodeState.Open, map.ShownState(1));
            for (int id = 2; id <= Ops.Count; id++) Assert.AreEqual(CityMapScreen.NodeState.Locked, map.ShownState(id), "op " + id);
        }

        [Test]
        public void AfterFirstLight_OnlyTheFoundryBeltOpens_TheStoryOrder_GddD172()
        {
            Open(WithDone(1));
            Assert.AreEqual(CityMapScreen.NodeState.Done, map.ShownState(1));
            Assert.AreEqual(CityMapScreen.NodeState.Open, map.ShownState(2));
            for (int id = 3; id <= Ops.Count; id++) Assert.AreEqual(CityMapScreen.NodeState.Locked, map.ShownState(id));
            Assert.AreEqual(2, map.Selected, "the map opens on the first open op not yet taken");
        }

        [Test]
        public void ThreeStates_RestyleTheNode_Label_AndColour()
        {
            BuildFoundry(); Open(WithDone(1));   // op 2 playable, so its node reads OPEN (an unplayable one reads COMING SOON: AnUnbuiltOpsNode_SaysComingSoon_NotOpen)
            Assert.AreEqual(Ink(CityMapScreen.NodeState.Done), map.NodeColor(1)); Assert.AreEqual(Ink(CityMapScreen.NodeState.Open), map.NodeColor(2)); Assert.AreEqual(Ink(CityMapScreen.NodeState.Locked), map.NodeColor(4));
            StringAssert.Contains("KREW-HELD", map.NodeLabel(1)); StringAssert.Contains("CURRENT", map.NodeLabel(2)); StringAssert.Contains("LOCKED", map.NodeLabel(4));
            Assert.IsFalse(map.LockRect(1).gameObject.activeSelf); Assert.IsTrue(map.LockRect(4).gameObject.activeSelf, "a locked district wears the lock");
        }
        static Color Ink(CityMapScreen.NodeState s) => s == CityMapScreen.NodeState.Done ? CityMapScreen.White : s == CityMapScreen.NodeState.Open ? CityMapScreen.Sodium : CityMapScreen.LockedGrey;

        [Test]
        public void TheDistrictCards_SayTheStateAndTheUplink_GddD151()
        {
            BuildFoundry(); Open(WithDone(1));
            foreach (var w in new[] { "UNDERCITY", "KREW-HELD", "UPLINK TAKEN" }) StringAssert.Contains(w, map.CardText(1));
            foreach (var w in new[] { "FOUNDRY BELT", "CURRENT", "STATE UPLINK" }) StringAssert.Contains(w, map.CardText(2));
            foreach (var w in new[] { "MINISTRY CORE", "LOCKED" }) StringAssert.Contains(w, map.CardText(3));
            StringAssert.Contains("GLASS QUARTER", map.CardText(4));
            Assert.Less(map.CardRect(1).anchoredPosition.x, map.CardRect(4).anchoredPosition.x, "the cards run in story order, left to right");
            map.CardButton(4).onClick.Invoke(); Assert.AreEqual(2, map.Selected, "a locked card picks nothing");
            map.CardButton(1).onClick.Invoke(); Assert.AreEqual(1, map.Selected, "a card picks its district like the map");
        }

        [Test]
        public void NoPlayerTextOnTheMap_SaysBossOrNightBazaar()
        {
            Open(WithDone(1, 2, 3));
            for (int id = 1; id <= Ops.Count; id++)
            {
                map.Select(id);
                foreach (var t in map.GetComponentsInChildren<Text>(true)) { StringAssert.DoesNotContain("BOSS", t.text.ToUpperInvariant()); StringAssert.DoesNotContain("BAZAAR", t.text.ToUpperInvariant()); }
            }
        }

        // ---- the nodes stand at the map positions

        [Test]
        public void TheDistricts_StandOnTheNearSideOfTheGlobe_InStoryOrder_TowardsTheHorizon()
        {
            Open(WithDone(1));
            for (int id = 1; id <= Ops.Count; id++)
            {
                var g = CityMapScreen.Globe(CityMapScreen.Spot(id).x, CityMapScreen.Spot(id).y);
                Assert.Greater(g.z, 0.2f, "op " + id + " faces the viewer");
                if (id > 1) { Assert.Greater(CityMapScreen.MapPos(id).x, CityMapScreen.MapPos(id - 1).x, "east of the last"); Assert.Greater(CityMapScreen.MapPos(id).y, CityMapScreen.MapPos(id - 1).y, "further up the globe"); }
            }
        }

        [Test]
        public void TheGlobe_HasItsLimbInTheMap_SoTheCityReadsAsAPlanet()
        {
            float limb = CityMapScreen.GlobeCentreY + CityMapScreen.GlobeRadius;
            Assert.Less(limb, CityMapScreen.MapSize.y * 0.5f, "sky shows above the limb"); Assert.Greater(limb, 0f, "the limb is in the upper half");
            var top = CityMapScreen.Globe(0f, 35f); Assert.AreEqual(limb, top.y, 2f, "35 degrees north of the equator is the limb");
        }

        // ---- selecting

        [Test]
        public void ALockedSelect_DoesNothing_NoSelectionNoMessage()
        {
            Open(WithDone(1)); int sel = map.Selected;
            Assert.IsFalse(map.Select(4));
            map.NodeRect(4).GetComponent<Button>().onClick.Invoke();   // the click path too
            Assert.AreEqual(sel, map.Selected); Assert.AreEqual("", map.Msg.text);
            Assert.AreEqual("FOUNDRY BELT", map.Title.text, "the card still shows the open op");
        }

        [Test]
        public void SelectingAnOpenDistrict_ShowsItsRouteCard_WithChipsBossAndGives()
        {
            Open(WithDone(1, 2)); Assert.AreEqual(3, map.Selected, "the map opens on the current district");
            Assert.AreEqual("MINISTRY CORE", map.Title.text);
            StringAssert.DoesNotContain("ALERT", map.Sub.text);
            Assert.AreEqual(6, map.ChipCount);
            Assert.AreEqual("1  Sabotage", map.ChipText(0)); Assert.AreEqual(StopFeel.ChipText(1, StepKind.Unknown), map.ChipText(1)); Assert.AreEqual(StopFeel.ChipText(3, StepKind.Unknown), map.ChipText(3));
            Assert.IsTrue(map.ChipPulsing(1) && map.ChipPulsing(3), "the \"?\" chips breathe"); Assert.IsFalse(map.ChipPulsing(0) || map.ChipPulsing(5), "the missions do not"); Assert.AreEqual("6  Uplink raid", map.ChipText(5));
            StringAssert.StartsWith("AT THE UPLINK", map.GuardLine.text); StringAssert.Contains("sniper team", map.GuardLine.text);
            StringAssert.Contains("broadcast antennae", map.ObjectiveText.text, "the Krew's objective there (LORE-D13)");
            Assert.AreEqual("STATE UPLINK", map.UplinkLine.text);
            Assert.AreEqual(CityMapScreen.GivesTitle(3), map.GivesHead.text);
            Assert.IsFalse(map.Select(3), "the same district again changes nothing");
        }

        [Test]
        public void ARestStepChip_IsAmber_AndARaidChipIsCyan()
        {
            Open(WithDone(1)); map.Select(2);
            var chip = map.transform.Find("CityMap/Card/Chip 1").GetComponent<Image>(); var raid = map.transform.Find("CityMap/Card/Chip 0").GetComponent<Image>();
            Assert.AreNotEqual(raid.color, chip.color);
        }

        [Test]
        public void TheCardOfOp1_ReadsTheUndercity_WithThreeChips_AndNoStandInNote()   // GDD-D210: Liberation, ?, Uplink
        {
            Open(Fresh());
            Assert.AreEqual("UNDERCITY", map.Title.text); Assert.AreEqual(3, map.ChipCount);
            Assert.AreEqual("", map.Note.text, "op 1 plays as itself");
        }

        [Test]
        public void AnOpWhoseRaidsAreNotBuilt_SaysNotBuiltYet_AndItsStartIsDisabled()
        {
            Open(WithDone(1, 2)); map.Select(3);
            StringAssert.Contains("Not built yet (the Ministry Core district)", map.Note.text); StringAssert.Contains(OpFlow.NextOpsLine, map.Note.text);
            Assert.AreEqual(CityMapScreen.ComingSoonLabel, map.StartButton.GetComponentInChildren<Text>().text); Assert.IsFalse(map.StartEnabled);
            Assert.AreEqual(CityMapScreen.NodeState.Open, map.ShownState(3), "it is still open on the map");
            Assert.AreEqual("not built yet", g.Campaign.StartOp(3, 7)?.Substring(0, 13) ?? "started", "Campaign.StartOp refuses it too");
        }

        [Test]
        public void AComingSoonOp_ShowsLocked_InGunmetalWithALock_NotAPinkButton()
        {
            Open(WithDone(1, 2)); map.Select(3);   // op 3's district (the Ministry Core) is not built
            Assert.AreEqual(CityMapScreen.SoonGunmetal, map.StartButton.image.color, "release pass: no live pink on an op that cannot start");
            Assert.IsTrue(map.StartLockShown);
            map.Select(1);
            Assert.AreEqual(Hardlight.InkKit.Ink.Pink, map.StartButton.image.color, "a playable op keeps the pink button");
            Assert.IsFalse(map.StartLockShown);
        }

        [Test]
        public void OnceItsKindsAreBuilt_TheOpCanStart_AndAnOpInProgressCanAlwaysBeResumed()
        {
            BuildFoundry();
            var c = WithDone(1); Assert.IsNull(c.StartOp(2, 7)); Open(c);
            Assert.IsTrue(map.StartEnabled);
            Ops.SetBuilt(StepKind.Strike, false); map.Refresh();
            Assert.IsTrue(map.StartEnabled, "an op in progress can be resumed or left even if its kinds went unbuilt");
            StringAssert.StartsWith("RESUME", map.StartButton.GetComponentInChildren<Text>().text);
        }

        [Test]
        public void TheGarage_GreysTheRefitControls_MidOp_AndSaysWhy()
        {
            BuildFoundry();
            root = new GameObject("game"); g = root.AddComponent<HlGame>(); var c = WithDone(1); g.Campaign = c;
            c.Save.Bank = 9999;
            Assert.IsNull(c.StartOp(2, 7)); Assert.IsTrue(c.CanRefit(), "an op at its first step has not begun");
            c.Progress.Step = 1; Assert.IsFalse(c.CanRefit());
            var gs = GarageScreen.Create(g); gs.Refresh();
            Assert.IsFalse(gs.ActionButton.interactable); Assert.IsFalse(gs.RepairButton.interactable);
            Assert.AreEqual(Campaign.RefitRefused, gs.Message.text);
            Assert.IsTrue(gs.MsgWraps, "QA U4: the long refusal wraps inside its pill instead of running off the panel");
            Assert.GreaterOrEqual(gs.MsgPillH, gs.Message.rectTransform.sizeDelta.y, "the pill is as tall as the wrapped text");
        }

        // ---- the main button

        [Test]
        public void TheMainButton_SaysStart_Resume_Sweep_Or_Locked_AndIsDisabledWhenItCannotRun()
        {
            BuildFoundry(); Ops.SetDistrictBuilt(DistrictId.MinistryCore, true);
            Open(Fresh());
            Assert.AreEqual("START", CityMapScreen.StartLabel(g.Campaign.Progress, 1)); Assert.IsTrue(map.StartEnabled);
            Assert.AreEqual("LOCKED", CityMapScreen.StartLabel(g.Campaign.Progress, 4));
            var done = WithDone(1, 2); Assert.AreEqual("SWEEP", CityMapScreen.StartLabel(done.Progress, 1));
            Assert.IsNull(done.StartOp(2, 7)); Assert.AreEqual("RESUME · STEP 1", CityMapScreen.StartLabel(done.Progress, 2));
            Assert.AreEqual("OP 2 IN PROGRESS", CityMapScreen.StartLabel(done.Progress, 3));
        }

        [Test]
        public void WhileAnotherOpIsInProgress_TheOtherOpsStartIsDisabled_AndTheCardSaysWhy()
        {
            BuildFoundry(); Ops.SetDistrictBuilt(DistrictId.MinistryCore, true);
            var c = WithDone(1, 2); Assert.IsNull(c.StartOp(2, 7));
            Open(c); Assert.AreEqual(2, map.Selected, "the map opens on the op in progress");
            Assert.IsTrue(map.StartEnabled); Assert.IsTrue(map.LeaveButton.gameObject.activeSelf);
            map.Select(3);
            Assert.IsFalse(map.StartEnabled); StringAssert.Contains("Leave op 2 first", map.Note.text);
        }

        [Test]
        public void ADoneOp_ReadsAsASweep_WithThePayInTheNote()
        {
            Open(WithDone(1)); map.Select(1);
            Assert.AreEqual("SWEEP", map.StartButton.GetComponentInChildren<Text>().text);
            StringAssert.Contains("60%", map.Note.text); StringAssert.Contains("no crate", map.Note.text);
        }

        // ---- the layout

        static Rect InRef(RectTransform rt, Transform canvas)
        {
            Vector2 pos = Vector2.zero;
            for (Transform t = rt; t != canvas; t = t.parent) pos += ((RectTransform)t).anchoredPosition;
            return new Rect(pos - rt.sizeDelta * 0.5f, rt.sizeDelta);
        }

        // Every placed element of a canvas, in the 1920 x 1080 reference (every element is centre-anchored with a centred pivot, except the stretched map meshes).
        static List<(string, Rect)> Placed(Component screen)
        {
            var l = new List<(string, Rect)>();
            foreach (var rt in screen.GetComponentsInChildren<RectTransform>(true))
            {
                if (rt.transform == screen.transform || rt.anchorMin != rt.anchorMax) continue;
                Assert.AreEqual(new Vector2(0.5f, 0.5f), rt.anchorMin, rt.name + " is centre anchored"); Assert.AreEqual(new Vector2(0.5f, 0.5f), rt.pivot, rt.name);
                l.Add((rt.name, InRef(rt, screen.transform)));
            }
            return l;
        }

        [Test]
        public void TheCityMap_FitsTheScreen_At1920x1080_And1280x720()
        {
            Open(WithDone(1));
            {
                const bool tilt = false;
                foreach (var wh in new[] { new Vector2(1920, 1080), new Vector2(1280, 720) })
                {
                    float k = wh.y / 1080f;
                    foreach (var (name, r) in Placed(map))
                    {
                        if (name.StartsWith("Ring") || name.StartsWith("Shackle") || name == "Plate") continue;   // the plate is the screen; rings pulse over their beacon
                        Assert.GreaterOrEqual(r.xMin * k + wh.x / 2, -0.5f, $"{name} left at {wh}, tilt {tilt}"); Assert.LessOrEqual(r.xMax * k + wh.x / 2, wh.x + 0.5f, $"{name} right at {wh}, tilt {tilt}");
                        Assert.GreaterOrEqual(r.yMin * k + wh.y / 2, -0.5f, $"{name} bottom at {wh}, tilt {tilt}"); Assert.LessOrEqual(r.yMax * k + wh.y / 2, wh.y + 0.5f, $"{name} top at {wh}, tilt {tilt}");
                    }
                }
            }
        }

        [Test]
        public void TheMapAndTheCard_DoNotOverlap_AndTheNodesStayInsideTheMap()
        {
            Open(WithDone(1)); var all = Placed(map); Rect view = default, card = default;
            foreach (var (n, r) in all) { if (n == "Map") view = r; if (n == "Card") card = r; }
            Assert.IsFalse(view.Overlaps(card));
            for (int i = 1; i <= Ops.Count; i++) { Assert.IsFalse(InRef(map.CardRect(i), map.transform).Overlaps(view), "district card " + i + " sits under the map"); Assert.IsFalse(InRef(map.CardRect(i), map.transform).Overlaps(card), "and clear of the op card"); }
            {
                const bool tilt = false;
                for (int id = 1; id <= Ops.Count; id++)
                {
                    var r = InRef(map.NodeRect(id), map.transform);
                    Assert.GreaterOrEqual(r.xMin, view.xMin); Assert.LessOrEqual(r.xMax, view.xMax); Assert.GreaterOrEqual(r.yMin, view.yMin); Assert.LessOrEqual(r.yMax, view.yMax, $"op {id}, tilt {tilt}");
                }
            }
        }

        [Test]
        public void TheMapDrawsItsCity_WithinOneUiMesh()
        {
            Open(WithDone(1)); Assert.Greater(map.QuadCount, 1000, "a city edge to edge");
            Assert.Less(map.QuadCount * 4, 65000, "one uGUI mesh holds it");
        }

        // ---- the safehouse screen (same behaviour as the 6a placeholder)

        Campaign AtFoundrySafehouse()
        {
            BuildFoundry(); Stops.ChapelOnly();   // the Chapel's screen: every stop a Chapel
            var c = WithDone(1); Assert.IsNull(c.StartOp(2, 77));
            Assert.AreEqual(OpFlow.Drop.Raid, OpFlow.SoloDrop(c, 77, out var s));
            c.BeginRaid(OpFlow.RaidSeed(c.Progress.OpSeed, s.Step));
            var res = new RaidResult { Scrap = 30, MaxArmor = RulesProfile.Default.MechArmor, ArmorEnd = 50, OpId = s.OpId, OpStep = s.Step, Kind = s.Kind, Present = true };
            OpFlow.Extracted(c, s, res, true, out _);
            Assert.IsTrue(c.AtRestStop); return c;
        }

        [Test]
        public void TheSafehouse_ShowsItsStep_TheRoute_ThenWhatToDoNext()
        {
            root = new GameObject("game"); g = root.AddComponent<HlGame>(); g.Campaign = AtFoundrySafehouse();
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            Assert.AreEqual("CHAPEL", sh.Title.text, "GDD-D153: the Unknown stop shows its type on arrival"); StringAssert.Contains("STEP 2 OF 5", sh.Sub.text);
            Assert.AreEqual("Convoy > [?] > Sabotage > ? > Uplink raid", sh.RouteText.text);   // GDD-D153 (11): "?" on the route
            StringAssert.Contains("SABOTAGE", sh.Continue.GetComponentInChildren<Text>().text);
            Assert.IsTrue(sh.Repair.gameObject.activeSelf); StringAssert.StartsWith("Repair to full", sh.Repair.GetComponentInChildren<Text>().text);
        }

        [Test]
        public void TheChapelRepair_NeedsArmourToFix_AndCostsNothing()
        {
            var c = AtFoundrySafehouse(); root = new GameObject("game"); g = root.AddComponent<HlGame>(); g.Campaign = c;
            var sh = SafehouseScreen.Create(g); c.Save.Bank = 0; Assert.IsNull(c.SkipVow()); sh.Show(true);   // the vow offer (GDD-D144) is answered first: it holds Repair back
            Assert.IsTrue(sh.Repair.interactable, "no scrap needed: the Chapel repairs for free"); StringAssert.Contains("free", sh.Repair.GetComponentInChildren<Text>().text);
            c.Save.Bank = 500; sh.Refresh(); Assert.IsTrue(sh.Repair.interactable);
            Assert.IsNull(sh.DoRepair());
            Assert.AreEqual(c.MaxArmorNow(), c.Progress.CarriedArmor, "repaired to full"); Assert.IsFalse(sh.Repair.interactable);
            Assert.AreEqual("Armour is full", sh.Repair.GetComponentInChildren<Text>().text);
        }

        [Test]
        public void TheSafehouse_FitsTheScreen_At1920x1080_And1280x720()
        {
            root = new GameObject("game"); g = root.AddComponent<HlGame>(); g.Campaign = AtFoundrySafehouse();
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            foreach (var wh in new[] { new Vector2(1920, 1080), new Vector2(1280, 720) })
            {
                float k = wh.y / 1080f;
                foreach (var (name, r) in Placed(sh))
                {
                    if (name == "Dim") continue;
                    Assert.GreaterOrEqual(r.xMin * k + wh.x / 2, 0f, name + " at " + wh); Assert.LessOrEqual(r.xMax * k + wh.x / 2, wh.x, name + " at " + wh);
                    Assert.GreaterOrEqual(r.yMin * k + wh.y / 2, 0f, name); Assert.LessOrEqual(r.yMax * k + wh.y / 2, wh.y, name);
                }
            }
        }

        // ---- Dao's counter on the garage

        [Test]
        public void DaosCounter_IsLockedBeforeFirstLight_AndOpensTheMapAfter()
        {
            root = new GameObject("game"); g = root.AddComponent<HlGame>(); g.Campaign = Fresh();
            var gs = GarageScreen.Create(g); gs.Refresh();
            Assert.IsFalse(gs.Counter.interactable); Assert.IsFalse(gs.CounterShown, "no locked 'Opens after First Light' button (kr0 2026-11-21)");
            Assert.IsFalse(GarageScreen.CounterOpen(g.Campaign));
            g.Campaign.Progress.Take(1); gs.RefreshCounter();   // a second Refresh would Destroy the rows, which edit mode refuses
            Assert.IsTrue(gs.Counter.interactable); StringAssert.Contains("CITY MAP", gs.Counter.GetComponentInChildren<Text>().text);
            Assert.IsTrue(GarageScreen.CounterOpen(g.Campaign));
        }

        [Test]
        public void TheGarageStatusLine_SaysWhatIsNext_TheOpInProgress_OrTheNodesTaken()
        {
            BuildFoundry(); Ops.SetDistrictBuilt(DistrictId.MinistryCore, true);
            var c = Fresh(); Assert.AreEqual("NEXT: FIRST LIGHT", GarageScreen.StatusLine(c));
            c.Progress.Take(1); Assert.AreEqual("1 OF 4 NODES TAKEN", GarageScreen.StatusLine(c));
            c.Progress.Take(2); Assert.IsNull(c.StartOp(3, 7)); Assert.AreEqual("OP 3 MINISTRY CORE · STEP 1/6", GarageScreen.StatusLine(c));
        }

        [Test]
        public void TheGarageCounter_SitsClearOfTheOtherGarageControls()
        {
            root = new GameObject("game"); g = root.AddComponent<HlGame>(); g.Campaign = Fresh();
            var gs = GarageScreen.Create(g);
            var counter = InRef((RectTransform)gs.Counter.transform, gs.transform);
            Assert.Greater(counter.width, 0f);
            Assert.IsFalse(counter.Overlaps(InRef((RectTransform)gs.transform.Find("Garage/Bank"), gs.transform)), "counter vs the scrap chip");
            foreach (var t in new[] { GarageScreen.Tab.Parts, GarageScreen.Tab.Powers, GarageScreen.Tab.NextRaid })
                Assert.IsFalse(counter.Overlaps(InRef((RectTransform)gs.TabButton(t).transform, gs.transform)), "counter vs tab " + t);
            Assert.IsFalse(counter.Overlaps(InRef((RectTransform)gs.SaveCodeButton.transform, gs.transform)), "counter vs SAVE CODE");
            Assert.GreaterOrEqual(counter.xMin, -960f); Assert.LessOrEqual(counter.yMax, 540f);
        }
    }
}
