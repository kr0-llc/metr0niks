using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The M2 additions to the raid HUD: the condition as a small tag in the vitals panel's header (UI build S2), a contract strip that shows
    // for 3 s at each step (GDD-D86: the full contract card lives in the pause; level and seed moved there too), pod markers with their
    // countdown (on screen only: off screen the pod is HlPodFx's edge arrow alone, quiet beacons rec 2) and the breather strip naming the next wave. The Extract prompt at 100%
    // (GDD-D102) is HlHud's UPLINK READY strip now; the ZONE CHARGED card is gone.
    public sealed class LoopHud : MonoBehaviour
    {
        /// A pod tag's label: the shout font at 32 (about 21 px at 720; it was the letter font at 26, 17 px at 720, release pass 2026-11-18).
        public const int PodLabelSize = 32;
        HlGame game; HlRunner run;
        Text chip, strip;
        public Text ContractStrip { get; private set; }          // top centre, shown for StripTime after a contract step (the juicer pops it)
        public Image Chip { get; private set; }
        public float StripLeft { get; private set; }
        public const float StripTime = 3f;
        Image stripBack;
        RectTransform markers;
        bool? chipCoop; string chipFor;
        readonly List<(Image img, Text t)> pods = new List<(Image, Text)>();
        // What each text shows now, as a key: a string is built and set only when its key changes (as HlHud does), not every frame.
        readonly List<long> podKeys = new List<long>();
        long stripKey = -2;

        public static LoopHud Create(HlGame g, HlRunner r)
        {
            var c = HlUi.Canvas("HlLoopHud", 12); if (g != null) c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<LoopHud>(); s.game = g; s.run = r; s.Build(); if (s.isActiveAndEnabled) s.Listen(true); return s;   // OnEnable ran before run was set
        }

        /// The in-raid Settings modal is open: this canvas (the chip, the strip, the pod tags) hides with the HUD (U2).
        public void SetModal(bool on) { var c = GetComponent<Canvas>(); if (c.enabled == on) c.enabled = !on; }

        readonly System.Collections.Generic.List<Vector2> placedTags = new System.Collections.Generic.List<Vector2>();
        readonly List<Vector2> tagAt = new List<Vector2>(2); readonly int[] tagPod = new int[2], tagGroup = new int[2];

        void Build()
        {
            var root = HlUi.Node(transform, "Loop");
            // the condition as a small tag under the HUD's cast list (UI S4)
            Chip = HlUi.Img(root, "ConditionChip", HlUi.Panel, HlUi.Note, ChipAt(false), new Vector2(200, ChipH), new Vector2(0, 1));
            chip = HlUi.Label(Chip.transform, "", 22, HlUi.Dark, Vector2.zero, new Vector2(400, ChipH), TextAnchor.MiddleCenter);
            chip.horizontalOverflow = HorizontalWrapMode.Overflow;
            // the contract strip: top centre, only when the contract moves
            stripBack = HlUi.Img(root, "ContractStrip", HlUi.Panel, HlUi.Paper, new Vector2(0, -100), new Vector2(900, 64), new Vector2(0.5f, 1));   // under the WAVE counter (top centre, to y -91), not over it (QA UX-3)
            ContractStrip = HlUi.Label(stripBack.transform, "", 32, HlUi.Ink0, Vector2.zero, new Vector2(860, 60), TextAnchor.MiddleCenter);
            stripBack.gameObject.SetActive(false);
            strip = HlUi.Label(root, "", 36, HlUi.Paper, new Vector2(0, 360), new Vector2(1400, 60), TextAnchor.MiddleCenter, false, 2f);
            markers = HlUi.Node(root, "Pods");
        }

        /// How many pods get an on-screen tag: the nearest one (kr0 2026-11-23, 1fd59c3a: "a lot of noise").
        public const int TaggedPods = 1;
        public const float ChipH = 28f;
        /// The condition tag's top-left corner (canvas units, top-left anchor): under the cast list (UI S4, the vitals panel is gone).
        public static Vector2 ChipAt(bool coop) => new Vector2(HlHud.VitalsX, HlHud.ConditionTop);

        bool listening;
        public bool Listening => listening;
        void Listen(bool on)
        {
            if (run == null || on == listening) return;
            if (on) run.SimEvent += OnSim; else run.SimEvent -= OnSim;
            listening = on;
        }
        void OnEnable() { Listen(true); }
        /// The CONTRACT strip in canvas units from the bottom left (built at top centre, 100 px down, 900 x 64).
        public static Rect ContractStripRect(Vector2 canvas) => new Rect(canvas.x * 0.5f - 450f, canvas.y - 100f - 64f, 900f, 64f);
        /// The rect pod tags keep out of while the strip is up: the strip, merged with the beat band when there is one.
        public static Rect KeepWithStrip(Rect beatBand, Vector2 canvas)
        {
            var st = ContractStripRect(canvas);
            if (beatBand.width <= 0f) return st;
            return Rect.MinMaxRect(Mathf.Min(st.xMin, beatBand.xMin), Mathf.Min(st.yMin, beatBand.yMin), Mathf.Max(st.xMax, beatBand.xMax), Mathf.Max(st.yMax, beatBand.yMax));
        }

        void OnDisable() { Listen(false); StripLeft = 0; if (stripBack != null) stripBack.gameObject.SetActive(false); }

        /// kr0 2026-11-23 (web feedback 6697a057): the contract is out of the raid HUD; its progress lives in the Esc menu (PauseScreen). The strip code stays, off.
        public const bool ShowContractStrip = false;

        // A contract step, done or failed would put the strip up for StripTime seconds (off: ShowContractStrip).
        public void OnSim(HlEvent e)
        {
            if (!ShowContractStrip) return;
            var r = run != null ? run.Raid : null;
            string s = StripText(e, r != null ? r.Plan : null, r != null ? r.Rules : RulesProfile.Default);
            if (s == null) return;
            ContractStrip.text = s; StripLeft = StripTime; stripBack.gameObject.SetActive(true);
        }

        public static string StripText(HlEvent e, LevelPlan plan, RulesProfile rules)
        {
            if (plan == null) return null;
            string name = LevelPlan.Name(plan.Contract);
            switch (e.Type)
            {
                case HlEv.ContractStep: return e.A >= e.B ? null : "CONTRACT · " + LevelPlan.Progress(plan.Contract, e.A, e.B);   // the last step is the Done strip
                case HlEv.ContractDone: return $"CONTRACT DONE · {name}: +{e.A} scrap";
                default: return null;
            }
        }

        /// The breather strip (WAVE n IN s: ...) shows between waves 1 and the last, once the WAVE n CLEARED toast is down (any other toast leaves it up): N7 (verifier pass 2: "WAVE 2 IN 1"
        /// drew over "WAVE 1 CLEARED"), one line at a time in that band.
        public static bool BreatherShows(int wave, int waves, float breather, bool toastUp) => breather > 0 && wave > 0 && wave < waves && !toastUp;

        void Update()
        {
            var r = run.Raid; if (r == null || game.Campaign == null) return;
            var m = r.Mechs[Mathf.Clamp(run.LocalIdx, 0, r.Mechs.Count - 1)];   // my own mech (review 2026-11-07)
            string cond = r.Plan != null ? LevelPlan.Name(r.Plan.Condition).ToUpperInvariant() : "";
            bool coop = r.Mechs.Count > 1;
            if (cond != chipFor || coop != chipCoop)
            {
                chipFor = cond; chipCoop = coop; chip.text = cond;
                var ct = Chip.rectTransform; ct.anchoredPosition = ChipAt(coop); ct.sizeDelta = new Vector2(Mathf.Min(HlHud.BarW, chip.preferredWidth + 24f), ChipH);
            }
            bool street = run.Hud != null ? run.Hud.StreetShown : HlHud.StreetVisible(m);   // the HUD's own map view, not the sim's later InMap (review S2 S4)
            Chip.gameObject.SetActive(cond.Length > 0 && street);
            if (StripLeft > 0 && (StripLeft -= Time.unscaledDeltaTime) <= 0) stripBack.gameObject.SetActive(false);

            // breather strip: what the next wave brings
            if (BreatherShows(r.Wave, r.Rules.Waves.Length, r.Breather, run.Hud != null && run.Hud.ClearedToastUp))
            {
                WaveTable.Counts(r.Rules, r.Wave + 1, r.LevelNo, r.Plan, out int d, out int w, out int e);
                long sk = ((((r.Wave * 4096L + d) * 4096 + w) * 4096 + e) * 4096) + (long)System.Math.Round(r.Breather, System.MidpointRounding.AwayFromZero);
                if (sk != stripKey) { stripKey = sk; strip.text = $"WAVE {r.Wave + 1} IN {r.Breather:0}: {d} drone{(d == 1 ? "" : "s")}, {w + e} walker{(w + e == 1 ? "" : "s")}{(e > 0 ? " (an Elite)" : "")}"; }
            }
            else if (stripKey != -1) { stripKey = -1; strip.text = ""; }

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
                tagAt.Add(new Vector2(sp.x, sp.y)); tagPod[tn++] = pi;
            }
            Feel.PodWatch.Group(tagAt, Screen.height, tagGroup);
            Rect keep = run.Hud != null ? run.Hud.BeatBand : default;
            if (stripBack.gameObject.activeSelf) keep = KeepWithStrip(keep, size);   // release pass (run 2, finding 9): the CONTRACT strip hid REPAIR 0.9
            for (int ti = 0; ti < tn; ti++)
            {
                if (tagGroup[ti] != ti) continue;
                int count = 0; bool mixed = false;
                for (int tj = ti; tj < tn; tj++) if (tagGroup[tj] == ti) { count++; if (r.Pods[tagPod[tj]].Type != r.Pods[tagPod[ti]].Type) mixed = true; }
                var o = r.Pods[tagPod[ti]];
                if (k >= pods.Count)
                {
                    var img = HlUi.Img(markers, "Pod", HlUi.Ring, PInk.Cyan, Vector2.zero, new Vector2(54, 54), new Vector2(0.5f, 0.5f));
                    var t = HlUi.Label(img.rectTransform, "", PodLabelSize, HlUi.Paper, new Vector2(0, -46), new Vector2(260, 40), TextAnchor.MiddleCenter, true, 2f);   // release pass: the shout font, readable at 720
                    pods.Add((img, t)); podKeys.Add(-1);
                }
                int slot = k++;
                var (im, tx) = pods[slot];
                im.gameObject.SetActive(true);
                im.color = Feel.PodWatch.GroupColour(mixed, o.Type);
                var at = tagAt[ti];
                Vector2 pos = new Vector2((at.x / Mathf.Max(1, Screen.width) - 0.5f) * size.x, (at.y / Mathf.Max(1, Screen.height) - 0.5f) * size.y);
                pos.y = Mathf.Max(pos.y, -size.y * 0.5f + 330f);   // the tag and its label stay above the hand cards and the Bandwidth line (QA 2026-11-03)
                pos = PodTagLayout.Resolve(pos, size, -size.y * 0.5f + 330f, placedTags, keep); placedTags.Add(pos);   // off the beat band, the contract card and the other tag (QA run 3, UX-4)
                im.rectTransform.anchoredPosition = pos;
                float fade = Mathf.InverseLerp(6f, 12f, Mathf.Sqrt((o.X - m.X) * (o.X - m.X) + (o.Z - m.Z) * (o.Z - m.Z)));
                if (pos.magnitude < 120f) fade = Mathf.Min(fade, 0.2f);
                var ic = im.color; ic.a = Mathf.Lerp(0.15f, 1f, fade); im.color = ic;
                var tc = tx.color; tc.a = fade; tx.color = tc;
                long pk = count > 1 ? -10 - count : ((o.Type == PodType.Repair ? 1L : 0L) * 2 + (o.Landed ? 1L : 0L)) * 100000 + (o.Landed ? 0L : (long)System.Math.Round(o.T * 10.0, System.MidpointRounding.AwayFromZero));
                if (pk != podKeys[slot])
                {
                    podKeys[slot] = pk;
                    string kind = Feel.PodWatch.Kind(o.Type);
                    tx.text = count > 1 ? count + " PODS" : o.Landed ? kind : $"{kind} {o.T:0.0}";
                }
            }
            for (int i = k; i < pods.Count; i++) pods[i].img.gameObject.SetActive(false);
        }
    }
}
