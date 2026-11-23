using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime
{
    /// The saved language (GDD-D191): PlayerPrefs `hl.lang` (0 English, 1 Spanish). With no saved value the first start follows the system
    /// language (Spanish only for a Spanish system). Automated runs (batchmode, the Test Runner) read English unless HL_LANG says otherwise,
    /// so a tester's choice never changes a test's words.
    public static class LangSettings
    {
        public const string Key = "hl.lang";

        public static bool Saved => PlayerPrefs.HasKey(Key);

        /// The language to start with: the saved one, else the system's.
        public static Lang Initial(SystemLanguage system)
        {
            if (PlayerPrefs.HasKey(Key)) return PlayerPrefs.GetInt(Key, 0) == 1 ? Lang.Es : Lang.En;
            return system == SystemLanguage.Spanish ? Lang.Es : Lang.En;
        }

        /// Reads the language at game start and applies it.
        public static void Apply()
        {
            string forced = System.Environment.GetEnvironmentVariable("HL_LANG");
            if (!string.IsNullOrEmpty(forced)) { Loc.Set(Loc.FromCode(forced)); return; }
            if (Application.isBatchMode) { Loc.Set(Lang.En); return; }
            Loc.Set(Initial(Application.systemLanguage));
        }

        /// The Settings chip: switches now and keeps it on this device.
        public static void Choose(Lang l)
        {
            PlayerPrefs.SetInt(Key, l == Lang.Es ? 1 : 0);
            Loc.Set(l);
        }
    }

    /// Keeps a Text (or a button's label) on a key: it re-reads the words when the language changes, and on enabling for a screen that was
    /// hidden at the switch. `After` runs after each set (a word button re-fits to its text). Bind static words only: a text a screen
    /// fills itself is re-filled by that screen.
    [DisallowMultipleComponent]
    public sealed class LocBind : MonoBehaviour
    {
        public string Key;
        public object[] Args;
        public System.Action<Text> After;
        Text text; bool following;

        public static Text Bind(Text t, string key, params object[] args)
        {
            if (t == null) return null;
            var b = t.GetComponent<LocBind>();
            if (b == null) b = t.gameObject.AddComponent<LocBind>();
            b.text = t; b.Key = key; b.Args = args != null && args.Length > 0 ? args : null; b.Apply();
            if (!b.following) { b.following = true; Loc.Follow(b, b.Apply); }
            return t;
        }

        public static Button Bind(Button button, string key, System.Action<Text> after = null)
        {
            if (button == null) return null;
            var t = button.GetComponentInChildren<Text>(true);
            Bind(t, key); t.GetComponent<LocBind>().After = after;
            return button;
        }

        void OnEnable() { Apply(); }   // a text hidden at the switch; the switch itself reaches it through Loc.Follow (set in Bind)

        public void Apply()
        {
            if (text == null) text = GetComponent<Text>();
            if (text == null || Key == null) return;
            text.text = Args == null ? Loc.T(Key) : Loc.T(Key, Args);
            After?.Invoke(text);
        }
    }
}
