using System.Collections;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // The Scenario ink props (ASSET-035) stand in the raid street: AC units, skybridges, dumpster stacks. Writes art/hardlight/polish-*.png
    // when <temp>/hl-item-capture.txt names a folder.
    public class PropsPlayTests
    {
        HlRunner run; HlGame game;

        IEnumerator Load()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));   // never kr0's save
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/HardlightRaid.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null; yield return null;
            run = Object.FindFirstObjectByType<HlRunner>(); game = HlGame.Instance;
            Assert.NotNull(game, "the scene runs the loop");
            game.NewCampaign(); game.ShowGarage(); game.DropIn();
            yield return null;
            run.Raid.WavesOn = false; run.Raid.Enemies.Clear(); run.Raid.Queue.Clear(); run.Paused = true; run.CameraFree = true;
            for (int i = 0; i < 20; i++) yield return null;
        }

        [TearDown] public void After() { HlGame.SaveDirOverride = null; }

        IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            var marker = Path.Combine(Path.GetTempPath(), "hl-item-capture.txt");
            if (!File.Exists(marker)) yield break;
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(File.ReadAllText(marker).Trim(), name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        static Transform Nearest(string name, Vector3 from, out int count)
        {
            Transform best = null; float bd = float.MaxValue; count = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
            {
                if (t.name != name) continue;
                count++;
                float d = (t.position - from).sqrMagnitude;
                if (d < bd) { bd = d; best = t; }
            }
            return best;
        }

        [UnityTest]
        public IEnumerator Props_StandInTheStreet_AndCapture()
        {
            yield return Load();
            var dressing = Object.FindFirstObjectByType<HlDressing>();
            Assert.NotNull(dressing, "the raid has street dressing");
            Assert.Greater(dressing.AcCount, 0, "AC units are placed");
            Debug.Log($"HLPROPS ac={dressing.AcCount} bridges={dressing.BridgeCount} dumpsters={dressing.DumpsterCount}");
            var m = run.Raid.Mechs[0]; var from = new Vector3(m.X, m.Y, m.Z);

            run.CameraFree = false;
            yield return null; yield return null;
            yield return Capture("polish-street");
            run.CameraFree = true;

            var cam = run.Cam;
            var ac = Nearest("ac unit", from, out _);
            if (ac != null)
            {
                var fwd = ac.rotation * Vector3.forward;
                cam.transform.position = ac.position + fwd * 9f + Vector3.up * 1.5f;
                cam.transform.rotation = Quaternion.LookRotation(ac.position - cam.transform.position, Vector3.up);
                cam.fieldOfView = 45f;
                yield return null; yield return null;
                yield return Capture("polish-props-ac");
            }
            var dump = Nearest("crate", from, out _);
            var br = Nearest("skybridge", from, out int bridges);
            if (br != null)
            {
                var b = br.GetComponent<MeshRenderer>().bounds;
                cam.transform.position = b.center + new Vector3(18f, -6f, 22f);
                cam.transform.rotation = Quaternion.LookRotation(b.center - cam.transform.position, Vector3.up);
                cam.fieldOfView = 50f;
                yield return null; yield return null;
                yield return Capture("polish-props-bridge");
            }
            Debug.Log($"HLPROPS bridgesFound={bridges} dump={(dump != null)}");
        }
    }
}
