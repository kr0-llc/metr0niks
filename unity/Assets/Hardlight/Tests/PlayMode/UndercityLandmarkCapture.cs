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
    // S9 captures of the Undercity landmark (run by hand, never in a suite). Env: UCLOOK_OUT (folder), UCLOOK_ONLY (comma list of shot names,
    // default all), UCLOOK_NIGHT (1: look night on, with rain). Shots: 01 05 14 C1 (the tour's cameras), the same with -view (camera level,
    // the figure in frame), podium and podium-far (inside and past 60 m), street440, market; each with the landmark off as <name>-before.
    [Explicit("capture harness: needs a GPU and UCLOOK_OUT")]
    public class UndercityLandmarkCapture
    {
        [UnityTest, Timeout(900000)]
        public IEnumerator Capture()
        {
            var outDir = System.Environment.GetEnvironmentVariable("UCLOOK_OUT"); Assert.IsNotEmpty(outDir); Directory.CreateDirectory(outDir);
            var only = System.Environment.GetEnvironmentVariable("UCLOOK_ONLY"); var want = string.IsNullOrEmpty(only) ? null : new HashSet<string>(only.Split(','));
            bool night = System.Environment.GetEnvironmentVariable("UCLOOK_NIGHT") == "1";
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var run = Object.FindFirstObjectByType<HlRunner>(); var game = HlGame.Instance;
            game.NewCampaign(); game.ShowGarage(); game.DropIn(); yield return null;
            run.Raid.WavesOn = false; run.Raid.Enemies.Clear(); run.Raid.Queue.Clear(); run.Paused = true; run.CameraFree = true; Time.timeScale = 0f;   // the sim stands still: a long batch frame would run the raid into its loss and quit
            for (int i = 0; i < 20; i++) yield return null;
            Debug.Log("S9 ready frame " + Time.frameCount + " t " + Time.realtimeSinceStartup); var cam = run.Cam; var root = GameObject.Find(UndercityLandmark.RootName); Assert.NotNull(root, "the Undercity mounts the landmark");
            foreach (var s in UndercityLandmark.PlanScreens(run.Raid.District)) Debug.Log($"S9 screen look {s.Look} market {s.Market} mast {s.Mast} pos {s.Pos} n {s.N} {s.W}x{s.H}");
            LookProfile.SetNight(night ? NightMode.On : NightMode.Off); LookProfile.Rain = night;
            for (int i = 0; i < 20; i++) yield return null;
            var rt = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            string sfx = night ? "-night" : "";

            IEnumerator Shot(string name, bool landmark, Vector3 pos, Vector3 look, float fov)
            {
                if (want != null && !want.Contains(name)) yield break;
                { var h = root.transform.Find("hologram"); if (h) { var r = h.GetComponent<MeshRenderer>(); var mf = h.GetComponent<MeshFilter>(); Debug.Log($"S9 holo pos {h.position} scale {h.localScale} rot {h.rotation.eulerAngles} enabled {r.enabled} visible {r.isVisible} bounds {r.bounds} verts {mf.sharedMesh.vertexCount} tris {mf.sharedMesh.triangles.Length / 3} shader {r.sharedMaterial.shader.name} cam {(Camera.main ? Camera.main.name : "none")} layer {h.gameObject.layer}"); } else Debug.Log("S9 holo missing"); }
                Debug.Log($"S9 begin {name} frame {Time.frameCount} t {Time.realtimeSinceStartup:0.0}");
                root.SetActive(landmark);
                cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos)); cam.fieldOfView = fov;
                for (int i = 0; i < 3; i++) yield return null;
                // no WaitForEndOfFrame: it never fires in batch mode; the camera renders itself into the texture below
                Debug.Log("S9 eof frame " + Time.frameCount); var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
                { var hh = root.transform.Find("hologram"); var rr = hh.GetComponent<MeshRenderer>(); var bb = rr.bounds; var vp = cam.WorldToViewportPoint(bb.center); Debug.Log($"S9 holo after render visible {rr.isVisible} far {cam.farClipPlane} near {cam.nearClipPlane} mask {cam.cullingMask} viewport {vp} camPos {cam.transform.position} holoRot {hh.rotation.eulerAngles} timeScale {Time.timeScale}"); }
                int dc = UnityEditor.UnityStats.drawCalls, tr = UnityEditor.UnityStats.triangles;
                var old = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = old;
                cam.targetTexture = prev;
                File.WriteAllBytes(Path.Combine(outDir, name + (landmark ? "" : "-before") + sfx + ".jpg"), tex.EncodeToJPG(72)); Object.Destroy(tex);
                Debug.Log($"S9 shot {name}{(landmark ? "" : "-before")}{sfx} draws {dc} tris {tr}");
            }
            Vector3 Chase(Vector3 m) => m - Vector3.right * 21f + Vector3.up * 17f;
            var st = new (string n, Vector3 m)[] { ("01", new Vector3(14, 1, 418)), ("05", new Vector3(140, 1, 205)), ("14", new Vector3(210, 1, 258)) };
            var holo = new Vector3(672, 120, 262);
            foreach (var (n, m) in st) yield return Shot(n, true, Chase(m), m + Vector3.up * 2f, 52f);
            foreach (var (n, m) in st) yield return Shot(n + "-view", true, Chase(m) + Vector3.up * 14f, holo, 52f);
            yield return Shot("C1", true, new Vector3(-40, 120, -40), new Vector3(384, 0, 256), 60f);
            yield return Shot("C1-view", true, new Vector3(120, 60, 120), holo, 60f);
            yield return Shot("slum-street", true, new Vector3(250, 4, 262), new Vector3(330, 14, 262), 62f);
            yield return Shot("slum-street-up", true, new Vector3(250, 4, 262), holo, 62f);
            yield return Shot("avenue-up", true, new Vector3(470, 5, 262), holo, 62f);
            yield return Shot("podium", true, new Vector3(640, 24, 250), new Vector3(672, 90, 262), 60f);
            yield return Shot("podium-100m", true, new Vector3(572, 24, 250), new Vector3(672, 90, 262), 60f);
            yield return Shot("street440", true, new Vector3(452, 5, 100), new Vector3(452, 14, 180), 62f);
            yield return Shot("market", true, new Vector3(150, 5, 205), new Vector3(120, 12, 205), 62f);
            if (System.Environment.GetEnvironmentVariable("UCLOOK_DIAG") == "1")
            {
                var rr = root.transform.Find("hologram").GetComponent<MeshRenderer>(); var keep = rr.sharedMaterial;
                var cvec = new Vector3(572, 24, 250); var tgt = new Vector3(672, 120, 262);
                rr.sharedMaterial = new Material(Shader.Find("Sprites/Default")); yield return Shot("diag-sprites", true, cvec, tgt, 60f);
                rr.sharedMaterial = keep; keep.SetFloat("_Dim", 0f); yield return Shot("diag-nodim", true, cvec, tgt, 60f);
                LookProfile.SetNight(NightMode.Off); for (int i = 0; i < 10; i++) yield return null; yield return Shot("diag-day", true, cvec, tgt, 60f);
            }
            rt.Release(); Time.timeScale = 1f; HlGame.SaveDirOverride = null;
        }
    }
}
#endif
