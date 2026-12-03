using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardlight.Runtime
{
    /// The remappable keyboard actions HlInput reads. Right Shift (Dash), Numpad Enter (Extract) and the arrows (legs) stay fixed second keys.
    public enum Act : byte { Forward, Back, Left, Right, Dash, Jet, Ability, Ping, Use, Extract, Netsight, Slot1, Slot2, Slot3, Legend, Vision }   // Legend: the Netsight map legend (UI S4); Netsight: the map (M), Vision: Netsight vision (Tab), GDD-D267

    // One Key per action, unique across actions. Set/Parse/Serialize touch no Unity statics so EditMode tests call them directly;
    // only Current and the file IO reach persistentDataPath / JsonUtility.
    public sealed class KeyMap
    {
        public const int Count = 16;
        readonly Key[] keys = new Key[Count];

        public static KeyMap Default => new KeyMap();
        public KeyMap() { Reset(); }

        public static Key DefaultKey(Act a)
        {
            switch (a)
            {
                case Act.Forward: return Key.W;
                case Act.Back: return Key.S;
                case Act.Left: return Key.A;
                case Act.Right: return Key.D;
                case Act.Dash: return Key.LeftShift;
                case Act.Jet: return Key.Space;
                case Act.Ability: return Key.Q;
                case Act.Ping: return Key.R;
                case Act.Use: return Key.E;
                case Act.Extract: return Key.Enter;
                case Act.Netsight: return Key.M;    // GDD-D267 (kr0 2026-12-03): the map is M
                case Act.Vision: return Key.Tab;    // ... and Netsight vision is Tab
                case Act.Slot1: return Key.Digit1;
                case Act.Slot2: return Key.Digit2;
                case Act.Slot3: return Key.Digit3;
                case Act.Legend: return Key.L;
                default: return Key.None;
            }
        }

        public void Reset() { for (int i = 0; i < Count; i++) keys[i] = DefaultKey((Act)i); }

        public Key Get(Act a) => keys[(int)a];
        public bool Uses(Key k) { for (int i = 0; i < Count; i++) if (keys[i] == k) return true; return false; }   // T cycles the camera only while no action is bound to it

        /// Keys the game reads elsewhere can't be bound, or one press would do two things: Escape (pause), F1 to F12 (F8 reduced
        /// effects, dev tools), H (hide tips), ` (dev console), the fixed second keys HlInput reads anyway (the arrows, Right Shift,
        /// Numpad Enter), the map zoom (= and -).
        public static bool Allowed(Key k)
        {
            if (k == Key.None || k > Key.OEM5 || !Enum.IsDefined(typeof(Key), k)) return false;   // past OEM5: F13 to F24 (rare) and IMESelected (not a key)
            if (k >= Key.F1 && k <= Key.F12) return false;
            switch (k)
            {
                case Key.Escape: case Key.H: case Key.Backquote:
                case Key.Slash:   // ? opens the feedback form (GDD-D139); on most layouts ? is Shift + /

                case Key.UpArrow: case Key.DownArrow: case Key.LeftArrow: case Key.RightArrow:
                case Key.RightShift: case Key.NumpadEnter: case Key.Equals: case Key.Minus:
                // system keys: the OS or the keyboard takes them (review finding 4)
                case Key.LeftMeta: case Key.RightMeta: case Key.ContextMenu: case Key.PrintScreen: case Key.Pause:
                case Key.ScrollLock: case Key.CapsLock: case Key.NumLock:
                    return false;
            }
            return true;
        }

        /// Binds the key; a key already on another action swaps with it. False and nothing changed when the key is refused.
        public bool Set(Act a, Key k)
        {
            if (!Allowed(k) || (int)a >= Count) return false;
            int i = (int)a, old = (int)keys[i] == (int)k ? -1 : IndexOf(k);
            if (old >= 0) keys[old] = keys[i];
            keys[i] = k;
            return true;
        }

        int IndexOf(Key k) { for (int i = 0; i < Count; i++) if (keys[i] == k) return i; return -1; }

        /// Short text for the UI.
        public string Label(Act a) => KeyLabel(Get(a));

        public static string KeyLabel(Key k)
        {
            switch (k)
            {
                case Key.LeftShift: case Key.RightShift: return "Shift";
                case Key.LeftCtrl: case Key.RightCtrl: return "Ctrl";
                case Key.LeftAlt: case Key.RightAlt: return "Alt";
                case Key.Space: return "Space";
                case Key.Enter: return "Enter";
                case Key.Tab: return "Tab";
                case Key.Backquote: return "`";
            }
            string s = k.ToString();
            if (s.StartsWith("Digit")) return s.Substring(5);
            return s.Length > 0 ? s : "?";
        }

        /// "Forward=W;Back=S;..." (Act names and Key names).
        public string Serialize()
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < Count; i++) sb.Append(((Act)i).ToString()).Append('=').Append(keys[i].ToString()).Append(';');
            return sb.ToString();
        }

        /// Never throws. Defaults stand for any entry that is bad, unknown, refused or binds a key an earlier entry already took.
        public static KeyMap Parse(string s)
        {
            var map = new KeyMap();
            if (string.IsNullOrEmpty(s)) return map;
            var taken = new bool[Count]; var used = new System.Collections.Generic.HashSet<Key>();
            try
            {
                foreach (var part in s.Split(';'))
                {
                    int eq = part.IndexOf('=');
                    if (eq <= 0) continue;
                    string an = part.Substring(0, eq).Trim(), kn = part.Substring(eq + 1).Trim();
                    if (!Enum.TryParse<Act>(an, false, out var a) || !Enum.IsDefined(typeof(Act), a)) continue;
                    if (!Enum.TryParse<Key>(kn, false, out var k) || !Allowed(k)) continue;
                    if (taken[(int)a] || used.Contains(k)) continue;
                    taken[(int)a] = true; used.Add(k);
                    map.Set(a, k);
                }
            }
            catch (Exception) { return new KeyMap(); }
            return map;
        }

        [Serializable] class FileData { public string map; }

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "hardlight", "keys.json");

        static KeyMap current;
        /// The map HlInput reads: loaded once from persistentDataPath/hardlight/keys.json, defaults when there is none.
        public static KeyMap Current { get => current ?? (current = Load(DefaultPath)); set => current = value; }

        /// Never throws: a missing or unreadable file gives the defaults.
        public static KeyMap Load(string path)
        {
            try
            {
                if (!File.Exists(path)) return new KeyMap();
                var d = JsonUtility.FromJson<FileData>(File.ReadAllText(path));
                return Parse(d != null ? d.map : null);
            }
            catch (Exception) { return new KeyMap(); }
        }

        /// Temp file first, then replace, so an interrupted write never damages the old file. Never throws; false on failure.
        public bool Save(string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(new FileData { map = Serialize() }, true));
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
                return true;
            }
            catch (Exception) { return false; }
        }
    }
}
