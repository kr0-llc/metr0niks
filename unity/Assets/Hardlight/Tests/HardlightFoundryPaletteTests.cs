using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Tests
{
    // The Foundry works palette (S2/F2, tech-artist 2026-11-24): every ink role on a Foundry level maps to the works set, no role is a loud hue
    // outside the allowed accents, and every other district is exactly as before. View only.
    public class HardlightFoundryPaletteTests
    {
        static readonly string[] Allowed =
        {
            FoundryPalette.SootRust, FoundryPalette.Hearth, FoundryPalette.GunmetalLight, FoundryPalette.GunmetalDark, FoundryPalette.DomeGrey, FoundryPalette.Bone,
            FoundryPalette.RustLift, FoundryPalette.WarmConcrete, FoundryPalette.GunmetalMid, FoundryPalette.DarkGlass, FoundryPalette.PillarGrey, FoundryPalette.DeckDark,
            "5b5651", FoundryPalette.Sodium, FoundryPalette.WarmWhite,
        };
        static readonly HashSet<byte> KeepsOwn = new HashSet<byte> { RInk.WinWarm, RInk.PadPaint, RInk.Holo, RInk.Vault };   // lit windows, the crew's pad ring, Netsight, State gunmetal

        [SetUp] public void On() { LookProfile.SetAll(true); FoundryPalette.Level = true; }
        [TearDown] public void Off() { FoundryPalette.Level = false; BoardPalette.UndercityLevel = false; LookProfile.SetAll(true); }

        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c).ToLowerInvariant();

        [Test]
        public void EveryRole_MapsToTheWorksSet_InEveryKind_AndNoRoleIsALoudHue()
        {
            int n = 0;
            for (byte i = 1; i < RInk.Rgb.Length; i++)
                foreach (BuildingKind k in System.Enum.GetValues(typeof(BuildingKind)))
                {
                    bool mapped = FoundryPalette.Role(i, k, out var c);
                    if (KeepsOwn.Contains(i)) { Assert.That(mapped, Is.False, "role " + i + " keeps its own"); continue; }
                    Assert.That(mapped, Is.True, "role " + i + " kind " + k + " is remapped");
                    n++; var hex = Hex(c);
                    Assert.That(Allowed, Does.Contain(hex), "role " + i + " kind " + k + " is " + hex);
                    Color.RGBToHSV(c, out float h, out float s, out _);
                    bool accent = hex == FoundryPalette.Sodium || hex == FoundryPalette.WarmWhite;
                    if (!accent) Assert.That(s, Is.LessThan(0.5f), "role " + i + " kind " + k + " is not loud: " + hex);
                    float deg = h * 360f;
                    bool pinkOrCyan = s > 0.3f && ((deg > 150f && deg < 230f) || (deg > 310f && deg < 350f));
                    Assert.That(pinkOrCyan, Is.False, "role " + i + " kind " + k + " is no pink or cyan: " + hex);
                }
            Assert.That(n, Is.GreaterThan(100));
        }

        [Test]
        public void ShopNeon_IsSodiumAndWarmWhite_NotKrewPinkOrCyan()
        {
            Assert.That(Hex(FoundryPalette.Neon(RInk.NeonPink)), Is.EqualTo(FoundryPalette.Sodium));
            Assert.That(Hex(FoundryPalette.Neon(RInk.NeonCyan)), Is.EqualTo(FoundryPalette.WarmWhite));
            Assert.That(Hex(FoundryPalette.Sign(BoardPalette.Hex("ff4f9a"))), Is.EqualTo(FoundryPalette.Sodium));
            Assert.That(Hex(FoundryPalette.Sign(BoardPalette.Hex("44e0ff"))), Is.EqualTo(FoundryPalette.WarmWhite));
            Assert.That(Hex(FoundryPalette.Sign(BoardPalette.Hex("ffb03a"))), Is.EqualTo("ffb03a"), "amber stays");
        }

        [Test]
        public void District_UsesTheWorksPalette_OnlyWhileActive_AndOffRestoresTheOldColours()
        {
            Assert.That(Hex(BoardPalette.District(RInk.AwnTeal, Color.black, Band.Undercity)), Is.EqualTo(FoundryPalette.GunmetalMid));
            LookProfile.Set("works", false);
            Assert.That(Hex(BoardPalette.District(RInk.AwnTeal, Color.black, Band.Undercity)), Is.Not.EqualTo(FoundryPalette.GunmetalMid), "look works off: the old teal");
            LookProfile.Set("works", true); FoundryPalette.Level = false;
            Assert.That(FoundryPalette.Active, Is.False, "not a Foundry level");
            Assert.That(Hex(BoardPalette.District(RInk.AwnTeal, Color.black, Band.Undercity)), Is.Not.EqualTo(FoundryPalette.GunmetalMid), "other districts untouched");
        }

        [Test]
        public void Undercity_IsUnchanged_ByTheWorksSwitch()
        {
            BoardPalette.UndercityLevel = true;
            for (byte i = 1; i < RInk.Rgb.Length; i++)
            {
                FoundryPalette.Level = false;
                var before = BoardPalette.District(i, Color.black, Band.Undercity);
                if (BoardPalette.UndercityRole(i, BuildingKinds.Of(Band.Undercity, i), out var uc)) Assert.That(before, Is.EqualTo(uc), "the Undercity's own override, role " + i);
                FoundryPalette.Level = false; LookProfile.Set("works", false);
                Assert.That(BoardPalette.District(i, Color.black, Band.Undercity), Is.EqualTo(before), "role " + i);
                LookProfile.Set("works", true);
            }
        }

        [Test]
        public void WorksSwitch_DefaultsOn_AndIsAPlainLookWord()
        {
            Assert.That(LookProfile.Works, Is.True); Assert.That(LookProfile.Get("works"), Is.True);
            LookProfile.Set("works", false); Assert.That(LookProfile.Works, Is.False);
            StringAssert.Contains(" works off", LookProfile.Describe());
            LookProfile.SetAll(true); Assert.That(LookProfile.Works, Is.True);
        }
    }
}
