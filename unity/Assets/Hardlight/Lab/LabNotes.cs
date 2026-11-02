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
        public bool WavesOn = true; public string Preset = "", RulesHash = "", Text = "", Shot = "";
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
