using System;
using UnityEngine;

namespace FrameMech.EditorTools
{
    // Six looks: Hardlight's ink v2, the pack's four camo sets and a night range.
    public static class FmLookTable
    {
        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        public static FmLook[] Build(Func<string, Material> armor) => new[]
        {
            // Hardlight's ink v2 values (HlRunner.InkGrade): cream key, cool ambient, slate haze.
            new FmLook { Name = "Ink", Ink = true, Armor = armor("Khaki_Color"), Floor = Hex("c9c3b4"), Block = Hex("aeb2c0"),
                Sun = Hex("f4ecdc"), SunIntensity = 1.2f, SunAngle = new Vector3(48f, -35f, 0f), Ambient = new Color(0.34f, 0.37f, 0.5f), Sky = new Color(0.5f, 0.52f, 0.68f), FogDensity = 0.0012f },
            new FmLook { Name = "Khaki Range", Armor = armor("Khaki_Color"), Floor = Hex("8a8778"), Block = Hex("6f6c60"),
                Sun = Hex("fff2dc"), SunIntensity = 1.6f, SunAngle = new Vector3(48f, -35f, 0f), Ambient = Hex("8b8f96"), Sky = Hex("aebcc7"), FogDensity = 0.0012f },
            new FmLook { Name = "Desert Noon", Armor = armor("Desert_Camo"), Floor = Hex("c7a26e"), Block = Hex("a97f4e"),
                Sun = Hex("ffe2b0"), SunIntensity = 2.2f, SunAngle = new Vector3(72f, 20f, 0f), Ambient = Hex("a08a6e"), Sky = Hex("e0c79a"), FogDensity = 0.002f },
            new FmLook { Name = "Winter Haze", Armor = armor("Winter_Camo"), Floor = Hex("cdd6dd"), Block = Hex("9aa7b2"),
                Sun = Hex("dfeaf5"), SunIntensity = 1f, SunAngle = new Vector3(30f, 60f, 0f), Ambient = Hex("a7b4c2"), Sky = Hex("c6d2dc"), FogDensity = 0.008f },
            new FmLook { Name = "Woodland Dusk", Armor = armor("Woodland_Camo"), Floor = Hex("3f4a33"), Block = Hex("2f3829"),
                Sun = Hex("ff9e5a"), SunIntensity = 1.4f, SunAngle = new Vector3(12f, -80f, 0f), Ambient = Hex("4a5058"), Sky = Hex("56483f"), FogDensity = 0.004f, Glow = 2f },
            new FmLook { Name = "Black Site", Armor = armor("Khaki_Color"), Floor = Hex("15161b"), Block = Hex("1f2028"),
                Sun = Hex("ff4f9a"), SunIntensity = 0.7f, SunAngle = new Vector3(25f, 130f, 0f), Ambient = Hex("1c2030"), Sky = Hex("07080c"), FogDensity = 0.005f, Glow = 6f },
        };
    }
}
