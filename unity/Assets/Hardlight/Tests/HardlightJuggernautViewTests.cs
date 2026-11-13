using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Part = Hardlight.Runtime.JuggernautBody.Part;

namespace Hardlight.Tests
{
    // The ASSET-048 Juggernaut and ASSET-049 tick drone meshes in their views (2026-11-13): the rig file's chain, the seat maths, the
    // GDD-D105 and GDD-D104 hooks on the new parts, and no garbage per frame. View logic only; nothing here touches a rule.
    public class HardlightJuggernautViewTests
    {
        bool before;
        Transform parent;
        [SetUp] public void Before() { before = TripoKit.Enabled; TripoKit.Set(true); parent = new GameObject("p").transform; }
        [TearDown]
        public void After()
        {
            // OnDestroy does not run in EditMode: unregister by hand
            foreach (var b in parent.GetComponentsInChildren<BossView>(true)) TripoKit.Unregister(b);
            foreach (var t in parent.GetComponentsInChildren<TickView>(true)) TripoKit.Unregister(t);
            foreach (var v in parent.GetComponentsInChildren<EnemyView>(true)) TripoKit.Unregister(v);
            Object.DestroyImmediate(parent.gameObject);
            TripoKit.Set(before);
        }

        static Enemy Boss() => new Enemy { Id = 7, Kind = EnemyKind.Boss, R = HlRoster.BossRadius, H = HlRoster.BossHeight, Phase = 1, Hp = 900, MaxHp = 900 };
        static Enemy Tick() => new Enemy { Id = 8, Kind = EnemyKind.Tick, R = HlRoster.TickRadius, H = HlRoster.TickHeight };

        BossView MakeBoss(Enemy e)
        {
            var v = EnemyView.Make(parent, e); v.Capture(e);
            var b = v.GetComponent<BossView>();
            b.Animate(0.02f, 0f);
            return b;
        }

        TickView MakeTick(Enemy e)
        {
            var v = EnemyView.Make(parent, e); v.Capture(e);
            var t = v.GetComponent<TickView>();
            t.Animate(0.02f, 0f);
            return t;
        }

        static readonly TripoPart[] NewParts = { TripoPart.JugTorso, TripoPart.JugUpperArm, TripoPart.JugForearm, TripoPart.JugSmallArm, TripoPart.JugThigh, TripoPart.JugShin, TripoPart.TickHull, TripoPart.TickLeg };

