using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Undercity pass C, the whole-building view (tech-artist; BOARD "Undercity pass C: plan"): every baked shape has its mesh, the mesh sits
    // in its lot's rect within 1 m for every rot (the data contract), no face is drawn red, damage drops exactly that chunk's buckets, and
    // the layer adds no material. View only.
    public class HardlightUndercityKitViewTests
    {
        [SetUp] public void Up() { LookProfile.SetAll(true); UndercityKitView.ClearCache(); }
        [TearDown] public void Down() { LookProfile.SetAll(true); }

        static UcLot LotFor(UcKitShape s, int rot)
        {
            int w = (rot & 1) == 0 ? s.W : s.D, d = (rot & 1) == 0 ? s.D : s.W;
            return new UcLot { Kind = UcLotKind.Kit, Shape = s.Id, Rot = rot, X = 96, Z = 96, W = w, D = d, KX = 100, KZ = 100, KW = w, KD = d, Y = 0 };
        }

        [Test]
        public void EveryShape_HasItsMesh_Readable()
        {
            foreach (var s in UcKitShapes.All)
            {
                var m = UndercityKitView.MeshOf(s);
                Assert.That(m, Is.Not.Null, s.Mesh + " is not in HlMeshRefs (Rebuild Mesh Refs)");
                Assert.That(m.isReadable, s.Mesh);
            }
        }

        [Test]
        public void MeshBounds_SitInTheLotRect_WithinOneMetre_ForEveryRot()
        {
            foreach (var s in UcKitShapes.All)
            {
                var m = UndercityKitView.MeshOf(s); if (m == null) continue;
                var b = m.bounds;
                for (int r = 0; r < 4; r++)
                {
                    var l = LotFor(s, r); var o = UndercityKitView.Origin(l); var q = UndercityKitView.Yaw(l);
                    Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity;
                    for (int c = 0; c < 8; c++)
                    {
                        var p = o + q * new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z);
                        lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                    }
                    string at = s.Mesh + " rot " + r;
                    Assert.That(lo.x, Is.GreaterThanOrEqualTo(l.KX - 1f), at); Assert.That(hi.x, Is.LessThanOrEqualTo(l.KX + l.KW + 1f), at);
                    Assert.That(lo.z, Is.GreaterThanOrEqualTo(l.KZ - 1f), at); Assert.That(hi.z, Is.LessThanOrEqualTo(l.KZ + l.KD + 1f), at);
                    Assert.That(lo.y, Is.EqualTo(1f + l.Y).Within(1f), at); Assert.That(hi.y, Is.LessThanOrEqualTo(1f + l.Y + s.H + 1f), at);
                }
            }
        }

        [Test]
        public void NoFace_IsDrawnRed()
        {
            foreach (var s in UcKitShapes.All)
            {
                var m = UndercityKitView.MeshOf(s); if (m == null) continue;
                foreach (var c in m.colors) Assert.That(UndercityHousingView.IsRed(UndercityKitView.Colour(c).gamma), Is.False, s.Mesh);
            }
        }

        [Test]
        public void Whole_IsFalse_FromTheFirstHit()
        {
            var c = new Chunk { Id = 2, Hp = 100f, MaxHp = 100f, State = ChunkState.Standing };
            Assert.That(UndercityKitView.Whole(c), Is.True);
            c.Hp = 99.9f; Assert.That(UndercityKitView.Whole(c), Is.False);
            c.Hp = 100f; c.State = ChunkState.Falling; Assert.That(UndercityKitView.Whole(c), Is.False);
        }

        static void Call(HlDressing dr, string name) => typeof(HlDressing).GetMethod(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(dr, null);

        static int Materials(GameObject go)
        {
            var set = new HashSet<Material>();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m) set.Add(m);
            return set.Count;
        }

        [Test]
        public void Damage_DropsExactlyThatChunksBuckets_AndAddsNoMaterial()
        {
            var d = new District(4, new List<HlEvent>());
            Assume.That(d.Level.Under != null && d.Level.Under.Kit, "no kit lots in this build's Undercity");
            LookProfile.Set("ucbldg", false);
            var off = new GameObject("dressing off"); var dOff = off.AddComponent<HlDressing>(); dOff.Build(d, 4);
            LookProfile.Set("ucbldg", true);
            var on = new GameObject("dressing on"); var dr = on.AddComponent<HlDressing>(); dr.Build(d, 4);
            try
            {
                Assert.That(dr.KitBuildings, Is.GreaterThan(0));
                Assert.That(Materials(on), Is.LessThanOrEqualTo(Materials(off)), "+0 materials");
                var b0 = dr.KitBuckets[0]; int other = -1;
                foreach (var b in dr.KitBuckets) if (b.Chunk != b0.Chunk) { other = b.Chunk; break; }
                Assert.That(dr.KitBucketsShown(b0.Chunk), Is.GreaterThan(0));
                var ch = d.Chunks[b0.Chunk]; float hp = ch.Hp;
                ch.Hp = ch.MaxHp * 0.9f;
                Call(dr, "KitPoll");
                Assert.That(dr.KitBucketsShown(b0.Chunk), Is.EqualTo(0));
                if (other > 0) Assert.That(dr.KitBucketsShown(other), Is.GreaterThan(0));
                ch.Hp = hp;
            }
            finally { Object.DestroyImmediate(on); Object.DestroyImmediate(off); }
        }
    }
}
