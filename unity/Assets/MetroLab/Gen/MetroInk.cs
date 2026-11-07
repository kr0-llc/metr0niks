using Metr0niks.MetroLab.GenBase;

namespace Metr0niks.MetroLab
{
    // Metro Lab's palette: Raid Lab's Ink (1 to 26, unchanged, read-only) plus two government lights and the corporate accent.
    // GovRed: the red lamps of power (ministry rings, precinct bays, camera eyes). Sodium: orange street and yard light.
    // CorpAccent: magenta, corporate ads and accent light (HQ podium ad, vending machines, HQ bollards), never brand pink #ff4f9a.
    // kr0 has not answered whether magenta stays, so every use goes through this one entry: change the colour on the line below, or the index, and nothing else.
    public static class MetroInk
    {
        public const byte GovRed = 27, Sodium = 28, CorpAccent = 29;

        public static readonly uint[] Rgb = Build();

        static uint[] Build()
        {
            var r = new uint[Ink.Rgb.Length + 3];
            System.Array.Copy(Ink.Rgb, r, Ink.Rgb.Length);
            r[GovRed] = 0xe0283c; r[Sodium] = 0xff9a2e;
            r[CorpAccent] = 0xe23dd0;   // Magenta (city-planning.md section 4, still proposed)
            return r;
        }

        public static bool Glows(byte c) => c >= GovRed ? c <= CorpAccent : Ink.Glows(c);
    }
}
