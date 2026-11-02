using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hardlight.Units.Tests
{
    /// ASSET-017: every unit model builds from its JSON with the pivots the slice drives, at its style-guide
    /// size, with no physics, shared materials, and an Elite variant that only changes the trim slot.
    public class UnitModelsTests
    {
        readonly List<GameObject> made = new List<GameObject>();

        [TearDown]
        public void Clean()
        {
            foreach (var g in made) if (g != null) Object.DestroyImmediate(g);
            made.Clear();
        }

        UnitRig Make(UnitId id, UnitVariant v = UnitVariant.Normal)
        {
            var holder = new GameObject("test holder");
            made.Add(holder);
            return UnitModels.Build(id, holder.transform, v);
        }

        static IEnumerable<UnitId> All() => (UnitId[])Enum.GetValues(typeof(UnitId));

        static Transform Child(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        [Test]
        public void EveryUnitBuildsWithItsRequiredPivots([ValueSource(nameof(All))] UnitId id)
        {
            var rig = Make(id);
            var spec = UnitModels.Spec(id);
            Assert.IsNotNull(rig.Root, "Root");
            Assert.IsNotNull(rig.Mark, "Mark");
            Assert.IsNotNull(rig.Eye, "Eye");
            Assert.IsNotNull(Child(rig.Root, "Mark"), "a pivot named Mark");
            Assert.IsNotNull(Child(rig.Root, "Eye"), "a pivot named Eye");
            Assert.Greater(rig.Mark.position.y, rig.LocalBounds.max.y - 0.01f, "Mark sits above the head");
            if (spec.root == "feet")
            {
                Assert.IsNotNull(rig.Hips, "Hips");
                Assert.Greater(rig.Legs.Length, 0, "legs");
            }
            switch (id)
            {
                case UnitId.PoliceWalker:
                    Assert.AreEqual(4, rig.Legs.Length);
                    Assert.AreEqual(2, rig.GaitA.Length);
                    Assert.AreEqual(2, rig.GaitB.Length);
                    Assert.GreaterOrEqual(rig.Muzzles.Length, 1);
                    Assert.IsNotNull(rig.Turret, "Turret");
                    Assert.IsNotNull(rig.Tell, "Tell");
                    Assert.IsTrue(rig.Provisional);
                    break;
                case UnitId.RiotDrone:
                    Assert.IsNotNull(rig.Body, "Body");
                    Assert.GreaterOrEqual(rig.Muzzles.Length, 1);
                    Assert.IsTrue(rig.Provisional);
                    break;
                case UnitId.TimO:
                    Assert.IsNotNull(rig.TorsoYaw, "TorsoYaw");
                    Assert.IsNotNull(rig.TorsoPitch, "TorsoPitch");
                    Assert.AreEqual(2, rig.Legs.Length);
                    break;
            }
        }

        [Test]
        public void RendererBoundsMatchHeightAndStyleGuideSize([ValueSource(nameof(All))] UnitId id)
        {
            var rig = Make(id);
            var spec = UnitModels.Spec(id);
            var b = rig.Renderers[0].bounds;
            foreach (var r in rig.Renderers) b.Encapsulate(r.bounds);
            Assert.AreEqual(rig.HeightMetres, b.size.y, rig.HeightMetres * 0.05f, "renderer bounds height");
            float along = spec.size.axis == "x" ? b.size.x : spec.size.axis == "z" ? b.size.z : b.size.y;
            Assert.AreEqual(spec.size.metres, along, spec.size.metres * 0.05f, "style-guide size along " + spec.size.axis);
            if (spec.root == "feet") Assert.AreEqual(0f, b.min.y, 0.05f, "feet on the ground at Root");
        }

        [Test]
        public void NoCollidersAndNoBehaviourButTheRig([ValueSource(nameof(All))] UnitId id)
        {
            var rig = Make(id);
            Assert.AreEqual(0, rig.GetComponentsInChildren<Collider>(true).Length, "colliders");
            var behaviours = rig.GetComponentsInChildren<MonoBehaviour>(true);
            Assert.AreEqual(1, behaviours.Length);
            Assert.IsInstanceOf<UnitRig>(behaviours[0]);
        }

        [Test]
        public void MaterialsAreSharedBetweenUnits()
        {
            var a = Make(UnitId.Scuttler);
            var b = Make(UnitId.Scuttler);
            Assert.AreEqual(a.Renderers.Length, b.Renderers.Length);
            for (int i = 0; i < a.Renderers.Length; i++) Assert.AreSame(a.Renderers[i].sharedMaterial, b.Renderers[i].sharedMaterial);
        }

        [Test]
        public void EliteSwapsOnlyTheTrimToAmber([ValueSource(nameof(All))] UnitId id)
        {
            var normal = Make(id);
            var elite = Make(id, UnitVariant.Elite);
            bool gov = UnitModels.Spec(id).side == "gov";
            var amber = new HashSet<Material> { UnitModels.MaterialFor("GovAmber", false, gov), UnitModels.MaterialFor("GovAmber", true, gov) };
            var trim = new HashSet<Renderer>(elite.TrimRenderers);
            if (gov) Assert.Greater(trim.Count, 0, "gov units have a trim slot");
            Assert.AreEqual(normal.Renderers.Length, elite.Renderers.Length);
            for (int i = 0; i < elite.Renderers.Length; i++)
            {
                if (trim.Contains(elite.Renderers[i])) Assert.IsTrue(amber.Contains(elite.Renderers[i].sharedMaterial), elite.Renderers[i].name + " is amber");
                else Assert.AreSame(normal.Renderers[i].sharedMaterial, elite.Renderers[i].sharedMaterial, elite.Renderers[i].name);
            }
        }

        [Test]
        public void HitFlashIsRedWhiteOnGovAndPinkOnCrew([ValueSource(nameof(All))] UnitId id)
        {
            var rig = Make(id, UnitVariant.Elite);
            bool gov = UnitModels.Spec(id).side == "gov";
            var want = gov ? UnitModels.GovFlash : UnitModels.CrewFlash;
            foreach (var r in rig.Renderers)
            {
                var c = r.sharedMaterial.GetColor("_FlashColor");
                Assert.AreEqual(want.r, c.r, 1e-3f, r.name); Assert.AreEqual(want.g, c.g, 1e-3f, r.name); Assert.AreEqual(want.b, c.b, 1e-3f, r.name);
            }
            if (gov) Assert.Greater(UnitModels.GovFlash.g, 0.6f, "gov flash is not pink");
        }

        [Test]
        public void DronePropsAreOnTheRigUnderTheirRotors()
        {
            var rig = Make(UnitId.RiotDrone);
            Assert.AreEqual(4, rig.Rotors.Length);
            Assert.AreEqual(4, rig.Props.Length);
            for (int i = 0; i < 4; i++) Assert.AreSame(rig.Rotors[i], rig.Props[i].parent, rig.Props[i].name);
        }

        [Test]
        public void WalkerGaitPairsAreDiagonal()
        {
            var rig = Make(UnitId.PoliceWalker);
            CollectionAssert.AreEqual(new[] { "LegFL", "LegFR", "LegRL", "LegRR" }, Array.ConvertAll(rig.Legs, t => t.name));
            CollectionAssert.AreEquivalent(new[] { "LegFL", "LegRR" }, Array.ConvertAll(rig.GaitA, t => t.name));
            CollectionAssert.AreEquivalent(new[] { "LegFR", "LegRL" }, Array.ConvertAll(rig.GaitB, t => t.name));
        }

        [Test]
        public void GovernmentGlowIsRedAndCrewHasNoGovernmentRed([ValueSource(nameof(All))] UnitId id)
        {
            var spec = UnitModels.Spec(id);
            foreach (var p in spec.pivots)
            {
                if (p.parts == null) continue;
                foreach (var part in p.parts)
                {
                    if (spec.side == "gov")
                    {
                        Assert.IsFalse(part.paint == "Pink" || part.paint == "Cyan", "gov unit painted " + part.paint);
                        if (part.glow) Assert.AreEqual("GovRed", part.paint, "gov glow is red");
                    }
                    else Assert.IsFalse(part.paint == "GovRed" || part.paint == "GovRedDeep" || part.paint == "GovAmber", "crew unit painted " + part.paint);
                }
            }
        }

        [Test]
        public void FileIdsAreKebabCase()
        {
            Assert.AreEqual("tim-o", UnitModels.FileId(UnitId.TimO));
            Assert.AreEqual("police-walker", UnitModels.FileId(UnitId.PoliceWalker));
            Assert.AreEqual("riot-drone", UnitModels.FileId(UnitId.RiotDrone));
        }
    }
}