        // The node turn and scale the code copies must be the GLB's own scene nodes, or the rig's measured points miss the mesh.
        [Test]
        public void NodeYawAndScale_MatchTheImportedGlb()
        {
            foreach (var p in NewParts)
            {
                var name = TripoKit.Get(p).Name;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Hardlight/Art/Meshes/" + name + ".glb");
                Assert.That(prefab, Is.Not.Null, name);
                var mf = prefab.GetComponentInChildren<MeshFilter>(true);
                var glb = mf.transform.localToWorldMatrix;   // the prefab root is the GLB's -90 scene node, so both nodes count
                var ours = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, TripoKit.Yaw[(int)p], 0), Vector3.one * JuggernautBody.NodeScale(p));
                foreach (var pt in new[] { new Vector3(0.5f, 0, 0), new Vector3(0, 0.5f, 0), new Vector3(0, 0, 0.5f), new Vector3(0.3f, -0.2f, 0.4f) })
                    Assert.That((glb.MultiplyPoint3x4(pt) - ours.MultiplyPoint3x4(pt)).magnitude, Is.LessThan(0.003f), name + " at " + pt);
            }
        }

        [Test]
        public void Juggernaut_BuildsAllSixPartsOnTheRigsChain()
        {
            var b = MakeBoss(Boss());
            Assert.That(b.TripoShowing, Is.True);
            var j = b.Body;
            Assert.That(j, Is.Not.Null);
            var meshes = new System.Collections.Generic.HashSet<Mesh>();
            foreach (var r in j.Renderers) { Assert.That(r, Is.Not.Null); meshes.Add(r.GetComponent<MeshFilter>().sharedMesh); }
            Assert.That(meshes.Count, Is.EqualTo(6), "torso, super upper arm, super forearm, small arm, thigh, shin");
            Assert.That(j[Part.Torso].parent, Is.EqualTo(j.Body));
            Assert.That(j[Part.SuperUpperArm].parent, Is.EqualTo(j.Body));
            Assert.That(j[Part.SmallArm].parent, Is.EqualTo(j.Body));
            Assert.That(j[Part.SuperForearm].parent, Is.EqualTo(j[Part.SuperUpperArm]), "elbow");
            Assert.That(j[Part.ThighR].parent, Is.EqualTo(j.Root)); Assert.That(j[Part.ThighL].parent, Is.EqualTo(j.Root));
            Assert.That(j[Part.ShinR].parent, Is.EqualTo(j[Part.ThighR]), "right knee");
            Assert.That(j[Part.ShinL].parent, Is.EqualTo(j[Part.ThighL]), "left knee");
            foreach (var r in j.Renderers) { Assert.That(r.renderingLayerMask & Hardlight.Runtime.Feel.HlLook.ActorLayer, Is.Not.Zero, "the boss takes the mechs' 6 px actor line (mob perf plan H3, item 7)"); Assert.That(r.renderingLayerMask & Hardlight.Runtime.Feel.HlLook.EnemyLayer, Is.Zero, "and not the thin enemy line"); }
        }

        // Each ball centre (a pivot) sits on its parent's measured cup seat, both legs (the left mirrored).
        [Test]
        public void Juggernaut_BallsSitInTheirCups()
        {
            var j = MakeBoss(Boss()).Body;
            float tol = 0.02f * j.Root.lossyScale.x;   // 2 % of the torso height
            Vector3 Seat(Part p, Vector3 scenePoint) => j[p].Find("seat").TransformPoint(scenePoint);
            Assert.That((j[Part.SuperForearm].position - Seat(Part.SuperUpperArm, JuggernautBody.UpperArmElbowSeat)).magnitude, Is.LessThan(tol), "elbow");
            Assert.That((j[Part.ShinR].position - Seat(Part.ThighR, JuggernautBody.ThighKneeSeat)).magnitude, Is.LessThan(tol), "right knee");
            Assert.That((j[Part.ShinL].position - Seat(Part.ThighL, JuggernautBody.ThighKneeSeat)).magnitude, Is.LessThan(tol), "left knee");
        }

        [Test]
        public void Juggernaut_StandsOnItsSolesAtTheSimsHeight()
        {
            var e = Boss(); var j = MakeBoss(e).Body;
            var bb = j.Renderers[0].bounds;
            foreach (var r in j.Renderers) bb.Encapsulate(r.bounds);
            Assert.That(bb.min.y, Is.EqualTo(0f).Within(0.15f * e.H), "soles near the floor");
            Assert.That(bb.size.y, Is.EqualTo(e.H).Within(0.15f * e.H), "2.5 mech heights");
            Assert.That(e.H, Is.GreaterThan(2f * HlTune.MechHeight), "far bigger than a Krew mech");
        }

        [Test]
        public void Juggernaut_BlockFoldsTheSuperArm()
        {
            var e = Boss(); var b = MakeBoss(e); var arm = b.Body[Part.SuperUpperArm];
            var rest = arm.localRotation;
            e.State = EState.Block; e.Guard = false;                       // BlockTelling
            Assert.That(e.BlockTelling, Is.True);
            for (int i = 0; i < 100; i++) b.Animate(0.02f, i * 0.02f);
            Assert.That(b.BlockSpread, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(Quaternion.Angle(rest, arm.localRotation), Is.GreaterThan(30f), "the super-arm folds across the chest");
            e.Guard = true;                                                // Blocking
            Assert.That(e.Blocking, Is.True);
            b.Animate(0.02f, 2f);
            Assert.That(b.BlockSpread, Is.EqualTo(1f).Within(1e-3f), "it holds");
            e.State = EState.Hunt; e.Guard = false;
            for (int i = 0; i < 50; i++) b.Animate(0.02f, 3f + i * 0.02f);
            Assert.That(Quaternion.Angle(rest, arm.localRotation), Is.LessThan(5f), "and drops back");
        }

        [Test]
        public void Juggernaut_CoreGlowsWhileOpen()
        {
            var e = Boss(); var b = MakeBoss(e);
            float shut = CoreSize(b);
            e.Weak = 2f;
            Assert.That(e.CoreOpen, Is.True);
            for (int i = 0; i < 30; i++) b.Animate(0.02f, 0f);
            Assert.That(b.CoreGlow, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(CoreSize(b), Is.GreaterThan(shut * 2f));
        }

        static float CoreSize(BossView b)
        {
            foreach (Transform c in b.Body[Part.Torso]) if (c.name == "Sphere") return c.localScale.x;
            Assert.Fail("no core under the torso"); return 0f;
        }

        [Test]
        public void Juggernaut_SlamRaisesTheFist()
        {
            var e = Boss(); var b = MakeBoss(e);
            float low = b.Body.Fist().y;
            e.State = EState.Slam; e.Ax = 10; e.Az = 10;
            for (int i = 0; i < 60; i++) b.Animate(0.02f, 0f);
            Assert.That(b.SlamRaise, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(b.Body.Fist().y, Is.GreaterThan(low + 0.3f * e.H), "the fist goes up on the tell");
        }

        [Test]
        public void Juggernaut_F1FlipsToThePrimitives()
        {
            var b = MakeBoss(Boss());
            b.ApplyTripo(false);
            Assert.That(b.Body.Root.gameObject.activeSelf, Is.False);
            Assert.That(b.transform.Find("boss kit/prim").gameObject.activeSelf, Is.True);
            b.ApplyTripo(true);
            Assert.That(b.Body.Root.gameObject.activeSelf, Is.True);
        }

        [Test]
        public void Tick_BuildsHullAndSixLegs()
        {
            var t = MakeTick(Tick());
            Assert.That(t.TripoShowing, Is.True);
            Assert.That(t.Hull.GetComponent<MeshFilter>().sharedMesh, Is.EqualTo(TripoKit.Get(TripoPart.TickHull).Mesh));
            for (int i = 0; i < TickView.LegCount; i++)
                Assert.That(t.Leg(i).GetComponentInChildren<MeshFilter>().sharedMesh, Is.EqualTo(TripoKit.Get(TripoPart.TickLeg).Mesh), "leg " + i);
        }

        [Test]
        public void Tick_LegsSkitterWithSpeed()
        {
            var e = Tick(); var t = MakeTick(e);
            e.Vx = 4f;
            var a = t.Leg(0).localRotation;
            t.Animate(0.05f, 0f);
            Assert.That(Quaternion.Angle(a, t.Leg(0).localRotation), Is.GreaterThan(1f));
        }

        // GDD-D104: on a wall its back lies along the face's normal (the hull's up follows SurfaceNormal).
        [Test]
        public void Tick_ClimbingTurnsTheHullOntoTheWall()
        {
            var e = Tick(); var t = MakeTick(e);
            e.Climbing = true; e.Nx = 0; e.Nz = -1; e.Vy = 1f;   // the view faces +Z, into a wall whose face points back at it
            for (int i = 0; i < 20; i++) t.Animate(0.02f, 0f);
            Assert.That(t.Climbing, Is.True);
            Assert.That(Vector3.Dot(t.Hull.up, t.SurfaceNormal.normalized), Is.GreaterThan(0.95f));
            e.Climbing = false;
            for (int i = 0; i < 20; i++) t.Animate(0.02f, 0f);
            Assert.That(Vector3.Dot(t.Hull.up, Vector3.up), Is.GreaterThan(0.95f), "back on the floor");
        }

        [Test]
        public void Views_AllocateNothingPerFrame()
        {
            var eb = Boss(); var b = MakeBoss(eb);
            var et = Tick(); var t = MakeTick(et);
            eb.Vx = 2f; eb.State = EState.Slam; et.Climbing = true; et.Nz = -1; et.Vy = 1f;
            for (int i = 0; i < 10; i++) { b.Animate(0.02f, i * 0.02f); t.Animate(0.02f, i * 0.02f); }   // warm up (the phase log, first poses)
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) { b.Animate(0.02f, i * 0.02f); t.Animate(0.02f, i * 0.02f); }
            Assert.That(System.GC.GetAllocatedBytesForCurrentThread() - before, Is.EqualTo(0));
        }
    }
}
