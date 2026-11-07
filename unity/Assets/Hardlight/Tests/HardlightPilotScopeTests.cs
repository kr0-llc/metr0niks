using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Whose screen an event belongs on (kr0, 2026-11-07: "I see my teammate's heavy weapon info like 'perfect' or 'good' on my screen").
    // One rule per test. Views only; the sim never reads PilotScope.
    public class HardlightPilotScopeTests
    {
        static HlEvent Ev(HlEv t, int a, int b = 0) => new HlEvent { Type = t, A = a, B = b, G = Grade.Perfect };

        static readonly HlEv[] PilotOwn =
        {
            HlEv.Heavy, HlEv.RingStart, HlEv.HeavyDenied, HlEv.Overheat, HlEv.Cooled, HlEv.Dash, HlEv.Jet, HlEv.Landed,
            HlEv.MechHit, HlEv.Repaired, HlEv.ScrapCollected, HlEv.DashDenied, HlEv.JetDenied, HlEv.AbilityDenied, HlEv.Combo,
        };

        [Test]
        public void APartnersOwnEvent_IsOther()
        {
            foreach (var t in PilotOwn) Assert.IsTrue(PilotScope.IsOther(Ev(t, 1), 0), $"{t} from mech 1 is another pilot's on machine 0");
        }

        [Test]
        public void MyOwnEvent_IsNotOther()
        {
            foreach (var t in PilotOwn) { Assert.IsFalse(PilotScope.IsOther(Ev(t, 0), 0), $"{t}"); Assert.IsFalse(PilotScope.IsOther(Ev(t, 1), 1), $"{t} on pilot two's machine"); }
        }

        [Test]
        public void AnEventWhoseAIsNotAMech_IsNeverOther()
        {
            // A is an enemy, a chunk, a wave or a count here: a bigger A must never read as another pilot
            foreach (var t in new[] { HlEv.EnemyKilled, HlEv.EnemyHit, HlEv.ChunkBroken, HlEv.WaveStart, HlEv.ScrapDropped, HlEv.Knock, HlEv.Pinged, HlEv.Extracted })
                Assert.IsFalse(PilotScope.IsOther(Ev(t, 1), 0), $"{t}");
        }

        [Test]
        public void TheBSideMech_IsReadForHitsAndTicks()
        {
            Assert.IsTrue(PilotScope.IsOtherB(Ev(HlEv.EnemyHit, 7, 1), 0), "a partner's hit on an enemy");
            Assert.IsFalse(PilotScope.IsOtherB(Ev(HlEv.EnemyHit, 7, 0), 0), "my own hit");
            Assert.IsFalse(PilotScope.IsOtherB(Ev(HlEv.EnemyHit, 7, -1), 0), "no shooter");
            Assert.IsTrue(PilotScope.IsOtherB(Ev(HlEv.TickBoom, 7, 1), 0));
        }

        [Test]
        public void ThePartnersPerfect_DoesNotPrintOnMyHud_AndMineDoes()
        {
            var hud = HlHud.Create();
            try
            {
                hud.SetLocalSlot(0);
                string before = hud.GradeText;
                hud.OnEvent(Ev(HlEv.Heavy, 1));
                Assert.AreEqual(before, hud.GradeText, "pilot two's Perfect is not my grade");
                hud.OnEvent(Ev(HlEv.HeavyDenied, 1));
                Assert.AreNotEqual("Heavy not charged", hud.ToastText, "nor their refusal");
                hud.OnEvent(Ev(HlEv.Heavy, 0));
                StringAssert.Contains("PERFECT", hud.GradeText, "my own Perfect prints");
            }
            finally { Object.DestroyImmediate(hud.gameObject); }
        }
    }
}
