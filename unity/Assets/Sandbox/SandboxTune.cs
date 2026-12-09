using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Hardlight.Lab;
using Hardlight.Sim;
using UnityEngine;

namespace Metr0niks.Sandbox
{
    // The Tune tab (plan 2026-12-09-sandbox-redesign, slice 6, goal G5): Numbers (the Lab's live sliders live in SandboxApp's right column, this holds the tab's own
    // text and switch), Profiles (save, load, diff, compare, export), Garage (SandboxGarage: fit any part at any Mk, derived stats, part and weapon sliders, item text)
    // and Powers (SandboxPowers: the 17 power sliders, casts that spend Bandwidth, the meter), both slice 9.
    // Scratch profiles are JSON files under Application.persistentDataPath/sandbox/tuning/ and NEVER under feedback/ (kr0's verdicts). "Export" copies one to
    // tuning-runs/profiles/ (Editor only) and "Log sweep row" appends one row to tuning-runs/lab-presets.jsonl (Editor only), both on a click, never on a save.
    // The old presets in feedback/human/lab/presets/ still list (read only, "legacy") and load. A loaded profile's values are pushed into the running raid and into
    // every new raid until reset (LabSession.PushLive; the Sandbox calls it whenever Rev moves). "Apply to game" is a later slice.
    public sealed class SandboxTune
    {
        public const string NameField = "sb.tunename";
        public const string NoteField = "sb.tunenote";
        public enum Sub { Numbers, Profiles, Garage, Powers }
        public enum Origin { Scratch, Legacy, Repo }

        public sealed class Entry { public string Name; public Origin From; public string Dir; public string Label => From == Origin.Scratch ? Name : Name + (From == Origin.Legacy ? " (legacy)" : " (repo)"); }
        public sealed class DiffRow { public Knob Knob; public float Default, Value; public string Tag => TagOf(Knob); }
        public sealed class CompareRow { public string Key; public float Default, Current, Other; }

        // ---- pure paths (no GUI), also what the tests call

        public static string TagOf(Knob k) => !k.Live ? "RESTART" : k.NewSpawns ? "SPAWNS" : "LIVE";

        /// Every knob that differs from the game's default: default and value, in the slider order.
        public static List<DiffRow> Diff(LabSession s)
        {
            var l = new List<DiffRow>();
            foreach (var k in s.ChangedKnobs()) l.Add(new DiffRow { Knob = k, Default = k.Default, Value = s.Get(k) });
            return l;
        }

        /// The value a profile gives a knob: its own, or the game default when the profile does not list it.
        public static float ValueOf(LabPreset p, Knob k)
        {
            foreach (var v in p.values) if (v.key == k.Key) return Math.Max(k.Min, Math.Min(k.Max, v.value));
            return k.Default;
        }

        /// Every knob on which the current session and the profile differ (a knob neither lists is not shown); a key the profile holds that no slider has is skipped.
        public static List<CompareRow> Compare(LabSession current, LabPreset other)
        {
            var l = new List<CompareRow>();
            foreach (var k in LabKnobs.All)
            {
                float a = current.Get(k), b = ValueOf(other, k);
                if (Math.Abs(a - b) > 1e-6f) l.Add(new CompareRow { Key = k.Key, Default = k.Default, Current = a, Other = b });
            }
            return l;
        }

        static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        public static string DiffLine(DiffRow r) => $"{r.Knob.Key}: {F(r.Default)} -> {F(r.Value)}  [{r.Tag}]";
        public static string CompareLine(CompareRow r, string otherName) => $"{r.Key}: now {F(r.Current)} · {otherName} {F(r.Other)} · default {F(r.Default)}";

        /// The profiles on offer: the scratch folder first, then the legacy presets and the checked-in exports, each name once per origin. Order is by name.
        public static List<Entry> List(string scratchDir, string legacyDir, string repoDir)
        {
            var l = new List<Entry>();
            foreach (var (dir, origin) in new[] { (scratchDir, Origin.Scratch), (legacyDir, Origin.Legacy), (repoDir, Origin.Repo) })
                foreach (var n in LabSession.PresetNames(dir)) l.Add(new Entry { Name = n, From = origin, Dir = dir });
            return l;
        }

        /// Deletes a scratch profile (only the scratch folder: legacy presets and repo exports are never removed from here).
        public static bool Delete(string scratchDir, string name)
        {
            string path = Path.Combine(scratchDir, LabSession.SafeName(name) + ".json");
            if (!File.Exists(path)) return false;
            File.Delete(path); return true;
        }

