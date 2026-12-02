using System.Collections;
using System.Collections.Generic;
using System.IO;
using Hardlight.Netplay;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // The real HlGame and HlRunner on one side, a headless peer on the other, over the loopback wire (plan section 6:
    // two NetworkManagers in one process are not feasible, so the protocol runs on the transport double and the real
    // transport is proved by the two-copy smoke run). The save goes to a temp folder, never kr0's file.
    public class NetPlayTests
    {
        HlRunner run; HlGame game; LoopbackNet net; double Now() => Time.realtimeSinceStartupAsDouble;

        // the headless side: a peer plus the raid it steps from frames, with its hashes
        sealed class Remote
        {
            public NetPeer Peer; public Raid Raid; public readonly Dictionary<int, ulong> Hashes = new Dictionary<int, ulong>();
            public System.Action<Raid> AfterStep; public bool EndRoomWithRaid;
            public void Pump()
            {
                Peer.Pump();
                if (Peer.TakeSetup(out var s)) { Raid = s.Build(); Raid.SetPropaganda(global::Hardlight.Runtime.Dressing.PropagandaTargets.For(Raid.District, Raid.Seed)); Hashes.Clear(); }   // as HlRunner.StartNetRaid: every machine's raid carries the board list (GDD-D135)
                if (Raid == null) return;
                while (Raid.State == RaidState.Playing && Peer.TryNextFrame(out var f))
                {
                    Raid.Step(f); Raid.Events.Clear();
                    Peer.AfterStep(Raid.Tick, () => { var h = Raid.StateHash(); Hashes[Raid.Tick] = h; return h; });
                    AfterStep?.Invoke(Raid);
                }
                // as the game does: the raid left Playing here, so this side of the room goes back to the lobby
                if (EndRoomWithRaid && Raid.State != RaidState.Playing) { if (Peer is NetHost h) h.EndRaid(); else if (Peer is NetClient c) c.EndRaid(); }
            }
        }

        IEnumerator Load()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-netplay-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null; yield return null;
            run = Object.FindFirstObjectByType<HlRunner>(); game = HlGame.Instance;
            Assert.NotNull(game, "the scene runs the loop");
            game.NewCampaign(); game.Campaign.Save.Bank = 40;
            net = new LoopbackNet(Now) { OneWay = 0.008 };
        }

        [TearDown] public void After() { HlGame.SaveDirOverride = null; if (game != null && game.Link != null) game.Link.Leave(); }

        IEnumerator Until(System.Func<bool> done, float seconds, Remote remote = null, string what = "")
        {
            float t = 0;
            while (!done() && t < seconds) { remote?.Pump(); t += Time.unscaledDeltaTime; yield return null; }
            remote?.Pump();
            Assert.IsTrue(done(), "timed out waiting for " + what + (run != null && run.Raid != null ? $" (runner tick {run.Raid.Tick} {run.Raid.State}, sync {run.SyncProgress:0.00}, backlog {(run.Feed != null ? run.Feed.Backlog : -1)}, feed ended {(run.Feed != null ? run.Feed.Phase.ToString() : "-")})" : ""));
        }

        // The runner hosts; a headless guest joins, both ready, the countdown runs, the raid starts.
        IEnumerator HostWithGuest(Remote guest, string token = "g1")
        {
            var cfg = new NetConfig { Countdown = 0.3 };
            var ht = net.Host(); var host = new NetHost(ht, Now, cfg);
            game.Link.Adopt(host); game.OpenLobby(); game.PushPilot();
            var client = new NetClient(net.Client(ht), Now, token, "Guest", cfg);
            client.SetLocal("Guest", 1, 5, Loadout.Starter());
            guest.Peer = client;
            yield return Until(() => client.Welcomed, 3, guest);
            Assert.AreEqual(1, client.LocalSlot);
            host.SetReady(true); client.SetReady(true);
            yield return Until(() => host.CanStart, 3, guest);
            Assert.IsTrue(host.RequestStart());
            yield return Until(() => game.Phase == Phase.Raid && run.NetLive && guest.Raid != null, 6, guest);
        }

        [UnityTest]
        public IEnumerator Host_LobbyToRaid_TwoMechsAndEqualHashesOnBothMachines()
        {
            yield return Load();
            var guest = new Remote(); yield return HostWithGuest(guest);
            Assert.AreEqual(2, run.Raid.Mechs.Count); Assert.AreEqual(0, run.LocalIdx); Assert.IsTrue(game.Campaign.Save.InRaid, "EX-1: the mark is on disk before the first tick");
            var m0 = run.Raid.Mechs[0]; float x0 = m0.X, z0 = m0.Z;
            run.ScriptedInput = PilotInput.Make(1, 0, m0.X + 40, m0.Y + HlTune.EyeHeight, m0.Z, PilotInput.Fire);
            yield return Until(() => run.Raid.Tick > 300, 12, guest);
            Assert.Greater(Mathf.Abs(run.Raid.Mechs[0].X - x0) + Mathf.Abs(run.Raid.Mechs[0].Z - z0), 1f, "the host's mech moved from net frames");
            var hh = game.Link.Host.HostHashes; int same = 0;
            foreach (var kv in guest.Hashes) if (hh.TryGetValue(kv.Key, out var h)) { Assert.AreEqual(h, kv.Value, "StateHash at tick " + kv.Key); same++; }
            Assert.GreaterOrEqual(same, 3, "hashes compared");
            Assert.IsFalse(game.Link.Host.Log.Exists(l => l.StartsWith("Desync")), "no drift");
            Assert.AreEqual(guest.Raid.Mechs[1].Loadout.Hash(), run.Raid.Mechs[1].Loadout.Hash());
        }

        // GDD-D139: the guest pauses and the real host's raid stops on the same tick with the pause screen naming the guest; the host's
        // RESUME runs the 3 s countdown on both and both step on together with equal hashes. Then the host's own pause stops the guest.
        // Waits are generous: a loaded machine runs this scene at a few frames a second.
        [UnityTest]
        public IEnumerator Host_GuestPresses_EscBothPauseAndResumeTogether()
        {
            yield return Load();
            var guest = new Remote(); yield return HostWithGuest(guest);
            var client = (NetClient)guest.Peer;
            yield return Until(() => run.Raid.Tick > 60, 12, guest, "the raid to run a second");
            client.RequestPause(true);
            yield return Until(() => game.RoomPaused && game.IsPaused, 6, guest, "the host's pause screen to open");
            Assert.AreEqual("GUEST", game.PausedByName);
            yield return Until(() => guest.Raid.Tick == run.Raid.Tick, 6, guest, "both on tick N");
            int n = run.Raid.Tick;
            float t = 0; while (t < 1.0f) { guest.Pump(); t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(n, run.Raid.Tick, "the host's raid stands still"); Assert.AreEqual(n, guest.Raid.Tick, "the guest's too");
            Assert.IsFalse(run.Feed.Stalled);
            game.SetPaused(false);   // the host's RESUME
            yield return Until(() => client.PauseState == PauseState.Resuming, 4, guest, "the guest's countdown");
            Assert.IsFalse(game.IsPaused, "the pause screen closes for the countdown");
            yield return Until(() => game.RoomPause == PauseState.Running && run.Raid.Tick > n + 30, 15, guest, "both to step on");
            yield return Until(() => guest.Raid.Tick >= run.Raid.Tick - 10 && guest.Raid.Tick > n + 30, 8, guest, "the guest to step on");
            var hh = game.Link.Host.HostHashes; int same = 0;
            foreach (var kv in guest.Hashes) if (hh.TryGetValue(kv.Key, out var h)) { Assert.AreEqual(h, kv.Value, "StateHash at tick " + kv.Key); same++; }
            Assert.GreaterOrEqual(same, 1, "hashes compared");
            game.SetPaused(true);   // the host's Esc
            yield return Until(() => client.PauseState == PauseState.Paused && client.PausedBy == 0, 6, guest, "the guest to stand on the host's pause");
            game.SetPaused(false);
        }

        // Both raids reach the Extract prompt's end on tick k (the same change on both machines keeps them in step).
        static void ExtractAt(Raid r, int k) { if (r.Tick == k) { r.Choosing = true; r.ChooseT = 0.001f; } }

        // kr0, 2026-11-07: "after finishing a raid and going back to the garage both players are basically disconnected; the lobby
        // should continue". Two raids in a row: extract, report, Continue to the co-op garage, back to the lobby, Ready, go again.
        [UnityTest]
        public IEnumerator Host_TwoRaidsInARow_TheLobbyContinuesAfterTheReport()
        {
            yield return Load();
            var guest = new Remote { EndRoomWithRaid = true }; yield return HostWithGuest(guest);
            var host = game.Link.Host; var client = (NetClient)guest.Peer;
            int k = run.Raid.Tick + 90;
            run.AfterNetStep = t => ExtractAt(run.Raid, k);
            guest.AfterStep = r => ExtractAt(r, k);
            yield return Until(() => run.Raid.State != RaidState.Playing && guest.Raid.State != RaidState.Playing, 6, guest, "both raids to extract");
            run.AfterNetStep = null; guest.AfterStep = null;
            Assert.AreEqual(run.Raid.Tick, guest.Raid.Tick, "the same end tick"); Assert.AreEqual(run.Raid.StateHash(), guest.Raid.StateHash());
            yield return Until(() => host.Phase == NetPhase.Lobby && client.Phase == NetPhase.Lobby, 3, guest, "both back in the lobby");
            yield return Until(() => game.Phase == Phase.Report, 4, guest, "the report");
            Assert.AreEqual(NetPhase.Lobby, host.Phase, "the room is still open on the report");
            game.ShowGarage();                                            // the report's Continue
            Assert.IsTrue(game.InCoop, "Continue leads to the co-op garage (TO METR0NIKS: the room's map)");
            game.ReturnToLobby();
            Assert.AreEqual(Phase.Lobby, game.Phase);
            yield return Until(() => client.Pilots.Count == 2, 3, guest, "the guest sees the lobby again");
            Assert.IsFalse(host.Pilots[0].Ready); Assert.IsFalse(host.Pilots[1].Ready, "Ready resets every raid");
            host.SetReady(true); client.SetReady(true);
            yield return Until(() => host.CanStart, 3, guest, "all ready");
            var firstGuestRaid = guest.Raid;
            Assert.IsTrue(host.RequestStart(), "two clicks: Ready, Start");
            yield return Until(() => game.Phase == Phase.Raid && run.NetLive && guest.Raid != firstGuestRaid, 6, guest, "the second raid");
            yield return Until(() => run.Raid.Tick > 200, 8, guest);
            int same = 0;
            foreach (var kv in guest.Hashes) if (host.HostHashes.TryGetValue(kv.Key, out var h)) { Assert.AreEqual(h, kv.Value, "StateHash at tick " + kv.Key); same++; }
            Assert.GreaterOrEqual(same, 2, "hashes compared in the second raid");
        }

        // G: the guest goes down in wave 1, the host holds the price, and at the clear the guest is back on both machines with equal hashes.
        // The same change lands on both raids on tick k (as ExtractAt does): the guest down, the host's wallet at 100, the wave emptied.
        static void DownAndClearAt(Raid r, int k)
        {
            if (r.Tick != k) return;
            r.Mechs[1].Dead = true; r.Mechs[1].Armor = 0; r.Mechs[0].Scrap = 100; r.Scraps.Clear(); r.Queue.Clear(); r.ClearEnemies();
        }

        // GDD-D152: no revive at wave clears. The guest goes down in wave 1 with the host holding the price; at the clear it stays down on
        // both machines, nobody pays, and the hashes stay equal. (The revive rule path itself is covered in EditMode: NetCoreTests, with the rule on.)
        [UnityTest]
        public IEnumerator Host_GuestDownInWave1_StaysDownAtTheClearOnBothMachines()
        {
            yield return Load();
            var guest = new Remote(); yield return HostWithGuest(guest);
            int k = Mathf.Max(run.Raid.Tick + 30, 90);                   // wave 1 is on (it begins at tick 60)
            run.AfterNetStep = t => DownAndClearAt(run.Raid, k);
            guest.AfterStep = r => DownAndClearAt(r, k);
            yield return Until(() => run.Raid.Tick > k + 30 && guest.Raid.Tick > k + 30, 6, guest, "both raids past the clear");
            run.AfterNetStep = null; guest.AfterStep = null;
            Assert.IsTrue(run.Raid.Mechs[1].Dead, "the host's machine sees the guest still down"); Assert.IsTrue(guest.Raid.Mechs[1].Dead, "so does the guest's");
            Assert.AreEqual(0, run.Raid.Stats.Total(0).ReviveSpent, "nobody paid");
            Assert.AreEqual(RaidState.Playing, run.Raid.State);
            var hh = game.Link.Host.HostHashes; int same = 0;
            foreach (var kv in guest.Hashes) if (kv.Key >= k && hh.TryGetValue(kv.Key, out var h)) { Assert.AreEqual(h, kv.Value, "StateHash at tick " + kv.Key); same++; }
            Assert.GreaterOrEqual(same, 1, "hashes compared after the clear");
            Assert.IsFalse(game.Link.Host.Log.Exists(l => l.StartsWith("Desync")), "no drift");
        }

        // If the partner leaves while I am on the report, Continue gives a toast and the solo garage.
        [UnityTest]
        public IEnumerator Host_PartnerLeavesOnTheReport_ToastAndTheSoloGarage()
        {
            yield return Load();
            var guest = new Remote { EndRoomWithRaid = true }; yield return HostWithGuest(guest);
            int k = run.Raid.Tick + 60;
            run.AfterNetStep = t => ExtractAt(run.Raid, k);
            guest.AfterStep = r => ExtractAt(r, k);
            yield return Until(() => game.Phase == Phase.Report && guest.Peer.Phase == NetPhase.Lobby, 8, guest, "the report");
            run.AfterNetStep = null; guest.AfterStep = null;
            guest.Peer.Leave();
            yield return Until(() => game.Link.Host.Pilots.Count == 1, 3, guest, "the host to see the guest leave");
            game.ShowGarage();
            Assert.IsFalse(game.InCoop, "the solo garage");
            Assert.IsNull(game.Link.Feed, "the room is closed");
            Assert.IsTrue(game.Link.Toasts.Items.Exists(t => t.Text.Contains("partner left")), "a toast says why");
        }

        [UnityTest]
        public IEnumerator Host_AbandonIsADeathAndThePartnerSeesHerLeave()
        {
            yield return Load();
            var guest = new Remote(); yield return HostWithGuest(guest);
            yield return Until(() => run.Raid.Tick > 60, 5, guest);
            int deaths = game.Campaign.Save.Records.Deaths;
            game.Abandon();
            Assert.AreEqual(deaths + 1, game.Campaign.Save.Records.Deaths, "leaving on purpose counts as a death (kr0-pending)");
            Assert.IsFalse(game.Campaign.Save.InRaid);
            yield return Until(() => guest.Peer.Phase == NetPhase.Ended, 3, guest);
            Assert.AreEqual(NetErr.HostLeft, guest.Peer.EndReason, "the partner is told the host left");
        }


        [UnityTest]
        public IEnumerator Guest_DropAndRejoin_RunnerFastForwardsToTheHostsHash()
        {
            yield return Load();
            var cfg = new NetConfig { Countdown = 0.3 };
            var ht = net.Host(); var host = new NetHost(ht, Now, cfg);
            var hostSide = new Remote { Peer = host };
            var hostPilot = new HlAutopilot(0); host.LocalSampler = () => hostSide.Raid != null ? hostPilot.Next(hostSide.Raid) : default;
            host.SetLocal("Host", 1, 5, Loadout.Starter());
            var ct = net.Client(ht);
            var client = new NetClient(ct, Now, "tok-rejoin", "Guest", cfg);
            game.Link.Adopt(client); game.OpenLobby(); game.PushPilot();
            yield return Until(() => client.Welcomed, 3, hostSide);
            host.SetReady(true); client.SetReady(true);
            yield return Until(() => host.CanStart, 3, hostSide);
            host.RequestStart();
            yield return Until(() => game.Phase == Phase.Raid && run.NetLive && hostSide.Raid != null, 6, hostSide);
            Assert.AreEqual(1, run.LocalIdx, "the guest drives slot 1"); run.Autopilot = true;      // both mechs fly themselves so the raid lasts
            yield return Until(() => run.Raid.Tick > 240, 10, hostSide);
            // the wire dies
            net.Drop(ct);
            yield return Until(() => client.Phase == NetPhase.Ended, 3, hostSide);
            Assert.AreEqual(NetErr.Dropped, client.EndReason);
            yield return Until(() => game.Link.CanRejoin, 3, hostSide, "Rejoin on offer");     // the Rejoin button is on offer
            yield return new WaitForSeconds(1.5f);                         // the host runs on without them
            // back with the same token
            var again = new NetClient(net.Client(ht), Now, "tok-rejoin", "Guest", cfg);
            game.Link.Adopt(again);
            int hostTickAtRejoin = hostSide.Raid.Tick;
            yield return Until(() => again.Welcomed && run.NetLive && run.Feed == (INetFeed)again, 4, hostSide, "the rejoin to be welcomed and the runner to switch feeds");
            yield return Until(() => run.Raid.Tick >= hostTickAtRejoin && run.SyncProgress >= 1f, 12, hostSide, "the fast-forward to catch up to tick " + hostTickAtRejoin);
            yield return Until(() => run.Raid.Tick > hostTickAtRejoin + 130, 6, hostSide);
            Assert.IsTrue(run.Log.Ticks > 0);
            var replay = run.Log.Replay(props: run.Raid.Propaganda);   // the runner's raid carries the propaganda list (GDD-D135)
            Assert.AreEqual(run.Raid.Tick, replay.Tick);
            Assert.AreEqual(run.Raid.StateHash(), replay.StateHash(), "the fast-forwarded raid equals a replay of its input log");
            Assert.IsFalse(host.Log.Exists(l => l.StartsWith("Desync")), "no drift reported after the rejoin");
            Assert.IsTrue(host.Pilots[1].Connected);
        }

        [UnityTest]
        public IEnumerator Guest_HostVanishes_NotDeadBanksNothingAndInRaidClears()
        {
            yield return Load();
            var cfg = new NetConfig { Countdown = 0.3 };
            var ht = net.Host(); var host = new NetHost(ht, Now, cfg); var hostSide = new Remote { Peer = host };
            var hostPilot = new HlAutopilot(0); host.LocalSampler = () => hostSide.Raid != null ? hostPilot.Next(hostSide.Raid) : default;
            host.SetLocal("Host", 1, 5, Loadout.Starter());
            var client = new NetClient(net.Client(ht), Now, "tok-h", "Guest", cfg);
            game.Link.Adopt(client); game.OpenLobby(); game.PushPilot();
            yield return Until(() => client.Welcomed, 3, hostSide);
            host.SetReady(true); client.SetReady(true);
            yield return Until(() => host.CanStart, 3, hostSide);
            host.RequestStart();
            yield return Until(() => game.Phase == Phase.Raid && run.NetLive, 6, hostSide);
            yield return Until(() => run.Raid.Tick > 120, 6, hostSide);
            int bank = game.Campaign.Save.Bank, deaths = game.Campaign.Save.Records.Deaths, level = game.Campaign.Save.Level;
            host.Leave();
            yield return Until(() => game.Phase == Phase.Garage, 4, hostSide);
            Assert.IsFalse(game.Campaign.Save.InRaid, "the in-raid mark clears, so the next launch does not call it a death");
            Assert.AreEqual(bank, game.Campaign.Save.Bank); Assert.AreEqual(deaths, game.Campaign.Save.Records.Deaths, "not counted dead");
            Assert.AreEqual(level, game.Campaign.Save.Level);
            Assert.IsFalse(run.NetLive);
        }

        [UnityTest]
        public IEnumerator Solo_DropInStillWorksWithoutAnyNetwork()
        {
            yield return Load();
            game.ShowGarage(); game.DropIn();
            yield return null;
            Assert.AreEqual(Phase.Raid, game.Phase); Assert.IsFalse(run.NetLive); Assert.AreEqual(1, run.Raid.Mechs.Count);
            int t0 = run.Raid.Tick; run.StepTicks(30);
            Assert.AreEqual(t0 + 30, run.Raid.Tick);
        }

        [Test]
        public void Hud_TheGuestIsCyanAndTheHostOrange()
        {
            var cyan = Hardlight.Runtime.Ui.PartnerCard.SlotColour(1); Assert.Less(cyan.r, 0.4f); Assert.Greater(cyan.b, 0.6f); Assert.Greater(cyan.g, 0.6f);   // P2 is cyan
            var orange = Hardlight.Runtime.Ui.PartnerCard.SlotColour(0); Assert.Greater(orange.r, 0.8f); Assert.Less(orange.b, 0.4f);   // P1 is orange
        }
    }
}
