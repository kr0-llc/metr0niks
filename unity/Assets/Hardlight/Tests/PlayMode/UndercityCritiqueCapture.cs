#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // Undercity critique captures (thread "Critique and plan Hardlight Undercity visuals", 2026-12-01; run by hand, never in a suite). Env: UCCR_OUT
    // (folder). Read-only on the game: the raid is paused, waves off, the camera free. Shoots the stations below at night (the Undercity default) and a
    // few by day: shoulder lens (the default camera, rebuilt from CameraViews: 12.6 m back, 7.6 m up, 6.6 m right, pitch 12, FOV 60), eye-level frames
    // for clearances and sign reading, high corner views for the edges and roads, and an orthographic top-down. The plan's tasks
    // (design/plans/2026-12-01-undercity-visual-plan.md) reuse these stations for their before and after frames: keep the names stable.
    [Explicit("capture harness: needs a GPU and UCCR_OUT")]
    public class UndercityCritiqueCapture
    {
        public enum Lens { Shoulder, Eye, Free }

        // name, lens, mech (feet), yaw; Free: cam position and pitch, FOV
        public static readonly (string Name, Lens Lens, Vector3 Mech, float Yaw, Vector3 Cam, float Pitch, float Fov)[] Views =
        {
            // edges: what the player sees at each side
            ("e1-west-insertion", Lens.Shoulder, new Vector3(30f, 1f, 418f), 270f, default, 0f, 0f),
            ("e1b-west-spine-end", Lens.Shoulder, new Vector3(25f, 1f, 205f), 270f, default, 0f, 0f),
            ("e2-north-edge", Lens.Shoulder, new Vector3(200f, 1f, 470f), 0f, default, 0f, 0f),
            ("e3-east-edge-podium", Lens.Shoulder, new Vector3(730f, 21f, 262f), 90f, default, 0f, 0f),
            ("e4-south-edge", Lens.Shoulder, new Vector3(160f, 1f, 40f), 180f, default, 0f, 0f),
            ("e5-avenue-south-end", Lens.Shoulder, new Vector3(450f, 1f, 40f), 180f, default, 0f, 0f),
            ("e6-avenue-north-end", Lens.Shoulder, new Vector3(450f, 1f, 470f), 0f, default, 0f, 0f),
            // high corners and top-down: the edges and the road network at once
            ("h1-high-sw", Lens.Free, new Vector3(160f, 1f, 205f), 45f, new Vector3(-80f, 150f, -80f), 32f, 60f),
            ("h2-high-se", Lens.Free, new Vector3(450f, 1f, 205f), -45f, new Vector3(850f, 150f, -80f), 32f, 60f),
            ("h3-high-ne", Lens.Free, new Vector3(450f, 1f, 300f), -135f, new Vector3(850f, 150f, 590f), 32f, 60f),
            ("h4-high-nw", Lens.Free, new Vector3(160f, 1f, 300f), 135f, new Vector3(-80f, 150f, 590f), 32f, 60f),
            // roads: junctions, kerbs, markings, street ends
            ("r1-spine-junction", Lens.Shoulder, new Vector3(270f, 1f, 205f), 90f, default, 0f, 0f),
            ("r2-avenue-junction", Lens.Shoulder, new Vector3(450f, 1f, 80f), 0f, default, 0f, 0f),
            ("r3-row-street-87", Lens.Shoulder, new Vector3(120f, 1f, 97f), 90f, default, 0f, 0f),
            ("r4-west-ramp", Lens.Shoulder, new Vector3(313f, 1f, 400f), 180f, default, 0f, 0f),
            ("r5-deck-top", Lens.Shoulder, new Vector3(347f, 15f, 330f), 0f, default, 0f, 0f),
            ("r6-podium-approach", Lens.Shoulder, new Vector3(480f, 1f, 262f), 90f, default, 0f, 0f),
            ("r7-slum-lane", Lens.Shoulder, new Vector3(140f, 1f, 280f), 0f, default, 0f, 0f),
            // clearances: eye level (4.55 m, the mech's torso), the mech standing under the structure for scale
            ("c1-under-deck-relay", Lens.Eye, new Vector3(330f, 1f, 470f), 0f, new Vector3(330f, 4.55f, 440f), 4f, 70f),
            ("c2-under-deck-mid", Lens.Eye, new Vector3(347f, 1f, 300f), 0f, new Vector3(347f, 4.55f, 270f), 4f, 70f),
            ("c3-walled-gateway", Lens.Eye, new Vector3(244f, 1f, 232f), 0f, new Vector3(244f, 4.55f, 205f), 6f, 70f),
            ("c4-skybridge-262", Lens.Eye, new Vector3(269f, 1f, 159f), 0f, new Vector3(269f, 4.55f, 130f), 6f, 70f),
            ("c5-bridge-158", Lens.Eye, new Vector3(167f, 1f, 170f), 0f, new Vector3(167f, 4.55f, 140f), 6f, 70f),
            ("c6-lane-cables", Lens.Eye, new Vector3(140f, 1f, 300f), 0f, new Vector3(140f, 4.55f, 270f), 8f, 70f),
            ("c7-market-overhead", Lens.Eye, new Vector3(175f, 1f, 212f), 90f, new Vector3(145f, 4.55f, 212f), 8f, 70f),
            ("c8-street-banners", Lens.Eye, new Vector3(100f, 1f, 205f), 90f, new Vector3(70f, 4.55f, 205f), 8f, 70f),
            // ads: are they facing the street, readable from the play view
            ("a1-screen-street-x440", Lens.Shoulder, new Vector3(458.3f, 1f, 105f), 0f, default, 0f, 0f),
            ("a2-market-screens", Lens.Shoulder, new Vector3(120f, 1f, 205f), 90f, default, 0f, 0f),
            ("a3-hologram-from-avenue", Lens.Shoulder, new Vector3(470f, 1f, 230f), 45f, default, 0f, 0f),
            ("a4-megablock-state-screens", Lens.Shoulder, new Vector3(420f, 1f, 300f), 90f, default, 0f, 0f),
            ("a5-slum-signs-eye", Lens.Eye, new Vector3(100f, 1f, 300f), 0f, new Vector3(100f, 4.55f, 265f), 6f, 70f),
            ("a6-podium-plaza", Lens.Shoulder, new Vector3(600f, 21f, 200f), 60f, default, 0f, 0f),
            ("a7-kerb-strip-boards", Lens.Shoulder, new Vector3(270f, 1f, 300f), 90f, default, 0f, 0f),
        };

        static readonly string[] DayToo = { "h1-high-sw", "h3-high-ne", "r1-spine-junction", "c1-under-deck-relay", "a7-kerb-strip-boards" };

        // the shoulder lens (CameraViews.For Shoulder on the play defaults: 21 x 0.6 back, 9.5 x 0.8 up, 4.2 + 2.4 right)
        static void ShoulderLens(Vector3 mech, float yaw, out Vector3 pos, out Quaternion rot)
        {
            var q = Quaternion.Euler(0f, yaw, 0f); var fwd = q * Vector3.forward; var right = q * Vector3.right;
            pos = mech - fwd * 12.6f + right * 6.6f + Vector3.up * 7.6f;
            rot = Quaternion.Euler(12f, yaw, 0f);
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator Capture()
        {
            var outDir = System.Environment.GetEnvironmentVariable("UCCR_OUT"); Assert.IsNotEmpty(outDir);
            Directory.CreateDirectory(outDir);
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/HardlightRaid.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var run = Object.FindFirstObjectByType<HlRunner>(); var game = HlGame.Instance;
            game.NewCampaign(); game.ShowGarage(); game.DropIn(); yield return null;
            run.Raid.WavesOn = false; run.Raid.Enemies.Clear(); run.Raid.Queue.Clear(); run.Paused = true; run.CameraFree = true; Time.timeScale = 0f;
            for (int i = 0; i < 20; i++) yield return null;
            var cam = run.Cam; var rt = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
            var d = run.Raid.District;
            Debug.Log("UCCR district " + d.Level.Profile + " t " + Time.timeSinceLevelLoad);
            float far0 = cam.farClipPlane;

            IEnumerator Render(string file)
            {
                { float t0 = Time.realtimeSinceStartup; int f = 0; while (f++ < 8 || Time.realtimeSinceStartup - t0 < 1.0f) yield return null; }
                var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
                int dc = UnityEditor.UnityStats.drawCalls, tr = UnityEditor.UnityStats.triangles;
                var old = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = old;
                cam.targetTexture = prev;
                File.WriteAllBytes(Path.Combine(outDir, file + ".jpg"), tex.EncodeToJPG(85)); Object.Destroy(tex);
                Debug.Log($"UCCR shot {file} cam {cam.transform.position} rot {cam.transform.eulerAngles} fov {cam.fieldOfView} draws {dc} tris {tr}");
            }

            IEnumerator Shot(string prefix, (string Name, Lens Lens, Vector3 Mech, float Yaw, Vector3 Cam, float Pitch, float Fov) v)
            {
                var m0 = run.Raid.Mechs[0]; m0.X = v.Mech.x; m0.Y = v.Mech.y; m0.Z = v.Mech.z; m0.Grounded = true; run.Actors.Stand(0, v.Mech);
                cam.orthographic = false;
                if (v.Lens == Lens.Shoulder)
                {
                    ShoulderLens(v.Mech, v.Yaw, out var p, out var r); cam.transform.SetPositionAndRotation(p, r); cam.fieldOfView = 60f; cam.farClipPlane = far0;
                }
                else
                {
                    float yaw = v.Lens == Lens.Eye ? v.Yaw : v.Yaw;
                    cam.transform.SetPositionAndRotation(v.Cam, Quaternion.Euler(v.Pitch, yaw, 0f)); cam.fieldOfView = v.Fov;
                    cam.farClipPlane = v.Lens == Lens.Free ? Mathf.Max(far0, 1500f) : far0;
                }
                yield return Render(prefix + "--" + v.Name);
            }

            IEnumerator TopDown(string prefix)
            {
                var m0 = run.Raid.Mechs[0]; m0.X = 384f; m0.Y = 1f; m0.Z = 256f; run.Actors.Stand(0, new Vector3(384f, 1f, 256f));
                cam.orthographic = true; cam.orthographicSize = 266f; cam.farClipPlane = 1500f;
                cam.transform.SetPositionAndRotation(new Vector3(384f, 400f, 256f), Quaternion.Euler(90f, 0f, 0f));
                yield return Render(prefix + "--t0-topdown");
                cam.orthographic = false; cam.farClipPlane = far0;
            }

            LookProfile.SetNight(NightMode.On); for (int i = 0; i < 30; i++) yield return null;
            foreach (var v in Views) yield return Shot("night", v);
            yield return TopDown("night");

            LookProfile.SetNight(NightMode.Off); for (int i = 0; i < 30; i++) yield return null;
            foreach (var v in Views) if (System.Array.IndexOf(DayToo, v.Name) >= 0) yield return Shot("day", v);
            yield return TopDown("day");

            // the planned screens and holograms, for the ad placement check
            foreach (var h in UndercityLandmark.PlanHolos(d)) Debug.Log($"UCCR holo {h.Name} at {h.Foot}");
            foreach (var s in UndercityLandmark.PlanScreens(d)) Debug.Log($"UCCR screen look {s.Look} route {s.Route} market {s.Market} mast {s.Mast} pos {s.Pos} n {s.N} {s.W}x{s.H} cant {s.Cant}");

            LookProfile.SetNight(NightMode.Auto);
            cam.orthographic = false; cam.farClipPlane = far0;
            rt.Release(); Time.timeScale = 1f; HlGame.SaveDirOverride = null;
        }
    }
}
#endif
