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
            public void Pump()
            {
                Peer.Pump();
                if (Peer.TakeSetup(out var s)) { Raid = s.Build(); Hashes.Clear(); }
                if (Raid == null) return;
                while (Peer.TryNextFrame(out var f))
                {
                    Raid.Step(f); Raid.Events.Clear();
                    Peer.AfterStep(Raid.Tick, () => { var h = Raid.StateHash(); Hashes[Raid.Tick] = h; return h; });
                }
            }
        }

        IEnumerator Load()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-netplay-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/HardlightRaid.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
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
            var replay = run.Log.Replay();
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
