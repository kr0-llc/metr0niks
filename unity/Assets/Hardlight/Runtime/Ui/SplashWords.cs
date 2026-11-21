using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    /// The drop splash's own words (ASSET-055 r8 text, GDD-D151 mission words): the job line per mission type, the drop button's label and
    /// the twist card's short name. Kept here, not in PlayerWords (claimed by the garage thread on 2026-11-21). Pure strings.
    public static class SplashWords
    {
        public const string Convoy = "Escort the truck to the end: it moves only while you stay close.";
        public const string Sabotage = "Plant the charges at the guarded sites across the district.";
        public const string DropIn = "DROP IN";

        /// The one-line job for the mission type (GDD: Convoy, Sabotage); an Uplink raid, or no op, keeps the tip's line (TipText.BriefingLine).
        public static string Job(StepKind k) => k == StepKind.Convoy ? Convoy : k == StepKind.Strike ? Sabotage : TipText.BriefingLine;

        /// "DROP IN · CONVOY": the garage's DROP IN plus the mission type (PlayerWords.MissionKindCaps); "DROP IN" alone outside an op.
        public static string DropButton(OpStamp s) => s.IsOp && Ops.Get(s.OpId) != null ? DropIn + " · " + PlayerWords.MissionKindCaps(s.Kind) : DropIn;

        /// The twist card's name, as the r8 stills print it (LevelPlan.Desc is the long sentence).
        public static string TwistName(Twist t) => t == Twist.DeeperInsertion ? "Deeper insertion" : t == Twist.Wave5Elsewhere ? "Wave 4 elsewhere" : "Elite on wave 4";
    }
}
