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
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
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
            [UnityTest]
        public IEnumerator Blackout_ShutOffEnemiesFizzAndRebootFlashes_AndCapture()
        {
            yield return Load();
            var r = run.Raid; var m = r.Mechs[0];
            var walker = r.SpawnAt(Hardlight.Sim.EnemyKind.Walker, false, m.X + 16f, m.Z + 2f);
            var drone = r.SpawnAt(Hardlight.Sim.EnemyKind.Drone, false, m.X + 12f, m.Z - 5f);
            run.StepTicks(120);
            r.Blackouts.Add(new Hardlight.Sim.Blackout { Id = 9, X = m.X + 14f, Z = m.Z, T = 8f, Hit = new System.Collections.Generic.List<int>() });
            run.StepTicks(75);
            for (int i = 0; i < 12; i++) yield return null;
            run.CameraFree = true;
            var look = new Vector3(drone.X, drone.Y + 2f, drone.Z);
            run.Cam.transform.position = look + new Vector3(-9f, 6f, -14f);
            run.Cam.transform.rotation = Quaternion.LookRotation(new Vector3(m.X + 13f, m.Y + 3f, m.Z) - run.Cam.transform.position, Vector3.up);
            run.Cam.fieldOfView = 55f;
            yield return null; yield return null;
            Debug.Log($"HLPROPS blackout walkerOff={walker.Off:0.0} droneOff={drone.Off:0.0}");
            yield return Capture("polish-blackout");
        }
    }
}
