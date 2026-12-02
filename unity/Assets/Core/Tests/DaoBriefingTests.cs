using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // GDD-D231: Dao's briefings from his city map feed. DaoBriefing, the engine-free picker, against the real op table (op 1 Liberation, ?,
    // Uplink, GDD-D210). One rule per test.
    public class DaoBriefingTests
    {
        static DaoLines Lines()
        {
            var l = new DaoLines();
            l.Set("garage", "g1", "g2");
            l.Set("op", "op-a");
            l.Set("op.1", "u1", "u2");
            l.Set("op.2", "f1");
            l.Set("liberation", "lib1", "lib2", "lib3");
            l.Set("firstlight", "fl1", "fl2", "fl3");
            l.Set("uplink", "up-a", "up-b");
            l.Set("uplink.1", "jugg");
            l.Set("stop", "s1", "s2");
            l.Set("sabotage", "sab1");
            l.Set("convoy", "con1");
            l.Jokes = new[] { "j1", "j2", "j3" };
            return l;
        }

        static CityMapState Map(MapPhase phase, int district, int viewed = 0) =>
            new CityMapState { Phase = phase, District = district, Viewed = viewed, Progress = new Campaign(CampaignSave.NewCampaign(7)).Progress };

        [Test] public void TheGarage_GivesGarageLines()
        {
            CollectionAssert.AreEqual(new[] { "garage" }, DaoBriefing.KeysFor(Map(MapPhase.Orbit, CityMapState.Garage)));
            Assert.AreEqual("g1", new DaoBriefing().Click(0f, false, Map(MapPhase.Orbit, CityMapState.Garage), Lines()));
        }

        [Test] public void TheOrbit_BriefsTheSelectedOp_ThenTheGeneralOpLines()
        {
            CollectionAssert.AreEqual(new[] { "op.1", "op" }, DaoBriefing.KeysFor(Map(MapPhase.Orbit, Ops.FirstLight)));
            var b = new DaoBriefing(); var m = Map(MapPhase.Orbit, Ops.FirstLight);
            Assert.AreEqual("u1", b.Click(0f, false, m, Lines()));
            Assert.AreEqual("u2", b.Click(1f, false, m, Lines()));
            Assert.AreEqual("op-a", b.Click(2f, false, m, Lines()));
        }

        [Test] public void InTheDistrict_TheViewedStepPicksTheLines_Op1()
        {
            Assert.AreEqual("firstlight", DaoBriefing.KeysFor(Map(MapPhase.District, 1, 0))[0], "kr0 2026-12-02: op 1 step 1 is First Light");
            Assert.AreEqual("stop", DaoBriefing.KeysFor(Map(MapPhase.District, 1, 1))[0], "the ? stop");
            CollectionAssert.AreEqual(new[] { "uplink", "uplink.1" }, DaoBriefing.KeysFor(Map(MapPhase.District, 1, 2)), "any Uplink's, then the Undercity's");
        }

        [Test] public void InTheDistrict_Op2sStepsReadConvoyAndSabotage()
        {
            Assert.AreEqual("convoy", DaoBriefing.KeysFor(Map(MapPhase.District, 2, 0))[0]);
            Assert.AreEqual("sabotage", DaoBriefing.KeysFor(Map(MapPhase.District, 2, 2))[0], "GDD-D151: the Strike step is a Sabotage");
        }

        [Test] public void Deploying_StillBriefsTheViewedStep()
        {
            Assert.AreEqual("firstlight", DaoBriefing.KeysFor(Map(MapPhase.Deploying, 1, 0))[0]);
        }

        [Test] public void UsefulLines_CycleInOrder_AndWrap()
        {
            var b = new DaoBriefing(); var m = Map(MapPhase.District, 1, 0); var l = Lines();
            Assert.AreEqual("fl1", b.Click(0f, false, m, l));
            Assert.AreEqual("fl2", b.Click(30f, false, m, l));
            Assert.AreEqual("fl3", b.Click(60f, false, m, l));
            Assert.AreEqual("fl1", b.Click(90f, false, m, l), "wraps");
        }

        [Test] public void EachSelection_KeepsItsOwnPlaceInItsCycle()
        {
            var b = new DaoBriefing(); var l = Lines();
            Assert.AreEqual("fl1", b.Click(0f, false, Map(MapPhase.District, 1, 0), l));
            Assert.AreEqual("s1", b.Click(30f, false, Map(MapPhase.District, 1, 1), l));
            Assert.AreEqual("fl2", b.Click(60f, false, Map(MapPhase.District, 1, 0), l), "back on the Liberation: its next line");
        }

        [Test] public void TheUplinkCard_GivesTheJobLineFirst_ThenTheDistrictsFacts_ThenTheRest()
        {
            var b = new DaoBriefing(); var m = Map(MapPhase.District, 1, 2); var l = Lines();
            Assert.AreEqual("up-a", b.Click(0f, false, m, l), "the Uplink's job first (review S2)");
            Assert.AreEqual("jugg", b.Click(30f, false, m, l));
            Assert.AreEqual("up-b", b.Click(60f, false, m, l));
        }

        [Test] public void TheOrbit_KeepsKeyOrder_TheDistrictFirst()
        {
            CollectionAssert.AreEqual(new[] { "u1", "u2", "op-a" }, DaoBriefing.Useful(Lines(), new[] { "op.1", "op" }));
        }

        [Test] public void ClicksOneToThree_WithinTheWindow_AreUseful()
        {
            var b = new DaoBriefing(); var m = Map(MapPhase.District, 1, 0); var l = Lines();
            for (int i = 0; i < 3; i++) { b.Click(i * 5f, false, m, l); Assert.IsFalse(b.LastWasJoke, "click " + (i + 1)); }
        }

        [Test] public void TheFourthClick_WithinTheWindow_IsAJoke()
        {
            var b = new DaoBriefing(); var m = Map(MapPhase.District, 1, 0); var l = Lines();
            for (int i = 0; i < 3; i++) b.Click(i * 5f, false, m, l);
            Assert.AreEqual("j1", b.Click(19f, false, m, l)); Assert.IsTrue(b.LastWasJoke);
            Assert.AreEqual("j2", b.Click(19.5f, false, m, l), "and on from there, another joke");
        }

        [Test] public void Jokes_NeverRepeat_UntilAllAreUsed()
        {
            var b = new DaoBriefing(); var m = Map(MapPhase.District, 1, 0); var l = Lines();
            for (int i = 0; i < 3; i++) b.Click(i, false, m, l);
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 3; i++) Assert.IsTrue(seen.Add(b.Click(3f + i, false, m, l)), "joke " + (i + 1) + " is new");
            Assert.AreEqual("j1", b.Click(6.5f, false, m, l), "all used: the cycle starts over");
        }

        [Test] public void TheJokeCycle_StartsAtTheSeed()
        {
            var b = new DaoBriefing(2); var m = Map(MapPhase.District, 1, 0); var l = Lines();
            for (int i = 0; i < 3; i++) b.Click(i, false, m, l);
            Assert.AreEqual("j3", b.Click(3f, false, m, l));
        }

        [Test] public void TwentySecondsQuiet_StartsTheCountOver()
        {
            var b = new DaoBriefing(); var m = Map(MapPhase.District, 1, 0); var l = Lines();
            for (int i = 0; i < 3; i++) b.Click(i, false, m, l);
            b.Click(2f + DaoBriefing.Window + 0.5f, false, m, l);
            Assert.IsFalse(b.LastWasJoke, "after 20 s quiet the 4th click is the first of a new count");
            Assert.AreEqual(1, b.Streak(2f + DaoBriefing.Window + 0.5f));
        }

        [Test] public void ClicksUnder20sApart_KeepCounting_EvenPast20sInAll()   // GDD-D231 (3): only 20 s with no click resets
        {
            var b = new DaoBriefing(); var m = Map(MapPhase.District, 1, 0); var l = Lines();
            foreach (var t in new[] { 0f, 8f, 16f }) { b.Click(t, false, m, l); Assert.IsFalse(b.LastWasJoke, "at " + t); }
            b.Click(24f, false, m, l);
            Assert.IsTrue(b.LastWasJoke, "0, 8, 16, 24 s: the 4th is a joke");
        }

        [Test] public void AClick_WhileATransmissionIsUp_SaysNothing_AndIsNotCounted()
        {
            var b = new DaoBriefing(); var m = Map(MapPhase.District, 1, 0); var l = Lines();
            for (int i = 0; i < 3; i++) b.Click(i, false, m, l);
            Assert.IsNull(b.Click(3f, true, m, l));
            Assert.AreEqual(3, b.Streak(3f));
            Assert.AreEqual("fl1", b.Click(30f, false, m, l), "the busy click moved no cycle either");
        }

        [Test] public void AStepKindWithNoLines_FallsBackToItsOp()
        {
            var b = new DaoBriefing(); var l = new DaoLines(); l.Set("op.1", "u1");
            Assert.AreEqual("u1", b.Click(0f, false, Map(MapPhase.District, 1, 0), l), "no Liberation lines: the op's");
        }

        [Test] public void NoLinesAtAll_SaysNothing()
        {
            Assert.IsNull(new DaoBriefing().Click(0f, false, Map(MapPhase.Orbit, 1), new DaoLines()));
            Assert.IsNull(new DaoBriefing().Click(0f, false, Map(MapPhase.Orbit, 1), null));
        }
    }
}
