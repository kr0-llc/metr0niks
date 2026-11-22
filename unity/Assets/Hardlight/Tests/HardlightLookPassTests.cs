using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Tests
{
    // Look pass 2026-11-21 (tech-artist, fix round W): the Foundry's terminal disc (FoundryGen paints it Podium) sits in the grade instead of
    // reading as the brightest ground on the map. View only; nothing here is read by the sim.
    public class HardlightLookPassTests
    {
        [TearDown] public void Off() { LookProfile.SetAll(true); LookProfile.Shader = LookProfile.DefaultShader; DistrictView.DiscTone = 0.55f; }

        static float Luma(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        [Test]
        public void FoundryDisc_SitsBetweenItsPodiumColourAndTheStreet_ClampedAndOffAtZero()
        {
            foreach (bool flat in new[] { false, true })
            {
                LookProfile.Shader = flat ? ShaderLook.Flat : ShaderLook.Ink;
                var podium = BoardPalette.District(RInk.Podium, Color.white, Band.Avenue);
                var street = BoardPalette.District(RInk.Street, Color.white, Band.Avenue);
                var disc = DistrictView.FoundryDiscColour(podium, street, DistrictView.DiscTone);
                Assert.That(Luma(disc), Is.LessThan(Luma(podium) - 0.1f), $"flat {flat}: the disc is a clear step darker than the old Podium block");
                Assert.That(Luma(disc), Is.GreaterThan(Luma(street) + 0.05f), $"flat {flat}: still a pad, lighter than the asphalt");
                Assert.AreEqual(podium, DistrictView.FoundryDiscColour(podium, street, 0f), "tone 0: today's disc (the A/B)");
                Assert.AreEqual(street, DistrictView.FoundryDiscColour(podium, street, 7f), "clamped to the street colour");
                Assert.AreEqual(podium, DistrictView.FoundryDiscColour(podium, street, -1f), "clamped at 0");
            }
        }
    }
}
