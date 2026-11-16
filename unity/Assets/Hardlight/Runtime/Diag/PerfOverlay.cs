using System;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace Hardlight.Runtime.Diag
{
    // The FPS and system monitor (Settings > Diagnostics > Show FPS monitor, hl.diag.overlay, default off): a small IMGUI block at the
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
        GUIStyle style; Texture2D back;

        void Awake() { run = GetComponent<HlRunner>(); }

        void LateUpdate()
        {
            if (!DiagSettings.Overlay) { if (stats.Frames > 0 || text.Length > 0) { stats.Clear(); text = ""; } return; }
            float now = Time.realtimeSinceStartup;
            stats.Add(now, Time.unscaledDeltaTime);
            if (run != null) { ticksSum += run.TicksThisFrame; if (run.LostSeconds > 0f) { lostFrames++; lostSum += run.LostSeconds; } }
            if (now < nextBuild) return;
            nextBuild = now + RebuildEvery;
            stats.Compute(now);
            Build();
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

        void OnGUI()
        {
            if (!DiagSettings.Overlay || text.Length == 0) return;
            if (style == null)
            {
                back = new Texture2D(1, 1); back.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.6f)); back.Apply();
                style = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.UpperLeft, wordWrap = false, padding = new RectOffset(8, 8, 6, 6) };
                style.normal.textColor = Color.white; style.normal.background = back;
            }
            float s = Mathf.Max(1f, Screen.height / 900f);
            var was = GUI.matrix; GUI.matrix = Matrix4x4.Scale(Vector3.one * s);
            float w = 320f, h = 150f, x = Screen.width / s - w - 12f, y = 140f;
            GUI.Label(new Rect(x, y, w, h), text, style);
            GUI.matrix = was;
        }

        void OnDestroy() { if (back != null) Destroy(back); }
    }
}
