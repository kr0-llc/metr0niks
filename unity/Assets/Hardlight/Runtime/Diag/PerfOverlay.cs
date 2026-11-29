using System;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.UI;

namespace Hardlight.Runtime.Diag
{
    // The FPS and system monitor (Settings > Diagnostics > Show FPS monitor, hl.diag.overlay, default off): a small uGUI block at the
    // top right, under the combo meter. Frame times come from FrameStats (2 s window); the text is rebuilt 4 times a second, so a
    // frame allocates nothing. Reads the runner and the device and never writes a rule.
    public sealed class PerfOverlay : MonoBehaviour
    {
        public const float RebuildEvery = 0.25f;
        readonly FrameStats stats = new FrameStats();
        readonly StringBuilder sb = new StringBuilder(512);
        HlRunner run;
        string text = "";
        float nextBuild; int ticksSum, lostFrames; float lostSum;

        HlGame game;
        void Awake() { run = GetComponent<HlRunner>(); game = GetComponent<HlGame>(); }

        /// Where the block sits: top right in play, but in the garage that is the item card's header, so it drops to the bottom left corner (kr0 web report b720394b).
        public static void Place(Phase phase, out Vector2 anchor, out Vector2 pos)
        {
            if (phase == Phase.Garage) { anchor = Vector2.zero; pos = new Vector2(14f, 80f); }
            else { anchor = new Vector2(1f, 1f); pos = new Vector2(-14f, -168f); }
        }
        public RectTransform Block => label != null ? (RectTransform)label.transform.parent : null;

        void LateUpdate()
        {
            if (!DiagSettings.Overlay) { if (stats.Frames > 0 || text.Length > 0) { stats.Clear(); text = ""; } Show(); return; }
            float now = Time.realtimeSinceStartup;
            stats.Add(now, Time.unscaledDeltaTime);
            if (run != null) { ticksSum += run.TicksThisFrame; if (run.LostSeconds > 0f) { lostFrames++; lostSum += run.LostSeconds; } }
            if (now < nextBuild) return;
            nextBuild = now + RebuildEvery;
            stats.Compute(now);
            Build(); Show();
            ticksSum = 0; lostFrames = 0; lostSum = 0f;
        }

        void Build()
        {
            sb.Length = 0;
            float scale = DisplaySettings.RenderScale;
            int rw = Mathf.RoundToInt(Screen.width * scale), rh = Mathf.RoundToInt(Screen.height * scale);
            sb.Append(stats.Fps.ToString("0")).Append(" fps   ").Append(stats.AvgMs.ToString("0.0")).Append(" ms avg\n");
            sb.Append("p99 ").Append(stats.P99Ms.ToString("0.0")).Append(" ms   worst ").Append(stats.WorstMs.ToString("0.0")).Append(" ms\n");
            sb.Append("sim ").Append(run != null ? run.TicksThisFrame : 0).Append(" ticks/frame (").Append(ticksSum).Append(" in 0.25 s)");
            if (lostFrames > 0) sb.Append("   lost ").Append((lostSum * 1000f).ToString("0")).Append(" ms");
            sb.Append('\n');
            sb.Append(SystemInfo.graphicsDeviceName).Append('\n');
            sb.Append(SystemInfo.graphicsDeviceType).Append("   VSync ").Append(QualitySettings.vSyncCount > 0 ? "on" : "off").Append('\n');
            sb.Append("window ").Append(Screen.width).Append('x').Append(Screen.height)
              .Append("   render ").Append(rw).Append('x').Append(rh).Append(" (").Append(Mathf.RoundToInt(scale * 100f)).Append("%)\n");
            sb.Append("Mono ").Append(Profiler.GetMonoUsedSizeLong() / (1024 * 1024)).Append(" / ").Append(Profiler.GetMonoHeapSizeLong() / (1024 * 1024))
              .Append(" MB   GC ").Append(GC.CollectionCount(0)).Append('\n');
            sb.Append("RAM ").Append(SystemInfo.systemMemorySize / 1024f > 1f ? (SystemInfo.systemMemorySize / 1024f).ToString("0") + " GB" : SystemInfo.systemMemorySize + " MB");
            text = sb.ToString();
        }

        // a uGUI block (no IMGUI in the player's path, merge of main into the UI build): top right, under the combo meter
        Text label; Canvas canvas;
        public string Shown => canvas != null && canvas.enabled ? text : "";   // what the monitor prints (tests)

        void Show()
        {
            bool on = DiagSettings.Overlay && text.Length > 0;
            if (on && label == null)
            {
                canvas = Ui.HlUi.Canvas("HlPerfOverlay", 90); canvas.transform.SetParent(transform, false);
                var back = Ui.HlUi.Img(canvas.transform, "Perf", null, new Color(0f, 0f, 0f, 0.6f), new Vector2(-14f, -168f), new Vector2(390f, 186f), new Vector2(1f, 1f));
                label = Ui.HlUi.Label(back.rectTransform, "", 16, Color.white, Vector2.zero, new Vector2(370f, 176f), TextAnchor.UpperLeft);
            }
            if (on && game != null) { Place(game.Phase, out var an, out var ps); var br = Block; if (br.anchorMin != an) { br.anchorMin = br.anchorMax = br.pivot = an; } br.anchoredPosition = ps; }
            if (canvas != null && canvas.enabled != on) canvas.enabled = on;
            if (on && !ReferenceEquals(label.text, text)) label.text = text;
        }

        void OnDestroy() { if (canvas != null) Destroy(canvas.gameObject); }
    }
}