        /// Copies a scratch profile into the export folder (the tests call it with a temp folder).
        public static string Export(string scratchDir, string name, string exportDir)
        {
            if (LabPaths.IsFeedbackPath(exportDir)) throw new IOException("tuning profiles are never written under feedback/");
            string from = Path.Combine(scratchDir, LabSession.SafeName(name) + ".json");
            if (!File.Exists(from)) throw new FileNotFoundException("no scratch profile " + name);
            Directory.CreateDirectory(exportDir);
            string to = Path.Combine(exportDir, LabSession.SafeName(name) + ".json");
            File.Copy(from, to, true); return to;
        }

        /// A markdown table of the changed knobs, for a desk note or a plan.
        public static string Markdown(LabSession s, string name)
        {
            var sb = new StringBuilder("Tuning profile " + name + " (rules " + s.RulesHash().Substring(0, 8) + ")\n\n| key | default | value | tag |\n| --- | --- | --- | --- |\n");
            foreach (var r in Diff(s)) sb.Append("| ").Append(r.Knob.Key).Append(" | ").Append(F(r.Default)).Append(" | ").Append(F(r.Value)).Append(" | ").Append(r.Tag).Append(" |\n");
            return sb.ToString();
        }

        // ---- the tab

        readonly LabSession session; readonly Action<string> say; readonly Func<int> alert; readonly Func<bool> playtest;
        public Sub Current = Sub.Numbers;
        /// The Garage and Powers editors (slice 9). SandboxApp reads Powers to ride a Trace press on the input it holds.
        public SandboxGarage Garage { get; }
        public SandboxPowers Powers { get; }
        /// The slider column on the right (SandboxApp draws it while the Numbers sub-tab is open and this is on).
        public bool SlidersOpen = true;
        public bool NumbersOpen => Current == Sub.Numbers;
        string profileName = "my-profile", note = "", pendingDelete = "", compareName = "";
        bool applyCard;   // the "Apply to game" confirmation card is open
        List<Entry> entries = new List<Entry>(); LabPreset compareWith;

        public SandboxTune(LabSession session, Action<string> say, Func<int> alert, Func<bool> playtest, Func<Raid> raid)
        {
            this.session = session; this.say = say; this.alert = alert; this.playtest = playtest;
            Garage = new SandboxGarage(session, raid, say); Powers = new SandboxPowers(session, raid, say);
            Refresh();
        }

        public void Refresh() => entries = List(LabPaths.ScratchProfiles, LabPaths.Presets, LabPaths.ExportProfiles);

        /// Loads an entry and says so honestly: its values go into the running raid and every new raid until reset.
        public bool Load(Entry e)
        {
            if (!LabSession.TryReadProfile(e.Dir, e.Name, out var p)) { say("Could not read " + e.Label); return false; }
            session.LoadProfile(p); profileName = e.Name;
            say("Loaded " + e.Label + " (" + p.values.Count + " numbers; pushed into the running raid and every new raid until you reset them)");
            return true;
        }

        /// The sub-tab buttons: SandboxApp draws them above the scroll view so they never move.
        public void DrawHead()
        {
            GUILayout.BeginHorizontal();
            foreach (Sub s in Enum.GetValues(typeof(Sub))) if (LabUi.Select(Current == s, s.ToString())) Current = s;
            GUILayout.EndHorizontal();
        }

        public void Draw()
        {
            switch (Current)
            {
                case Sub.Numbers: DrawNumbers(); break;
                case Sub.Profiles: DrawProfiles(); break;
                case Sub.Garage: Garage.Draw(); break;
                default: Powers.Draw(); break;
            }
        }

        void DrawNumbers()
        {
            GUILayout.Label("LIVE TUNING", LabUi.Heading);
            SlidersOpen = LabUi.Check(SlidersOpen, "Slider column (right side)");
            GUILayout.Label(LabKnobs.RestartKeys.Count == 0
                ? "The sliders on the right push into the running raid and into every new raid. Tags: LIVE changes the fight now; SPAWNS only changes units and waves spawned after the move."
                : "The sliders on the right push into the running raid and every new raid (LIVE now, SPAWNS for later spawns). A value the raid caches at build is not here: " + string.Join(", ", LabKnobs.RestartKeys) + ".", LabUi.Small);
            GUILayout.Label($"{session.ChangedKnobs().Count} sliders changed · rules {session.RulesHash().Substring(0, 8)}", LabUi.Small, LabUi.Fit);
            if (LabUi.Btn("Reset all sliders")) { session.ResetAll(); session.Rev++; }
            GUILayout.Label("Save, load and compare these numbers under Profiles.", LabUi.Small, LabUi.Fit);
        }

