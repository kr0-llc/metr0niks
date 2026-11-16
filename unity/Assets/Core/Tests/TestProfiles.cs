using System.Collections.Generic;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // The profiles every shared rule suite runs against: Hardlight (the default) and a small variant that changes numbers
    // and a flag. A rule that hides a constant passes on Hardlight and fails on the variant.
    public static class TestProfiles
    {
        public static readonly RulesProfile Variant = RulesProfile.Default.With(p =>
        {
            p.Features = Features.None;
            p.AtbFill = 4f; p.RingTarget = 0.8f; p.RingPerfect = 0.05f; p.RingGood = 0.15f;
            p.HeatDrain = 30f; p.HeatLockout = 2f; p.ComboMax = 3; p.ComboDecay = 10f; p.ComboStep = 0.2f; p.ComboAtbAt4 = 0.5f;
            p.NormalKillScrap = 1f; p.PerfectKillScrap = 1.5f; p.CollapseKillBonus = 0.3f;
            p.Waves = new[] { new[] { 2, 0, 0 }, new[] { 3, 1, 0 }, new[] { 4, 0, 1 }, new[] { 5, 2, 0 } };
            p.Roster = new[] { new[] { 0, 0, 0 }, new[] { 1, 2, 0 }, new[] { 0, 3, 0 }, new[] { 2, 3, 1 } }; p.Bosses = new[] { new[] { 3, 2 } }; p.TickCap = 4;
            p.DroneCap = 4; p.MaxLevel = 3; p.DeathResetLevel = 2; p.LvDroneCount = 0.5f; p.LvWalkerCount = 0.5f; p.LvScrap = 0.5f;
            p.PodTwoFrom = 3; p.PodExtra = 0.5f; p.PodWindowLo = 2f; p.PodWindowHi = 4f; p.PodRepairOdds = 0.5f;
            p.PriceScale = 1f; p.WearShare = 0.2f; p.UpgradeDmg = 0.2f; p.MechArmor = 80f; p.MaxBank = 500;
            p.RepairPerScrap = 5; p.SweepPay = 0.5f; p.MaxAlert = 4; p.SalvageAlertUp = 2;   // the campaign block (ops)
        });

        public static IEnumerable<TestFixtureData> All
        {
            get
            {
                yield return new TestFixtureData(RulesProfile.Default) { TestName = "Hardlight" };
                yield return new TestFixtureData(Variant) { TestName = "Variant" };
            }
        }
    }
}
