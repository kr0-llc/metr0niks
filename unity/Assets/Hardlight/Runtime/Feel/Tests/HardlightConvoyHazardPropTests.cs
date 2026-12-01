using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // kr0 2026-12-01: the Undercity hazard props (ConvoyHazardProps.cs): which prop each record gets, where it stands, when it shows, and that its mesh is small.
    public class HardlightConvoyHazardPropTests
    {
        static ConvoyHazardRec Rec(string name, HazardKind kind) => new ConvoyHazardRec { Name = name, Kind = kind, TX = 98.5f, TY = -0.5f, TZ = 429.5f, TW = 3f, TH = 3f, TD = 3f, DX = 103f, DY = 3f, DZ = 428f, DR = 10f };

        [Test]
        public void KindMapping_ByIdAndKind()
        {
            Assert.AreEqual(HazardPropKind.GasCage, ConvoyHazardPropFeel.For(HazardKind.Burst, "U1"));
            Assert.AreEqual(HazardPropKind.GasCage, ConvoyHazardPropFeel.For(HazardKind.Burst, "U4"));
            Assert.AreEqual(HazardPropKind.HangingSign, ConvoyHazardPropFeel.For(HazardKind.Drop, "U2"));
            Assert.AreEqual(HazardPropKind.Billboard, ConvoyHazardPropFeel.For(HazardKind.Drop, "U5"));
            Assert.AreEqual(HazardPropKind.Transformer, ConvoyHazardPropFeel.For(HazardKind.Live, "U3"));
            Assert.AreEqual(HazardPropKind.Transformer, ConvoyHazardPropFeel.For(HazardKind.Live, "U6"));
            Assert.AreEqual(HazardPropKind.None, ConvoyHazardPropFeel.For(HazardKind.Pour, "U1"));
            Assert.AreEqual(HazardPropKind.None, ConvoyHazardPropFeel.For(HazardKind.Burst, "F1"));
            Assert.AreEqual(HazardPropKind.None, ConvoyHazardPropFeel.For(HazardKind.Burst, ""));
            Assert.AreEqual(HazardPropKind.None, ConvoyHazardPropFeel.For(HazardKind.Burst, null));
        }

        [Test]
        public void Placement_CageOnDiscFloor_SignHangsAtTrigger()
        {
            var cage = Rec("U1", HazardKind.Burst);
            var p = ConvoyHazardPropFeel.Place(cage, HazardPropKind.GasCage);
            Assert.AreEqual(103f, p.x); Assert.AreEqual(428f, p.z); Assert.AreEqual(1f, p.y, 1e-4f);   // DY - BurstUp
            var sign = Rec("U2", HazardKind.Drop);
            var s = ConvoyHazardPropFeel.Place(sign, HazardPropKind.HangingSign);
            Assert.AreEqual(sign.CY + ConvoyHazardPropFeel.HangY, s.y, 1e-4f);
            Assert.AreEqual(sign.CX, s.x, 1e-4f);
        }

        [Test]
        public void Shown_DropPropsFallAway_OthersStayDark()
        {
            Assert.IsTrue(ConvoyHazardPropFeel.Shown(HazardPropKind.Billboard, HazardState.Armed));
            Assert.IsTrue(ConvoyHazardPropFeel.Shown(HazardPropKind.Billboard, HazardState.Tell));
            Assert.IsFalse(ConvoyHazardPropFeel.Shown(HazardPropKind.Billboard, HazardState.Live));
            Assert.IsFalse(ConvoyHazardPropFeel.Shown(HazardPropKind.HangingSign, HazardState.Spent));
            Assert.IsTrue(ConvoyHazardPropFeel.Shown(HazardPropKind.GasCage, HazardState.Spent));
            Assert.IsTrue(ConvoyHazardPropFeel.Wrecked(HazardState.Spent));
            Assert.IsFalse(ConvoyHazardPropFeel.Wrecked(HazardState.Armed));
            Assert.IsFalse(ConvoyHazardPropFeel.Shown(HazardPropKind.None, HazardState.Armed));
        }

        [Test]
        public void Sway_StillWhenReduced()
        {
            Assert.AreEqual(0f, ConvoyHazardPropFeel.Sway(0.7f, true));
            Assert.LessOrEqual(Mathf.Abs(ConvoyHazardPropFeel.Sway(0.7f, false)), ConvoyHazardPropFeel.SwayDeg + 1e-4f);
        }

        [TestCase(HazardPropKind.GasCage)] [TestCase(HazardPropKind.HangingSign)] [TestCase(HazardPropKind.Billboard)] [TestCase(HazardPropKind.Transformer)]
        public void Meshes_AreSmallAndBounded(HazardPropKind kind)
        {
            var b = new BoxMesh(); var a = new BoxMesh();
            HazardPropMeshes.Fill(kind, b, a);
            Assert.Greater(b.Verts, 0); Assert.Greater(a.Verts, 0);
            Assert.Less(b.Verts + a.Verts, 1500);
            var bb = b.Bounds; Assert.Less(Mathf.Max(bb.size.x, bb.size.y, bb.size.z), 10f);
            Assert.AreEqual(b.Verts, b.N.Count);
        }

        [Test]
        public void Build_MakesPropOrNull_AndTicksState()
        {
            var root = new GameObject("t").transform;
            try
            {
                Material M(Color c, bool g) => new Material(Shader.Find("Sprites/Default"));
                Assert.IsNull(ConvoyHazardProp.Build(root, Rec("F1", HazardKind.Pour), M));
                var p = ConvoyHazardProp.Build(root, Rec("U5", HazardKind.Drop), M);
                Assert.IsNotNull(p); Assert.IsTrue(p.Visible);
                p.Tick(HazardState.Live, 1f, false); Assert.IsFalse(p.Visible);
                p.Destroy();
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }
    }
}
