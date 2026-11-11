using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // The HUD footer is built from the loadout (workstream A, QA-1): one rule per test.
    public class ControlsLineTests
    {
        static Loadout Fit(params string[] ids)
        {
            var l = Loadout.Starter();
            foreach (var id in ids) l.Fitted[(int)Parts.Get(id).Slot] = id;
            return l;
        }

        [Test]
        public void TheStarter_NamesTheMinigunThePileDashAndJets()
        {
            var s = ControlsLine.For(Loadout.Starter());
            StringAssert.Contains("LMB MINIGUN", s); StringAssert.Contains("PILE-BUNKER", s);
            StringAssert.Contains("SHIFT DASH", s); StringAssert.Contains("SPACE JETS", s);
            StringAssert.DoesNotContain("  ·  Q ", s, "no shoulder active, no Q");
        }

        [Test]
        public void SiegeTreads_DropTheDashAndJetsFromTheFooter_AndNameTheTreadsInTheRefusal()
        {
            var l = Fit("treads");
            var s = ControlsLine.For(l);
            StringAssert.DoesNotContain("SHIFT DASH", s); StringAssert.DoesNotContain("SPACE JETS", s);
            Assert.AreEqual("NO DASH · SIEGE TREADS", ControlsLine.Refusal(l));
            Assert.IsNull(ControlsLine.Refusal(Loadout.Starter()), "legs that dash refuse nothing");
        }

        [Test]
        public void TheShotgun_ReplacesTheMinigunInTheFooter()
        {
            var s = ControlsLine.For(Fit("shotgun"));
            StringAssert.Contains("LMB SHOTGUN", s); StringAssert.DoesNotContain("MINIGUN", s);
        }

        [Test]
        public void TheFooter_NeverNamesAGunHeavyOrShoulderThatIsNotFitted()
        {
            var l = Fit("shotgun", "plasma", "mortar", "treads");
            var s = ControlsLine.For(l);
            foreach (var p in Parts.All)
            {
                bool fitted = l.Fitted[(int)p.Slot] == p.Id;
                bool named = (p.Gun.HasValue || p.Heavy.HasValue || p.Active != ActiveKind.None) && s.Contains(p.Name.ToUpperInvariant());
                Assert.AreEqual(fitted && (p.Gun.HasValue || p.Heavy.HasValue || p.Active != ActiveKind.None), named, p.Id);
            }
            StringAssert.Contains("RMB HOLD: PLASMA CUTTER", s, "a beam heavy is held, there is no ring");
            StringAssert.Contains("Q TWIN-POD SIEGE MORTAR", s);
        }

        [Test]
        public void TheAutopilotFooter_SaysHowToTakeOver()
        {
            Assert.AreEqual("AUTOPILOT (F9 to take over)", ControlsLine.For(Loadout.Starter(), true));
        }
    }
}
