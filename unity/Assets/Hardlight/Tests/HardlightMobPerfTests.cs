using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Tests
{
    // Mob performance (plan "Mob performance: plan", research/2026-11-13-mob-performance.md). Views only: nothing here touches a rule, and the
    // goldens in HardlightGoldenHashTests stay as they are. One rule per test.
    public class HardlightMobPerfTests
    {
        bool tripoBefore; Transform parent;
        [SetUp] public void Before() { tripoBefore = TripoKit.Enabled; TripoKit.Set(true); parent = new GameObject("p").transform; }
        [TearDown]
        public void After()
        {
            // OnDestroy does not run in EditMode: unregister by hand
            foreach (var v in parent.GetComponentsInChildren<EnemyView>(true)) TripoKit.Unregister(v);
            foreach (var t in parent.GetComponentsInChildren<TickView>(true)) TripoKit.Unregister(t);
            foreach (var b in parent.GetComponentsInChildren<BossView>(true)) TripoKit.Unregister(b);
            Object.DestroyImmediate(parent.gameObject);
            TripoKit.Set(tripoBefore);
        }

        static Enemy Of(EnemyKind kind, int id = 1, bool elite = false)
        {
            switch (kind)
            {
                case EnemyKind.Drone: return new Enemy { Id = id, Kind = kind, R = HlTune.DroneRadius, H = 2f };
                case EnemyKind.Sniper: return new Enemy { Id = id, Kind = kind, R = HlRoster.SniperRadius, H = HlRoster.SniperHeight };
                case EnemyKind.Tick: return new Enemy { Id = id, Kind = kind, R = HlRoster.TickRadius, H = HlRoster.TickHeight };
                case EnemyKind.Bulwark: return new Enemy { Id = id, Kind = kind, R = 2.7f, H = 7.2f };
                case EnemyKind.Boss: return new Enemy { Id = id, Kind = kind, R = HlRoster.BossRadius, H = HlRoster.BossHeight, Phase = 1, Hp = 900, MaxHp = 900 };
                default: return new Enemy { Id = id, Kind = EnemyKind.Walker, Elite = elite, R = HlTune.WalkerRadius * (elite ? HlTune.EliteSize : 1f), H = HlTune.WalkerHeight * (elite ? HlTune.EliteSize : 1f) };
            }
        }

        EnemyView Make(EnemyKind kind, bool elite = false)
        {
            var e = Of(kind, 1, elite);
            var v = EnemyView.Make(parent, e); v.Capture(e);
            return v;
        }

        static bool HasBlock(Renderer r) => r.HasPropertyBlock();

        // ---- 1. the _Flash block

        [Test]
        public void AHitAppliesTheFlashBlockOnceAndRestClearsIt()
        {
            var v = Make(EnemyKind.Walker); var e = v.Last;
            v.Render(0f);                                   // the first frame writes the (empty) state once
            int n0 = EnemyView.BlockAppliesForTests;
            e.Flash = 0.12f; v.Render(0f);
            Assert.AreEqual(1, EnemyView.BlockAppliesForTests - n0, "one apply for the hit");
            int shown = 0;
            foreach (var r in v.GetComponentsInChildren<Renderer>())
                if ((r is MeshRenderer) && r.gameObject.activeInHierarchy) { shown++; Assert.IsTrue(HasBlock(r), r.name); var b = new MaterialPropertyBlock(); r.GetPropertyBlock(b); Assert.AreEqual(0.8f, b.GetFloat("_Flash"), 1e-4f); }
            Assert.Greater(shown, 0);
            e.Flash = 0f; v.Render(0f);
            Assert.AreEqual(2, EnemyView.BlockAppliesForTests - n0, "one more to clear it");
            foreach (var r in v.GetComponentsInChildren<MeshRenderer>()) Assert.IsFalse(HasBlock(r), "cleared to null at rest so the SRP Batcher batches it: " + r.name);
        }

        [Test]
        public void TwoIdleFramesApplyNothing()
        {
            var v = Make(EnemyKind.Drone);
            v.Render(0f);
            int n0 = EnemyView.BlockAppliesForTests;
            v.Render(0f); v.Render(0.5f);
            Assert.AreEqual(0, EnemyView.BlockAppliesForTests - n0);
        }

        [Test]
        public void ARepeatedFlashValueIsNotWrittenAgain()
        {
            var v = Make(EnemyKind.Walker); var e = v.Last;
            e.Flash = 0.06f; v.Render(0f);
            int n0 = EnemyView.BlockAppliesForTests;
            v.Render(0f); v.Render(0f);
            Assert.AreEqual(0, EnemyView.BlockAppliesForTests - n0);
        }

        [Test]
        public void AHiddenTwinNeverReceivesABlock()
        {
            Assume.That(TripoKit.Available(TripoPart.Walker), "needs the Tripo walker mesh");
            var v = Make(EnemyKind.Walker); var e = v.Last;
            Assert.IsNull(v.transform.Find("scale"), "the primitive twin is not built while Tripo shows");
            TripoKit.Set(false); TripoKit.Set(true);        // F1 and back: the twin is built now and hidden
            var twin = v.transform.Find("scale");
            Assert.IsNotNull(twin); Assert.IsFalse(twin.gameObject.activeSelf);
            e.Flash = 0.12f; v.Render(0f);
            foreach (var r in twin.GetComponentsInChildren<MeshRenderer>(true)) Assert.IsFalse(HasBlock(r), "hidden " + r.name);
            int shown = 0;
            foreach (var r in v.transform.Find("tripo").GetComponentsInChildren<MeshRenderer>()) { shown++; Assert.IsTrue(HasBlock(r), r.name); }
            Assert.Greater(shown, 0);
        }

        [Test]
        public void AShutOffEnemysBlockCarriesBothTheOffValuesAndTheFlash()
        {
            var v = Make(EnemyKind.Walker); var e = v.Last;
            e.Off = 1f; e.Flash = 0.12f; v.Render(0f);
            MeshRenderer any = null;
            foreach (var r in v.GetComponentsInChildren<MeshRenderer>()) if (r.gameObject.activeInHierarchy) { any = r; break; }
            Assert.IsNotNull(any);
            var b = new MaterialPropertyBlock(); any.GetPropertyBlock(b);
            Assert.AreEqual(0.8f, b.GetFloat("_Flash"), 1e-4f);
            Assert.AreEqual(0.1f, b.GetFloat("_MapSaturation"), 1e-4f);
            Assert.AreEqual(0f, b.GetColor("_EmissionColor").maxColorComponent, 1e-4f);
            e.Flash = 0f; e.Off = 0f; v.Render(0f);
            Assert.IsFalse(HasBlock(any), "back on: the block is cleared");
        }

        // ---- 2. the actor mask

        static void AssertEnemyMask(Renderer r, string what)
        {
            Assert.AreEqual(HlLook.EnemyLayer, r.renderingLayerMask & HlLook.EnemyLayer, "EnemyLayer " + what);
            Assert.AreEqual(0u, r.renderingLayerMask & HlLook.ActorLayer, "no ActorLayer " + what);
        }

        [TestCase(EnemyKind.Walker, false)]
        [TestCase(EnemyKind.Walker, true)]
        [TestCase(EnemyKind.Drone, false)]
        [TestCase(EnemyKind.Sniper, false)]
        [TestCase(EnemyKind.Tick, false)]
        [TestCase(EnemyKind.Bulwark, false)]
        [TestCase(EnemyKind.Boss, false)]
        public void EveryMeshOfAnEnemyIsOnTheEnemyLayerAlone(EnemyKind kind, bool elite)
        {
            var v = Make(kind, elite);
            int n = 0;
            foreach (var r in v.GetComponentsInChildren<Renderer>(true))
            {
                if (r is LineRenderer || r.transform.parent.name == "tell") { Assert.AreEqual(0u, r.renderingLayerMask & (HlLook.ActorLayer | HlLook.EnemyLayer), "tell and mark lines carry neither: " + r.name); continue; }
                n++;
                if (kind == EnemyKind.Boss)   // the Juggernaut boss takes the mechs' 6 px line: ActorLayer, no EnemyLayer
                {
                    Assert.AreEqual(HlLook.ActorLayer, r.renderingLayerMask & HlLook.ActorLayer, "boss ActorLayer " + r.name);
                    Assert.AreEqual(0u, r.renderingLayerMask & HlLook.EnemyLayer, "boss no EnemyLayer " + r.name);
                }
                else AssertEnemyMask(r, kind + " " + r.name);
            }
            Assert.Greater(n, 0);
        }

        [Test]
        public void TheCarrierCrateIsOnTheEnemyLayerAlone()
        {
            var v = Make(EnemyKind.Walker, true);
            v.SetCarrier(v.Last, true);
            Transform crate = null;   // ASSET-075: the Riot Captain carries it on its base's back, deeper in the view
            foreach (var t in v.GetComponentsInChildren<Transform>(true)) if (t.name == "carried crate") crate = t;
            Assert.IsNotNull(crate);
            foreach (var r in crate.GetComponentsInChildren<MeshRenderer>(true)) AssertEnemyMask(r, "crate " + r.name);
        }

        [Test]
        public void ATripoMountMarkedAsAnEnemyIsOnTheEnemyLayerAndAMechsKeepsTheActorLayer()
        {
            var m = new Mesh { vertices = new[] { Vector3.zero, Vector3.one, Vector3.right } };
            m.RecalculateBounds();
            try
            {
                var mat = new Material(Shader.Find("Hidden/InternalErrorShader"));
                var asset = new TripoAsset { Name = "breaker-leg", Mesh = m };
                var mech = TripoKit.Mount(parent, asset, 0f, 1f, Vector3.zero, Vector3.zero, mat, "mech").GetComponent<MeshRenderer>();
                var foe = TripoKit.Mount(parent, asset, 0f, 1f, Vector3.zero, Vector3.zero, mat, "foe", enemy: true).GetComponent<MeshRenderer>();
                Assert.AreEqual(HlLook.ActorLayer, mech.renderingLayerMask & HlLook.ActorLayer, "a mech keeps ActorLayer");
                Assert.AreEqual(0u, mech.renderingLayerMask & HlLook.EnemyLayer);
                AssertEnemyMask(foe, "enemy mount");
            }
            finally { Object.DestroyImmediate(m); }
        }

        // ---- 3. spawn cost: the pool, the shared materials, the live-id set

        static int Count<T>() where T : Object => Resources.FindObjectsOfTypeAll<T>().Length;

        [TestCase(EnemyKind.Walker)]
        [TestCase(EnemyKind.Drone)]
        [TestCase(EnemyKind.Sniper)]
        public void AWarmKindSpawnsWithoutCreatingAMaterialOrAMesh(EnemyKind kind)
        {
            var pool = new EnemyViewPool();
            var t = Of(kind, 0);
            pool.Warm(parent, t, 2);
            Assert.AreEqual(2, pool.ParkedOf(kind, false, t.H, t.R));
            int mats = Count<Material>(), meshes = Count<Mesh>();
            var a = pool.Take(parent, Of(kind, 11)); var b = pool.Take(parent, Of(kind, 12));
            Assert.AreEqual(mats, Count<Material>(), "no new Material"); Assert.AreEqual(meshes, Count<Mesh>(), "no new Mesh");
            Assert.AreEqual(0, pool.ParkedOf(kind, false, t.H, t.R));
            Assert.AreEqual(11, a.Id); Assert.AreEqual(12, b.Id);
        }

        [Test]
        public void AParkedViewIsReusedWithItsIdFlashAndOffStateReset()
        {
            var pool = new EnemyViewPool();
            var e1 = Of(EnemyKind.Walker, 5);
            var v = pool.Take(parent, e1); v.Capture(e1);
            e1.Flash = 0.12f; e1.Off = 1f; v.Render(0f);
            Assert.IsTrue(pool.Park(v)); Assert.IsFalse(v.gameObject.activeSelf, "parked views are hidden");
            var e2 = Of(EnemyKind.Walker, 6);
            var w = pool.Take(parent, e2);
            Assert.AreSame(v, w); Assert.AreEqual(6, w.Id); Assert.IsNull(w.Last); Assert.IsTrue(w.gameObject.activeSelf);
            w.Capture(e2); w.Render(0f);                    // a calm new enemy: no flash, not off
            foreach (var r in w.GetComponentsInChildren<MeshRenderer>()) Assert.IsFalse(HasBlock(r), "stale block on " + r.name);
        }

        [Test]
        public void TicksAndTheBossAreNotPooled()
        {
            var pool = new EnemyViewPool();
            foreach (var k in new[] { EnemyKind.Tick, EnemyKind.Bulwark, EnemyKind.Boss })
            {
                var v = Make(k);
                Assert.IsFalse(pool.Park(v), k.ToString());
            }
        }

        [Test]
        public void RegisteringATripoViewTwiceRegistersItOnce()
        {
            var v = new FakeView(); int n = TripoKit.ViewCount;
            TripoKit.Register(v); TripoKit.Register(v);
            Assert.AreEqual(n + 1, TripoKit.ViewCount);
            TripoKit.Unregister(v); TripoKit.Unregister(v);
            Assert.AreEqual(n, TripoKit.ViewCount);
        }
        sealed class FakeView : ITripoView { public void ApplyTripo(bool on) { } }

        [Test]
        public void AnEnemyColourIsOneSharedMaterialNotACopyPerView()
        {
            var a = Make(EnemyKind.Walker); var b = Make(EnemyKind.Walker);
            Assert.AreEqual(a.OwnedMaterials.Count, b.OwnedMaterials.Count);
            for (int i = 0; i < a.OwnedMaterials.Count; i++) Assert.AreSame(a.OwnedMaterials[i], b.OwnedMaterials[i], "material " + i);
        }

        [Test]
        public void CaptureWith300EnemiesChecksEachViewOnceSpreadsTheBuildsAndPoolsTheOnesThatLeave()
        {
            var raid = new Raid(4242, 1, true, 4242, null, null, 3);
            var go = new GameObject("actors"); go.transform.SetParent(parent, false);
            var actors = go.AddComponent<ActorViews>();
            try
            {
                actors.Init(raid);
                for (int i = 0; i < 300; i++) raid.SpawnAt(i % 3 == 0 ? EnemyKind.Drone : EnemyKind.Walker, false, raid.Mechs[0].X + 30f + (i % 30) * 4f, raid.Mechs[0].Z + 30f + (i / 30) * 4f);
                int views = 0, captures = 0;
                while (views < raid.Enemies.Count && captures < 200)
                {
                    int before = ActorViews.CaptureScansForTests;
                    actors.Capture(); captures++;
                    views = 0; foreach (var _ in actors.EnemyViews) views++;
                    Assert.AreEqual(views, ActorViews.CaptureScansForTests - before, "one check per view, not one pass over the enemies per view");
                }
                Assert.AreEqual(raid.Enemies.Count, views, "every enemy got its view");
                Assert.Greater(captures, 1, "views built from scratch are spread over several ticks (at most " + ActorViews.BuildsPerCapture + " each)");
                raid.ClearEnemies();
                actors.Capture();
                views = 0; foreach (var _ in actors.EnemyViews) views++;
                Assert.AreEqual(0, views, "the views of removed enemies are gone");
                Assert.Greater(actors.Pool.Parked, 0, "and parked for the next wave");
            }
            finally { foreach (var v in go.GetComponentsInChildren<EnemyView>(true)) TripoKit.Unregister(v); }
        }

        // ---- 4. shadows

        [Test]
        public void DroneAndTickRenderersAllCastNoShadow()
        {
            foreach (var kind in new[] { EnemyKind.Drone, EnemyKind.Tick })
            {
                var v = Make(kind); int n = 0;
                foreach (var r in v.GetComponentsInChildren<Renderer>(true))
                    if (r is MeshRenderer || r is SkinnedMeshRenderer) { n++; Assert.AreEqual(ShadowCastingMode.Off, r.shadowCastingMode, kind + " " + r.name); }
                Assert.Greater(n, 0);
            }
        }

        [Test]
        public void AWalkersBodyCastsAShadowAndItsSmallPartsDoNot()
        {
            var v = Make(EnemyKind.Walker);
            MeshRenderer biggest = null; float size = 0f;
            foreach (var mf in v.GetComponentsInChildren<MeshFilter>(true))
            {
                var ext = Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.lossyScale);
                float big = Mathf.Max(ext.x, Mathf.Max(ext.y, ext.z));
                var r = mf.GetComponent<MeshRenderer>();
                if (big < EnemyView.ShadowMinSize) Assert.AreEqual(ShadowCastingMode.Off, r.shadowCastingMode, "small part " + r.name);
                if (big > size) { size = big; biggest = r; }
            }
            Assert.IsNotNull(biggest); Assert.AreEqual(ShadowCastingMode.On, biggest.shadowCastingMode, "the body " + biggest.name);
        }

        [Test]
        public void ATripoMountCastsAShadowByDefaultAsMechsAndPropsDo()
        {
            var m = new Mesh { vertices = new[] { Vector3.zero, Vector3.one, Vector3.right } };
            m.RecalculateBounds();
            try
            {
                var mat = new Material(Shader.Find("Hidden/InternalErrorShader"));
                var def = TripoKit.Mount(parent, new TripoAsset { Name = "breaker-leg", Mesh = m }, 0f, 1f, Vector3.zero, Vector3.zero, mat, "a").GetComponent<MeshRenderer>();
                var off = TripoKit.Mount(parent, new TripoAsset { Name = "breaker-leg", Mesh = m }, 0f, 1f, Vector3.zero, Vector3.zero, mat, "b", shadows: ShadowCastingMode.Off).GetComponent<MeshRenderer>();
                Assert.AreEqual(ShadowCastingMode.On, def.shadowCastingMode); Assert.AreEqual(ShadowCastingMode.Off, off.shadowCastingMode);
            }
            finally { Object.DestroyImmediate(m); }
        }

        // ---- 5. the sniper bake

        [Test]
        public void ASniperIsFourteenBakedMeshesOnItsPivotsNotFiftyFourPrimitives()
        {
            var v = Make(EnemyKind.Sniper);
            Assert.AreEqual(0, v.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length);
            var meshes = v.GetComponentsInChildren<MeshRenderer>(true);
            Assert.AreEqual(SniperBake.BoneCount, meshes.Length, "one per rigid pivot");
            foreach (var r in meshes)
            {
                Assert.AreEqual("baked", r.name);
                Assert.AreEqual(r.sharedMaterials.Length, r.GetComponent<MeshFilter>().sharedMesh.subMeshCount, "a submesh per material on " + r.transform.parent.name);
            }
            int lines = 0; foreach (var r in v.GetComponentsInChildren<LineRenderer>(true)) if (r.name != "mark") lines++;
            Assert.AreEqual(3, lines, "the beam, the dot and the perch ping column (kr0 report d5f062a6)");
        }

        [Test]
        public void TheBakeIsBuiltOnceAndSharedBySnipers()
        {
            var a = Make(EnemyKind.Sniper);
            int bakes = SniperBake.BakesForTests; int meshes = Count<Mesh>();
            var b = Make(EnemyKind.Sniper);
            Assert.AreEqual(bakes, SniperBake.BakesForTests); Assert.AreEqual(meshes, Count<Mesh>(), "no new Mesh for the second sniper");
            Assert.AreSame(a.GetComponentInChildren<MeshFilter>(true).sharedMesh, b.GetComponentInChildren<MeshFilter>(true).sharedMesh);
        }

        [Test]
        public void TheBeamAndRingStillShowWhileWindingAndNotAtRest()
        {
            var v = Make(EnemyKind.Sniper); var e = v.Last; var sv = v.GetComponent<SniperView>();
            sv.Pose();
            Assert.IsFalse(sv.BeamShown); Assert.IsFalse(sv.DotShown);
            e.Wind = HlRoster.SniperWind; e.Ax = 10f; e.Ay = 1f; e.Az = 30f;
            sv.Pose();
            Assert.IsTrue(sv.BeamShown); Assert.IsTrue(sv.DotShown);
        }

        [Test]
        public void ThePosedPivotsStillMoveTheBakedSniper()
        {
            var v = Make(EnemyKind.Sniper); var sv = v.GetComponent<SniperView>();
            sv.Pose();
            Transform hips = null; foreach (var t in v.GetComponentsInChildren<Transform>(true)) if (t.name == "hips") hips = t;
            Assert.IsNotNull(hips); Assert.AreEqual(SniperView.HipY, hips.localPosition.y, 0.01f);
            Assert.Greater(hips.GetComponentsInChildren<MeshRenderer>(true).Length, 1, "the upper body hangs from the hips pivot");
            v.Last.State = EState.Jump; v.Last.Crouch = 0.4f;
            for (int i = 0; i < 10; i++) sv.Pose();
            Assert.LessOrEqual(hips.localPosition.y, SniperView.HipY, "the crouch sinks the hips, as before the bake");
        }

        // ---- round 2

        [Test]
        public void ALandedEnemyPastTheBuildCapStillGetsItsViewThisTick()
        {
            var raid = new Raid(4242, 1, true, 4242, null, null, 3);
            var go = new GameObject("actors"); go.transform.SetParent(parent, false);
            var actors = go.AddComponent<ActorViews>();
            try
            {
                actors.Init(raid);
                var m = raid.Mechs[0];
                for (int i = 0; i < 10; i++) raid.SpawnAt(EnemyKind.Tick, false, m.X + 30f + i * 3f, m.Z + 30f);
                var sniper = raid.SpawnAt(EnemyKind.Sniper, false, m.X + 40f, m.Z + 60f);
                foreach (var e in raid.Enemies) e.Dropping = false;      // all landed
                for (int i = 0; i < 4; i++) raid.SpawnAt(EnemyKind.Sniper, false, m.X + 50f + i * 3f, m.Z + 60f);   // more snipers than the pool holds
                foreach (var e in raid.Enemies) e.Dropping = false;
                actors.Capture();
                int views = 0; EnemyView sv = null; foreach (var v in actors.EnemyViews) { views++; if (v.Id == sniper.Id) sv = v; }
                Assert.AreEqual(raid.Enemies.Count, views, "every landed enemy has a view after one Capture, cap or not");
                Assert.IsNotNull(sv); sv.Capture(sniper); sniper.Wind = HlRoster.SniperWind; sniper.Ax = m.X; sniper.Az = m.Z; sniper.Ay = m.Y;
                var sniperView = sv.GetComponent<SniperView>(); sniperView.Pose();
                Assert.IsTrue(sniperView.BeamShown && sniperView.DotShown, "its beam and dot exist");
            }
            finally { foreach (var v in go.GetComponentsInChildren<EnemyView>(true)) TripoKit.Unregister(v); }
        }

        [Test]
        public void AnEnemyStillDroppingPastTheCapWaitsForALaterTick()
        {
            var raid = new Raid(4242, 1, true, 4242, null, null, 3);
            var go = new GameObject("actors"); go.transform.SetParent(parent, false);
            var actors = go.AddComponent<ActorViews>();
            try
            {
                actors.Init(raid);
                for (int i = 0; i < 20; i++) raid.SpawnAt(EnemyKind.Tick, false, raid.Mechs[0].X + 30f + i * 3f, raid.Mechs[0].Z + 30f);   // dropping, never pooled
                actors.Capture();
                int views = 0; foreach (var _ in actors.EnemyViews) views++;
                Assert.AreEqual(ActorViews.BuildsPerCapture, views);
            }
            finally { foreach (var v in go.GetComponentsInChildren<EnemyView>(true)) TripoKit.Unregister(v); }
        }

        [Test]
        public void AfterTheSharedMaterialsAreResetANewViewMakesItsOwnCanon()
        {
            Assume.That(TripoKit.Available(TripoPart.Walker));
            var a = Make(EnemyKind.Walker);
            Material Tripo(EnemyView v) { foreach (var m in v.OwnedMaterials) if (m.name.StartsWith("tripo ")) return m; return null; }
            var before = Tripo(a); Assert.IsNotNull(before);
            EnemyView.ResetShared();
            var b = Make(EnemyKind.Walker);
            Assert.AreNotSame(before, Tripo(b), "a new raid regrades its own materials; the old canon is not reused");
            TripoKit.RegisterShared(Tripo(b));   // the single hook; safe to call with no grade sets
        }

        [Test]
        public void ApplyTripoFalseBuildsTheTwinItselfSoNothingIsLeftInvisible()
        {
            Assume.That(TripoKit.Available(TripoPart.Walker));
            var v = Make(EnemyKind.Walker);
            Assert.IsNull(v.transform.Find("scale"));
            v.ApplyTripo(false);
            var twin = v.transform.Find("scale");
            Assert.IsNotNull(twin); Assert.IsTrue(twin.gameObject.activeSelf); Assert.IsFalse(v.transform.Find("tripo").gameObject.activeSelf);
            foreach (var r in twin.GetComponentsInChildren<MeshRenderer>(true)) if (r.transform.parent.name != "tell") AssertEnemyMask(r, "twin " + r.name);
        }

        [Test]
        public void AParkedWalkerComesBackUprightUnmarkedAndWithoutItsCrate()
        {
            var pool = new EnemyViewPool();
            var e1 = Of(EnemyKind.Walker, 5);
            var v = pool.Take(parent, e1); v.Capture(e1);
            e1.Stag = 1f; e1.Marked = true; e1.Off = 1f; e1.State = EState.Tell;
            v.SetCarrier(e1, true); v.Render(0f);
            Assert.IsNotNull(v.transform.Find("mark")); Assert.IsTrue(v.transform.Find("mark").gameObject.activeSelf);
            Assert.IsTrue(pool.Park(v));
            var e2 = Of(EnemyKind.Walker, 6);
            var w = pool.Take(parent, e2);
            Assert.IsFalse(w.transform.Find("mark").gameObject.activeSelf, "no mark");
            var crate = w.transform.Find("carried crate"); Assert.IsTrue(crate == null || !crate.gameObject.activeSelf, "no crate");
            w.Capture(e2); w.Render(0f);
            var body = w.transform.Find("tripo/Body");
            if (body != null) Assert.Less(Quaternion.Angle(body.localRotation, Quaternion.identity), 1f, "no stagger tilt left over");
            Assert.IsFalse(w.transform.Find("mark").gameObject.activeSelf);
        }

        [Test]
        public void AParkedSniperThatWasWindingUpComesBackWithNoBeamOrRing()
        {
            var pool = new EnemyViewPool();
            var e1 = Of(EnemyKind.Sniper, 5);
            var v = pool.Take(parent, e1); v.Capture(e1);
            e1.Wind = HlRoster.SniperWind; e1.Ax = 10f; e1.Az = 30f;
            var sv = v.GetComponent<SniperView>(); sv.Pose();
            Assert.IsTrue(sv.BeamShown && sv.DotShown);
            Assert.IsTrue(pool.Park(v));
            var w = pool.Take(parent, Of(EnemyKind.Sniper, 6));
            var sw = w.GetComponent<SniperView>();
            Assert.IsFalse(sw.BeamShown); Assert.IsFalse(sw.DotShown);
        }

        [Test]
        public void ThePoolHoldsAtMostMaxBinsKinds()
        {
            var pool = new EnemyViewPool();
            for (int i = 0; i < EnemyViewPool.MaxBins + 3; i++)
            {
                var e = Of(EnemyKind.Walker, 100 + i); e.H += i * 0.01f;
                var v = EnemyView.Make(parent, e); v.Capture(e);
                if (i < EnemyViewPool.MaxBins) Assert.IsTrue(pool.Park(v), "bin " + i); else Assert.IsFalse(pool.Park(v), "past the cap " + i);
            }
        }

        [Test]
        public void AWalkersLegsKeepTheirShadowsAtTheirRealScale()
        {
            Assume.That(TripoKit.Available(TripoPart.WalkerLeg));
            var v = Make(EnemyKind.Walker); int legs = 0;
            foreach (var r in v.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name == "tripo walker leg") { legs++; Assert.AreEqual(ShadowCastingMode.On, r.shadowCastingMode, "a leg keeps the contact shadow"); }
            Assert.AreEqual(4, legs);
        }

        // ---- ambience merge: the shared and pooled Tripo materials stay on the grade sets

        static Material TripoMat(EnemyView v, string part) { foreach (var m in v.OwnedMaterials) if (m != null && m.name == "tripo " + part) return m; return null; }
        static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.01f;

        [Test]
        public void APrewarmedPooledWalkerIsRegradedByAStateSkinToggle()
        {
            Assume.That(TripoKit.Available(TripoPart.WalkerBody));
            Hardlight.Runtime.Dressing.LookProfile.SetAll(true); Hardlight.Runtime.Dressing.LookProfile.SetStateFleet(1);
            try
            {
                TripoKit.ResetGrade(); EnemyView.ResetShared();      // what ActorViews.Init does at a raid start
                var pool = new EnemyViewPool(); var t = Of(EnemyKind.Walker, 0);
                pool.Warm(parent, t, 2);
                var v = pool.Take(parent, Of(EnemyKind.Walker, 9));
                var hull = TripoMat(v, "walker-body"); Assert.IsNotNull(hull);
                Assert.Greater(TripoKit.GradedCount, 0, "the shared hull material is on the graded set after a reset");
                Assert.IsTrue(Near(hull.GetColor("_GradeDark"), TripoKit.GovGrade[0]), "State skin ramp");
                Hardlight.Runtime.Dressing.LookProfile.SetAll(false); TripoKit.RegradeGov();
                Assert.IsTrue(Near(hull.GetColor("_GradeDark"), TripoKit.GovGradeOld[0]), "the old ramp after the toggle reached the pooled walker's shared material");
                Hardlight.Runtime.Dressing.LookProfile.SetAll(true); Hardlight.Runtime.Dressing.LookProfile.SetStateFleet(1); TripoKit.RegradeGov();
                Assert.IsTrue(Near(hull.GetColor("_GradeDark"), TripoKit.GovGrade[0]));
            }
            finally { Hardlight.Runtime.Dressing.LookProfile.SetAll(true); TripoKit.ResetGrade(); EnemyView.ResetShared(); }
        }

        [Test]
        public void APooledEliteKeepsItsEliteGradeAfterARegrade()
        {
            Assume.That(TripoKit.Available(TripoPart.WalkerBody));
            Hardlight.Runtime.Dressing.LookProfile.SetAll(true); Hardlight.Runtime.Dressing.LookProfile.SetStateFleet(1);
            try
            {
                TripoKit.ResetGrade(); EnemyView.ResetShared();
                var pool = new EnemyViewPool(); var t = Of(EnemyKind.Walker, 0, true);
                pool.Warm(parent, t, 1);
                var v = pool.Take(parent, Of(EnemyKind.Walker, 9, true));
                if (EliteRig.Ready && TripoKit.Enabled) { Assert.IsNotNull(v.EliteBody, "ASSET-075: a pooled Elite is the Riot Captain, which no grade touches"); return; }
                var hull = TripoMat(v, "walker-body"); Assert.IsNotNull(hull);
                Assert.IsTrue(Near(hull.GetColor("_GradeDark"), EliteSkin.Grade[0]), "Elite grade");
                Hardlight.Runtime.Dressing.LookProfile.SetAll(false); TripoKit.RegradeGov();
                Assert.IsTrue(Near(hull.GetColor("_GradeDark"), EliteSkin.Grade[0]), "still Elite after the regrade");
                var plain = Make(EnemyKind.Walker);
                Assert.IsFalse(Near(TripoMat(plain, "walker-body").GetColor("_GradeDark"), EliteSkin.Grade[0]), "a plain walker is not Elite");
            }
            finally { Hardlight.Runtime.Dressing.LookProfile.SetAll(true); TripoKit.ResetGrade(); EnemyView.ResetShared(); }
        }

        [Test]
        public void ASharedMaterialAdoptedAfterAGradeResetIsOnTheGradedSetAgain()
        {
            Assume.That(TripoKit.Available(TripoPart.WalkerBody));
            var a = Make(EnemyKind.Walker);
            TripoKit.ResetGrade();                                // the sets forget, the canon survives (a reset without ResetShared)
            Assert.AreEqual(0, TripoKit.GradedCount);
            var b = Make(EnemyKind.Walker);
            Assert.Greater(TripoKit.GradedCount, 0, "adopting the canon registers it again");
        }

        // ---- 6. pacing

        [Test]
        public void PacingWith200EnemiesCastsAtMostEightRaysAFrameAndFindsOneWithinTheStagger()
        {
            var raid = new Raid(4242, 1, true, 4242, null, null, 3);
            raid.Dev.God = true;
            var ap = new HlAutopilot(0); var f = new PilotInput[1];
            Raid.Forward(raid.Mechs[0].Aim, out float fx, out float fz);
            for (int i = 0; i < 200; i++)
            {
                float off = ((i % 40) - 20) * 3f, ahead = 25f + (i / 40) * 6f;
                raid.SpawnAt(EnemyKind.Walker, false, raid.Mechs[0].X + fx * ahead + fz * off, raid.Mechs[0].Z + fz * ahead - fx * off);
            }
            for (int t = 0; t < 120; t++) { f[0] = ap.Next(raid); raid.Step(f); raid.Events.Clear(); }
            var cam = new GameObject("cam").AddComponent<Camera>(); cam.transform.SetParent(parent, false);
            try
            {
                var m = raid.Mechs[0];
                cam.transform.position = new Vector3(m.X, m.Y + 8f, m.Z) - new Vector3(fx, 0f, fz) * 12f;
                cam.transform.rotation = Quaternion.LookRotation(new Vector3(fx, -0.1f, fz));
                cam.farClipPlane = 400f; cam.fieldOfView = 70f;
                // the old way: every enemy cast every frame
                bool anyVisible = false;
                foreach (var e in raid.Enemies)
                {
                    if (!e.Alive || e.Dropping) continue;
                    var vp = cam.WorldToViewportPoint(new Vector3(e.X, e.CentreY, e.Z));
                    if (vp.z <= 0 || vp.z > 220 || vp.x < 0 || vp.x > 1 || vp.y < 0 || vp.y > 1) continue;
                    if (raid.Los(cam.transform.position.x, cam.transform.position.y, cam.transform.position.z, e.X, e.CentreY, e.Z)) { anyVisible = true; break; }
                }
                Assume.That(anyVisible, "this layout shows no enemy to the camera");
                int cursor = 0, frames = 0; bool seen = false;
                int limit = Mathf.CeilToInt(raid.Enemies.Count / (float)HlRunner.PacingRays);
                while (!seen && frames < limit + 1)
                {
                    seen = HlRunner.PacingScan(raid, cam, ref cursor, HlRunner.PacingRays, out int rays);
                    Assert.LessOrEqual(rays, HlRunner.PacingRays); frames++;
                }
                Assert.IsTrue(seen, "first contact"); Assert.LessOrEqual(frames, limit, "within ceil(n / 8) frames");
            }
            finally { }
        }
    }
}
