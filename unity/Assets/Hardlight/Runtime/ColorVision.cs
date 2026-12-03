using UnityEngine;

namespace Hardlight.Runtime
{
    /// <summary>
    /// The colourblind setting (kr0 2026-12-03, Settings > Display > Colour vision: OFF, PROTANOPIA, DEUTERANOPIA, TRITANOPIA), kept in
    /// PlayerPrefs "hl.colorvision" with the other device settings. View only: no rule reads it.
    ///
    /// Six signal roles carry meaning by colour. Each has its normal colour (<see cref="Signal"/> in mode Off) and a hand-picked colour per
    /// mode, chosen so that all six stay apart after that colour vision loss is simulated (the EditMode test measures it, Machado 2009 matrices):
    ///   Mob = State red (enemies, boss, cameras' red), Hazard = orange (hazard lanes, tells), Camera = amber (camera marks, Netsight camera
    ///   vision), Pod = green (supply pods, repair pods), ScanPath = cyan (Trace and scan paths, the partner's team colour), Vault = pink (vaults,
    ///   the crew's pink; the P1 orange host colour follows Hazard).
    /// The Netsight vision colours should read <c>ColorVision.Mob/Camera/Vault/Hazard/Pod/ScanPath</c> (or Map their own colour).
    /// <see cref="Map"/> sorts any saturated colour into its role by hue and returns that role's colour at the same brightness (HDR kept), so a
    /// dark trim stays dark; pale and grey colours pass through. Views call it when they build, so a change in Settings reaches the next
    /// mission (or the next screen); the chips say so.
    /// </summary>
    public static class ColorVision
    {
        public enum Kind { Off = 0, Protanopia = 1, Deuteranopia = 2, Tritanopia = 3 }
        public enum Role { Mob = 0, Hazard = 1, Camera = 2, Pod = 3, ScanPath = 4, Vault = 5 }

        public const string Key = "hl.colorvision";
        public static readonly string[] ChipNames = { "OFF", "PROTANOPIA", "DEUTERANOPIA", "TRITANOPIA" };

        static readonly string[][] Palette =
        {
            //             Mob       Hazard    Camera    Pod       ScanPath  Vault
            new[] { "e0263f", "ff8a2a", "ffc247", "6bff80", "45e0ff", "ff4f9a" },   // Off: today's colours
            new[] { "d9355c", "f4ad64", "f5ff00", "1b06ff", "00fff9", "dc85ff" },   // Protanopia (worst pair 52 dE after simulation)
            new[] { "d9365c", "cc7100", "feff80", "4747e2", "00abf6", "ff54be" },   // Deuteranopia (worst pair 38)
            new[] { "e70200", "ec8d3b", "f2fb19", "00ff08", "0063dc", "9000d6" },   // Tritanopia (worst pair 52)
        };

        static readonly Color[][] table = Build();
        static Color[][] Build()
        {
            var t = new Color[Palette.Length][];
            for (int m = 0; m < Palette.Length; m++)
            {
                t[m] = new Color[6];
                for (int r = 0; r < 6; r++) { ColorUtility.TryParseHtmlString("#" + Palette[m][r], out var c); t[m][r] = c; }
            }
            return t;
        }

        static int cached = -1;
        public static Kind Mode
        {
            get
            {
                if (cached >= 0) return (Kind)cached;
                // A static initializer of a MonoBehaviour (ActorViews.OrbCore) reads this before Unity allows PlayerPrefs: answer Off and read again later.
                try { cached = Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, 3); }
                catch (UnityException) { return Kind.Off; }
                return (Kind)cached;
            }
            set { cached = (int)value; PlayerPrefs.SetInt(Key, cached); PlayerPrefs.Save(); }
        }
        /// <summary>Tests: forget the cached value so the next read comes from PlayerPrefs.</summary>
        public static void Reload() => cached = -1;

        /// <summary>The colour of a signal role in a mode.</summary>
        public static Color Of(Role role, Kind mode) => table[(int)mode][(int)role];
        public static Color Signal(Role role) => Of(role, Mode);
        public static Color Mob => Signal(Role.Mob);
        public static Color Hazard => Signal(Role.Hazard);
        public static Color Camera => Signal(Role.Camera);
        public static Color Pod => Signal(Role.Pod);
        public static Color ScanPath => Signal(Role.ScanPath);
        public static Color Vault => Signal(Role.Vault);

        /// <summary>Which signal role a colour belongs to by hue, or -1 when it is grey, pale, dark or blue (blue is safe in every mode).</summary>
        public static int RoleOf(Color c)
        {
            Color.RGBToHSV(new Color(Mathf.Min(c.r, 1f), Mathf.Min(c.g, 1f), Mathf.Min(c.b, 1f)), out float h, out float s, out float v);
            float peak = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            if (s < 0.45f || peak < 0.25f) return -1;
            float d = h * 360f;
            if (d >= 345f || d < 15f) return (int)Role.Mob;
            if (d < 40f) return (int)Role.Hazard;
            if (d < 70f) return (int)Role.Camera;
            if (d < 170f) return (int)Role.Pod;
            if (d < 205f) return (int)Role.ScanPath;
            if (d < 265f) return -1;
            return (int)Role.Vault;
        }

        public static Color Map(Color c) => Map(c, Mode);

        public static Color Map(Color c, Kind mode)
        {
            if (mode == Kind.Off) return c;
            int role = RoleOf(c); if (role < 0) return c;
            float peak = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            var t = table[(int)mode][role]; float tp = Mathf.Max(t.r, Mathf.Max(t.g, t.b));
            float k = peak / tp;   // the role colour at the source's brightness (HDR kept)
            return new Color(t.r * k, t.g * k, t.b * k, c.a);
        }
    }
}
