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

        /// The one-line job for the mission type (GDD: Convoy, Sabotage); an Uplink raid, or no op, names the boss it meets (TipText.BriefingFor):
        /// never the word "boss" on screen (kr0).
        public static string Job(StepKind k, BossKind boss = BossKind.Juggernaut) => k == StepKind.Convoy ? Convoy : k == StepKind.Strike ? Sabotage : TipText.BriefingFor(boss);

        /// The Uplink boss the next raid meets: the Warden only with GDD-D133's switch on in the rules the raid builds with (the dev console's
        /// `bosses warden`, which no op sets); otherwise the Juggernaut.
        public static BossKind UplinkBoss(RulesProfile rules) => rules != null && WaveTable.WardenSwitch(rules) ? BossKind.Warden : BossKind.Juggernaut;

        /// "DROP IN · CONVOY": the garage's DROP IN plus the mission type (PlayerWords.MissionKindCaps); "DROP IN" alone outside an op.
        public static string DropButton(OpStamp s) => s.IsOp && Ops.Get(s.OpId) != null ? DropIn + " · " + PlayerWords.MissionKindCaps(s.Kind) : DropIn;

        /// The twist card's name, as the r8 stills print it (LevelPlan.Desc is the long sentence).
        public static string TwistName(Twist t) => t == Twist.DeeperInsertion ? "Deeper insertion" : t == Twist.Wave5Elsewhere ? "Wave 4 elsewhere" : "Elite on wave 4";

        /// GDD-D185 (2): only an Uplink raid rolls a twist; a Convoy or a Sabotage shows no twist card (and no twist row in the Esc menu).
        public static bool TwistShown(StepKind k) => k == StepKind.Uplink;

        /// The contract card's header: "CONTRACT · +15 SCRAP" (the pay at the plan's alert, shared by every living mech).
        public static string ContractHead(RulesProfile rules, LevelPlan p) => p == null ? "CONTRACT" : $"CONTRACT · +{LevelPlan.Pay(rules ?? RulesProfile.Default, p.Level)} SCRAP";

        /// The card lines: what each modifier does, in the words the garage used to show (LevelPlan.Desc).
        public static string ContractLine(RulesProfile rules, LevelPlan p) => p == null ? "" : LevelPlan.Desc(rules ?? RulesProfile.Default, p.Contract);
        public static string ConditionLine(LevelPlan p) => p == null ? "" : LevelPlan.Desc(p.Condition);
        public static string TwistLine(LevelPlan p) => p == null ? "" : LevelPlan.Desc(p.Twist);
    }
}
