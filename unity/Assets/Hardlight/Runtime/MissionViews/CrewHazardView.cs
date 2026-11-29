using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Mission
{
    // GDD-D206 (plan design/plans/2026-11-25-shootable-hazards.md section 6): the crew hazards of an Uplink or a Sabotage raid. It builds the same
    // ConvoyHazardTells the Convoy uses (ConvoyView keeps its own) once the raid has records and no truck, feeds it the sim's events and ticks it;
    // and it says the Krew's lure line (CommsBeat.HazardLure, GF-10) the first time two or more enemies stand in an armed hazard's area, once a raid,
    // and on this device once per district and mission kind (First Light's Uplink, op 2's Uplink and Sabotage). Views only (TDD-D16).
    // Created by HlFeel; runner and feel may be null (EditMode tests): then Bind, OnSim and Tick take the raid.
    public sealed class CrewHazardView : MonoBehaviour
    {
        HlRunner runner; HlFeel feel;
        Raid bound; Transform world;
        ConvoyHazardTells tells;
        readonly Dictionary<long, Material> mats = new Dictionary<long, Material>();
        readonly HazardLureWatch lure = new HazardLureWatch();
        float lureT;
        public const float LureEvery = 0.25f;

        public ConvoyHazardTells Tells => tells;
        /// The lure line was due this raid (said, or would have been with words for it).
        public bool LureDue { get; private set; }

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r; feel = f;
            if (runner != null) runner.SimEvent += OnRunnerEvent;
        }

        void OnRunnerEvent(HlEvent e) => OnSim(e, runner != null ? runner.Raid : null);

        void OnDestroy()
        {
            if (runner != null) runner.SimEvent -= OnRunnerEvent;
            Clear();
        }

        /// A raid this view draws: not a Convoy (ConvoyView draws those), with crew hazard records.
        public static bool Active(Raid r) => r != null && r.Spec.Kind != RaidKind.Convoy && r.Truck == null && r.Hazards.Count > 0;

        void Update()
        {
            var raid = runner != null ? runner.Raid : null;
            Tick(Time.unscaledDeltaTime, raid, runner != null ? runner.LocalIdx : 0);
        }

        public void Bind(Raid raid)
        {
            Clear(); bound = raid; LureDue = false; lureT = 0f;
            if (!Active(raid)) return;
            world = new GameObject("crew hazards").transform; world.SetParent(transform, false);
            tells = ConvoyHazardTells.Build(world, raid, Mat, feel, runner);
        }

        void Clear()
        {
            tells?.Destroy(); tells = null;
            if (world != null) { Kill(world.gameObject); world = null; }
            foreach (var m in mats.Values) Kill(m); mats.Clear();
        }

        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        Material Mat(Color c, bool glow = false)
        {
            long key = ((long)Mathf.RoundToInt(c.r * 255) << 24) | ((long)Mathf.RoundToInt(c.g * 255) << 16) | ((long)Mathf.RoundToInt(c.b * 255) << 8) | (long)Mathf.RoundToInt(c.a * 255);
            if (glow) key |= 1L << 40;
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(glow ? PInk.Glow(c, 1.6f) : PInk.Mat(c)); m.name = "crew hazard " + (glow ? "glow " : "") + ColorUtility.ToHtmlStringRGB(c);
            mats[key] = m; return m;
        }

        public void OnSim(in HlEvent e, Raid raid)
        {
            if (!ReferenceEquals(raid, bound) || (tells == null && Active(raid))) Bind(raid);
            tells?.OnSim(e, raid);
        }

        public void Tick(float dt, Raid raid, int local)
        {
            if (!ReferenceEquals(raid, bound) || (tells == null && Active(raid))) Bind(raid);
            if (tells == null) return;
            var lm = raid.Mechs.Count > 0 ? raid.Mechs[Mathf.Clamp(local, 0, raid.Mechs.Count - 1)] : null;
            if (runner == null) tells.Local = local;
            tells.Tick(dt, raid, lm, runner != null ? runner.Cam : null, FeelSettings.Reduced);
            lureT -= dt;
            if (lureT > 0f) return;
            lureT = LureEvery;
            if (lure.Step(raid)) { LureDue = true; SayLure(raid); }
        }

        // The device-level gate: once per district and mission kind (the seen-tips set, so a tips reset plays it again); none in tests (no runner).
        void SayLure(Raid raid)
        {
            var comms = runner != null && runner.Hud != null ? runner.Hud.Comms : null;
            if (comms == null || comms.Queue.Lines(CommsBeat.HazardLure) == null) return;
            var id = SeenId(raid);
            if (TipSettings.Seen(id)) return;
            TipSettings.MarkSeen(id);
            comms.Queue.Push(CommsBeat.HazardLure, FeelSettings.Reduced);
        }

        public static string SeenId(Raid raid) => "hazard-lure-" + raid.Spec.Profile.ToString().ToLowerInvariant() + "-" + raid.Spec.Kind.ToString().ToLowerInvariant();
    }
}
