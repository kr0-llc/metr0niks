using System;
using System.Globalization;

namespace Hardlight.Runtime.Dressing
{
    /// One named look: the shader pick, the Flat Kit style and the look tunables the console sets (`look flatsteps|flatshadow|flatgrade|celband|
    /// celline|celenemy|grime|sodium`, `look rain on|off`). A profile applies them all at once; a saved one keeps them on this device.
    public struct LookSet
    {
        public string Name;
        public ShaderLook Look; public FlatKitStyle Style;
        public float FlatSteps, FlatShadow, FlatGrade, CelBand, CelLine, CelEnemyLine, Grime, Sodium;
        public bool Rain;

        /// Two sets show the same picture (the name and, outside Flat Kit, the style do not count).
        public bool SameLook(in LookSet o) =>
            Look == o.Look && (Look != ShaderLook.FlatKit || Style == o.Style) && Near(FlatSteps, o.FlatSteps) && Near(FlatShadow, o.FlatShadow) && Near(FlatGrade, o.FlatGrade)
            && Near(CelBand, o.CelBand) && Near(CelLine, o.CelLine) && Near(CelEnemyLine, o.CelEnemyLine) && Near(Grime, o.Grime) && Near(Sodium, o.Sodium) && Rain == o.Rain;
        static bool Near(float a, float b) => Math.Abs(a - b) < 1e-3f;

        static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        /// "v1|name|look|style|steps|shadow|grade|celband|celline|celenemy|grime|sodium|rain" (the name never holds a bar).
        public string Write() => string.Join("|", "v1", (Name ?? "").Replace("|", " "), ((int)Look).ToString(CultureInfo.InvariantCulture), ((int)Style).ToString(CultureInfo.InvariantCulture),
            F(FlatSteps), F(FlatShadow), F(FlatGrade), F(CelBand), F(CelLine), F(CelEnemyLine), F(Grime), F(Sodium), Rain ? "1" : "0");

