using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Hardlight.Lab
{
    // One feedback note: where the raid was, what had been changed, and what kr0 wrote.
    public sealed class LabNote
    {
        public DateTime When; public float SceneTime; public int Tick, Level, Wave, EnemiesAlive;
        public bool WavesOn = true, God; public float TimeScale = 1f; public string Preset = "", RulesHash = "", Text = "", Shot = "";
        public int Spawned, SpawnedDrones, SpawnedWalkers, SpawnedElites;   // lab spawns into this raid (SpawnAt); wave enemies are not counted
        public bool TunePending;                                   // the sliders differ from the live raid (not applied yet)
        public string Anim = "";                                // "Breaker / Walk (8 m/s) at 0.50 s, speed 1, turn 90" while the viewer is up
        public List<string> Changed = new List<string>();      // "RingGood 0.4 (default 0.31)"
    }

    // feedback/human/lab/YYYY-MM-DD-notes.md, appended to all day. Engine-free so the format is testable.
    public static class LabNotes
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string FileName(DateTime d) => d.ToString("yyyy-MM-dd", Inv) + "-notes.md";

        public static string Format(LabNote n)
        {
            var sb = new StringBuilder();
            sb.Append("## ").Append(n.When.ToString("HH:mm:ss", Inv)).Append(" · scene ").Append(n.SceneTime.ToString("0.0", Inv))
              .Append(" s · tick ").Append(n.Tick).Append(" · level ").Append(n.Level).Append(" · wave ").Append(n.Wave).Append("\n\n");
            sb.Append("- Waves: ").Append(n.WavesOn ? "on" : "off").Append(" · enemies alive: ").Append(n.EnemiesAlive)
              .Append(" · rules hash `").Append(n.RulesHash).Append("`\n");
            sb.Append("- Changed: ").Append(n.Changed.Count == 0 ? "none (defaults)" : string.Join(", ", n.Changed)).Append('\n');
            sb.Append("- Time scale: ").Append(n.TimeScale.ToString("0.##", Inv)).Append(" · god mode: ").Append(n.God ? "on" : "off").Append('\n');
            if (n.TunePending) sb.Append("- TUNE PENDING, NOT APPLIED: the sliders differ from the raid being played (the Changed list below is what the sliders say, not what ran)").Append('\n');
            sb.Append("- Lab spawns this raid: ").Append(n.Spawned).Append(" (drones ").Append(n.SpawnedDrones).Append(", walkers ").Append(n.SpawnedWalkers).Append(", elites ").Append(n.SpawnedElites).Append(")\n");
            if (!string.IsNullOrEmpty(n.Anim)) sb.Append("- Animation: ").Append(n.Anim).Append('\n');
            if (!string.IsNullOrEmpty(n.Preset)) sb.Append("- Preset: ").Append(n.Preset).Append('\n');
            if (!string.IsNullOrEmpty(n.Shot)) sb.Append("- Shot: ![shot](").Append(n.Shot).Append(")\n");
            sb.Append('\n');
            foreach (var line in (n.Text ?? "").Replace("\r", "").Split('\n')) sb.Append("> ").Append(line).Append('\n');
            sb.Append('\n');
            return sb.ToString();
        }

        // Adds the note to that day's file (new file gets a title). Returns the file path.
        public static string Append(string dir, LabNote n)
        {
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, FileName(n.When));
            if (!File.Exists(path)) File.WriteAllText(path, "# Lab notes " + n.When.ToString("yyyy-MM-dd", Inv) + "\n\n");
            File.AppendAllText(path, Format(n));
            return path;
        }
    }
}
