#if UNITY_EDITOR
using System.IO;
using Hardlight.Runtime.Intro;
using Hardlight.Runtime.Ui;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The intro reel's stills for kr0 (2026-12-02; run by hand: npm run utest -- --class IntroReelCapture, env INTRO_OUT = a folder).
    // Draws the reel and a Krew transmission through a camera into a 1280 x 720 texture at set moments: each scene, the tear, the signal,
    // and Dz33's window mid-glitch and settled.
    [Explicit("capture harness: needs a GPU and INTRO_OUT")]
    public class IntroReelCapture
    {
        const int W = 1280, H = 720;

        [Test]
        public void Capture()
        {
            var outDir = System.Environment.GetEnvironmentVariable("INTRO_OUT"); Assert.IsNotEmpty(outDir);
            Directory.CreateDirectory(outDir);
            var host = new GameObject("capture");
            try
            {
                var cam = new GameObject("cam").AddComponent<Camera>(); cam.transform.SetParent(host.transform);
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 1 << 5; cam.orthographic = true;
                var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
                var reel = IntroReel.Create(host.transform);
                var tr = Transmission.Create(host.transform);
                void Hook(Canvas c) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f; }
                Hook(reel.GetComponent<Canvas>()); Hook(tr.GetComponent<Canvas>());
                foreach (var t in host.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;

                void Step(float s) { for (float u = 0f; u < s - 1e-4f; u += 0.05f) { reel.Tick(0.05f); foreach (var fx in host.GetComponentsInChildren<GlitchFx>(true)) fx.Tick(0.05f); } }
                void Shoot(string name)
                {
                    foreach (var t in host.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
                    Canvas.ForceUpdateCanvases(); cam.Render();
                    var old = RenderTexture.active; RenderTexture.active = rt;
                    var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = old;
                    File.WriteAllBytes(Path.IsPathRooted(name) ? name + ".jpg" : Path.Combine(outDir, name + ".jpg"), tex.EncodeToJPG(90));
                    Object.DestroyImmediate(tex);
                }

                var frames = System.Environment.GetEnvironmentVariable("INTRO_FRAMES");
                if (!string.IsNullOrEmpty(frames))
                {   // the whole reel and Dz33's window at 20 fps, for a video (ffmpeg -framerate 20 -i f%04d.jpg)
                    Directory.CreateDirectory(frames); int n = 0;
                    void Frame() { Shoot(Path.Combine(frames, $"f{n++:0000}")); }
                    void Run(float s) { for (float u = 0f; u < s; u += 0.05f) { reel.Tick(0.05f); foreach (var fx in host.GetComponentsInChildren<GlitchFx>(true)) fx.Tick(0.05f); Frame(); } }
                    tr.Black.color = Color.black;
                    reel.Play(() => tr.Say(KrewSpeaker.Dz33, Hardlight.Runtime.HlGame.OpeningLines.Contact));
                    Run(IntroMachine.Total + 0.1f);
                    var wf = tr.Window.GetComponent<GlitchFx>();
                    var line = Hardlight.Runtime.HlGame.OpeningLines.Contact;
                    for (int i = 0; i < 120; i++) { wf.Tick(0.05f); tr.TypeTo(Mathf.Min(line.Length, (int)(i * 0.05f * Transmission.CharsPerSecond))); Frame(); }
                    tr.Advance(); reel.gameObject.SetActive(false);
                    reel = IntroReel.Create(host.transform); Hook(reel.GetComponent<Canvas>());
                }
                reel.Play(null);
                Step(2.6f); Shoot("1-crowd");
                Step(IntroMachine.Times[0] - 2.6f + 0.05f); Step(2.4f); Shoot("2-visor");
                Step(IntroMachine.Times[1] - 2.4f); Step(3.0f); Shoot("3-dose");
                Step(IntroMachine.Times[2] - 3.0f); Step(3.6f); Shoot("4-watch");
                Step(IntroMachine.Times[3] - 3.6f); Step(0.1f); Shoot("5-tear");
                Step(0.9f); Shoot("6-signal");
                Step(IntroMachine.Times[4]); Assert.IsFalse(reel.Running);

                var black = tr.Black; black.color = Color.black;
                tr.Say(KrewSpeaker.Dz33, Hardlight.Runtime.HlGame.OpeningLines.Contact);
                var wfx = tr.Window.GetComponent<GlitchFx>(); wfx.Tick(0.4f); Shoot("7-dz33-glitching-in");
                wfx.Tick(1f); tr.Advance(); Shoot("8-dz33");
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
#endif
