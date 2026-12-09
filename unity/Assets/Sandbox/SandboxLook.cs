using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Hardlight.Lab;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using UnityEngine;

namespace Metr0niks.Sandbox
{
    // The Look tab (plan 2026-12-09-sandbox-redesign, slice 4, goal G4): try the shader looks the game ships, move the tunables the game already exposes, flip
    // between two looks to compare, and keep a look as a named profile. Every change goes through LookProfile's own setters and its Changed event, the same
    // path the `look` console and Settings use, so it applies to the running raid at once. A pick or a slider here NEVER writes the player's Settings
    // PlayerPrefs (hl.shaderLook6, hl.flatKitStyle2): only the labelled "Save into game slot" buttons do. Scratch profiles are JSON files under
    // Application.persistentDataPath/sandbox/looks/; "Export" copies one to tuning-runs/looks/ (Editor only). View only; no rule, no new shader code.
    // Slice 5: the Ship list picks which looks the game's Settings dropdown ships and their order (Resources/Looks/shipped-looks.json; Save is Editor
    // only); "Propose" asks kr0 on the Review Desk (review/questions.json) to make a look the default, and never changes the default itself (GDD-D276).
    public sealed class SandboxLook
    {
        public const string NameField = "sb.lookname";

        /// One slider: a tunable LookProfile already exposes. Set goes through the console setter (clamped there), so the range here is the console's.
        public sealed class Tunable
        {
            public string Key, Tag; public float Min, Max, Default; public bool Int; public Func<float> Get; public Action<float> Set;
        }

        static string Inv(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);

        /// Every live tunable, in the order of the console help; ranges are the clamps in LookProfile (SetFlatValue, SetCelValue, FacadeValue, SetLineWeight, SetStateFleet).
        public static readonly Tunable[] Tunables =
        {
            new Tunable { Key = "flatsteps", Tag = "Flat", Min = 1, Max = 4, Default = LookProfile.DefaultFlatSteps, Int = true, Get = () => LookProfile.FlatSteps, Set = v => LookProfile.SetFlatValue("flatsteps", Inv(v)) },
            new Tunable { Key = "flatshadow", Tag = "Flat", Min = 0.2f, Max = 0.9f, Default = LookProfile.DefaultFlatShadow, Get = () => LookProfile.FlatShadow, Set = v => LookProfile.SetFlatValue("flatshadow", Inv(v)) },
            new Tunable { Key = "flatgrade", Tag = "Flat", Min = 0, Max = 1, Default = LookProfile.DefaultFlatGrade, Get = () => LookProfile.FlatGrade, Set = v => LookProfile.SetFlatValue("flatgrade", Inv(v)) },
            new Tunable { Key = "celband", Tag = "Cel", Min = 0.05f, Max = 0.95f, Default = LookProfile.DefaultCelBand, Get = () => LookProfile.CelBand, Set = v => LookProfile.SetCelValue("celband", Inv(v)) },
            new Tunable { Key = "celline", Tag = "Cel", Min = 1, Max = 20, Default = LookProfile.DefaultCelLine, Get = () => LookProfile.CelLine, Set = v => LookProfile.SetCelValue("celline", Inv(v)) },
            new Tunable { Key = "celenemy", Tag = "Cel", Min = 1, Max = 20, Default = LookProfile.DefaultCelEnemyLine, Get = () => LookProfile.CelEnemyLine, Set = v => LookProfile.SetCelValue("celenemy", Inv(v)) },
            new Tunable { Key = "facadefade", Tag = "World", Min = 60, Max = 220, Default = LookProfile.DefaultFacadeFade, Get = () => LookProfile.FacadeFade, Set = v => LookProfile.SetFacadeValue("facadefade", Inv(v)) },
            new Tunable { Key = "sodium", Tag = "World", Min = 0, Max = 1.5f, Default = LookProfile.DefaultSodium, Get = () => LookProfile.Sodium, Set = v => LookProfile.SetFacadeValue("sodium", Inv(v)) },
            new Tunable { Key = "roofvariety", Tag = "World", Min = 0, Max = 1, Default = LookProfile.DefaultRoofVariety, Get = () => LookProfile.RoofVariety, Set = v => LookProfile.SetFacadeValue("roofvariety", Inv(v)) },
            new Tunable { Key = "grime", Tag = "World", Min = 0, Max = 2, Default = LookProfile.DefaultGrime, Get = () => LookProfile.Grime, Set = v => LookProfile.SetFacadeValue("grime", Inv(v)) },
            new Tunable { Key = "lineweight", Tag = "World", Min = 0, Max = 1, Default = LookProfile.DefaultLineWeight, Get = () => LookProfile.LineWeight, Set = v => LookProfile.SetLineWeight(Inv(v)) },
            new Tunable { Key = "statefleet", Tag = "World", Min = 0, Max = 2, Default = 2, Int = true, Get = () => LookProfile.StateFleet, Set = v => LookProfile.SetStateFleet(Mathf.RoundToInt(v)) },
        };

