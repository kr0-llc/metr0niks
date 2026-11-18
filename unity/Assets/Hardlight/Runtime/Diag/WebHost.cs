using Hardlight.Sim;
using Hardlight.Web;
using UnityEngine;

namespace Hardlight.Runtime.Diag
{
    // The game side of the web telemetry (TDD-D44). On the WebGL player only (HlWeb.Enabled): sends session_start once per page load,
    // raid_start and raid_end events, and one RaidRecorder JSON per raid. It reads the runner and the Raid and never changes a rule.
    // A raid with dev switches or a co-op dev input sends nothing. Off the web the component turns itself off.
    public sealed class WebHost : MonoBehaviour
    {
        static bool sessionSent;
        HlRunner hooked;
        Raid tracked; RaidRecorder rec; bool finished; int endFrames;

        void Awake() { if (!HlWeb.Enabled) enabled = false; }
        void OnDisable() { Unhook(); }

        void Update()
        {
            var run = HlRunner.Instance;
            if (run == null) return;
            if (hooked != run) { Unhook(); hooked = run; run.SimEvent += OnEvent; }
            if (!sessionSent) { sessionSent = true; HlWeb.PostEvent("session_start"); }

            var game = run.Game;
            var cur = game != null && game.Phase == Phase.Raid ? run.Raid : null;
            if (tracked != null && cur != tracked)
            {
                if (IsResync(tracked, cur, run.NetLive, finished)) { tracked = cur; rec = NewRecorder(cur); endFrames = 0; }   // a co-op resync rebuilt the Raid: the same raid goes on
                else { Finish(); tracked = null; rec = null; }
            }   // the phase left Raid, or a new raid was built
            if (tracked == null && cur != null) Begin(cur);
            if (tracked == null || finished) return;
            rec.Step();
            if (tracked.State != RaidState.Playing && ++endFrames >= 3) Finish();   // a few frames, so the closing events (Extracted, RaidLost) are in
        }

        /// A co-op resync or rejoin builds a new Raid object for the raid that is already running (same seed, same level, not yet finished).
        public static bool IsResync(Raid old, Raid cur, bool netLive, bool oldFinished) =>
            netLive && cur != null && old != null && !oldFinished && cur.Seed == old.Seed && cur.LevelNo == old.LevelNo;

        static RaidRecorder NewRecorder(Raid raid) => new RaidRecorder(raid, HlTune.Seed, Hardlight.Netplay.HlBuild.Id, HlWeb.Uid);   // HlRunner.BuildRaid builds every solo district on HlTune.Seed

        void Begin(Raid raid) { tracked = raid; finished = false; endFrames = 0; rec = NewRecorder(raid); }

        static bool Dev(Raid r) => r.Dev.Any || r.Dev.Used;
        static void Context(HlJson j, Raid r) { j.Prop("level", r.LevelNo).Prop("raidSeed", r.Seed).Prop("kind", r.Spec.Kind.ToString().ToLowerInvariant()); }

        // Once per raid: extracted or lost by the raid's state, else quit (the pilot left the raid, Abandon or the title).
        void Finish()
        {
            if (tracked == null || finished) return;
            finished = true;
            Send(tracked, rec);
        }

        /// raid_start, raid_end and the telemetry file, all at the end, so a raid that turned a dev switch on at any point sends none of the three.
        public static bool Send(Raid raid, RaidRecorder recorder)
        {
            if (Dev(raid)) return false;
            string outcome = raid.State == RaidState.Extracted ? "extracted" : raid.State == RaidState.Lost ? "lost" : "quit";
            HlWeb.PostEvent("raid_start", j => Context(j, raid));
            HlWeb.PostEvent("raid_end", j => { Context(j, raid); j.Prop("outcome", outcome).Prop("seconds", raid.Tick / 60.0, 1); });
            HlWeb.PostRaid(recorder.Build(outcome));
            return true;
        }

        void OnEvent(HlEvent e) { if (rec != null && !finished) rec.OnEvent(e); }

        void Unhook() { if (hooked != null) hooked.SimEvent -= OnEvent; hooked = null; }
    }
}
