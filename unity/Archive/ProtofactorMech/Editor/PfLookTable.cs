using System;
using UnityEngine;

namespace ProtofactorMech.EditorTools
{
    // Six looks: Hardlight's ink v2 and five on the pack's four colour sets.
    public static class PfLookTable
    {
        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        public static PfSkin[] Skins(Func<string, Material> mat)
        {
            PfSkin S(string name, string suffix) => new PfSkin { Name = name, Hull = mat("M_QuadrapedMech" + suffix), Cannon = mat("M_Cannon" + suffix), Gun = mat("M_Minigun" + suffix), Rack = mat("M_MissileRack" + suffix) };
            return new[] { S("Army", ""), S("Desert", "_Desert"), S("Forest", "_Forest"), S("Winter", "_Winter") };
        }

        public static PfLook[] Looks() => new[]
        {
            // Hardlight's ink v2 values, as in FrameMech: cream key, cool ambient, slate haze.
            new PfLook { Name = "Ink", Ink = true, Skin = 0, Floor = Hex("c9c3b4"), Block = Hex("aeb2c0"),
                Sun = Hex("f4ecdc"), SunIntensity = 1.2f, SunAngle = new Vector3(48f, -35f, 0f), Ambient = new Color(0.34f, 0.37f, 0.5f), Sky = new Color(0.5f, 0.52f, 0.68f), FogDensity = 0.0012f },
            new PfLook { Name = "Army Range", Skin = 0, Floor = Hex("8a8778"), Block = Hex("6f6c60"),
                Sun = Hex("fff2dc"), SunIntensity = 1.6f, SunAngle = new Vector3(48f, -35f, 0f), Ambient = Hex("8b8f96"), Sky = Hex("aebcc7"), FogDensity = 0.0012f },
            new PfLook { Name = "Desert Noon", Skin = 1, Floor = Hex("c7a26e"), Block = Hex("a97f4e"),
                Sun = Hex("ffe2b0"), SunIntensity = 2.2f, SunAngle = new Vector3(72f, 20f, 0f), Ambient = Hex("a08a6e"), Sky = Hex("e0c79a"), FogDensity = 0.002f },
            new PfLook { Name = "Forest Dusk", Skin = 2, Floor = Hex("3f4a33"), Block = Hex("2f3829"),
                Sun = Hex("ff9e5a"), SunIntensity = 1.4f, SunAngle = new Vector3(12f, -80f, 0f), Ambient = Hex("4a5058"), Sky = Hex("56483f"), FogDensity = 0.004f },
            new PfLook { Name = "Winter Haze", Skin = 3, Floor = Hex("cdd6dd"), Block = Hex("9aa7b2"),
                Sun = Hex("dfeaf5"), SunIntensity = 1f, SunAngle = new Vector3(30f, 60f, 0f), Ambient = Hex("a7b4c2"), Sky = Hex("c6d2dc"), FogDensity = 0.008f },
            new PfLook { Name = "Black Site", Skin = 0, Floor = Hex("15161b"), Block = Hex("1f2028"),
                Sun = Hex("ff4f9a"), SunIntensity = 0.9f, SunAngle = new Vector3(25f, 130f, 0f), Ambient = Hex("1c2030"), Sky = Hex("07080c"), FogDensity = 0.005f },
        };
    }
}
