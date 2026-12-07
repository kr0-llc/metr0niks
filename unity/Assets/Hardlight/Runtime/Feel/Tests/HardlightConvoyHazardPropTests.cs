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
        public void Placement_CageUnderItsTrigger_SignHangsAtTrigger()
        {
            var cage = Rec("U1", HazardKind.Burst);
            var p = ConvoyHazardPropFeel.Place(cage, HazardPropKind.GasCage);
            // kr0 2026-12-07 (95f5fe01): the drums stand under the trigger you shoot, not at the disc's centre; on the disc's floor (DY - BurstUp)
            Assert.AreEqual(cage.CX, p.x, 1e-4f); Assert.AreEqual(cage.CZ, p.z, 1e-4f); Assert.AreEqual(1f, p.y, 1e-4f);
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
            var b = new BoxMesh(); var c = new BoxMesh(); var a = new BoxMesh();
            HazardPropMeshes.Fill(kind, b, c, a, new Vector3(0f, 1.5f, 0f), new Vector3(3f, 3f, 3f));
            Assert.Greater(b.Verts, 0); Assert.Greater(c.Verts, 0); Assert.Greater(a.Verts, 0);
            Assert.Less(b.Verts + c.Verts + a.Verts, 2000);
            var bb = b.Bounds; Assert.Less(Mathf.Max(bb.size.x, bb.size.y, bb.size.z), 10f);
            Assert.AreEqual(b.Verts, b.N.Count); Assert.AreEqual(c.Verts, c.N.Count);
        }

        // kr0 2026-12-07 (95f5fe01, 09508d2a): what you see is what you shoot: every prop's charge (drums, tank) stands in the trigger box, centred on it in plan, and
        // spans most of its width, for each of the Undercity's records as placed.
        [TestCase("U1", HazardKind.Burst)] [TestCase("U2", HazardKind.Drop)] [TestCase("U5", HazardKind.Drop)] [TestCase("U3", HazardKind.Live)]
        public void Charge_FillsTheTriggerBox(string name, HazardKind kind)
        {
            var rec = Rec(name, kind);
            if (kind == HazardKind.Live) rec.Rects = new[] { new HazardRect { X0 = 90, Z0 = 420, X1 = 99, Z1 = 440, Y = 0f } };
            var pk = ConvoyHazardPropFeel.For(kind, name);
            var b = new BoxMesh(); var c = new BoxMesh(); var a = new BoxMesh();
            var trig = ConvoyHazardPropFeel.TriggerLocal(rec, pk); var size = ConvoyHazardPropFeel.TriggerSize(rec);
            HazardPropMeshes.Fill(pk, b, c, a, trig, size);
            var cb = c.Bounds;
            Assert.IsTrue(cb.Intersects(new Bounds(trig, size)), name + ": the charge stands in the trigger box");
            Assert.Less(Vector2.Distance(new Vector2(cb.center.x, cb.center.z), new Vector2(trig.x, trig.z)), 0.6f, name + ": centred on the trigger in plan");
            Assert.GreaterOrEqual(Mathf.Max(cb.size.x, cb.size.z), 0.6f * Mathf.Min(size.x, size.z), name + ": the charge is about as wide as the trigger");
        }

        [Test]
        public void Glow_StepsHotterWithTheTripsProgress()
        {
            var cold = ConvoyHazardPropFeel.Glow(HazardState.Armed, 0f, -1f, true, false);
            var mid = ConvoyHazardPropFeel.Glow(HazardState.Armed, 1f / 3f, -1f, true, false);
            var hot = ConvoyHazardPropFeel.Glow(HazardState.Armed, 2f / 3f, -1f, true, false);
            Assert.Greater(mid.b, cold.b); Assert.Greater(hot.b, mid.b);   // towards white
            Assert.AreEqual(cold, ConvoyHazardPropFeel.Glow(HazardState.Armed, 0.2f, -1f, true, false), "steps, not a ramp (few materials)");
            Assert.AreEqual(Color.white, ConvoyHazardPropFeel.Glow(HazardState.Armed, 0f, 0.01f, true, false), "a hit flashes white");
            Assert.AreNotEqual(Color.white, ConvoyHazardPropFeel.Glow(HazardState.Armed, 0f, 0.01f, true, true), "no flash with reduced effects");
            Assert.AreNotEqual(ConvoyHazardPropFeel.Glow(HazardState.Tell, 0f, -1f, true, false), ConvoyHazardPropFeel.Glow(HazardState.Tell, 0f, -1f, false, false), "the tell blinks");
            Assert.IsFalse(ConvoyHazardPropFeel.Lit(HazardState.Spent, true));
        }

        [Test]
        public void Jolt_OnAHit_FadesAndIsOffWhenReduced()
        {
            Assert.Greater(ConvoyHazardPropFeel.Jolt(0.01f, false).magnitude, 0f);
            Assert.AreEqual(Vector3.zero, ConvoyHazardPropFeel.Jolt(ConvoyHazardPropFeel.HitShakeTime, false));
            Assert.AreEqual(Vector3.zero, ConvoyHazardPropFeel.Jolt(-1f, false));
            Assert.AreEqual(Vector3.zero, ConvoyHazardPropFeel.Jolt(0.01f, true));
            Assert.AreEqual(1f, ConvoyHazardPropFeel.Pulse(HazardState.Armed, 0.5f, true));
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
