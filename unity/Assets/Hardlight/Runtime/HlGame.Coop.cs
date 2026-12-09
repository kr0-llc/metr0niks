using System;
using Hardlight.Netplay;
using Hardlight.Sim;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Runtime
{
    // Co-op (plan sections 3 and 4): the lobby, the net start, the ways a session ends. The rules live in Hardlight.Net;
    // this wires the screens, the save and the runner. Defaults marked kr0-pending are the plan's section 8 rows, kept in
    // this one file so they are easy to change.
    public sealed partial class HlGame
    {
        public bool InCoop => Link != null && Link.Feed != null && (Phase == Phase.Lobby || (Phase == Phase.Garage && coopGarage) || (Phase == Phase.CityMap && coopMap));
        bool coopGarage, coopMap, netEndHandled, hostLevelTouched;

        /// The -name launch flag (HlNetBoot), for this process only; null when not given.
        public static string NameOverride;

        public string PilotName
        {
            get
            {
                // QA U4 (2026-12-07): the -name launch flag is this process's only (NameOverride); it no longer goes into the shared PlayerPrefs,
                // where a smoke run's "-name Guest" stayed on disk and named every later copy on that machine GUEST.
                var n = NameOverride ?? "";
                if (PilotNames.Clean(n).Length == 0) { try { n = Environment.UserName; } catch (Exception) { n = ""; } }
                return PilotNames.Clean(n);                   // "" when unset (web_user on WebGL): the host shows "Pilot N"
            }
        }

        public void OpenLobby()
        {
            if (Campaign == null) NewCampaign();
            if (!SeedIsTyped) RollSeed(); else ApplySeed();
            garageRoot.gameObject.SetActive(false); Phase = Phase.Lobby; coopGarage = false; coopMap = false; run.Paused = true; run.CameraFree = true; SetHud(false);
            title.Show(false); splash.Show(false); report.Show(false); garage.Show(false); lobby.Show(true);
            Cursor.lockState = CursorLockMode.None;
        }

        /// <summary>GDD-D158, EX-2: what PushPilot sends the room: this pilot's op in progress (0 none) and its meter there. Read fresh from the
        /// save each push, so a meter set by the last mission reaches the host on the next lobby push.</summary>
        public static void PilotCrack(Metr0niks.Core.Campaign c, out int op, out int crack)
        {
            var p = c?.Progress;
            if (p == null || !p.InOp) { op = 0; crack = 0; return; }
            op = p.Op; crack = p.Crack;
        }

        // The local pilot as the lobby and the host see it: name, level, Highest and the fitted loadout.
        public void PushPilot()
        {
            if (Campaign == null || Link == null) return;
            var s = Campaign.Save;
            if (Link.Host != null) Link.Host.SetLocalDev(IsDevCampaign); else if (Link.Client != null) Link.Client.SetDev(IsDevCampaign);   // TDD-D50 (c): the room sees a dev pilot
            PilotCrack(Campaign, out int crackOp, out int crack);
            Link.SetLocalPilot(PilotName, s.Level, s.Highest, Campaign.ToLoadout(), crackOp, crack);   // GDD-D158: the room plays at the highest meter of its op
            if (Link.Host != null)
            {
                Link.Host.Seed = ChosenSeed;
                if (!hostLevelTouched) Link.Host.SetLevel(s.Level);
                PushRoomOp();                              // HlGame.Ops: the room plays the host's op step at its alert
            }
        }

        public void HostPickedLevel(int level) { if (Link.Host == null) return; hostLevelTouched = true; Link.Host.SetLevel(level); }

        public void OpenGarageFromLobby() { coopGarage = true; ShowGarage(); }

        // ---- the shared city map (slice D, GDD-D232, TDD-D56): both pilots on one map, each other's cursors

        /// The room is up and in its lobby phase (this machine is its host, or a welcomed guest): the map is shared.
        public bool CoopMapLive => Link != null && Link.Peer != null && Link.Peer.Phase == NetPhase.Lobby && (Link.Host != null || (Link.Client != null && Link.Client.Welcomed));
        /// The room's TO METR0NIKS (the lobby and the co-op garage): this pilot opens the room's map, as the host's machine holds it.
        public void OpenCoopMap()
        {
            if (Campaign == null) NewCampaign();
            if (!CoopMapLive) { ShowCityMap(); return; }
            coopMap = true; coopGarage = false;
            PushPilot();                                   // the room hears this pilot's name and loadout (the map's strip and hands name it)
            CoopMapTick();                                 // the map is the room's before it shows (Shared, Remote)
            ShowOpPhase(Phase.CityMap);
            if (Link.Client != null && Link.Client.MapBytes != null) cityMap.TakeState(Link.Client.MapBytes, true);   // a guest lands where the room is
        }
        /// GO TO GARAGE on the map, or Esc in orbit: this pilot's own garage; the co-op garage while the room is up.
        public void MapToGarage()
        {
            if (coopMap && CoopMapLive) coopGarage = true;
            coopMap = false;
            ShowGarage();
        }

        readonly CursorGate cursorGate = new CursorGate();
        Func<int, string> coopName;

        string CoopNameOf(int slot)
        {
            var f = Link != null ? Link.Feed : null;
            var n = f != null && slot >= 0 && slot < f.Pilots.Count ? f.Pilots[slot].Name : null;
            return (string.IsNullOrEmpty(n) ? "Pilot " + (slot + 1) : n).ToUpperInvariant();
        }
        static byte ConnectedOf(System.Collections.Generic.IReadOnlyList<PilotInfo> pilots) { int m = 0; for (int i = 0; i < pilots.Count && i < 8; i++) if (pilots[i].Connected) m |= 1 << i; return (byte)m; }

        // The host's side of the DEPLOY vote (GDD-D232 (4), slice D2 and its fix pass), each frame, through Net's MapVoteHost (the loopback
        // tests run the same steps): a change in who is connected clears every vote (M3), a pilot off the map has none, the map's votes are
        // the room's only ready (S4, NetHost.MapVotes), and every connected pilot's vote in a district the host can deploy makes it the host's
        // op and starts the room's 3 s countdown (the rush, the locked co-op splash, DEPLOYING); a countdown that stopped brings every map back.
        readonly MapVoteHost voteHost = new MapVoteHost(); Func<string> prepareRoom;
        /// HlNetBoot's scripted lobby start (-hlplayers, the smoke test): the room starts from the lobby's ready rule, not the map's votes.
        public bool LobbyStarts;
        void RoomVote(NetHost h)
        {
            if (prepareRoom == null) prepareRoom = () => PrepareRoomDeploy(cityMap.Map.District);
            var call = voteHost.Tick(h, cityMap.Map, Phase == Phase.CityMap && coopMap, cityMap.RoomCanDeploy, prepareRoom);
            if (voteHost.LastError != null) cityMap.CoopNote(voteHost.LastError);
            if (call == RoomDeploy.Start) cityMap.CoopStart(); else if (call == RoomDeploy.Cancel) cityMap.CoopCancel();
        }

        /// The host makes the voted district its op (starting it at step 1 when it is not the op in progress) and stamps it on the room, as the
        /// solo map's START or RESUME does (PickOp). Null, or why not.
        string PrepareRoomDeploy(int id)
        {
            var p = Campaign.Progress;
            if (Ops.Get(id) == null) return "No op there.";
            if (!Ops.DistrictBuilt(Ops.Get(id).District)) return OpFlow.NotBuiltLine(id);
            if (Ops.Startable(id) && !OpFlow.Playable(id)) return OpFlow.ComingSoonLine(id);
            if (!(p != null && p.InOp && p.Op == id)) { var err = Campaign.StartOp(id, PendingSeed); if (err != null) return err; Save(Campaign.Save); }
            DevClimb = false;
            PushRoomOp();
            var s = RoomOp();
            return s.IsOp && s.OpId == id ? null : "The room's op did not set.";
        }
        Action<MapIntent, int> sendIntent;

        // Every frame in a net session: the map's state between host and guests, and this pilot's pointer (TDD-D56).
        void CoopMapTick()
        {
            if (cityMap == null) return;
            bool live = CoopMapLive;
            bool handoff = coopMap && Phase == Phase.CityMap && Link != null && Link.Peer != null && Link.Peer.Phase == NetPhase.Raid;   // the countdown ended; the raid builds
            cityMap.Shared = live || handoff;
            if (handoff) { cityMap.SetCountdown(-1, "", true); if (splash.CoopLocked) splash.SetCoopLabel(Ui.CityMapScreen.CountdownWord(-1, true)); return; }
            if (!live) { cityMap.Remote = null; cursorGate.Reset(); if (splash.CoopLocked && Phase != Phase.Raid) splash.HideCoop(); return; }
            if (coopName == null) coopName = CoopNameOf;
            cityMap.CoopName = coopName;
            if (Link.Host != null)
            {
                var h = Link.Host;
                cityMap.Remote = null; cityMap.CoopSlot = 0; cityMap.CoopConnected = h.ConnectedMask();
                while (h.TakeMapIntent(out int slot, out byte k, out byte arg)) cityMap.ApplyRemote(slot, (MapIntent)k, arg);
                cityMap.PrimeShared();
                var rs = RoomOp(); cityMap.FillRoom(rs.IsOp ? rs.OpId : 0, rs.IsOp ? rs.Step : 0);   // M2: the room view every map reads
                bool mapRoom = !DevSpecPending && !LobbyStarts; h.MapVotes = mapRoom;
                if (mapRoom) RoomVote(h);
                h.SetMapState(cityMap.Map.Encode());   // sent only when it changed
                cityMap.SetCountdown(h.CountdownLeft, Ui.LobbyScreen.MissionLine(h.OpId, h.OpKind));
                CoopSplash(h.CountdownLeft, new OpStamp { OpId = h.OpId, Step = h.OpStep, Kind = (StepKind)h.OpKind, Alert = h.OpAlert }, h.Seed);
            }
            else
            {
                var cl = Link.Client;
                if (sendIntent == null) sendIntent = (k, a) => { if (Link != null && Link.Client != null) Link.Client.SendMapIntent((byte)k, (byte)Mathf.Clamp(a, 0, 255)); };
                cityMap.Remote = sendIntent; cityMap.CoopSlot = Mathf.Max(0, cl.LocalSlot); cityMap.CoopConnected = ConnectedOf(cl.Pilots);
                if (cl.TakeMapState(out var b) && Phase == Phase.CityMap) cityMap.TakeState(b);
                cityMap.SetCountdown(cl.CountdownNow, Ui.LobbyScreen.MissionLine(cl.HostOpId, cl.HostOpKind));
                CoopSplash(cl.CountdownNow, new OpStamp { OpId = cl.HostOpId, Step = cl.HostOpStep, Kind = (StepKind)cl.HostOpKind, Alert = cl.HostOpAlert }, cl.SeedShown);
            }
            var m = UnityEngine.InputSystem.Mouse.current;
            var c = Phase == Phase.CityMap && coopMap && m != null ? cityMap.PointerCursor(m.position.ReadValue()) : default;
            cursorGate.Offer(c);
            if (cursorGate.Take(Time.unscaledTimeAsDouble, out var send)) Link.Peer.SendCursor(send);
        }
        // The room's splash lifts on the raid's first stepped frame (the host built and closed one; a guest's start handoff ended), never on
        // the build's frozen frame; the HUD shows then.
        void CoopSplashTick()
        {
            if (!splash.CoopLocked || Phase != Phase.Raid) return;
            bool stepping = Link.Host != null ? !Link.Host.SetupHeld && Link.Host.ClosedFrames > 0 : Link.Client != null && !Link.Client.InStartHandoff;
            if (!stepping) return;
            splash.HideCoop(); SetHud(true);
        }

        // Fix pass S2: after the rush, the room's step on the locked co-op splash over the map's black on every machine (no key drops), with
        // DROPPING IN n, then DEPLOYING until the raid shows.
        void CoopSplash(double secs, OpStamp s, int seed)
        {
            bool on = cityMap.CoopBlack;
            if (on && !splash.CoopLocked) splash.ShowCoop(s, seed, Ui.SplashWords.UplinkBoss(run.Rules, OpFlow.SpecFor(s)));
            else if (!on && splash.CoopLocked) splash.HideCoop();
            if (on) splash.SetCoopLabel(Ui.CityMapScreen.CountdownWord(secs, false));
        }

        public void ReturnToLobby() { coopGarage = false; PushPilot(); OpenLobby(); }

        // Back out of the lobby or the entry screen. From a room it leaves the room and shows the entry screen again.
        public void LeaveLobby()
        {
            bool inRoom = Link.Feed != null || (Link.Flow != null && Link.Flow.State != FlowState.Idle);
            Link.Leave(); Link.Flow = null; run.EndNet(); hostLevelTouched = false;
            if (inRoom && Phase == Phase.Lobby) { OpenLobby(); return; }
            ShowTitle();
        }

        // The countdown ended: build the same raid every machine builds, mark the save, go.
        void StartNetDrop(RaidSetup setup, INetFeed feed)
        {
            garageRoot.gameObject.SetActive(false); var save = Campaign.Save;
            RaidSeed = setup.Seed; BankBefore = save.Bank; LevelBefore = save.Level; LastPlan = setup.Plan;
            RaidDevRoom = NetHost.GuestDevRoom(setup);     // TDD-D50 (c); EX-1 (Sandbox 8a fix pass): re-derived from the tune and rules, not the bit alone: a dev pilot in the room at the start: the raid banks nothing here
            if (Campaign.CoopEndPending && !TakeRoomEnd()) { Campaign.ResolveInterrupted(); Save(save); }   // round 4: a held co-op mark with no result from this room is lost
            PrepareNetOp(setup);                           // HlGame.Ops: the room's op; this pilot's own op joins or moves on from its rest stop
            BeginRaidMark(setup.Seed);
            Campaign.MarkCoopRaid();                       // round 4: a drop or a crash in this raid waits for the host's recorded result
            Save(save);                                    // EX-1: the in-raid mark is on disk before the first tick
            run.StartNetRaid(setup, feed); StampPartners(feed);
            AfterOpStart(false);
            Phase = Phase.Raid; ended = false; endT = 0; IsPaused = false; netEndHandled = false; netAfterRaid = false; coopGarage = false; coopMap = false;
            bool coopSplash = splash.CoopLocked;           // fix pass S2: the room's splash stays, DEPLOYING, until the first frame steps (CoopSplashTick)
            title.Show(false); if (coopSplash) splash.SetCoopLabel(Ui.CityMapScreen.CountdownWord(-1, true)); else splash.Show(false); garage.Show(false); report.Show(false); lobby.Show(false); SetHud(!coopSplash);
            run.CameraFree = false; run.Paused = false;
            run.Hud.Partner.Names = Names(feed);
            run.SimEvent -= CoopEvent; run.SimEvent += CoopEvent;   // the revive lines (G)
            if (feed.IsHost) Link.Session.LockRoom();      // the room is locked and unlisted once the raid starts
            if (!Application.isBatchMode) Cursor.lockState = CursorLockMode.Locked;
        }

        // Co-op revive (G): a line for every pilot when a down mech is revived or the wallet is short, as a toast in the net overlay.
        void CoopEvent(Hardlight.Sim.HlEvent e)
        {
            if (Link == null || !run.NetLive || (e.Type != Hardlight.Sim.HlEv.Revived && e.Type != Hardlight.Sim.HlEv.ReviveShort)) return;
            int me = run.LocalIdx;
            string line = e.Type == Hardlight.Sim.HlEv.Revived
                ? ReviveText.Revived(e, me, PilotLabel(e.A), PilotLabel(e.B))
                : ReviveText.Short(e, me, PilotLabel(e.A), ReviveText.When(run.Raid), run.Raid.Truck != null);
            Link.Toasts.Push(line, NetLink.Now, e.Type == Hardlight.Sim.HlEv.ReviveShort);
        }

        public string PilotLabel(int slot)
        {
            var n = run != null && run.Hud != null ? run.Hud.Partner.Names : null;
            if (n == null) return "Pilot " + (slot + 1);
            return slot >= 0 && slot < n.Length && !string.IsNullOrEmpty(n[slot]) ? n[slot] : "Pilot " + (slot + 1);
        }

        static string[] Names(INetFeed feed) { var n = new string[feed.Pilots.Count]; for (int i = 0; i < n.Length; i++) n[i] = feed.Pilots[i].Name; return n; }
        static int[] Pings(INetFeed feed) { var p = new int[feed.Pilots.Count]; for (int i = 0; i < p.Length; i++) p[i] = feed.Pilots[i].PingMs; return p; }

        // Every frame in a net session: the start signal, the resync, and the ways a session ends.
        void NetTick()
        {
            var feed = Link.Feed;
            if (feed == null) { if (cityMap != null && cityMap.Shared) { cityMap.Shared = false; cityMap.Remote = null; } return; }
            CoopMapTick();                                 // slice D: the shared map and the cursors
            CoopSplashTick();
            if (Phase != Phase.Raid && Campaign != null && Campaign.CoopEndPending) TakeRoomEnd();   // round 4: a crashed pilot back in the room's lobby
            if (run.NetLive) run.Hud.Partner.Pings = Pings(feed);
            if (Link.Host != null && Phase != Phase.Raid) PushRoomOp();   // HlGame.Ops: the room's op follows every change of the host's (review M2)
            if (feed.TakeSetup(out var setup))
            {
                if (Phase == Phase.Raid && run.NetLive) { run.StartNetRaid(setup, feed); StampPartners(feed); run.Hud.Partner.Names = Names(feed); RaidDevRoom = NetHost.GuestDevRoom(setup); }     // a resync or a rejoin: rebuilt from the host's log
                else if (Phase == Phase.Lobby || Phase == Phase.Garage || Phase == Phase.CityMap) StartNetDrop(setup, feed);   // slice D2: the vote's countdown ends on the map
            }
            if (LeftBehind(Phase == Phase.Raid, ended, Link.Client)) { RoomEndedWithoutMe(); return; }
            if (feed.Phase == NetPhase.Ended && !netEndHandled) NetEnded(feed);
        }

        // ---- a dropped or departed partner (Convoy fun round 1; GDD Co-op: a pilot who leaves mid-mission takes a death)

        // The host stamps its own input with each partner's connection state, read from its net layer every sample (never a key): Away while the slot
        // is dropped inside its rejoin window, Left once the window ran out (NetHost clears the slot's token then). The sim reads the bits off slot 0 only.
        // Wrapped once per sampler (review #4): a resync or rejoin that leaves our wrapper in place adds nothing; a fresh base sampler gets one wrapper.
        Func<PilotInput> partnerWrap, partnerBase;
        void StampPartners(INetFeed feed)
        {
            if (feed == null || !feed.IsHost || Link == null || Link.Host == null) return;
            var inner = feed.LocalSampler; if (inner == null || inner == partnerWrap) return;
            partnerBase = inner; var pilots = Link.Host.Pilots;
            partnerWrap = () => partnerBase().WithPartners(PartnerBits(pilots));
            feed.LocalSampler = partnerWrap;
        }

        /// The host's partner bits for these pilots (PilotInput.AwayBit and LeftBit): a slot that is not connected is Away, and Left once its token is gone.
        public static byte PartnerBits(System.Collections.Generic.IReadOnlyList<PilotInfo> pilots)
        {
            byte b = 0;
            if (pilots == null) return b;
            for (int s = 1; s < pilots.Count && s <= 3; s++)
            {
                var p = pilots[s]; if (p == null || p.Connected) continue;
                b |= PilotInput.AwayBit(s);
                if (string.IsNullOrEmpty(p.Token)) b |= PilotInput.LeftBit(s);
            }
            return b;
        }

        // ---- a raid the room ended without this pilot (review 2026-11-07)

        /// The raid left Playing on this machine but its end event never ran (FastStep clears events while it fast-forwards).
        public static bool MissedTheEnd(bool netLive, RaidState state, bool ended) => netLive && !ended && state != RaidState.Playing;

        /// My game is still in a raid, but the room is in its lobby: I rejoined after the host's EndRaid (a lobby slot, no Start),
        /// or I missed the end tick and gave up after NetClient.LobbyGiveUp seconds of Lobby with no frames.
        public static bool LeftBehind(bool inRaid, bool ended, NetClient c)
            => inRaid && !ended && c != null && c.Welcomed && c.HostInLobby && c.Phase == NetPhase.Lobby;

        // The room's raid ended while this pilot was cut off (a drop and a rejoin, or a missed end tick). GDD-D158 round 4 (EX-1, EX-2): the
        // pilot takes the host's recorded result (TakeRoomEnd: an extract moves the op on with nothing banked, a wipe loses it). With no record
        // (a raid that banked nothing), the host-ended way (plan 8b): no death, nothing banked, no wear, the op as at the mission's start
        // (KeepOpAfterRoomEnd). The room is still open, so the garage is the co-op garage when the partner is there (CoopGarageNow).
        void RoomEndedWithoutMe()
        {
            ended = true; IsPaused = false;
            if (!TakeRoomEnd())
            {
                KeepOpAfterRoomEnd();
                Link.Toasts.Push("The mission ended without you. No death, nothing banked.", NetLink.Now, true);
            }
            run.EndNet(); netAfterRaid = true;
            ShowGarage();
        }

        void NetEnded(INetFeed feed)
        {
            var why = feed.EndReason;
            if (why == NetErr.None) { netEndHandled = true; return; }                  // we left ourselves
            if (Phase == Phase.Raid && !ended)
            {
                if (why == NetErr.Dropped) return;                                     // the overlay offers Rejoin; leaving from the pause menu counts as a death
                // The host vanished or the room ended under us (kr0-pending, plan 8b): this pilot is not counted dead, banks
                // nothing, their InRaid mark clears and no part wears; GDD-D158, EX-1: the op stays as it was at the mission's start.
                netEndHandled = true; ended = true; KeepOpAfterRoomEnd();
                Link.Leave(); run.EndNet(); ShowGarage(); return;
            }
            netEndHandled = true;
            if (Phase == Phase.Lobby || Phase == Phase.Garage || (Phase == Phase.CityMap && coopMap)) { coopMap = false; Link.Leave(); run.EndNet(); OpenLobby(); }
        }

        // The raid is over for this machine (kr0, 2026-11-07: "the lobby should continue"): the room goes back to its lobby on the
        // end tick, still connected, so the report's Continue leads to the co-op garage and its BACK TO LOBBY button. Both
        // machines leave Playing on the same tick, so each ends its own side; no message is needed.
        void OnNetRaidOver()
        {
            if (!run.NetLive || run.Raid.State == RaidState.Playing) return;   // an abandon mid-raid leaves the room instead (LeaveNetRaid)
            EndNetRaidRoom();
        }

        void EndNetRaidRoom()
        {
            var peer = Link.Peer;
            if (peer == null || peer.Phase != NetPhase.Raid) return;
            if (Link.Host != null) Link.Host.EndRaid(); else Link.Client.EndRaid();
            netAfterRaid = true; hostLevelTouched = false;
        }
        bool netAfterRaid;

        // ShowGarage's one line: after a co-op raid the garage is the co-op garage while the room is in its lobby with a partner in it.
        // If the partner left while I was on the report (or the host closed the room), I get a toast and the solo garage.
        /// Where the receipt's continue button goes after this report (the report names it): the city map after an op extract, else the garage.
        public bool ReportGoesToCityMap => (netAfterRaid && CoopGarageWouldBe()) || (NextAfterReport == OpAfter.CityMap && !CoopGarageWouldBe());   // GDD-D232: a co-op raid goes back to the room's map
        /// Op 2 playthrough: the continue button opens the Unknown stop (RouteAfterReport) after a Convoy or Sabotage extract, so it says so.
        public bool ReportGoesToRestStop => NextAfterReport == OpAfter.RestStop && Campaign != null && Campaign.AtRestStop && !CoopGarageWouldBe();

        // The same answer as CoopGarageNow without its side effects (the report asks while it shows; asking through CoopGarageNow
        // spent netAfterRaid, so the report's Continue then fell back to the stale coopGarage: the solo garage with the room still open).
        bool CoopGarageWouldBe()
        {
            if (!netAfterRaid) return coopGarage;
            var feed = Link != null ? Link.Feed : null;
            return feed != null && feed.Phase == NetPhase.Lobby && Connected(feed) > 1;
        }

        bool CoopGarageNow()
        {
            if (!netAfterRaid) return coopGarage;
            netAfterRaid = false;
            var feed = Link != null ? Link.Feed : null;
            if (feed != null && feed.Phase == NetPhase.Lobby && Connected(feed) > 1) return true;
            if (feed != null && feed.Phase == NetPhase.Lobby) Link.Toasts.Push("Your partner left. Back to solo.", NetLink.Now, true);
            Link.Leave(); Link.Flow = null; run.EndNet();
            return false;
        }

        static int Connected(INetFeed feed) { int n = 0; foreach (var p in feed.Pilots) if (p.Connected) n++; return n; }

        // Leaving a live co-op raid on purpose is a death (kr0-pending, plan 8b); the partner sees "left" and the mech idles.
        void LeaveNetRaid() { Link.Leave(); run.EndNet(); }

        // The desync report for kr0: both hashes, the tick and the last 120 inputs (plan 2.5).
        void WriteDesyncReport(DesyncReport r)
        {
            try
            {
                var sb = new System.Text.StringBuilder();
                sb.Append("{\"tick\":").Append(r.Tick).Append(",\"slot\":").Append(r.Slot).Append(",\"build\":\"").Append(r.Build)
                  .Append("\",\"hostHash\":\"").Append(r.HostHash).Append("\",\"clientHash\":\"").Append(r.ClientHash)
                  .Append("\",\"players\":").Append(r.Players).Append(",\"lastInputs\":[");
                for (int i = 0; i < r.LastInputs.Count; i++)
                {
                    var p = r.LastInputs[i];
                    if (i > 0) sb.Append(',');
                    sb.Append('[').Append(p.MoveX).Append(',').Append(p.MoveZ).Append(',').Append(p.AimX).Append(',').Append(p.AimY).Append(',').Append(p.AimZ).Append(',').Append(p.Buttons).Append(',').Append(p.Power).Append(',').Append(p.Ext).Append(']');   // Ext: bit 0 Use (E, protocol 7)
                }
                sb.Append("]}");
                System.IO.File.WriteAllText(System.IO.Path.Combine(Application.persistentDataPath, "desync-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json"), sb.ToString());
            }
            catch (Exception e) { Debug.LogWarning("[Hardlight.Net] could not write the desync report: " + e.Message); }
        }
    }
}
