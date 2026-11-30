namespace Hardlight.Runtime
{
    // (The file keeps its old name, FirstRaidTip.cs, because QA reports cite it; the first-raid cards are gone, GDD-D106.)
    // Every tip string that depends on workstream D (the extraction zone, GDD-D101) lives here, so switching is one line.
    public static class TipText
    {
        /// Workstream D (the extraction zone, GDD-D101) has landed: every D-dependent text below follows this.
        public const bool ExtractionZone = true;

        public const string ZoneChargeTip = "Stay in the ring to charge it";
        public const string BriefingOld = "Clear five waves, then extract.";
        // The one-line job on the drop splash (UI build S1 round 2; no waves in the Uplink, GDD-D228). kr0: "boss" is never on screen, so it names the boss the raid meets: the
        // Juggernaut, or the Warden when GDD-D133's switch (`bosses warden`, off by default) puts it at the Uplink.
        public const string BriefingZone = "Splice the relays, hack the Uplink, drop the Juggernaut, hold the zone.";
        public const string BriefingWarden = "Splice the relays, hack the Uplink, drop the Warden, hold the zone.";

        public static string BriefingLine => ExtractionZone ? BriefingZone : BriefingOld;
        public static string BriefingFor(Metr0niks.Core.BossKind boss) => !ExtractionZone ? BriefingOld : boss == Metr0niks.Core.BossKind.Warden ? BriefingWarden : BriefingZone;
    }
}
