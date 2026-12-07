using System.Collections.Generic;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // GDD-D242 (3), (2): a Krew hint as each of First Light's waves 1 and 2 is called (Dz33, kr0's own lines from the Review Desk 2026-12-01), and Spooky J's tick line on
    // the first ticks the pilot meets (a Liberation's wave 3). EditMode, the comms picker fed sim events; one rule per test.
    public class HardlightFirstLightHintTests
    {
        static HlEvent Ev(HlEv t, int a, int b = 0) => new HlEvent { Type = t, A = a, B = b };

        static CommsPicker Picker(RaidSpec spec) => new CommsPicker { Raid = new Raid(spec, 77, 1) };

        [Test] public void Wave1Called_InFirstLight_SaysTheWave1Hint_Once()
        {
            var p = Picker(RaidSpec.FirstLightTraining());
            Assert.AreEqual(CommsBeat.LibWave1Hint, p.Note(Ev(HlEv.LibIncoming, 1)));
            Assert.AreEqual(CommsBeat.None, p.Note(Ev(HlEv.LibIncoming, 1)));
        }

        [Test] public void Wave2Called_InFirstLight_SaysTheWave2Hint()
        {
            var p = Picker(RaidSpec.FirstLightTraining());
            Assert.AreEqual(CommsBeat.LibWave2Hint, p.Note(Ev(HlEv.LibIncoming, 2)));
        }

        [Test] public void Wave3Called_SaysNoHint_OnlyTheCameraNudge()
        {
            var p = Picker(RaidSpec.FirstLightTraining());
            // kr0 2026-12-01 (aef55fec): First Light's wave 3 call with no State camera down brings Dz33's LibCamsNudge, never a control hint
            Assert.AreEqual(CommsBeat.LibCamsNudge, p.Note(Ev(HlEv.LibIncoming, 3)));
        }

        [Test] public void AnotherLiberation_SaysNoHint()
        {
            var p = Picker(RaidSpec.Liberation(2));
            Assert.AreEqual(CommsBeat.None, p.Note(Ev(HlEv.LibIncoming, 1)));
        }

        [Test] public void TheHints_AreKr0sOwnLines_InTheLinesFile_ByDz33()
        {
            var text = Resources.Load<TextAsset>(KrewLines.ResourcePath).text;
            var k = KrewLines.Parse(text);
            Assert.AreEqual("4 drones... Ha! they can't keep up with your dash and minigun.", k.Variant(CommsBeat.LibWave1Hint, 0));
            Assert.AreEqual("Two walkers, stun one of them with a perfect heavy weapon blast.", k.Variant(CommsBeat.LibWave2Hint, 0));
            Assert.AreEqual(KrewSpeaker.Dz33, k.Speaker(CommsBeat.LibWave1Hint)); Assert.AreEqual(KrewSpeaker.Dz33, k.Speaker(CommsBeat.LibWave2Hint));
            StringAssert.Contains("GDD-D242 (3): kr0's own line", text);
            Assert.IsTrue(CommsQueue.Side(CommsBeat.LibWave1Hint) && CommsQueue.Side(CommsBeat.LibWave2Hint), "side beats: they never drop an Uplink beat");
        }

        [Test] public void SpookyJsTickLine_RidesTheFirstTicks_Wave3InALiberation()
        {
            var r = new Raid(RaidSpec.FirstLightTraining(), 77, 1); r.Dev.God = true; r.Dev.Freeze = true;
            var p = new CommsPicker { Raid = r }.FreshDevice();
            var inp = new PilotInput[1];
            r.DevLibJump(2);
            var said = new List<CommsBeat>();
            for (int t = 0; t < 20 * 60; t++) { r.Step(inp); foreach (var e in r.Events) said.Add(p.Note(e)); r.Events.Clear(); }
            CollectionAssert.DoesNotContain(said, CommsBeat.TicksInbound, "wave 2 holds no ticks");
            r.DevLibJump(3);
            for (int t = 0; t < 20 * 60 && !said.Contains(CommsBeat.TicksInbound); t++) { r.Step(inp); foreach (var e in r.Events) said.Add(p.Note(e)); r.Events.Clear(); }
            CollectionAssert.Contains(said, CommsBeat.TicksInbound);
            Assert.AreEqual(KrewSpeaker.SpookyJ, CommsLines.SpeakerFor(CommsBeat.TicksInbound));
        }
    }
}
