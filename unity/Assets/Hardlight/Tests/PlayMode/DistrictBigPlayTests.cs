using System.Collections;
using System.IO;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // The 1.8x district (kr0, 2026-11-03): a wave 4 fight holds 60 fps, and the layout captures kr0 asked for.
    // Captures go to the folder named in <temp>/hl-layout-capture.txt (art/hardlight); with no marker file they are skipped.
    public class DistrictBigPlayTests
    {
        HlRunner run; HlGame game;

        IEnumerator Load(bool waves)
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));   // never kr0's save
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null; yield return null;
            run = Object.FindFirstObjectByType<HlRunner>(); game = HlGame.Instance;
            Assert.NotNull(game, "the scene runs the loop");
            game.NewCampaign(); game.ShowGarage(); game.DropIn();
            yield return null;
            if (!waves) { run.Raid.WavesOn = false; run.Raid.Enemies.Clear(); run.Raid.Queue.Clear(); run.Paused = true; run.CameraFree = true; }
            for (int i = 0; i < 20; i++) yield return null;
        }

        [TearDown] public void After() { HlGame.SaveDirOverride = null; }

        [UnityTest, Timeout(300000)]
        public IEnumerator Wave4Fight_HoldsSixtyFps_OnTheBigDistrict()
        {
            yield return Load(true);
            run.Autopilot = true;
            run.Raid.DevSpliceRelays(); run.Raid.DevJumpWave(4);
            for (int i = 0; i < 180; i++) yield return null;   // let the drops land and the fight start
            int frames = 0; float total = 0, worst = 0; var times = new System.Collections.Generic.List<float>();
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 15f)
            {
                yield return null;
                float dt = Time.unscaledDeltaTime; frames++; total += dt; worst = Mathf.Max(worst, dt); times.Add(dt);
                if (dt > 0.1f) Debug.Log($"HLSTALL frame {Time.frameCount} {dt * 1000:0} ms tick {run.Raid.Tick} wave {run.Raid.Wave} dirty {DirtyColumns()} enemies {run.Raid.Enemies.Count}");
            }
            times.Sort(); float p99 = times[Mathf.Min(times.Count - 1, (int)(times.Count * 0.99f))];
            int alive = 0; foreach (var e in run.Raid.Enemies) if (e.Alive) alive++;
            var dv = Object.FindFirstObjectByType<DistrictView>();
            Debug.Log($"HLPERF wave {run.Raid.Wave} enemies {alive}: {frames / total:0.0} fps average over {total:0.0} s, worst frame {worst * 1000:0.0} ms, p99 {p99 * 1000:0.0} ms, district triangles {dv.Triangles}");
            Assert.Greater(frames / total, 60f, "average fps in a wave 4 fight");
        }

        static int DirtyColumns() { var g = HlGame.Instance == null ? null : Object.FindFirstObjectByType<HlRunner>().Raid.District.Grid; int n = 0; if (g != null) foreach (var d in g.Dirty) if (d) n++; return n; }

        static void Shot(string name)
        {
            var marker = Path.Combine(Path.GetTempPath(), "hl-layout-capture.txt");
            if (!File.Exists(marker)) return;
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(File.ReadAllText(marker).Trim(), name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Capture_LayoutBig()
        {
            yield return Load(false);
            var r = run.Raid; var lv = r.Level; var cam = run.Cam; var m = r.Mechs[0];
            int pc = lv.PlazaSt + RaidGen.St / 2;
            bool fog = RenderSettings.fog; RenderSettings.fog = false;

            // overview: from high above the middle of the district, looking down at 65 degrees
            cam.transform.SetPositionAndRotation(new Vector3(RaidGen.L * 0.5f, 520f, -150f), Quaternion.Euler(62f, 0f, 0f)); cam.fieldOfView = 50f;
            yield return null; yield return null; yield return new WaitForEndOfFrame(); Shot("layout-big-overview");
            RenderSettings.fog = fog;

            // avenue: standing in the centre lane under the deck, looking down it
            cam.transform.SetPositionAndRotation(new Vector3(lv.DeckX + lv.DeckW * 0.5f, 7f, 8f), Quaternion.Euler(8f, 0f, 0f)); cam.fieldOfView = 62f;
            yield return null; yield return null; yield return new WaitForEndOfFrame(); Shot("layout-big-avenue");

            // plaza: on the podium, looking east across the plaza to the vault
            cam.transform.SetPositionAndRotation(new Vector3(lv.PodX + 4f, RaidGen.PodY + 9f, pc - 20f), Quaternion.Euler(14f, 70f, 0f)); cam.fieldOfView = 62f;
            yield return null; yield return null; yield return new WaitForEndOfFrame(); Shot("layout-big-plaza");

            // street: the mech on the insertion street, the chase camera behind it, looking east
            run.CameraFree = false; run.Paused = false;
            r.DevTeleport(m, 40f, lv.InsertSt + RaidGen.St * 0.5f);
            run.Chase.Yaw = 90f; run.Chase.Pitch = 12f;
            for (int i = 0; i < 40; i++) yield return null;
            yield return new WaitForEndOfFrame(); Shot("layout-big-street");
            run.Paused = true;
        }
    }
}
