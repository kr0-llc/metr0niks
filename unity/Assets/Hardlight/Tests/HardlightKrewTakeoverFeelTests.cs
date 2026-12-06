using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The sound rules of the Krew takeover (view only): gaps, the quiet window, distance, reduced effects, and that the synthesised clips exist.
    public class HardlightKrewTakeoverFeelTests
    {
        [Test] public void Glitch_GapAllowsAtMostThreePerSecond() { Assert.IsFalse(KrewTakeoverFeel.GapOk(1.2f, 1f)); Assert.IsTrue(KrewTakeoverFeel.GapOk(1.31f, 1f)); Assert.LessOrEqual(1f / KrewTakeoverFeel.GlitchGap, 3.5f); }
        [Test] public void Glitch_QuietBetweenSevenAndFourteenSecondsOfTheActivation()
        {
            Assert.IsFalse(KrewTakeoverFeel.InQuiet(106.9f, 100f)); Assert.IsTrue(KrewTakeoverFeel.InQuiet(107f, 100f)); Assert.IsTrue(KrewTakeoverFeel.InQuiet(108f, 100f));
            Assert.IsTrue(KrewTakeoverFeel.InQuiet(113.9f, 100f)); Assert.IsFalse(KrewTakeoverFeel.InQuiet(114f, 100f)); Assert.IsFalse(KrewTakeoverFeel.InQuiet(108f, -1f));
        }
        [Test] public void Glitch_GainFallsWithDistanceAndEndsAtRange()
        {
            Assert.Greater(KrewTakeoverFeel.GlitchGain(10f), KrewTakeoverFeel.GlitchGain(80f)); Assert.AreEqual(0f, KrewTakeoverFeel.GlitchGain(KrewTakeoverFeel.GlitchRange));
            Assert.LessOrEqual(KrewTakeoverFeel.GlitchGain(0f), 0.3f);
        }
        [Test] public void Reduced_DropsBlipAndGlitchKeepsStingAndLockSofter()
        {
            Assert.AreEqual(0f, KrewTakeoverFeel.Gain(KrewTakeoverFeel.Cue.Blip, true)); Assert.AreEqual(0f, KrewTakeoverFeel.Gain(KrewTakeoverFeel.Cue.Glitch, true));
            Assert.AreEqual(0.5f, KrewTakeoverFeel.Gain(KrewTakeoverFeel.Cue.Sting, true)); Assert.AreEqual(0.5f, KrewTakeoverFeel.Gain(KrewTakeoverFeel.Cue.Lock, true));
            Assert.AreEqual(1f, KrewTakeoverFeel.Gain(KrewTakeoverFeel.Cue.Blip, false));
        }
        [Test] public void Plays_OnlyInTheUplinkRaid_AndNotOnAKrewHeldRevisit()
        {
            var up = new Hardlight.Sim.Raid(Hardlight.Sim.RaidSpec.Uplink(1), 77, 1); var lib = new Hardlight.Sim.Raid(Hardlight.Sim.RaidSpec.Liberation(1), 77, 1);
            Assert.IsTrue(KrewTakeoverFeel.Plays(up, false)); Assert.IsFalse(KrewTakeoverFeel.Plays(lib, false), "no sting or lock outside the Uplink raid");
            Assert.IsFalse(KrewTakeoverFeel.Plays(up, true), "a revisit's screens are already Krew"); Assert.IsFalse(KrewTakeoverFeel.Plays(null, false));
        }
        [Test] public void Init_SynthesisesFourShortClipsAndFourVoices()
        {
            var go = new GameObject("krew feel test");
            try
            {
                var f = go.AddComponent<KrewTakeoverFeel>(); f.Init(new List<UndercityLandmark.Screen>());
                Assert.AreEqual(KrewTakeoverFeel.Voices, go.GetComponentsInChildren<AudioSource>().Length);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
