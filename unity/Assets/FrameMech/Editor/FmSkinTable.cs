using UnityEngine;

namespace FrameMech.EditorTools
{
    // One skin: Hardlight's Breaker, so the FRAME mech reads as the Krew's heavy brawler. The targets wear the pack's own camo.
    public static class FmSkinTable
    {
        public const int Stock = 1;

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        public static FmSkin[] Build()
        {
            return new[]
            {
                // Plate ramp = TripoKit.CrewPalettes "breaker" body (dusty pink, 9c5c78 to eea6bc). The frame under the plates takes its slate
                // accent (4a5468 to 8a93a3); lights are the canon art's magenta eye, marks its cyan graffiti.
                new FmSkin { Name = "Breaker", Plate = FmSkinAssets.Plate("Breaker", Hex("9c5c78"), Hex("eea6bc"), Hex("7fe3dc")),
                    Glow = new Color(2.6f, 0.45f, 2f), Body = new Color(1.7f, 1.8f, 2.05f), Weapon = new Color(1.5f, 1.5f, 1.6f),
                    Note = "frame.breaker, faction.crew: the Krew's heavy brawler, canon art art/characters/breaker/canon/turnaround-v1.jpg. Dusty pink plates over slate, magenta lights, cyan graffiti marks." },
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
