using UnityEngine;

namespace FrameMech.EditorTools
{
    // Skins from the lore bible (lore/bible.md, the factions and frames). All proposed until kr0 accepts them.
    // K cycles them; the targets always wear State Security, so the pilot's skin stands out against them.
    public static class FmSkinTable
    {
        public const int StateSecurity = 2;

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        public static FmSkin[] Build()
        {
            return new[]
            {
                new FmSkin { Name = "Krew Pink", Plate = FmSkinAssets.Plate("KrewPink", Hex("e0407f"), Hex("20d8e0")),
                    Glow = new Color(0f, 2f, 2.2f), Body = new Color(0.85f, 0.85f, 0.9f), Weapon = new Color(0.75f, 0.75f, 0.8f),
                    Note = "faction.crew: the Krew's brand pink and cyan. Pink plates, cyan lights, cyan marks where the pack has orange." },
                new FmSkin { Name = "Krew Stolen", Plate = FmSkinAssets.Plate("KrewStolen", Hex("2b303b"), Hex("ff4f9a")),
                    Glow = new Color(2.4f, 0.45f, 1.2f), Body = new Color(0.9f, 0.9f, 0.95f), Weapon = new Color(0.8f, 0.8f, 0.85f),
                    Note = "faction.crew, place.chop-shop: a stolen mech stripped and rewired for a night raid. Dark slate, pink graffiti marks, pink lights." },
                new FmSkin { Name = "State Security", Plate = FmSkinAssets.Plate("StateSecurity", Hex("b01e28"), Hex("16161a")),
                    Glow = new Color(3f, 0.12f, 0.1f), Body = new Color(0.72f, 0.68f, 0.7f), Weapon = new Color(0.55f, 0.55f, 0.58f),
                    Note = "faction.government, enemy.enforcer: the State's units turn red, with red lights on dark gunmetal (LORE-D1)." },
                new FmSkin { Name = "State Clinical", Plate = FmSkinAssets.Plate("StateClinical", Hex("e4e9ee"), Hex("2f6fd6")),
                    Glow = new Color(3f, 1.35f, 0.25f), Body = new Color(1f, 1f, 1.05f), Weapon = new Color(0.9f, 0.9f, 0.95f), Smooth = 0.55f,
                    Note = "faction.government: clinical white, blue and sodium orange, the colours of the State's districts, not its units." },
                new FmSkin { Name = "Megacorp Gloss", Plate = FmSkinAssets.Plate("MegacorpGloss", Hex("1cc4d6"), Hex("ff2fb0")),
                    Glow = new Color(3f, 0.25f, 2.2f), Body = new Color(0.95f, 1f, 1.05f), Weapon = Color.white, Smooth = 0.9f,
                    Note = "faction.megacorps: glossy cyan and magenta, like their ads. A demo robot that was never meant to see a raid." },
                new FmSkin { Name = "Pack stock", Plate = null, Glow = Color.black,
                    Note = "The pack's own camo, set by the look (1-6)." },
            };
        }

        public static Texture2D[] GlowMaps() => new[]
        {
            FmSkinAssets.Glow("Plates", "Plates_M_Emissive.png"),
            FmSkinAssets.Glow("Cabine", "Frame_Cabine_Emissive.png"),
            FmSkinAssets.Glow("Frame", "Frame_Basic_Emissive.png"),
        };
    }
}
