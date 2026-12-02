using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SailOut
{
    // The console's built-in commands. Each is a static string Name(string[] args) with [SoCommand]; completers for names live in Init.
    public static class SoCommands
    {
        static SoDirector Dir => UnityEngine.Object.FindFirstObjectByType<SoDirector>();
        static SoLevels Lv => Dir ? Dir.Levels : null;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void Init()
        {
            SoCmd.Completers["levels"] = () => Lv == null ? Array.Empty<string>() : Lv.Levels.Select(l => Id(l.Name));
            SoCmd.Completers["looks"] = () => new[] { "lit", "toon" };
            SoCmd.Completers["categories"] = () => SoFeedback.Categories;
            if (SoCmd.All.TryGetValue("help", out var help)) help.Complete = (i, a) => i == 0 ? SoCmd.All.Keys : Array.Empty<string>();
            SoCmd.Register(new SoCmd.Cmd
            {
                Name = "set", Usage = "set <Component.field> <value>", Help = "set a public field or property of every such component in the scene",
                Run = a => SetGet(a, true), Complete = (i, a) => Fields(i, a, true)
            });
            SoCmd.Register(new SoCmd.Cmd
            {
                Name = "get", Usage = "get <Component.field>", Help = "read a public field or property",
                Run = a => SetGet(a, false), Complete = (i, a) => Fields(i, a, false)
            });
        }

        // "Neon City 1" -> "Neon_City_1": a level as one word.
        static string Id(string n) => n.Replace(' ', '_');

        static bool Bool(string s, out bool v)
        {
            v = false;
            switch ((s ?? "").ToLowerInvariant()) { case "on": case "true": case "1": case "yes": v = true; return true; case "off": case "false": case "0": case "no": return true; }
            return false;
        }
        static bool Flag(string[] a, int i, bool current, out bool v)
        {
            if (a.Length <= i) { v = !current; return true; }   // no word: toggle
            return Bool(a[i], out v);
        }
        static bool Num(string s, out float f) => float.TryParse(s, NumberStyles.Float, Inv, out f);
        static string OnOff(bool b) => b ? "<color=#5cf2ff>on</color>" : "<color=#9aa3b8>off</color>";

        [SoCommand("help", "list the commands, or explain one", Args = "")]
        static string Help(string[] a)
        {
            if (a.Length > 0)
            {
                if (!SoCmd.All.TryGetValue(a[0], out var c)) return "no command '" + a[0] + "'";
                return "<color=#5cf2ff>" + c.Usage + "</color>  " + c.Help;
            }
            var sb = new System.Text.StringBuilder("<color=#5cf2ff>commands</color> (Tab completes, Up/Down history, `help <cmd>`):");
            foreach (var c in SoCmd.All.Values) sb.Append("\n  <color=#ff4f9a>").Append(c.Name.PadRight(10)).Append("</color> ").Append(c.Help);
            return sb.ToString();
        }

        [SoCommand("clear", "clear the console")]
        static string Clear(string[] a) { SoConsole.Clear(); return null; }

        [SoCommand("quit", "stop Play mode / quit to the desktop")]
        static string Quit(string[] a) { SoMenu.Quit(); return "bye"; }

        [SoCommand("menu", "open the pause menu")]
        static string Menu(string[] a) { SoConsole.Instance.SetOpen(false); UnityEngine.Object.FindFirstObjectByType<SoMenu>()?.Show(true); return null; }

        [SoCommand("levels", "list the levels")]
        static string Levels(string[] a)
        {
            var lv = Lv; if (lv == null) return "no level list in this scene";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < lv.Levels.Count; i++)
                sb.Append(i == lv.Current ? "<color=#ff4f9a>" : "<color=#d8e0f2>").Append(i).Append("  ").Append(Id(lv.Levels[i].Name)).Append("</color>").Append(i < lv.Levels.Count - 1 ? "\n" : "");
            return sb.ToString();
        }

        [SoCommand("level", "load a level by index or name (a prefix is enough)", Args = "@levels")]
        static string Level(string[] a)
        {
            var lv = Lv; if (lv == null) return "no level list in this scene";
            if (a.Length == 0) return lv.Current >= 0 ? "current: " + lv.Levels[lv.Current].Name : "no level loaded";
            string q = string.Join(" ", a);
            int i = -1;
            if (int.TryParse(q, out int n)) i = n;
            else
            {
                string key = Id(q);
                i = lv.Levels.FindIndex(l => string.Equals(Id(l.Name), key, StringComparison.OrdinalIgnoreCase));
                if (i < 0) i = lv.Levels.FindIndex(l => Id(l.Name).StartsWith(key, StringComparison.OrdinalIgnoreCase));
                if (i < 0) i = lv.Levels.FindIndex(l => Id(l.Name).IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0);
            }
            if (i < 0 || i >= lv.Levels.Count) return "<color=#ff5577>no level '" + q + "'</color> (levels)";
            if (lv.Loading) return "a level is loading";
            lv.Load(i);
            return "loading " + lv.Levels[i].Name;
        }

        [SoCommand("look", "lit (the packs' own) or toon (Flat Kit)", Args = "@looks")]
        static string Look(string[] a)
        {
            var look = Dir ? Dir.GetComponent<SoLook>() : null; if (!look) return "no SoLook";
            if (a.Length == 0) { look.Set(!look.Toon); return "look: " + (look.Toon ? "toon" : "lit"); }
            if (a[0] == "profile")
            {
                var pr = look.Profile; if (!pr || pr.Looks == null) return "no look profiles";
                int pi = a.Length > 1 ? pr.IndexOf(string.Join(" ", a, 1, a.Length - 1)) : -1;
                if (pi < 0) return "look profile <" + string.Join("|", System.Array.ConvertAll(pr.Looks, l => l ? l.Title : "?")) + ">";
                pr.SelectLook(pi); look.Set(true); return "look profile: " + pr.ActiveTitle;
            }
            if (a[0] == "toon") look.Set(true); else if (a[0] == "lit") look.Set(false); else return "lit, toon or profile <name>";
            return "look: " + a[0];
        }

        [SoCommand("frame", "switch the mech's body: bell-e (FRAME with weapons), basic (FRAME, no weapons) or breaker (Hardlight's, no weapons); no word cycles (F5)", Args = "bell-e|basic|breaker")]
        static string Frame(string[] a)
        {
            var f = UnityEngine.Object.FindFirstObjectByType<SoFrames>(); if (!f) return "no frame switcher in this scene (rebuild it: Metr0niks/SailOut/Build Scene)";
            if (a.Length == 0) f.Cycle();
            else if (!f.Set(string.Join(" ", a))) return "bell-e, basic or breaker";
            return "frame: " + f.Label;
        }

        [SoCommand("god", "god mode on or off: the mech takes no damage (a GOD tag shows by the armour bar)", Args = "@bool")]
        static string GodCmd(string[] a)
        {
            if (!Flag(a, 0, SoHealth.God, out bool v)) return "on or off";
            SoHealth.God = v;
            return "god " + OnOff(v);
        }

        [SoCommand("pos", "print the mech and camera position")]
        static string Pos(string[] a)
        {
            var d = Dir; var c = Camera.main; string s = "";
            if (d && d.Mech) s += $"mech {V(d.Mech.transform.position)}  yaw {d.Mech.transform.eulerAngles.y:0}\n";
            if (c) s += $"camera {V(c.transform.position)}  rot {V(c.transform.eulerAngles)}";
            return s;
        }
        static string V(Vector3 v) => $"{v.x:0.#} {v.y:0.#} {v.z:0.#}";

        [SoCommand("tp", "teleport the mech (or the free cam): tp x y z, tp x z (lands on the ground), tp spawn", Args = "spawn")]
        static string Tp(string[] a)
        {
            var d = Dir; if (!d) return "no director";
            if (a.Length == 1 && a[0] == "spawn") { Lv?.Spawn(); return "at the spawn"; }
            var n = a.Select(s => Num(s, out var f) ? f : float.NaN).ToArray();
            if ((n.Length != 3 && n.Length != 2) || n.Any(float.IsNaN)) return "tp <x y z> | tp <x z> | tp spawn";
            Vector3 p;
            if (n.Length == 3) p = new Vector3(n[0], n[1], n[2]);
            else
            {
                p = new Vector3(n[0], 300f, n[1]);
                if (Physics.Raycast(p, Vector3.down, out var hit, 600f, ~(1 << 2), QueryTriggerInteraction.Ignore)) p.y = hit.point.y + 0.2f;
                else return "nothing below " + V(p);
            }
            if (d.FreeCam && d.Free) { d.Free.transform.position = p; d.Free.From(d.Free.transform); }
            else if (d.Mech) d.Mech.Warp(p, d.Mech.transform.eulerAngles.y, d.Mech.Move == SoMove.Fly);
            return "at " + V(p);
        }

        [SoCommand("fly", "make the mech fly from where it stands")]
        static string Fly(string[] a)
        {
            var d = Dir; if (!d || !d.Mech) return "no mech";
            d.Mech.Warp(d.Mech.transform.position + Vector3.up, d.Mech.transform.eulerAngles.y, true);
            return "flying (F toggles it)";
        }

        [SoCommand("freecam", "free cam on or off (T)", Args = "@bool")]
        static string FreeCam(string[] a)
        {
            var d = Dir; if (!d || !d.Mech) return "no mech in this scene";
            if (!Flag(a, 0, d.FreeCam, out bool v)) return "on or off";
            if (v != d.FreeCam)
            {
                d.FreeCam = v;
                if (!v && d.Chase && d.Free) d.Chase.Yaw = d.Free.Yaw;
                d.Apply();
            }
            return "free cam " + OnOff(v);
        }

        [SoCommand("timescale", "game speed (0 to 4, 1 is normal)", Args = "0.1|0.25|0.5|1|2|4")]
        static string TimeScale(string[] a)
        {
            if (a.Length == 0) return "timescale " + SoInput.TimeScale.ToString("0.##", Inv);
            if (!Num(a[0], out float f) || f < 0f || f > 20f) return "timescale <0..20>";
            SoInput.TimeScale = f; SoInput.Apply();
            return "timescale " + f.ToString("0.##", Inv);
        }

        [SoCommand("fps", "show or hide the frame overlay (fps, ms, draws, tris)", Args = "@bool")]
        static string Fps(string[] a)
        {
            var c = SoConsole.Instance;
            if (!Flag(a, 0, c.ShowFps, out bool v)) return "on or off";
            c.ShowFps = v; return "fps overlay " + OnOff(v);
        }

        static readonly List<GameObject> hiddenTraffic = new List<GameObject>();
        [SoCommand("traffic", "city traffic on or off", Args = "@bool")]
        static string Traffic(string[] a)
        {
            var all = Resources.FindObjectsOfTypeAll<SoTraffic>().Where(t => t.gameObject.scene.IsValid()).ToArray();
            if (all.Length == 0) return "no traffic in this level";
            bool now = all.Any(t => t.enabled);
            if (!Flag(a, 0, now, out bool v)) return "on or off";
            foreach (var t in all)
            {
                t.enabled = v;
                for (int i = 0; i < t.transform.childCount; i++) t.transform.GetChild(i).gameObject.SetActive(v);
            }
            return "traffic " + OnOff(v);
        }

        [SoCommand("fog", "fog on or off", Args = "@bool")]
        static string Fog(string[] a)
        {
            if (!Flag(a, 0, RenderSettings.fog, out bool v)) return "on or off";
            RenderSettings.fog = v; return "fog " + OnOff(v);
        }

        static readonly Dictionary<Light, LightShadows> shadowWas = new Dictionary<Light, LightShadows>();
        [SoCommand("lights", "lights shadows on|off, or lights on|off for every light", Args = "shadows|on|off;@bool")]
        static string Lights(string[] a)
        {
            var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            if (a.Length == 0) return $"{lights.Length} lights, {lights.Count(l => l.shadows != LightShadows.None)} with shadows";
            if (a[0] == "shadows")
            {
                bool now = lights.Any(l => l.shadows != LightShadows.None);
                if (!Flag(a, 1, now, out bool v)) return "lights shadows on|off";
                foreach (var l in lights)
                {
                    if (v) { if (shadowWas.TryGetValue(l, out var w)) l.shadows = w; }
                    else { shadowWas[l] = l.shadows; l.shadows = LightShadows.None; }
                }
                return "shadows " + OnOff(v);
            }
            if (Bool(a[0], out bool on)) { foreach (var l in lights) l.enabled = on; return $"{lights.Length} lights " + OnOff(on); }
            return "lights shadows on|off | lights on|off";
        }

        [SoCommand("shot", "send a screenshot (with context) to the feedback intake", Args = "")]
        static string Shot(string[] a) { Metr0niks.Feedback.FeedbackModal.SendNow(string.Join(" ", a), ""); return "grabbing..."; }

        [SoCommand("feedback", "send a screenshot and a note: feedback [look|level|mech|bug|idea] <note>; no note opens the card", Args = "@categories")]
        static string Feedback(string[] a)
        {
            string cat = "";
            int skip = 0;
            if (a.Length > 0 && SoFeedback.Categories.Contains(a[0])) { cat = a[0]; skip = 1; }
            string note = string.Join(" ", a.Skip(skip));
            if (note.Length == 0 && cat.Length == 0) { SoConsole.Instance.SetOpen(false); Metr0niks.Feedback.FeedbackModal.Begin(); return null; }
            Metr0niks.Feedback.FeedbackModal.SendNow(note, cat); return "sending feedback (the toast says where it went)...";
        }

        [SoCommand("fov", "camera field of view (50 to 100)", Args = "60|70|80|90")]
        static string Fov(string[] a)
        {
            if (a.Length == 0 || !Num(a[0], out float f)) return "fov now " + SoSettings.FovNow().ToString("0");
            SoSettings.Fov = f; return "fov " + SoSettings.Fov.ToString("0");
        }

        [SoCommand("sens", "mouse speed multiplier (0.3 to 3)", Args = "0.5|1|1.5|2")]
        static string Sens(string[] a)
        {
            if (a.Length == 0 || !Num(a[0], out float f)) return "sens now " + SoSettings.Mouse.ToString("0.##", Inv);
            SoSettings.Mouse = f; return "sens " + SoSettings.Mouse.ToString("0.##", Inv);
        }

        [SoCommand("vault", "State vaults: list, or breach <n> [repair|overclock] (opens vault n now: squad, scrap spray and pod)", Args = "list|breach")]
        static string VaultCmd(string[] a)
        {
            var v = SoVault.Instance;
            if (!v) return "no vaults here (load the SailOutUplink scene)";
            if (a.Length == 0 || a[0] == "list") return v.DevList();
            if (a[0] == "breach")
            {
                if (a.Length < 2 || !int.TryParse(a[1], out int n)) return "vault breach <1.." + v.Count + "> [repair|overclock]";
                return v.DevBreach(n, a.Length > 2 ? a[2].ToLowerInvariant() : null);
            }
            return "vault list|breach <n>";
        }

        [SoCommand("uplink", "drive the Uplink mission: relays (splice all), splice <n>, activate, charge <0-1>, win, reset", Args = "relays|splice|activate|charge|win|reset")]
        static string Uplink(string[] a)
        {
            var m = UnityEngine.Object.FindFirstObjectByType<SoUplinkMission>();
            if (!m) return "no SoUplinkMission here (load the SailOutUplink scene)";
            if (a.Length == 0) return "uplink relays|activate|charge|win|reset";
            const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
            var t = typeof(SoUplinkMission);
            object Get(string n) => t.GetField(n, F).GetValue(m);
            void Call(string n, params object[] args) => t.GetMethod(n, F).Invoke(m, args);
            string phase() => Get("phase").ToString();
            void Relays()
            {
                if (phase() == "Waiting") return;
                foreach (var b in ((IEnumerable)Get("beacons")).Cast<object>().ToList())
                    if (!(bool)b.GetType().GetField("Done").GetValue(b) && phase() == "Relays") Call("Splice", b);
            }
            switch (a[0])
            {
                case "reset": Call("Restart"); return "restarted";
                case "relays": Relays(); return "phase " + phase();
                case "splice":
                {
                    var l = ((IEnumerable)Get("beacons")).Cast<object>().ToList();
                    if (a.Length < 2 || !int.TryParse(a[1], out int n) || n < 1 || n > l.Count) return $"uplink splice 1..{l.Count}";
                    if (phase() == "Relays" && !(bool)l[n - 1].GetType().GetField("Done").GetValue(l[n - 1])) Call("Splice", l[n - 1]);
                    return "phase " + phase();
                }
                case "start": case "activate": return m.DevActivate();
                case "charge":
                {
                    if (a.Length < 2 || !Num(a[1], out float c)) return "uplink charge <0-1>";
                    return m.DevCharge(c);
                }
                case "win": m.DevActivate(); return m.DevCharge(1f);
            }
            return "uplink relays|activate|charge|win|reset";
        }

        // ---------------------------------------------------------------- set and get

        static readonly Dictionary<string, Type> compTypes = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
        static float compStamp = -10f;

        static void Components()
        {
            if (Time.realtimeSinceStartup - compStamp < 1f) return;
            compStamp = Time.realtimeSinceStartup;
            compTypes.Clear();
            foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!mb) continue;
                var t = mb.GetType();
                if (t.Namespace == "SailOut" || (t.Namespace == null && t.Assembly.GetName().Name.StartsWith("Assembly-CSharp"))) compTypes[t.Name] = t;
            }
            foreach (var t in new[] { typeof(Camera), typeof(Light), typeof(Rigidbody), typeof(CharacterController), typeof(AudioListener) })
                if (UnityEngine.Object.FindFirstObjectByType(t) != null) compTypes[t.Name] = t;
        }

        static bool Settable(Type ft) => ft == typeof(float) || ft == typeof(int) || ft == typeof(bool) || ft == typeof(string) || ft.IsEnum || ft == typeof(Vector3) || ft == typeof(Color);

        static List<MemberInfo> Members(Type t)
        {
            var list = new List<MemberInfo>();
            foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance)) if (Settable(f.FieldType) && !f.IsInitOnly) list.Add(f);
            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance)) if (Settable(p.PropertyType) && p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0) list.Add(p);
            return list;
        }
        static Type TypeOf(MemberInfo m) => m is FieldInfo f ? f.FieldType : ((PropertyInfo)m).PropertyType;
        static object ValueOf(MemberInfo m, object o) { try { return m is FieldInfo f ? f.GetValue(o) : ((PropertyInfo)m).GetValue(o); } catch { return null; } }
        static string Show(object v) => v == null ? "?" : v is float f ? f.ToString("0.###", Inv) : v is Vector3 vv ? $"{vv.x:0.##},{vv.y:0.##},{vv.z:0.##}" : v is Color c ? ColorUtility.ToHtmlStringRGBA(c) : v.ToString();

        static IEnumerable<string> Fields(int i, string[] a, bool setting)
        {
            Components();
            if (i == 0)
            {
                string cur = a.Length > 0 ? a[0] : "";
                int dot = cur.IndexOf('.');
                if (dot < 0) return compTypes.Keys.Select(k => k + ".");
                string cn = cur.Substring(0, dot);
                if (!compTypes.TryGetValue(cn, out var t)) return Array.Empty<string>();
                return Members(t).Select(m => compTypes.Keys.First(k => string.Equals(k, cn, StringComparison.OrdinalIgnoreCase)) + "." + m.Name);
            }
            if (i == 1 && setting && a.Length > 0)
            {
                var (t, m) = Resolve(a[0]);
                if (m == null) return Array.Empty<string>();
                var ft = TypeOf(m);
                if (ft == typeof(bool)) return new[] { "true", "false" };
                if (ft.IsEnum) return Enum.GetNames(ft);
                var inst = UnityEngine.Object.FindFirstObjectByType(t);
                return inst != null ? new[] { Show(ValueOf(m, inst)) } : Array.Empty<string>();   // the current value, as a hint
            }
            return Array.Empty<string>();
        }

        static (Type, MemberInfo) Resolve(string path)
        {
            Components();
            int dot = path.IndexOf('.');
            if (dot <= 0 || !compTypes.TryGetValue(path.Substring(0, dot), out var t)) return (null, null);
            var m = Members(t).FirstOrDefault(x => string.Equals(x.Name, path.Substring(dot + 1), StringComparison.OrdinalIgnoreCase));
            return (t, m);
        }

        static string SetGet(string[] a, bool set)
        {
            if (a.Length == 0) return set ? "set <Component.field> <value>   (Tab lists the components and fields)" : "get <Component.field>";
            var (t, m) = Resolve(a[0]);
            if (t == null) return "<color=#ff5577>no component '" + a[0].Split('.')[0] + "' in the scene</color>";
            if (m == null) return "<color=#ff5577>no settable field '" + a[0] + "'</color>";
            var insts = UnityEngine.Object.FindObjectsByType(t, FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (insts.Length == 0) return "no " + t.Name + " in the scene";
            if (!set || a.Length < 2) return a[0] + " = " + Show(ValueOf(m, insts[0])) + (insts.Length > 1 ? $"  ({insts.Length} instances)" : "");
            var ft = TypeOf(m);
            string s = string.Join(" ", a.Skip(1));
            object v;
            try
            {
                if (ft == typeof(float)) v = float.Parse(s, Inv);
                else if (ft == typeof(int)) v = int.Parse(s, Inv);
                else if (ft == typeof(bool)) { if (!Bool(s, out bool b)) throw new FormatException("true or false"); v = b; }
                else if (ft == typeof(string)) v = s;
                else if (ft.IsEnum) v = Enum.Parse(ft, s, true);
                else if (ft == typeof(Vector3)) { var p = s.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => float.Parse(x, Inv)).ToArray(); if (p.Length != 3) throw new FormatException("x,y,z"); v = new Vector3(p[0], p[1], p[2]); }
                else { if (!ColorUtility.TryParseHtmlString(s.StartsWith("#") ? s : "#" + s, out var c)) throw new FormatException("a colour like ff4f9a"); v = c; }
            }
            catch (Exception e) { return "<color=#ff5577>bad value '" + s + "' for " + ft.Name + ": " + e.Message + "</color>"; }
            string was = Show(ValueOf(m, insts[0]));
            foreach (var o in insts) { if (m is FieldInfo f) f.SetValue(o, v); else ((PropertyInfo)m).SetValue(o, v); }
            return $"{a[0]}  {was} -> {Show(ValueOf(m, insts[0]))}" + (insts.Length > 1 ? $"  ({insts.Length} instances)" : "");
        }
    }
}
