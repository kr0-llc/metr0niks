using System.Collections;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // S1 look capture harness (temporary, not committed). Out dir from <temp>/uclook-s1-out.txt.
    public class UcLookS1Capture
    {
        HlRunner run; HlGame game; string outDir;

        [TearDown] public void After() { HlGame.SaveDirOverride = null; LookProfile.SetAll(true); }

        IEnumerator Shot(string name)
        {
            var cam = run.Cam; var old = cam.targetTexture;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            for (int i = 0; i < 4; i++) yield return null;
            cam.targetTexture = rt; cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
            RenderTexture.active = prev; cam.targetTexture = old;
            int q = 88; byte[] jpg = t.EncodeToJPG(q);
            while (jpg.Length > 390000 && q > 40) { q -= 8; jpg = t.EncodeToJPG(q); }
            File.WriteAllBytes(Path.Combine(outDir, name + ".jpg"), jpg);
            Debug.Log($"UCS1 shot {name} {jpg.Length / 1024} KB");
            Object.Destroy(t); rt.Release(); Object.Destroy(rt);
        }

        IEnumerator Free(string name, Vector3 at, Vector3 look)
        {
            run.CameraFree = true; var cam = run.Cam; cam.fieldOfView = 52f;
            cam.transform.position = at; cam.transform.rotation = Quaternion.LookRotation(look - at);
            float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 2f) yield return null;
            yield return Shot(name);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Stations()
        {
            outDir = File.ReadAllText(Path.Combine(Path.GetTempPath(), "uclook-s1-out.txt")).Trim();
            Directory.CreateDirectory(outDir);
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/HardlightRaid.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null; yield return null;
            run = Object.FindFirstObjectByType<HlRunner>(); game = HlGame.Instance;
            game.NewCampaign(); game.ShowGarage(); game.DropIn();
            LookProfile.SetNight(NightMode.Off);   // day, so floaters are visible
            for (int i = 0; i < 40; i++) yield return null;
            var r = run.Raid; r.WavesOn = false; r.Enemies.Clear(); r.Queue.Clear(); run.Paused = true;
            yield return Free("F4-roofprops-293-116", new Vector3(262, 44, 134), new Vector3(293, 19, 116));
            yield return Free("F5-roofprops-294-446", new Vector3(262, 44, 464), new Vector3(294, 19, 446));
            yield return Free("D8-slum-shack-cluster", new Vector3(30, 30, 120), new Vector3(70, 4, 165));
            File.WriteAllText(Path.Combine(outDir, "done.txt"), "done");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Market()
        {
            outDir = File.ReadAllText(Path.Combine(Path.GetTempPath(), "uclook-s1-out.txt")).Trim();
            Directory.CreateDirectory(outDir);
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/HardlightRaid.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null; yield return null;
            run = Object.FindFirstObjectByType<HlRunner>(); game = HlGame.Instance;
            game.NewCampaign(); game.ShowGarage(); game.DropIn();
            LookProfile.SetNight(NightMode.On); LookProfile.Set("rain", true);
            for (int i = 0; i < 60; i++) yield return null;
            var r = run.Raid; r.WavesOn = false; r.Enemies.Clear(); r.Queue.Clear(); run.Paused = true;
            { float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 3f) yield return null; }
            yield return Free("after-market-square-night", new Vector3(108, 3.5f, 205), new Vector3(170, 7, 205));
            File.WriteAllText(Path.Combine(outDir, "done2.txt"), "done");
        }
    }
}
