using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Hardlight.Runtime;
using Hardlight.Sim;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hardlight.Tests.QA
{
    // Added by the playtester (2026-11-23, deep agent playtest). Editor only: the hands of an agent that plays from screenshots over
    // `unity command eval`. Every call returns at once; the work runs on EditorApplication.update in Play mode, and a raid action
    // ends by holding the game (Time.timeScale 0) so the next screenshot shows the moment the agent acted on. Read-only on game code:
    // it drives HlRunner.ScriptedInput (the same hook the PlayMode tests use) and the Input System's keyboard.
    //
    //   QaLive.Keys("Enter")            tap keys in order, one every 6 frames (names as in UnityEngine.InputSystem.Key: W, S, Enter, Escape, E, Space, Tab, Digit1)
    //   QaLive.Act("fwd", 3, "fire nearest")   camera-relative move (fwd back left right fl fr bl br stop), seconds, hands:
    //                                    fire | use | dash | jet | heavy, and an aim: nearest (enemy), truck, ahead, or "x z"
    //                                    plus netsight (hold the overlay open), ability (Q, one press), blackout|decoy|trace|supply (cast once at the aim)
    //   QaLive.Goto(x, z, 6, "fire nearest")   walk toward a world point for up to N seconds (stops within 3 m)
    //   QaLive.Pilot("ace", 10)         hand the sticks to the QA pilot (ace, kiter, camper) for N seconds
    //   QaLive.Hold() / QaLive.Go()     hold or release the game clock;   QaLive.Shot("name")  PNG into QaLive.Dir
    //   QaLive.State()                  one line: phase, raid, mech, truck, stop, nearest threats (for the log, not a substitute for the screen)
    //   QaLive.Log()                    what the last action did (ended early, why)
    public static class QaLive
    {
        public static string Dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "qalive"));
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        enum Mode { None, Keys, Act, Goto, Pilot, Escort }
        static Mode mode;
        static readonly Queue<Key> keys = new Queue<Key>();
        static int keyFrame; static bool keyDown; static Key keyNow;
        static float until, gx, gz, mx, mz, escortBack = 8f, shotAt = -1f; static string shotName; static string moveWord = "stop", hands = "";
        static IQaPolicy pilot; static string last = "";
        static readonly List<string> log = new List<string>();
        static bool hooked;

        static void Hook() { WireAttrib(); if (hooked) return; EditorApplication.update += Tick; hooked = true; }

        static HlRunner R => HlRunner.Instance;
        static Raid Raid => R != null ? R.Raid : null;
        static Mech Me => Raid != null && R.LocalIdx < Raid.Mechs.Count ? Raid.Mechs[R.LocalIdx] : null;
        static float Now => Raid != null ? Raid.Clock : Time.unscaledTime;

        public static string Hold() { Time.timeScale = 0f; return "held"; }
        public static string Go() { Time.timeScale = 1f; return "running"; }

        public static string Keys(string list)
        {
            Hook(); keys.Clear();
            foreach (var w in list.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!Enum.TryParse(w, true, out Key k)) return "unknown key " + w;
                keys.Enqueue(k);
            }
            Time.timeScale = 1f; mode = Mode.Keys; keyFrame = 0; keyDown = false; last = "keys " + list;
            return last;
        }

        public static string Act(string move, float seconds, string handsAim = "")
        {
            Hook(); if (Raid == null) return "no raid";
            if (!Dir8(move, out float right, out float fwd)) return "move: fwd back left right fl fr bl br stop";
            var (wx, wz) = HlControls.MoveFromCamera(R.Chase.Yaw, right, fwd);
            mx = wx; mz = wz; moveWord = move; hands = handsAim ?? "";
            until = Now + Mathf.Clamp(seconds, 0.1f, 30f); mode = Mode.Act; Time.timeScale = 1f; firstTick = true;
            last = $"act {move} {seconds:0.#}s [{hands}]"; return last;
        }

        public static string Goto(float x, float z, float seconds, string handsAim = "")
        {
            Hook(); if (Raid == null) return "no raid";
            gx = x; gz = z; hands = handsAim ?? ""; until = Now + Mathf.Clamp(seconds, 0.1f, 30f); mode = Mode.Goto; Time.timeScale = 1f; firstTick = true;
            last = $"goto {x:0} {z:0} {seconds:0.#}s [{hands}]"; return last;
        }

        public static string Pilot(string style, float seconds)
        {
            Hook(); if (Raid == null) return "no raid";
            if (!Enum.TryParse(style, true, out QaStyle s)) return "style: ace kiter camper roofcamper";
            pilot = new QaOpPilot(R.LocalIdx, Raid.Seed, s);
            until = Now + Mathf.Clamp(seconds, 0.5f, 60f); mode = Mode.Pilot; Time.timeScale = 1f;
            last = $"pilot {style} {seconds:0.#}s"; return last;
        }

        /// Escort (observer round 1): stay escortBack metres behind the truck, a little to one side, strafing; hands and aim as in Act.
        /// Ends on time, mission end or mech down, like Act.
        public static string Escort(float seconds, float back = 8f, string handsAim = "fire aim threat>clamper>drone>captain>nearest")
        {
            Hook(); if (Raid == null || Raid.Truck == null) return "no convoy";
            escortBack = Mathf.Clamp(back, 3f, 30f); hands = handsAim ?? ""; until = Now + Mathf.Clamp(seconds, 0.5f, 30f); mode = Mode.Escort; Time.timeScale = 1f; firstTick = true;
            last = $"escort {seconds:0.#}s {escortBack:0}m [{hands}]"; return last;
        }

        /// Arms one screenshot taken during the next action, after N game seconds (to see Netsight open, a dash, a hit).
        public static string ShotDuring(string name, float afterSeconds) { shotName = name; shotAt = afterSeconds; return "armed " + name; }

        // who hurt me and the truck, by enemy kind (QaHitAttrib on the runner's BeforeStep, events from SimEvent)
        static QaHitAttrib attrib = new QaHitAttrib(); static readonly List<HlEvent> seen = new List<HlEvent>();
        static readonly Dictionary<string, float> truckBy = new Dictionary<string, float>();
        static HlRunner wired; static Raid attribRaid;
        static void WireAttrib()
        {
            if (R == null || wired == R) return;
            wired = R;
            R.SimEvent += ev => { if (ev.Type == HlEv.MechHit || ev.Type == HlEv.TruckHit || ev.Type == HlEv.MechDead) seen.Add(ev); };
            R.BeforeStep += r =>
            {
                if (r != attribRaid) { attribRaid = r; attrib = new QaHitAttrib(); truckBy.Clear(); seen.Clear(); }
                if (seen.Count > 0 && r.Events.Count == 0)
                {
                    foreach (var ev in seen)
                        if (ev.Type == HlEv.TruckHit)
                        {
                            string k = "?"; foreach (var e in r.Enemies) if (e.Id == ev.A) { k = e.Elite && e.Kind == EnemyKind.Walker ? "captain" : e.Kind.ToString().ToLowerInvariant(); break; }
                            truckBy.TryGetValue(k, out float v); truckBy[k] = v + ev.V;
                        }
                    r.Events.AddRange(seen); attrib.After(r); r.Events.Clear(); seen.Clear();
                }
                attrib.Before(r);
            };
        }
        /// Damage taken this mission by source (mech and truck), and resets the tally.
        public static string Hits()
        {
            var sb = new StringBuilder("mech:");
            foreach (var kv in attrib.By) sb.Append(' ').Append(kv.Key).Append('=').Append(kv.Value.ToString("0", Inv));
            sb.Append(" | truck:");
            foreach (var kv in truckBy) sb.Append(' ').Append(kv.Key).Append('=').Append(kv.Value.ToString("0", Inv));
            attrib.By.Clear(); truckBy.Clear();
            return sb.ToString();
        }

        public static string Shot(string name)
        {
            Directory.CreateDirectory(Dir);
            if (!name.EndsWith(".png")) name += ".png";
            var p = Path.Combine(Dir, name);
            ScreenCapture.CaptureScreenshot(p);
            return p;
        }

        /// Clicks the first active, interactable uGUI button whose text contains the label (what a mouse click on it does). A throw inside
        /// the click is returned with its first frames: that is a bug the player would hit too.
        public static string Click(string label)
        {
            string want = (label ?? "").ToUpperInvariant();
            foreach (var b in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
            {
                if (!b.gameObject.activeInHierarchy || !b.interactable) continue;
                foreach (var t in b.GetComponentsInChildren<UnityEngine.UI.Text>())
                    if (t.text.ToUpperInvariant().Contains(want))
                    {
                        try { b.onClick.Invoke(); return "clicked " + t.text; }
                        catch (Exception e) { var s = e.ToString(); return "clicked " + t.text + " BUT IT THREW: " + s.Substring(0, Math.Min(600, s.Length)); }
                    }
            }
            return "no active button with " + label;
        }

        /// The labels of every active button on screen (what a player could click), for when a screenshot is unclear.
        public static string Buttons()
        {
            var sb = new StringBuilder();
            foreach (var b in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
            {
                if (!b.gameObject.activeInHierarchy) continue;
                var t = b.GetComponentInChildren<UnityEngine.UI.Text>();
                if (t != null && t.text.Trim().Length > 0) sb.Append(t.text.Trim().Replace('\n', ' ')).Append(b.interactable ? "" : " (off)").Append(" | ");
            }
            return sb.ToString();
        }

        public static string Log() { var s = string.Join("\n", log); log.Clear(); return s.Length == 0 ? "(nothing)" : s; }

        public static bool Busy => mode != Mode.None;

        static float actStart, heat0, armour0;
        static void End(string why)
        {
            shotAt = -1f;
            if (R != null) R.ScriptedInput = null;
            if (mode == Mode.Act || mode == Mode.Goto || mode == Mode.Pilot) Time.timeScale = 0f;   // hold the moment for the screenshot
            log.Add(last + " -> " + why + " | " + State());
            mode = Mode.None; pilot = null;
        }

        /// Turn-based play (observer round 1): while no action runs in a live mission the game holds, so thinking time costs nothing.
        public static bool AutoHold = true;
        static bool firstTick;

        static void Tick()
        {
            if (!EditorApplication.isPlaying) { mode = Mode.None; return; }
            if (AutoHold && mode == Mode.None && HlGame.Instance != null && HlGame.Instance.Phase == Phase.Raid && Raid != null && Raid.State == RaidState.Playing) Time.timeScale = 0f;
            switch (mode)
            {
                case Mode.Keys: TickKeys(); break;
                case Mode.Act: case Mode.Goto: case Mode.Pilot: case Mode.Escort: TickRaid(); break;
            }
        }

        static void TickKeys()
        {
            var kb = Keyboard.current; if (kb == null) { End("no keyboard"); return; }
            if (++keyFrame < 6) return; keyFrame = 0;
            if (keyDown) { InputSystem.QueueStateEvent(kb, new KeyboardState()); keyDown = false; if (keys.Count == 0) End("keys sent"); return; }
            if (keys.Count == 0) { End("keys sent"); return; }
            keyNow = keys.Dequeue(); InputSystem.QueueStateEvent(kb, new KeyboardState(keyNow)); keyDown = true;
        }

        static void TickRaid()
        {
            var r = Raid; var m = Me;
            if (r == null || m == null) { End("no raid"); return; }
            if (r.State != RaidState.Playing) { End("mission " + r.State); return; }
            if (m.Dead) { End("mech down"); return; }
            if (Now >= until) { End("time"); return; }
            if (!firstTick && Guard(hands, m, out string gw)) { End(gw); return; }
            if (firstTick) { actStart = Now; heat0 = m.Heat; armour0 = m.Armor; }
            if (shotAt >= 0f && Now - actStart >= shotAt) { Shot(shotName); log.Add("shot during: " + Path.Combine(Dir, shotName)); shotAt = -1f; }
            if (mode == Mode.Pilot) { R.ScriptedInput = pilot.Next(r); return; }
            float x = mx, z = mz;
            if (mode == Mode.Act && (moveWord == "orbitl" || moveWord == "orbitr"))
            {
                var c = Priority(r, m, hands) ?? Nearest(r, m, 60f);
                if (c != null)
                {
                    float dx = m.X - c.X, dz = m.Z - c.Z, d = Mathf.Max(0.1f, Mathf.Sqrt(dx * dx + dz * dz)), sg = moveWord == "orbitl" ? 1f : -1f;
                    float tx = -dz / d * sg, tz = dx / d * sg, pull = d > 22f ? -0.4f : d < 14f ? 0.4f : 0f;   // hold 14 to 22 m
                    x = tx + dx / d * pull; z = tz + dz / d * pull;
                }
            }
            if (mode == Mode.Escort)
            {
                var t = r.Truck; if (t == null) { End("no truck"); return; }
                // a point behind the truck, swinging side to side every 3 s so the pilot is never a still target
                float side = Mathf.Sin(Now * 2.1f) * 5f;
                float px = t.X - t.Dx * escortBack - t.Dz * side, pz = t.Z - t.Dz * escortBack + t.Dx * side;
                float dx = px - m.X, dz = pz - m.Z, d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d > 1.5f) { x = dx / d; z = dz / d; if (d < 4f) { x *= d / 4f; z *= d / 4f; } } else { x = 0; z = 0; }
            }
            else if (mode == Mode.Goto)
            {
                float dx = gx - m.X, dz = gz - m.Z, d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < 3f) { End("arrived"); return; }
                x = dx / d; z = dz / d;
            }
            R.ScriptedInput = Build(r, m, x, z, hands);
        }

        static PilotInput Build(Raid r, Mech m, float x, float z, string h)
        {
            byte b = 0; bool use = false;
            h = h.ToLowerInvariant();
            if (h.Contains("fire")) b |= PilotInput.Fire;
            if (h.Contains("heavy")) b |= PilotInput.Heavy;
            if (h.Contains("dash")) b |= PilotInput.Dash;
            if (h.Contains("jet")) b |= PilotInput.Jet;
            if (h.Contains("use")) use = true;
            if (h.Contains("netsight")) b |= PilotInput.Netsight;
            if (h.Contains("ability") && firstTick) b |= PilotInput.Ability;
            float ax, ay, az;
            bool wantsTarget = h.Contains("aim ") || h.Contains("nearest");
            if (wantsTarget && Priority(r, m, h) == null && (!h.Contains("nearest") || Nearest(r, m, 80f) == null) && !h.Contains("truck") && !TryXZ(h, out _, out _))
                b = (byte)(b & ~(PilotInput.Fire | PilotInput.Heavy));   // nothing to shoot: hold fire, save heat
            if (Priority(r, m, h) is Enemy pe) { ax = pe.X; ay = pe.Y + 2f; az = pe.Z; }
            else if (h.Contains("nearest") && Nearest(r, m, 80f) is Enemy e) { ax = e.X; ay = e.Y + 2f; az = e.Z; }
            else if (h.Contains("truck") && r.Truck != null) { ax = r.Truck.X; ay = r.Truck.Y + 2f; az = r.Truck.Z; }
            else if (TryXZ(h, out float px, out float pz)) { ax = px; ay = m.Y + HlTune.EyeHeight; az = pz; }
            else
            {
                float l = Mathf.Sqrt(x * x + z * z);
                if (l > 0.1f) { ax = m.X + x / l * 40f; az = m.Z + z / l * 40f; } else { Raid.Forward(m.Aim, out float fx, out float fz); ax = m.X + fx * 40f; az = m.Z + fz * 40f; }
                ay = m.Y + HlTune.EyeHeight;
            }
            var inp = PilotInput.Make(x, z, ax, ay, az, b).WithUse(use);
            if (firstTick)   // a cast is one press at the aim point (the first tick of the action only)
            {
                if (h.Contains("blackout")) inp = inp.WithPower(Power.Blackout, ax, ay, az);
                else if (h.Contains("decoy")) inp = inp.WithPower(Power.Decoy, ax, ay, az);
                else if (h.Contains("trace")) inp = inp.WithPower(Power.Trace, ax, ay, az);
                else if (h.Contains("supply")) inp = inp.WithPower(Power.Supply, ax, ay, az);
            }
            firstTick = false;
            return inp;
        }

        static bool TryXZ(string h, out float x, out float z)
        {
            x = z = 0; var p = h.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i + 1 < p.Length; i++)
                if (float.TryParse(p[i], NumberStyles.Float, Inv, out x) && float.TryParse(p[i + 1], NumberStyles.Float, Inv, out z)) return true;
            return false;
        }

        /// "guard heat60 armour40": end the action early once heat rises to 60 or armour falls to 40 during it (observer round 1); a guard
        /// already past at the start is ignored, so a cooling move is never cut short (round 2).
        static bool Guard(string h, Mech m, out string why)
        {
            why = null;
            foreach (var w in h.Split(' '))
            {
                if (w.StartsWith("heat") && float.TryParse(w.Substring(4), NumberStyles.Float, Inv, out float hv) && heat0 < hv && m.Heat >= hv) { why = "guard: heat " + m.Heat.ToString("0", Inv); return true; }
                if (w.StartsWith("armour") && float.TryParse(w.Substring(6), NumberStyles.Float, Inv, out float av) && armour0 > av && m.Armor <= av) { why = "guard: armour " + m.Armor.ToString("0", Inv); return true; }
            }
            return false;
        }

        /// "aim a>b>c": the first kind in the list with a living enemy within 70 m, nearest of that kind. Kinds: drone walker sniper tick bulwark boss,
        /// captain (elite walker), clamper (the walker carrying the clamp), threat (the enemy on the truck), nearest.
        static Enemy Priority(Raid r, Mech m, string h)
        {
            int i = h.IndexOf("aim ", StringComparison.Ordinal); if (i < 0) return null;
            var rest = h.Substring(i + 4); int sp = rest.IndexOf(' '); if (sp >= 0) rest = rest.Substring(0, sp);
            foreach (var k in rest.Split('>'))
            {
                Enemy best = null; float bd = 70f * 70f;
                if (k == "threat") { best = QaOpPilot.TruckThreat(r); if (best != null) return best; continue; }
                if (k == "nearest") return Nearest(r, m, 70f);
                foreach (var e in r.Enemies)
                {
                    if (!e.Alive || e.Dropping) continue;
                    bool ok = k == "captain" ? e.Elite
                            : k == "clamper" ? r.ClamperId != 0 && e.Id == r.ClamperId
                            : e.Kind.ToString().Equals(k, StringComparison.OrdinalIgnoreCase);
                    if (!ok) continue;
                    float d = (e.X - m.X) * (e.X - m.X) + (e.Z - m.Z) * (e.Z - m.Z);
                    if (d < bd) { bd = d; best = e; }
                }
                if (best != null) return best;
            }
            return null;
        }

        static Enemy Nearest(Raid r, Mech m, float range)
        {
            Enemy best = null; float bd = range * range;
            foreach (var e in r.Enemies)
            {
                if (!e.Alive || e.Dropping) continue;
                float d = (e.X - m.X) * (e.X - m.X) + (e.Z - m.Z) * (e.Z - m.Z);
                if (d < bd) { bd = d; best = e; }
            }
            return best;
        }

        static bool Dir8(string w, out float right, out float fwd)
        {
            right = fwd = 0;
            switch ((w ?? "").ToLowerInvariant())
            {
                case "fwd": fwd = 1; return true;
                case "back": fwd = -1; return true;
                case "left": right = -1; return true;
                case "right": right = 1; return true;
                case "fl": fwd = 1; right = -1; return true;
                case "fr": fwd = 1; right = 1; return true;
                case "bl": fwd = -1; right = -1; return true;
                case "br": fwd = -1; right = 1; return true;
                case "stop": return true;
                case "orbitl": case "orbitr": return true;   // circle the aimed (or nearest) enemy at 14 to 22 m, left or right
            }
            return false;
        }

        public static string State()
        {
            var sb = new StringBuilder();
            var g = HlGame.Instance;
            sb.Append("phase=").Append(g != null ? g.Phase.ToString() : "none");
            var r = Raid; var m = Me;
            if (r == null) return sb.ToString();
            sb.Append(" raid=").Append(r.Spec.Kind).Append(" state=").Append(r.State).Append(" clock=").Append(r.Clock.ToString("0", Inv));
            if (m != null) sb.Append(" mech=").Append(m.Armor.ToString("0", Inv)).Append('/').Append(m.MaxArmor.ToString("0", Inv)).Append(" heat=").Append(m.Heat.ToString("0", Inv))
                             .Append(" at=").Append(m.X.ToString("0", Inv)).Append(',').Append(m.Z.ToString("0", Inv));
            if (r.Truck != null)
                sb.Append(" truck=").Append(r.Truck.Armor.ToString("0", Inv)).Append(r.Truck.Alive ? "" : "(down)").Append(" truckAt=").Append(r.Truck.X.ToString("0", Inv)).Append(',').Append(r.Truck.Z.ToString("0", Inv))
                  .Append(" stop=").Append(r.CurStop).Append(r.RaceOn ? " impound=" + r.RaceT.ToString("0", Inv) : "");
            int near = 0, all = 0;
            if (m != null) foreach (var e in r.Enemies) { if (!e.Alive) continue; all++; if ((e.X - m.X) * (e.X - m.X) + (e.Z - m.Z) * (e.Z - m.Z) < 40f * 40f) near++; }
            sb.Append(" enemies=").Append(all).Append(" within40m=").Append(near);
            if (r.Truck != null && m != null && r.Level?.Mission?.Stops != null)
            {
                int si = r.CurStop >= 0 ? r.CurStop : r.NextStop;
                if (si >= 0 && si < r.Level.Mission.Stops.Length)
                {
                    var st = r.Level.Mission.Stops[si];
                    sb.Append(" stopKind=").Append(st.Kind).Append(r.CurStop >= 0 ? "(working)" : "(next)");
                    if (st.Controls != null)
                        for (int k = 0; k < st.Controls.Length; k++)
                        {
                            float cx = st.Controls[k][0], cz = st.Controls[k][2], dx = cx - m.X, dz = cz - m.Z;
                            float bearing = Mathf.DeltaAngle(R.Chase.Yaw, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);   // 0 ahead on screen, + right
                            sb.Append(" ctl").Append(k).Append("=").Append(Mathf.Sqrt(dx * dx + dz * dz).ToString("0", Inv)).Append("m@").Append(bearing.ToString("0", Inv)).Append("deg")
                              .Append(st.ControlR != null && k < st.ControlR.Length && st.ControlR[k] > 0 ? "(ring)" : "(console)");
                        }
                }
            }
            if (r.Truck != null) sb.Append(r.ClampOn ? " CLAMPED hp=" + r.ClampHp.ToString("0", Inv) : "").Append(r.ClamperId != 0 ? " clamperOut" : "");
            if (r.Truck != null) sb.Append(" truckGod=").Append(r.Dev.TruckGod ? "on" : "off");
            return sb.ToString();
        }
    }
}
