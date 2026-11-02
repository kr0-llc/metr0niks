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
        public bool InCoop => Link != null && Link.Feed != null && (Phase == Phase.Lobby || (Phase == Phase.Garage && coopGarage));
        bool coopGarage, netEndHandled, hostLevelTouched; float netLeaveAt;

        public string PilotName
        {
            get
            {
                var n = PlayerPrefs.GetString("hl.name", "");
                if (string.IsNullOrWhiteSpace(n)) { try { n = Environment.UserName; } catch (Exception) { n = ""; } }
                if (string.IsNullOrWhiteSpace(n)) return "Pilot";
                return n.Length > 14 ? n.Substring(0, 14) : n;
            }
        }

        public void OpenLobby()
        {
            if (Campaign == null) NewCampaign();
            if (!SeedIsTyped) RollSeed(); else ApplySeed();
            garageRoot.gameObject.SetActive(false); Phase = Phase.Lobby; coopGarage = false; run.Paused = true; run.CameraFree = true; SetHud(false);
            title.Show(false); briefing.Show(false); report.Show(false); garage.Show(false); lobby.Show(true);
            Cursor.lockState = CursorLockMode.None;
        }

        // The local pilot as the lobby and the host see it: name, level, Highest and the fitted loadout.
        public void PushPilot()
        {
            if (Campaign == null || Link == null) return;
            var s = Campaign.Save;
            Link.SetLocalPilot(PilotName, s.Level, s.Highest, Campaign.ToLoadout());
            if (Link.Host != null)
            {
                Link.Host.Seed = ChosenSeed;
                if (!hostLevelTouched) Link.Host.SetLevel(s.Level);
            }
        }

        public void HostPickedLevel(int level) { if (Link.Host == null) return; hostLevelTouched = true; Link.Host.SetLevel(level); }

        public void OpenGarageFromLobby() { coopGarage = true; ShowGarage(); }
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
            Campaign.BeginRaid(setup.Seed);
            Save(save);                                    // EX-1: the in-raid mark is on disk before the first tick
            run.StartNetRaid(setup, feed);
            Phase = Phase.Raid; ended = false; endT = 0; IsPaused = false; netEndHandled = false; netLeaveAt = 0; coopGarage = false;
            title.Show(false); briefing.Show(false); garage.Show(false); report.Show(false); lobby.Show(false); SetHud(true);
            run.CameraFree = false; run.Paused = false;
            run.Hud.Partner.Names = Names(feed);
            if (feed.IsHost) Link.Session.LockRoom();      // the room is locked and unlisted once the raid starts
            if (!Application.isBatchMode) Cursor.lockState = CursorLockMode.Locked;
        }

        static string[] Names(INetFeed feed) { var n = new string[feed.Pilots.Count]; for (int i = 0; i < n.Length; i++) n[i] = feed.Pilots[i].Name; return n; }
        static int[] Pings(INetFeed feed) { var p = new int[feed.Pilots.Count]; for (int i = 0; i < p.Length; i++) p[i] = feed.Pilots[i].PingMs; return p; }

        // Every frame in a net session: the start signal, the resync, and the ways a session ends.
        void NetTick()
        {
            if (netLeaveAt > 0 && Time.unscaledTime >= netLeaveAt) { netLeaveAt = 0; Link.Leave(); run.EndNet(); return; }
            var feed = Link.Feed;
            if (feed == null) return;
            if (run.NetLive) run.Hud.Partner.Pings = Pings(feed);
            if (feed.TakeSetup(out var setup))
            {
                if (Phase == Phase.Raid && run.NetLive) { run.StartNetRaid(setup, feed); run.Hud.Partner.Names = Names(feed); }     // a resync or a rejoin: rebuilt from the host's log
                else if (Phase == Phase.Lobby || Phase == Phase.Garage) StartNetDrop(setup, feed);
            }
            if (feed.Phase == NetPhase.Ended && !netEndHandled) NetEnded(feed);
        }

        void NetEnded(INetFeed feed)
        {
            var why = feed.EndReason;
            if (why == NetErr.None) { netEndHandled = true; return; }                  // we left ourselves
            if (Phase == Phase.Raid && !ended)
            {
                if (why == NetErr.Dropped) return;                                     // the overlay offers Rejoin; leaving from the pause menu counts as a death
                // The host vanished or the room ended under us (kr0-pending, plan 8b): this pilot is not counted dead, banks
                // nothing, their InRaid mark clears and no part wears.
                netEndHandled = true; ended = true; Campaign.Save.InRaid = false; Save(Campaign.Save);
                Link.Leave(); run.EndNet(); ShowGarage(); return;
            }
            netEndHandled = true;
            if (Phase == Phase.Lobby || Phase == Phase.Garage) { Link.Leave(); run.EndNet(); OpenLobby(); }
        }

        // The raid is over for this machine: the session ends a few seconds later, after the last frames have been stepped and
        // the report is up. The peer goes quiet first so a host who leaves does not toast "the host left" at a finished raid.
        void OnNetRaidOver()
        {
            if (!run.NetLive) return;
            if (Link.Peer != null) Link.Peer.Quiet = true;
            netLeaveAt = Time.unscaledTime + 4f;
        }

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
                    sb.Append('[').Append(p.MoveX).Append(',').Append(p.MoveZ).Append(',').Append(p.AimX).Append(',').Append(p.AimY).Append(',').Append(p.AimZ).Append(',').Append(p.Buttons).Append(',').Append(p.Power).Append(']');
                }
                sb.Append("]}");
                System.IO.File.WriteAllText(System.IO.Path.Combine(Application.persistentDataPath, "desync-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json"), sb.ToString());
            }
            catch (Exception e) { Debug.LogWarning("[Hardlight.Net] could not write the desync report: " + e.Message); }
        }
    }
}
