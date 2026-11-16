using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The M2 additions to the raid HUD: a condition chip, a contract strip that shows for 3 s at each step (GDD-D86: the full contract
    // card lives in the pause; level and seed moved there too), pod markers with their countdown
    // (pinned to the screen edge when a pod is off screen), the breather strip naming the next wave, and the Extract
    // prompt at 100% (GDD-D102: no Overtime).
    public sealed class LoopHud : MonoBehaviour
    {
        HlGame game; HlRunner run;
        Text chip, strip, choose, keep, timer;
        public Text ContractStrip { get; private set; }          // top centre, shown for StripTime after a contract step (the juicer pops it)
        public Image Chip { get; private set; }
        public float StripLeft { get; private set; }
        public const float StripTime = 3f;
        Image stripBack;
        RectTransform chooseRoot, markers;
        readonly List<(Image img, Text t)> pods = new List<(Image, Text)>();
        // What each text shows now, as a key: a string is built and set only when its key changes (as HlHud does), not every frame.
        readonly List<long> podKeys = new List<long>();
        int chipKey = -2, lv0 = -1, timerKey = int.MinValue; long stripKey = -2; float armor0 = float.NaN, maxArmor0 = float.NaN; int scrap0 = -1;

        public static LoopHud Create(HlGame g, HlRunner r)
        {
            var c = HlUi.Canvas("HlLoopHud", 12); if (g != null) c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<LoopHud>(); s.game = g; s.run = r; s.Build(); if (s.isActiveAndEnabled) s.Listen(true); return s;   // OnEnable ran before run was set
        }

        /// The in-raid Settings modal is open: this canvas (the chip, the strip, the pod tags) hides with the HUD (U2).
        public void SetModal(bool on) { var c = GetComponent<Canvas>(); if (c.enabled == on) c.enabled = !on; }

        readonly System.Collections.Generic.List<Vector2> placedTags = new System.Collections.Generic.List<Vector2>();

        void Build()
        {
            var root = HlUi.Node(transform, "Loop");
            // the condition as a small chip under the Netsight card (inside the old contract card's box, so PodTagLayout still clears it)
            Chip = HlUi.Img(root, "ConditionChip", HlUi.Panel, HlUi.Paper, new Vector2(40, -448), new Vector2(260, 44), new Vector2(0, 1));
            chip = HlUi.Label(Chip.transform, "", 24, HlUi.Dark, Vector2.zero, new Vector2(236, 40), TextAnchor.MiddleCenter);
            chip.horizontalOverflow = HorizontalWrapMode.Overflow;
            // the contract strip: top centre, only when the contract moves
            stripBack = HlUi.Img(root, "ContractStrip", HlUi.Panel, HlUi.Paper, new Vector2(0, -100), new Vector2(900, 64), new Vector2(0.5f, 1));   // under the WAVE counter (top centre, to y -91), not over it (QA UX-3)
            ContractStrip = HlUi.Label(stripBack.transform, "", 32, HlUi.Ink0, Vector2.zero, new Vector2(860, 60), TextAnchor.MiddleCenter);
            stripBack.gameObject.SetActive(false);
            strip = HlUi.Label(root, "", 36, HlUi.Paper, new Vector2(0, 360), new Vector2(1400, 60), TextAnchor.MiddleCenter, false, 2f);
            markers = HlUi.Node(root, "Pods");
            chooseRoot = HlUi.Img(root, "Choose", HlUi.Panel, HlUi.Paper, new Vector2(0, -60), new Vector2(1180, 380), new Vector2(0.5f, 0.5f)).rectTransform;
            choose = HlUi.Label(chooseRoot, "ZONE CHARGED", 64, HlUi.Ink0, new Vector2(0, 130), new Vector2(1100, 80), TextAnchor.MiddleCenter, true);
            keep = HlUi.Label(chooseRoot, "", 34, HlUi.Ink0, new Vector2(0, 0), new Vector2(1100, 170), TextAnchor.MiddleCenter);
            timer = HlUi.Label(chooseRoot, "", 40, HlUi.Ink0, new Vector2(0, -140), new Vector2(1100, 60), TextAnchor.MiddleCenter, true);
        }

        bool listening;
        public bool Listening => listening;
        void Listen(bool on)
        {
            if (run == null || on == listening) return;
            if (on) run.SimEvent += OnSim; else run.SimEvent -= OnSim;
            listening = on;
        }
        void OnEnable() { Listen(true); }
        void OnDisable() { Listen(false); StripLeft = 0; if (stripBack != null) stripBack.gameObject.SetActive(false); }

        // A contract step, done or failed puts the strip up for StripTime seconds.
        public void OnSim(HlEvent e)
        {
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

        void Update()
        {
            var r = run.Raid; if (r == null || game.Campaign == null) return;
            var m = r.Mechs[Mathf.Clamp(run.LocalIdx, 0, r.Mechs.Count - 1)];   // my own mech: a guest keeps their own scrap and armour on the prompt (review 2026-11-07)
            int ck = r.Plan != null ? (int)r.Plan.Condition : -1;
            if (ck != chipKey) { chipKey = ck; chip.text = r.Plan != null ? LevelPlan.Name(r.Plan.Condition).ToUpperInvariant() : ""; }
            Chip.gameObject.SetActive(chip.text.Length > 0);
            if (StripLeft > 0 && (StripLeft -= Time.unscaledDeltaTime) <= 0) stripBack.gameObject.SetActive(false);

            // breather strip: what the next wave brings
            if (r.Breather > 0 && r.Wave < RulesProfile.Default.Waves.Length && r.Wave > 0)
            {
                WaveTable.Counts(RulesProfile.Default, r.Wave + 1, r.LevelNo, r.Plan, out int d, out int w, out int e);
                long sk = ((((r.Wave * 4096L + d) * 4096 + w) * 4096 + e) * 4096) + (long)System.Math.Round(r.Breather, System.MidpointRounding.AwayFromZero);
                if (sk != stripKey) { stripKey = sk; strip.text = $"WAVE {r.Wave + 1} IN {r.Breather:0}: {d} drone{(d == 1 ? "" : "s")}, {w + e} walker{(w + e == 1 ? "" : "s")}{(e > 0 ? " (an Elite)" : "")}"; }
            }
            else if (stripKey != -1) { stripKey = -1; strip.text = ""; }

            // the prompt
            chooseRoot.gameObject.SetActive(r.Choosing);
            if (r.Choosing)
            {
                int lv = r.LevelNo, next = lv >= RulesProfile.Default.MaxLevel ? 1 : lv + 1;
                if (m.Scrap != scrap0 || lv != lv0 || m.Armor != armor0 || m.MaxArmor != maxArmor0)
                {
                    scrap0 = m.Scrap; lv0 = lv; armor0 = m.Armor; maxArmor0 = m.MaxArmor;
                    keep.text = $"<b>ENTER: EXTRACT</b>\nKeep {m.Scrap} · level {lv} to {next}\nArmour {m.Armor:0}/{m.MaxArmor:0}";
                }
                int tk = Mathf.CeilToInt(r.ChooseT);
                if (tk != timerKey) { timerKey = tk; timer.text = $"{tk}  (the timer extracts)"; }
            }

            // pods (the Netsight map carries its own labels, so the street tags go while it is open: one label per pod, QA UX-2)
            markers.gameObject.SetActive(HlHud.StreetVisible(m));
            int k = 0; var cam = run.Cam; var size = ((RectTransform)transform).rect.size; placedTags.Clear();
            // look 6: only the nearest two pods are tagged, and a tag fades out near the mech (under 6 m) or over the middle of the screen
            int n1 = -1, n2 = -1; float d1 = float.MaxValue, d2 = float.MaxValue;
            for (int pi = 0; pi < r.Pods.Count; pi++)
            {
                var po = r.Pods[pi]; float dd = (po.X - m.X) * (po.X - m.X) + (po.Z - m.Z) * (po.Z - m.Z);
                if (dd < d1) { n2 = n1; d2 = d1; n1 = pi; d1 = dd; } else if (dd < d2) { n2 = pi; d2 = dd; }
            }
            for (int pi = 0; pi < r.Pods.Count; pi++)
            {
                if (pi != n1 && pi != n2) continue;
                var o = r.Pods[pi];
                if (k >= pods.Count)
                {
                    var img = HlUi.Img(markers, "Pod", HlUi.Ring, PInk.Cyan, Vector2.zero, new Vector2(54, 54), new Vector2(0.5f, 0.5f));
                    var t = HlUi.Label(img.rectTransform, "", 26, HlUi.Paper, new Vector2(0, -44), new Vector2(200, 34), TextAnchor.MiddleCenter, false, 1.5f);
                    pods.Add((img, t)); podKeys.Add(-1);
                }
                int slot = k++;
                var (im, tx) = pods[slot];
                im.gameObject.SetActive(true);
                im.color = o.Type == PodType.Repair ? PInk.Cyan : PInk.Pink;
                var vp = cam.WorldToViewportPoint(new Vector3(o.X, o.Y + 3, o.Z));
                bool on = vp.z > 0 && vp.x > 0.03f && vp.x < 0.97f && vp.y > 0.03f && vp.y < 0.97f;
                Vector2 pos;
                if (on) pos = new Vector2((vp.x - 0.5f) * size.x, (vp.y - 0.5f) * size.y);
                else
                {
                    var dir = new Vector2(vp.x - 0.5f, vp.y - 0.5f); if (vp.z < 0) dir = -dir; if (dir.sqrMagnitude < 1e-4f) dir = Vector2.up; dir.Normalize();
                    float s = Mathf.Min(0.44f * size.x / Mathf.Max(0.01f, Mathf.Abs(dir.x)), 0.42f * size.y / Mathf.Max(0.01f, Mathf.Abs(dir.y)));
                    pos = dir * s;
                }
                pos.y = Mathf.Max(pos.y, -size.y * 0.5f + 330f);   // the tag and its label stay above the hand cards and the Bandwidth line (QA 2026-11-03)
                pos = PodTagLayout.Resolve(pos, size, -size.y * 0.5f + 330f, placedTags); placedTags.Add(pos);   // and off the contract card and the other tag (QA run 3, UX-4)
                im.rectTransform.anchoredPosition = pos;
                float fade = Mathf.InverseLerp(6f, 12f, Mathf.Sqrt((o.X - m.X) * (o.X - m.X) + (o.Z - m.Z) * (o.Z - m.Z)));
                if (on && pos.magnitude < 120f) fade = Mathf.Min(fade, 0.2f);
                var ic = im.color; ic.a = Mathf.Lerp(0.15f, 1f, fade); im.color = ic;
                var tc = tx.color; tc.a = fade; tx.color = tc;
                long pk = ((o.Type == PodType.Repair ? 1L : 0L) * 2 + (o.Landed ? 1L : 0L)) * 100000 + (o.Landed ? 0L : (long)System.Math.Round(o.T * 10.0, System.MidpointRounding.AwayFromZero));
                if (pk != podKeys[slot])
                {
                    podKeys[slot] = pk;
                    string kind = o.Type == PodType.Repair ? "REPAIR" : "OVERCLOCK";
                    tx.text = o.Landed ? kind : $"{kind} {o.T:0.0}";
                }
            }
            for (int i = k; i < pods.Count; i++) pods[i].img.gameObject.SetActive(false);
        }
    }
}
