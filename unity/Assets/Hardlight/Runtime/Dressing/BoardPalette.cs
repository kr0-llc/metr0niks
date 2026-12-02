using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime.Dressing
{
    // The district's colours after the daylight boards (art/boards-hardlight/ink-gameplay.jpg, ink-level.jpg): overcast
    // grey-lavender and slate-blue concrete, cream paper, light asphalt with lane marks; neon only as small pastel accents.
    // Look only. The sim's colour indices are untouched; DistrictView remaps them here (the Feel palette stays for actors).
    //
    // District ambience (BOARD.md item 5, tech-artist): under LookProfile.Kinds each building kind gets one colour block, keyed on
    // (wall byte, band), the same map BuildingKinds.Of uses, so a Rust wall in the undercity is the noodle shack's brick while the
    // same byte elsewhere keeps the base colour. Every block stays under 0.55 saturation, below the neon (crew pink is 0.69), so neon
    // stays the only saturated light (art/style/hardlight-ink.md); the five kinds sit 25 degrees of hue or 0.15 of value apart. Government red lives on the State annex's stripe (BuildingKinds.StateRed), never on a block.
    public static class BoardPalette
    {
        /// The Foundry industrial floor's concrete (slice F1, look paper s4: warm grey, hue 25-40, saturation under 0.12, value 0.30-0.40;
        /// trim_layout_g `street`, the art-director's starting point, kr0 to confirm). Every look draws it while FoundryGround holds.
        public static readonly Color FoundryStreet = Hex("5b5651");
        /// True while a Foundry level draws its industrial floor (DistrictView.Ground sets it at Init and on `look ground`): the street ink
        /// is the Foundry concrete, so the street materials, StreetColour and the outskirts' skirt follow. False everywhere else.
        public static bool FoundryGround;

        /// True while an Undercity level is drawn (DistrictView.Init sets it): the Undercity's baked voxel columns and glow cells use UndercityRole's colours (S5,
        /// kr0 2026-11-23: pink and cyan are the Krew's only). View only: no cell, hash or other district changes. `UndercityRecolour = false` is the A/B.
        public static bool UndercityLevel, UndercityRecolour = true;
        /// The Undercity's asphalt (and deck) as a neutral dark grey with a slight cool cast, not the district's violet (S5; `false` is the A/B). Needs a Recolour after a change.
        public static bool UndercityNeutralStreet = true;

        /// The Undercity's colour for an ink role in a band, or false to keep the district's: no teal, cyan, blue, magenta or lilac. Transit and megacorp
        /// blocks are gunmetal, concrete and dark blue-grey; neon and cyan windows are sodium, white or red. PadPaint and Holo stay (the Krew's pad ring, Netsight).
        /// Pure: tests read it.
        public static bool UndercityRole(byte i, BuildingKind kind, out Color c)
        {
            c = default; string hex = null;
            if (LookProfile.Kinds && kind == BuildingKind.Transit) hex = "4a525c";
            else if (LookProfile.Kinds && kind == BuildingKind.Megacorp) hex = i == RInk.Glass ? "7f8894" : i == RInk.Indigo ? "3b4353" : i == RInk.Cream ? "b9b8b2" : "6f7783";
            else switch (i)
            {
                case RInk.Street: if (UndercityNeutralStreet) hex = "4a4d52"; break;   // day asphalt: the flat base 4a4656 reads violet
                case RInk.Deck: if (UndercityNeutralStreet) hex = "505358"; break;     // within a value step of the asphalt, as the district's
                case RInk.AwnTeal: hex = "434d56"; break;
                case RInk.Glass: hex = "7f8894"; break;
                case RInk.Slate: hex = "566170"; break;
                case RInk.Indigo: hex = "3b4353"; break;
                case RInk.NeonPink: hex = "ff9a2e"; break;      // sodium
                case RInk.NeonCyan: case RInk.WinCyan: hex = "fff0d0"; break;   // warm white
                case RInk.Magenta: hex = "ff4a3a"; break;       // red
                case RInk.AwnRed: hex = "b8283c"; break;        // A5: the base awning red is pink (d0407a); in the Undercity it is the State red
            }
            if (hex == null) return false;
            c = Hex(hex); return true;
        }

        // ---- A5 (kr0 2026-12-01): State pieces never carry the Krew's pink or cyan; megacorp art that wants a magenta sits at least 35 degrees of hue off the Krew pink.
        public static readonly Color KrewPink = Hex("ff4f9a"), KrewCyan = Hex("38e1ff");
        /// The hue gap (degrees) a megacorp magenta keeps from the Krew pink, and the half-width of the band that reads as "Krew pink" or "Krew cyan".
        public const float MegacorpHueGap = 35f, KrewBand = 22f;
        /// The megacorp magenta: a plum-violet 49 degrees of hue off the Krew pink (331 degrees), so the two never read as one colour.
        public static readonly Color MegacorpMagenta = Hex("a64fd8");
        /// The State's red and its warm white: what a Krew-toned State colour becomes.
        public static readonly Color StateRedRole = Hex("b8283c"), StateWhiteRole = Hex("fff0d0");

        public static float HueDeg(Color c) { Color.RGBToHSV(c, out float h, out _, out _); return h * 360f; }
        /// The shortest hue distance between two colours, in degrees (0 to 180).
        public static float HueGap(Color a, Color b) { float d = Mathf.Abs(HueDeg(a) - HueDeg(b)); return d > 180f ? 360f - d : d; }
        /// True for a saturated, bright colour whose hue is pink or magenta (300 to 345 degrees; the Krew pink is 331).
        public static bool IsKrewPinkTone(Color c) { Color.RGBToHSV(c, out _, out float s, out float v); float h = HueDeg(c); return s >= 0.25f && v >= 0.3f && h >= 300f && h <= 345f; }   // 300 to 345 degrees: pink and magenta; the State red (351) and sodium are outside
        /// True for a saturated, bright colour within KrewBand degrees of the Krew cyan (hue 190).
        public static bool IsKrewCyanTone(Color c) { Color.RGBToHSV(c, out _, out float s, out float v); return s >= 0.25f && v >= 0.3f && HueGap(c, KrewCyan) <= KrewBand; }
        public static bool IsKrewTone(Color c) => IsKrewPinkTone(c) || IsKrewCyanTone(c);

        /// A colour on a State piece: Krew pink becomes State red and Krew cyan State warm white (same value); everything else is returned unchanged. Pure.
        public static Color StateSafe(Color c)
        {
            if (!IsKrewTone(c)) return c;
            Color.RGBToHSV(c, out _, out _, out float v);
            var t = IsKrewPinkTone(c) ? StateRedRole : StateWhiteRole;
            Color.RGBToHSV(t, out float th, out float ts, out float tv);
            var o = Color.HSVToRGB(th, ts, Mathf.Clamp(v, tv * 0.8f, 1f)); o.a = c.a; return o;
        }

        /// A megacorp's magenta: a colour within MegacorpHueGap degrees of the Krew pink is turned (hue only) to the plum side, MegacorpHueGap + 14 degrees off; others are returned unchanged. Pure.
        public static Color MegacorpHue(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (s < 0.25f || HueGap(c, KrewPink) >= MegacorpHueGap) return c;
            var o = Color.HSVToRGB((HueDeg(KrewPink) - (MegacorpHueGap + 14f)) / 360f, s, v); o.a = c.a; return o;
        }

        // ---- Round 3 (kr0 2026-12-01): commerce signs, boards and kit neon keep pink only when tinted at least 35 degrees of hue off the Krew pink; cyan stays the Krew's (commerce goes white or amber).
        /// The commerce pink: a pink pixel's hue is pushed to the violet side (the plum, 49 degrees off) or, for a red-leaning pink, to the orange-red side (49 degrees off), so every pink that
        /// stays is at least MegacorpHueGap degrees from the Krew pink. Saturation and value are kept. Others are returned unchanged. Pure.
        public static Color CommercePink(Color c, float minSat = 0.25f)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (s < minSat || v < 0.2f || HueGap(c, KrewPink) >= MegacorpHueGap) return c;
            float kp = HueDeg(KrewPink), hd = h * 360f, off = MegacorpHueGap + 14f;
            float nh = hd <= kp ? kp - off : kp + off; nh = (nh % 360f + 360f) % 360f;
            var o = Color.HSVToRGB(nh / 360f, s, v); o.a = c.a; return o;
        }

        /// The cyan and teal hue band (degrees) that commerce never shows.
        public const float CommerceCyanLo = 150f, CommerceCyanHi = 230f;
        public static bool IsCyanBand(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v); float d = h * 360f;
            return s >= 0.25f && v >= 0.3f && d >= CommerceCyanLo && d <= CommerceCyanHi;
        }

        /// A commerce colour under the Undercity look: cyan and teal become warm white (pale) or sodium amber (saturated), same value; pink moves 35 degrees or more off the Krew pink. Pure.
        public static Color CommerceSafe(Color c, float minSat = 0.25f)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (s >= minSat && v >= 0.3f && h * 360f >= CommerceCyanLo && h * 360f <= CommerceCyanHi)
            {
                var o = s < 0.6f ? Color.HSVToRGB(0.1f, 0.12f, v) : Color.HSVToRGB(0.11f, 0.85f, v); o.a = c.a; return o;
            }
            return CommercePink(c, minSat);
        }

        /// A State colour under the Undercity look: cyan and teal become white, pink and magenta State red (StateSafe), and a wider cyan band than StateSafe's. Pure.
        public static Color StateWhiteSafe(Color c) { if (!IsCyanBand(c)) return StateSafe(c); var o = Color.HSVToRGB(0.09f, 0.08f, MaxChan(c)); o.a = c.a; return o; }
        static float MaxChan(Color c) => Mathf.Max(c.r, Mathf.Max(c.g, c.b));

        /// Foundry 2's ink-to-colour table (tech-artist 2026-12-01; kr0 tunes the hex values here): dark gunmetal, grey, red, sodium orange, white; no teal
        /// or blue. Unlisted inks (Street, PadPaint pink, Holo) fall through to the district's. Pure.
        public static bool Foundry2Role(byte i, out Color c)
        {
            string hex = null;
            switch (i)
            {
                case RInk.Slate: hex = "3a3f45"; break;      // dark gunmetal
                case RInk.Stone: hex = "7b7e82"; break;      // mid grey
                case RInk.Podium: hex = "1e2024"; break;     // near-black trim
                case RInk.Rust: hex = "d2691e"; break;       // sodium orange
                case RInk.Ochre: hex = "f2a94a"; break;      // light sodium
                case RInk.AwnRed: hex = "b3231f"; break;     // red
                case RInk.Deck: hex = "34363a"; break;       // dark grey
                case RInk.Pave: hex = "5a5c5f"; break;       // worn concrete floor, below the buildings in value
                case RInk.Lane: hex = "4e5053"; break;       // lane paint, a step darker than Pave
                case RInk.Glass: case RInk.Indigo: hex = "2c3036"; break;   // no blue glass
                case RInk.AwnTeal: hex = "5a5d61"; break;
                case RInk.NeonCyan: case RInk.WinCyan: hex = "fff0d0"; break;   // warm white
                case RInk.Cream: hex = "d9d6cf"; break;      // white
            }
            c = hex == null ? default : Hex(hex); return hex != null;
        }

        /// Foundry 2 only: a cyan or teal sign or glow colour becomes sodium orange (same value); every other colour is returned unchanged. Pure.
        public static Color Foundry2Warm(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (s < 0.3f || h < 0.42f || h > 0.62f) return c;
            var o = Color.HSVToRGB(0.075f, 0.9f, Mathf.Max(v, 0.85f)); o.a = c.a; return o;
        }

        public static Color District(byte i, Color raw, Band band)
        {
            if (LookProfile.Foundry2 && Foundry2Role(i, out var f2)) return f2;
            if (UndercityLevel && UndercityRecolour && UndercityRole(i, BuildingKinds.Of(band, i), out var uc)) return uc;
            if (FoundryGround && i == RInk.Street) return FoundryStreet;
            if (LookProfile.Flat)
            {
                if (LookProfile.Kinds && FlatBlock(BuildingKinds.Of(band, i), i, out var fb)) return fb;
                return FlatBase(i, raw);
            }
            if (LookProfile.Kinds && Block(BuildingKinds.Of(band, i), i, out var block)) return block;
            return Base(i, raw);
        }

        // The flat look (Settings FLAT, kr0 2026-11-20: a Flat Kit / Jet Set Radio style toon look with true colours, visible in the world): the district
        // has no texture colour underneath, so FLAT swaps in its own palette. Clean, saturated colour blocks, warm neutrals for the ground instead of
        // the boards' blue-grey; the State colours stay canon (StatePalette: gunmetal, grey, bone white, sodium orange; red only on the annex stripe).
        public static bool FlatBlock(BuildingKind kind, byte wall, out Color c)
        {
            c = default;
            switch (kind)
            {
                case BuildingKind.Noodle:     c = wall == RInk.Ochre ? Hex("eab03a") : Hex("cf5a36"); return true;   // mustard, brick orange
                case BuildingKind.Clinic:     c = wall == RInk.Stone ? Hex("dfe6df") : Hex("f6e8c6"); return true;   // mint white, cream
                case BuildingKind.Transit:    c = Hex("13a3ad"); return true;                                        // teal
                case BuildingKind.StateAnnex: c = StatePalette.GunmetalLight; return true;                          // State gunmetal; the red is its stripe
                case BuildingKind.Megacorp:
                    c = wall == RInk.Glass ? Hex("62d6f4") : wall == RInk.Indigo ? Hex("2f4fd0") : wall == RInk.Cream ? Hex("f2f2f6") : Hex("8fb2ec");
                    return true;
                default: return false;
            }
        }

        public static Color FlatBase(byte i, Color raw)
        {
            switch (i)
            {
                case RInk.Street: return Hex("4a4656");   // warm charcoal asphalt
                case RInk.Pave: return Hex("c8b596");     // sand pavement
                case RInk.Cream: return Hex("f4e4bf");
                case RInk.Stone: return StatePalette.Grey;
                case RInk.Indigo: return Hex("3550c0");
                case RInk.Slate: return Hex("2c8fbc");
                case RInk.Rust: return Hex("c9573c");     // brick, off the State red axis
                case RInk.Ochre: return Hex("e4a836");
                case RInk.AwnRed: return Hex("ff3d8b");
                case RInk.AwnTeal: return Hex("12c6c0");
                case RInk.Glass: return Hex("78d8f2");
                case RInk.Pillar: return Hex("b4b8c2");
                case RInk.Deck: return Hex("504a56");   // within a value step of the asphalt: decals on a deck read as on the road
                case RInk.Rail: return StatePalette.Gunmetal;
                case RInk.Garden: return Hex("4cb05c");
                case RInk.Tree: return Hex("2a7c48");
                case RInk.Vault: return Hex("3c3f58");
                case RInk.Lane: return Hex("fff0bc");
                case RInk.Podium: return Hex("ddd4c0");
                case RInk.Tram: return StatePalette.Bone;
                default: return raw;
            }
        }

        /// The colour block of a kind for one of its wall bytes; false when the kind has none (None, or a byte it does not own).
        public static bool Block(BuildingKind kind, byte wall, out Color c)
        {
            c = default;
            switch (kind)
            {
                // round 2 (cold review: "barely differ from the old colours"): five blocks pushed apart in hue and value, each under the
                // neon's saturation, none government red: warm brick, cream plaster, teal slate, dark violet, pale glass
                case BuildingKind.Noodle:     c = wall == RInk.Ochre ? Hex("a8874e") : Hex("985a48"); return true;   // terracotta brick, mustard ochre
                case BuildingKind.Clinic:     c = wall == RInk.Stone ? Hex("c2c6bd") : Hex("e2d6bc"); return true;   // cream plaster (undercity), pale stone (civic)
                case BuildingKind.Transit:    c = Hex("3f6a76"); return true;                                        // teal slate, dark
                case BuildingKind.StateAnnex: c = Hex("5a5272"); return true;                                        // dark grey-violet; the red is its stripe
                case BuildingKind.Megacorp:
                    c = wall == RInk.Glass ? Hex("a4d4e6") : wall == RInk.Indigo ? Hex("3d4a78") : wall == RInk.Cream ? Hex("d4d6e0") : Hex("a9b5c9");
                    return true;
                default: return false;
            }
        }

        // The base colours (every band, Kinds off): today's district.
        public static Color Base(byte i, Color raw)
        {
            switch (i)
            {
                case RInk.Street: return Hex("4f6482");
                case RInk.Pave: return Hex("667f9c");
                case RInk.Cream: return Hex("d8cdb8");
                case RInk.Stone: return Hex("8191b0");
                case RInk.Indigo: return Hex("4a5f90");
                case RInk.Slate: return Hex("5f7da6");
                case RInk.Rust: return Hex("a06c70");
                case RInk.Ochre: return Hex("b09c80");
                case RInk.AwnRed: return Hex("d0407a");
                case RInk.AwnTeal: return Hex("2f9aa8");
                case RInk.Glass: return Hex("90c0e0");
                case RInk.Pillar: return Hex("7889a3");
                case RInk.Deck: return Hex("505f80");
                case RInk.Rail: return Hex("2a2b48");
                case RInk.Garden: return Hex("5f8c76");
                case RInk.Tree: return Hex("3d6258");
                case RInk.Vault: return Hex("35466a");
                case RInk.Lane: return Hex("e0dcf0");
                case RInk.Podium: return Hex("8c9ab6");
                case RInk.Tram: return Hex("bcc4e0");
                default: return raw;
            }
        }

        // Neon leads the eye but stays an accent; the grade's bloom threshold sits above windows.
        public static float Glow(byte i) => i == RInk.NeonPink || i == RInk.NeonCyan ? 1.7f : i == RInk.Holo || i == RInk.PadPaint ? 1.5f : 1.15f;

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    }
}
