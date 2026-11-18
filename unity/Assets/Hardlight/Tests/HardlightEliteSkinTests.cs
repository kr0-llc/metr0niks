using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Elite walker's skin and the thinner enemy line (kr0 playtest 2026-11-12). View logic only; no rule.
    public class HardlightEliteSkinTests
    {
        static EnemyView Make(Transform parent, bool elite) =>
            EnemyView.Make(parent, new Enemy { Id = 1, Kind = EnemyKind.Walker, Elite = elite, R = 2.7f, H = 7.2f });

        // The skin hangs on whichever look is built: the primitive twin is built only on the first F1 (mob performance), so look it up by name.
        static Transform SkinOf(EnemyView v)
        {
            foreach (var t in v.GetComponentsInChildren<Transform>(true)) if (t.name == "elite skin") return t;
            return null;
        }

        static bool HasColor(EnemyView v, Color c)
        {
            foreach (var m in v.OwnedMaterials)
                if (m != null && m.HasProperty("_BaseColor") && Mathf.Approximately(m.GetColor("_BaseColor").r, c.r) && Mathf.Approximately(m.GetColor("_BaseColor").g, c.g)) return true;
            return false;
        }

        [Test]
        public void AnEliteWalkerUsesTheEliteMaterialSetAndThePlainWalkerDoesNot()
        {
            var root = new GameObject("t").transform;
            try
            {
                var elite = Make(root, true); var plain = Make(root, false);
                Assert.IsFalse(plain.HasEliteSkin); Assert.IsNull(plain.EliteBody);
                Assert.IsFalse(HasColor(plain, EliteSkin.Plate)); Assert.IsFalse(HasColor(plain, EliteSkin.Core));
                Assert.IsNull(SkinOf(plain));
                if (elite.EliteBody != null) return;   // ASSET-075: with its part meshes the Elite is its own body (HardlightEliteRigTests)
                Assert.IsTrue(elite.HasEliteSkin);
                Assert.IsTrue(HasColor(elite, EliteSkin.Plate), "dark State-red plates");
                Assert.IsTrue(HasColor(elite, EliteSkin.Core), "white-gold visor and core");
                Assert.IsNotNull(SkinOf(elite), "crest, shoulder slabs and edge lines");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        [Test]
        public void ElitePartsJoinTheActorMaskAsEnemies()
        {
            var root = new GameObject("t").transform;
            try
            {
                var elite = Make(root, true);
                // in the mask as enemies: EnemyLayer alone (the mask pass drew a part on both layers twice; the thinner line is the same)
                uint both = HlLook.ActorLayer | HlLook.EnemyLayer;
                foreach (var r in (SkinOf(elite) ?? elite.EliteBody.Rig.Root).GetComponentsInChildren<MeshRenderer>(true))
                    if (r.transform.parent.name != "tell")
                    Assert.AreEqual(HlLook.EnemyLayer, r.renderingLayerMask & both);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        [Test]
        public void TheEliteSkinKeepsGovernmentRedAndNoCrewColours()
        {
            Assert.IsTrue(HlPalette.IsGovernmentRed(EliteSkin.Plate));
            Assert.IsTrue(HlPalette.IsGovernmentRed(EliteSkin.Grade[1]) && HlPalette.IsGovernmentRed(EliteSkin.Grade[2]));
            Assert.IsFalse(HlPalette.IsGovernmentRed(EliteSkin.Core), "the core is not a red");
        }

        [Test]
        public void AnEnemyLineStaysAtOrUnderItsCapAtChaseDistance()
        {
            foreach (int h in new[] { 720, 1080, 1440, 2160 })
                foreach (float d in new[] { 20f, 30f, 45f, 60f, 120f })
                {
                    float cap = HlLook.ActorLinePx(HlLook.DefaultEnemyLine, h);
                    Assert.LessOrEqual(HlLook.EnemyLinePx(HlLook.DefaultEnemyLine, h, d), cap + 1e-4f);
                    Assert.Less(HlLook.EnemyLinePx(HlLook.DefaultEnemyLine, h, d), HlLook.ActorLinePx(6f, h), "thinner than a mech's line");
                }
            Assert.That(HlLook.DefaultEnemyLine, Is.LessThanOrEqualTo(3.5f));
            Assert.That(HlLook.EnemyLinePx(3.2f, 1080, 140f), Is.EqualTo(3.2f * HlLook.EnemyFarMul).Within(1e-4f), "it thins with distance");
        }
    }
}
