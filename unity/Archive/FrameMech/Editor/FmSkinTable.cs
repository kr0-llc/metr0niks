using UnityEngine;

namespace FrameMech.EditorTools
{
    // Skins from the lore bible (lore/bible.md, the factions and frames). All proposed until kr0 accepts them.
    // K cycles them; the targets always wear State Security, so the pilot's skin stands out.
    public static class FmSkinTable
    {
        public const int StateSecurity = 3;

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        // The other skins give one plate colour: the ramp is a darker and a lighter step of it.
        static Texture2D Plate(string name, string hex, string accent)
        {
            var c = Hex(hex);
            return FmSkinAssets.Plate(name, c * 0.55f, Color.Lerp(c, Color.white, 0.12f), Hex(accent));
        }

        public static FmSkin[] Build()
        {
            return new[]
            {
                // Plate ramp = TripoKit.CrewPalettes "breaker" body (dusty pink, 9c5c78 to eea6bc). The frame under the plates takes its slate
                // accent (4a5468 to 8a93a3); lights are the canon art's magenta eye, marks its cyan graffiti.
                new FmSkin { Name = "Breaker", Plate = FmSkinAssets.Plate("Breaker", Hex("9c5c78"), Hex("eea6bc"), Hex("7fe3dc")),
                    Glow = new Color(2.6f, 0.45f, 2f), Body = new Color(1.7f, 1.8f, 2.05f), Weapon = new Color(1.5f, 1.5f, 1.6f),
                    Note = "frame.breaker, faction.crew: the Krew's heavy brawler, reused from Hardlight (art/characters/breaker/canon/turnaround-v1.jpg). Dusty pink plates over slate, magenta lights, cyan graffiti marks." },
                new FmSkin { Name = "Krew Pink", Plate = Plate("KrewPink", "e0407f", "20d8e0"),
                    Glow = new Color(0f, 2f, 2.2f), Body = new Color(0.85f, 0.85f, 0.9f), Weapon = new Color(0.75f, 0.75f, 0.8f),
                    Note = "faction.crew: the Krew's brand pink and cyan. Pink plates, cyan lights, cyan marks where the pack has orange." },
                new FmSkin { Name = "Krew Stolen", Plate = Plate("KrewStolen", "2b303b", "ff4f9a"),
                    Glow = new Color(2.4f, 0.45f, 1.2f), Body = new Color(0.9f, 0.9f, 0.95f), Weapon = new Color(0.8f, 0.8f, 0.85f),
                    Note = "faction.crew, place.chop-shop: a stolen mech stripped and rewired for a night raid. Dark slate, pink graffiti marks, pink lights." },
                new FmSkin { Name = "State Security", Plate = Plate("StateSecurity", "b01e28", "16161a"),
                    Glow = new Color(3f, 0.12f, 0.1f), Body = new Color(0.72f, 0.68f, 0.7f), Weapon = new Color(0.55f, 0.55f, 0.58f),
                    Note = "faction.government, enemy.enforcer: the State's units turn red, with red lights on dark gunmetal (LORE-D1)." },
                new FmSkin { Name = "State Clinical", Plate = Plate("StateClinical", "e4e9ee", "2f6fd6"),
                    Glow = new Color(3f, 1.35f, 0.25f), Body = new Color(1f, 1f, 1.05f), Weapon = new Color(0.9f, 0.9f, 0.95f), Smooth = 0.55f,
                    Note = "faction.government: clinical white, blue and sodium orange, the colours of the State's districts, not its units." },
                new FmSkin { Name = "Megacorp Gloss", Plate = Plate("MegacorpGloss", "1cc4d6", "ff2fb0"),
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
