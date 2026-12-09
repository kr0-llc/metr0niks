using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Hardlight.Lab;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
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

        /// One slider: a tunable LookProfile already exposes. Set goes through the console setter (clamped there, wider than the slider); Min..Max (or MaxFn) is the
        /// recommended range (tech-artist 2026-12-09), Step what a drag snaps to. Rebuild: the value only shows after the dressing is built again (applied on release).
        public sealed class Tunable
        {
            public string Key, Tag; public float Min, Max, Default, Step; public bool Int, Rebuild, Buttons; public Func<float> MaxFn; public Func<float> Get; public Action<float> Set;
            public float Hi => MaxFn != null ? MaxFn() : Max;
        }

        static string Inv(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);

        /// Every live tunable, in the order of the console help. Ranges and steps are the tech-artist's (feedback/synthetic/tech-artist/2026-12-09-sandbox-look-tab.md); the console clamps stay wider.
        public static readonly Tunable[] Tunables =
        {
            new Tunable { Key = "flatsteps", Tag = "Flat only", Min = 1, Max = 4, Step = 1, Default = LookProfile.DefaultFlatSteps, Int = true, Get = () => LookProfile.FlatSteps, Set = v => LookProfile.SetFlatValue("flatsteps", Inv(v)) },
            new Tunable { Key = "flatshadow", Tag = "Flat only", Min = 0.3f, Max = 0.8f, Step = 0.05f, Default = LookProfile.DefaultFlatShadow, Get = () => LookProfile.FlatShadow, Set = v => LookProfile.SetFlatValue("flatshadow", Inv(v)) },
            new Tunable { Key = "flatgrade", Tag = "Flat/Soft/Kit", Min = 0, Max = 1, Step = 0.05f, Default = LookProfile.DefaultFlatGrade, Get = () => LookProfile.FlatGrade, Set = v => LookProfile.SetFlatValue("flatgrade", Inv(v)) },
            new Tunable { Key = "celband", Tag = "Cel, Cel all", Min = 0.15f, Max = 0.75f, Step = 0.025f, Default = LookProfile.DefaultCelBand, Get = () => LookProfile.CelBand, Set = v => LookProfile.SetCelValue("celband", Inv(v)) },
            new Tunable { Key = "celline", Tag = "Cel/Flat/Soft lines", Min = 2, Max = 10, Step = 0.5f, Default = LookProfile.DefaultCelLine, Get = () => LookProfile.CelLine, Set = v => LookProfile.SetCelValue("celline", Inv(v)) },
            new Tunable { Key = "celenemy", Tag = "Cel/Flat/Soft lines", Min = 1, Max = 8, Step = 0.25f, MaxFn = () => Mathf.Min(LookProfile.CelLine, 8f), Default = LookProfile.DefaultCelEnemyLine, Get = () => LookProfile.CelEnemyLine, Set = v => LookProfile.SetCelValue("celenemy", Inv(v)) },
            new Tunable { Key = "facadefade", Tag = "Needs a district map", Min = 60, Max = 220, Step = 10, Default = LookProfile.DefaultFacadeFade, Get = () => LookProfile.FacadeFade, Set = v => LookProfile.SetFacadeValue("facadefade", Inv(v)) },
            new Tunable { Key = "sodium", Tag = "Needs night + a map", Min = 0, Max = 1.5f, Step = 0.05f, Default = LookProfile.DefaultSodium, Get = () => LookProfile.Sodium, Set = v => LookProfile.SetFacadeValue("sodium", Inv(v)) },
            new Tunable { Key = "roofvariety", Tag = "Rebuilds on release", Min = 0, Max = 1, Step = 0.1f, Rebuild = true, Default = LookProfile.DefaultRoofVariety, Get = () => LookProfile.RoofVariety, Set = v => LookProfile.SetFacadeValue("roofvariety", Inv(v)) },
            new Tunable { Key = "grime", Tag = "Needs a district map", Min = 0, Max = 2, Step = 0.1f, Default = LookProfile.DefaultGrime, Get = () => LookProfile.Grime, Set = v => LookProfile.SetFacadeValue("grime", Inv(v)) },
            new Tunable { Key = "lineweight", Tag = "Ink lines, not Kit", Min = 0, Max = 1, Step = 0.05f, Default = LookProfile.DefaultLineWeight, Get = () => LookProfile.LineWeight, Set = v => LookProfile.SetLineWeight(Inv(v)) },
            new Tunable { Key = "statefleet", Tag = "State units", Min = 0, Max = 2, Step = 1, Default = 2, Int = true, Buttons = true, Get = () => LookProfile.StateFleet, Set = v => LookProfile.SetStateFleet(Mathf.RoundToInt(v)) },
        };

        /// The Ink look's lines (HlLook.ActorLine, EnemyLine, Silhouette, Interior), kept in LookProfile (and the snapshot) so InkGrade does not overwrite them. They raise no Changed.
        public static readonly Tunable[] InkTunables =
        {
            new Tunable { Key = "actorline", Tag = "Ink look only", Min = 2, Max = 10, Step = 0.5f, Default = LookProfile.DefaultInkActorLine, Get = () => LookProfile.InkActorLine, Set = v => LookProfile.SetInkLine("actorline", v) },
            new Tunable { Key = "enemyline", Tag = "Ink look only", Min = 1, Max = 8, Step = 0.25f, MaxFn = () => Mathf.Min(LookProfile.InkActorLine, 8f), Default = LookProfile.DefaultInkEnemyLine, Get = () => LookProfile.InkEnemyLine, Set = v => LookProfile.SetInkLine("enemyline", v) },
            new Tunable { Key = "silhouette", Tag = "World lines, not Kit", Min = 1, Max = 6, Step = 0.25f, Default = LookProfile.DefaultInkSilhouette, Get = () => LookProfile.InkSilhouette, Set = v => LookProfile.SetInkLine("silhouette", v) },
            new Tunable { Key = "interior", Tag = "World lines, not Kit", Min = 0.5f, Max = 2, Step = 0.1f, Default = LookProfile.DefaultInkInterior, Get = () => LookProfile.InkInterior, Set = v => LookProfile.SetInkLine("interior", v) },
        };

        /// The switches whose value only shows after the dressing is built again (the console rebuilds after these words too, DevConsole `look`).
        public static bool NeedsRebuild(string switchName)
        {
            switch ((switchName ?? "").ToLowerInvariant().Replace("-", "").Replace("_", ""))
            {
                case "decals": case "signrule": case "kinds": case "boards": case "props": case "boardwords": return true;
                default: return false;
            }
        }

        /// The raid's dressing built again on the same district (what the console does after those words). Nothing to do without a raid.
        public static void RebuildDressing()
        {
            var r = HlRunner.Instance;
            var d = r != null && r.FeelLayer != null ? r.FeelLayer.Dressing : null;
            if (d != null) d.Rebuild();
        }

        /// What the live predicates read, as plain values (so the tests can set every case).
        public struct LookState
        {
            public ShaderLook Shader;
            public bool Pack, InkV2, CelSwitch, Neon, Facade, StateSkin, NightMayShow, District;
            public bool Flat => Shader == ShaderLook.Flat || Shader == ShaderLook.SoftCel || Shader == ShaderLook.FlatKit;
            /// Flat Kit with the pack in the build: its materials draw their own outline and our lines are off (_HlNoLines).
            public bool FlatKit => Shader == ShaderLook.FlatKit && Pack;
            public bool CelActive => InkV2 && CelSwitch && (Shader == ShaderLook.Cel || Shader == ShaderLook.CelAll);

            /// The look now. district: the loaded map has facade walls (not the Open Arena).
            public static LookState Now(bool district)
            {
                bool night = LookProfile.NightSwitch == NightMode.On || LookProfile.NightSwitch == NightMode.Auto || (LookProfile.NightSwitch == NightMode.Fixed && LookProfile.FixedBlend > 0.05f);
                return new LookState
                {
                    Shader = LookProfile.Shader, Pack = HlFlatKitSwap.Available, InkV2 = HlLook.InkV2, CelSwitch = LookProfile.Cel, Neon = LookProfile.Neon,
                    Facade = LookProfile.Facade, StateSkin = LookProfile.StateSkin, NightMayShow = night, District = district,
                };
            }
        }

        /// Does this tunable change a pixel under the look now (tech-artist 2026-12-09, from the code paths: HlInkLit, HlInkOutline, HlLook.LateUpdate)? why says what it needs when not.
        public static bool Live(string key, in LookState s, out string why)
        {
            why = "";
            switch (key)
            {
                case "flatsteps": case "flatshadow":
                    if (s.Shader != ShaderLook.Flat) { why = "Flat look only (Soft cel and Flat Kit shade their own bands)"; return false; }
                    return true;
                case "flatgrade":
                    if (!s.Flat) { why = "needs Flat, Soft cel or Flat Kit"; return false; }
                    return true;
                case "celband":
                    if (!s.CelActive) { why = "needs Cel or Cel all with the cel switch on"; return false; }
                    return true;
                case "celline": case "celenemy":
                    if (s.FlatKit) { why = "Flat Kit draws its own outline"; return false; }
                    if (!s.InkV2) { why = "Plain has no ink lines"; return false; }
                    if (!(s.CelActive || s.Flat)) { why = "needs Cel, Cel all, Flat or Soft cel (Ink uses the Ink lines)"; return false; }
                    return true;
                case "lineweight": case "silhouette": case "interior":
                    if (s.FlatKit) { why = "Flat Kit draws its own outline"; return false; }
                    if (!s.InkV2) { why = "Plain has no ink lines"; return false; }
                    return true;
                case "actorline": case "enemyline":
                    if (s.FlatKit) { why = "Flat Kit draws its own outline"; return false; }
                    if (!s.InkV2) { why = "Plain has no ink lines"; return false; }
                    if (s.CelActive || s.Flat) { why = "the Ink look only (Cel and Flat use the cel lines)"; return false; }
                    return true;
                case "facadefade": case "grime": case "sodium":
                    if (!s.Facade) { why = "the facade switch is off"; return false; }
                    if (!s.District) { why = "needs a district map (the Open Arena has no facades)"; return false; }
                    if (key == "sodium" && !s.Neon) { why = "the neon switch is off"; return false; }
                    if (key == "sodium" && !s.NightMayShow) { why = "needs night (night On, or Fixed above 0)"; return false; }
                    return true;
                case "statefleet":
                    if (!s.StateSkin) { why = "the stateskin switch is off"; return false; }
                    return true;
                default: return true;
            }
        }

        /// A slider value snapped to its step from lo (so 4.4731 reads 4.5), kept inside lo..hi. Step 0 or less leaves the value, only clamped.
        public static float Snap(float v, float lo, float hi, float step)
        {
            if (float.IsNaN(v)) return lo;
            if (step > 0f) v = lo + Mathf.Round((v - lo) / step) * step;
            return Mathf.Clamp(v, lo, hi < lo ? lo : hi);
        }

        /// Lets a slider commit about every 10 Hz while dragging (every commit raises LookProfile.Changed, which swaps materials under Flat Kit); the release commits the last value.
        public sealed class CommitGate
        {
            public const float Every = 0.1f;
            float last = float.NegativeInfinity;
            public bool Ready(float now) { if (now - last < Every) return false; last = now; return true; }
        }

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
            if (items < 0) return null;
            int open = questionsJson.IndexOf('[', items);
            int close = open < 0 ? -1 : MatchingBracket(questionsJson, open);
            if (open < 0 || close < 0) return null;
            int last = questionsJson.LastIndexOf('}', close);
            if (last > open) return questionsJson.Substring(0, last + 1) + ",\n" + q + questionsJson.Substring(last + 1);
            return questionsJson.Substring(0, open + 1) + "\n" + q + "\n  " + questionsJson.Substring(close);
        }

        /// The index of the ] that closes the [ at open (strings and escapes skipped), -1 when it never closes. So the items array need not be the file's last key.
        static int MatchingBracket(string t, int open)
        {
            int depth = 0; bool str = false;
            for (int i = open; i < t.Length; i++)
            {
                char c = t[i];
                if (str) { if (c == '\\') i++; else if (c == '"') str = false; continue; }
                if (c == '"') str = true;
                else if (c == '[') depth++;
                else if (c == ']' && --depth == 0) return i;
            }
            return -1;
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
        int pendingSlot = -1;   // a full game look slot waiting for its second click
        /// Set by SandboxApp: the loaded map has facade walls (not the Open Arena); the Look test button's action (null: the button is greyed).
        public Func<bool> DistrictMap; public Action OnLookTest;
        sealed class Pending { public float Value; public Action<float> Set; public bool Rebuild; }
        readonly Dictionary<string, Pending> drag = new Dictionary<string, Pending>();   // slider values moved but not yet committed (about 10 Hz while dragging, the last one on release)
        readonly CommitGate gate = new CommitGate();
        static readonly Color Orange = new Color(1f, 0.62f, 0.2f);

        public SandboxLook(Action<string> status) { say = status ?? (_ => { }); LookProfile.LoadShipped(); Refresh(); }   // built in SandboxApp.Start: never from a field initialiser

        void Refresh() { try { saved = Names(ProfileDir); } catch (Exception) { saved = new string[0]; } }

        /// Quick A/B (no key): the first press stores the look now as A, the second as B; Swap then shows the other one.
        void SwapAB()
        {
            if (slotA == null || slotB == null) return;
            showingB = !showingB;
            LookProfile.Apply(showingB ? slotB : slotA);
            RebuildDressing();   // an A/B whose difference is a rebuild-only switch shows only after the dressing is built again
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
                var st = LookState.Now(DistrictMap == null || DistrictMap());
                GUILayout.Label("A row is greyed (with the reason) when the look now does not use it. Sliders snap to a step and the game takes the value about 10 times a second while you drag, and once on release. Each \"r\" resets that row to its game default.", LabUi.Small, LabUi.Fit);
                foreach (var t in Tunables) DrawTunable(t, st);
                GUILayout.Label("INK LINES  (px at 1080p; the Ink look and the world lines)", LabUi.Heading);
                foreach (var t in InkTunables) DrawTunable(t, st);
                DrawNight();
                DrawRainQuality();
                bool warm = LookProfile.KitWarm;
                if (LabUi.Check(warm, "kitwalls warm (off: slate)") != warm) LookProfile.SetKitWalls(warm ? "slate" : "warm");
                if (LabUi.Btn("Reset every tunable and switch (look new)")) { drag.Clear(); LookProfile.ResetLook(); RebuildDressing(); say("Every tunable and switch is back to its game default (shader pick kept)"); }
                GUI.enabled = OnLookTest != null;
                if (LabUi.Btn("Look test: Undercity at night 0.8")) OnLookTest();
                GUI.enabled = true;
                GUILayout.Label("Look test loads the Undercity as Walk and holds night at 0.8, so the facade, sodium and grime rows have walls to act on.", LabUi.Small, LabUi.Fit);
            }

            if (LabUi.Btn((switchesShut ? "+ " : "- ") + "SWITCHES (A/B, " + LookProfile.SnapshotSwitches.Length + ")", LabUi.Heading)) switchesShut = !switchesShut;
            if (!switchesShut)
                foreach (var n in LookProfile.SnapshotSwitches)
                {
                    bool on = LookProfile.Get(n);
                    if (LabUi.Check(on, n + (NeedsRebuild(n) ? "   (rebuilds)" : "")) != on) { LookProfile.Set(n, !on); if (NeedsRebuild(n)) RebuildDressing(); }
                }

            if (LabUi.Btn((profilesShut ? "+ " : "- ") + "LOOK PROFILES", LabUi.Heading)) profilesShut = !profilesShut;
            if (!profilesShut) DrawProfiles();

            if (LabUi.Btn((shipShut ? "+ " : "- ") + "SHIP LIST  (which looks Settings ships)", LabUi.Heading)) shipShut = !shipShut;
            if (!shipShut) DrawShip();

            // the release (or no button held at a repaint) commits what the throttle held back; after the controls, so the layout of this pass is never changed under them
            var e = Event.current;
            if (drag.Count > 0 && (e.rawType == EventType.MouseUp || (e.type == EventType.Repaint && GUIUtility.hotControl == 0))) CommitAll();
        }

        /// Commits every held slider value (one setter call each, so one Changed each) and builds the dressing once when one of them needs it.
        void CommitAll()
        {
            bool rebuild = false;
            var held = new List<Pending>(drag.Values); drag.Clear();
            foreach (var p in held) { p.Set(p.Value); rebuild |= p.Rebuild; }
            if (rebuild) RebuildDressing();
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
#if UNITY_EDITOR
                GUI.enabled = !isDefault && !e.hidden;
                if (LabUi.Btn("Propose", LabUi.Mini, GUILayout.Width(70))) Propose(i);
#endif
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
#if !UNITY_EDITOR
            GUILayout.Label("Save and Propose need the Editor (they write the repo).", LabUi.Small, LabUi.Fit);
#endif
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

#if UNITY_EDITOR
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
#endif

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
                float v = LookProfile.FixedBlend;
                float nv = Slide("night.blend", v, 0f, 1f, 0.05f, x => LookProfile.SetNight(NightMode.Fixed, x), false, out _);
                GUILayout.Label(nv.ToString("0.##", CultureInfo.InvariantCulture), GUILayout.Width(52));
                GUILayout.EndHorizontal();
            }
        }

        /// Rain auto, on or off, and the quality low or high (LookProfile.SetQuality: no bloom, LUT, spill lights or rain).
        void DrawRainQuality()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("rain", GUILayout.Width(64));
            string[] rain = { "auto", "on", "off" };
            for (int m = 0; m < rain.Length; m++) if (LabUi.Select(LookProfile.RainMode == m, rain[m])) LookProfile.SetRainMode(m);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("quality", GUILayout.Width(64));
            if (LabUi.Select(!LookProfile.LowQuality, "high")) LookProfile.SetQuality(false);
            if (LabUi.Select(LookProfile.LowQuality, "low")) LookProfile.SetQuality(true);
            GUILayout.EndHorizontal();
        }

        /// One slider that snaps to its step and does not call set on every drag event: set runs about 10 times a second (the gate) and once more on release (CommitAll).
        /// A value outside lo..hi (a snapshot or the console can hold one) is shown at the end and left alone until the slider is moved.
        float Slide(string id, float v, float lo, float hi, float step, Action<float> set, bool rebuild, out bool outside)
        {
            float shown = drag.TryGetValue(id, out var p) ? p.Value : v;
            outside = shown < lo - 1e-4f || shown > hi + 1e-4f;
            float at = Mathf.Clamp(shown, lo, hi < lo ? lo : hi);
            float nv = GUILayout.HorizontalSlider(at, lo, hi < lo ? lo : hi, LabUi.Fit);
            if (Mathf.Approximately(nv, at)) return shown;
            nv = Snap(nv, lo, hi, step);
            if (Mathf.Approximately(nv, shown)) return shown;
            if (rebuild) drag[id] = new Pending { Value = nv, Set = set, Rebuild = true };   // a rebuild is a heavy CPU step: only on release
            else if (gate.Ready(Time.unscaledTime)) { drag.Remove(id); set(nv); }
            else drag[id] = new Pending { Value = nv, Set = set };
            return nv;
        }

        // Two lines a row (key, what it changes, value and reset; then the slider across the panel) so nothing runs off the 380 wide panel (reviewer finding 5).
        void DrawTunable(Tunable t, LookState st)
        {
            bool live = Live(t.Key, st, out string why);
            float v = t.Get(); bool changed = Mathf.Abs(v - t.Default) > 1e-3f;
            float lo = t.Min, hi = Mathf.Max(lo, t.Hi);
            GUI.enabled = live;
            GUI.contentColor = changed ? Orange : Color.white;
            GUILayout.BeginHorizontal();
            GUILayout.Label(t.Key, GUILayout.Width(88));
            GUILayout.Label(t.Tag, LabUi.Small, LabUi.Fit);
            string shown = (drag.TryGetValue(t.Key, out var held) ? held.Value : v).ToString("0.###", CultureInfo.InvariantCulture);
            GUILayout.Label(shown, GUILayout.Width(50));
            if (LabUi.Btn("r", LabUi.Mini, GUILayout.Width(26))) { drag.Remove(t.Key); t.Set(t.Default); if (t.Rebuild) RebuildDressing(); }
            GUILayout.EndHorizontal();
            GUI.contentColor = Color.white;
            if (t.Buttons)
            {
                GUILayout.BeginHorizontal();
                string[] words = { "0 one red", "1 red ramp", "2 family" };
                for (int i = 0; i <= 2; i++) if (LabUi.Select(Mathf.RoundToInt(v) == i, words[i])) t.Set(i);
                GUILayout.EndHorizontal();
            }
            else
            {
                Slide(t.Key, v, lo, hi, t.Step, t.Set, t.Rebuild, out bool outside);
                if (outside) GUILayout.Label("now " + v.ToString("0.###", CultureInfo.InvariantCulture) + ", outside the slider range " + lo.ToString("0.###", CultureInfo.InvariantCulture) + " to " + hi.ToString("0.###", CultureInfo.InvariantCulture) + " (a console or loaded value; move the slider to bring it in)", LabUi.Small, LabUi.Fit);
            }
            GUI.enabled = true;
            if (!live) GUILayout.Label("not in this look: " + why, LabUi.Small, LabUi.Fit);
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
                    if (TryLoad(ProfileDir, n, out var s)) { drag.Clear(); LookProfile.Apply(s); RebuildDressing(); profileName = n; say("Loaded look " + n + " (this raid only, Settings untouched)"); }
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
            GUILayout.Label("This writes the real game's look slot on this machine: the slot keeps the shader, style and eight tunables (steps, shadow, grade, band, lines, grime, sodium, rain), becomes your picked profile, and your Settings shader and style pick become this look. Line weight, facade fade, roof variety, state fleet, the Ink lines, night, quality and the switches do not travel. A full slot asks once more.", LabUi.Small, LabUi.Fit);
            GUILayout.BeginHorizontal();
            for (int n = 0; n < LookProfile.Slots; n++)
            {
                bool full = LookProfile.SlotSet(n, out _);
                string label = pendingSlot == n ? "Sure? overwrite " + (n + 1) : "Slot " + (n + 1) + (full ? " (full)" : " (empty)");
                if (!LabUi.Btn(label)) continue;
                if (full && pendingSlot != n) { pendingSlot = n; continue; }
                pendingSlot = -1;
                LookProfile.SaveSlotAndLook(n); say("Wrote game look slot " + (n + 1) + " and your Settings shader pick (PlayerPrefs)");
            }
            GUILayout.EndHorizontal();
        }
    }
}
