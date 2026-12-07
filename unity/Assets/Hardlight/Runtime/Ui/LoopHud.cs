using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The M2 additions to the raid HUD: pod markers with their
    // countdown (on screen only: off screen the pod is HlPodFx's edge arrow alone, quiet beacons rec 2) and the breather strip naming the next wave. The Extract prompt at 100%
    // (GDD-D102) is HlHud's UPLINK READY strip now; the ZONE CHARGED card is gone.
    public sealed class LoopHud : MonoBehaviour
    {
        /// A pod tag's label: the shout font at 32 (about 21 px at 720; it was the letter font at 26, 17 px at 720, release pass 2026-11-18).
        public const int PodLabelSize = 32;
        HlGame game; HlRunner run;
        Text strip;
        RectTransform markers;
        readonly List<(Image img, Text t)> pods = new List<(Image, Text)>();
        // What each text shows now, as a key: a string is built and set only when its key changes (as HlHud does), not every frame.
        readonly List<long> podKeys = new List<long>();
        long stripKey = -2;

        public static LoopHud Create(HlGame g, HlRunner r)
        {
            var c = HlUi.Canvas("HlLoopHud", 12); if (g != null) c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<LoopHud>(); s.game = g; s.run = r; s.Build(); return s;
        }

        /// The in-raid Settings modal is open: this canvas (the strip, the pod tags) hides with the HUD (U2).
        public void SetModal(bool on) { var c = GetComponent<Canvas>(); if (c.enabled == on) c.enabled = !on; }

        readonly System.Collections.Generic.List<Vector2> placedTags = new System.Collections.Generic.List<Vector2>();
        readonly List<Vector2> tagAt = new List<Vector2>(2); readonly int[] tagPod = new int[2], tagGroup = new int[2];

        void Build()
        {
            var root = HlUi.Node(transform, "Loop");
            strip = HlUi.Label(root, "", 36, HlUi.Paper, new Vector2(0, 360), new Vector2(1400, 60), TextAnchor.MiddleCenter, false, 2f);
            markers = HlUi.Node(root, "Pods");
        }

        /// How many pods get an on-screen tag: the nearest one (kr0 2026-11-23, 1fd59c3a: "a lot of noise").
        public const int TaggedPods = 1;

        /// kr0 report 3a767c25: a pod's tag hides while a building stands between the lens and the pod (EnemyCover's centre, top and side rays on the
        /// drum, 2.4 m tall), unless Netsight vision is on: only vision sees through walls.
        public static bool PodBehindWall(Raid r, Vector3 lens, Pod o)
        {
            if (Dressing.HlNetsightVision.On || r == null || r.District == null) return false;
            return EnemyCover.Hidden(r.District.Grid, lens, o.X, o.Y + 1.2f, o.Z, 1f, 1.2f, false);
        }

        /// The breather strip (WAVE n IN s: ...) shows between waves 1 and the last, once the WAVE n CLEARED toast is down (any other toast leaves it up): N7 (verifier pass 2: "WAVE 2 IN 1"
        /// drew over "WAVE 1 CLEARED"), one line at a time in that band.
        public static bool BreatherShows(int wave, int waves, float breather, bool toastUp) => breather > 0 && wave > 0 && wave < waves && !toastUp;
        /// GDD-D211 (S4): only a raid that counts its waves has the strip (the old one-wave Uplink rules). An Uplink raid with splice responses has
        /// no counter (it drew WAVE 1 IN 1 in its first second) and a Liberation's waves are its segments, called by a toast (it overlapped the line).
        public static bool BreatherShows(Raid r, bool toastUp) => ObjectiveStrip.CountedWaves(r) && BreatherShows(r.Wave, r.Rules.Waves.Length, r.Breather, toastUp);

        /// The breather strip's centre, up from the canvas middle: its home (y 360), or under the toast while any toast is up (QA U1: WAVE 4 IN 5 drew over OVERHEATED: GUNS LOCKED).
        public const float StripHomeY = 360f, StripH = 60f;
        public static float StripY(bool toastUp, float canvasH) => toastUp ? canvasH * 0.5f - (HlHud.ToastY(false) + HlHud.ToastH * 0.5f + 4f + StripH * 0.5f) : StripHomeY;

        void Update()
        {
            var r = run.Raid; if (r == null || game.Campaign == null) return;
            var m = r.Mechs[Mathf.Clamp(run.LocalIdx, 0, r.Mechs.Count - 1)];   // my own mech (review 2026-11-07)
            bool street = run.Hud != null ? run.Hud.StreetShown : HlHud.StreetVisible(m);   // the HUD's own map view, not the sim's later InMap (review S2 S4)

            // breather strip: what the next wave brings
            if (BreatherShows(r, run.Hud != null && run.Hud.ClearedToastUp))
            {
                WaveTable.Counts(r.Rules, r.Wave + 1, r.LevelNo, r.Plan, out int d, out int w, out int e);
                long sk = ((((r.Wave * 4096L + d) * 4096 + w) * 4096 + e) * 4096) + (long)System.Math.Round(r.Breather, System.MidpointRounding.AwayFromZero);
                if (sk != stripKey) { stripKey = sk; strip.text = $"WAVE {r.Wave + 1} IN {r.Breather:0}: {d} drone{(d == 1 ? "" : "s")}, {w + e} walker{(w + e == 1 ? "" : "s")}{(e > 0 ? " (an Elite)" : "")}"; }
            }
            else if (stripKey != -1) { stripKey = -1; strip.text = ""; }
            { float sy = StripY(run.Hud != null && run.Hud.ToastUp, ((RectTransform)transform).rect.size.y); var sr = strip.rectTransform; if (!Mathf.Approximately(sr.anchoredPosition.y, sy)) sr.anchoredPosition = new Vector2(0f, sy); }

            // pods (the Netsight map carries its own labels, so the street tags go while it is open: one label per pod, QA UX-2)
            markers.gameObject.SetActive(street);
            int k = 0; var cam = run.Cam; var size = ((RectTransform)transform).rect.size; placedTags.Clear();
            // kr0 2026-11-23 (web feedback 1fd59c3a): only the nearest pod is tagged, the rest were noise on the mech
            // look 6: only the nearest pod is tagged (it was two), and a tag fades out near the mech (under 6 m) or over the middle of the screen
            int n1 = -1, n2 = -1; float d1 = float.MaxValue, d2 = float.MaxValue;
            for (int pi = 0; pi < r.Pods.Count; pi++)
            {
                var po = r.Pods[pi]; float dd = (po.X - m.X) * (po.X - m.X) + (po.Z - m.Z) * (po.Z - m.Z);
                if (dd < d1) { n2 = n1; d2 = d1; n1 = pi; d1 = dd; } else if (dd < d2) { n2 = pi; d2 = dd; }
            }
            // quiet beacons rec 2: a tag only while the pod is on screen (Feel.PodWatch.OnScreen, the test HlPodFx's arrows use the other way round);
            // two tags closer than 80 px merge into one 2 PODS; tags stay out of the HUD's beat band (HlHud.BeatBand)
            tagAt.Clear(); int tn = 0;
            for (int nn = 0; nn < TaggedPods; nn++)
            {
                int pi = nn == 0 ? n1 : n2;
                if (pi < 0) continue;
                var o = r.Pods[pi];
                var sp = cam.WorldToScreenPoint(new Vector3(o.X, o.Y + 3, o.Z));
                if (!Feel.PodWatch.OnScreen(sp, Screen.width, Screen.height)) continue;
                if (PodBehindWall(r, cam.transform.position, o)) continue;   // kr0 report 3a767c25: only Netsight vision sees a pod through a building
                tagAt.Add(new Vector2(sp.x, sp.y)); tagPod[tn++] = pi;
            }
            Feel.PodWatch.Group(tagAt, Screen.height, tagGroup);
            Rect keep = run.Hud != null ? run.Hud.BeatBand : default;
            for (int ti = 0; ti < tn; ti++)
            {
                if (tagGroup[ti] != ti) continue;
                int count = 0; bool mixed = false;
                for (int tj = ti; tj < tn; tj++) if (tagGroup[tj] == ti) { count++; if (r.Pods[tagPod[tj]].Type != r.Pods[tagPod[ti]].Type) mixed = true; }
                var o = r.Pods[tagPod[ti]];
                if (k >= pods.Count)
                {
                    var img = HlUi.Img(markers, "Pod", HlUi.Ring, PInk.Cyan, Vector2.zero, new Vector2(54, 54), new Vector2(0.5f, 0.5f));
                    var t = HlUi.Label(img.rectTransform, "", PodLabelSize, HlUi.Paper, new Vector2(0, -46), new Vector2(420, 40), TextAnchor.MiddleCenter, true, 2f);   // GDD-D270: wide enough for FIELD REPAIR +40%; release pass: the shout font, readable at 720
                    pods.Add((img, t)); podKeys.Add(-1);
                }
                int slot = k++;
                var (im, tx) = pods[slot];
                im.gameObject.SetActive(true);
                im.color = Feel.PodWatch.GroupColour(mixed, o.Type);
                var at = tagAt[ti];
                Vector2 pos = new Vector2((at.x / Mathf.Max(1, Screen.width) - 0.5f) * size.x, (at.y / Mathf.Max(1, Screen.height) - 0.5f) * size.y);
                pos.y = Mathf.Max(pos.y, -size.y * 0.5f + 330f);   // the tag and its label stay above the hand cards and the Bandwidth line (QA 2026-11-03)
                pos = PodTagLayout.Resolve(pos, size, -size.y * 0.5f + 330f, placedTags, keep); placedTags.Add(pos);   // off the beat band and the other tag (QA run 3, UX-4)
                im.rectTransform.anchoredPosition = pos;
                float fade = Mathf.InverseLerp(6f, 12f, Mathf.Sqrt((o.X - m.X) * (o.X - m.X) + (o.Z - m.Z) * (o.Z - m.Z)));
                if (pos.magnitude < 120f) fade = Mathf.Min(fade, 0.2f);
                var ic = im.color; ic.a = Mathf.Lerp(0.15f, 1f, fade); im.color = ic;
                var tc = count > 1 ? (Color)HlUi.Paper : Feel.HlPodFx.Tint(o.Type); tc.a = fade; tx.color = tc;   // GDD-D270: the label in its pod's colour (SailOut)
                long pk = count > 1 ? -10 - count : ((o.Type == PodType.Repair ? 1L : 0L) * 2 + (o.Landed ? 1L : 0L)) * 100000 + (o.Landed ? 0L : (long)System.Math.Round(o.T * 10.0, System.MidpointRounding.AwayFromZero));
                if (pk != podKeys[slot])
                {
                    podKeys[slot] = pk;
                    string kind = Feel.PodWatch.Kind(o.Type);
                    tx.text = count > 1 ? count + " PODS" : o.Landed ? Feel.PodWatch.Landed(o.Type, r.Rules.PodHeal, r.Rules.OverclockTime) : $"{kind} {o.T:0.0}";
                }
            }
            for (int i = k; i < pods.Count; i++) pods[i].img.gameObject.SetActive(false);
        }
    }
}
