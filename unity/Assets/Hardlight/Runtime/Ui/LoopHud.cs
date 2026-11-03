using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The M2 additions to the raid HUD: the contract's progress and a condition chip, pod markers with their countdown
    // (pinned to the screen edge when a pod is off screen), the breather strip naming the next wave, and the Extract or
    // Overtime prompt with the stake on each side.
    public sealed class LoopHud : MonoBehaviour
    {
        HlGame game; HlRunner run;
        Text contract, chip, strip, choose, keep, risk, timer;
        Image card;
        RectTransform chooseRoot, markers;
        readonly List<(Image img, Text t)> pods = new List<(Image, Text)>();

        public static LoopHud Create(HlGame g, HlRunner r)
        {
            var c = HlUi.Canvas("HlLoopHud", 12); c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<LoopHud>(); s.game = g; s.run = r; s.Build(); return s;
        }

        readonly System.Collections.Generic.List<Vector2> placedTags = new System.Collections.Generic.List<Vector2>();

        void Build()
        {
            var root = HlUi.Node(transform, "Loop");
            // look 4: the contract and the level line sit on their own cream card under the Netsight card (they used to float over it)
            card = HlUi.Img(root, "ContractCard", HlUi.Panel, HlUi.Paper, new Vector2(40, -448), new Vector2(470, 104), new Vector2(0, 1));
            contract = HlUi.Label(card.transform, "", 26, HlUi.Ink0, new Vector2(0, 21), new Vector2(430, 40), TextAnchor.MiddleLeft);
            chip = HlUi.Label(card.transform, "", 22, HlUi.Dark, new Vector2(0, -21), new Vector2(430, 36), TextAnchor.MiddleLeft);
            contract.horizontalOverflow = chip.horizontalOverflow = HorizontalWrapMode.Overflow;
            strip = HlUi.Label(root, "", 36, HlUi.Paper, new Vector2(0, 360), new Vector2(1400, 60), TextAnchor.MiddleCenter, false, 2f);
            markers = HlUi.Node(root, "Pods");
            chooseRoot = HlUi.Img(root, "Choose", HlUi.Panel, HlUi.Paper, new Vector2(0, -60), new Vector2(1180, 380), new Vector2(0.5f, 0.5f)).rectTransform;
            choose = HlUi.Label(chooseRoot, "EXTRACT OR OVERTIME?", 64, HlUi.Ink0, new Vector2(0, 130), new Vector2(1100, 80), TextAnchor.MiddleCenter, true);
            keep = HlUi.Label(chooseRoot, "", 34, HlUi.Ink0, new Vector2(-280, 0), new Vector2(520, 170), TextAnchor.MiddleCenter);
            risk = HlUi.Label(chooseRoot, "", 34, PInk.Pink, new Vector2(280, 0), new Vector2(520, 170), TextAnchor.MiddleCenter);
            timer = HlUi.Label(chooseRoot, "", 40, HlUi.Ink0, new Vector2(0, -140), new Vector2(1100, 60), TextAnchor.MiddleCenter, true);
        }

        void Update()
        {
            var r = run.Raid; if (r == null || game.Campaign == null) return;
            var m = r.Mechs[0];
            if (r.Plan != null)
            {
                int goal = LevelPlan.Goal(RulesProfile.Default, r.Plan.Contract);
                contract.text = $"CONTRACT · {LevelPlan.Name(r.Plan.Contract)} {(r.ContractDone ? "DONE" : $"{r.ContractProgress}/{goal}")}";
                chip.text = $"LEVEL {r.LevelNo} · {LevelPlan.Name(r.Plan.Condition).ToUpperInvariant()} · SEED {r.Seed}";
            }
            else { contract.text = ""; chip.text = ""; }
            card.gameObject.SetActive(contract.text.Length > 0);

            // breather strip: what the next wave brings
            if (r.Breather > 0 && r.Wave < RulesProfile.Default.Waves.Length && r.Wave > 0)
            {
                WaveTable.Counts(RulesProfile.Default, r.Wave + 1, r.LevelNo, r.Plan, out int d, out int w, out int e);
                strip.text = $"WAVE {r.Wave + 1} IN {r.Breather:0}: {d} drone{(d == 1 ? "" : "s")}, {w + e} walker{(w + e == 1 ? "" : "s")}{(e > 0 ? " (an Elite)" : "")}";
            }
            else strip.text = r.Overtime && r.Wave > RulesProfile.Default.Waves.Length ? "OVERTIME: drops x1.5, clear it to extract" : "";

            // the prompt
            chooseRoot.gameObject.SetActive(r.Choosing);
            if (r.Choosing)
            {
                int lv = r.LevelNo, next = lv >= RulesProfile.Default.MaxLevel ? 1 : lv + 1;
                WaveTable.Counts(RulesProfile.Default, RulesProfile.Default.Waves.Length + 1, lv, r.Plan, out int d, out int w, out _);
                int gain = (int)(m.Scrap * (RulesProfile.Default.OvertimeScrap - 1f)) + 20;   // about: Overtime's x1.5 on a wave of drops
                keep.text = $"<b>ENTER: EXTRACT</b>\nKeep {m.Scrap} · level {lv} to {next}\nArmour {m.Armor:0}/{m.MaxArmor:0}";
                risk.text = $"<b>F: OVERTIME</b>\nRisk: about +{gain} · lose {m.Scrap} and drop to level {RulesProfile.Default.DeathResetLevel}\n{d} drones, {w} walkers";
                timer.text = $"{Mathf.CeilToInt(r.ChooseT)}  (the timer extracts)";
            }

            // pods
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
                    pods.Add((img, t));
                }
                var (im, tx) = pods[k++];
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
                string kind = o.Type == PodType.Repair ? "REPAIR" : "OVERCLOCK";
                tx.text = o.Landed ? kind : $"{kind} {o.T:0.0}";
            }
            for (int i = k; i < pods.Count; i++) pods[i].img.gameObject.SetActive(false);
        }
    }
}
