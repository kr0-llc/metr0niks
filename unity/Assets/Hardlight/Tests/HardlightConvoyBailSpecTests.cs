using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // GDD-D161 EX-1 through the op flow: a Convoy step that pays the Sweep share (a Sweep, or a step already paid in full) lights no Krew pickup.
    // The callers (HlGame.cs solo drop, HlGame.Ops.cs PushRoomOp) pass !Campaign.StepPaysFull(); these tests pin SpecFor itself.
    public sealed class HardlightConvoyBailSpecTests
    {
        static OpStamp Convoy() { var d = Ops.Get(2); return new OpStamp { OpId = 2, Step = 0, Kind = d.Route[0], Alert = d.Alert }; }

        [Test] public void AFullPayStepKeepsTheBail_ASweepShareStepTurnsItOff()
        {
            Assert.AreEqual(30f, OpFlow.SpecFor(Convoy()).Tune.BailWindow);
            Assert.AreEqual(0f, OpFlow.SpecFor(Convoy(), sweepShare: true).Tune.BailWindow);
            Assert.AreEqual(30f, OpFlow.SpecFor(Convoy()).Tune.BailWindow, "the Sweep tune is a copy: the default is untouched");
        }

        [Test] public void ASweepShareConvoyLightsNoPickupAtTheFork()
        {
            foreach (bool sweep in new[] { false, true })
            {
                var r = new Raid(OpFlow.SpecFor(Convoy(), sweep), 4, 1, true, 4); foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f;
                r.DevConvoyTo(4); r.Enemies.Clear();
                var c = r.Level.Mission.Stops[4].Controls[0]; Put(r, 0, c[0], c[2]);
                Run(r, 2.5f, each: d => d.Enemies.Clear());
                Assert.AreEqual(1, r.Branch, "the fork is cleared");
                Assert.AreEqual(!sweep, r.BailLit, sweep ? "a Sweep share: no pickup" : "full pay: the pickup lights");
            }
        }
    }
}
