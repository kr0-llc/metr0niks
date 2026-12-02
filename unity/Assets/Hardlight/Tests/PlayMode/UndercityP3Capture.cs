#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // Undercity polish round P3 Look captures (tech-artist build 2026-11-30; run by hand, never in a suite). Env: P3_OUT (folder). At night, 1280 x 720,
    // the same lenses with the seven P3 switches off (<out>/before--*) and on (<out>/after--*): the night street with holograms and ads (TopDown,
    // pitch 40, FOV 52, the holograms-and-ads review's lenses), a drone and its orbs, a drone right at the live chase lens, and the Juggernaut behind
    // the mech under the live TopDown chase. Enemies are frozen (dev Freeze, God); the sim ticks a few frames only so the views build.
    [Explicit("capture harness: needs a GPU and P3_OUT")]
    public class UndercityP3Capture
    {
        static readonly string[] P3 = { "orbred", "lensnear", "bosslift", "hudkeep", "holostreet", "holocap", "adread" };
        const int W = 1280, H = 720;

        static readonly (string Name, Vector3 Mech, Vector3 Cam, float Yaw)[] Street =
        {
            ("04-megablock-row-x440", new Vector3(440f, 1f, 110f), new Vector3(440f, 49.37f, 86.92f), 0f),
            ("07-state-plaza", new Vector3(600f, 21f, 200f), new Vector3(579.83f, 44.54f, 188.36f), 60f),
            ("07b-avenue-x470", new Vector3(470f, 1f, 262f), new Vector3(446.71f, 24.54f, 262f), 90f),
            ("08-ad-screen-street", new Vector3(458.3f, 1f, 125.5f), new Vector3(467.4f, 13.36f, 129.54f), -113.9625f),
            ("09-ad-screen-market", new Vector3(145.19f, 1f, 210.19f), new Vector3(128.72f, 24.54f, 193.72f), 45f),
            ("h-avenue", new Vector3(440.5f, 1f, 262.5f), new Vector3(417.21f, 24.54f, 262.5f), 90f),
            ("h-liberation-road", new Vector3(175.5f, 1f, 205.5f), new Vector3(152.21f, 24.54f, 205.5f), 90f),
        };

        [UnityTest, Timeout(1800000)]
        public IEnumerator Capture()
        {
            var outDir = System.Environment.GetEnvironmentVariable("P3_OUT"); Assert.IsNotEmpty(outDir);
            Directory.CreateDirectory(outDir);
            var log = new System.Text.StringBuilder();
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var run = Object.FindFirstObjectByType<HlRunner>(); var game = HlGame.Instance;
            game.NewCampaign(); game.ShowGarage(); game.DropIn(); yield return null;
            var raid = run.Raid;
            raid.WavesOn = false; raid.Enemies.Clear(); raid.Queue.Clear(); raid.Dev.Freeze = true; raid.Dev.God = true;
            run.Paused = true; run.CameraFree = true; Time.timeScale = 1f;
            for (int i = 0; i < 20; i++) yield return null;
            var cam = run.Cam; var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            log.AppendLine("P3 district " + raid.District.Level.Profile + " kind " + raid.Spec?.Kind);

            void Shoot(string dir, string name)
            {
                var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
                int dc = UnityEditor.UnityStats.drawCalls, sp = UnityEditor.UnityStats.setPassCalls;
                var old = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = old;
                cam.targetTexture = prev;
                File.WriteAllBytes(Path.Combine(outDir, dir + "--" + name + ".jpg"), tex.EncodeToJPG(88));
                // the orb's hue where one is in frame: the reddest saturated pixel's colour (a hint for the hue check, not a rule)
                Color best = Color.black; float bestK = 0f;
                if (name.Contains("drone"))
                    foreach (var c in tex.GetPixels()) { float k = c.r - Mathf.Max(c.g, c.b); if (k > bestK) { bestK = k; best = c; } }
                Object.Destroy(tex);
                log.AppendLine($"shot {dir}/{name} cam {cam.transform.position} rot {cam.transform.eulerAngles} near {cam.nearClipPlane:0.00} draws {dc} setpass {sp}" + (bestK > 0f ? $" reddest #{ColorUtility.ToHtmlStringRGB(best)}" : ""));
            }

            IEnumerator Ticks(int n)
            {   // a few sim ticks (enemies frozen) so new enemies get views and moved ones are captured
                run.Paused = false; for (int i = 0; i < n; i++) yield return null; run.Paused = true; yield return null;
            }

            IEnumerator Static(string dir, string name, Vector3 m, Vector3 pos, float yaw, float pitch = 40f)
            {
                run.CameraFree = true;
                var m0 = raid.Mechs[0]; m0.X = m.x; m0.Y = m.y; m0.Z = m.z; m0.Grounded = true; run.Actors.Stand(0, m);
                cam.transform.SetPositionAndRotation(pos, Quaternion.Euler(pitch, yaw, 0f)); cam.fieldOfView = 52f; cam.nearClipPlane = 0.5f;
                { float t0 = Time.realtimeSinceStartup; int f = 0; while (f++ < 8 || Time.realtimeSinceStartup - t0 < 1.0f) yield return null; }
                cam.transform.SetPositionAndRotation(pos, Quaternion.Euler(pitch, yaw, 0f)); cam.fieldOfView = 52f;
                Shoot(dir, name);
            }

            IEnumerator Live(string dir, string name, int frames)
            {
                run.CameraFree = false;
                float t0 = Time.realtimeSinceStartup;
                for (int i = 0; i < frames || Time.realtimeSinceStartup - t0 < 1.5f; i++) yield return null;   // batchmode frames are short: the lens eases on real time
                Shoot(dir, name);
            }

            foreach (bool on in new[] { false, true })
            {
                string dir = on ? "after" : "before";
                LookProfile.SetNight(NightMode.On);
                foreach (var s in P3) LookProfile.Set(s, on && s != "holostreet");   // after: the P3 defaults (holostreet off; its own frames below)
                for (int i = 0; i < 30; i++) yield return null;
                // 1. the night street: holograms and ads, and the skyline figure from the market at a low pitch (the playtest's frame 47 angle)
                foreach (var v in Street) yield return Static(dir, v.Name, v.Mech, v.Cam, v.Yaw);
                yield return Static(dir, "holo-landmark-from-avenue", new Vector3(470f, 1f, 262f), new Vector3(446.71f, 14f, 262f), 90f, 12f);
                if (on)
                {
                    LookProfile.Set("holostreet", true); for (int i = 0; i < 30; i++) yield return null;
                    foreach (var v in Street) if (v.Name.StartsWith("h-")) yield return Static("holostreet-on", v.Name, v.Mech, v.Cam, v.Yaw);
                    LookProfile.Set("holostreet", false); for (int i = 0; i < 30; i++) yield return null;
                }
                // 2. a drone at night and its orbs, at the Liberation insertion (TopDown lens, 18 m ahead)
                raid.Enemies.Clear(); raid.Orbs.Clear();
                var feet = new Vector3(60.5f, 1f, 205.5f);
                var dr = raid.SpawnAt(EnemyKind.Drone, false, feet.x + 18f, feet.z + 3f);
                dr.Dropping = false; dr.X = feet.x + 18f; dr.Z = feet.z + 3f; dr.Y = feet.y + 8f;
                yield return Ticks(3);
                dr.Dropping = false; dr.Y = feet.y + 8f;
                for (int k = 0; k < 3; k++) raid.Orbs.Add(new Orb { X = feet.x + 14f - k * 4f, Y = feet.y + 6.5f - k * 1.2f, Z = feet.z + 2f, Life = 999f, From = dr.Id });
                yield return Ticks(2);
                yield return Static(dir, "drone-night", feet, feet + new Vector3(-23.29f, 23.54f, 0f), 90f);
                // 3. a drone right at the live chase lens (TopDown)
                raid.Orbs.Clear();
                var m0 = raid.Mechs[0]; m0.X = feet.x; m0.Y = feet.y; m0.Z = feet.z; run.Actors.Stand(0, feet);
                run.Chase.View = CameraView.TopDown; run.Chase.Yaw = 90f; run.Chase.Pitch = 45f; run.Chase.SnapLens();
                run.CameraFree = false; for (int i = 0; i < 20; i++) yield return null;
                var lens = cam.transform.position; var fwd = cam.transform.forward;
                var at = lens + fwd * 5f;
                dr.Dropping = false; dr.X = at.x; dr.Z = at.z; dr.Y = at.y - 1f;
                yield return Ticks(2);
                yield return Live(dir, "lens-near-drone", 10);
                log.AppendLine($"  lens {lens} drone {new Vector3(dr.X, dr.Y, dr.Z)}");
                raid.Enemies.Clear();
                yield return Ticks(2);
                run.CameraFree = true;
            }
            // 4. the boss camera repro (review 2026-11-30 must-fix 2): the Juggernaut 6 and 9 m behind the mech, TopDown and Chase, `look bosslift`
            // off then on (the other P3 switches on). Logged: the lift, the lens, whether the lens is inside the boss's body, the mech's place in frame.
            foreach (var s in P3) LookProfile.Set(s, s != "holostreet");
            {
                var feet = new Vector3(60.5f, 1f, 205.5f);
                var m0 = raid.Mechs[0]; m0.X = feet.x; m0.Y = feet.y; m0.Z = feet.z; run.Actors.Stand(0, feet);
                raid.Enemies.Clear(); raid.Orbs.Clear();
                var boss = raid.SpawnAt(EnemyKind.Boss, false, feet.x - 8f, feet.z);
                boss.Dropping = false; boss.Y = feet.y;
                yield return Ticks(4);
                foreach (var view in new[] { CameraView.TopDown, CameraView.Chase })
                    foreach (float behind in new[] { 6f, 9f })
                        foreach (bool lift in new[] { false, true })
                        {
                            LookProfile.Set("bosslift", lift);
                            game.CameraIndex = (int)view; run.Chase.View = view; run.Chase.Yaw = 90f; run.Chase.Pitch = view == CameraView.TopDown ? 45f : 12f; run.Chase.SnapLens();
                            boss.Dropping = false; boss.X = feet.x - behind; boss.Z = feet.z; boss.Y = feet.y;
                            m0.X = feet.x; m0.Y = feet.y; m0.Z = feet.z;
                            yield return Ticks(2);
                            string name = $"boss-{(view == CameraView.TopDown ? "topdown" : "chase")}-{behind:0}m";
                            yield return Live(lift ? "bosslift-on" : "bosslift-off", name, 45);
                            var lens = cam.transform.position; float dx = lens.x - boss.X, dz = lens.z - boss.Z;
                            bool inside = Mathf.Sqrt(dx * dx + dz * dz) < boss.R * ChaseCamera.BossMeshK && lens.y < boss.Y + boss.H;
                            var vp = cam.WorldToViewportPoint(feet + Vector3.up * 5f);
                            log.AppendLine($"  {name} bosslift {(lift ? "on" : "off")}: view {run.Chase.View} lift {run.Chase.Lift:0} shown {run.Chase.ShownDistance:0.0} lens {lens} near {cam.nearClipPlane:0.00} lens-in-boss {inside} mech-chest-viewport ({vp.x:0.00}, {vp.y:0.00}, z {vp.z:0.0}) mech-hidden {run.LensHide.Hidden}");
                        }
                raid.Enemies.Clear(); yield return Ticks(2);
            }
            LookProfile.SetAll(true);
            File.WriteAllText(Path.Combine(outDir, "run.log"), log.ToString());
            rt.Release(); Time.timeScale = 1f; HlGame.SaveDirOverride = null;
        }
    }
}
#endif
