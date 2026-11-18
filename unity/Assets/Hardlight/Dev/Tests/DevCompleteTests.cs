using System.Collections.Generic;
using Hardlight.Dev;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests.Dev
{
    // Tab completion and the suggestion list (DevConsole.Complete.cs, kr0 2026-11-18). One rule per test, EditMode, a bare Raid.
    public class DevCompleteTests
    {
        static DevConsole Console(bool net = false, bool guest = false)
        {
            var ctx = DevContext.Of(new Raid(77, 1, true, HlTune.Seed, HlTune.MechSpeed, null, 1));
            ctx.NetLocked = net; ctx.NetGuest = guest;
            return new DevConsole(ctx, new DevSession());
        }
        static List<string> Words(DevConsole c, string line) { var l = new List<string>(); foreach (var s in c.Suggest(line, int.MaxValue)) l.Add(s.Text); return l; }

        [Test]
        public void EveryRegisteredCommand_IsSuggestedFromAnEmptyPrefix()
        {
            var c = Console(); var got = Words(c, "");
            foreach (var n in c.CommandNames()) CollectionAssert.Contains(got, n);
        }

        [Test]
        public void UniqueName_CompletesWithASpace() => Assert.AreEqual("crackdown ", Console().Complete("crack"));

        [Test]
        public void SharedPrefix_ExtendsToTheCommonPart()
        {
            var c = Console();
            Assert.AreEqual("scenario", c.Complete("scen"));            // scenario and scenarios
            CollectionAssert.AreEquivalent(new[] { "scenario", "scenarios" }, Words(c, "scenario"));
        }

        [Test]
        public void OnOffArgs_ComeFromTheArgsSpec()
        {
            CollectionAssert.AreEqual(new[] { "on", "off" }, Words(Console(), "god "));
            Assert.AreEqual("god off ", Console().Complete("god of"));
        }

        [Test]
        public void Bosses_AndInfinite_PositionalSpecWords()
        {
            var c = Console();
            CollectionAssert.AreEqual(new[] { "warden", "juggernaut" }, Words(c, "bosses "));
            CollectionAssert.AreEqual(new[] { "heat", "bandwidth", "ammo" }, Words(c, "infinite "));
            CollectionAssert.AreEqual(new[] { "on", "off" }, Words(c, "infinite heat "));
        }

        [Test]
        public void PartPlaceholder_ListsThePartIds()
        {
            var got = Words(Console(), "give ");
            foreach (var p in Metr0niks.Core.Parts.All) CollectionAssert.Contains(got, p.Id);
            Assert.AreEqual("give fusion ", Console().Complete("give fus"));
        }

        [Test]
        public void Spawn_KindsThenItsKeywords()
        {
            var c = Console();
            CollectionAssert.Contains(Words(c, "spawn "), "walker");
            CollectionAssert.AreEquivalent(new[] { "elite", "at", "ahead", "ring" }, Words(c, "spawn walker "));
            CollectionAssert.IsEmpty(Words(c, "spawn walker ahead "));    // a number goes here
        }

        [Test]
        public void Look_SwitchesThenTheirValues()
        {
            var c = Console();
            CollectionAssert.Contains(Words(c, "look "), "night");
            CollectionAssert.Contains(Words(c, "look "), "cel");
            CollectionAssert.AreEqual(new[] { "auto", "on", "off" }, Words(c, "look night "));
            CollectionAssert.AreEqual(new[] { "low", "high" }, Words(c, "look quality "));
        }

        [Test]
        public void Setup_KeysThenTheKeysValues()
        {
            var c = Console();
            CollectionAssert.AreEquivalent(DevConsole.SetupKeys, Words(c, "setup "));
            CollectionAssert.Contains(Words(c, "setup loadout "), "tank");
            CollectionAssert.Contains(Words(c, "setup level 3 "), "wave");
        }

        [Test]
        public void Scenario_ListsTheBuiltIns() => CollectionAssert.Contains(Words(Console(), "scenario "), "level5-final");

        [Test]
        public void OnlyTheLastCommandOfALine_IsCompleted() => Assert.AreEqual("god on; freeze ", Console().Complete("god on; free"));

        [Test]
        public void Usage_NamesTheCommandBeingTyped()
        {
            StringAssert.StartsWith("spawn KIND", Console().Usage("spawn dr"));
            Assert.IsNull(Console().Usage("spa"));
        }

        [Test]
        public void Coop_RefusedCommandsAreMarked_NotHidden()
        {
            var c = Console(net: true, guest: true);
            DevConsole.Suggestion god = default, cam = default;
            foreach (var s in c.Suggest("", int.MaxValue)) { if (s.Text == "god") god = s; if (s.Text == "cam") cam = s; }
            Assert.AreEqual("god", god.Text); Assert.IsTrue(god.Blocked, "god is host only");
            Assert.IsFalse(cam.Blocked, "cam runs on every machine");
            StringAssert.Contains("host only", c.Usage("god "));
        }

        [Test]
        public void Replace_SwapsTheLastWord() => Assert.AreEqual("cam topdown ", DevConsole.Replace("cam t", "topdown"));

        [Test]
        public void BuildStamp_SitsInTheBottomLeftCorner_UnderTheHud()
        {
            var r = BuildStamp.Place(1920, 1080);
            Assert.LessOrEqual(r.x, 8f); Assert.GreaterOrEqual(r.y, 1080f - 16f); Assert.LessOrEqual(r.yMax, 1080f);
            Assert.GreaterOrEqual(HlHud.HudBottom, 1080f - r.y, "inside the bottom band the HUD keeps clear");
            StringAssert.Contains(".", BuildStamp.Text());
        }
    }
}
