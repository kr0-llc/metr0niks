using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Shader pass 2026-12-02 (tech-artist): the three switches (wetsheen, indigo, rimcyan) and the pure indigo shadow rule. View only.
    public class HardlightShaderPassTests
    {
        [TearDown] public void Reset() => LookProfile.SetAll(true);

        [Test]
        public void Switches_DefaultOn_ByNameAndLookOldNew()
        {
            LookProfile.SetAll(true);
            Assert.That(LookProfile.WetSheen && LookProfile.Indigo && LookProfile.RimCyan, Is.True);
            LookProfile.SetAll(false);
            foreach (var n in new[] { "wetsheen", "indigo", "rimcyan" }) Assert.That(LookProfile.Get(n), Is.False, n + " off after look old");
            LookProfile.Set("indigo", true); Assert.That(LookProfile.Indigo, Is.True);
        }

        [Test]
        public void IndigoShadow_LeansBlue_OnlyInTheUndercityNight_AndOffIsTheOldTeal()
        {
            LookProfile.SetAll(true);
            var uc = HlLook.UndercityNight;
            var s = HlLook.IndigoShadow(uc);
            Assert.That(s.b, Is.GreaterThan(uc.ShadowTint.b), "bluer");
            Assert.That(s.g, Is.LessThan(uc.ShadowTint.g), "less teal");
            Assert.That(s.b, Is.GreaterThan(s.g), "indigo, not teal");
            Assert.That(s.r, Is.InRange(0f, 1f)); Assert.That(s.g, Is.InRange(0f, 1f)); Assert.That(s.b, Is.InRange(0f, 1f));
            var day = HlLook.Day; Assert.That(HlLook.IndigoShadow(day), Is.EqualTo(day.ShadowTint), "the day tint is untouched");
            var half = uc; half.LutWeight = HlLook.UcLut * 0.5f; Assert.That(HlLook.IndigoShadow(half).b, Is.LessThan(s.b), "partway into night, partway shifted");
            LookProfile.Set("indigo", false);
            Assert.That(HlLook.IndigoShadow(uc), Is.EqualTo(uc.ShadowTint), "off: the old teal exactly");
        }
    }
}
