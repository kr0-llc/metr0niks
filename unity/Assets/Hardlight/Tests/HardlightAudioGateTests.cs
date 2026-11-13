using Hardlight.Runtime.Feel;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Automated runs are silent (kr0 2026-11-13); METR0NIKS_AUDIO=1 or -audio opts back in for audio and juice checks.
    public class HardlightAudioGateTests
    {
        [Test] public void AnAutomatedRun_IsMutedByDefault()
        {
            Assert.IsTrue(AudioGate.Decide(batchMode: true, testRun: false, optIn: false));
            Assert.IsTrue(AudioGate.Decide(batchMode: false, testRun: true, optIn: false));
        }

        [Test] public void OptingIn_Unmutes()
        {
            Assert.IsFalse(AudioGate.Decide(true, true, optIn: true));
            Assert.IsTrue(AudioGate.OptInFrom("1", null));
            Assert.IsTrue(AudioGate.OptInFrom(null, new[] { "Unity", "-batchmode", "-audio" }));
            Assert.IsFalse(AudioGate.OptInFrom("0", new[] { "-batchmode" }));
            Assert.IsFalse(AudioGate.OptInFrom("", null));
        }

        [Test] public void PreflightAndAutopilotPlayers_AreMuted_UnlessTheyPassAudio()
        {
            Assert.IsTrue(AudioGate.AutomatedFrom(new[] { "x", "-hlpreflight", "p.json" }));
            Assert.IsTrue(AudioGate.AutomatedFrom(new[] { "x", "-autopilot" }));
            Assert.IsFalse(AudioGate.AutomatedFrom(new[] { "x", "-hlhostlan" }));
            Assert.IsTrue(AudioGate.Decide(false, testRun: true, optIn: false));   // Muted passes Automated as testRun
            Assert.IsFalse(AudioGate.Decide(false, testRun: true, optIn: AudioGate.OptInFrom(null, new[] { "-autopilot", "-audio" })));
        }

        [Test] public void APlayerSession_IsNeverMuted() => Assert.IsFalse(AudioGate.Decide(false, false, false));

        [Test] public void ThisTestRun_IsMuted_UnlessItOptedIn()
        {
            Assert.IsTrue(AudioGate.TestRun || Application.isBatchMode, "the editor hook flags the runner");
            Assert.AreEqual(!AudioGate.OptIn, AudioGate.Muted);
            Assert.AreEqual(AudioGate.Muted ? 0f : 0.7f, AudioGate.Listener(0.7f));
        }
    }
}
