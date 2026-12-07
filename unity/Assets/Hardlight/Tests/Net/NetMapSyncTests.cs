using System.Collections.Generic;
using Hardlight.Netplay;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The co-op city map on the wire (GDD-D232, TDD-D56, protocol 120; plan "Ops Orbit city map", slice D): the host's map state reaches every
    // guest (on change, each second, right after a Welcome), a guest's intent reaches the host with its slot, and cursors go both ways at most
    // 10 a second per pilot, last value wins. Loopback wire, fake clock.
    public class NetMapSyncTests
    {
        sealed class Room
        {
            public double T = 100; public readonly LoopbackNet Net; public readonly NetHost Host; readonly LoopbackTransport ht;
            public readonly List<NetClient> Cl = new List<NetClient>();
            public Room(int maxPilots = 2)
            {
                Net = new LoopbackNet(() => T); ht = Net.Host();
                Host = new NetHost(ht, () => T, new NetConfig { MaxPilots = maxPilots }); Host.SetLocal("Host", 1, 5, Loadout.Starter());
            }
            public NetClient Add(string token)
            {
                var c = new NetClient(Net.Client(ht), () => T, token, "Guest " + token, new NetConfig()); c.SetLocal("Guest " + token, 1, 5, Loadout.Starter());
                Cl.Add(c); return c;
            }
            public void Run(double s) { for (double end = T + s; T < end; ) { T += 1.0 / 60; Host.Pump(); foreach (var c in Cl) c.Pump(); } }
        }

        static byte[] State(MapPhase ph, int district, int viewed, ushort seq) => new CityMapState { Phase = ph, District = district, Viewed = viewed, Seq = seq }.Encode();

        [Test]
        public void TheProtocol_IsBumpedForTheMapMessages()
        {
            Assert.AreEqual(141, HlBuild.Protocol, "MapState (with the room view), MapIntent and Cursor are a message change (TDD-D56)");
            Assert.AreEqual(16, (int)MsgKind.MapState); Assert.AreEqual(17, (int)MsgKind.MapIntent); Assert.AreEqual(18, (int)MsgKind.Cursor);   // appended after Pause (15)
        }

        [Test]
        public void ALateJoiner_GetsTheMapState_RightAfterItsWelcome()
        {
            var room = new Room(); room.Host.SetMapState(State(MapPhase.District, 1, 2, 9));
            var c = room.Add("late"); room.Run(0.3);
            Assert.IsTrue(c.Welcomed);
            Assert.IsTrue(c.TakeMapState(out var b), "the state came with the Welcome, before the next 1 s resend");
            var m = new CityMapState(); Assert.IsNull(m.Decode(b));
            Assert.AreEqual(MapPhase.District, m.Phase); Assert.AreEqual(1, m.District); Assert.AreEqual(2, m.Viewed);
            Assert.IsFalse(c.TakeMapState(out _), "taken once");
        }

        [Test]
        public void AChange_ReachesTheGuest_AndAnOlderStateIsDropped()
        {
            var room = new Room(); var c = room.Add("a"); room.Run(0.5);
            room.Host.SetMapState(State(MapPhase.Orbit, 2, 0, 5)); room.Run(0.1);
            Assert.IsTrue(c.TakeMapState(out var b)); Assert.AreEqual(5, MapSync.SeqOf(b));
            room.Host.SetMapState(State(MapPhase.Orbit, 3, 0, 4)); room.Run(0.1);   // an older seq (a reordered or stale state)
            Assert.IsFalse(c.TakeMapState(out _), "seq 4 after 5 is old news");
            Assert.AreEqual(5, MapSync.SeqOf(c.MapBytes));
        }

        [Test]
        public void TheSameState_IsNotResentEveryFrame_ButEverySecond()
        {
            var room = new Room(); var c = room.Add("a"); room.Run(0.5);
            room.Host.SetMapState(State(MapPhase.Orbit, 1, 0, 1)); room.Run(0.1); Assert.IsTrue(c.TakeMapState(out _));
            room.Host.SetMapState(State(MapPhase.Orbit, 1, 0, 1)); room.Run(0.1);
            Assert.IsFalse(c.TakeMapState(out _), "the same bytes and the same seq: nothing new");
            Assert.IsNotNull(room.Host.MapBytes);
        }

        [Test]
        public void AGuestsIntent_ReachesTheHost_WithItsSlot()
        {
            var room = new Room(); var c = room.Add("a"); room.Run(0.5);
            c.SendMapIntent((byte)MapIntent.View, 2); c.SendMapIntent((byte)MapIntent.Orbit, 0); room.Run(0.1);
            Assert.IsTrue(room.Host.TakeMapIntent(out int slot, out byte k, out byte arg));
            Assert.AreEqual(1, slot); Assert.AreEqual((byte)MapIntent.View, k); Assert.AreEqual(2, arg);
            Assert.IsTrue(room.Host.TakeMapIntent(out _, out k, out _)); Assert.AreEqual((byte)MapIntent.Orbit, k, "in arrival order: the last one wins when applied");
            Assert.IsFalse(room.Host.TakeMapIntent(out _, out _, out _));
        }

        [Test]
        public void Cursors_GoBothWays_WithTheSenderSlot()
        {
            var room = new Room(); var c = room.Add("a"); room.Run(0.5);
            c.SendCursor(new MapCursor { Slot = 3, Space = MapCursor.Planet, X = 120, Y = -40, Z = 7 });   // a lying slot byte: the host uses the connection's
            room.Host.SendCursor(new MapCursor { Space = MapCursor.Card, X = -300, Y = 200 });
            room.Run(0.1);
            Assert.IsTrue(room.Host.CursorLive(1)); Assert.AreEqual(120, room.Host.Cursors[1].X); Assert.AreEqual(MapCursor.Planet, room.Host.Cursors[1].Space);
            Assert.IsFalse(room.Host.CursorLive(3));
            Assert.IsTrue(c.CursorLive(0)); Assert.AreEqual(-300, c.Cursors[0].X); Assert.AreEqual(MapCursor.Card, c.Cursors[0].Space);
            Assert.IsFalse(c.CursorLive(1), "a pilot never draws its own");
        }

        [Test]
        public void ACursorOffTheMap_OrSilent_IsNotLive()
        {
            var room = new Room(); var c = room.Add("a"); room.Run(0.5);
            c.SendCursor(new MapCursor { Space = MapCursor.Ground, X = 1 }); room.Run(0.1); Assert.IsTrue(room.Host.CursorLive(1));
            c.SendCursor(new MapCursor { Space = MapCursor.Off }); room.Run(0.1); Assert.IsFalse(room.Host.CursorLive(1), "the pilot left the map");
            c.SendCursor(new MapCursor { Space = MapCursor.Ground, X = 2 }); room.Run(MapSync.CursorStale + 0.2);
            Assert.IsFalse(room.Host.CursorLive(1), "no news for 5 s: hidden");
        }

        [Test]
        public void TheHost_RelaysAGuestsCursor_AtMostTenASecond_LastValueWins()
        {
            var room = new Room(4); var a = room.Add("a"); var b = room.Add("b"); room.Run(0.5);
            Assert.AreEqual(1, a.LocalSlot); Assert.AreEqual(2, b.LocalSlot);   // two guests: slot 1 moves, slot 2 watches through the host
            var mover = a; var watcher = b;
            int seen = 0; short lastX = -1;
            for (int f = 0; f < 60; f++)                                   // one second, a new place every frame (60 a second, ungated on purpose)
            {
                mover.SendCursor(new MapCursor { Space = MapCursor.Card, X = (short)(f * 10) }); room.Run(1.0 / 60);
                if (watcher.CursorLive(1) && watcher.Cursors[1].X != lastX) { seen++; lastX = watcher.Cursors[1].X; }
            }
            room.Run(0.3);
            Assert.LessOrEqual(seen, 11, "the host relays at most 10 a second per slot");
            Assert.Greater(seen, 5);
            Assert.AreEqual(590, watcher.Cursors[1].X, "the last place arrives");
        }

        // ---- the gate (engine-free)

        [Test]
        public void TheGate_SendsAtMostTenASecond_AndTheLastPlaceAfterTheCap()
        {
            var g = new CursorGate(); int sent = 0; MapCursor last = default;
            for (int f = 0; f <= 60; f++)
            {
                g.Offer(new MapCursor { Space = MapCursor.Card, X = (short)(f * 5) });
                if (g.Take(f / 60.0, out var c)) { sent++; last = c; }
            }
            Assert.LessOrEqual(sent, 11); Assert.GreaterOrEqual(sent, 9);
            if (g.Take(2.0, out var tail)) last = tail;   // the held-back place goes out on the next free slot
            Assert.AreEqual(300, last.X, "the last place always arrives");
        }

        [Test]
        public void TheGate_SkipsAMoveUnderFourPixels_ButNotASpaceChange()
        {
            var g = new CursorGate();
            g.Offer(new MapCursor { Space = MapCursor.Card, X = 100 }); Assert.IsTrue(g.Take(0, out _));
            g.Offer(new MapCursor { Space = MapCursor.Card, X = 103 }); Assert.IsFalse(g.Take(1, out _), "3 px is not a move");
            g.Offer(new MapCursor { Space = MapCursor.Card, X = 104 }); Assert.IsTrue(g.Take(2, out _), "4 px is");
            g.Offer(new MapCursor { Space = MapCursor.Off }); Assert.IsTrue(g.Take(3, out _), "leaving the map always goes out");
            g.Offer(new MapCursor { Space = MapCursor.Off }); Assert.IsFalse(g.Take(4, out _), "and only once");
        }

        [Test]
        public void TheGate_SaysAStillPointerAgain_SoItNeverGoesStale()
        {
            var g = new CursorGate(); var c = new MapCursor { Space = MapCursor.Card, X = 10 };
            g.Offer(c); Assert.IsTrue(g.Take(0, out _));
            g.Offer(c); Assert.IsFalse(g.Take(1.0, out _));
            g.Offer(c); Assert.IsTrue(g.Take(MapSync.KeepAlive + 0.01, out _), "said again after the keep-alive");
            Assert.Less(MapSync.KeepAlive, MapSync.CursorStale);
        }

        [Test]
        public void TheMapsVotes_DriveTheRoomsCountdown_AndAnUnreadyStopsIt()
        {
            var room = new Room(); var c = room.Add("a"); room.Run(0.5);
            room.Host.SetPilotReady(0, true); Assert.IsFalse(room.Host.CanStart, "one vote of two");
            room.Host.SetPilotReady(1, true); Assert.IsTrue(room.Host.RequestStart(), "both voted: the countdown");
            room.Run(0.2); Assert.Greater(c.CountdownShown, 0, "the guest sees it");
            room.Host.SetPilotReady(1, false); room.Run(0.2);
            Assert.Less(room.Host.CountdownLeft, 0, "an un-ready stops it");
            Assert.AreEqual(0b11, room.Host.ConnectedMask());
        }

        // ---- the vote on the host (MapVoteHost; fix pass M3, S4, S5)

        sealed class Vote
        {
            public readonly CityMapState Map = new CityMapState { Phase = MapPhase.District, District = 1 };
            public readonly MapVoteHost V = new MapVoteHost(); public int Starts, Cancels;
            public void Tick(NetHost h)
            {
                var call = V.Tick(h, Map, true, true, () => null);
                if (call == RoomDeploy.Start) { Starts++; Map.CoopDeploy(); } else if (call == RoomDeploy.Cancel) { Cancels++; Map.Apply(MapIntent.Cancel); }
            }
        }
        static void Run(Room room, Vote v, double s) { for (double end = room.T + s; room.T < end; ) { room.Run(1.0 / 60); v.Tick(room.Host); } }

        Room VotedRoom(out NetClient c, out Vote v)
        {
            var room = new Room(); c = room.Add("a"); room.Host.MapVotes = true; room.Run(0.5);
            c.SendCursor(new MapCursor { Space = MapCursor.Card }); room.Run(0.1);   // the guest is on the map
            v = new Vote(); Run(room, v, 0.1);
            v.Map.Vote(0, true); v.Map.Vote(1, true); Run(room, v, 0.2);
            return room;
        }

        [Test]
        public void EveryVote_StartsTheCountdown()
        {
            var room = VotedRoom(out _, out var v);
            Assert.AreEqual(1, v.Starts); Assert.GreaterOrEqual(room.Host.CountdownLeft, 0); Assert.AreEqual(MapPhase.Deploying, v.Map.Phase);
        }

        [Test]
        public void TheGuestsCountdown_RunsOnBetweenLobbyMessages()
        {
            var room = VotedRoom(out var c, out var v); Run(room, v, 0.1);
            double a = c.CountdownNow; Run(room, v, 0.5);
            Assert.Less(c.CountdownNow, a - 0.3, "it runs on by the guest's clock (Lobby messages come once a second), so it never holds on 1");
        }

        [Test]
        public void AGuestWhoLeavesInTheCountdown_NeverSendsTheHostInAlone()
        {
            var room = VotedRoom(out var c, out var v);
            c.Leave(); Run(room, v, 4.0);
            Assert.AreEqual(1, v.Starts, "no second start on the host's old vote"); Assert.AreEqual(1, v.Cancels);
            Assert.Less(room.Host.CountdownLeft, 0); Assert.AreEqual(NetPhase.Lobby, room.Host.Phase, "no solo drop");
            Assert.AreEqual(0, v.Map.Ready);
        }

        [Test]
        public void AGuestsPilotSet_InTheCountdown_DoesNotStopIt()
        {
            var room = VotedRoom(out var c, out var v);
            c.SetReady(false); c.SetLocal("Guest a", 1, 5, Loadout.Starter()); Run(room, v, 0.3);
            Assert.GreaterOrEqual(room.Host.CountdownLeft, 0, "the map's votes are the only ready (S4)");
            Run(room, v, 3.0); Assert.AreEqual(NetPhase.Raid, room.Host.Phase);
        }

        [Test]
        public void AJoin_InTheCountdown_WaitsForIt_AndDoesNotStopIt()
        {
            var room = VotedRoom(out _, out var v);
            var late = room.Add("late"); Run(room, v, 0.5);
            Assert.GreaterOrEqual(room.Host.CountdownLeft, 0, "GDD-D232 (6): the countdown runs on");
            Assert.AreEqual(1, room.Host.HeldHellos); Assert.IsFalse(late.Welcomed);
            Run(room, v, 3.0);
            Assert.AreEqual(NetPhase.Raid, room.Host.Phase); Assert.AreEqual(2, room.Host.Players, "the raid is the two who voted");
            Assert.AreEqual(NetErr.RaidInProgress, late.Rejected, "the joiner is told the mission is on: join when it ends");
        }

        [Test]
        public void AJoin_InACalledOffCountdown_JoinsTheLobby()
        {
            var room = new Room(4); var c = room.Add("a"); room.Host.MapVotes = true; room.Run(0.5);
            room.Host.SetPilotReady(0, true); room.Host.SetPilotReady(1, true); Assert.IsTrue(room.Host.RequestStart());
            var late = room.Add("late"); room.Run(0.3); Assert.IsFalse(late.Welcomed);
            room.Host.CancelStart(); room.Run(0.3);
            Assert.IsTrue(late.Welcomed); Assert.AreEqual(0, room.Host.HeldHellos);
        }

        [Test]
        public void TheSeqClock_Wraps()
        {
            Assert.IsTrue(MapSync.Newer(1, 0)); Assert.IsFalse(MapSync.Newer(0, 1)); Assert.IsFalse(MapSync.Newer(5, 5));
            Assert.IsTrue(MapSync.Newer(2, 65534), "past the wrap is newer");
        }

        [Test]
        public void AMapMessage_RoundTrips()
        {
            var c = new MapCursor { Slot = 1, Space = MapCursor.Ground, X = -32768, Y = 32767, Z = 12 };
            var r = new R(MapSync.CursorMsg(c)); Assert.AreEqual(MsgKind.Cursor, r.Kind); Assert.AreEqual(c, MapSync.ReadCursor(r));
            Assert.AreEqual(short.MaxValue, MapCursor.Dm(99999f)); Assert.AreEqual(15, MapCursor.Dm(1.49f));
            var s = State(MapPhase.District, 2, 3, 300); var rs = new R(MapSync.StateMsg(s)); Assert.AreEqual(MsgKind.MapState, rs.Kind);
            for (int i = 0; i < s.Length; i++) Assert.AreEqual(s[i], rs.B());
        }
    }
}
