using System;
using System.Globalization;
using System.IO;
using Hardlight.Netplay;
using Hardlight.Web;

namespace Hardlight.Lab
{
    // A saved preset is a sweep row (TDD-D48): one JSON line in tuning-runs/lab-presets.jsonl. The keys of tune and defaults are the LabKnobs keys,
    // which are the RulesProfile and HlMoveTune field names (Wave1.Drones for a wave cell, AirDash for the flag), so a sweep loads tune as its
    // overrides. Checked by tests/tuning/lab-presets-check.mjs.
    public static class LabSweepRow
    {
        public const string Persona = "kr0-hand", Source = "lab", SandboxSource = "sandbox";

        public static string Line(LabSession s, string label, string note = "", DateTime? now = null, string source = Source)
        {
            var j = new HlJson().Obj();
            j.Prop("date", (now ?? DateTime.Now).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Prop("label", label ?? "").Prop("persona", Persona).Prop("source", source ?? Source);
            j.Prop("build", HlBuild.Id).Prop("profile", s.Arena ? "arena" : "undercity").Prop("level", s.Level).Prop("waves", s.WavesOn);
            j.Prop("rulesHash", s.RulesHash());
            var changed = s.ChangedKnobs();
            j.Key("tune").Obj(); foreach (var k in changed) j.Prop(k.Key, s.Get(k), 4); j.EndObj();
            j.Key("defaults").Obj(); foreach (var k in changed) j.Prop(k.Key, k.Default, 4); j.EndObj();
            j.Prop("note", note ?? "");
            return j.EndObj().ToString();
        }

        public static void Append(string file, string line)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.AppendAllText(file, line + "\n");
        }
    }
}
