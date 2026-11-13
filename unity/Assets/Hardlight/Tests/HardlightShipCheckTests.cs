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

        [Test]
        public void TheChaseLens_NeverSitsInsideTheDistrict_WithAWallRightBehindTheMech()
        {
            var r = new Raid(HlTune.Seed, 1);
            var go = new GameObject("cam rig"); var camGo = new GameObject("cam");
            try
            {
                var cc = go.AddComponent<ChaseCamera>(); cc.Cam = camGo.AddComponent<Camera>();
                cc.Distance = 19f; cc.Height = 7.5f; cc.Shoulder = 7f; cc.MinDistance = 13f; cc.Fov = 60f;   // the runner's numbers
                var d = r.District; int tried = 0, close = 0;
                // street spots next to a facade: stand 1.5 to 4 m off it with the camera's back to it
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
                                Assert.IsFalse(LensInSolid(d, cc.Cam.transform.position), $"lens inside the district at {cc.Cam.transform.position} (mech {feet}, yaw {yaw}, pitch {pitch}, wall {wall:0.0} m)");
                            }
                        }
                    }
                Assert.Greater(close, 5, "spots with a facade behind the mech");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); }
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
        public void ABossBodyRoundThePivot_DoesNotPullTheLensIn()
        {
            var go = new GameObject("cam rig"); var camGo = new GameObject("cam");
            try
            {
                var cc = go.AddComponent<ChaseCamera>(); cc.Cam = camGo.AddComponent<Camera>();
                cc.Distance = 19f; cc.Height = 7.5f; cc.Shoulder = 7f; cc.MinDistance = 13f; cc.Fov = 60f; cc.Yaw = 0f; cc.Pitch = 12f;
                var feet = new Vector3(100f, 0f, 100f);
                for (int i = 0; i < 3; i++) cc.Follow(feet, null, 1f);
                var free = cc.Cam.transform.position;
                // the boss in melee: its measured reach (arms over the mech) takes in the pivot, 7.5 m over the mech's feet
                cc.Blockers.Add(new CamBlocker { Base = feet + new Vector3(0f, 0f, 5f), R = 8f, H = HlRoster.BossHeight });
                for (int i = 0; i < 4; i++) cc.Follow(feet, null, 1f);
                Assert.AreEqual(0f, (cc.Cam.transform.position - free).magnitude, 0.05f, "the lens stays back, not at the pivot inside the boss");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); }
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
        public void ALensInsideTheJuggernaut_HidesThePartsAroundIt_AndOnlyThose()
        {
            var root = new GameObject("ship check b2 hide").transform;
            try
            {
                var e = new Enemy { Id = 7, Kind = EnemyKind.Boss, Alive = true, R = HlRoster.BossRadius, H = HlRoster.BossHeight, Phase = 1, Hp = 900, MaxHp = 900 };
                var v = EnemyView.Make(root, e); v.Capture(e); v.Render(0f);
                var bv = v.GetComponent<BossView>(); bv.Animate(0.02f, 0f); bv.MeasureReach();
                var inside = bv.transform.position + Vector3.up * e.H * 0.6f;   // in the torso
                bv.HideAroundLens(inside);
                Assert.Greater(bv.HiddenAroundLens, 0, "the torso round the lens is not drawn");
                int shown = 0; foreach (var r in bv.GetComponentsInChildren<Renderer>(false)) if (r.enabled && !r.forceRenderingOff) shown++;
                Assert.Greater(shown, 0, "the rest still draws");
                bv.HideAroundLens(bv.transform.position + new Vector3(0f, 8f, -40f));   // the lens backs off
                Assert.AreEqual(0, bv.HiddenAroundLens);
                foreach (var r in bv.GetComponentsInChildren<Renderer>(true)) Assert.IsFalse(r.forceRenderingOff, r.name + " drawn again");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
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

        // ---- B1 (QA-1): the boss bar and WEAK POINT covered the Juggernaut's chest core at chase distance.

        static readonly Vector2 Canvas1080 = new Vector2(1920f, 1080f);

        [Test]
        public void TheBossBar_NeverCoversTheProjectedCore_At10_15And40Metres()
        {
            var go = new GameObject("cam rig"); var camGo = new GameObject("cam");
            try
            {
                var cc = go.AddComponent<ChaseCamera>(); var cam = camGo.AddComponent<Camera>(); cc.Cam = cam;
                cc.Distance = 19f; cc.Height = 7.5f; cc.Shoulder = 7f; cc.MinDistance = 13f; cc.Fov = 60f; cc.Yaw = 0f;
                var feet = new Vector3(100f, 0f, 100f);
                bool defaultCovered = false;
                foreach (float pitch in new[] { 12f, 0f, -20f })
                    foreach (float m in new[] { 10f, 15f, 40f })
                    {
                        cc.Pitch = pitch;
                        for (int i = 0; i < 3; i++) cc.Follow(feet, null, 1f);
                        // the boss facing the mech, m metres ahead of it along the camera's heading
                        var boss = new Enemy { Kind = EnemyKind.Boss, R = HlRoster.BossRadius, H = HlRoster.BossHeight, X = feet.x, Y = 0f, Z = feet.z + m, Head = Mathf.PI };
                        BossBarPlace.Points(boss, out var core, out var head);
                        var col = BossBarPlace.Column(core, head, boss.R, cam.transform.position, cam.transform.rotation, cam.fieldOfView, Canvas1080, out var coreAt, out float corePx);
                        Assert.Greater(col.width, 0f, $"the core is in front of the lens at {m} m");
                        var coreRect = Rect.MinMaxRect(coreAt.x - corePx, coreAt.y - corePx, coreAt.x + corePx, coreAt.y + corePx);
                        if (BossBarPlace.Bar(BossBarPlace.Slot.Top, Canvas1080).Overlaps(coreRect)) defaultCovered = true;
                        var slot = BossBarPlace.Slot.Top;
                        for (int f = 0; f < 3; f++) slot = BossBarPlace.Choose(slot, col, Canvas1080);   // settled (the hysteresis holds)
                        var bar = BossBarPlace.Bar(slot, Canvas1080);
                        Assert.IsFalse(bar.Overlaps(coreRect), $"pitch {pitch}, {m} m: the {slot} bar {bar} covers the core {coreRect}");
                        var weak = BossBarPlace.WeakRect(BossBarPlace.WeakAt(coreAt, corePx, bar, Canvas1080));
                        Assert.IsFalse(weak.Overlaps(coreRect), $"pitch {pitch}, {m} m: WEAK POINT {weak} covers the core {coreRect}");
                        Assert.IsFalse(weak.Overlaps(bar), $"pitch {pitch}, {m} m: WEAK POINT sits on the bar");
                    }
                Assert.IsTrue(defaultCovered, "the old top-centre bar did cover the core at chase distance (the QA-1 frames)");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); }
        }

        [Test]
        public void TheBossBar_GoesBackToTheTop_OnceTheBossIsClearOfIt()
        {
            var high = Rect.MinMaxRect(800f, 700f, 1100f, 1200f);   // the column over the top band
            Assert.AreEqual(BossBarPlace.Slot.Bottom, BossBarPlace.Choose(BossBarPlace.Slot.Top, high, Canvas1080));
            var near = Rect.MinMaxRect(800f, 400f, 1100f, 740f);    // under the top band, but within the return margin: it stays down
            Assert.AreEqual(BossBarPlace.Slot.Bottom, BossBarPlace.Choose(BossBarPlace.Slot.Bottom, near, Canvas1080));
            var low = Rect.MinMaxRect(800f, 300f, 1100f, 600f);
            Assert.AreEqual(BossBarPlace.Slot.Top, BossBarPlace.Choose(BossBarPlace.Slot.Bottom, low, Canvas1080));
            Assert.AreEqual(BossBarPlace.Slot.Top, BossBarPlace.Choose(BossBarPlace.Slot.Bottom, new Rect(), Canvas1080), "no boss on screen: top");
        }

        // ---- U1: the report's wave table showed 0 for waves 1 to 4.

        [Test]
        public void TheReport_OfARaidSteppedThroughWaves_HasARowWithTimeForEveryWavePlayed()
        {
            var r = new Raid(HlTune.Seed, 1); var ap = new HlAutopilot(0);
            for (int t = 0; t < 60 * 60 * 6 && r.State == RaidState.Playing && r.Wave < 4; t++) { r.Step(new[] { ap.Next(r) }); r.Events.Clear(); }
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
            var vitals = new Rect(40f, 36f, 470f, 210f);   // HlHud's P1 panel, top-left origin, at 1080 p
            Assert.IsFalse(onScreen.Overlaps(vitals), $"settings {onScreen} over the vitals");
            Assert.IsTrue(SettingsModal.HideHud(true, true, true, false));
            Assert.IsFalse(SettingsModal.HideHud(true, true, false, false), "the pause menu alone keeps the HUD");
            var hud = HlHud.Create();
            try
            {
                Assert.IsTrue(hud.VitalsShown);
                hud.SetModal(true); Assert.IsFalse(hud.VitalsShown, "vitals hidden under the modal");
                hud.SetModal(false); Assert.IsTrue(hud.VitalsShown);
            }
            finally { Object.DestroyImmediate(hud.gameObject); }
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
    }
}
