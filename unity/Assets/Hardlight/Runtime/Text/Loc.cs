using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Hardlight.Runtime
{
    /// The two languages the game speaks (GDD-D191): English, and Spanish for the playtesters who read it.
    public enum Lang { En = 0, Es = 1 }

    /// The player's words, by key (GDD-D191, TDD "Text and language"): our own string tables, one flat file per language
    /// (Resources/Text/lang/en.json, es.json; one `"key": "value"` per line). `Loc.T(key)` reads the current language and falls back to
    /// English for a key the Spanish table lacks (one log per missing key, never one per frame). Names of districts and ops stay English.
    /// A switch (`Loc.Set`) raises `Changed` at once; open screens re-read their words in it, so nothing needs a restart. Pure strings and
    /// a static table: no rule reads it, the Sim never sees a word.
    public static class Loc
    {
        public static Lang Current { get; private set; } = Lang.En;
        /// Raised after the language changes (not on a Set to the same language).
        public static event Action Changed;

        /// Where a table's JSON comes from: the Resources file by default, a test's own text when set.
        public static Func<Lang, string> Source = ResourceSource;
        static readonly Dictionary<string, string>[] tables = new Dictionary<string, string>[2];
        static readonly HashSet<string> logged = new HashSet<string>();
        /// Keys logged as missing since the last Reload (tests read it).
        public static int MissingLogged => logged.Count;

        public static string Code(Lang l) => l == Lang.Es ? "es" : "en";
        /// How the language names itself on the Settings chip.
        public static string Native(Lang l) => l == Lang.Es ? "ESPAÑOL" : "ENGLISH";
        public static Lang FromCode(string c) => c != null && c.StartsWith("es", StringComparison.OrdinalIgnoreCase) ? Lang.Es : Lang.En;

        static string ResourceSource(Lang l) { var ta = Resources.Load<TextAsset>("Text/lang/" + Code(l)); return ta != null ? ta.text : null; }

        /// Drops the loaded tables (and the missing-key log); the next T reads them again.
        public static void Reload() { tables[0] = tables[1] = null; logged.Clear(); }

        public static Dictionary<string, string> Table(Lang l)
        {
            int i = (int)l;
            if (tables[i] == null)
            {
                string json = null;
                try { json = Source(l); } catch (Exception e) { Debug.LogWarning("[Hardlight] Loc: " + Code(l) + " table failed: " + e.Message); }
                tables[i] = json != null ? Parse(json) : new Dictionary<string, string>();
            }
            return tables[i];
        }

        public static bool Has(Lang l, string key) => Table(l).ContainsKey(key);

        /// The words for a key in the current language; English when Spanish lacks it; the key itself when neither has it.
        public static string T(string key)
        {
            if (key == null) return "";
            if (Current != Lang.En && Table(Current).TryGetValue(key, out var s)) return s;
            if (Table(Lang.En).TryGetValue(key, out var en))
            {
                if (Current != Lang.En) LogOnce(key, "missing in " + Code(Current) + ", using en");
                return en;
            }
            LogOnce(key, "missing in en");
            return key;
        }

        /// T with string.Format arguments ({0}, {1}), culture-free so a number never turns into 1,5.
        public static string T(string key, params object[] args)
        {
            string f = T(key);
            try { return string.Format(CultureInfo.InvariantCulture, f, args); }
            catch (FormatException) { LogOnce(key + "#fmt", "bad format"); return f; }
        }

        static void LogOnce(string key, string why)
        {
            if (logged.Add(key)) Debug.LogWarning("[Hardlight] Loc: \"" + key + "\" " + why);
        }

        /// Calls `onChange` on each switch while `owner` is active and enabled, and drops itself once the owner is destroyed. A subscription
        /// made at build time, not in OnEnable: Edit Mode never calls OnEnable on a plain MonoBehaviour, so the EditMode tests of an open
        /// screen saw no switch (final pass 2026-11-23, LangTests). A screen hidden at the switch re-reads its words in its own OnEnable.
        public static void Follow(Behaviour owner, Action onChange)
        {
            Action h = null;
            h = () => { if (owner == null) { Changed -= h; return; } if (owner.enabled && owner.gameObject.activeInHierarchy) onChange(); };   // not isActiveAndEnabled: Edit Mode keeps it false without OnEnable
            Changed += h;
        }

        /// Switches the language and tells every open screen. Kept in PlayerPrefs by LangSettings.
        public static void Set(Lang l)
        {
            if (l == Current) return;
            Current = l;
            Changed?.Invoke();
        }

        // ---- the flat JSON object: {"key": "value", ...}; strings only; keys starting with "_" are notes, not words

        public static Dictionary<string, string> Parse(string json)
        {
            var d = new Dictionary<string, string>();
            int i = 0, n = json.Length;
            void Ws() { while (i < n && char.IsWhiteSpace(json[i])) i++; }
            string Str()
            {
                if (i >= n || json[i] != '"') throw new FormatException("a string was expected at " + i);
                i++; var sb = new StringBuilder();
                while (i < n && json[i] != '"')
                {
                    char c = json[i++];
                    if (c != '\\') { sb.Append(c); continue; }
                    char e = json[i++];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u': sb.Append((char)Convert.ToInt32(json.Substring(i, 4), 16)); i += 4; break;
                        default: sb.Append(e); break;   // \" \\ \/
                    }
                }
                i++; return sb.ToString();
            }
            Ws(); if (i >= n || json[i] != '{') throw new FormatException("an object was expected");
            i++; Ws();
            while (i < n && json[i] != '}')
            {
                string k = Str(); Ws();
                if (i >= n || json[i] != ':') throw new FormatException("a colon was expected after " + k);
                i++; Ws(); string v = Str(); Ws();
                if (!k.StartsWith("_", StringComparison.Ordinal)) d[k] = v;
                if (i < n && json[i] == ',') i++;
                Ws();
            }
            return d;
        }
    }
}