        /// Reads Write's text; false (and the default look) for anything else, so a bad save never breaks the look.
        public static bool TryRead(string s, out LookSet set)
        {
            set = LookProfile.Defaults("");
            if (string.IsNullOrEmpty(s)) return false;
            var p = s.Split('|');
            if (p.Length != 13 || p[0] != "v1") return false;
            var f = new float[8];
            for (int i = 0; i < 8; i++)
                if (!float.TryParse(p[4 + i], NumberStyles.Float, CultureInfo.InvariantCulture, out f[i]) || float.IsNaN(f[i]) || float.IsInfinity(f[i])) return false;
            if (!int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int look) || look < 0 || look > (int)ShaderLook.FlatKit) return false;
            if (!int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int style) || style < 0 || style > (int)FlatKitStyle.Comic) return false;
            set = new LookSet
            {
                Name = p[1], Look = (ShaderLook)look, Style = (FlatKitStyle)style,
                FlatSteps = f[0], FlatShadow = f[1], FlatGrade = f[2], CelBand = f[3], CelLine = f[4], CelEnemyLine = f[5], Grime = f[6], Sodium = f[7], Rain = p[12] == "1",
            };
            set.Clamp();
            return true;
        }

        /// Keeps every value in the range its console command allows.
        public void Clamp()
        {
            FlatSteps = (float)Math.Round(Math.Max(1f, Math.Min(4f, FlatSteps))); FlatShadow = Math.Max(0.2f, Math.Min(0.9f, FlatShadow)); FlatGrade = Math.Max(0f, Math.Min(1f, FlatGrade));
            CelBand = Math.Max(0.05f, Math.Min(0.95f, CelBand)); CelLine = Math.Max(1f, Math.Min(20f, CelLine)); CelEnemyLine = Math.Max(1f, Math.Min(20f, CelEnemyLine));
            Grime = Math.Max(0f, Math.Min(2f, Grime)); Sodium = Math.Max(0f, Math.Min(1.5f, Sodium));
        }
    }

    // Look profiles (kr0 2026-12-07 on TDD-D59: "i also want multiple profiles for looks"). Settings, Display, the Shader list now also holds
    // PROFILES: three built-in looks (Standard, the default; Bold comic; Noir rain) and three slots the player fills with SAVE CURRENT (the look
    // on now, console tweaks included). Picking one applies the whole set at once and is kept on this device (ProfileKey); the slots keep their
    // sets under SlotKey + n. The Shader dropdown still picks the shader alone. View only; nothing here is a rule.
    public static partial class LookProfile
    {
        public const string ProfileKey = "hl.lookProfile1", SlotKey = "hl.lookSlot1.";
        public const int Slots = 3;

        /// The default look under a name.
        public static LookSet Defaults(string name) => new LookSet
        {
            Name = name, Look = DefaultShader, Style = DefaultStyle, FlatSteps = DefaultFlatSteps, FlatShadow = DefaultFlatShadow, FlatGrade = DefaultFlatGrade,
            CelBand = DefaultCelBand, CelLine = DefaultCelLine, CelEnemyLine = DefaultCelEnemyLine, Grime = DefaultGrime, Sodium = DefaultSodium, Rain = false,
        };

        /// The built-in profiles, Loc keys "set.prof" + i. Standard (0) is the default look.
        static LookSet[] builtins;   // lazy, as SnapshotSwitches (QA 2026-12-09): no cross-file static initialiser order in a partial class
        public static LookSet[] Builtins => builtins ??= BuildBuiltins();
        static LookSet[] BuildBuiltins()
        {
            var std = Defaults("Standard");
            var bold = Defaults("Bold comic"); bold.Look = ShaderLook.FlatKit; bold.Style = FlatKitStyle.Comic; bold.CelLine = 6.5f; bold.CelEnemyLine = 3.5f; bold.FlatSteps = 2f; bold.FlatShadow = 0.45f;
            var noir = Defaults("Noir rain"); noir.Look = ShaderLook.Ink; noir.Rain = true; noir.Grime = 1.6f; noir.Sodium = 1.2f;
            return new[] { std, bold, noir };
        }

        /// The look on now as a set.
        public static LookSet Capture(string name) => new LookSet
        {
            Name = name, Look = Shader, Style = Style, FlatSteps = FlatSteps, FlatShadow = FlatShadow, FlatGrade = FlatGrade,
            CelBand = CelBand, CelLine = CelLine, CelEnemyLine = CelEnemyLine, Grime = Grime, Sodium = Sodium, Rain = Rain,
        };

        /// Puts a set on: every value at once, one Changed. Does not save.
        public static void Apply(LookSet s)
        {
            s.Clamp();
            Shader = s.Look; Style = s.Style;
            FlatSteps = s.FlatSteps; FlatShadow = s.FlatShadow; FlatGrade = s.FlatGrade;
            CelBand = s.CelBand; CelLine = s.CelLine; CelEnemyLine = s.CelEnemyLine; Grime = s.Grime; Sodium = s.Sodium;
            Rain = s.Rain; RainSet = s.Rain;   // only a rainy profile overrides op 2's own night rain
            Changed?.Invoke();
        }

        /// Profile ids: 0..Builtins-1 the built-ins, then Slots saved slots.
        public static int ProfileCount => Builtins.Length + Slots;
        public static bool IsSlot(int id) => id >= Builtins.Length && id < ProfileCount;

        /// The set of slot n (0..Slots-1), if one is saved.
        public static bool SlotSet(int n, out LookSet s)
        {
            s = Defaults("");
            if (n < 0 || n >= Slots || !LookSet.TryRead(UnityEngine.PlayerPrefs.GetString(SlotKey + n, ""), out s)) return false;
            if (!InMenu(s.Look, s.Style)) { s.Look = DefaultShader; s.Style = DefaultStyle; }   // the shipped list hides this slot's look (Sandbox slice 5): the default look, its tunables stay
            return true;
        }

        /// The set behind a profile id (false: an empty slot or no such id).
        public static bool ProfileSet(int id, out LookSet s)
        {
            if (id >= 0 && id < Builtins.Length) { s = Builtins[id]; return true; }
            return SlotSet(id - Builtins.Length, out s);
        }

        /// The profile showing now: the saved pick if it still matches the look on, else the first that matches, else -1 (a look of your own, unsaved).
        public static int ActiveProfile
        {
            get
            {
                var now = Capture("");
                int saved = UnityEngine.PlayerPrefs.GetInt(ProfileKey, 0);
                if (ProfileSet(saved, out var s) && s.SameLook(now)) return saved;
                for (int i = 0; i < ProfileCount; i++) if (ProfileSet(i, out s) && s.SameLook(now)) return i;
                return -1;
            }
        }

        /// Picks a profile: applies it, keeps the pick and its shader and style on this device (the Shader dropdown reads them). An empty slot does nothing.
        public static bool PickProfile(int id)
        {
            if (!ProfileSet(id, out var s)) return false;
            UnityEngine.PlayerPrefs.SetInt(ProfileKey, id);
            UnityEngine.PlayerPrefs.SetInt(ShaderKey, (int)s.Look);
            if (s.Look == ShaderLook.FlatKit) UnityEngine.PlayerPrefs.SetInt(StyleKey, (int)s.Style);
            UnityEngine.PlayerPrefs.Save();
            Apply(s);
            return true;
        }

        /// SAVE CURRENT: the look on now into slot n, named "My look n+1", and picked. Returns its profile id.
        public static int SaveSlot(int n)
        {
            n = Math.Max(0, Math.Min(Slots - 1, n));
            var s = Capture("My look " + (n + 1));
            UnityEngine.PlayerPrefs.SetString(SlotKey + n, s.Write());
            UnityEngine.PlayerPrefs.SetInt(ProfileKey, Builtins.Length + n);
            UnityEngine.PlayerPrefs.Save();
            return Builtins.Length + n;
        }

        /// The Sandbox's game slot button: SaveSlot, and the shader (and Flat Kit style) pick kept on this device the way PickProfile does, so the slot's look and
        /// Settings agree and ActiveProfile reads the slot. Only the slot's own values travel (see LookSet); lineweight, facade, roofs, fleet, Ink lines and switches do not.
        public static int SaveSlotAndLook(int n)
        {
            int id = SaveSlot(n);
            UnityEngine.PlayerPrefs.SetInt(ShaderKey, (int)Shader);
            if (Shader == ShaderLook.FlatKit) UnityEngine.PlayerPrefs.SetInt(StyleKey, (int)Style);
            UnityEngine.PlayerPrefs.Save();
            return id;
        }

        /// The slot SAVE CURRENT writes: the active slot if a slot is showing, else the first empty one, else the last.
        public static int SaveTarget()
        {
            int a = ActiveProfile;
            if (IsSlot(a)) return a - Builtins.Length;
            for (int n = 0; n < Slots; n++) if (!SlotSet(n, out _)) return n;
            return Slots - 1;
        }

        /// Empties slot n; the pick falls back to Standard if it was that slot (the look on stays as it is).
        public static void ClearSlot(int n)
        {
            if (n < 0 || n >= Slots) return;
            UnityEngine.PlayerPrefs.DeleteKey(SlotKey + n);
            if (UnityEngine.PlayerPrefs.GetInt(ProfileKey, 0) == Builtins.Length + n) UnityEngine.PlayerPrefs.SetInt(ProfileKey, 0);
            UnityEngine.PlayerPrefs.Save();
        }

        /// At start (HlLook): the saved profile's tunables, without raising Changed. The shader and style come from their own keys, which a pick also wrote.
        public static void LoadProfile()
        {
            if (!ProfileSet(UnityEngine.PlayerPrefs.GetInt(ProfileKey, 0), out var s)) return;
            s.Clamp();
            FlatSteps = s.FlatSteps; FlatShadow = s.FlatShadow; FlatGrade = s.FlatGrade;
            CelBand = s.CelBand; CelLine = s.CelLine; CelEnemyLine = s.CelEnemyLine; Grime = s.Grime; Sodium = s.Sodium;
            if (s.Rain) { Rain = true; RainSet = true; }
        }
    }
}
