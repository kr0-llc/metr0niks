#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // Netsight vision look (HlNetsightVision, the Wire mock kr0 chose 2026-12-03): First Light under the current look, then under vision. Look study, side branch only; needs NW_OUT.
    [Explicit("capture harness: needs a GPU and NW_OUT")]
    public class NetWorldCapture
    {
        static readonly string[] Profiles = { "current", "vision" };   // current = the Flat look
        [UnityTest, Timeout(1800000)]
        public IEnumerator Capture()
        {
            var outDir = System.Environment.GetEnvironmentVariable("NW_OUT"); Assert.IsNotEmpty(outDir); Directory.CreateDirectory(outDir);
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var run = Object.FindFirstObjectByType<HlRunner>(); var game = HlGame.Instance;
            game.NewCampaign(); game.ShowGarage(); game.DropIn(); yield return null;   // a new campaign drops into First Light
            Debug.Log("NW district " + run.Raid.District.Level.Profile);
            run.Raid.WavesOn = false; run.Raid.Enemies.Clear(); run.Raid.Queue.Clear(); run.Paused = true; run.CameraFree = true; Time.timeScale = 0f;
            LookProfile.SetShader(ShaderLook.Flat);
            for (int i = 0; i < 20; i++) yield return null;
            var cam = run.Cam; var rt = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            var log = new List<string>();
            var m0 = run.Raid.Mechs[0]; var s = new Vector3(m0.X, m0.Y, m0.Z); Debug.Log("NW insertion " + s);
            float y = s.y;
            var cams = run.Raid.LibCameras; Debug.Log("NW lib cameras " + cams.Count);
            Vector3 camAt = cams.Count > 0 ? new Vector3(cams[0].X, y, cams[0].Z) : s;
            if (cams.Count > 0) Debug.Log($"NW camera0 {cams[0].X:0},{cams[0].Y:0},{cams[0].Z:0}");
            var views = new (string Name, Vector3 Mech, Vector3 Look, bool Night)[]
            {
                ("camera", camAt, camAt + Vector3.up * (cams.Count > 0 ? cams[0].Y - y - 2f : 3f), false),
                ("camera-night", camAt, camAt + Vector3.up * (cams.Count > 0 ? cams[0].Y - y - 2f : 3f), true),
                ("drop", s, s + Vector3.up * 2f, false),
                ("main-street", new Vector3(150, y, 118), new Vector3(165, y + 2, 118), false),
                ("north-lane", new Vector3(120, y, 224), new Vector3(135, y + 2, 224), false),
                ("enemies", new Vector3(110, y, 118), new Vector3(122, y + 2, 118), false),
                ("hazard", new Vector3(132, y, 106), new Vector3(140, y + 1, 106), false),
                ("hazard-night", new Vector3(132, y, 106), new Vector3(140, y + 1, 106), true),
                ("drop-night", s, s + Vector3.up * 2f, true),
                ("enemies-night", new Vector3(110, y, 118), new Vector3(122, y + 2, 118), true),
            };
            // a line-up of enemy kinds in front of the enemies view (sim stays paused; the views draw them)
            var lineup = new (Hardlight.Sim.EnemyKind K, bool Elite, float X, float Z)[]
            { (Hardlight.Sim.EnemyKind.Drone, false, 120, 112), (Hardlight.Sim.EnemyKind.Walker, false, 122, 122), (Hardlight.Sim.EnemyKind.Sniper, false, 128, 114),
              (Hardlight.Sim.EnemyKind.Bulwark, false, 130, 124), (Hardlight.Sim.EnemyKind.Walker, true, 136, 117), (Hardlight.Sim.EnemyKind.Tick, false, 117, 118) };
            run.Raid.Dev.Freeze = true; foreach (var e in lineup) { var en = run.Raid.SpawnAt(e.K, e.Elite, e.X, e.Z); en.Dropping = false; if (e.K != Hardlight.Sim.EnemyKind.Drone) en.Y = y; }
            // a real slag pool and an Overclock pod on the floor (the views read Raid.Pools and Raid.Pods), and a stand-in vault crate named like the vault views
            run.Raid.Pools.Add(new Hardlight.Sim.SlagPool { Id = 1, X0 = 138, Z0 = 100, X1 = 148, Z1 = 112, Y = y, Age = 0, Life = 100000 });
            run.Raid.Pods.Add(new Hardlight.Sim.Pod { Id = 99, Type = Metr0niks.Core.PodType.Overclock, X = 133, Y = y, Z = 112, Drop = 0, T = 0 });
            { var crate = GameObject.CreatePrimitive(PrimitiveType.Cube); crate.name = "vault cache stand-in"; crate.transform.position = new Vector3(140, y + 1f, 114); crate.transform.localScale = new Vector3(2.5f, 2f, 2.5f); Object.Destroy(crate.GetComponent<Collider>()); }
            run.StepTicks(30);
            for (int i = 0; i < 10; i++) yield return null;
            foreach (var en in run.Raid.Enemies) Debug.Log($"NW enemy {en.Kind} {en.X:0},{en.Y:0},{en.Z:0} alive {en.Alive}");

            IEnumerator Shot(string name, Vector3 m, Vector3 look)
            {
                var mm = run.Raid.Mechs[0]; mm.X = m.x; mm.Y = m.y; mm.Z = m.z; mm.Grounded = true; run.Actors.Stand(0, m);
                var pos = m - Vector3.right * 21f + Vector3.up * 17f;
                cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos)); cam.fieldOfView = 52f;
                { float t0 = Time.realtimeSinceStartup; int f = 0; while (f++ < 8 || Time.realtimeSinceStartup - t0 < 1.0f) yield return null; }
                var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
                int dc = UnityEditor.UnityStats.drawCalls, tr = UnityEditor.UnityStats.triangles;
                var old = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = old;
                cam.targetTexture = prev;
                File.WriteAllBytes(Path.Combine(outDir, name + ".jpg"), tex.EncodeToJPG(82)); Object.Destroy(tex);
                log.Add($"{name}: draws {dc} tris {tr}"); Debug.Log($"NW shot {name} draws {dc} tris {tr}");
            }

            void Bench(string p)
            {
                // rough frame cost at the last view: 60 renders, then a readback so the GPU has finished; median of 3
                var prev = cam.targetTexture; cam.targetTexture = rt; var ms = new List<double>();
                var tex = new Texture2D(4, 4, TextureFormat.RGB24, false);
                for (int k = 0; k < 4; k++)
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    for (int i = 0; i < 60; i++) cam.Render();
                    var old = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 4, 4), 0, 0); tex.Apply(); RenderTexture.active = old;
                    if (k > 0) ms.Add(sw.Elapsed.TotalMilliseconds / 60.0);
                }
                cam.targetTexture = prev; Object.Destroy(tex); ms.Sort();
                log.Add($"perf {p}: {ms[1]:F2} ms/frame (1600x900, 4xMSAA, enemies view)"); Debug.Log($"NW perf {p} {ms[1]:F2}");
            }

            foreach (bool night in new[] { false, true })
            {
                LookProfile.SetNight(night ? NightMode.On : NightMode.Off); LookProfile.Rain = false; LookProfile.RainSet = true;
                for (int i = 0; i < 30; i++) yield return null;
                foreach (var p in Profiles)
                {
                    LookProfile.SetShader(ShaderLook.Flat);
                    HlNetsightVision.Set(p == "vision", 0f);
                    for (int i = 0; i < 12; i++) yield return null;
                    if (p == "vision") Debug.Log("NW vision active " + HlNetsightVision.Active);
                    foreach (var v in views)
                        if (v.Night == night) yield return Shot(v.Name + "--" + p, v.Mech, v.Look);
                    if (!night) Bench(p);
                }
            }
            HlNetsightVision.Set(false, 0f); LookProfile.SetNight(NightMode.Off);
            {   // the real Tab overview for reference
                run.Raid.Dev.Freeze = false; run.CameraFree = false; run.Paused = false; Time.timeScale = 1f;
                run.ScriptedInput = new Hardlight.Sim.PilotInput { Buttons = Hardlight.Sim.PilotInput.Netsight };
                float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 3f) yield return null;
                Debug.Log("NW netsight open " + run.Net.Open + " blend " + run.Chase.Netsight);
                var prev = run.Cam.targetTexture; run.Cam.targetTexture = rt; run.Cam.Render();
                var old = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = old;
                run.Cam.targetTexture = prev;
                File.WriteAllBytes(Path.Combine(outDir, "netsight-real.jpg"), tex.EncodeToJPG(82)); Object.Destroy(tex);
                run.ScriptedInput = null;
            }
            File.WriteAllLines(Path.Combine(outDir, "draws.txt"), log);
            rt.Release(); Time.timeScale = 1f; HlGame.SaveDirOverride = null;
        }
    }
}
#endif
