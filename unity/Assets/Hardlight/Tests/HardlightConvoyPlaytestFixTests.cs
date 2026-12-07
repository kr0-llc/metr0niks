using Hardlight.Runtime;
using Hardlight.Runtime.Mission;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Convoy playtest quick fixes (feedback/synthetic/qa/2026-11-22-convoy-playtest-*): report wording, the down banner, the toast clear of the clock,
    // the dev `convoy` in a lobby. One rule per test; no scene.
    public class HardlightConvoyPlaytestFixTests
    {
        static Raid Convoy(int players = 1) => new Raid(RaidSpec.Convoy(2), 4, players, true, 4);

        [Test] public void AnImpoundedConvoy_SaysTruckImpounded_AndALostTruckKeepsTruckLost()
        {
            var r = Convoy(); r.RaceOn = true; r.State = RaidState.Lost;
            var s = ReportScreen.Snapshot(r, 0);
            Assert.IsTrue(s.Impounded); Assert.IsFalse(s.TruckLost);
            Assert.AreEqual(PlayerWords.TruckImpounded, ReportScreen.DestroyedWordFor(s.TruckLost, s.Impounded));
            Assert.AreEqual(PlayerWords.TruckImpounded, ReportScreen.ReceiptTitle(false, true, s.TruckLost, s.Impounded));
            r.Truck.Alive = false; s = ReportScreen.Snapshot(r, 0);
            Assert.IsFalse(s.Impounded); Assert.IsTrue(s.TruckLost);
            Assert.AreEqual(PlayerWords.TruckLost, ReportScreen.DestroyedWordFor(s.TruckLost, s.Impounded));
        }

        [Test] public void AWipeWithTheTruckAlive_IsNotAnImpound()
        {
            var r = Convoy(); r.RaceOn = true; r.State = RaidState.Lost; r.Mechs[0].Dead = true;
            Assert.IsFalse(ReportScreen.Snapshot(r, 0).Impounded);
            Assert.AreEqual(PlayerWords.MechDestroyed, ReportScreen.DestroyedWordFor(false, false));
        }

        [Test] public void ADelivery_IsTitledDelivered()   // the bail title is retired with the bail (GDD-D182)
        {
            var r = Convoy(); r.State = RaidState.Extracted; r.Delivered = true;
            var s = ReportScreen.Snapshot(r, 0);
            Assert.IsTrue(s.Delivered);
            Assert.AreEqual(PlayerWords.Delivered, ReportScreen.ReceiptTitle(false, false, false, false, s.Delivered));
            Assert.AreEqual(PlayerWords.Extracted, ReportScreen.ReceiptTitle(false, false), "a plain extract keeps its word");
        }

        [Test] public void ThePartnerLine_AfterAnImpound_DoesNotSayStillInTheMission()
        {
            var r = Convoy(2); r.RaceOn = true; r.State = RaidState.Lost;
            var line = ReportScreen.PartnerLine(ReportScreen.Snapshot(r, 0).Partners[0], "Dz33");
            StringAssert.Contains("kill switch fired", line); StringAssert.DoesNotContain("still in the mission", line);
            r.Truck.Alive = false;
            line = ReportScreen.PartnerLine(ReportScreen.Snapshot(r, 0).Partners[0], "Dz33");
            StringAssert.Contains("mission lost", line);
        }

        [Test] public void TheDownBanner_InAConvoy_SaysDelivers()
        {
            Assert.AreEqual("DOWN · WATCHING kr0 · IF YOUR TEAM DELIVERS, YOU GO WITH IT", ReviveText.Banner("kr0", ReviveWhen.Never, 40, 31, true));
            StringAssert.Contains("EXTRACTS", ReviveText.Banner("kr0", ReviveWhen.Never, 40, 31));
        }

        [Test] public void TheToast_WithAConvoyClockUp_SitsBelowTheClockAndItsLines()
        {
            // the canvas is 1080 tall at every aspect (a 1920 or 2520 wide one), so the vertical bands decide the overlap: toast band vs clock to bail card
            float clockTop = MissionHudText.RaceTop - 26f, bailBottom = MissionHudText.RaceTop + 70f + 26f;
            foreach (float w in new[] { 1920f, 2520f })
            {
                float y = HlHud.ToastY(true);
                Assert.GreaterOrEqual(y - HlHud.ToastH * 0.5f, bailBottom, $"toast below the clock block at {w}");
                Assert.Less(y + HlHud.ToastH * 0.5f, 1080f);
            }
            Assert.Less(clockTop, HlHud.ToastY(true));
            Assert.AreEqual(60f, HlHud.ToastY(false), "GDD-D272: no clock, no boss bar: the calls lane at top 60");
            Assert.AreEqual(212f, HlHud.ToastY(false, true), "under the docked boss bar: 212");
            Assert.GreaterOrEqual(MissionHudText.BarkTop, HlHud.ToastY(true) + HlHud.ToastH * 0.5f, "the TRUCK UNDER FIRE bark under the toast");
        }

        [Test] public void ADevSpecSetInTheLobby_WinsOverTheRoomOp_UntilTheRaidTakesIt()
        {
            Assert.IsTrue(HlGame.DevSpecWins(RaidSpec.Convoy(2), true));
            Assert.IsFalse(HlGame.DevSpecWins(null, true), "the raid took the spec: back to the room op");
            Assert.IsFalse(HlGame.DevSpecWins(RaidSpec.Convoy(2), false), "an op spec is the room's to replace");
        }

        [Test] public void ADevRace_SetsTheClock_ForADevRaid()
        {
            var r = Convoy(); r.DevRace(30f);
            Assert.IsTrue(r.RaceOn); Assert.AreEqual(30f, r.RaceT, 0.01f);
        }
    }
}
