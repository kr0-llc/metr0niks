using Hardlight.Netplay;
using Hardlight.Runtime;
using Hardlight.Runtime.CityMap;
using Hardlight.Runtime.Ui;
using NUnit.Framework;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // The shared city map in co-op (GDD-D232, TDD-D56; plan "Ops Orbit city map", slice D1): two map screens wired as the game wires them, the
    // host's applying intents and the guest's following the host's state; the partner's cursor drawn where it points. EditMode, no scene, no
    // net layer for the state (the wire is NetMapSyncTests); the cursor test runs over the loopback wire.
    public sealed class HardlightCoopCityMapTests
    {
        GameObject hostRoot, guestRoot; CityMapScreen host, guest;

        static Campaign Fresh() => new Campaign(CampaignSave.NewCampaign(11));

        void OpenBoth()
        {
            hostRoot = new GameObject("host"); var hg = hostRoot.AddComponent<HlGame>(); hg.Campaign = Fresh();
            guestRoot = new GameObject("guest"); var gg = guestRoot.AddComponent<HlGame>(); gg.Campaign = guestCampaign ?? Fresh();
            host = CityMapScreen.Create(hg); guest = CityMapScreen.Create(gg);
            host.Shared = true; guest.Shared = true;
            host.CoopSlot = 0; guest.CoopSlot = 1; host.CoopConnected = guest.CoopConnected = 0b11;
            host.CoopName = guest.CoopName = s => s == 0 ? "ANA" : "BO";
            guest.Remote = (k, a) => { if (host.ApplyRemote(1, k, a)) Relay(); };
            if (hostCampaign != null) hg.Campaign = hostCampaign;
            host.PrimeShared(); host.FillRoom(RoomOp, RoomPlay); host.Show(true);
            guest.Show(true); guest.TakeState(host.Map.Encode(), true);
        }
        void Relay() { host.FillRoom(RoomOp, RoomPlay); guest.TakeState(host.Map.Encode()); }
        Campaign hostCampaign, guestCampaign; int RoomOp, RoomPlay;   // the host's campaign and its OpFlow.RoomOp stamp, when a test sets them
        void Settle() { host.Tick(OrbitWorld.DiveTime + 0.1f); guest.Tick(OrbitWorld.DiveTime + 0.1f); }

        [TearDown] public void Drop() { if (hostRoot != null) Object.DestroyImmediate(hostRoot); if (guestRoot != null) Object.DestroyImmediate(guestRoot); hostRoot = guestRoot = null; hostCampaign = guestCampaign = null; RoomOp = RoomPlay = 0; }

        [Test] public void BothMachines_StartOnTheSameMap()
        {
            OpenBoth();
            Assert.AreEqual(host.Phase, guest.Phase); Assert.AreEqual(host.Selected, guest.Selected);
            Assert.IsTrue(guest.Following); Assert.IsFalse(host.Following);
        }

        [Test] public void AGuestsDive_DivesBothMachines()
        {
            OpenBoth();
            Assert.IsNull(guest.PressStart(), "the guest's DIVE IN goes to the host");
            Assert.AreEqual(MapPhase.District, host.Map.Phase); Assert.AreEqual(MapPhase.District, guest.Map.Phase);
            Assert.IsTrue(guest.World.Busy, "the guest's camera dives too");
            Settle(); Assert.IsFalse(guest.Busy);
        }

        [Test] public void AGuestsStepView_ShowsOnTheHost_AndTheHostsOnTheGuest()
        {
            OpenBoth(); guest.PressStart(); Settle();
            Assert.IsTrue(guest.ViewStep(2), $"guest view: phase {guest.Phase} viewed {guest.Map.Viewed} busy {guest.Busy} nodes {guest.World.NodeCount}"); Assert.AreEqual(2, host.Map.Viewed, "the guest's click moved the host's card");
            Assert.IsTrue(host.ViewStep(1), $"host view: phase {host.Phase} viewed {host.Map.Viewed} busy {host.Busy}"); Relay();
            Assert.AreEqual(1, guest.Map.Viewed, "and the host's moved the guest's: last action wins");
        }

        [Test] public void TheHostsOrbit_TakesTheGuestBackUp()
        {
            OpenBoth(); host.PressStart(); Relay(); Settle();
            Assert.AreEqual(MapPhase.District, guest.Phase);
            host.PressOrbit(); Relay(); Settle();
            Assert.AreEqual(MapPhase.Orbit, guest.Phase);
        }

        [Test] public void AGuest_NeverChangesItsOwnState()
        {
            OpenBoth(); var before = guest.Map.Seq;
            guest.Remote = (k, a) => { };   // the host never answers
            guest.PressStart(); guest.Select(0);
            Assert.AreEqual(MapPhase.Orbit, guest.Phase); Assert.AreEqual(before, guest.Map.Seq, "only the host's MapState moves a guest's map");
        }

        [Test] public void AGuestsDeploy_IsAVote_AndItCannotLeaveTheOp()
        {
            OpenBoth(); host.PressStart(); Settle();
            Assert.IsTrue(host.ApplyRemote(1, MapIntent.Deploy, host.Map.District), "a guest's DEPLOY is its vote"); Assert.IsFalse(host.ApplyRemote(1, MapIntent.Left, 0));
            Assert.AreEqual(MapPhase.District, host.Map.Phase, "a vote never moves the map by itself"); Assert.IsTrue(host.Map.IsReady(1));
        }

        [Test] public void ALateLook_LandsWhereTheRoomIs_WithNoDive()
        {
            OpenBoth(); host.PressStart(); Settle(); host.ViewStep(2);
            guest.Show(false); guest.Show(true); guest.TakeState(host.Map.Encode(), true);
            Assert.AreEqual(MapPhase.District, guest.Phase); Assert.AreEqual(2, guest.Map.Viewed); Assert.IsFalse(guest.Busy, "instant: no dive replays");
        }

        [Test] public void AShowingHost_KeepsTheRoomsState()
        {
            OpenBoth(); host.PressStart(); Settle();
            host.Show(false); host.Show(true);
            Assert.AreEqual(MapPhase.District, host.Phase, "the room's map is not reset by a visit to the garage");
        }

        static string Words(UnityEngine.UI.Button b) => b.GetComponentInChildren<UnityEngine.UI.Text>().text;

        [Test] public void InCoop_DeployIsAVote_NotADrop()
        {
            OpenBoth(); host.PressStart(); Relay(); Settle();
            Assert.IsNull(host.PressDeploy()); Assert.IsTrue(host.Map.IsReady(0)); Assert.AreEqual(MapPhase.District, host.Map.Phase, "one vote of two drops nobody");
            Relay(); Assert.AreEqual("DEPLOY · 1/2 READY", Words(guest.DeployButton));
            Assert.AreEqual("WAITING ON BO", Words(host.DeployButton));
            Assert.IsNull(host.PressDeploy()); Assert.IsFalse(host.Map.IsReady(0), "pressed again: the vote is taken back");
        }

        [Test] public void AGuestsVote_ReachesTheHostsMap()
        {
            OpenBoth(); host.PressStart(); Relay(); Settle();
            Assert.IsNull(guest.PressDeploy()); Assert.IsTrue(host.Map.IsReady(1));
            Assert.IsTrue(guest.Map.IsReady(1), "the host's answer came back");
            Assert.IsTrue(host.Map.AllReady(0b10)); Assert.IsFalse(host.Map.AllReady(0b11));
        }

        [Test] public void TheRoomsCountdown_RushesAndBlacksEveryMap_AndACancelBringsThemBack()
        {
            OpenBoth(); host.PressStart(); Relay(); Settle();
            host.PressDeploy(); guest.PressDeploy();
            Assert.AreEqual(RoomDeploy.Start, host.Map.RoomCall(0b11, false, host.RoomCanDeploy));
            host.CoopStart(); Relay();
            Assert.AreEqual(MapPhase.Deploying, guest.Map.Phase); Assert.IsTrue(guest.World.Busy, "the guest rushes too");
            Settle(); Assert.Greater(guest.BlackAlpha + 0.001f, 0f);
            guest.SetCountdown(2.2, "OP 1 · UNDERCITY · LIBERATION"); StringAssert.StartsWith("DROPPING IN 3", guest.DropText.text);
            host.CoopCancel(); Relay(); Settle();
            Assert.AreEqual(MapPhase.District, guest.Map.Phase); Assert.AreEqual(0f, guest.BlackAlpha, "the black lifts");
        }

        [Test] public void Esc_InTheCountdown_TakesTheVoteBack()
        {
            OpenBoth(); host.PressStart(); Relay(); Settle();
            host.PressDeploy(); guest.PressDeploy(); host.CoopStart(); Relay();
            Assert.IsTrue(guest.Back()); Assert.IsFalse(host.Map.IsReady(1), "the guest's Esc took its vote back on the host");
        }

        [Test] public void ThePilotStrip_NamesWhereEachPilotIs_AndWhoVoted()
        {
            var m = new CityMapState { Phase = MapPhase.District }; m.Vote(0, true); m.SetInGarage(1, true);
            var line = CityMapScreen.StripLine(m, 0b11, s => s == 0 ? "ANA" : "BO");
            StringAssert.Contains("P1 ANA", line); StringAssert.Contains("MAP · ", line); StringAssert.Contains("READY", line);
            StringAssert.Contains("P2 BO", line); StringAssert.Contains("IN THE GARAGE", line);
            Assert.AreEqual("", CityMapScreen.StripLine(m, 0, null));
        }

        [Test] public void DaosFeed_ShowsInCoop_WhenACampaignIsLoaded()
        {
            OpenBoth();
            Assert.IsTrue(CityMapScreen.DaoFeedShows(hostRoot.GetComponent<HlGame>()));
            Assert.IsFalse(CityMapScreen.DaoFeedShows(null));
        }

        // ---- fix pass: the room view (M2, S3), the stale vote (S1)

        static Campaign AtTheStop() { var c = Fresh(); Assert.IsNull(c.StartOp(Ops.FirstLight, 4321)); var op = c.CurrentOp;
            Assert.IsNull(c.CompleteRaid(new RaidResult { MaxArmor = 100f, ArmorEnd = 60f, Present = true, OpId = op.Id, OpStep = 0, Kind = op.Route[0] })); return c; }

        [Test] public void AGuest_SeesTheRoomsStep_NotItsOwn_AndWhetherItCounts()
        {
            hostCampaign = AtTheStop(); RoomOp = Ops.FirstLight; RoomPlay = 2;   // the host stands on op 1's ?; the room plays the Uplink
            OpenBoth(); host.PressStart(); Relay(); Settle();
            StringAssert.StartsWith("STEP 3 OF 3", guest.StepHead.text, "the guest's card is the room's step, not its own step 1");
            StringAssert.StartsWith(CityMapScreen.FreeLine, guest.StepNote.text, "a fresh guest plays the Uplink as a free raid");
            StringAssert.StartsWith(CityMapScreen.CountsLine, host.StepNote.text, "the host's op moves");
            StringAssert.Contains("skipped in co-op", host.StepNote.text);
            Assert.IsTrue(guest.ViewStep(1)); StringAssert.Contains(CityMapScreen.SkippedWord, guest.StepHead.text, "S3: the ? says it is skipped");
            Assert.IsFalse(guest.LeaveButton.gameObject.activeSelf, "no LEAVE OP on a guest's shared map");
        }

        // ---- kr0's report (build 2026-12-01.487332a95): "i died but my partner finished liberation op1 mission1. the district map didn't update".
        // Both pilots in op 1 at step 1 (Liberation); the team extracts with one of them down. Each machine's own result moves its op to the ?
        // (OpFlow.Extracted); every map then shows Liberation done: the room's map (the ? skipped, the Uplink next) and the solo map (the ? next).

        static Campaign InOp1() { var c = Fresh(); Assert.IsNull(c.StartOp(Ops.FirstLight, 4321)); return c; }
        static void Extract(Campaign c, OpStamp s, bool alive)
        {
            var res = new RaidResult { MaxArmor = 100f, ArmorEnd = alive ? 70f : 0f, Taken = 40f, Present = true, OpId = s.OpId, OpStep = s.Step, Kind = s.Kind, Coop = true };
            Assert.AreEqual(OpAfter.RestStop, OpFlow.Extracted(c, s, res, alive, out _), "the team's extract takes every pilot to the ?");
            Assert.AreEqual(1, c.Progress.Step); Assert.IsTrue(c.AtRestStop);
        }
        void ReportThenRoomMap(bool hostAlive, bool guestAlive)
        {
            var h = InOp1(); var g = InOp1(); var s = OpFlow.RoomOp(h);
            Assert.AreEqual(0, s.Step); Assert.AreEqual(StepKind.Liberation, s.Kind);
            Extract(h, s, hostAlive); Extract(g, s, guestAlive);
            hostCampaign = h; guestCampaign = g; var rs = OpFlow.RoomOp(h); RoomOp = rs.OpId; RoomPlay = rs.Step;
            Assert.AreEqual(2, RoomPlay, "the room plays the Uplink after the ?");
            OpenBoth(); host.PressStart(); Relay(); Settle();
            foreach (var m in new[] { host, guest })
            {
                var rows = m.Map.Rows(Ops.FirstLight);
                Assert.AreEqual(StepMark.Done, rows[0].Mark, "Liberation is done on the room's map"); Assert.AreEqual(StepMark.Current, rows[2].Mark);
                Assert.IsTrue(m.Map.Skipped(Ops.FirstLight, 1));
                StringAssert.StartsWith(CityMapScreen.CountsLine, m.StepNote.text, "the Uplink counts for both pilots");
            }
        }

        [Test] public void GuestDown_HostExtracts_EveryRoomMapShowsLiberationDone() => ReportThenRoomMap(true, false);
        [Test] public void HostDown_GuestExtracts_EveryRoomMapShowsLiberationDone() => ReportThenRoomMap(false, true);

        static void SoloMapShowsTheStopNext(Campaign c)
        {
            var root = new GameObject("solo"); var g = root.AddComponent<HlGame>(); g.Campaign = c;
            try
            {
                var map = CityMapScreen.Create(g); map.Show(true);
                Assert.AreEqual(Ops.FirstLight, map.Map.District, "the map opens on the op in progress");
                Assert.AreEqual(DistrictState.Open, map.Map.State(Ops.FirstLight), "op 1 is not locked");
                var rows = map.Map.Rows(Ops.FirstLight);
                Assert.AreEqual(StepMark.Done, rows[0].Mark, "Liberation is done"); Assert.AreEqual(StepMark.Current, rows[1].Mark, "the ? is next");
                Assert.AreEqual(CityMapState.StopLabel, map.Map.DeployLabel(Ops.FirstLight)); Assert.IsTrue(map.DeployEnabled, "REST STOP can be pressed");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test] public void ADownedPilot_AfterTheRoom_SeesLiberationDone_OnItsSoloMap()
        {
            var h = InOp1(); var s = OpFlow.RoomOp(h); Extract(h, s, false);
            SoloMapShowsTheStopNext(h);
        }

        [Test] public void APilotWhoWentToCoopFromTheOpening_SeesItsOpOnTheSoloMap()
        {
            var c = InOp1(); c.Save.Opening = Metr0niks.Core.Opening.Intro;   // NEW CAMPAIGN, Dz33's contact, then the room: the garage beats never ran (InCoop lifts the map's lock)
            Extract(c, OpFlow.RoomOp(c), false);
            SoloMapShowsTheStopNext(c);
        }

        [Test] public void TheMapsOpeningLock_LiftsOnceThePilotHasAnOp()
        {
            var c = Fresh(); c.Save.Opening = 0;
            Assert.IsTrue(HlGame.MapOpening(c, false), "a new campaign's solo map is locked until the garage beats");
            Assert.IsFalse(HlGame.MapOpening(c, true), "a room never locks it");
            Assert.IsNull(c.StartOp(Ops.FirstLight, 7)); Assert.IsFalse(HlGame.MapOpening(c, false), "an op in progress (joined in a room) shows");
            c.Progress.Clear(); c.Progress.Take(Ops.FirstLight); Assert.IsFalse(HlGame.MapOpening(c, false), "a taken op shows");
        }

        [Test] public void ADistrictTheHostCannotDeploy_ShowsTheHostsReason_OnTheGuest()
        {
            var c = Fresh(); c.Progress.Take(Ops.FirstLight); Assert.IsNull(c.StartOp(2, 99));
            hostCampaign = c; RoomOp = 2; RoomPlay = 0;
            OpenBoth(); Assert.IsTrue(host.Select(Ops.FirstLight)); Relay();
            host.PressStart(); Relay(); Settle();
            Assert.AreEqual("OP 2 IN PROGRESS", Words(guest.DeployButton)); Assert.IsFalse(guest.DeployButton.interactable);
        }

        [Test] public void AStaleVote_ForADistrictNoLongerOnScreen_IsDropped()
        {
            OpenBoth(); host.PressStart(); Relay(); Settle();
            Assert.IsFalse(host.ApplyRemote(1, MapIntent.Deploy, 2), "voted on another district");
            Assert.IsTrue(host.ApplyRemote(1, MapIntent.Deploy, host.Map.District));
        }

        [Test] public void TheCountdownWord_NeverHoldsOne()
        {
            Assert.AreEqual("DROPPING IN 3", CityMapScreen.CountdownWord(2.2, false));
            Assert.AreEqual("DROPPING IN 1", CityMapScreen.CountdownWord(0.6, false));
            Assert.AreEqual("DEPLOYING", CityMapScreen.CountdownWord(0.1, false));
            Assert.AreEqual("DEPLOYING", CityMapScreen.CountdownWord(-1, true), "the raid builds");
        }

        [Test] public void TheCoopSplash_IsLocked()
        {
            var root = new GameObject("g"); var g = root.AddComponent<HlGame>(); g.Campaign = Fresh();
            try
            {
                var sp = DropSplash.Create(g);
                sp.ShowCoop(new OpStamp { OpId = 1, Step = 2, Kind = StepKind.Uplink, Alert = 1 }, 5, BossKind.Juggernaut);
                Assert.IsTrue(sp.CoopLocked); sp.SetCoopLabel("DROPPING IN 2"); Assert.AreEqual("DROPPING IN 2", sp.DropLabel.text);
                sp.HideCoop(); Assert.IsFalse(sp.CoopLocked); Assert.IsFalse(sp.gameObject.activeSelf);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test] public void APointer_OnACard_IsSentInReferenceSpace_AndDrawnThereOnThePartner()
        {
            OpenBoth();
            var c = new MapCursor { Space = MapCursor.Card, X = 400, Y = -120 };
            Assert.IsTrue(host.CursorPoint(c, out var at)); Assert.AreEqual(new Vector2(400, -120), at);
        }

        [Test] public void APlanetPointer_ShowsInOrbitOnly()
        {
            OpenBoth();
            var front = OrbitWorld.MarkerDir(1) * OrbitWorld.R;   // a point on the planet's near side (the markers face the camera)
            var c = new MapCursor { Space = MapCursor.Planet, X = MapCursor.Dm(front.x), Y = MapCursor.Dm(front.y), Z = MapCursor.Dm(front.z) };
            Assert.IsTrue(guest.CursorPoint(c, out _), "in orbit");
            host.PressStart(); Relay(); Settle();
            Assert.IsFalse(guest.CursorPoint(c, out _), "not over the district");
            Assert.IsFalse(guest.CursorPoint(new MapCursor { Space = MapCursor.Off }, out _));
        }

        [Test] public void ThePartnersHand_IsDrawnWithItsName()
        {
            OpenBoth();
            double t = 10; var net = new LoopbackNet(() => t); var ht = net.Host();
            var nh = new NetHost(ht, () => t); nh.SetLocal("Ana", 1, 5, Loadout.Starter());
            var nc = new NetClient(net.Client(ht), () => t, "tok", "Bo", new NetConfig()); nc.SetLocal("Bo", 1, 5, Loadout.Starter());
            for (int i = 0; i < 30; i++) { t += 1.0 / 60; nh.Pump(); nc.Pump(); }
            nc.SendCursor(new MapCursor { Space = MapCursor.Card, X = 250, Y = 80 });
            for (int i = 0; i < 6; i++) { t += 1.0 / 60; nh.Pump(); nc.Pump(); }
            var hands = CoopCursors.Attach(host, (RectTransform)host.transform.GetChild(0), () => nh);
            hands.Tick(0f);
            Assert.IsTrue(hands.Shown(1)); Assert.IsFalse(hands.Shown(0), "never this pilot's own");
            Assert.AreEqual(new Vector2(250, 80), hands.HandAt(1)); StringAssert.Contains("Bo", hands.NameOf(1));
        }
    }
}
