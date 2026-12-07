using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.CityMap;
using Hardlight.Runtime.Ui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // The city map (GDD-D230, the Ops Orbit map; plan "Ops Orbit city map (2026-11-30)", slice A), the safehouse screen and the garage's
    // status line. EditMode, no scene, one rule per test. The map's state rules are tier 1 (Core/Tests/CityMapStateTests); these check the
    // view: its words, its layout at three aspects, the dive and deploy on a fake clock, Esc. GDD-D172: four districts in story order.
    public sealed class HardlightCityMapViewTests
    {
        GameObject root; HlGame g; CityMapScreen map;

        static Campaign Fresh() => new Campaign(CampaignSave.NewCampaign(11));
        static Campaign WithDone(params int[] ids) { var c = Fresh(); foreach (int id in ids) c.Progress.Take(id); return c; }
        static string Words(Button b) => b.GetComponentInChildren<Text>().text;

        void Open(Campaign c)
        {
            root = new GameObject("game"); g = root.AddComponent<HlGame>(); g.Campaign = c;
            map = CityMapScreen.Create(g); map.Show(true);
        }

        void Dive() { Assert.IsNull(map.PressStart()); map.Tick(OrbitWorld.DiveTime + 0.05f); Assert.AreEqual(MapPhase.District, map.Phase); Assert.IsFalse(map.Busy); }

        // The shipped build has every kind's views (2026-11-19, op 2 playable); the tests of the gate close it by hand.
        [SetUp] public void CloseTheGate() { OpFlow.SetViewsBuilt(StepKind.Convoy, false); OpFlow.SetViewsBuilt(StepKind.Strike, false); }

        [TearDown] public void Drop() { Ops.ResetBuilt(); Stops.ResetBuilt(); OpFlow.ResetViewsBuilt(); if (root != null) Object.DestroyImmediate(root); root = null; }

        static void BuildFoundry()
        {
            Ops.SetBuilt(StepKind.Convoy, true); Ops.SetBuilt(StepKind.Strike, true);
            OpFlow.SetViewsBuilt(StepKind.Convoy, true); OpFlow.SetViewsBuilt(StepKind.Strike, true);
        }

        [Test] public void TheShippedDefault_HasEveryKindsViews_SoOp2IsPlayable()
        {
            OpFlow.ResetViewsBuilt();
            Assert.IsTrue(OpFlow.Playable(2)); Assert.IsNull(OpFlow.FirstViewless(2));
            Assert.AreEqual(DistrictId.FoundryBelt, OpFlow.DistrictPlayed(DistrictId.FoundryBelt));
        }

        // ---- the orbit card

        [Test] public void TheMap_OpensInOrbit_OnTheCurrentDistrict_WithDiveIn()
        {
            Open(Fresh());
            Assert.AreEqual(MapPhase.Orbit, map.Phase); Assert.AreEqual(Ops.FirstLight, map.Selected);
            Assert.AreEqual("DIVE IN", Words(map.StartButton)); Assert.IsTrue(map.StartEnabled); Assert.AreEqual(Hardlight.InkKit.Ink.Pink, map.StartButton.image.color);
            Assert.AreEqual("UNDERCITY", map.Title.text); StringAssert.StartsWith("NEXT", map.Head.text);
            StringAssert.Contains("STATE UPLINK", map.Sub.text); Assert.AreEqual("AT THE UPLINK", map.GuardLine.text); StringAssert.Contains("Juggernaut", map.BossCaption.text); StringAssert.Contains(CityMapScreen.GivesTitle(1), map.GivesHead.text);
        }

        [Test] public void TheOrbitCard_OfTheOpInProgress_SaysItsNumber_NotNext()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(Ops.FirstLight, 4321)); c.Progress.Step = 2; c.Progress.MarkPaid(1, 0);
            Open(c);
            Assert.AreEqual(Ops.FirstLight, map.Selected);
            StringAssert.StartsWith("OP 1 ·", map.Head.text, "QA 2026-12-07 Q6: NEXT beside IN PROGRESS · STEP 3 OF 3 read as two states");
            StringAssert.Contains("IN PROGRESS · STEP 3 OF 3", map.Sub.text);
            StringAssert.DoesNotContain("city map", map.GivesHead.text, "the pilot already has the garage and the map");
        }

        [Test] public void ReleaseGate_Op2IsComingSoon_WhileConvoyAndStrikeHaveNoViews()
        {
            Assert.IsTrue(Ops.Startable(2)); Assert.IsFalse(OpFlow.Playable(2));
            Open(WithDone(1)); Assert.AreEqual(2, map.Selected, "the map opens on the next district");
            Assert.AreEqual(CityMapScreen.ComingSoonLabel, Words(map.StartButton));
            Assert.IsFalse(map.StartEnabled); Assert.AreEqual(CityMapScreen.SoonGunmetal, map.StartButton.image.color); Assert.IsTrue(map.StartLockShown);
            StringAssert.Contains("Coming soon", map.Note.text);
            StringAssert.Contains("COMING SOON", map.MarkerLabel(2)); StringAssert.DoesNotContain("CURRENT", map.MarkerLabel(2));
            StringAssert.StartsWith("Coming soon", g.PickOp(2), "PickOp refuses it too"); Assert.IsFalse(g.Campaign.Progress.InOp);
            Assert.IsNotNull(map.PressStart(), "no dive"); Assert.AreEqual(MapPhase.Orbit, map.Phase);
        }

        [Test] public void ReleaseGate_AResumeIntoOp2_OpensTheMap_WithTheLockedNote_AndCanStillLeave()
        {
            var c = WithDone(1); Assert.IsNull(c.StartOp(2, 7));
            Assert.AreEqual(OpFlow.Drop.CityMap, OpFlow.SoloDrop(c, 77, out var s)); Assert.IsFalse(s.IsOp);
            Open(c); Assert.AreEqual(2, map.Selected);
            Assert.IsFalse(map.StartEnabled); StringAssert.Contains("Coming soon", map.Note.text);
            Assert.IsTrue(map.OrbitLeaveButton.gameObject.activeInHierarchy, "LEAVE OP is on the orbit card: the op cannot be dived into");
            map.OrbitLeaveButton.onClick.Invoke();
            Assert.IsFalse(c.Progress.InOp, "LEAVE OP still works from the map"); Assert.IsFalse(map.OrbitLeaveButton.gameObject.activeSelf);
        }

        [Test] public void Resuming_TheOrbitCardSaysInProgress_WithTheStep()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(Ops.FirstLight, 4321)); c.Progress.Step = 2; c.Progress.MarkPaid(1, 0);
            Open(c);
            StringAssert.Contains("IN PROGRESS · STEP 3 OF 3", map.Sub.text);
            Assert.IsTrue(map.OrbitLeaveButton.gameObject.activeInHierarchy);
        }

        [Test] public void AFreshOp_HasNoLeaveOnTheOrbitCard()
        {
            Open(Fresh()); Assert.IsFalse(map.OrbitLeaveButton.gameObject.activeSelf); StringAssert.DoesNotContain("IN PROGRESS", map.Sub.text);
        }

        [Test] public void TheMap_HasNoCityMapTitle_NoKrewSignal_AndNeverSaysNetsight()   // kr0 desk 7a0277a0
        {
            Open(Fresh());
            var words = new List<string>(); foreach (var t in map.GetComponentsInChildren<Text>(true)) words.Add(t.text);
            CollectionAssert.DoesNotContain(words, "CITY MAP"); CollectionAssert.DoesNotContain(words, "NETSIGHT");
            Assert.IsFalse(words.Exists(w => w.StartsWith("KREW SIGNAL")), "no signal count");
        }

        // ---- the map's keys stay off while something else holds them

        [Test] public void Enter_WithABusyTransmission_DoesNothingOnTheMap()
        {
            Open(Fresh()); g.Transmission.Say(KrewSpeaker.Dao, "yo");
            Assert.IsFalse(map.PressEnter()); Assert.IsFalse(map.PressDigit(1)); Assert.AreEqual(MapPhase.Orbit, map.Phase); Assert.IsFalse(map.Busy);
        }

        // kr0 report 85692b23 (2026-12-07): the transmission showed over the orbit card; the cards hide until it is gone
        [Test] public void ATransmission_HidesTheMapCards_UntilItIsGone()
        {
            Open(Fresh()); map.Tick(0.016f);
            Assert.IsTrue(map.OrbitCardRect.gameObject.activeInHierarchy, "the orbit card before");
            g.Transmission.Say(KrewSpeaker.Dao, "yo"); map.Tick(0.016f);
            Assert.IsTrue(map.Talking);
            Assert.IsFalse(map.OrbitCardRect.gameObject.activeInHierarchy, "the transmission shows alone");
            g.Transmission.Skip(); map.Tick(0.016f);
            Assert.IsTrue(map.OrbitCardRect.gameObject.activeInHierarchy, "the card is back");
        }

        [Test] public void Enter_WithTheCreditsUp_DoesNothingOnTheMap()
        {
            Open(WithDone(1)); CreditsScreen.Roll(g);
            Assert.IsFalse(map.PressEnter()); Assert.AreEqual(MapPhase.Orbit, map.Phase); Assert.IsFalse(map.Busy);
        }

        [Test] public void Enter_WithSettingsOpen_DoesNothingOnTheMap()
        {
            Open(Fresh());
            var st = SettingsScreen.Create(g); typeof(HlGame).GetField("settings", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(g, st);
            g.SettingsOpen = true; Assert.IsTrue(g.SettingsOpen);
            Assert.IsFalse(map.PressEnter()); Assert.IsFalse(map.PressDigit(0)); Assert.AreEqual(MapPhase.Orbit, map.Phase); Assert.IsFalse(map.Busy);
        }

        [Test] public void Enter_WithNothingElseUp_DivesIn()
        {
            Open(Fresh()); Assert.IsTrue(map.PressEnter()); Assert.AreEqual(MapPhase.District, map.Phase); Assert.IsTrue(map.Busy);
        }

        [Test] public void ALockedDistrict_ShowsItsCard_ButCannotDive()   // kr0 report 29ed79b3
        {
            Open(Fresh());
            Assert.IsTrue(map.Select(3), "a locked district can be picked to read its card"); Assert.AreEqual(3, map.Selected); Assert.AreEqual("", map.Msg.text);
            Assert.AreEqual(CityMapScreen.NodeState.Locked, map.ShownState(3));
            Assert.AreEqual("MINISTRY CORE", map.Title.text); StringAssert.StartsWith("LOCKED", map.Sub.text);
            Assert.AreEqual("LOCKED", Words(map.StartButton)); Assert.IsFalse(map.StartEnabled); Assert.IsFalse(map.StartButton.interactable); Assert.IsTrue(map.StartLockShown);
            StringAssert.Contains("Foundry Belt's Uplink", map.Note.text, "the card says what opens it");
            Assert.AreEqual("not available", map.PressStart()); Assert.AreEqual(MapPhase.Orbit, map.Phase, "no dive into a locked district");
            Assert.IsFalse(map.PressEnter() && map.Phase != MapPhase.Orbit, "Enter does not dive either");
            map.Refresh(); Assert.AreEqual(3, map.Selected, "a redraw keeps the locked pick");
        }

        [Test] public void NoTagLine_UnderTheViaducts_AnywhereOnTheMap()   // kr0 report 99907a29
        {
            Open(Fresh());
            for (int id = 0; id <= Ops.Count; id++)
            {
                map.Select(id);
                foreach (var t in new[] { map.Head, map.Sub, map.ObjectiveText, map.Note }) StringAssert.DoesNotContain("viaduct", t.text.ToLowerInvariant(), "district " + id);
            }
            map.Select(Ops.FirstLight); Dive();
            Assert.AreEqual("UNDERCITY", map.DistrictTitle.text); StringAssert.DoesNotContain("VIADUCT", map.DistrictTag.text);
            StringAssert.StartsWith("OP 1 · ", map.DistrictTag.text); StringAssert.Contains("STATE UPLINK", map.DistrictTag.text);
            Assert.IsNull(map.HeaderRect.GetComponent<Image>(), "the district's name is a caption over the viewer, not a card");
        }

        [Test] public void TheGarageNode_ReadsGoToGarage()
        {
            Open(Fresh());
            Assert.IsTrue(map.Select(CityMapScreen.Garage));
            Assert.AreEqual("GO TO GARAGE", Words(map.StartButton)); Assert.IsTrue(map.StartEnabled); Assert.AreEqual(CityMapScreen.GarageName, map.Title.text);
            Assert.IsFalse(map.GuardLine.gameObject.activeSelf, "no Uplink rows on the garage card");
        }

        [Test] public void AfterFirstLight_TheUndercityIsKrewHeld_AndTheFoundryBeltOpens()
        {
            Open(WithDone(1));
            Assert.AreEqual(CityMapScreen.NodeState.Done, map.ShownState(1)); Assert.AreEqual(CityMapScreen.NodeState.Open, map.ShownState(2));
            for (int id = 3; id <= Ops.Count; id++) Assert.AreEqual(CityMapScreen.NodeState.Locked, map.ShownState(id));
            StringAssert.Contains("KREW-HELD", map.MarkerLabel(1));
        }

        [Test] public void StateOf_FollowsTheDoneSubset_ForEveryUnlockStep()
        {
            foreach (var done in new[] { new int[0], new[] { 1 }, new[] { 1, 2 }, new[] { 1, 2, 3 }, new[] { 1, 2, 3, 4 } })
            {
                var p = WithDone(done).Progress;
                for (int id = 1; id <= Ops.Count; id++)
                {
                    var want = System.Array.IndexOf(done, id) >= 0 ? CityMapScreen.NodeState.Done : Ops.Unlockable(id, p.Done) ? CityMapScreen.NodeState.Open : CityMapScreen.NodeState.Locked;
                    Assert.AreEqual(want, CityMapScreen.StateOf(p, id), $"done {{{string.Join(",", done)}}} op {id}");
                }
            }
        }

        [Test] public void NoPlayerTextOnTheMap_SaysBossOrNightBazaarAsADistrict()
        {
            Open(WithDone(1));
            foreach (var t in map.GetComponentsInChildren<Text>(true)) StringAssert.DoesNotContain("BOSS", t.text.ToUpperInvariant(), t.name);
            for (int id = 1; id <= Ops.Count; id++) StringAssert.DoesNotContain("BAZAAR", map.MarkerLabel(id).ToUpperInvariant());
        }

        // ---- the district and its step cards

        [Test] public void DiveIn_TakesAboutTwoSeconds_ThenShowsTheRouteFromTheOp()
        {
            Open(Fresh());
            Assert.IsNull(map.PressStart());
            Assert.IsTrue(map.Busy); Assert.IsFalse(map.StepCardRect.gameObject.activeInHierarchy, "no card over a camera move");
            map.Tick(1.0f); Assert.IsTrue(map.Busy, "still diving at 1 s");
            map.Tick(OrbitWorld.DiveTime - 1.0f + 0.01f); Assert.IsFalse(map.Busy);
            Assert.LessOrEqual(OrbitWorld.DiveTime, 2.1f + 1e-4f, "fun criteria: the dive takes at most 2.1 s");
            Assert.IsTrue(map.StepCardRect.gameObject.activeInHierarchy);
            Assert.AreEqual("1 · FIRST LIGHT", map.NodeLabel(0)); Assert.AreEqual("2 · ?", map.NodeLabel(1)); Assert.AreEqual("3 · UPLINK", map.NodeLabel(2));
            Assert.IsFalse(map.NodeButton(3).gameObject.activeSelf, "op 1 has three steps");
            Assert.AreEqual("START", Words(map.DeployButton)); StringAssert.StartsWith("STEP 1 OF 3", map.StepHead.text);
        }

        [Test] public void ClickingANode_ShowsItsCard_AndDeployStillPlaysTheCurrentStep()
        {
            Open(Fresh()); Dive();
            map.NodeButton(2).onClick.Invoke();
            Assert.AreEqual(2, map.Map.Viewed); Assert.AreEqual("UPLINK RAID", map.StepName.text); StringAssert.StartsWith("STEP 3 OF 3", map.StepHead.text);
            StringAssert.Contains("a Juggernaut", map.StepWaits.text); StringAssert.DoesNotContain("wave", map.StepWaits.text.ToLowerInvariant(), "GDD-D228");
            StringAssert.DoesNotContain("WAVE", map.Holo.Caption);
            Assert.AreEqual("START", Words(map.DeployButton), "DEPLOY plays the op's current step, not the viewed one");
            map.NodeButton(1).onClick.Invoke(); Assert.AreEqual("UNKNOWN STOP", map.StepName.text); Assert.AreEqual(StepKind.Unknown, map.Holo.Kind);
        }

        [Test] public void Deploy_RushesAndFadesToBlack_ThenStartsTheStep_OnAFakeClock()
        {
            Open(Fresh()); Dive();
            int started = 0; map.StartStep = id => { started = id; return null; };
            Assert.IsNull(map.PressDeploy()); Assert.AreEqual(MapPhase.Deploying, map.Phase);
            map.Tick(OrbitWorld.RushTime - 0.05f); Assert.AreEqual(0, started, "still rushing"); Assert.AreEqual(0f, map.BlackAlpha);
            map.Tick(0.1f); map.Tick(CityMapScreen.BlackTime * 0.5f); Assert.AreEqual(0, started, "fading"); Assert.Greater(map.BlackAlpha, 0.3f);
            map.Tick(CityMapScreen.BlackTime); Assert.AreEqual(Ops.FirstLight, started, "then the splash (HlGame.PickOp)");
            Assert.LessOrEqual(OrbitWorld.RushTime + CityMapScreen.BlackTime, 1.8f + 1e-4f, "fun criteria: rush 1.2 s and black 0.6 s");
        }

        [Test] public void AFailedDeploy_ComesBackToTheDistrict_WithWhy()
        {
            Open(Fresh()); Dive();
            map.StartStep = id => "no";
            map.PressDeploy(); map.Tick(OrbitWorld.RushTime + 0.01f); map.Tick(CityMapScreen.BlackTime + 0.01f);
            Assert.AreEqual(MapPhase.District, map.Phase); Assert.AreEqual(0f, map.BlackAlpha); Assert.AreEqual("no", map.StepMsg.text);
        }

        [Test] public void AStopNext_ReadsRestStop_AndOpensItWithNoRush()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(Ops.FirstLight, 4321)); c.Progress.Step = 1; c.Progress.MarkPaid(1, 0);   // the Liberation won: the ? is next
            Open(c); Dive();
            Assert.AreEqual(CityMapState.StopLabel, Words(map.DeployButton)); Assert.AreEqual(1, map.Map.Viewed);
            int started = 0; map.StartStep = id => { started = id; return null; };
            Assert.IsNull(map.PressDeploy()); Assert.AreEqual(1, started, "at once"); Assert.IsFalse(map.Busy);
        }

        [Test] public void Esc_SnapsAMove_ThenBacksUpToOrbit_ThenLeavesForTheGarage()
        {
            Open(Fresh());
            map.PressStart(); Assert.IsTrue(map.Back(), "Esc finishes the dive"); Assert.IsFalse(map.Busy); Assert.AreEqual(MapPhase.District, map.Phase);
            Assert.IsTrue(map.Back(), "the district backs up to orbit"); Assert.AreEqual(MapPhase.Orbit, map.Phase);
            Assert.IsTrue(map.Back(), "and finishes that move"); Assert.IsFalse(map.Back(), "orbit: HlGame opens the garage");
        }

        [Test] public void Esc_DuringTheRush_GoesStraightToTheStep()
        {
            Open(Fresh()); Dive();
            int started = 0; map.StartStep = id => { started = id; return null; };
            map.PressDeploy(); map.Back();
            Assert.AreEqual(Ops.FirstLight, started, "the rush and the black both finish");
        }

        [Test] public void TheMap_IsAtMostThreeClicksToTheDrop()
        {
            Open(Fresh()); int started = 0; map.StartStep = id => { started = id; return null; };
            map.StartButton.onClick.Invoke(); map.Tick(OrbitWorld.DiveTime + 0.01f);
            map.DeployButton.onClick.Invoke(); map.Tick(OrbitWorld.RushTime + 0.01f); map.Tick(CityMapScreen.BlackTime + 0.01f);
            Assert.AreEqual(1, started, "DIVE IN, DEPLOY, then the splash's key");
        }

        [Test] public void TheOpWords_DeployStepSweepAndOpInProgress()
        {
            BuildFoundry(); Ops.SetDistrictBuilt(DistrictId.MinistryCore, true);
            var done = WithDone(1, 2);
            Assert.AreEqual("SWEEP", CityMapScreen.StartLabel(done.Progress, 1));
            Assert.IsNull(done.StartOp(2, 7)); Assert.AreEqual("DEPLOY · STEP 1", CityMapScreen.StartLabel(done.Progress, 2));
            Assert.AreEqual("OP 2 IN PROGRESS", CityMapScreen.StartLabel(done.Progress, 3));
            Assert.AreEqual("LOCKED", CityMapScreen.StartLabel(Fresh().Progress, 4));
        }

        [Test] public void WhileOp2Runs_Op3sDeploy_IsGunmetalAndDisabled_AndTheCardSaysWhy()
        {
            BuildFoundry(); Ops.SetDistrictBuilt(DistrictId.MinistryCore, true);
            var c = WithDone(1, 2); Assert.IsNull(c.StartOp(2, 7)); Open(c);
            Assert.AreEqual(2, map.Selected, "the map opens on the op in progress");
            Assert.IsTrue(map.Select(3)); Dive();
            Assert.AreEqual("OP 2 IN PROGRESS", Words(map.DeployButton)); Assert.IsFalse(map.DeployEnabled);
            Assert.AreEqual(CityMapScreen.SoonGunmetal, map.DeployButton.image.color); StringAssert.Contains("Leave op 2 first", map.StepNote.text);
        }

        [Test] public void ADoneOp_ReadsAsASweep_WithThePayInTheNote()
        {
            Open(WithDone(1)); map.Select(1); Dive();
            Assert.AreEqual("SWEEP", Words(map.DeployButton));
            StringAssert.Contains("60%", map.StepNote.text); StringAssert.Contains("no crate", map.StepNote.text);
        }

        // ---- the layout (fun criteria: nothing off screen, no card over a node, at 16:9, 16:10 and 21:9)

        static Rect InRef(RectTransform rt, Transform canvas)
        {
            Vector2 pos = Vector2.zero;
            for (Transform t = rt; t != canvas; t = t.parent) pos += ((RectTransform)t).anchoredPosition;
            return new Rect(pos - rt.sizeDelta * 0.5f, rt.sizeDelta);
        }
        static readonly Rect Reference = new Rect(-960, -540, 1920, 1080);
        static readonly float[] Aspects = { 16f / 9f, 16f / 10f, 21f / 9f };

        [Test] public void TheCards_FitThe1920x1080Reference()
        {
            Open(WithDone(1));
            foreach (var rt in new[] { map.OrbitCardRect, map.HeaderRect, map.StepCardRect, (RectTransform)map.DeployButton.transform, (RectTransform)map.StartButton.transform })
            {
                var r = InRef(rt, map.transform);
                Assert.IsTrue(Reference.Contains(r.min) && Reference.Contains(r.max), rt.name + " " + r);
            }
            var feed = InRef(map.GetComponentInChildren<DaoFeed>(true).Rect, map.transform);
            Assert.Less(feed.center.x, -600f); Assert.Greater(feed.center.y, 250f, "Dao's feed stays top left (GDD-D222 (2))");
            Assert.IsFalse(feed.Overlaps(InRef(map.HeaderRect, map.transform)), "clear of the district header");
        }

        [Test] public void TheKeyHint_IsEmpty_InOrbitAndInTheDistrict()   // kr0 desk 6bee529f
        {
            Open(Fresh()); Assert.AreEqual("", map.Hint.text);
            Dive(); Assert.AreEqual("", map.Hint.text);
        }

        [Test] public void EveryStepNode_IsOnScreen_AndClearOfTheCards_AtEveryAspect([Values(1, 2)] int op)
        {
            BuildFoundry(); var c = WithDone(1); Open(c); map.Select(op); Dive();
            var cards = new[] { InRef(map.HeaderRect, map.transform), InRef(map.StepCardRect, map.transform), InRef(map.GetComponentInChildren<DaoFeed>(true).Rect, map.transform) };
            foreach (float a in Aspects)
                for (int i = 0; i < map.World.NodeCount; i++)
                {
                    var p = map.NodeAt(i, a);
                    Assert.IsTrue(Reference.Contains(p), $"step {i + 1} at aspect {a:0.00}: {p}");
                    var tag = new Rect(p + new Vector2(-95, 34 - 20), new Vector2(190, 40));   // its label, as PlaceTags places it
                    foreach (var r in cards) { Assert.IsFalse(r.Contains(p), $"step {i + 1} under a card at {a:0.00}"); Assert.IsFalse(r.Overlaps(tag), $"step {i + 1}'s label under a card at {a:0.00}"); }
                }
        }

        [Test] public void EveryMarker_IsOnScreen_AboveTheOrbitCard_AtEveryAspect()
        {
            Open(WithDone(1));
            var card = InRef(map.OrbitCardRect, map.transform);
            foreach (float a in Aspects)
                for (int id = 0; id <= Ops.Count; id++)
                {
                    var p = map.MarkerAt(id, a);
                    Assert.IsTrue(Reference.Contains(p), $"marker {id} at {a:0.00}: {p}"); Assert.Greater(p.y - 29f, card.yMax, $"marker {id} clear of the orbit card");
                }
            for (int id = 2; id <= Ops.Count; id++) Assert.Greater(map.MarkerAt(id, 16f / 9f).x, map.MarkerAt(id - 1, 16f / 9f).x, "story order west to east");
        }

        // ---- the safehouse screen and the garage

        Campaign AtFoundrySafehouse()
        {
            BuildFoundry(); Stops.ChapelOnly();
            var c = WithDone(1); Assert.IsNull(c.StartOp(2, 77));
            Assert.AreEqual(OpFlow.Drop.Raid, OpFlow.SoloDrop(c, 77, out var s));
            c.BeginRaid(OpFlow.RaidSeed(c.Progress.OpSeed, s.Step));
            var res = new RaidResult { Scrap = 30, MaxArmor = RulesProfile.Default.MechArmor, ArmorEnd = 50, OpId = s.OpId, OpStep = s.Step, Kind = s.Kind, Present = true };
            OpFlow.Extracted(c, s, res, true, out _);
            Assert.IsTrue(c.AtRestStop); return c;
        }

        [Test] public void TheMapsDeploy_GoesThroughTheDropSplash_ForASoloRaid_NotInCoop()
        {
            Assert.IsTrue(HlGame.PickShowsSplash(false, true)); Assert.IsFalse(HlGame.PickShowsSplash(true, true)); Assert.IsFalse(HlGame.PickShowsSplash(false, false));
        }

        [Test] public void TheSafehouse_ShowsItsStep_TheRoute_ThenWhatToDoNext()
        {
            root = new GameObject("game"); g = root.AddComponent<HlGame>(); g.Campaign = AtFoundrySafehouse();
            var sh = SafehouseScreen.Create(g); sh.Show(true);
            Assert.AreEqual("CHAPEL", sh.Title.text); StringAssert.Contains("STEP 2 OF 5", sh.Sub.text);
            Assert.AreEqual("Convoy > [?] > Sabotage > ? > Uplink raid", sh.RouteText.text);
            StringAssert.Contains("SABOTAGE", sh.Continue.GetComponentInChildren<Text>(true).text);
        }

        [Test] public void TheGarage_GreysTheRefitControls_MidOp_AndSaysWhy()
        {
            BuildFoundry();
            root = new GameObject("game"); g = root.AddComponent<HlGame>(); var c = WithDone(1); g.Campaign = c;
            c.Save.Bank = 9999;
            Assert.IsNull(c.StartOp(2, 7)); Assert.IsTrue(c.CanRefit()); c.Progress.Step = 1; Assert.IsFalse(c.CanRefit());
            var gs = GarageScreen.Create(g); gs.Refresh();
            Assert.IsFalse(gs.ActionButton.interactable); Assert.AreEqual(Campaign.RefitRefused, gs.Message.text);
            // QA 2026-12-07 Q5: the reason sits in the hidden button block, never over the rarity tag and the stats
            Assert.IsFalse(gs.ActionButton.gameObject.activeSelf); Assert.AreEqual(GarageScreen.MsgLockedPos, gs.MsgPillAt);
            Assert.Less(gs.MsgPillAt.y + gs.MsgPillH / 2f, GarageScreen.LineTop - GarageScreen.LineH, "under the part's line");
            Assert.Greater(gs.MsgPillAt.y - gs.MsgPillH / 2f, -GarageScreen.ColH / 2f, "inside the shelf");
        }

        [Test] public void TheGarageStatusLine_SaysWhatIsNext_TheOpInProgress_OrTheNodesTaken()
        {
            BuildFoundry(); Ops.SetDistrictBuilt(DistrictId.MinistryCore, true);
            var c = Fresh(); Assert.AreEqual("NEXT: FIRST LIGHT", GarageScreen.StatusLine(c));
            c.Progress.Take(1); Assert.AreEqual("1 OF 4 NODES TAKEN", GarageScreen.StatusLine(c));
            c.Progress.Take(2); Assert.IsNull(c.StartOp(3, 7)); Assert.AreEqual("OP 3 MINISTRY CORE · STEP 1/6", GarageScreen.StatusLine(c));
        }

        // kr0 desk e47f87c8, 18adab84: no BACK TO GARAGE or ORBIT button; a district has OPEN CITY VIEW (pink), orbit has none (GO TO GARAGE is the card's)
        [Test]
        public void ThereIsNoBackToGarageButton_AndOpenCityViewShowsOnlyInADistrict()
        {
            Open(Fresh());
            var all = map.GetComponentsInChildren<Text>(true); foreach (var t in all) { Assert.AreNotEqual("BACK TO GARAGE", t.text); Assert.AreNotEqual("ORBIT", t.text); }
            Assert.IsFalse(map.CityViewButton.gameObject.activeSelf, "orbit: only GO TO GARAGE");
            Dive();
            Assert.IsTrue(map.CityViewButton.gameObject.activeSelf); Assert.AreEqual(CityMapScreen.CityViewLabel, Words(map.CityViewButton));
            Assert.AreEqual("OPEN CITY VIEW", Words(map.CityViewButton)); Assert.AreEqual(Hardlight.InkKit.Ink.Pink, map.CityViewButton.image.color);
            map.CityViewButton.onClick.Invoke(); map.World.Snap(); map.Tick(0.01f);
            Assert.AreEqual(MapPhase.Orbit, map.Phase); Assert.IsFalse(map.CityViewButton.gameObject.activeSelf);
        }

        [Test] public void TheDistrict_HasNoSaveCodeButton_AndTheBankSitsAboveDaosFeed()   // kr0 desk 4815dd1a, 7083e28b
        {
            Open(Fresh()); Dive();
            foreach (var t in map.GetComponentsInChildren<Text>(true)) StringAssert.DoesNotContain("SAVE CODE", t.text.ToUpperInvariant());
            var bank = InRef((RectTransform)map.BankChip.transform, map.transform); var feed = InRef(map.GetComponentInChildren<DaoFeed>(true).Rect, map.transform);
            Assert.Less(bank.center.x, -500f, "left"); Assert.LessOrEqual(bank.yMax, feed.yMin, "under the webcam (desk 17c0f764)"); Assert.Greater(bank.yMax, feed.yMin - 30f, "right under it, one stack"); Assert.IsTrue(Reference.Contains(bank.min) && Reference.Contains(bank.max));
        }

        // kr0 desk 17c0f764: every piece of the map screen has its own zone; no two rects overlap, in the orbit view and in the district view, at the 1920 x 1080 reference
        // (the canvas is never smaller than it: CanvasSizeAt, so the 16:10 and 21:9 canvases only add room at the sides and the top and bottom).
        static Rect Grown(Rect r, float m) => new Rect(r.xMin - m, r.yMin - m, r.width + 2 * m, r.height + 2 * m);
        static void NoOverlap(System.Collections.Generic.List<(string, Rect)> zones, string view)
        {
            for (int i = 0; i < zones.Count; i++)
            {
                Assert.IsTrue(Reference.Contains(zones[i].Item2.min) && Reference.Contains(zones[i].Item2.max), $"{view}: {zones[i].Item1} on screen {zones[i].Item2}");
                for (int j = i + 1; j < zones.Count; j++) Assert.IsFalse(zones[i].Item2.Overlaps(zones[j].Item2), $"{view}: {zones[i].Item1} {zones[i].Item2} overlaps {zones[j].Item1} {zones[j].Item2}");
            }
        }
        [Test] public void TheMapScreens_GiveEveryPieceItsOwnZone_InOrbitAndInTheDistrict()
        {
            Open(Fresh());
            var T = map.transform;
            Rect Card(RectTransform rt) => Grown(InRef(rt, T), 4f);   // the cards wear a 4 px ink edge
            var bank = InRef((RectTransform)map.BankChip.transform, T); var dao = InRef(map.GetComponentInChildren<DaoFeed>(true).Rect, T); var crack = InRef(map.CrackRect, T);
            var orbit = new System.Collections.Generic.List<(string, Rect)> { ("bank", bank), ("Dao", dao), ("crack plate", crack), ("orbit card", Card(map.OrbitCardRect)) };
            NoOverlap(orbit, "orbit");
            Assert.Greater(dao.yMin, bank.yMax - 1f, "the stack: webcam above, bank under it");
            Assert.Less(Mathf.Abs(Card(map.OrbitCardRect).center.x), 40f, "the orbit card sits bottom centre");
            Dive();
            var city = InRef((RectTransform)map.CityViewButton.transform, T);
            var district = new System.Collections.Generic.List<(string, Rect)> { ("bank", bank), ("Dao", dao), ("crack plate", crack), ("title bar", Card(map.HeaderRect)), ("step card", Card(map.StepCardRect)), ("OPEN CITY VIEW", city) };
            NoOverlap(district, "district");
            var head = Card(map.HeaderRect);
            Assert.Less(Mathf.Abs(head.center.x), 40f, "the title bar is centred"); Assert.Less(head.width, 800f, "and narrower than before");
            Assert.Less(city.center.x, 0f); Assert.Less(city.center.y, 0f, "OPEN CITY VIEW bottom left");
            Assert.Greater(Card(map.StepCardRect).center.x, 300f, "the step card on the right");
        }

        [Test] public void TheInsertion_IsLit_WhileTheOpenHasNotStarted()   // kr0 desk 4815dd1a
        {
            Open(Fresh()); Dive();
            Assert.IsTrue(map.InsertionLit); Assert.AreEqual(Hardlight.Runtime.Ui.CityMapScreen.Cream, map.InsertionTag.GetComponent<Image>().color);
        }

        [Test] public void LockedMarkers_WearALock_AndTheGarageDoesNot()   // kr0 desk 9f0eaa5d
        {
            Open(Fresh());
            Assert.IsFalse(map.MarkerLocked(0));
            Assert.IsTrue(map.MarkerLocked(4), "op 4 is locked on a fresh campaign");
        }

        [Test] public void TheOrbitCard_ShowsTheRouteAsIconsAndTheGuardsPortrait()   // kr0 desk 3b8a25c6
        {
            Open(Fresh());
            var rows = Ops.Get(map.Selected).Route; Assert.AreEqual(rows.Length, map.StripChips);
            Assert.AreEqual(rows[0], map.StripKind(0));
            Assert.IsNotNull(StepIcons.Of(StepKind.Liberation)); Assert.IsNotNull(StepIcons.Of(StepKind.FirstLight)); Assert.IsNotNull(StepIcons.Of(StepKind.Uplink)); Assert.IsNull(StepIcons.Of(StepKind.Unknown), "the ? prints its own mark");
            Assert.IsNotNull(map.BossPortrait.texture, "a canon portrait exists for the guard");
            map.Select(CityMapScreen.Garage); Assert.IsFalse(map.StripRoot.gameObject.activeSelf, "no route on the garage");
        }

        [Test] public void SelectingAMarker_TurnsTheViewTowardIt_WithoutABusyMove()   // kr0 desk 18adab84
        {
            Open(WithDone(1));
            map.Select(CityMapScreen.Garage); Assert.IsFalse(map.Busy); Assert.IsTrue(map.World.Gliding);
            var before = map.World.Cam.transform.position;
            for (int i = 0; i < 200; i++) map.Tick(1f / 60f);
            Assert.IsFalse(map.World.Gliding); Assert.AreNotEqual(before, map.World.Cam.transform.position);
            Assert.AreEqual(CityMapScreen.Garage, map.World.FocusId);
        }
    }
}
