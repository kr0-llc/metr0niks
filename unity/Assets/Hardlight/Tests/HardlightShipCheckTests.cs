using System.Collections.Generic;
using Hardlight.InkKit;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Netplay;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The 2026-11-13 ship check (feedback/synthetic/qa/2026-11-13-playtester.md B1-B3) and the UI thread's U1-U3. Views only; one rule per test.
    public class HardlightShipCheckTests
    {
        // ---- B3 (QA-3): the Juggernaut and an Elite turned crew pink under a minigun. The hit flash (HlInkLit _Flash) lerps to _FlashColor,
        // whose shader default is the crew pink #ff4f9a; a minigun keeps an enemy flashing, so the runner and starter loadouts painted it pink.

        static readonly string[] RunnerKit = { "composite", "minigun", "pile", "vent", "strider", "fusion" };   // DevConsole.Presets["runner"]

        static Loadout Runner()
        {
            var l = Loadout.Starter();
            foreach (var id in RunnerKit) l.Fitted[(int)Parts.Get(id).Slot] = id;
            return l;
        }

        // HlPalette.IsGovernmentRed alone passes the crew pink too (#ff4f9a: r 1.0, b 0.6), so State red also keeps blue under a third of red.
        static bool ReadsStateRed(Color c) => HlPalette.IsGovernmentRed(c) && c.b <= 0.35f * c.r;

        static IEnumerable<Renderer> Shown(Component c)
        {
            foreach (var r in c.GetComponentsInChildren<Renderer>(false))
                if ((r is MeshRenderer || r is SkinnedMeshRenderer) && r.enabled) yield return r;
        }

        [Test]
        public void AFlashingJuggernautAndElite_BesideARunnerMech_FlashStateRed_AndShareNoCrewMaterial()
        {
            var root = new GameObject("ship check b3").transform;
            try
            {
                var b = Breaker.Build(root); TripoRig.Attach(b, 0); ItemViews.Mount(b, Runner());
                var crew = new HashSet<Material>();
                foreach (var r in b.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m != null) crew.Add(m);

                var boss = new Enemy { Id = 7, Kind = EnemyKind.Boss, R = HlRoster.BossRadius, H = HlRoster.BossHeight, Phase = 1, Hp = 900, MaxHp = 900, Flash = 0.12f };
                var elite = new Enemy { Id = 8, Kind = EnemyKind.Walker, Elite = true, R = HlTune.WalkerRadius * HlTune.EliteSize, H = HlTune.WalkerHeight * HlTune.EliteSize, Flash = 0.12f };
                int checkedRends = 0;
                foreach (var e in new[] { boss, elite })
                {
                    var v = EnemyView.Make(root, e); v.Capture(e); v.Render(0f);
                    var mpb = new MaterialPropertyBlock();
                    foreach (var r in Shown(v))
                    {
                        foreach (var m in r.sharedMaterials) Assert.IsFalse(m != null && crew.Contains(m), $"{e.Kind} renderer {r.name} shares the crew material {m?.name}");
                        r.GetPropertyBlock(mpb);
                        Assert.Greater(mpb.GetFloat("_Flash"), 0.5f, r.name + " is flashing");
                        var fc = mpb.HasColor("_FlashColor") ? mpb.GetColor("_FlashColor") : r.sharedMaterial.GetColor("_FlashColor");
                        Assert.IsTrue(ReadsStateRed(fc), $"{e.Kind} renderer {r.name} flashes {fc}: not State red");
                        checkedRends++;
                    }
                }
                Assert.Greater(checkedRends, 4);
                Assert.IsFalse(ReadsStateRed(Ink.Pink), "the check tells crew pink from State red");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        // ---- B2 (QA-2): the chase camera ended inside walls and inside the Juggernaut.

        static bool LensInSolid(District d, Vector3 p) => d.Solid(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), Mathf.FloorToInt(p.z));

        // The lens scan both lens rules share: street spots 1.5 to 4 m off a facade with the camera's back to it, four yaws, three pitches. `each` sees the lens,
        // the pivot and the mech's feet after the camera has settled. Returns the number of cases.
        static int ScanLens(bool fade, System.Action<District, Vector3, Vector3, Vector3, string> each)
        {
            var r = new Raid(HlTune.Seed, 1);
            var go = new GameObject("cam rig"); var camGo = new GameObject("cam");
            bool fadeWas = Hardlight.Runtime.Dressing.LookProfile.Fade;
            try
            {
                Hardlight.Runtime.Dressing.LookProfile.Fade = fade;
                var cc = go.AddComponent<ChaseCamera>(); cc.Cam = camGo.AddComponent<Camera>();
                cc.Distance = 19f; cc.Height = 7.5f; cc.Shoulder = 7f; cc.MinDistance = 13f; cc.Fov = 60f;   // the runner's numbers
                var d = r.District; int tried = 0, close = 0;
                for (int x = 30; x < d.Grid.W - 30 && close < 40; x += 7)
                    for (int z = 30; z < d.Grid.D - 30 && close < 40; z += 7)
                    {
                        float f = r.FloorAt(x + 0.5f, z + 0.5f, 1f, 3f);
                        if (f > 3f || r.Blocked(x + 0.5f, z + 0.5f, f, HlTune.MechRadius, HlTune.MechHeight)) continue;
                        for (int k = 0; k < 4; k++)
                        {
                            float yaw = k * 90f; var back = Quaternion.Euler(0, yaw, 0) * Vector3.back;
                            var feet = new Vector3(x + 0.5f, f, z + 0.5f);
                            if (!d.Ray(feet.x, f + 7.5f, feet.z, back.x, 0, back.z, 6f, out _, out _, out _, out float wall) || wall < 2f) continue;
                            close++;
                            foreach (float pitch in new[] { 12f, -30f, 50f })
                            {
                                cc.Yaw = yaw; cc.Pitch = pitch;
                                for (int i = 0; i < 4; i++) cc.Follow(feet, d, 1f);
                                tried++;
                                each(d, cc.Cam.transform.position, cc.Pivot, feet, $"mech {feet}, yaw {yaw}, pitch {pitch}, wall {wall:0.0} m");
                            }
                        }
                    }
                Assert.Greater(close, 5, "spots with a facade behind the mech");
                return tried;
            }
            finally { Hardlight.Runtime.Dressing.LookProfile.Fade = fadeWas; Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); }
        }

        // Rule (a), the non-fade clamp (QA-2, 2026-11-03): with the occlusion fade off the lens is pushed out of every wall.
        [Test]
        public void TheChaseLens_NeverSitsInsideTheDistrict_WithAWallRightBehindTheMech()
        {
            ScanLens(false, (d, lens, pivot, feet, what) => Assert.IsFalse(LensInSolid(d, lens), $"lens inside the district at {lens} ({what})"));
        }

        // Rule (b), the shipped default (LookProfile.Fade on, Undercity pass C): a wall behind the mech holds the lens FadeKeep back, the lens may stand in the
        // wall, and the see-through cone (HlInk.hlsl, fed by HlLook.FadeGlobal) cuts the wall between the lens and the mech. So: the cut is on, the lens keeps its
        // distance, and the only solid on the way to the mech is the wall being cut (the mech's own centre is never inside geometry).
        [Test]
        public void TheChaseLens_WithTheFadeOn_StipplesTheWallOutAndKeepsTheMechVisible()
        {
            int inWall = 0;
            var cut = Hardlight.Runtime.Feel.HlLook.FadeGlobal(true, false, 0.18f, 4.5f);
            Assert.AreEqual(1f, cut.x, "the see-through cut is on with the fade on");
            ScanLens(true, (d, lens, pivot, feet, what) =>
            {
                Assert.GreaterOrEqual(Vector3.Distance(lens, pivot), 0.6f, $"the lens never sits on the mech ({what})");
                Assert.IsFalse(LensInSolid(d, feet + Vector3.up * 5.5f), $"the mech's centre is in the clear ({what})");
                if (!LensInSolid(d, lens)) return;
                inWall++;
                Assert.GreaterOrEqual(Vector3.Distance(lens, pivot), Mathf.Min(ChaseCamera.FadeKeep, 13f) - 0.5f, $"a lens in a wall is held FadeKeep back ({what})");
            });
            Assert.Greater(inWall, 0, "the authored map has thick facades behind the mech: some lens stands in one");
        }

        [Test]
        public void TheChaseLens_BehindTheMech_PullsInFrontOfTheJuggernaut_NeverInsideIt()
        {
            var go = new GameObject("cam rig"); var camGo = new GameObject("cam");
            try
            {
                var cc = go.AddComponent<ChaseCamera>(); cc.Cam = camGo.AddComponent<Camera>();
                cc.Distance = 19f; cc.Height = 7.5f; cc.Shoulder = 7f; cc.MinDistance = 13f; cc.Fov = 60f; cc.Yaw = 0f; cc.Pitch = 12f;
                var feet = new Vector3(100f, 0f, 100f);
                for (int i = 0; i < 3; i++) cc.Follow(feet, null, 1f);
                var free = cc.Cam.transform.position;
                // the boss right where the lens would be (its sim body, scaled as the runner fills it)
                var boss = new Enemy { Kind = EnemyKind.Boss, Alive = true, R = HlRoster.BossRadius, H = HlRoster.BossHeight, X = free.x, Y = 0f, Z = free.z };
                var raid = new Raid(HlTune.Seed, 1); raid.Enemies.Clear(); raid.Enemies.Add(boss);
                ChaseCamera.FillBlockers(raid, cc.Blockers);
                Assert.AreEqual(1, cc.Blockers.Count, "the Juggernaut blocks the lens");
                for (int i = 0; i < 4; i++) cc.Follow(feet, null, 1f);
                var lens = cc.Cam.transform.position;
                var b = cc.Blockers[0];
                float flat = new Vector2(lens.x - b.Base.x, lens.z - b.Base.z).magnitude;
                Assert.Greater(flat, b.R, $"lens {lens} is outside the boss's body (radius {b.R:0.0})");
                Assert.Less((lens - cc.Pivot).magnitude, (free - cc.Pivot).magnitude - b.R + 0.01f, "on the near side of the boss");
                Assert.IsFalse(cc.LensBlocked(lens, null));
                // the boss walks off: the lens eases back out
                cc.Blockers.Clear();
                for (int i = 0; i < 3; i++) cc.Follow(feet, null, 1f);
                Assert.AreEqual(0f, (cc.Cam.transform.position - free).magnitude, 0.05f, "back where it was");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); }
        }

        [Test]
        public void ABossBodyRoundThePivot_PushesTheLensOutBehindIt_NotToThePivot()
        {
            var go = new GameObject("cam rig"); var camGo = new GameObject("cam");
            try
            {
                var cc = go.AddComponent<ChaseCamera>(); cc.Cam = camGo.AddComponent<Camera>();
                cc.Distance = 19f; cc.Height = 7.5f; cc.Shoulder = 7f; cc.MinDistance = 13f; cc.Fov = 60f; cc.Yaw = 0f; cc.Pitch = 12f;
                var feet = new Vector3(100f, 0f, 100f);
                for (int i = 0; i < 3; i++) cc.Follow(feet, null, 1f);
                float free = (cc.Cam.transform.position - cc.Pivot).magnitude;
                // the boss astride the mech: its body takes in the pivot and runs back past where the lens sits
                var b = new CamBlocker { Base = feet + new Vector3(2f, 0f, -12f), R = 12f, H = HlRoster.BossHeight };
                cc.Blockers.Add(b);
                for (int i = 0; i < 6; i++) cc.Follow(feet, null, 1f);
                var lens = cc.Cam.transform.position;
                float flat = new Vector2(lens.x - b.Base.x, lens.z - b.Base.z).magnitude;
                Assert.Greater(flat, b.R, $"the lens {lens} is pushed out of the body, along the back vector");
                Assert.Greater((lens - cc.Pivot).magnitude, free, "further back than the view's distance, not pulled to the pivot");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); }
        }

        [Test]
        public void ThePushOut_NeverPutsTheLensBehindAWall_BetweenTheViewDistanceAndItsCap()
        {
            var r = new Raid(HlTune.Seed, 1);
            var go = new GameObject("cam rig"); var camGo = new GameObject("cam");
            try
            {
                var cc = go.AddComponent<ChaseCamera>(); cc.Cam = camGo.AddComponent<Camera>();
                cc.Distance = 19f; cc.Height = 7.5f; cc.Shoulder = 7f; cc.MinDistance = 13f; cc.Fov = 60f;
                var d = r.District; int found = 0;
                // a street spot whose line to the lens is clear to the view's distance and meets a wall at about 1.3 of it
                for (int x = 30; x < d.Grid.W - 30 && found < 3; x += 5)
                    for (int z = 30; z < d.Grid.D - 30 && found < 3; z += 5)
                        for (int k = 0; k < 4 && found < 3; k++)
                        {
                            float f = r.FloorAt(x + 0.5f, z + 0.5f, 1f, 3f);
                            if (f > 3f || r.Blocked(x + 0.5f, z + 0.5f, f, HlTune.MechRadius, HlTune.MechHeight)) continue;
                            var feet = new Vector3(x + 0.5f, f, z + 0.5f);
                            cc.Blockers.Clear(); cc.Yaw = k * 90f; cc.Pitch = 0f; cc.ResetLensState();
                            for (int i = 0; i < 3; i++) cc.Follow(feet, d, 1f);
                            var free = cc.Cam.transform.position; var dir = (free - cc.Pivot); float len = dir.magnitude; dir /= len;
                            if (len < 15f || d.Ray(cc.Pivot.x, cc.Pivot.y, cc.Pivot.z, dir.x, dir.y, dir.z, len + 1f, out _, out _, out _, out _)) continue;
                            if (!d.Ray(cc.Pivot.x, cc.Pivot.y, cc.Pivot.z, dir.x, dir.y, dir.z, len * ChaseCamera.MaxPushK, out _, out _, out _, out float wall) || wall > len * 1.45f) continue;
                            found++;
                            // the boss wrapped round the mech, its body running back past the wall
                            cc.Blockers.Add(new CamBlocker { Base = cc.Pivot + dir * (len * 0.8f) - Vector3.up * cc.Pivot.y + Vector3.up * f, R = len * 1.0f, H = HlRoster.BossHeight });
                            for (int i = 0; i < 8; i++) cc.Follow(feet, d, 1f);
                            float at = (cc.Cam.transform.position - cc.Pivot).magnitude;
                            Assert.Less(at, wall, $"the lens at {at:0.0} m stays in front of the wall at {wall:0.0} m (view {len:0.0} m)");
                        }
                Assert.Greater(found, 0, "a spot with a wall between the view's distance and the push cap");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); }
        }

        [Test]
        public void TheLens_NeverJumpsFrameToFrame_WhileTheJuggernautAnimatesNextToTheMech()
        {
            var root = new GameObject("ship check b2 jumps").transform; var go = new GameObject("cam rig"); var camGo = new GameObject("cam");
            try
            {
                var cc = go.AddComponent<ChaseCamera>(); cc.Cam = camGo.AddComponent<Camera>();
                cc.Distance = 19f; cc.Height = 7.5f; cc.Shoulder = 7f; cc.MinDistance = 13f; cc.Fov = 60f; cc.Yaw = 0f; cc.Pitch = 12f;
                var feet = new Vector3(100f, 0f, 100f);
                // the boss walking past the mech's shoulder, behind it (its arms swing through the line to the lens)
                var e = new Enemy { Id = 7, Kind = EnemyKind.Boss, Alive = true, R = HlRoster.BossRadius, H = HlRoster.BossHeight, Phase = 1, Hp = 900, MaxHp = 900, X = feet.x + 9f, Z = feet.z - 4f, Vz = -1f };
                var v = EnemyView.Make(root, e); var bv = v.GetComponent<BossView>();
                const float dt = 1f / 60f; float worst = 0f; Vector3 last = default;
                var raid = new Raid(HlTune.Seed, 1); raid.Enemies.Clear(); raid.Enemies.Add(e);
                for (int f = 0; f < 240; f++)
                {
                    e.Z = feet.z - 4f - f * 0.05f; v.Capture(e); v.Render(1f); bv.Animate(dt, f * dt); bv.MeasureReach();
                    ChaseCamera.FillBlockers(raid, cc.Blockers); ChaseCamera.WidenBoss(cc.Blockers, bv.transform.position, bv.Reach, bv.Top);
                    cc.Boxes.Clear(); cc.Boxes.AddRange(bv.Parts);
                    cc.Follow(feet, null, dt);
                    var p = cc.Cam.transform.position;
                    if (f > 30) worst = Mathf.Max(worst, (p - last).magnitude);   // after the first settle
                    last = p;
                }
                Assert.LessOrEqual(worst, ChaseCamera.EnemyIn * dt + 0.05f, "the lens moves at most EnemyIn m/s, never pops");
            }
            finally { Object.DestroyImmediate(root.gameObject); Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); }
        }

        [Test]
        public void ABossArmBetweenThePivotAndTheLens_PullsTheLensInFrontOfIt()
        {
            var go = new GameObject("cam rig"); var camGo = new GameObject("cam");
            try
            {
                var cc = go.AddComponent<ChaseCamera>(); cc.Cam = camGo.AddComponent<Camera>();
                cc.Distance = 19f; cc.Height = 7.5f; cc.Shoulder = 7f; cc.MinDistance = 13f; cc.Fov = 60f; cc.Yaw = 0f; cc.Pitch = 12f;
                var feet = new Vector3(100f, 0f, 100f);
                for (int i = 0; i < 3; i++) cc.Follow(feet, null, 1f);
                var free = cc.Cam.transform.position;
                var arm = new Bounds(Vector3.Lerp(cc.Pivot, free, 0.6f), new Vector3(4f, 4f, 3f));   // a limb swung over the mech, between pivot and lens
                cc.Boxes.Add(arm);
                for (int i = 0; i < 4; i++) cc.Follow(feet, null, 1f);
                var lens = cc.Cam.transform.position;
                var g = arm; g.Expand(0.6f);
                Assert.IsFalse(g.Contains(lens), $"lens {lens} inside the arm {arm}");
                Assert.Less((lens - cc.Pivot).magnitude, (arm.center - cc.Pivot).magnitude, "in front of the arm");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); }
        }

        [Test]
        public void ALensInsideTheJuggernaut_NeverHidesItsCoreOrShield_OnlyBodyParts()
        {
            var root = new GameObject("ship check b2 hide").transform;
            var was = EnemyView.LensAt; var v5Was = BossView.V5; BossView.V5 = false;   // the r12 parts hide one by one; the v5 skin never hides (JuggernautV5ViewTests)
            try
            {
                var e = new Enemy { Id = 7, Kind = EnemyKind.Boss, Alive = true, R = HlRoster.BossRadius, H = HlRoster.BossHeight, Phase = 1, Hp = 900, MaxHp = 900, Weak = 1f };
                var v = EnemyView.Make(root, e); v.Capture(e); v.Capture(e); v.Render(1f);
                var bv = v.GetComponent<BossView>(); bv.Animate(0.02f, 0f);
                Assert.IsTrue(bv.CoreWorld(out var core));
                // the lens inside the torso, halfway from the chest core to the torso's centre (kr0 2026-12-01, cae739d3: a part hides only for a lens
                // in its inner 70% box, EnemyView.LensInnerShare, so a lens on the core at the torso's face no longer hides it)
                Renderer torso = null;
                foreach (var r in v.GetComponentsInChildren<Renderer>(true))
                    if (r.bounds.Contains(core) && (torso == null || r.bounds.size.sqrMagnitude > torso.bounds.size.sqrMagnitude)) torso = r;
                Assert.IsNotNull(torso, "a body part holds the core");
                EnemyView.LensAt = Vector3.Lerp(core, torso.bounds.center, 0.5f);
                v.Render(1f);
                Assert.IsTrue(v.LensHidden, "the torso round the lens is not drawn");
                foreach (var r in v.GetComponentsInChildren<Renderer>(true))
                {
                    if (Vector3.Distance(r.bounds.center, core) < 0.6f && r.bounds.size.magnitude < 3f) Assert.IsFalse(r.forceRenderingOff, r.name + ": the core is never hidden");
                }
                var tripoCore = bv.TripoCore;
                Assert.IsNotNull(tripoCore, "the Tripo body is built");
                foreach (var r in tripoCore.GetComponentsInChildren<Renderer>(true)) Assert.IsFalse(r.forceRenderingOff, "the Tripo chest core is never hidden");
                EnemyView.LensAt = v.transform.position + new Vector3(0f, 8f, -60f);   // the lens backs off
                v.Render(1f);
                Assert.IsFalse(v.LensHidden);
                foreach (var r in v.GetComponentsInChildren<Renderer>(true)) Assert.IsFalse(r.forceRenderingOff, r.name + " drawn again");
            }
            finally { EnemyView.LensAt = was; BossView.V5 = v5Was; Object.DestroyImmediate(root.gameObject); }
        }

        [Test]
        public void ALensInsideAWalkersTell_KeepsTheTellDrawn()
        {
            var root = new GameObject("ship check b2 tell").transform;
            var was = EnemyView.LensAt;
            try
            {
                var e = new Enemy { Id = 11, Kind = EnemyKind.Walker, Alive = true, R = HlTune.WalkerRadius, H = HlTune.WalkerHeight, State = EState.Tell };
                var v = EnemyView.Make(root, e); v.Capture(e); v.Capture(e); v.Render(1f);
                Transform tell = null;
                foreach (var t in v.GetComponentsInChildren<Transform>(true)) if (t.name == "tell" && t.gameObject.activeInHierarchy) tell = t;
                Assert.IsNotNull(tell, "the walker's tell is up");
                var tellRends = tell.GetComponentsInChildren<Renderer>(false);
                Assert.Greater(tellRends.Length, 0);
                EnemyView.LensAt = tellRends[0].bounds.center;                    // the lens inside the body, on the tell
                v.Render(1f);
                foreach (var r in tellRends) Assert.IsFalse(r.forceRenderingOff, r.name + ": a tell is never hidden round the lens");
            }
            finally { EnemyView.LensAt = was; Object.DestroyImmediate(root.gameObject); }
        }

        [Test]
        public void ALensInsideADrone_HidesTheDronesPartsAroundIt()
        {
            var root = new GameObject("ship check b2 drone").transform;
            var was = EnemyView.LensAt;
            try
            {
                var e = new Enemy { Id = 9, Kind = EnemyKind.Drone, Alive = true, R = HlTune.DroneRadius, H = 2f, X = 50f, Y = 8f, Z = 50f };
                var v = EnemyView.Make(root, e); v.Capture(e); v.Capture(e);
                EnemyView.LensAt = new Vector3(50f, 8f, 50f) + Vector3.up * 0.3f;   // the lens in the drone's body
                v.Render(1f);
                Assert.IsTrue(v.LensHidden, "the drone round the lens is not drawn");
                EnemyView.LensAt = new Vector3(50f, 12f, 20f);                      // the lens moves off
                v.Render(1f);
                Assert.IsFalse(v.LensHidden);
                foreach (var r in v.GetComponentsInChildren<Renderer>(true)) Assert.IsFalse(r.forceRenderingOff, r.name + " drawn again");
            }
            finally { EnemyView.LensAt = was; Object.DestroyImmediate(root.gameObject); }
        }

        [Test]
        public void TheJuggernautsBlocker_WidensToItsMeasuredBody_ArmsIncluded()
        {
            var root = new GameObject("ship check b2 reach").transform;
            try
            {
                var e = new Enemy { Id = 7, Kind = EnemyKind.Boss, Alive = true, R = HlRoster.BossRadius, H = HlRoster.BossHeight, Phase = 1, Hp = 900, MaxHp = 900 };
                var v = EnemyView.Make(root, e); v.Capture(e); v.Render(0f);
                var bv = v.GetComponent<BossView>(); bv.Animate(0.02f, 0f); bv.MeasureReach();
                Assert.Greater(bv.Reach, HlRoster.BossRadius * ChaseCamera.BossMeshK, "the arms reach past the sim radius x1.35");
                var raid = new Raid(HlTune.Seed, 1); raid.Enemies.Clear(); raid.Enemies.Add(e);
                var list = new List<CamBlocker>(); ChaseCamera.FillBlockers(raid, list);
                ChaseCamera.WidenBoss(list, bv.transform.position, bv.Reach, bv.Top);
                Assert.AreEqual(bv.Reach, list[0].R, 1e-4f);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        // ---- B1 (QA-1): the boss bar covered the Juggernaut's chest core at chase distance.

        static readonly Vector2 Canvas1080 = new Vector2(1920f, 1080f);

        // The HUD layouts the bar must keep off, per aspect: plain street (the vitals panel with its key caps, the scrap), a tip card under the
        // crosshair, the Uplink strip, and all of them at once (HlHud.BusyFor, the numbers Build lays the HUD out with; UI build S2: the bottom
        // hand, Trace, shoulder and Netsight cards are gone).
        static IEnumerable<(string name, HlHud.HudUp up)> Layouts(Vector2 canvas)
        {
            var street = new HlHud.HudUp { Vitals = true, Scrap = true };   // review S2 S1: comms, effect rows and the partner card in the layouts below
            yield return ("street", street);
            var tip = street; tip.Tip = true; tip.TipAt = new Vector2(0f, -170f - TipCard.Height * 0.5f); yield return ("tip card", tip);
            var tipHigh = street; tipHigh.Tip = true; tipHigh.TipAt = new Vector2(0f, 90f + TipCard.Height * 0.5f + 60f); yield return ("tip card above", tipHigh);
            var box = street; box.Box = ObjectivesBox.MaxH; yield return ("objectives box", box);   // GDD-D272: the box took the Uplink strip's place
            var talk = street; talk.Comms = true; talk.Effects = EffectChips.Capacity; yield return ("comms and effects", talk);
            var coop = street; coop.Coop = true; yield return ("co-op", coop);   // GDD-D272: no partner card
            var all = street; all.Tip = true; all.Comms = true; all.Effects = EffectChips.Capacity; all.Coop = true; all.TipAt = tip.TipAt; all.Box = ObjectivesBox.MaxH; yield return ("all", all);
        }

        static readonly Vector2[] Canvases = { new Vector2(1920f, 1080f), new Vector2(1920f, 1200f), new Vector2(2520f, 1080f) };   // 16:9, 16:10, 21:9 (CanvasScaler Expand)

        [Test]
        public void TheBossBar_NeverCoversTheCoreOrTheHud_At10_15And40Metres_On16x9_16x10_21x9()
        {
            var go = new GameObject("cam rig"); var camGo = new GameObject("cam");
            try
            {
                var cc = go.AddComponent<ChaseCamera>(); var cam = camGo.AddComponent<Camera>(); cc.Cam = cam;
                cc.Distance = 19f; cc.Height = 7.5f; cc.Shoulder = 7f; cc.MinDistance = 13f; cc.Fov = 60f; cc.Yaw = 0f;
                var feet = new Vector3(100f, 0f, 100f);
                bool defaultCovered = false; var busy = new List<Rect>();
                foreach (var canvas in Canvases)
                    foreach (var (name, up) in Layouts(canvas))
                    {
                        HlHud.BusyFor(canvas, up, busy);
                        foreach (float pitch in new[] { 12f, 0f, -20f })
                            foreach (float m in new[] { 10f, 15f, 40f })
                            {
                                cc.Pitch = pitch;
                                for (int i = 0; i < 3; i++) cc.Follow(feet, null, 1f);
                                var boss = new Enemy { Kind = EnemyKind.Boss, R = HlRoster.BossRadius, H = HlRoster.BossHeight, X = feet.x, Y = 0f, Z = feet.z + m, Head = Mathf.PI };
                                BossBarPlace.Points(boss, out var core, out var head);
                                var col = BossBarPlace.Column(core, head, boss.R, cam.transform.position, cam.transform.rotation, cam.fieldOfView, canvas, out var coreAt, out float corePx);
                                var coreRect = Rect.MinMaxRect(coreAt.x - corePx, coreAt.y - corePx, coreAt.x + corePx, coreAt.y + corePx);
                                if (BossBarPlace.BarAt(BossBarPlace.TopY(canvas), canvas).Overlaps(coreRect)) defaultCovered = true;
                                float y = BossBarPlace.TopY(canvas);
                                for (int f = 0; f < 3; f++) y = BossBarPlace.Choose(y, col, canvas, busy);   // settled
                                var bar = BossBarPlace.BarAt(y, canvas);
                                string at = $"{canvas.x}x{canvas.y} {name}, pitch {pitch}, {m} m";
                                Assert.IsFalse(bar.Overlaps(coreRect), $"{at}: the bar {bar} covers the core {coreRect}");
                                foreach (var r in busy) Assert.IsFalse(bar.Overlaps(r), $"{at}: the bar {bar} covers the HUD piece {r}");
                                var weak = BossBarPlace.WeakRect(BossBarPlace.WeakAt(coreAt, corePx, bar, canvas));
                                Assert.IsFalse(weak.Overlaps(coreRect), $"{at}: WEAK POINT covers the core");   // kr0 report d748db60: the label is back
                            }
                    }
                Assert.IsTrue(defaultCovered, "the old top-centre bar did cover the core at chase distance (the QA-1 frames)");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); }
        }

        [Test]
        public void TheBossBar_GoesBackToTheTop_OnceTheBossIsClearOfIt()
        {
            var c = new Vector2(1920f, 1080f); float top = BossBarPlace.TopY(c);
            var high = Rect.MinMaxRect(800f, 700f, 1100f, 1200f);   // the column over the top band
            float down = BossBarPlace.Choose(top, high, c, null);
            Assert.Less(down, top, "off the top band");
            var near = Rect.MinMaxRect(800f, 400f, 1100f, top - 20f);  // under the top band, but within the return margin: it stays where it is
            Assert.AreEqual(down, BossBarPlace.Choose(down, near, c, null));
            var low = Rect.MinMaxRect(800f, 300f, 1100f, 600f);
            Assert.AreEqual(top, BossBarPlace.Choose(down, low, c, null));
            Assert.AreEqual(top, BossBarPlace.Choose(down, new Rect(), c, null), "no boss on screen: top");
        }

        // ---- U1: the report's wave table showed 0 for waves 1 to 4.

        [Test]
        public void TheReport_OfARaidSteppedThroughWaves_HasARowWithTimeForEveryWavePlayed()
        {
            // A Liberation raid steps wave by wave (an Uplink raid now reaches wave 4 only by splicing): the autopilot fights, god mode keeps it up,
            // and it is held on the zone's floor so the segments fill.
            var r = new Raid(RaidSpec.Liberation(1), HlTune.Seed, 1); var ap = new HlAutopilot(0); r.Dev.God = true; var m = r.Mechs[0];
            for (int t = 0; t < 60 * 60 * 6 && r.State == RaidState.Playing && r.Wave < 4; t++)
            {
                r.Step(new[] { ap.Next(r) }); r.Events.Clear();
                if (r.LibR > 0f && (m.X - r.LibX) * (m.X - r.LibX) + (m.Z - r.LibZ) * (m.Z - r.LibZ) > r.LibR * r.LibR * 0.25f) { m.X = r.LibX; m.Z = r.LibZ; }
            }
            Assert.GreaterOrEqual(r.Wave, 3, "the autopilot reached wave 3");
            var rows = ReportScreen.WaveRows(r.Stats, 0);
            Assert.GreaterOrEqual(rows.Count, r.Wave - 1);
            for (int w = 1; w < r.Wave; w++)
            {
                var row = rows.Find(x => x.Wave == w);
                Assert.AreEqual(w, row.Wave, $"wave {w} has a row");
                Assert.Greater(row.Time, 0f, $"wave {w} took time");
                Assert.Greater(row.Kills + row.Dealt, 0f, $"wave {w} was fought");
            }
        }

        [Test]
        public void TheReport_ShowsTheLocalPilotsWaves_WithTheSharedClock_AndNoRowsForSkippedWaves()
        {
            var st = new RaidStats(2);
            st.At(0, 5).Time = 40f; st.At(0, 5).KillsWalker = 3;
            st.At(1, 5).KillsDrone = 7; st.At(1, 5).Dealt = 500f;   // P2's own wave 5; the sim keeps the clock on P1 only
            var rows = ReportScreen.WaveRows(st, 1);
            Assert.AreEqual(1, rows.Count, "waves 1 to 4 were jumped (a scenario): no rows of zeros");
            Assert.AreEqual(5, rows[0].Wave); Assert.AreEqual(7, rows[0].Kills); Assert.AreEqual(40f, rows[0].Time, 1e-4f);
        }

        // ---- U2: in a raid, Settings drew over the armour and heat bars.

        [Test]
        public void InARaid_SettingsIsAModal_CentredOffTheVitals_AndTheHudHides()
        {
            float scale = 1080f / 900f;
            var a = SettingsModal.Area(1920f, 1080f, scale);
            var onScreen = new Rect(a.x * scale, a.y * scale, a.width * scale, a.height * scale);
            var vitals = new Rect(HlHud.VitalsX, HlHud.VitalsTop, HlHud.VitalsW, HlHud.VitalsH);   // HlHud's vitals panel, top-left origin, at 1080 p
            Assert.IsFalse(onScreen.Overlaps(vitals), $"settings {onScreen} over the vitals");
            Assert.IsTrue(SettingsModal.HideHud(true, true, true, false, false));
            Assert.IsFalse(SettingsModal.HideHud(true, true, false, false, false), "the pause menu alone keeps the HUD");
            var hud = HlHud.Create();
            try
            {
                Assert.IsTrue(hud.VitalsShown);
                hud.SetModal(true); Assert.IsFalse(hud.VitalsShown, "vitals hidden under the modal");
                hud.SetModal(false); Assert.IsTrue(hud.VitalsShown);
            }
            finally { Object.DestroyImmediate(hud.gameObject); }
        }

        [Test]
        public void InCoop_SettingsNeverHidesTheVitals_AndDimsLess()
        {
            Assert.IsFalse(SettingsModal.HideHud(true, true, true, false, true), "co-op: the raid runs on, the vitals stay up");
            Assert.Less(SettingsModal.DimFor(true).a, SettingsModal.DimFor(false).a, "a lighter dim in co-op");
            Assert.LessOrEqual(SettingsModal.DimFor(true).a, 0.35f);
        }

        // ---- U3: the co-op lobby listed every local IP address on one line.

        [Test]
        public void TheLanLobby_PicksTheLikeliestAddress_AndPutsTheRestBehindMore()
        {
            var addrs = new[] { "172.17.0.1", "10.8.0.6", "192.168.1.20", "169.254.3.3" };
            Assert.AreEqual("192.168.1.20", NetSession.BestLan(addrs));
            Assert.AreEqual("10.8.0.6", NetSession.BestLan(new[] { "172.17.0.1", "169.254.3.3", "10.8.0.6" }));
            Assert.AreEqual("172.20.1.4", NetSession.BestLan(new[] { "172.17.0.1", "172.20.1.4" }), "Docker's bridge last of 172.16/12");
            Assert.AreEqual("127.0.0.1", NetSession.BestLan(new string[0]));
            var line = LobbyScreen.LanLine(new[] { "10.8.0.6:7777", "172.17.0.1:7777", "169.254.3.3:7777" });
            StringAssert.Contains("10.8.0.6:7777", line);
            StringAssert.Contains("+2 more", line);
            StringAssert.DoesNotContain("172.17.0.1", line);
            StringAssert.DoesNotContain("Try", LobbyScreen.LanLine(new string[0]));
        }

        [Test]
        public void TheLanLobby_RanksInterfaces_GatewayFirst_SkippingBridgesAndVpns()
        {
            var ifs = new[]
            {
                new NetSession.LanIf { Name = "virbr0", Addr = "192.168.122.1", Up = true },
                new NetSession.LanIf { Name = "docker0", Addr = "172.17.0.1", Up = true },
                new NetSession.LanIf { Name = "br-3f2a", Addr = "172.18.0.1", Up = true },
                new NetSession.LanIf { Name = "tailscale0", Addr = "100.101.7.9", Up = true },
                new NetSession.LanIf { Name = "ztabcd1234", Addr = "10.147.20.5", Up = true },
                new NetSession.LanIf { Name = "lo", Addr = "127.0.0.1", Up = true, Loopback = true },
                new NetSession.LanIf { Name = "wlp3s0", Addr = "10.0.0.23", Up = true, Gateway = true },
                new NetSession.LanIf { Name = "enp4s0", Addr = "192.168.1.40", Up = false },
            };
            var ranked = NetSession.RankLan(ifs);
            Assert.AreEqual("10.0.0.23", ranked[0], "the up interface with the default gateway, though 192.168 ranks higher by range");
            Assert.IsFalse(ranked.Contains("127.0.0.1"));
            int libvirt = ranked.IndexOf("192.168.122.1"), docker = ranked.IndexOf("172.17.0.1"), ts = ranked.IndexOf("100.101.7.9"), zt = ranked.IndexOf("10.147.20.5");
            Assert.Greater(libvirt, 0); Assert.Greater(docker, 0); Assert.Greater(ts, 0); Assert.Greater(zt, 0);
            // no gateway anywhere: a real LAN by range beats libvirt, Docker and Tailscale
            var noGw = new[]
            {
                new NetSession.LanIf { Name = "eth0", Addr = "192.168.122.1", Up = true },   // libvirt's range on an odd name: ranked down by range
                new NetSession.LanIf { Name = "eth1", Addr = "100.64.3.3", Up = true },
                new NetSession.LanIf { Name = "eth2", Addr = "172.18.0.4", Up = true },
                new NetSession.LanIf { Name = "eth3", Addr = "192.168.0.12", Up = true },
            };
            Assert.AreEqual("192.168.0.12", NetSession.RankLan(noGw)[0]);
            foreach (var n in new[] { "vEthernet (WSL)", "VMware Network Adapter VMnet8", "VirtualBox Host-Only Network", "Hyper-V Virtual Ethernet Adapter", "Npcap Loopback Adapter" })
                Assert.IsTrue(NetSession.IsVirtual(n), n);
            Assert.IsFalse(NetSession.IsVirtual("Ethernet")); Assert.IsFalse(NetSession.IsVirtual("Wi-Fi")); Assert.IsFalse(NetSession.IsVirtual("wlp3s0"));
            Assert.AreEqual(5, NetSession.LanRank("192.168.122.1")); Assert.Greater(NetSession.LanRank("100.64.0.1"), NetSession.LanRank("172.18.0.1"));
        }

        [Test]
        public void TheReport_IsASnapshotTakenWhenTheRaidEnds_ThatALaterResetCannotChange()
        {
            var st = new RaidStats(2);
            st.At(0, 1).Time = 30f; st.At(1, 1).KillsWalker = 4; st.At(1, 1).Dealt = 300f;
            var snap = ReportScreen.Snapshot(st, 1);
            st.At(0, 1).Time = 0f; st.At(1, 1).KillsWalker = 0; st.Players[1].Clear(); st.Players[0].Clear();   // a teardown after the end
            Assert.AreEqual(1, snap.Slot, "P2's report stays P2's");
            Assert.AreEqual(1, snap.Rows.Count); Assert.AreEqual(4, snap.Rows[0].Kills); Assert.AreEqual(30f, snap.Rows[0].Time, 1e-4f);
            Assert.AreEqual(4, snap.Total.Kills);
        }

        // ---- UI build S2: the boss bar and banner (canon uplink-boss-banner-v1, lettered JUGGERNAUT; kr0 2026-11-16, LORE-D8)

        sealed class BossRig : System.IDisposable
        {
            public HlHud Hud; public Camera Cam; public Raid Raid;
            public BossRig()
            {
                Raid = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1, null);
                Hud = HlHud.Create(); Hud.TipDt = 0.25f;
                var go = new GameObject("boss bar cam"); Cam = go.AddComponent<Camera>();
                var m = Raid.Mechs[0]; go.transform.position = new Vector3(m.X, m.Y + 12f, m.Z - 20f); go.transform.LookAt(new Vector3(m.X, m.Y, m.Z));
            }
            public Enemy Boss(int id, bool dropping = false)
            {
                var m = Raid.Mechs[0];
                var e = new Enemy { Id = id, Kind = EnemyKind.Boss, R = HlRoster.BossRadius, H = HlRoster.BossHeight, X = m.X, Y = m.Y, Z = m.Z + 40f, Hp = HlRoster.BossHp, MaxHp = HlRoster.BossHp, Dropping = dropping };
                Raid.Enemies.Add(e); return e;
            }
            public void Tick() => Hud.Tick(Raid, 0, Cam, Vector3.zero, false);
            public void Dispose() { Object.DestroyImmediate(Hud.gameObject); Object.DestroyImmediate(Cam.gameObject); }
        }

        [Test]
        public void TheBossBar_SaysJuggernaut_InStateRed_NeverPink_EvenWithAWeakPointOpen()
        {
            using (var rig = new BossRig())
            {
                var b = rig.Boss(900); rig.Tick();
                Assert.AreEqual("JUGGERNAUT", rig.Hud.BossLabel);
                Assert.IsTrue(ReadsStateRed(rig.Hud.BossFillColour), "fill " + rig.Hud.BossFillColour);
                b.Weak = 2f; rig.Tick();
                Assert.IsTrue(ReadsStateRed(rig.Hud.BossFillColour), "a hotter red while the window is open, never white or pink: " + rig.Hud.BossFillColour);
                Assert.AreEqual("WEAK POINT!", rig.Hud.BossWeakText, "kr0 report d748db60: the label shows while the window is open");
                b.Weak = 0f; rig.Tick(); Assert.IsNull(rig.Hud.BossWeakText, "and goes when it shuts"); b.Weak = 2f; rig.Tick();
                foreach (float k in new[] { 0f, 0.5f, 1f }) Assert.IsTrue(ReadsStateRed(BossBanner.Fill(k)), "fill at blink " + k + ": " + BossBanner.Fill(k));
                Assert.IsFalse(ReadsStateRed(Ink.Pink), "self-test: the crew pink fails the State red check");
                Assert.IsFalse(ReadsStateRed(Color.Lerp(HlPalette.GovRed, Color.white, 0.35f)), "self-test: the old white-hot blink (salmon) fails it too");
            }
        }

        [Test]
        public void TheBossBanner_ShowsOncePerBoss_AsItLands_ForItsSeconds()
        {
            using (var rig = new BossRig())
            {
                var b = rig.Boss(900, dropping: true); rig.Tick();
                Assert.IsFalse(rig.Hud.BannerShown, "not while it is still dropping");
                b.Dropping = false; rig.Tick();
                Assert.IsTrue(rig.Hud.BannerShown); Assert.AreEqual("JUGGERNAUT", rig.Hud.BannerText); Assert.AreEqual(1, rig.Hud.BannerCount);
                Assert.IsTrue(HlPalette.IsGovernmentRed(BossBanner.Colour), "lettered in State red");
                int frames = 0; while (rig.Hud.BannerShown && frames < 40) { rig.Tick(); frames++; }
                Assert.AreEqual(BossBanner.Seconds, frames * rig.Hud.TipDt, rig.Hud.TipDt + 1e-4f, "up for BossBanner.Seconds (2.5 s since kr0 report 96e99329)");
                for (int i = 0; i < 12; i++) rig.Tick();
                Assert.IsFalse(rig.Hud.BannerShown); Assert.AreEqual(1, rig.Hud.BannerCount, "once per boss");
                b.Alive = false; rig.Boss(901); rig.Tick();
                Assert.AreEqual(2, rig.Hud.BannerCount, "a new boss gets its own");
            }
        }

        [Test]
        public void ReducedEffects_TheBannerFadesInAndOut_AndNeverScales()
        {
            Assert.AreEqual(0f, BossBanner.Alpha(0f, true)); Assert.AreEqual(1f, BossBanner.Alpha(0.75f, true)); Assert.Less(BossBanner.Alpha(BossBanner.Seconds - 0.05f, true), 1f, "it fades out at the end (Seconds 2.5 since kr0 report 96e99329)");
            Assert.AreEqual(1f, BossBanner.Alpha(0f, false), "full at once: the slam is the juicer's");
            Assert.AreEqual(0f, BossBanner.Alpha(BossBanner.Seconds, true)); Assert.AreEqual(0f, BossBanner.Alpha(BossBanner.Seconds, false), "gone at BossBanner.Seconds");
            using (var rig = new BossRig())
            {
                try
                {
                    FeelSettings.Reduced = true;
                    rig.Boss(900); rig.Tick(); rig.Tick();
                    Assert.IsTrue(rig.Hud.BannerShown);
                    Assert.AreEqual(Vector3.one, rig.Hud.BannerRoot.localScale, "no slam");
                    for (float t = 0f; t <= BossBanner.Seconds; t += 0.05f) Assert.AreEqual(1f, BossBanner.Scale(t, true));
                }
                finally { FeelSettings.Reduced = false; }
            }
        }

        // Review S2 M4, UI S4: a live HUD in the boss phase writes no line (the top line hides), keeps the Uplink card
        // down, and the bar stays home.
        [Test]
        public void WithTheBossUp_NoLineShows_AndTheBarKeepsItsHome()
        {
            using (var rig = new BossRig())
            {
                var m = rig.Raid.Mechs[0];
                rig.Raid.Phase = ExtractPhase.Boss;
                var b = rig.Boss(900); b.Z = m.Z - 80f;   // behind the lens: no head-to-core column on screen
                rig.Tick(); rig.Tick();
                Assert.IsNull(rig.Hud.StripText, "the boss fight writes no strip line");
                Assert.IsNull(rig.Hud.transform.Find("Combat/Extract"), "GDD-D272: the Uplink card is gone");
                Assert.IsNull(rig.Hud.WaveText, "the top line hides");
                var canvas = ((RectTransform)rig.Hud.transform).rect.size;
                if (canvas.x < 1900f || canvas.y < 1000f) Assert.Inconclusive("the batch screen gave the HUD canvas " + canvas + ": too small to lay out the bar");
                Assert.AreEqual(BossBarPlace.TopY(canvas, true), rig.Hud.BossBarRect.y, 0.01f, "the bar is home, docked near the top while it carries the beat (review S5)");
            }
        }
    }
}
