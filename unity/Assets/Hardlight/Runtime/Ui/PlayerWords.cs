namespace Hardlight.Runtime.Ui
{
    // The words the player reads for the raid's names, in one place (UI build S2; S3 widens it to every screen). kr0 2026-11-16 (LORE-D7):
    // "Uplink" is the objective's one official name ("UPLINK" in caps), never "uplink node"; "Upl1nk" is occasional leet styling, always with
    // the 1 in crew pink like the brand's 0. The wave-5 boss is the Juggernaut (the Warden is a different, unbuilt boss). Pure strings.
    public static class PlayerWords
    {
        public const string Uplink = "Uplink", UplinkCaps = "UPLINK";
        /// The leet styling, coloured: the 1 always carries the crew pink.
        public const string UplinkLeet = "Upl<color=#ff4f9a>1</color>nk";
        public const string Juggernaut = "JUGGERNAUT";
    }
}
