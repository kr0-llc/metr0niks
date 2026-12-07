using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Tests
{
    // GDD-D253 (minimap radar "Krew Ears"): the view, in the live HUD. The rules are HardlightRadarRulesTests (sim tier). One rule per test.
    public class HardlightMinimapRadarViewTests
    {
        sealed class Rig : System.IDisposable
        {
            public HlHud Hud; public Camera Cam; public Raid Raid;
            public Rig(Raid r = null)
            {
                Raid = r ?? new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1, null);
                Hud = HlHud.Create(); Hud.TipDt = 0.016f;
                var go = new GameObject("radar cam"); Cam = go.AddComponent<Camera>();
                var m = Raid.Mechs[0]; go.transform.position = new Vector3(m.X, m.Y + 12f, m.Z - 20f); go.transform.LookAt(new Vector3(m.X, m.Y, m.Z));
            }
            public void Tick() => Hud.Tick(Raid, 0, Cam, Vector3.zero, false);
            public MinimapRadar Radar => Hud.Radar;
            public void Dispose() { Object.DestroyImmediate(Hud.gameObject); Object.DestroyImmediate(Cam.gameObject); }
        }

        bool hadKey; int keyWas;
        [SetUp] public void Up() { hadKey = PlayerPrefs.HasKey(RadarSettings.Key); keyWas = PlayerPrefs.GetInt(RadarSettings.Key, 1); RadarSettings.On = true; MinimapRadar.Blocked = false; }
        [TearDown]
        public void Down()
        {
            MinimapRadar.Blocked = false;
            if (hadKey) PlayerPrefs.SetInt(RadarSettings.Key, keyWas); else PlayerPrefs.DeleteKey(RadarSettings.Key);
            RadarSettings.Reload();
        }

        [Test]
        public void TheRadar_SitsBottomRight_AtItsSize()
        {
            using (var rig = new Rig())
            {
                rig.Tick();
                var rt = rig.Radar.Root;
                Assert.IsTrue(rig.Radar.Shown, "up in a playing raid");
                Assert.AreEqual(new Vector2(1f, 0f), rt.anchorMin); Assert.AreEqual(new Vector2(1f, 0f), rt.pivot);
                Assert.AreEqual(new Vector2(-MinimapRadar.Margin, MinimapRadar.Margin), rt.anchoredPosition);
                Assert.AreEqual(new Vector2(MinimapRadar.Size, MinimapRadar.Size), rt.sizeDelta);
                Assert.AreEqual(285f, MinimapRadar.Size, "kr0's sketch at 1080 p");
                var box = MinimapRadar.RectIn(new Vector2(1920f, 1080f));
                Assert.AreEqual(1920f - MinimapRadar.Margin, box.xMax, 0.01f); Assert.AreEqual(MinimapRadar.Margin, box.yMin, 0.01f);
            }
        }

        [Test]
        public void AtMost48Blips_With80TracedEnemies()
        {
            using (var rig = new Rig())
            {
                var r = rig.Raid; var m = r.Mechs[0];
                for (int i = 0; i < 80; i++)
                {
                    float a = i * 0.0785f, d = 10f + (i % 40);
                    r.Enemies.Add(new Enemy { Id = 5000 + i, Kind = EnemyKind.Drone, X = m.X + Mathf.Sin(a) * d, Y = m.Y + 4f, Z = m.Z + Mathf.Cos(a) * d, Hp = 10, MaxHp = 10, R = 1f, H = 2f, Ping = 30f });
                }
                for (int k = 0; k < 90; k++) { r.Tick += 2; rig.Tick(); }   // one pulse and a half
                Assert.AreEqual(RadarRules.MaxBlips, rig.Radar.BlipsShown, "the pool is full, never more");
            }
        }

        [Test]
        public void TheRadar_HidesInTheNetsightMap()
        {
            using (var rig = new Rig())
            {
                rig.Tick(); Assert.IsTrue(rig.Radar.Shown);
                rig.Raid.Mechs[0].InMap = true; rig.Tick();
                Assert.IsFalse(rig.Radar.Shown, "the map is the big version");
            }
        }

        [Test]
        public void TheRadar_HidesWhileBlocked()
        {
            using (var rig = new Rig())
            {
                MinimapRadar.Blocked = true; rig.Tick();
                Assert.IsFalse(rig.Radar.Shown, "a pause or the end card");
                MinimapRadar.Blocked = false; rig.Tick();
                Assert.IsTrue(rig.Radar.Shown);
            }
        }

        [Test]
        public void TheSettingsRow_TogglesTheRadar_AndPersists()
        {
            var g = new GameObject("game").AddComponent<HlGame>();
            try
            {
                var s = SettingsScreen.Create(g); s.Open(false);
                s.DisplayTab.onClick.Invoke();
                Assert.IsTrue(s.Radar.gameObject.activeInHierarchy, "the Radar row is on the DISPLAY page");
                Assert.AreEqual(SettingsScreen.OnOff(true), s.Radar.GetComponentInChildren<Text>().text);
                s.Radar.onClick.Invoke();
                Assert.IsFalse(RadarSettings.On);
                Assert.AreEqual(0, PlayerPrefs.GetInt(RadarSettings.Key, 1), "kept on this device");
                RadarSettings.Reload(); Assert.IsFalse(RadarSettings.On, "read back");
                Assert.AreEqual(SettingsScreen.OnOff(false), s.Radar.GetComponentInChildren<Text>().text);
            }
            finally { Object.DestroyImmediate(g.gameObject); }
            using (var rig = new Rig()) { rig.Tick(); Assert.IsFalse(rig.Radar.Shown, "off: no scope"); }
        }

        static Raid Training(TutStep s)
        {
            var r = new Raid(RaidSpec.FirstLightTraining(1), 77, 1); r.Dev.God = true; r.Dev.Freeze = true;
            r.Step(new PilotInput[1]); r.Events.Clear();
            if (s != TutStep.Move) { r.DevTutorialBeat((int)s); r.Events.Clear(); }
            return r;
        }

        [Test]
        public void FirstLight_RevealsTheRadarAtShoot_NotAtMove()
        {
            using (var rig = new Rig(Training(TutStep.Move))) { rig.Tick(); Assert.IsFalse(rig.Radar.Shown, "MOVE: armour and the crosshair only"); }
            using (var rig = new Rig(Training(TutStep.Shoot))) { rig.Tick(); Assert.IsTrue(rig.Radar.Shown, "SHOOT: the two training drones are its first blips"); }
        }

        [Test]
        public void TheOutline_IsBuiltOncePerMission()
        {
            using (var rig = new Rig())
            {
                for (int i = 0; i < 5; i++) { rig.Raid.Tick += 3; rig.Tick(); }
                Assert.AreEqual(1, rig.Radar.OutlineBuilds, "one texture for the mission");
                Assert.IsNotNull(rig.Radar.Outline);
                Assert.AreEqual(rig.Raid.District.Grid.W, rig.Radar.Outline.width, "one pixel a cell");
                rig.Raid = new Raid(HlTune.Seed + 1, 1, false, HlTune.Seed + 1); rig.Tick();
                Assert.AreEqual(2, rig.Radar.OutlineBuilds, "a new mission, a new outline");
            }
        }

        [Test]
        public void RadarSees_AgreesWithEnemyCover_FromTheSamePoint()
        {
            Assert.AreEqual(EnemyCover.EndPad, RadarRules.EndPad); Assert.AreEqual(EnemyCover.SideShare, RadarRules.SideShare); Assert.AreEqual(EnemyCover.SideMinRadius, RadarRules.SideMinRadius);
            var g = new VoxelGrid(60, 40, 60, 1f);
            for (int x = 28; x < 32; x++) for (int y = 0; y < 30; y++) for (int z = 20; z < 40; z++) g.Set(x, y, z, 1);
            for (int x = 10; x < 12; x++) for (int y = 0; y < 4; y++) for (int z = 20; z < 22; z++) g.Set(x, y, z, 1);
            var eyes = new[] { new Vector3(30f, 6f, 8f), new Vector3(10.5f, 3f, 8f), new Vector3(50f, 4f, 50f), new Vector3(29.5f, 10f, 25f) };
            foreach (var eye in eyes)
                for (float x = 2f; x < 58f; x += 7f)
                    for (float z = 2f; z < 58f; z += 7f)
                        foreach (float r in new[] { 0.5f, 1f, 3f })
                        {
                            bool hidden = EnemyCover.Hidden(g, eye, x, 2f, z, r, 1.5f, false);
                            Assert.AreEqual(!hidden, RadarRules.Sees(g, eye.x, eye.y, eye.z, x, 2f, z, r, 1.5f), $"eye {eye} body ({x}, {z}) r {r}");
                        }
        }

        // kr0 report f12b97b1: Trace's wave shows on the scope, running out with the street wave, then fades
        [Test]
        public void TraceWaveRunsOutWithTheStreetWaveThenFades()
        {
            float run = HlTune.PingWaveTime;
            Assert.Greater(Hardlight.Runtime.Feel.RadarFeel.PingAlphaAt(0f), 0.5f, "bright at the cast");
            Assert.Greater(Hardlight.Runtime.Feel.RadarFeel.PingAlphaAt(run), 0.3f, "still clear when the wave reaches its reach");
            Assert.AreEqual(0f, Hardlight.Runtime.Feel.RadarFeel.PingAlphaAt(Hardlight.Runtime.Feel.RadarFeel.PingLife), "gone after its life");
            Assert.AreEqual(0.5f, Hardlight.Runtime.Feel.RadarFeel.PingGrow(run * 0.5f, false), 1e-4f, "halfway out at half the run");
            Assert.AreEqual(1f, Hardlight.Runtime.Feel.RadarFeel.PingGrow(0f, true), "reduced effects: no growth");
        }
    }
}
