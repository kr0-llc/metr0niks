using System;

namespace Hardlight.Runtime.Dressing
{
    // The look A/B (BOARD.md, District ambience and State skins; Cyberpunk lighting round 1 added neon): six switches, each on by default (the new look). A dev command
    // (`look old|new`, `look <switch> on|off`) flips them at runtime so old and new can be compared at the same camera. View only;
    // nothing here is a rule. Dressing reads Decals, SignRule and Kinds at Build; HlLook (tech-artist) reads Night, StateSkin and Neon.
    public static class LookProfile
    {
        public static readonly string[] Names = { "night", "decals", "signrule", "stateskin", "kinds", "neon" };

        public static bool Night = true;        // the night-rain profile (HlLook)
        public static bool Decals = true;       // the quieter ground decals (HlDressing.Ground)
        public static bool SignRule = true;     // signs only over shutters and at corners (HlDressing)
        public static bool StateSkin = true;    // the State red grade on issued bodies (TripoKit)
        public static bool Kinds = true;        // five building kinds: one colour block, trim and roof prop each (HlDressing, BoardPalette)
        public static bool Neon = true;         // the cyberpunk lighting (HlLook, under Night only): ink-pass grade, window runs, sign spill, haze, LUT

        // Raised after any switch changes, so the owners can rebuild (the dressing) or re-apply (HlLook.ApplyProfile).
        public static event Action Changed;

        public static bool Get(string name)
        {
            switch (Norm(name))
            {
                case "night": return Night;
                case "decals": return Decals;
                case "signrule": return SignRule;
                case "stateskin": return StateSkin;
                case "kinds": return Kinds;
                case "neon": return Neon;
                default: throw new ArgumentException("no look switch " + name + " (" + string.Join(" ", Names) + ")");
            }
        }

        // Raises Changed only when the switch actually changes (a repeated `look decals on` rebuilds nothing).
        public static void Set(string name, bool on)
        {
            if (Get(name) == on) return;
            switch (Norm(name))
            {
                case "night": Night = on; break;
                case "decals": Decals = on; break;
                case "signrule": SignRule = on; break;
                case "stateskin": StateSkin = on; break;
                case "kinds": Kinds = on; break;
                case "neon": Neon = on; break;
            }
            Changed?.Invoke();
        }

        // look old: all six off; look new: all six on
        public static void SetAll(bool on)
        {
            bool any = Night != on || Decals != on || SignRule != on || StateSkin != on || Kinds != on || Neon != on;
            Night = Decals = SignRule = StateSkin = Kinds = Neon = on;
            if (any) Changed?.Invoke();
        }

        static string Norm(string s) => (s ?? "").ToLowerInvariant().Replace("-", "").Replace("_", "");

        public static string Describe()
        {
            var sb = new System.Text.StringBuilder("look");
            foreach (var n in Names) sb.Append(' ').Append(n).Append(' ').Append(Get(n) ? "on" : "off");
            return sb.ToString();
        }
    }
}