        void DrawProfiles()
        {
            GUILayout.Label("SAVE", LabUi.Heading);
            GUILayout.Label("Scratch profiles live under sandbox/tuning in the game's data folder (this machine, not the repo).", LabUi.Small, LabUi.Fit);
            GUILayout.BeginHorizontal();
            GUI.SetNextControlName(NameField); profileName = LabUi.Field(profileName);
            if (LabUi.Btn("Save", GUILayout.Width(68)))
            {
                try { session.SaveProfile(LabPaths.ScratchProfiles, profileName, alert(), playtest(), note); Refresh(); say("Saved profile " + LabSession.SafeName(profileName) + " (scratch)"); }
                catch (Exception e) { say("Not saved: " + e.Message); }
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(); GUILayout.Label("Note", GUILayout.Width(40)); GUI.SetNextControlName(NoteField); note = LabUi.Field(note); GUILayout.EndHorizontal();

            GUILayout.Label("PROFILES", LabUi.Heading);
            if (entries.Count == 0) GUILayout.Label("None yet.", LabUi.Small, LabUi.Fit);
            foreach (var e in entries)
            {
                GUILayout.Label(e.Label, LabUi.Small, LabUi.Fit);   // the name on its own line, the buttons under it: five buttons do not fit one row
                GUILayout.BeginHorizontal();
                if (LabUi.Btn("Load")) Load(e);
                if (LabUi.Btn("Compare") && LabSession.TryReadProfile(e.Dir, e.Name, out compareWith)) compareName = e.Label;
                if (e.From == Origin.Scratch)
                {
                    if (Application.isEditor && LabUi.Btn("Export"))
                    {
                        try { say("Exported to " + Export(e.Dir, e.Name, LabPaths.ExportProfiles)); Refresh(); }
                        catch (Exception ex) { say("Not exported: " + ex.Message); }
                    }
                    if (pendingDelete == e.Name)
                    {
                        if (LabUi.Btn("Sure?")) { Delete(e.Dir, e.Name); pendingDelete = ""; Refresh(); say("Deleted profile " + e.Name); GUILayout.EndHorizontal(); break; }
                    }
                    else if (LabUi.Btn("Delete")) pendingDelete = e.Name;
                }
                GUILayout.EndHorizontal();
            }
            if (Application.isEditor) GUILayout.Label("Export copies a scratch profile to tuning-runs/profiles/ (check it in on purpose). Legacy presets (feedback/human/lab/presets) are read only.", LabUi.Small, LabUi.Fit);

            if (compareWith != null)
            {
                GUILayout.Label("COMPARE with " + compareName, LabUi.Heading);
                var rows = Compare(session, compareWith);
                if (rows.Count == 0) GUILayout.Label("The same numbers.", LabUi.Small, LabUi.Fit);
                foreach (var r in rows) GUILayout.Label(CompareLine(r, compareName), LabUi.Small, LabUi.Fit);
                if (LabUi.Btn("Close compare")) { compareWith = null; compareName = ""; }
            }
            GUILayout.Label("CHANGED vs the game's defaults", LabUi.Heading);
            var diff = Diff(session);
            if (diff.Count == 0) GUILayout.Label("Nothing: every number is the game's default.", LabUi.Small, LabUi.Fit);
            foreach (var r in diff) GUILayout.Label(DiffLine(r), LabUi.Small, LabUi.Fit);
            if (diff.Count > 0 && LabUi.Btn("Copy the diff as a table (clipboard)")) { GUIUtility.systemCopyBuffer = Markdown(session, profileName); say("Diff table copied"); }
            if (Application.isEditor)
            {
                GUI.enabled = diff.Count > 0;
                if (LabUi.Btn("Log sweep row (tuning-runs/lab-presets.jsonl)"))
                {
                    try { LabSweepRow.Append(LabPaths.SweepFile, LabSweepRow.Line(session, profileName, note, null, LabSweepRow.SandboxSource)); say("Sweep row appended for " + profileName); }
                    catch (Exception e) { say("Not logged: " + e.Message); }
                }
                GUI.enabled = true;
            }

            DrawApply(diff.Count);

        }

        // "Apply to game" (slice 7): a confirmation card, then a request file for a crew thread. Nothing here edits source or commits.
        void DrawApply(int changed)
        {
            GUILayout.Label("APPLY TO GAME", LabUi.Heading);
            if (!applyCard)
            {
                GUI.enabled = changed > 0;
                if (LabUi.Btn("Apply to game...")) applyCard = true;
                GUI.enabled = true;
                GUILayout.Label(changed == 0 ? "Nothing differs from the game's defaults." : "Lists what would change in the game's source, then writes a request file; a crew thread lands it.", LabUi.Small, LabUi.Fit);
                return;
            }
            var changes = SandboxApply.Changes(session);
            int manual = 0, refused = 0; foreach (var c in changes) { if (c.IsManual) manual++; if (c.IsRefused) refused++; }
            GUILayout.Label($"{changes.Count} change(s), {changes.Count - manual} with a source symbol, {manual} manual" + (refused > 0 ? $", {refused} REFUSED (out of range)" : ""), LabUi.Small, LabUi.Fit);
            foreach (var c in changes) GUILayout.Label(SandboxApply.Line(c), LabUi.Small, LabUi.Fit);
            GUILayout.Label(refused > 0 ? "A refused value is outside what the game takes (HlMoveTune.CheckValue): move it back in range first; no request is written while one is refused." : SandboxApply.Cost, LabUi.Small, LabUi.Fit);
            GUILayout.BeginHorizontal();
            if (LabUi.Btn("Cancel")) applyCard = false;
            if (Application.isEditor)
            {
                GUI.enabled = refused == 0;
                bool write = LabUi.Btn("Write request");
                GUI.enabled = true;
                if (write)
                {
                    try
                    {
                        string path = SandboxApply.Write(session, SandboxApply.ApplyDir, profileName, Hardlight.Netplay.HlBuild.Id, Hardlight.Netplay.HlBuild.Protocol, DateTime.Now);
                        say("Request written: " + path + ". Hand it to a crew thread: " + SandboxApply.DryCommand(path));
                        applyCard = false;
                    }
                    catch (Exception e) { say("Not written: " + e.Message); }
                }
            }
            else GUILayout.Label("Writing the request needs the Editor (a player build cannot reach the repo).", LabUi.Small, LabUi.Fit);
            GUILayout.EndHorizontal();
        }
    }

