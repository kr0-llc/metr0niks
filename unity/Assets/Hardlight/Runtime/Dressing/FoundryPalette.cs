using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime.Dressing
{
    // The Foundry works palette (S2/F2, tech-artist 2026-11-24, kr0 option A of the mega-factory scope; spec
    // feedback/synthetic/tech-artist/2026-11-24-foundry-megafactory-look.md section 4 P2). The same role-by-role override the Undercity has
    // (BoardPalette.UndercityRole), for the Foundry: every ink role goes to the works set, so the district is one hue family (soot rust, hearth,
    // gunmetal, dome grey, bone) plus the accents. The crew's pink and cyan, State red and molten orange stay the only loud colours; State red only
    // on State marks (the annex stripe, the Vault ink: not remapped). View only: no cell, hash or sim colour index changes. `look works off` is the A/B.
    // A separate file so the kit import (KitCatalog.cs) and BoardPalette's other palettes stay untouched.
    public static class FoundryPalette
    {
        public const string SootRust = "643834", Hearth = "4a2c2a", GunmetalLight = "5c6074", GunmetalDark = "22232e", DomeGrey = "8a8f9c", Bone = "e8dcc4";
        /// Working steps between the set's hexes so building kinds still separate by value (spec P2 table; kr0 to mark them with the bible section).
        public const string RustLift = "7a4a40", WarmConcrete = "6e675c", GunmetalMid = "3a3d4d", DarkGlass = "3e4650", PillarGrey = "6f747f", DeckDark = "46423e";
        public const string Sodium = "ff9a2e", WarmWhite = "fff0d0";

        /// True while a Foundry level is drawn (DistrictView.Init sets it). False everywhere else, so no other district reads the override.
        public static bool Level;
        /// True while the works palette applies: a Foundry level and `look works` on (default).
        public static bool Active => Level && LookProfile.Works;

        /// The hall walls' warm mass and trim (`look kitwalls warm`) in the works palette: warm concrete over hearth.
        public static Color HallMass => BoardPalette.Hex(WarmConcrete);
        public static Color HallTrim => BoardPalette.Hex(Hearth);

        /// The works colour for an ink role (in a building kind), or false to keep the district's: Vault and State marks, the lit windows, the crew's pad ring and
        /// Netsight keep their own. Pure: tests read it.
        public static bool Role(byte i, BuildingKind kind, out Color c)
        {
            c = default; string hex = null;
            if (LookProfile.Kinds)
            {
                switch (kind)
                {
                    case BuildingKind.Noodle: hex = i == RInk.Ochre ? WarmConcrete : RustLift; break;
                    case BuildingKind.Clinic: hex = i == RInk.Stone ? DomeGrey : Bone; break;
                    case BuildingKind.Transit: hex = GunmetalMid; break;
                    case BuildingKind.StateAnnex: hex = GunmetalLight; break;     // State gunmetal; the red stays its stripe
                    case BuildingKind.Megacorp: hex = i == RInk.Glass ? DarkGlass : i == RInk.Indigo ? GunmetalDark : i == RInk.Cream ? Bone : GunmetalLight; break;
                }
            }
            if (hex == null) switch (i)
            {
                case RInk.Street: hex = "5b5651"; break;          // the Foundry concrete (BoardPalette.FoundryStreet)
                case RInk.Pave: hex = WarmConcrete; break;
                case RInk.Cream: hex = Bone; break;
                case RInk.Stone: hex = DomeGrey; break;
                case RInk.Indigo: hex = GunmetalDark; break;
                case RInk.Slate: hex = GunmetalLight; break;
                case RInk.Rust: hex = SootRust; break;
                case RInk.Ochre: hex = WarmConcrete; break;       // mustard walls and trims: concrete; hazard banding is the ground shader's own
                case RInk.AwnRed: hex = RustLift; break;
                case RInk.AwnTeal: hex = GunmetalMid; break;
                case RInk.Glass: hex = DarkGlass; break;
                case RInk.Pillar: hex = PillarGrey; break;
                case RInk.Deck: hex = DeckDark; break;
                case RInk.Rail: hex = GunmetalDark; break;
                case RInk.Garden: hex = GunmetalMid; break;
                case RInk.Tree: hex = Hearth; break;
                case RInk.Lane: hex = Bone; break;
                case RInk.Podium: hex = DomeGrey; break;
                case RInk.Tram: hex = Bone; break;
                case RInk.NeonPink: case RInk.Magenta: hex = Sodium; break;
                case RInk.NeonCyan: case RInk.WinCyan: hex = WarmWhite; break;
            }
            if (hex == null) return false;
            c = BoardPalette.Hex(hex); return true;
        }

        /// A shop neon's (kit display) works colour: pink becomes sodium, cyan warm white. The Krew keeps its colours off the shops.
        public static Color Neon(byte ink) => BoardPalette.Hex(ink == RInk.NeonCyan ? WarmWhite : Sodium);

        /// A wall sign's colour on the Foundry: pink and cyan are the Krew's only, so a shop's pink goes sodium and its cyan warm white; other hues stay. Pure.
        public static Color Sign(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out _);
            if (s < 0.25f) return c;
            float deg = h * 360f;
            if (deg >= 160f && deg < 260f) return BoardPalette.Hex(WarmWhite);                     // cyan and blue
            if (deg >= 260f || deg < 8f) return c.r >= 0.8f * c.b || deg < 8f ? BoardPalette.Hex(Sodium) : BoardPalette.Hex(WarmWhite);   // lilac and pink
            return c;
        }
    }
}
