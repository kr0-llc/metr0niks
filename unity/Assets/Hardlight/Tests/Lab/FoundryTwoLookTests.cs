using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.LabTests
{
    // The Foundry 2 look reaches the voxels: DistrictView.InkColour (what BuildMaterials and Recolour paint every ink material with) reads the
    // gunmetal table when District.FoundryMapName is "foundry2", and Foundry 1's blue Slate when it is "foundry".
    public class FoundryTwoLookTests
    {
        string mapWas; bool lookWas;
        [SetUp] public void SetUp() { mapWas = District.FoundryMapName; lookWas = LookProfile.Foundry2Look; LookProfile.Foundry2Look = true; }
        [TearDown] public void TearDown() { District.FoundryMapName = mapWas; LookProfile.Foundry2Look = lookWas; }

        [Test]
        public void ASlateVoxelIsGunmetalOnFoundry2AndTheOldColourOnFoundry1()
        {
            District.FoundryMapName = "foundry2";
            var f2 = DistrictView.InkColour(Ink.Slate, Band.Avenue);
            Assert.AreEqual((Color)BoardPalette.Hex("3a3f45"), f2, "Foundry 2: dark gunmetal");
            Assert.AreEqual(0, DistrictView.FacadeKindOf(Band.Avenue, Ink.Slate), "Foundry 2: no facade windows");
            District.FoundryMapName = "foundry";
            var f1 = DistrictView.InkColour(Ink.Slate, Band.Avenue);
            Assert.AreNotEqual(f2, f1);
            Assert.AreEqual(BoardPalette.District(Ink.Slate, Color.magenta, Band.Avenue), f1, "Foundry 1 keeps the district colour");
            Assert.Less(f2.b - f2.r, 0.1f, "no blue cast on Foundry 2");
        }

        [Test]
        public void TheAbSwitchTurnsTheFoundry2LookOff()
        {
            District.FoundryMapName = "foundry2"; LookProfile.Foundry2Look = false;
            Assert.IsFalse(LookProfile.Foundry2);
            Assert.AreNotEqual((Color)BoardPalette.Hex("3a3f45"), DistrictView.InkColour(Ink.Slate, Band.Avenue));
        }

        [Test]
        public void TheFloorIsDarkConcreteAndCyanSignsGoSodium()
        {
            District.FoundryMapName = "foundry2";
            Assert.AreEqual((Color)BoardPalette.Hex("5a5c5f"), DistrictView.InkColour(Ink.Pave, Band.Avenue));
            Assert.AreEqual((Color)BoardPalette.Hex("4e5053"), DistrictView.InkColour(Ink.Lane, Band.Avenue));
            var w = BoardPalette.Foundry2Warm(BoardPalette.Hex("44e0ff"));
            Color.RGBToHSV(w, out float h, out _, out _);
            Assert.Less(h, 0.15f, "cyan becomes sodium orange");
            Assert.AreEqual((Color)BoardPalette.Hex("ff4f9a"), BoardPalette.Foundry2Warm(BoardPalette.Hex("ff4f9a")), "pink untouched");
        }
    }
}