    // The Garage and Powers editors' shared slider row and edit helpers (slice 9). A write goes through SandboxApply.Check first (HlMoveTune.CheckValue, the one
    // range table the console, profiles and the wire use) and is refused with the reason; a reset writes the knob's exact default (a part knob then drops its
    // override, so the raid is no longer marked tuned). The slider ranges sit inside the check ranges, so a slider never offers a refused value.
    public static class SandboxEdit
    {
        static readonly Color Orange = new Color(1f, 0.62f, 0.2f), Green = new Color(0.45f, 0.95f, 0.55f), Blue = new Color(0.55f, 0.8f, 1f);

        /// Sets k to v when the game takes v; else leaves it and says why.
        public static bool TrySet(LabSession s, Knob k, float v, out string why)
        {
            why = SandboxApply.Check(k, v);
            if (why != null) return false;
            s.Set(k, v); return true;
        }

        /// The knob back to the game's default, exactly (the default is inside every slider range, so the session's clamp leaves it as is).
        public static void Reset(LabSession s, Knob k) => s.Set(k, k.Default);

        /// Resets every changed knob of the list; returns how many moved.
        public static int ResetAll(LabSession s, IEnumerable<Knob> knobs)
        {
            int n = 0;
            foreach (var k in knobs) if (s.Changed(k)) { Reset(s, k); n++; }
            return n;
        }

        public static int CountChanged(LabSession s, IEnumerable<Knob> knobs) { int n = 0; foreach (var k in knobs) if (s.Changed(k)) n++; return n; }

        public static string Fmt(float v) => v.ToString(Math.Abs(v) >= 100f ? "0.#" : "0.##", CultureInfo.InvariantCulture);

        /// One knob in the panel: the label (word-wrapped, never wider than the panel), the value, the tag and a reset on one line; the slider under them.
        public static void Row(LabSession s, Knob k, string label, string tag, Action<string> say)
        {
            bool changed = s.Changed(k); float v = s.Get(k);
            GUI.contentColor = changed ? Orange : Color.white;
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, LabUi.Small, LabUi.Fit);
            GUILayout.Label(Fmt(v), GUILayout.Width(58));
            GUI.contentColor = tag == "LIVE" ? Green : Blue;
            GUILayout.Label(tag, LabUi.Small, GUILayout.Width(74));
            GUI.contentColor = Color.white;
            if (LabUi.Btn("r", LabUi.Mini, GUILayout.Width(26))) { Reset(s, k); say(k.Key + " back to the default " + Fmt(k.Default)); }
            GUILayout.EndHorizontal();
            float nv = GUILayout.HorizontalSlider(v, k.Min, k.Max, LabUi.Fit);
            if (k.IsInt) nv = Mathf.Round(nv);
            if (!Mathf.Approximately(nv, v) && !TrySet(s, k, nv, out var why)) say("Refused: " + why);
            GUI.contentColor = Color.white;
        }
    }
}
