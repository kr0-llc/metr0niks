using Metr0niks.MetroLab.GenBase;

namespace Metr0niks.MetroLab
{
    // Metro Lab's palette: Raid Lab's Ink (1 to 26, unchanged, read-only) plus two government lights.
    // GovRed: the red lamps of power (ministry rings, precinct bays, camera eyes). Sodium: orange street and yard light.
    public static class MetroInk
    {
        public const byte GovRed = 27, Sodium = 28;

        public static readonly uint[] Rgb = Build();

        static uint[] Build()
        {
            var r = new uint[Ink.Rgb.Length + 2];
            System.Array.Copy(Ink.Rgb, r, Ink.Rgb.Length);
            r[GovRed] = 0xe0283c; r[Sodium] = 0xff9a2e;
            return r;
        }

        public static bool Glows(byte c) => c >= GovRed ? c <= Sodium : Ink.Glows(c);
    }
}
