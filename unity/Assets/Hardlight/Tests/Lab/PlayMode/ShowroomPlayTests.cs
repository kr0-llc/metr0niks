using System.Collections;
using System.IO;
using Hardlight.Lab;
using Hardlight.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.LabTests
{
    // The Showroom scene as kr0 meets it. Any error or exception logged while these run fails them (Unity's default),
    // which is the "zero console errors" check.
    public class ShowroomPlayTests
    {
        const string Path1 = "Assets/Scenes/HardlightShowroom.unity";
        ShowroomApp app;

        IEnumerator Load(string path)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                path, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            for (int i = 0; i < 4; i++) yield return null;
        }

        IEnumerator LoadShowroom()
        {
            yield return Load(Path1);
            app = Object.FindFirstObjectByType<ShowroomApp>();
            Assert.NotNull(app, "HardlightShowroom.unity has no ShowroomApp");
        }

        [UnityTest]
        public IEnumerator TheShowroomLoadsWithNoRunnerNoRaidAndNoEnemies()
        {
            yield return LoadShowroom();
            Assert.That(Object.FindFirstObjectByType<HlRunner>(), Is.Null, "a runner would build the district and a raid");
            Assert.That(HlRunner.Instance, Is.Null);
            Assert.That(Object.FindObjectsByType<EnemyView>(FindObjectsInactive.Include), Has.Length.EqualTo(app.Entries[app.Selected].Rig == LabAnim.RigKind.Mech || !app.Entries[app.Selected].Assembled ? 0 : 1));
            Assert.That(Camera.main, Is.Not.Null); Assert.That(app.Entries.Count, Is.GreaterThanOrEqualTo(17));
        }

        [UnityTest]
        public IEnumerator EveryAssetAndEveryClipSelectsAndMeasures()
        {
            yield return LoadShowroom();
            for (int i = 0; i < app.Entries.Count; i++)
            {
                app.Select(i);
                yield return null;
                var e = app.Entries[i];
                Assert.That(app.Stats.Ok, Is.True, e.Name + " has no visible mesh");
                Assert.That(app.Stats.Tris, Is.GreaterThan(0), e.Name); Assert.That(app.Stats.Bounds.size.magnitude, Is.GreaterThan(0.5f), e.Name);
                if (!e.Assembled) { Assert.That(app.Native.Ok, Is.True, e.Name); continue; }
                for (int c = 0; c < app.Anim.Clips.Length; c++)
                {
                    app.SelectClip(c); yield return null; yield return null;
                    app.Anim.Step(1); yield return null; app.Anim.Hold(0.7f); yield return null; app.Anim.Playing = true;
                }
                app.Anim.Speed = 0.1f; yield return null; app.Anim.Speed = 2f; yield return null; app.Anim.Loop = false;
                for (int f = 0; f < 4; f++) yield return null;
                app.Anim.Loop = true; app.Anim.Speed = 1f;
            }
        }

        [UnityTest]
        public IEnumerator TripoOffShowsThePrimitiveRigsAndOnBringsThemBack()
        {
            yield return LoadShowroom();
            app.Select(0);
            var on = app.Stats.Tris;
            app.SetTripo(false); yield return null;
            int off = app.Stats.Tris;
            app.SetTripo(true); yield return null;
            Assert.That(off, Is.GreaterThan(0)); Assert.That(app.Stats.Tris, Is.EqualTo(on));
        }

        [UnityTest]
        public IEnumerator TheNoteCarriesTheAssetTheClipAndTheCamera()
        {
            yield return LoadShowroom();
            app.Select(0); app.SelectClip(2); app.Anim.Hold(0.5f); app.Anim.Speed = 0.5f;
            app.Cam.Yaw = 77f; yield return null;
            var n = app.MakeNote("feels floaty");
            string t = LabNotes.Format(n);
            Assert.That(t, Does.Contain(app.Entries[0].Name).And.Contain("breaker-torso.glb").And.Contain(app.Anim.CurrentClip.Name).And.Contain("at 0.50 s").And.Contain("speed 0.5").And.Contain("yaw 77"));
        }

        [UnityTest]
        public IEnumerator TheUiFontIsAtLeast18PixelsAt1080p()
        {
            yield return LoadShowroom();
            for (int i = 0; i < 6; i++) yield return null;
            Assert.That(LabUi.Base * LabUi.Scale(1080), Is.GreaterThanOrEqualTo(18f));
            // OnGUI is not called in every batchmode run (no window): the skin check runs when it was
            if (app.OnGuiCalls > 0) { Assert.That(LabUi.Ready, Is.True); Assert.That(LabUi.Skin.label.fontSize * LabUi.Scale(1080), Is.GreaterThanOrEqualTo(18f)); Assert.That(LabUi.Row.fontSize * LabUi.Scale(1080), Is.GreaterThanOrEqualTo(18f)); }
            else Debug.Log("Showroom test: OnGUI was not called in this run (OnGuiCalls = 0)");
        }

        [UnityTest]
        public IEnumerator F10GoesToTheSandboxAndBackToTheShowroom()
        {
            yield return LoadShowroom();
            app.OpenSandbox();
            for (int i = 0; i < 6; i++) yield return null;
            Assert.That(Object.FindFirstObjectByType<HlRunner>(), Is.Not.Null); Assert.That(Object.FindFirstObjectByType<LabPanel>(), Is.Not.Null);
            Assert.That(Object.FindFirstObjectByType<ShowroomApp>(), Is.Null);
            Assert.That(LabScenes.Load(LabScenes.Showroom), Is.True);
            for (int i = 0; i < 6; i++) yield return null;
            Assert.That(Object.FindFirstObjectByType<ShowroomApp>(), Is.Not.Null); Assert.That(Object.FindFirstObjectByType<HlRunner>(), Is.Null);
        }

        // With SHOWROOM_SHOTS=1 the run also saves what the camera sees (and the whole screen, UI included, when a backbuffer exists).
        [UnityTest]
        public IEnumerator CapturesTheShowroomWhenAsked()
        {
            if (System.Environment.GetEnvironmentVariable("SHOWROOM_SHOTS") != "1") Assert.Ignore("set SHOWROOM_SHOTS=1 to save images");
            yield return LoadShowroom();
            string dir = Path.Combine(LabPaths.Root, "art", "hardlight"); Directory.CreateDirectory(dir);
            int[] picks = { 0, 1, 2, 3, 5 };
            foreach (int p in picks)
            {
                app.Select(p); app.Cam.AutoRotate = false; app.SelectClip(p == 0 ? 1 : 0);
                for (int i = 0; i < 20; i++) yield return null;
                string full = Path.Combine(dir, $"showroom-{p}-screen.png");
                ScreenCapture.CaptureScreenshot(full);                    // the whole screen, UI included, written at the end of a frame
                for (int i = 0; i < 4; i++) yield return null;
                var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
                var cam = Camera.main; cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;     // the 3D view alone
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(dir, $"showroom-{p}-view.png"), tex.EncodeToPNG());
                Object.Destroy(tex); Object.Destroy(rt);
            }
        }
    }
}
