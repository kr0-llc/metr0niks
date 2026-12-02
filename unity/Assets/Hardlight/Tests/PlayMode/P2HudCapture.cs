#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // Undercity polish round P2 HUD captures (implementer 2026-11-30; run by hand, never in a suite). Env: P2_OUT (folder). 1280 x 720 with the
    // HUD: the HUD canvases are drawn by the game camera into a render texture for the shots. The First Light HEAVY to HOLD E handoff, the
    // low-armour warning, a sniper painting from off screen, and the strip on its plate at wave 1 of First Light's Liberation.
    [Explicit("capture harness: needs a GPU and P2_OUT")]
    public class P2HudCapture
    {
        const int W = 1280, H = 720;

        [UnityTest, Timeout(1200000)]
        public IEnumerator Capture()
        {
            var outDir = System.Environment.GetEnvironmentVariable("P2_OUT"); Assert.IsNotEmpty(outDir);
            Directory.CreateDirectory(outDir);
            var log = new System.Text.StringBuilder();
            Screen.SetResolution(W, H, false);
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var run = Object.FindFirstObjectByType<HlRunner>(); var game = HlGame.Instance;
            game.NewCampaign(); game.ShowGarage(); game.DropIn(); yield return null;   // a new campaign's first mission: First Light with its training
            if (!run.Raid.TutOn) { run.Spec = RaidSpec.FirstLightTraining(1); run.Restart(); run.Spec = null; }
            var raid = run.Raid; raid.Dev.God = true; run.CameraFree = false;
            run.Paused = true; Time.timeScale = 1f;
            var cam = run.Cam; var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            log.AppendLine($"screen {Screen.width}x{Screen.height} cam {cam.pixelWidth}x{cam.pixelHeight} tut {raid.TutOn} title {run.Hud.TitleShown} phase {game.Phase}");

            void Canvases()
            {
                foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    if (!c.isRootCanvas) continue;
                    if (c.renderMode == RenderMode.ScreenSpaceOverlay) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; }
                    if (c.renderMode == RenderMode.ScreenSpaceCamera && c.worldCamera == cam) c.planeDistance = Mathf.Min(cam.farClipPlane * 0.5f, cam.nearClipPlane + 1f);   // the lens punch moves the near plane
                }
            }

            void Shoot(string name)
            {
                Hud(); Canvases(); Canvas.ForceUpdateCanvases();
                int mask = cam.cullingMask; cam.cullingMask = mask | (1 << 5);   // the UI layer
                cam.Render();
                cam.cullingMask = mask;
                var old = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = old;
                File.WriteAllBytes(Path.Combine(outDir, name + ".jpg"), tex.EncodeToJPG(88));
                Object.Destroy(tex);
                var h = run.Hud;
                log.AppendLine($"shot {name}: near {cam.nearClipPlane:0.00} far {cam.farClipPlane:0} hudOn {run.Hud.gameObject.activeInHierarchy} canvas {run.Hud.GetComponent<Canvas>().enabled} line '{ObjectiveStrip.Line(raid)}' lane {h.Lane.Current} grade '{(h.GradeText)}' toast {h.ToastUp} lowEdge {h.LowEdgeAlpha:0.00} paint {h.PaintMarksShown} plate {h.StripPlateShown} tip '{h.TipText}'");
            }

            float hudDt = 1f / 60f;
            void Hud() { run.Hud.TipDt = hudDt; run.Hud.Tick(raid, 0, cam, Vector3.zero, false); }
            IEnumerator Frames(int n) { for (int i = 0; i < n; i++) { Hud(); yield return null; } }
            IEnumerator Ticks(int n, PilotInput? input = null)
            {   // n sim ticks, a frame each, so the views and the HUD follow
                run.ScriptedInput = input;
                for (int i = 0; i < n; i++) { run.StepTicks(1); Hud(); yield return null; }
            }

            Canvases();
            yield return Frames(20);
            // 1. HEAVY: the walker drops (WALKER INCOMING), lands (the line and the ring cue), the Perfect, then the quiet 1.2 s, then SPLICE THE BOX
            yield return Ticks(2);
            raid.DevTutorialBeat((int)TutStep.Heavy);
            yield return Ticks(20);
            Shoot("1a-heavy-walker-incoming");
            for (int i = 0; i < 600 && ObjectiveStrip.WalkerDropping(raid); i++) run.StepTicks(1);
            Enemy w = null; foreach (var e in raid.Enemies) if (e.Alive && e.Id == raid.TutWalkerId) w = e;
            var m = raid.Mechs[0];
            if (w != null) raid.DevTeleport(m, w.X - 6f, w.Z);
            yield return Ticks(30);
            Shoot("1b-heavy-line-ring-cue");
            for (int press = 0; press < 4 && w != null && !raid.TutHeavyLanded; press++)
            {
                var aim = PilotInput.Make(0, 0, w.X, w.Y + HlTune.EyeHeight, w.Z, PilotInput.Heavy);
                var let = PilotInput.Make(0, 0, w.X, w.Y + HlTune.EyeHeight, w.Z, 0);
                int hold = Mathf.RoundToInt(raid.Rules.RingTarget * 60f);
                yield return Ticks(hold - 20, aim);
                if (press == 0) Shoot("1c-heavy-hold");
                yield return Ticks(20, aim);
                yield return Ticks(1, let);
                log.AppendLine($"press {press}: landed {raid.TutHeavyLanded} grade {run.Hud.GradeText}");
                if (raid.TutHeavyLanded)
                {
                    yield return Ticks(3, let); Shoot("1d-heavy-perfect-handoff");
                    yield return Ticks(30, let); Shoot("1e-handoff-0.5s");
                    yield return Ticks(60, let); Shoot("1f-splice-the-box");
                }
                else { yield return Ticks(150, let); foreach (var e in raid.Enemies) if (e.Alive && e.Id == raid.TutWalkerId) w = e; raid.DevTeleport(m, w.X - 6f, w.Z); yield return Ticks(5); }
            }
            run.ScriptedInput = null;
            // 4. the strip on its plate at wave 1 (the beats skipped, the pilot in the zone)
            raid.SkipTutorial();
            raid.DevTeleport(m, raid.LibX, raid.LibZ, raid.LibY);
            yield return Ticks(240);
            Shoot("4-strip-plate-wave1");
            // 2. low armour
            m.Armor = m.MaxArmor * 0.2f;
            yield return Ticks(40);
            Shoot("2-low-armour");
            m.Armor = m.MaxArmor;
            // 3. a sniper painting the mech from behind the camera
            raid.Dev.Freeze = true;
            var chest = new Vector3(m.X, m.Y + HlTune.ChestY, m.Z);
            var back = -cam.transform.forward; back.y = 0f; back.Normalize();
            var sn = raid.SpawnAt(EnemyKind.Sniper, false, m.X + back.x * 70f + 20f, m.Z + back.z * 70f);
            sn.Dropping = false; sn.Wind = 1.2f; sn.Ax = chest.x; sn.Ay = chest.y; sn.Az = chest.z;
            yield return Frames(10);
            { var sp = cam.WorldToScreenPoint(Hardlight.Runtime.Feel.SniperLaser.Eye(sn)); log.AppendLine($"sniper at {sn.X:0},{sn.Y:0},{sn.Z:0} alive {sn.Alive} paints {Hardlight.Runtime.Feel.SniperLaser.Paints(sn, chest)} screen {sp}"); }
            Shoot("3a-sniper-paint-tracking");
            sn.Wind = 0.3f; yield return Frames(6);
            Shoot("3b-sniper-paint-locked");
            File.WriteAllText(Path.Combine(outDir, "run.log"), log.ToString());
            cam.targetTexture = null; rt.Release(); HlGame.SaveDirOverride = null;
        }
    }
}
#endif
