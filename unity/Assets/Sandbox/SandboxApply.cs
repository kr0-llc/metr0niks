using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using Hardlight.Lab;
using Hardlight.Sim;
using Hardlight.Web;
using Metr0niks.Core;

namespace Metr0niks.Sandbox
{
    // "Apply to game" (plan 2026-12-09-sandbox-redesign, slice 7, goal G5): the pure half. It lists every knob that differs from the game's default with the C# file and
    // symbol its default lives in, and writes the request file tools/tune/apply.mjs reads. The Sandbox never edits source and never commits: a crew thread runs
    // `npm run tune:apply -- --dry <file>` and lands it with a protocol bump and golden re-records.
    // Where a knob lives: a RulesProfile field is its own default (RulesProfile.cs); an HlMoveTune field defaults to the HlTune constant of the same name (HlTune.cs).
    // Manual (symbol "manual"): AirDash (a Features flag), the wave cells (the Waves array), and the grade multipliers (HlTune.PileMult(Grade) is a method), and MechScale (it drives many other constants in HlTune.cs).
    // A symbol can still be an expression in the source (DroneSpeed = 2.4f * SpeedK); the tool detects that and lists it as a manual edit.
    public static class SandboxApply
    {
        public const string HlTuneFile = "unity/Assets/Hardlight/Sim/HlTune.cs";
        public const string RulesFile = "unity/Assets/Core/Profile/RulesProfile.cs";
        public const string PartsFile = "unity/Assets/Core/Campaign/Parts.cs";
        public const string Manual = "manual";
        public const string Cost = "Landing this costs a protocol bump (npm run reserve) and golden re-records; a crew thread lands it.";

        public sealed class Change
        {
            public string Key, File, Symbol, Note; public float Old, New;
            /// Why the game refuses New (HlMoveTune.CheckValue), or null. A request is never written while a change is refused.
            public string Refused;
            public bool IsManual => Symbol == Manual;
            public bool IsRefused => Refused != null;
            public string FileName => string.IsNullOrEmpty(File) ? "" : File.Substring(File.LastIndexOf('/') + 1);
            public string Where => IsManual ? (FileName.Length > 0 ? FileName + ": manual edit (" + Note + ")" : "manual (" + Note + ")") : FileName + ": " + Symbol;
        }

        /// Null when the game takes v for k, else why not. Every number goes through HlMoveTune.CheckValue (slice 9, exploit-hunter EX-4): the one range table the
        /// `tune` console, profiles and the Setup wire use (power, weapon and part keys have their own ranges; any other number must be finite and not negative).
        /// A switch (AirDash) is 0 or 1.
        public static string Check(Knob k, float v)
        {
            if (k.IsFlag) return v == 0f || v == 1f ? null : k.Key + " is a switch: 0 or 1";
            return HlMoveTune.CheckValue(k.Key, v);
        }

        /// The source home of a knob: file and symbol, or ("", "manual", why).
        public static (string file, string symbol, string note) SourceOf(Knob k)
        {
            string key = k.Key;
            if (k.IsFlag) return ("", Manual, "a Features flag, edit RulesProfile.Features");
            if (key.StartsWith("Wave", StringComparison.Ordinal) && key.IndexOf('.') > 0) return ("", Manual, "a cell of RulesProfile.Waves");
            if (key == "MechScale") return ("", Manual, "HlTune.MechScale also sizes MechRadius, MechHeight, ChestY, EyeHeight, OrbHitR, PileReach and Len; the Sandbox moved only what HlMoveTune derives, edit by hand and re-tune");
            if (PartsTune.IsKey(key))
                return PartsTune.TryParseKey(key, out var pid, out var pf)
                    ? (PartsFile, Manual, "a part stat: set " + PartsTune.FieldNames[(int)pf] + " in the \"" + pid + "\" entry of Parts.All by hand (an object initialiser the tool does not rewrite)")
                    : (PartsFile, Manual, "a part stat: edit that part's entry of Parts.All by hand");
            if (key.StartsWith("PileMult", StringComparison.Ordinal) || key.StartsWith("PileKnock", StringComparison.Ordinal)) return ("", Manual, "HlTune.PileMult and PileKnock are methods per grade");
            if (typeof(HlMoveTune).GetField(key, BindingFlags.Public | BindingFlags.Instance) != null) return (HlTuneFile, "HlTune." + key, "");
            if (typeof(RulesProfile).GetField(key, BindingFlags.Public | BindingFlags.Instance) != null) return (RulesFile, "RulesProfile." + key, "");
            return ("", Manual, "no source symbol found for this knob");
        }

        /// Every knob that differs from the game's default, with where its default lives. Same order as the sliders.
        public static List<Change> Changes(LabSession s)
        {
            var l = new List<Change>();
            foreach (var k in s.ChangedKnobs())
            {
                var (file, symbol, note) = SourceOf(k);
                float v = s.Get(k);
                l.Add(new Change { Key = k.Key, File = file, Symbol = symbol, Note = note, Old = k.Default, New = v, Refused = Check(k, v) });
            }
            return l;
        }

        static string F(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);

        public static string Line(Change c) => $"{c.Key}  {c.Where}  {F(c.Old)} -> {F(c.New)}" + (c.IsRefused ? "  REFUSED: " + c.Refused : "");

        /// The request file's JSON: {name, created, build, protocol, rulesHash, requestedBy, changes:[{key,file,symbol,old,new,note?}]}.
        public static string RequestJson(LabSession s, string name, string build, int protocol, DateTime now)
        {
            var j = new HlJson().Obj();
            j.Prop("name", LabSession.SafeName(name)).Prop("created", now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            j.Prop("build", build ?? "").Prop("protocol", protocol).Prop("rulesHash", s.RulesHash()).Prop("requestedBy", "kr0 (Sandbox)");
            j.Key("changes").Arr();
            foreach (var c in Changes(s))
            {
                j.Obj().Prop("key", c.Key).Prop("file", c.File).Prop("symbol", c.Symbol).Prop("old", c.Old, 6).Prop("new", c.New, 6);
                if (c.IsManual) j.Prop("note", c.Note);
                j.EndObj();
            }
            return j.EndArr().EndObj().ToString();
        }

        public static string RequestPath(string dir, string name, DateTime now) =>
            Path.Combine(dir, now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "-" + LabSession.SafeName(name) + ".json");

        /// Writes the request under dir (tuning-runs/apply/ in the repo; the tests pass a temp folder). Never under feedback/. Returns the path.
        public static string Write(LabSession s, string dir, string name, string build, int protocol, DateTime now)
        {
            if (LabPaths.IsFeedbackPath(dir)) throw new IOException("apply requests are never written under feedback/");
            var changes = Changes(s);
            if (changes.Count == 0) throw new InvalidOperationException("nothing differs from the game's defaults");
            var bad = new List<string>(); foreach (var c in changes) if (c.IsRefused) bad.Add(c.Refused);
            if (bad.Count > 0) throw new InvalidOperationException("out of range, not written: " + string.Join("; ", bad));
            Directory.CreateDirectory(dir);
            string path = RequestPath(dir, name, now);
            File.WriteAllText(path, RequestJson(s, name, build, protocol, now));
            return path;
        }

        public static string ApplyDir => Path.Combine(LabPaths.Root, "tuning-runs", "apply");   // a getter: LabPaths.Root reads Application.dataPath
        public static string DryCommand(string path) => "npm run tune:apply -- --dry \"" + path + "\"";
    }
}
