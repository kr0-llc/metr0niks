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
        public const string BriefingZone = "Clear the waves, get to the Uplink, drop the boss, hold the zone.";   // "the boss": the Juggernaut, or the Warden behind its switch (terminology audit)   // the one-line job, shown on the drop splash (UI build S1 round 2)

        public static string BriefingLine => ExtractionZone ? BriefingZone : BriefingOld;
    }
}
