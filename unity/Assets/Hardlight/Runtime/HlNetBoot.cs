using System;
using System.Collections.Generic;
using Hardlight.Netplay;
using Hardlight.Sim;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Runtime
{
    // Launch flags for tests, the smoke run and the web link (plan 3 and 6). Nothing here runs unless a flag or a ?join=
    // is present, so a player who just starts the game sees the title screen as ever.
    //   -hlhost            host online and wait             -hlhostlan         host on the LAN (port 7777)
    //   -hlport N          the LAN port for -hlhostlan and -hlip (default 7777), so parallel test runs on one PC cannot cross-join
    //   -hljoin CODE       join online (a whole invite works)   -hlip 192.168.1.5   join on the LAN
    //   -autopilot         the local mech flies itself     -hlplayers N       the host starts when N pilots are ready (default 2)
    //   -autopilot and -hlpreflight runs are muted unless -audio is also passed (AudioGate)
    //   -hlsavedir DIR     keep the save in DIR (never kr0's file)   -name NAME  pilot name   -profile NAME  service profile
    //   -hlcodefile PATH   the host writes its room code here    -shot PATH -shotafter S   one screenshot    -quitafter S
    //   -hlmap             once in the room, open its shared city map instead of readying (GDD-D232; two-client checks)
    // It logs "HLNET ..." lines the smoke script reads: state of the raid at ticks 600, 1800, 3600 and why a session ended.
    public sealed class HlNetBoot : MonoBehaviour
    {
        public sealed class Args
        {
            public bool Host, HostLan, Autopilot, Solo, Map, FromUrl; public string Join = "", Ip = "", SaveDir = "", Name = "", Profile = "", CodeFile = "", Shot = "";
            public int Players = 2; public float ShotAfter = 20, QuitAfter; public ushort Port = NetSession.DefaultPort;
            public bool Any => Host || HostLan || Join.Length > 0 || Ip.Length > 0;
        }

        static Args cached;
        public static Args Parse(IList<string> a, string url = null)
        {
            var r = new Args();
            string Next(int i) => i + 1 < a.Count ? a[i + 1] : "";
            for (int i = 0; i < a.Count; i++)
            {
                switch (a[i].ToLowerInvariant())
                {
                    case "-hlhost": r.Host = true; break;
                    case "-hlhostlan": r.HostLan = true; break;
                    case "-hljoin": r.Join = Next(i); i++; break;
                    case "-hlip": r.Ip = Next(i); i++; break;
                    case "-hlsolo": r.Solo = true; break;      // a single-player raid, for the build smoke test
                    case "-hlmap": r.Map = true; break;        // the shared city map, not READY (slice D)
                    case "-autopilot": r.Autopilot = true; break;
                    case "-hlplayers": int.TryParse(Next(i), out r.Players); i++; break;
                    case "-hlport": if (ushort.TryParse(Next(i), out var port) && port > 0) r.Port = port; i++; break;
                    case "-hlsavedir": r.SaveDir = Next(i); i++; break;
                    case "-name": r.Name = Next(i); i++; break;
                    case "-profile": r.Profile = Next(i); i++; break;
                    case "-hlcodefile": r.CodeFile = Next(i); i++; break;
                    case "-shot": r.Shot = Next(i); i++; break;
                    case "-shotafter": float.TryParse(Next(i), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out r.ShotAfter); i++; break;
                    case "-quitafter": float.TryParse(Next(i), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out r.QuitAfter); i++; break;
                }
            }
            // WebGL: ?join=K7MP3Q in the page address
            if (!string.IsNullOrEmpty(url) && r.Join.Length == 0)
            {
                int q = url.IndexOf('?');
                if (q >= 0) foreach (var part in url.Substring(q + 1).Split('&'))
                    {
                        int eq = part.IndexOf('=');
                        if (eq > 0 && part.Substring(0, eq).Equals("join", StringComparison.OrdinalIgnoreCase)) { r.Join = Uri.UnescapeDataString(part.Substring(eq + 1)); r.FromUrl = r.Join.Length > 0; }
                    }
            }
            return r;
        }

        // Before the scene loads, so HlGame.Start already sees the temporary save folder.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Early()
        {
            try
            {
                cached = Parse(Environment.GetCommandLineArgs(), Application.absoluteURL);
                if (cached.SaveDir.Length > 0) HlGame.SaveDirOverride = cached.SaveDir;
            }
            catch (Exception e) { Debug.LogWarning("[Hardlight.Net] launch flags: " + e.Message); }
        }

        HlGame game; HlRunner run; Args a; float t; bool started, shot, readyDone, startDone, endLogged, codeWritten; int lastLogged;

        public static void Attach(HlGame g, HlRunner r)
        {
            var a = cached ?? Parse(Environment.GetCommandLineArgs(), Application.absoluteURL);
            if (!a.Any && !a.Solo && a.QuitAfter <= 0 && a.Shot.Length == 0 && !a.Autopilot) return;
            var b = g.gameObject.AddComponent<HlNetBoot>(); b.game = g; b.run = r; b.a = a;
        }

        void Start()
        {
            if (PlayerPrefs.HasKey("hl.name")) PlayerPrefs.DeleteKey("hl.name");   // QA U4: an old -name run's stored name; the flag is per process now
            if (a.Name.Length > 0) HlGame.NameOverride = a.Name;
            if (a.Autopilot) run.Autopilot = true;
            if (game.Link != null && a.Profile.Length > 0) game.Link.SetProfile(a.Profile);
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            var link = game.Link;
            if (!started && a.Solo && t > 2f)
            {
                started = true; if (game.Campaign == null) game.NewCampaign(); game.DropIn();
                Debug.Log("HLNET solo raid started");
            }
            if (a.Solo && game.Phase == Phase.Raid && run.Raid != null && run.Raid.Tick >= soloNext) { soloNext = run.Raid.Tick + 600; Debug.Log($"HLNET solo tick={run.Raid.Tick} wave={run.Raid.Wave} hash={run.Raid.StateHash()}"); }
            if (!started && t > 2f && link != null && a.FromUrl && !HlGame.CoopOpen(game.Campaign))
            {
                started = true; game.Toast = HlGame.CoopLinkHeldNote; game.ShowTitle();   // GDD-D249: an invite link waits for the onboarding like CO-OP
                Debug.Log("HLNET join link held: the onboarding is not done");
            }
            if (!started && t > 2f && link != null)
            {
                started = true;
                if (game.Campaign == null) game.NewCampaign();
                game.OpenLobby();
                if (a.Host) link.HostOnline(); else if (a.HostLan) link.HostLan(a.Port);
                else if (a.Join.Length > 0) link.JoinOnline(a.Join); else if (a.Ip.Length > 0) link.JoinLan(a.Ip, a.Port);
            }
            if (started && link != null) Drive(link);
            if (a.Shot.Length > 0 && !shot && t > a.ShotAfter) { shot = true; ScreenCapture.CaptureScreenshot(a.Shot); }
            if (a.QuitAfter > 0 && t > a.QuitAfter) { Debug.Log("HLNET quit"); Application.Quit(); }
        }

        // Logged from inside the step loop so a copy that steps several ticks a frame still logs every 600th tick.
        void LogState(int tick)
        {
            if (tick % 600 != 0 || tick <= lastLogged || !run.NetLive) return;
            lastLogged = tick;
            var m = run.Raid.Mechs[run.LocalIdx];
            Debug.Log($"HLNET state tick={tick} hash={run.Raid.StateHash()} slot={run.LocalIdx} mechs={run.Raid.Mechs.Count} x={m.X:0.0} z={m.Z:0.0} wave={run.Raid.Wave} scrap={m.Scrap} delay={game.Link.Feed?.DelayTicks}");
        }

        int soloNext;
        void Drive(NetLink link)
        {
            if (link.Flow != null && link.Flow.State == FlowState.Failed && !endLogged) { endLogged = true; Debug.Log("HLNET failed " + link.Flow.Error + " " + link.Flow.ErrorText); }
            if (link.Host != null && !codeWritten && a.CodeFile.Length > 0 && !string.IsNullOrEmpty(link.Session.Code))
            {
                codeWritten = true; try { System.IO.File.WriteAllText(a.CodeFile, link.Session.Code); } catch (Exception) { }
                Debug.Log("HLNET hosting code=" + link.Session.Code);
            }
            var feed = link.Feed;
            if (feed != null && feed.Phase == NetPhase.Lobby && game.Phase == Phase.Lobby && (link.Host != null || (link.Client != null && link.Client.Welcomed)))
            {
                if (!readyDone && a.Map) { readyDone = true; game.OpenCoopMap(); Debug.Log("HLNET on the shared map as slot " + feed.LocalSlot); return; }
                if (!readyDone) { readyDone = true; game.LobbyStarts = true; game.PushPilot(); if (link.Host != null) link.Host.SetReady(true); else link.Client.SetReady(true); Debug.Log("HLNET in the lobby as slot " + feed.LocalSlot); }
                if (link.Host != null && !startDone && link.Host.Pilots.Count >= a.Players && link.Host.CanStart) { startDone = true; link.Host.RequestStart(); Debug.Log("HLNET countdown"); }
            }
            if (feed != null && game.Phase == Phase.Raid && run.NetLive && run.AfterNetStep == null) run.AfterNetStep = LogState;
            if (feed != null && feed.Phase == NetPhase.Ended && !endLogged) { endLogged = true; Debug.Log("HLNET ended " + feed.EndReason); }
        }
    }
}