        // ---- pure paths (no GUI), also what the tests call

        /// Picks Shader dropdown entry i for the running raid only: SetShader and SetStyle, which raise Changed and write no PlayerPrefs (LookProfile.PickMenu would save).
        public static void Pick(int i)
        {
            if (i < 0 || i >= LookProfile.Menu.Length) i = 0;
            var m = LookProfile.Menu[i];
            if (m.Look == ShaderLook.FlatKit) LookProfile.SetStyle(m.Style);
            LookProfile.SetShader(m.Look);
        }

        /// The Settings words for entry i (the same Loc keys the Settings dropdown uses), the entry's id if the table has none.
        public static string MenuName(int i) => LocName(LookProfile.MenuKey(i), LookProfile.MenuId(i));

        static string LocName(string key, string fallback)
        {
            string t = Loc.T(key);
            return string.IsNullOrEmpty(t) || t == key ? fallback : t;
        }

        // ---- the Ship list (slice 5): which looks Settings ships, in what order. The default is kr0's call (GDD-D276): never moved from here.

        /// The shipped looks file in this project (Editor only: the Save button writes it).
        public static string ShippedFilePath => Path.Combine(Application.dataPath, "Hardlight", "Resources", "Looks", "shipped-looks.json");
        /// The Review Desk's questions file in the repo (Editor only: "Propose as default" appends to it).
        public static string QuestionsPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "review", "questions.json"));

        static string Js(string s)
        {
            var sb = new System.Text.StringBuilder("\"");
            foreach (char c in s ?? "")
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': break;
                    case '\t': sb.Append("\\t"); break;
                    default: if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4")); else sb.Append(c); break;
                }
            return sb.Append('"').ToString();
        }

        static string Slug(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in (s ?? "").ToLowerInvariant()) sb.Append((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') ? c : '-');
            return sb.ToString().Trim('-');
        }

        /// review/questions.json's text with a new open question asking kr0 to make entry i the default look (plan question 8: a new default stays kr0's
        /// call on the Review Desk). Null when entry i is already the default, is hidden, or the same question (id q-default-look-<id>-<date>) is there.
        /// Only appends: never touches the default, the shipped file or another item.
        public static string ProposeDefaultQuestion(string questionsJson, ShippedLooks d, int i, string date, out string id)
        {
            id = "";
            if (string.IsNullOrEmpty(questionsJson) || d?.looks == null || i < 0 || i >= d.looks.Length) return null;
            var e = d.looks[i];
            if (e == null || e.hidden || e.id == d.defaultLook) return null;
            id = "q-default-look-" + Slug(e.id) + "-" + Slug(date);
            if (questionsJson.Contains("\"" + id + "\"")) return null;
            ShippedLook cur = null;
            foreach (var x in d.looks) if (x != null && x.id == d.defaultLook) cur = x;
            string name = LocName(e.name, e.id), curName = cur != null ? LocName(cur.name, cur.id) : d.defaultLook;
            const string I = "      ";
            var q = new System.Text.StringBuilder();
            q.Append("    {\n");
            q.Append(I).Append("\"id\": ").Append(Js(id)).Append(",\n");
            q.Append(I).Append("\"kind\": \"question\",\n");
            q.Append(I).Append("\"title\": ").Append(Js("Default look: " + name + " instead of " + curName + "?")).Append(",\n");
            q.Append(I).Append("\"ask\": ").Append(Js("Proposed from the Sandbox Look tab's Ship list (plan 2026-12-09-sandbox-redesign, question 8). Make " + name + " (" + e.id + ": look " + e.look + ", style " + e.style + ") the look every player starts on, in place of " + curName + " (GDD-D276)? A yes needs a GDD decision row and a code change (LookProfile.DefaultShader and DefaultStyle, a new shader key so saved picks reset, and the file's defaultLook); the Sandbox never changes the default itself.")).Append(",\n");
            q.Append(I).Append("\"options\": [\n");
            q.Append(I).Append("  ").Append(Js("Yes, make " + name + " the default")).Append(",\n");
            q.Append(I).Append("  ").Append(Js("No, keep " + curName)).Append(",\n");
            q.Append(I).Append("  ").Append(Js("Answer in note")).Append("\n");
            q.Append(I).Append("],\n");
            q.Append(I).Append("\"links\": [\n");
            q.Append(I).Append("  \"unity/Assets/Hardlight/Resources/Looks/shipped-looks.json\",\n");
            q.Append(I).Append("  \"design/plans/2026-12-09-sandbox-redesign.md\"\n");
            q.Append(I).Append("],\n");
            q.Append(I).Append("\"from\": \"sandbox\",\n");
            q.Append(I).Append("\"added\": ").Append(Js(date)).Append(",\n");
            q.Append(I).Append("\"status\": \"open\"\n");
            q.Append("    }");
            int items = questionsJson.IndexOf("\"items\"", StringComparison.Ordinal);
            int close = questionsJson.LastIndexOf(']');
            if (items < 0 || close < items) return null;
            int open = questionsJson.IndexOf('[', items);
            int last = questionsJson.LastIndexOf('}', close);
            if (open < 0 || open > close) return null;
            if (last > open) return questionsJson.Substring(0, last + 1) + ",\n" + q + questionsJson.Substring(last + 1);
            return questionsJson.Substring(0, open + 1) + "\n" + q + "\n  " + questionsJson.Substring(close);
        }

        public static string ProfileDir => Path.Combine(Application.persistentDataPath, "sandbox", "looks");
        /// The repo folder an explicit Export writes to (Editor only: Assets/../../tuning-runs/looks).
        public static string ExportDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "tuning-runs", "looks"));

        /// A file-safe profile name: letters, digits, dash and underscore; spaces become dashes; empty when nothing is left.
        public static string SafeName(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in s ?? "") { if (char.IsLetterOrDigit(c) || c == '-' || c == '_') sb.Append(c); else if (c == ' ') sb.Append('-'); }
            return sb.ToString();
        }

        public static string Save(string dir, string name, LookSnapshot snap)
        {
            string n = SafeName(name);
            if (n.Length == 0) throw new ArgumentException("name the look first");
            Directory.CreateDirectory(dir);
            snap.name = n;
            string path = Path.Combine(dir, n + ".json");
            File.WriteAllText(path, LookProfile.ToJson(snap));
            return path;
        }

        public static string[] Names(string dir)
        {
            if (!Directory.Exists(dir)) return new string[0];
            var l = new List<string>();
            foreach (var f in Directory.GetFiles(dir, "*.json")) l.Add(Path.GetFileNameWithoutExtension(f));
            l.Sort(StringComparer.OrdinalIgnoreCase);
            return l.ToArray();
        }

        public static bool TryLoad(string dir, string name, out LookSnapshot snap)
        {
            snap = null;
            string path = Path.Combine(dir, SafeName(name) + ".json");
            return File.Exists(path) && LookProfile.TryFromJson(File.ReadAllText(path), out snap);
        }

        public static bool Delete(string dir, string name)
        {
            string path = Path.Combine(dir, SafeName(name) + ".json");
            if (!File.Exists(path)) return false;
            File.Delete(path); return true;
        }

        // ---- the tab
        readonly Action<string> say;
        string profileName = "my-look";
        string[] saved = new string[0];
        string pendingDelete = "";
        LookSnapshot slotA, slotB; bool showingB;
        bool tunablesShut, switchesShut = true, profilesShut, shipShut = true;
        ShippedLooks ship;   // the Ship list being edited (a copy; LookProfile.UseShipped applies it)
        bool shipDirty;
        static readonly Color Orange = new Color(1f, 0.62f, 0.2f);

        public SandboxLook(Action<string> status) { say = status ?? (_ => { }); LookProfile.LoadShipped(); Refresh(); }   // built in SandboxApp.Start: never from a field initialiser

        void Refresh() { try { saved = Names(ProfileDir); } catch (Exception) { saved = new string[0]; } }

        /// Quick A/B (no key): the first press stores the look now as A, the second as B; Swap then shows the other one.
        void SwapAB()
        {
            if (slotA == null || slotB == null) return;
            showingB = !showingB;
            LookProfile.Apply(showingB ? slotB : slotA);
            say("Look " + (showingB ? "B" : "A") + ": " + MenuName(LookProfile.MenuIndex));
        }

        public void Draw()
        {
            GUILayout.Label("SHADER LOOK  (Settings list; a pick here changes this raid only)", LabUi.Heading);
            GUILayout.Label("Picks and sliders go through LookProfile like the `look` console and do not touch your Settings shader pick. Only the Save into game slot buttons below write PlayerPrefs.", LabUi.Small, LabUi.Fit);
            int now = LookProfile.MenuIndex;
            for (int i = 0; i < LookProfile.Menu.Length; i++) if (LabUi.Select(i == now, MenuName(i))) { Pick(i); say("Look: " + MenuName(i) + " (this raid only, Settings untouched)"); }
            GUILayout.Label("Describe: " + LookProfile.Describe(), LabUi.Small, LabUi.Fit);

            GUILayout.Label("COMPARE A / B", LabUi.Heading);
            GUILayout.BeginHorizontal();
            if (LabUi.Btn(slotA == null ? "Set A = this look" : "Set A = this look (replace)")) { slotA = LookProfile.Capture(); showingB = false; say("A stored: " + MenuName(now)); }
            if (LabUi.Btn(slotB == null ? "Set B = this look" : "Set B = this look (replace)")) { slotB = LookProfile.Capture(); showingB = true; say("B stored: " + MenuName(now)); }
            GUILayout.EndHorizontal();
            GUI.enabled = slotA != null && slotB != null;
            if (LabUi.Btn(showingB ? "Swap: showing B, go to A" : "Swap: showing A, go to B")) SwapAB();
            GUI.enabled = true;
            GUILayout.Label("A, B keep the whole look with its tunables and switches. Pick a look, tweak it, Set A; pick another, Set B; then Swap.", LabUi.Small, LabUi.Fit);

            if (LabUi.Btn((tunablesShut ? "+ " : "- ") + "TUNABLES", LabUi.Heading)) tunablesShut = !tunablesShut;
            if (!tunablesShut)
            {
                GUILayout.Label("Flat applies to the Flat, Soft cel and Flat Kit looks; Cel to Cel and Cel all; World to every look. Each \"r\" resets that row to its game default.", LabUi.Small, LabUi.Fit);
                foreach (var t in Tunables) DrawTunable(t);
                DrawNight();
                bool warm = LookProfile.KitWarm;
                if (LabUi.Check(warm, "kitwalls warm (off: slate)") != warm) LookProfile.SetKitWalls(warm ? "slate" : "warm");
                if (LabUi.Btn("Reset every tunable and switch (look new)")) { LookProfile.SetAll(true); LookProfile.SetStateFleet(2); say("Look reset to the defaults (shader pick kept)"); }
            }

            if (LabUi.Btn((switchesShut ? "+ " : "- ") + "SWITCHES (A/B, " + LookProfile.SnapshotSwitches.Length + ")", LabUi.Heading)) switchesShut = !switchesShut;
            if (!switchesShut)
                foreach (var n in LookProfile.SnapshotSwitches)
                {
                    bool on = LookProfile.Get(n);
                    if (LabUi.Check(on, n) != on) LookProfile.Set(n, !on);
                }

            if (LabUi.Btn((profilesShut ? "+ " : "- ") + "LOOK PROFILES", LabUi.Heading)) profilesShut = !profilesShut;
            if (!profilesShut) DrawProfiles();

            if (LabUi.Btn((shipShut ? "+ " : "- ") + "SHIP LIST  (which looks Settings ships)", LabUi.Heading)) shipShut = !shipShut;
            if (!shipShut) DrawShip();
        }

        void DrawShip()
        {
            if (ship == null) { LookProfile.LoadShipped(); ship = LookProfile.ShippedCopy(); shipDirty = false; }
            GUILayout.Label("Tick Ship to keep a look in the game's Settings list, Up and Down to order it. Apply tries the list in this run (Settings and Y follow it); Save writes " + LookProfile.ShippedAssetPath + " (Editor only). The default look is kr0's call (GDD-D276): it cannot be hidden here; Propose asks kr0 on the Review Desk.", LabUi.Small, LabUi.Fit);
            GUILayout.Label("Source: " + (LookProfile.ShippedFromFile ? "shipped-looks.json" : "the code table (" + (string.IsNullOrEmpty(LookProfile.ShippedProblem) ? "file not read" : LookProfile.ShippedProblem) + ")") + (shipDirty ? "  ·  unsaved changes" : ""), LabUi.Small, LabUi.Fit);
            for (int i = 0; i < ship.looks.Length; i++)
            {
                var e = ship.looks[i]; if (e == null) continue;
                bool isDefault = e.id == ship.defaultLook;
                GUILayout.BeginHorizontal();
                GUI.enabled = !isDefault;
                bool on = !e.hidden, nv = LabUi.Check(on, LocName(e.name, e.id) + (isDefault ? "  (default)" : ""));
                if (nv != on && LookProfile.SetShippedHidden(ship, i, !nv)) shipDirty = true;
                GUI.enabled = i > 0;
                if (LabUi.Btn("Up", LabUi.Mini, GUILayout.Width(40)) && LookProfile.MoveShipped(ship, i, -1)) shipDirty = true;
                GUI.enabled = i < ship.looks.Length - 1;
                if (LabUi.Btn("Dn", LabUi.Mini, GUILayout.Width(40)) && LookProfile.MoveShipped(ship, i, 1)) shipDirty = true;
                GUI.enabled = Application.isEditor && !isDefault && !e.hidden;
                if (LabUi.Btn("Propose", LabUi.Mini, GUILayout.Width(70))) Propose(i);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            bool valid = LookProfile.ValidateShipped(ship, out var why);
            if (!valid) GUILayout.Label("Not valid: " + why, LabUi.Small, LabUi.Fit);
            GUILayout.BeginHorizontal();
            GUI.enabled = valid;
            if (LabUi.Btn("Apply (this run)")) { LookProfile.UseShipped(ship); say("Ship list applied to this run (Settings untouched on disk)"); }
#if UNITY_EDITOR
            if (LabUi.Btn(shipDirty ? "Save shipped-looks.json *" : "Save shipped-looks.json")) SaveShip();
#endif
            GUI.enabled = true;
            if (LabUi.Btn("Revert")) { ship = null; say("Ship list: back to the loaded list"); }
            GUILayout.EndHorizontal();
            if (!Application.isEditor) GUILayout.Label("Save and Propose need the Editor (they write the repo).", LabUi.Small, LabUi.Fit);
        }

#if UNITY_EDITOR
        void SaveShip()
        {
            if (!LookProfile.ValidateShipped(ship, out var why)) { say("Not saved: " + why); return; }
            try
            {
                File.WriteAllText(ShippedFilePath, LookProfile.ShippedToJson(ship) + "\n");
                UnityEditor.AssetDatabase.ImportAsset(LookProfile.ShippedAssetPath);
                LookProfile.UseShipped(ship); shipDirty = false;
                say("Saved " + LookProfile.ShippedAssetPath + " (check it in on purpose; npm test checks it)");
            }
            catch (Exception e) { say("Not saved: " + e.Message); }
        }
#endif

        void Propose(int i)
        {
            try
            {
                string path = QuestionsPath;
                if (!File.Exists(path)) { say("No review/questions.json here (Editor in the repo only)"); return; }
                string text = ProposeDefaultQuestion(File.ReadAllText(path), ship, i, DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), out var id);
                if (text == null) { say(string.IsNullOrEmpty(id) ? "Nothing to propose" : "Already asked today: " + id); return; }
                File.WriteAllText(path, text);
                say("Asked kr0 on the Review Desk: " + id + " (the default is unchanged; run npm test, then push)");
            }
            catch (Exception e) { say("Not proposed: " + e.Message); }
        }

        void DrawNight()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("night", GUILayout.Width(64));
            foreach (NightMode m in Enum.GetValues(typeof(NightMode)))
                if (LabUi.Select(LookProfile.NightSwitch == m, m.ToString())) { if (m == NightMode.Fixed) LookProfile.SetNight(NightMode.Fixed, LookProfile.FixedBlend); else LookProfile.SetNight(m); }
            GUILayout.EndHorizontal();
            if (LookProfile.NightSwitch == NightMode.Fixed)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("blend", GUILayout.Width(64));
                float v = LookProfile.FixedBlend, nv = GUILayout.HorizontalSlider(v, 0f, 1f);
                if (!Mathf.Approximately(nv, v)) LookProfile.SetNight(NightMode.Fixed, nv);
                GUILayout.Label(nv.ToString("0.##", CultureInfo.InvariantCulture), GUILayout.Width(52));
                GUILayout.EndHorizontal();
            }
        }

        void DrawTunable(Tunable t)
        {
            float v = t.Get(); bool changed = Mathf.Abs(v - t.Default) > 1e-3f;
            GUI.contentColor = changed ? Orange : Color.white;
            GUILayout.BeginHorizontal();
            GUILayout.Label(t.Key, GUILayout.Width(92));
            GUILayout.Label(t.Tag, LabUi.Small, GUILayout.Width(38));
            float nv = GUILayout.HorizontalSlider(v, t.Min, t.Max);
            if (t.Int) nv = Mathf.Round(nv);
            if (!Mathf.Approximately(nv, v)) t.Set(nv);
            GUILayout.Label(t.Get().ToString("0.###", CultureInfo.InvariantCulture), GUILayout.Width(46));
            GUI.contentColor = Color.white;
            if (LabUi.Btn("r", LabUi.Mini, GUILayout.Width(26))) t.Set(t.Default);
            GUILayout.EndHorizontal();
        }

        void DrawProfiles()
        {
            GUILayout.Label("Scratch profiles live under sandbox/looks in the game's data folder (this machine, not the repo).", LabUi.Small, LabUi.Fit);
            GUILayout.BeginHorizontal();
            GUI.SetNextControlName(NameField); profileName = LabUi.Field(profileName);
            if (LabUi.Btn("Save look", GUILayout.Width(96)))
            {
                try { Save(ProfileDir, profileName, LookProfile.Capture()); Refresh(); say("Saved look profile " + SafeName(profileName)); }
                catch (Exception e) { say("Not saved: " + e.Message); }
            }
            GUILayout.EndHorizontal();
            foreach (var n in saved)
            {
                GUILayout.BeginHorizontal();
                if (LabUi.Btn("Load " + n))
                {
                    if (TryLoad(ProfileDir, n, out var s)) { LookProfile.Apply(s); profileName = n; say("Loaded look " + n + " (this raid only, Settings untouched)"); }
                    else say("Could not read look " + n);
                }
                if (Application.isEditor && LabUi.Btn("Export", LabUi.Mini, GUILayout.Width(62)))
                {
                    try { if (TryLoad(ProfileDir, n, out var s)) { var p = Save(ExportDir, n, s); say("Exported to " + p); } }
                    catch (Exception e) { say("Not exported: " + e.Message); }
                }
                if (pendingDelete == n)
                {
                    if (LabUi.Btn("Sure?", LabUi.Mini, GUILayout.Width(62))) { Delete(ProfileDir, n); pendingDelete = ""; Refresh(); say("Deleted look " + n); }
                }
                else if (LabUi.Btn("Delete", LabUi.Mini, GUILayout.Width(62))) pendingDelete = n;
                GUILayout.EndHorizontal();
            }
            if (saved.Length == 0) GUILayout.Label("No saved looks yet.", LabUi.Small, LabUi.Fit);
            if (Application.isEditor) GUILayout.Label("Export copies the file to tuning-runs/looks/ in the repo (check it in on purpose).", LabUi.Small, LabUi.Fit);

            GUILayout.Label("SAVE INTO A GAME LOOK SLOT  (writes PlayerPrefs, like Settings)", LabUi.Heading);
            GUILayout.Label("This writes the real game's look slot on this machine: the slot keeps the shader, style and eight tunables (steps, shadow, grade, band, lines, grime, sodium, rain) and becomes your picked profile.", LabUi.Small, LabUi.Fit);
            GUILayout.BeginHorizontal();
            for (int n = 0; n < LookProfile.Slots; n++)
                if (LabUi.Btn("Slot " + (n + 1) + (LookProfile.SlotSet(n, out _) ? " (full)" : " (empty)"))) { LookProfile.SaveSlot(n); say("Wrote game look slot " + (n + 1) + " (PlayerPrefs)"); }
            GUILayout.EndHorizontal();
        }
    }
}
