namespace Hardlight.Runtime
{
    // (The file keeps its old name, FirstRaidTip.cs, because QA reports cite it; the first-raid cards are gone, GDD-D106.)
    // Every tip string that depends on workstream D (the extraction zone, GDD-D101) lives here, so switching is one line.
    public static class TipText
    {
        /// Workstream D (the extraction zone, GDD-D101) has landed: every D-dependent text below follows this.
        public const bool ExtractionZone = true;

        public const string ExtractCardOld = "ENTER extracts";
        public const string ExtractCardZone = "GET TO THE UPLINK NODE";   // GDD-D103: the terminal, not a zone, waits after wave 4
        public const string ZoneHoldCard = "HOLD E AT THE TERMINAL";
        public const string ZoneChargeTip = "Stay in the ring to charge it";
        public const string BriefingOld = "Clear five waves, then extract.";
        public const string BriefingZone = "Clear four waves, activate the uplink at the far point, hold the zone to extract.";

        public static string ExtractCard => ExtractionZone ? ExtractCardZone : ExtractCardOld;
        /// The extract card at the point: what E does there.
        public static string ExtractCardAt(bool atPoint) => ExtractionZone && atPoint ? ZoneHoldCard : ExtractCard;
        public static string BriefingLine => ExtractionZone ? BriefingZone : BriefingOld;
    }
}
