using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    /// The drop splash's own words (ASSET-055 r8 text, GDD-D151 mission words): the job line per mission type, the drop button's label and
    /// the twist card's short name. Kept here, not in PlayerWords (claimed by the garage thread on 2026-11-21). Pure strings.
    public static class SplashWords
    {
        public static string Convoy => Loc.T("sp.convoy");
        public static string Sabotage => Loc.T("sp.sabotage");
        public static string Liberation => Loc.T("sp.liberation");   // GDD-D208: hold the zone through five waves (no boss to name)
        public static string FirstLight => Loc.T("sp.firstlight");   // kr0 2026-12-02: the onboarding mission: the cameras and patrol drones first, then the zone through three waves
        public static string DropIn => Loc.T("sp.dropin");
        public const string Loading = "LOADING";   // kr0 2026-12-01 (7c982cdf): the held splash label while the raid builds

        /// The one-line job for the mission type (GDD: Convoy, Sabotage); an Uplink raid, or no op, names the boss it meets (TipText.BriefingFor):
        /// never the word "boss" on screen (kr0). A Liberation (GDD-D208) has no boss: its line is the zone.
        public static string Job(StepKind k, BossKind boss = BossKind.Juggernaut) => k == StepKind.Convoy ? Convoy : k == StepKind.Strike ? Sabotage : k == StepKind.FirstLight ? FirstLight : k == StepKind.Liberation ? Liberation : TipText.BriefingFor(boss);

        /// The Uplink boss the next raid meets: the Warden when the raid's spec asks for it (GDD-D187: the Foundry Uplink, OpFlow.SpecFor) or
        /// with GDD-D133's switch on in the rules the raid builds with (the dev console's `bosses warden`); otherwise the Juggernaut.
        public static BossKind UplinkBoss(RulesProfile rules, Hardlight.Sim.RaidSpec spec = null) => (spec != null && spec.Boss == BossKind.Warden) || (rules != null && WaveTable.WardenSwitch(rules)) ? BossKind.Warden : BossKind.Juggernaut;

        /// "DROP IN · CONVOY": the garage's DROP IN plus the mission type (PlayerWords.MissionKindCaps); "DROP IN" alone outside an op.
        public static string DropButton(OpStamp s) => s.IsOp && Ops.Get(s.OpId) != null ? DropIn + " · " + PlayerWords.MissionKindCaps(s.Kind) : DropIn;

        /// The twist card's name, as the r8 stills print it (LevelPlan.Desc is the long sentence).
        public static string TwistName(Twist t) => t == Twist.None ? "" : Loc.T(t == Twist.DeeperInsertion ? "sp.twist.deeper" : t == Twist.Wave5Elsewhere ? "sp.twist.wave" : "sp.twist.elite");

        /// GDD-D185 (2): only an Uplink raid rolls a twist; a Convoy or a Sabotage shows no twist card (and no twist row in the Esc menu).
        public static bool TwistShown(StepKind k) => k == StepKind.Uplink;
        /// ... and only when the plan drew one (no plan, or Twist.None: no card, no row; slice A review items 1 and 6).
        public static bool TwistShown(StepKind k, LevelPlan p) => TwistShown(k) && p != null && p.Twist != Twist.None;

        /// GDD-D215: the condition card and row show only when the plan drew one (no plan, or Condition.None: no card, no row).
        public static bool ConditionShown(LevelPlan p) => p != null && p.Condition != Condition.None;

        /// The MISSION card (kr0 2026-12-01, where the contract card was): the mission type, or First Light's own name, and a line of what it
        /// asks beyond the job line: how it runs and how it ends.
        public static string MissionName(OpStamp s) => OpFlow.Name(s.IsOp ? s.Kind : StepKind.Uplink);   // kr0 2026-12-02: op 1 step 0 is First Light, the onboarding mission (a plain Liberation reads Liberation)
        public static string MissionInfo(StepKind k, BossKind boss = BossKind.Juggernaut) => k == StepKind.Convoy ? Loc.T("sp.info.convoy") : k == StepKind.Strike ? Loc.T("sp.info.sabotage")
            : k == StepKind.FirstLight ? Loc.T("sp.info.firstlight") : k == StepKind.Liberation ? Loc.T("sp.info.liberation") : Loc.T("sp.info.uplink", boss == BossKind.Warden ? "Warden" : "Juggernaut");   // never the word "boss" on screen (kr0)

        /// The card lines: what each modifier does, in the words the garage used to show (LevelPlan.Desc).
        public static string ConditionLine(LevelPlan p, StepKind k = StepKind.Uplink) => p == null ? "" : LevelPlan.Desc(p.Condition, MissionMods.HasWaves(k));   // GDD-D185 (2): Scrap storm on a Convoy or a Sabotage is only its scrap
        public static string TwistLine(LevelPlan p) => p == null ? "" : LevelPlan.Desc(p.Twist);
    }
}
