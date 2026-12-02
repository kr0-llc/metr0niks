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
    // District 1 Undercity look pass captures (tech-artist build 2026-11-30; run by hand, never in a suite). Env: UCD1_OUT (folder). The same build
    // shoots five views with the five new switches off (<out>/uc-before) then on (<out>/uc-after), and item 3 (`look ucwindim`, off by
    // default) off and on (<out>/win-off, win-on; short names: the Review Desk's gallery ids keep 48 characters of the path). The mech is moved to each view (sim position and view, so the crew pool and the wet lobes
    // follow it); the camera is the chase pose (21 m back, 17 m up, FOV 52, looking east at the chest). Draws and triangles are logged per shot.
    [Explicit("capture harness: needs a GPU and UCD1_OUT")]
    public class UndercityD1Capture
    {
        public static readonly (string Name, Vector3 Mech, Vector3 Look)[] Views =
        {
            ("drop-point", new Vector3(14, 1, 418), new Vector3(14, 3, 418)),
            ("market-lane", new Vector3(140, 1, 205), new Vector3(140, 3, 205)),
            ("state-plaza", new Vector3(600, 21, 150), new Vector3(600, 23, 150)),
            ("boss-arena", new Vector3(650, 21, 262), new Vector3(672, 20, 262)),
            ("night-street", new Vector3(210, 1, 258), new Vector3(210, 3, 258)),
            ("slum-lane", new Vector3(30, 1, 97), new Vector3(30, 3, 97)),   // item 1's evidence: a strung slum street (tour station 02)
        };

        /// The views with drop-point at the raid's real insertion (the mech's start), the rest fixed.
        public static (string Name, Vector3 Mech, Vector3 Look)[] ViewsFor(Hardlight.Sim.Raid r)
        {
            var v = ((string Name, Vector3 Mech, Vector3 Look)[])Views.Clone(); var m = r.Mechs[0]; var s = new Vector3(m.X, m.Y, m.Z);
            v[0] = ("drop-point", s, s + Vector3.up * 2f); Debug.Log("UCD1 insertion " + s); return v;
        }

        public static void SetD1(bool on)
        {
            LookProfile.UcLaneWires = LookProfile.CrewPool = LookProfile.UcPodium = LookProfile.UcSafeRed = on;
            LookProfile.Set("covertone", !on); LookProfile.Set("covertone", on);   // the last flip raises Changed once more: the dressing rebuilds with all five
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator Capture()
        {
            var outDir = System.Environment.GetEnvironmentVariable("UCD1_OUT"); Assert.IsNotEmpty(outDir);
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var run = Object.FindFirstObjectByType<HlRunner>(); var game = HlGame.Instance;
            game.NewCampaign(); game.ShowGarage(); game.DropIn(); yield return null;
            run.Raid.WavesOn = false; run.Raid.Enemies.Clear(); run.Raid.Queue.Clear(); run.Paused = true; run.CameraFree = true; Time.timeScale = 0f;
            for (int i = 0; i < 20; i++) yield return null;
            var cam = run.Cam; var rt = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            Debug.Log("UCD1 district " + run.Raid.District.Level.Profile); var views = ViewsFor(run.Raid);
            var pool = Object.FindFirstObjectByType<Hardlight.Runtime.Feel.HlCrewPool>();

            IEnumerator Shot(string dir, string name, Vector3 m, Vector3 look)
            {
                var m0 = run.Raid.Mechs[0]; m0.X = m.x; m0.Y = m.y; m0.Z = m.z; m0.Grounded = true; run.Actors.Stand(0, m);
                var pos = m - Vector3.right * 21f + Vector3.up * 17f;
                cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos)); cam.fieldOfView = 52f;
                { float t0 = Time.realtimeSinceStartup; int f = 0; while (f++ < 8 || Time.realtimeSinceStartup - t0 < 1.0f) yield return null; }   // the wet lobes fade in on real time (HlNightPools.FadeSecs)
                var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
                int dc = UnityEditor.UnityStats.drawCalls, tr = UnityEditor.UnityStats.triangles;
                var old = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = old;
                cam.targetTexture = prev;
                var d = Path.Combine(outDir, dir); Directory.CreateDirectory(d);
                File.WriteAllBytes(Path.Combine(d, name + ".jpg"), tex.EncodeToJPG(78)); Object.Destroy(tex);
                int wires = 0, lights = 0, lane = 0; var dr = Object.FindFirstObjectByType<HlDressing>();
                if (dr != null) foreach (var p in dr.Uc) if (UndercityPlan.IsOverhead(p) && Mathf.Abs(p.Pos.x - m.x) < 60f && Mathf.Abs(p.Pos.z - m.z) < 60f) { wires++; if (UndercityPlan.IsLights(p)) lights++; if (UndercityPlan.IsLaneWire(p)) lane++; }
                Debug.Log($"UCD1 shot {dir}/{name} overhead wires within 60 m {wires} (lights {lights}, lane {lane}) draws {dc} tris {tr} crewpool {(pool != null ? pool.Quads + " shown " + pool.Shown + " level " + pool.Level : "none")}");
            }

            IEnumerator Set(bool night, bool d1, bool winDim)
            {
                LookProfile.SetNight(night ? NightMode.On : NightMode.Off); LookProfile.Rain = false; LookProfile.RainSet = true;
                LookProfile.UcWinDim = winDim; SetD1(d1);
                for (int i = 0; i < 30; i++) yield return null;
            }

            foreach (bool d1 in new[] { false, true })
            {
                string dir = d1 ? "uc-after" : "uc-before";
                yield return Set(true, d1, false);
                foreach (var v in views) yield return Shot(dir, v.Name + "-night", v.Mech, v.Look);
                yield return Set(false, d1, false);
                foreach (var v in views) if (v.Name != "night-street") yield return Shot(dir, v.Name + "-day", v.Mech, v.Look);
            }
            foreach (bool w in new[] { false, true })
            {
                yield return Set(true, true, w);
                foreach (var v in views) if (v.Name == "night-street" || v.Name == "market-lane" || v.Name == "drop-point") yield return Shot(w ? "win-on" : "win-off", v.Name + "-night", v.Mech, v.Look);
            }
            LookProfile.SetAll(true);
            rt.Release(); Time.timeScale = 1f; HlGame.SaveDirOverride = null;
        }
    }
}
#endif
