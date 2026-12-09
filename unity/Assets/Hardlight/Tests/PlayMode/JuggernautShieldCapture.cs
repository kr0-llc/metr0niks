#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // kr0 2026-12-09: with JuggernautV5View.DomeBlock on (the default) the block stills and video show the sumo block under the slogan dome; it
    // also shoots the gorilla gallop and the funny charge run. The Juggernaut V5's arm shield in game (kr0 report a418c332; kr0 2026-12-06 "show me a video of the shield animation"): run by hand, never in a suite.
    // Env SHIELD_OUT (a folder); SHIELD_VIDEO=0 skips the video frames. The Latest Game scene, a fresh campaign dropped in, waves off, enemies frozen
    // (dev Freeze, God): the boss is scripted field by field (State, T, Guard, Ricochet, Weak) on the sim's own timers, the camera is ours.
    // Writes stills (<out>/stills/*.jpg) and the video's frames (<out>/frames/f0000.jpg.., 30 fps, 1280 x 720) and run.log; ffmpeg stitches them.
    [Explicit("capture harness: needs a GPU and SHIELD_OUT")]
    public class JuggernautShieldCapture
    {
        const int W = 1280, H = 720, Fps = 30;
        const float NearClip = 16f;

        [UnityTest, Timeout(1800000)]
        public IEnumerator Capture()
        {
            var outDir = System.Environment.GetEnvironmentVariable("SHIELD_OUT"); Assert.IsNotEmpty(outDir);
            LogAssert.ignoreFailingMessages = true;   // a capture, not a test: a runner without the linked packs logs the missing Neon kit
            bool video = System.Environment.GetEnvironmentVariable("SHIELD_VIDEO") != "0";
            Directory.CreateDirectory(Path.Combine(outDir, "stills")); Directory.CreateDirectory(Path.Combine(outDir, "frames"));
            var log = new System.Text.StringBuilder();
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var run = Object.FindFirstObjectByType<HlRunner>(); var game = HlGame.Instance;
            game.NewCampaign(); game.ShowGarage(); game.DropIn(); yield return null;
            var raid = run.Raid;
            raid.WavesOn = false; raid.Enemies.Clear(); raid.Queue.Clear(); raid.Orbs.Clear(); raid.Dev.Freeze = true; raid.Dev.God = true;
            Time.captureDeltaTime = 1f / Fps;
            for (int i = 0; i < 20; i++) yield return null;
            var cam = run.Cam; var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            log.AppendLine("district " + raid.District?.Level?.Profile + " kind " + raid.Spec?.Kind);

            // the stage: the mech at the Liberation insertion, the boss 30 m ahead of it (+X, the open street), facing the mech
            var feet = Env("SHIELD_FEET", new Vector3(60.5f, 1f, 205.5f)); float ahead = Env("SHIELD_AHEAD", 30f);
            var m0 = raid.Mechs[0]; m0.X = feet.x; m0.Y = feet.y; m0.Z = feet.z; run.Actors.Stand(0, feet);
            var boss = raid.SpawnAt(EnemyKind.Boss, false, feet.x + ahead, feet.z);
            boss.Dropping = false; boss.Y = feet.y; boss.Vx = boss.Vz = 0f; boss.BlockCd = 999f; boss.Aux = 999f; boss.ThrowCd = 999f;
            boss.Head = Mathf.Atan2(feet.x - boss.X, feet.z - boss.Z);
            Canvas hudCanvas = run.Hud != null ? run.Hud.GetComponent<Canvas>() : null;
            var P = new Vector3(boss.X, boss.Y, boss.Z); var fwd = new Vector3(Mathf.Sin(boss.Head), 0f, Mathf.Cos(boss.Head)); float bh = boss.H;
            run.CameraFree = true;
            for (int i = 0; i < 30; i++) yield return null;
            var bv = BossView.Live; Assert.IsNotNull(bv, "the boss view"); Assert.IsTrue(bv.V5Showing, "the V5 body"); Assert.IsNotNull(bv.V5Shield, "the arm shield");
            log.AppendLine($"boss at {P} head {boss.Head * Mathf.Rad2Deg:0} H {bh:0.0}; mech at {feet}");

            // the camera about the boss: yaw 0 in front of it (on the mech's side), positive round its left; dist in metres from its feet, at height y, looking at lookY
            void Place(float yaw, float dist, float y, float lookY, float fov = 50f)
            {
                var dir = Quaternion.Euler(0f, yaw, 0f) * fwd;
                cam.transform.position = P + dir * dist + Vector3.up * y;
                cam.transform.LookAt(P + Vector3.up * lookY);
                cam.fieldOfView = fov; cam.nearClipPlane = Mathf.Clamp(dist * 0.4f, 1f, NearClip); if (hudCanvas != null) hudCanvas.planeDistance = cam.nearClipPlane + 0.5f;   // street props right at the lens (awnings, signs) are cut, as the game's own lens hides cover cam.farClipPlane = Mathf.Max(cam.farClipPlane, 600f);
            }
            void Shoot(string path)
            {
                if (hudCanvas != null && hudCanvas.enabled) run.Hud.Tick(raid, 0, cam, P + Vector3.up * 10f, false, 0f);   // the runner ticks the HUD only under the chase camera
                var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
                var old = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = old;
                cam.targetTexture = prev;
                File.WriteAllBytes(path, tex.EncodeToJPG(90));
            }
            // the HUD drawn into the frame (WEAK POINT!, the boss bar heating red; kr0 report d748db60): its canvas on our camera while on
            cam.targetTexture = rt;
            void HudOn(bool on)
            {
                if (hudCanvas == null) return;
                hudCanvas.renderMode = on ? RenderMode.ScreenSpaceCamera : RenderMode.ScreenSpaceOverlay; hudCanvas.worldCamera = on ? cam : null; hudCanvas.planeDistance = cam.nearClipPlane + 0.5f;
                hudCanvas.enabled = on;
            }
            HudOn(false);
            void Hunt() { boss.State = EState.Hunt; boss.Guard = false; boss.T = 0f; boss.Weak = 0f; boss.Ricochet = false; }
            void Tell(float t, bool rico) { boss.State = EState.Block; boss.Guard = false; boss.T = t; boss.Ricochet = rico; boss.Weak = 0f; }
            void Hold(float t, bool rico) { boss.State = EState.Block; boss.Guard = true; boss.T = t; boss.Ricochet = rico; boss.Weak = 0f; }
            void Dropped(float weak) { boss.State = EState.Hunt; boss.Guard = false; boss.T = 0f; boss.Weak = weak; }
            int bolts = 0;
            void Bolts()
            {   // a reflected spray: three red bolts off the shield's face toward the mech, 25 degrees apart (GDD-D128), as the sim's ricochet makes them
                var sh = bv.V5Shield; var from = bv.V5Dome != null && JuggernautV5View.DomeBlock ? bv.V5Dome.SurfaceAt(0f, 8f) + fwd * 0.5f : sh.Carriage.position + fwd * 1.5f;
                var to = feet + Vector3.up * 5f; var d = (to - from).normalized;
                for (int k = -1; k <= 1; k++)
                {
                    var v = Quaternion.Euler(0f, k * 12.5f, 0f) * d * HlRoster.RicochetSpeed;
                    raid.Orbs.Add(new Orb { X = from.x, Y = from.y, Z = from.z, Vx = v.x, Vy = v.y, Vz = v.z, Life = HlRoster.RicochetLife, Dmg = 0f, From = boss.Id, Red = true });
                }
                bolts++;
            }
            IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

            // ---- stills: (name, state setup over a few frames, camera)
            var stills = new List<(string name, System.Func<IEnumerator> setup, float yaw, float dist, float y, float look)>();
            IEnumerator HoldFor(bool rico) { Hold(HlRoster.BlockHold * 0.5f, rico); yield return Frames(12); }
            IEnumerator TellAt(float share, bool rico) { Hunt(); yield return Frames(8); Tell(HlRoster.BlockTell * (1f - share), rico); yield return Frames(8); }
            IEnumerator DropAt(float after, bool rico) { Hold(0.2f, rico); yield return Frames(12); float w = HlRoster.CoreTime; Dropped(w); int n = Mathf.RoundToInt(after * Fps); for (int i = 0; i < n; i++) { w -= 1f / Fps; Dropped(w); yield return null; } yield return Frames(2); }
            foreach (var rico in new[] { false, true })
            {
                string tag = rico ? "ricochet" : "plain";
                stills.Add(($"{tag}-tell-start-3q", () => TellAt(0.08f, rico), -35f, 30f, 9f, 9f));
                stills.Add(($"{tag}-mid-deploy-3q", () => TellAt(0.45f, rico), -35f, 30f, 9f, 9f));
                stills.Add(($"{tag}-late-deploy-3q", () => TellAt(0.72f, rico), -35f, 30f, 9f, 9f));
                stills.Add(($"{tag}-hold-front", () => HoldFor(rico), 0f, 28f, 8f, 10f));
                stills.Add(($"{tag}-hold-3q", () => HoldFor(rico), -40f, 30f, 7f, 10f));
                stills.Add(($"{tag}-hold-side", () => HoldFor(rico), -90f, 30f, 7f, 10f));
                stills.Add(($"{tag}-hold-chase-40m", () => HoldFor(rico), 0f, 40f, 14f, 8f));
                stills.Add(($"{tag}-hold-chase-20m", () => HoldFor(rico), -8f, 22f, 10f, 9f));
                stills.Add(($"{tag}-drop-folding-3q", () => DropAt(0.1f, rico), -30f, 30f, 8f, 9f));
                stills.Add(($"{tag}-drop-weak-open-front", () => DropAt(0.5f, rico), 10f, 30f, 8f, 9f));
            }
            stills.Add(("idle-folded-3q", () => { Hunt(); return Frames(40); }, -35f, 28f, 7f, 8f));
            stills.Add(("hold-3q-right", () => HoldFor(false), 40f, 30f, 7f, 10f));
            stills.Add(("walk-folded-side", () => { Hunt(); boss.Vz = 6f; return Frames(40); }, -90f, 30f, 7f, 8f));
            stills.Add(("hold-back", () => HoldFor(false), -150f, 24f, 8f, 9f));
            stills.Add(("hold-top-close", () => HoldFor(false), -25f, 18f, 22f, 10f));
            // kr0 2026-12-09: the gorilla gallop (Hunt over RunFrom) and the funny run on the charge, side and three-quarter
            IEnumerator Moving(EState st, float v, int n) { Hunt(); boss.State = st; boss.T = 1f; boss.Vz = v; yield return Frames(n); }
            foreach (var (nm, n) in new[] { ("a", 7), ("b", 11), ("c", 15) })
            {
                stills.Add(($"gallop-side-{nm}", () => Moving(EState.Hunt, 8.1f, n), -90f, 30f, 7f, 7f));
                stills.Add(($"charge-funny-run-side-{nm}", () => Moving(EState.Charge, 13.8f, n), -90f, 30f, 7f, 8f));
            }
            stills.Add(("gallop-3q", () => Moving(EState.Hunt, 8.1f, 9), -40f, 26f, 8f, 6f));
            stills.Add(("charge-funny-run-3q", () => Moving(EState.Charge, 13.8f, 9), -40f, 26f, 8f, 8f));
            // the mech steps off the boss's front line for the stills (to the boss's right), back to the insertion for the video
            var aside = feet + Vector3.Cross(Vector3.up, fwd).normalized * -18f;
            m0.X = aside.x; m0.Z = aside.z; run.Actors.Stand(0, aside);
            foreach (var s in stills)
            {
                boss.Vz = 0f; yield return s.setup();
                if (!s.name.StartsWith("gallop") && !s.name.StartsWith("charge")) boss.Vz = 0f;
                Place(s.yaw, s.dist, s.y, s.look); Shoot(Path.Combine(outDir, "stills", s.name + ".jpg"));
                var sh = bv.V5Shield; log.AppendLine($"still {s.name}: clip {bv.V5View.Current} deploy {sh.Deploy:0.00} snap {sh.Snap:0.00} rico {sh.RicochetShown} wall {sh.Carriage.position} dome {(bv.V5Dome != null ? bv.V5Dome.Show : -1f):0.00} heat {(bv.V5Dome != null ? bv.V5Dome.Heat : -1f):0.00}");
            }
            // the open weak point with its label (kr0 report d748db60): front (the chest twin) and back (the skull), the HUD in the frame
            HudOn(true);
            foreach (var (nm, yaw) in new[] { ("weak-point-open-front", 6f), ("weak-point-open-back", 188f) })
            {
                Hunt(); yield return Frames(10); float ww = HlRoster.CoreTime; Dropped(ww);
                for (int i = 0; i < 12; i++) { ww -= 1f / Fps; Dropped(ww); if (i == 9) boss.Hp -= 30f; Place(yaw, 24f, 9f, 11f, 48f); yield return null; if (i > 5) run.Hud.Tick(raid, 0, cam, P, false, 0f); }
                Place(yaw, 24f, 9f, 11f, 48f); Shoot(Path.Combine(outDir, "stills", nm + ".jpg"));
                log.AppendLine($"still {nm}: weak {boss.Weak:0.00} label {run.Hud?.BossWeakText} at {run.Hud?.BossWeakAt} iris {bv.V5WeakFx?.IrisShown} hits {bv.V5WeakFx?.Hits}");
            }
            HudOn(false);
            Hunt(); yield return Frames(30);

            // ---- the video, about 14 s at 30 fps: (1) the player's view behind the mech, idle; (2) the tell at a third speed, the stack swinging up and the staves
            // sliding out; (3) the hold, orbiting from the front round to the side and back; (4) the drop, the chest lens opening; (5) a ricochet block at full
            // speed, three reflected sprays; (6) its drop and the open weak point from the front.
            if (video)
            {
                // the mech stays on the boss's left (the stills' spot): the camera works the open street on its right, the sprays fly back at the mech
                int f = 0; string Frame() => Path.Combine(outDir, "frames", $"f{f++:0000}.jpg");
                float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
                // (1) 1.2 s idle: from behind the mech, chase framing, pushing in a little
                Hunt();
                for (int i = 0; i < 36; i++) { float u = i / 35f; Place(Mathf.Lerp(8f, 14f, u), Mathf.Lerp(44f, 40f, u), Mathf.Lerp(14f, 13f, u), 9f, 48f); yield return null; Shoot(Frame()); }
                // (2) the tell at a third speed: 1.5 s, the camera easing to a three-quarter front
                int tellN = Mathf.RoundToInt(HlRoster.BlockTell * 3f * Fps);
                for (int i = 0; i < tellN; i++)
                {
                    float u = (i + 1f) / tellN; Tell(HlRoster.BlockTell * (1f - u), false);
                    Place(Mathf.Lerp(14f, 30f, Ease(u)), Mathf.Lerp(40f, 30f, Ease(u)), Mathf.Lerp(13f, 9f, Ease(u)), 10f, 48f); yield return null; Shoot(Frame());
                }
                // (3) the hold, 3 s at full speed: orbit 25 -> 95 -> 40 degrees
                int holdN = Mathf.RoundToInt(HlRoster.BlockHold * Fps);
                for (int i = 0; i < holdN; i++)
                {
                    float u = (i + 1f) / holdN; Hold(HlRoster.BlockHold * (1f - u), false);
                    float yaw = u < 0.6f ? Mathf.Lerp(30f, 100f, Ease(u / 0.6f)) : Mathf.Lerp(100f, 8f, Ease((u - 0.6f) / 0.4f));
                    Place(yaw, 32f, Mathf.Lerp(9f, 8f, u), 10f, 48f); yield return null; Shoot(Frame());
                }
                // (4) the drop: the core window (1.5 s), easing round to the front to see the chest lens open as the shield folds
                int coreN = Mathf.RoundToInt(HlRoster.CoreTime * Fps); float w = HlRoster.CoreTime;
                HudOn(true);
                for (int i = 0; i < coreN; i++) { w -= 1f / Fps; Dropped(w); if (i == 14 || i == 24 || i == 34) boss.Hp -= 30f; float u = (i + 1f) / coreN; Place(Mathf.Lerp(8f, 4f, Ease(u)), Mathf.Lerp(32f, 28f, Ease(u)), 9f, 10.5f, 48f); yield return null; Shoot(Frame()); }
                HudOn(false);
                // a beat of idle while the camera pulls back behind the mech
                Hunt();
                for (int i = 0; i < 24; i++) { float u = (i + 1f) / 24f; Place(Mathf.Lerp(4f, 10f, Ease(u)), Mathf.Lerp(28f, 40f, Ease(u)), Mathf.Lerp(9f, 13f, Ease(u)), 9f, 48f); yield return null; Shoot(Frame()); }
                // (5) a ricochet block at full speed: the tell (0.5 s), the hold with three sprays reflected back at the mech
                int tN = Mathf.RoundToInt(HlRoster.BlockTell * Fps);
                for (int i = 0; i < tN; i++) { float u = (i + 1f) / tN; Tell(HlRoster.BlockTell * (1f - u), true); Place(10f, 40f, 13f, 9f, 48f); yield return null; Shoot(Frame()); }
                for (int i = 0; i < holdN; i++)
                {
                    float u = (i + 1f) / holdN; Hold(HlRoster.BlockHold * (1f - u), true);
                    if (i == 12 || i == 36 || i == 58) Bolts();
                    Place(Mathf.Lerp(10f, 35f, Ease(u)), Mathf.Lerp(40f, 30f, Ease(u)), Mathf.Lerp(13f, 9f, Ease(u)), 10f, 48f); yield return null; Shoot(Frame());
                }
                // (6) the drop and the open weak point, front three-quarter
                w = HlRoster.CoreTime;
                // (6) the drop: the shield folds, the weak point opens with WEAK POINT! beside it, three hits land on it; the camera comes round to the front
                HudOn(true);
                for (int i = 0; i < coreN; i++) { w -= 1f / Fps; Dropped(w); if (i == 10 || i == 20 || i == 30) boss.Hp -= 30f; float u = (i + 1f) / coreN; Place(Mathf.Lerp(35f, 6f, Ease(u)), Mathf.Lerp(30f, 26f, Ease(u)), 9f, 11f, 48f); yield return null; Shoot(Frame()); }
                Hunt(); for (int i = 0; i < 12; i++) { Place(6f, 26f, 9f, 11f, 48f); yield return null; Shoot(Frame()); }
                HudOn(false);
                // (7) kr0 2026-12-09: 2 s of the gorilla gallop, then 2 s of the funny run on the charge, from the side
                for (int i = 0; i < 60; i++) { Hunt(); boss.Vz = 8.1f; Place(-90f, 34f, 8f, 7f, 48f); yield return null; Shoot(Frame()); }
                for (int i = 0; i < 60; i++) { Hunt(); boss.State = EState.Charge; boss.T = 1f; boss.Vz = 13.8f; Place(-90f, 34f, 8f, 8f, 48f); yield return null; Shoot(Frame()); }
                Hunt(); boss.Vz = 0f;
                log.AppendLine($"video: {f} frames at {Fps} fps ({f / (float)Fps:0.0} s), {bolts} sprays");
            }
            HudOn(false); cam.targetTexture = null; hudCanvas = null;
            File.WriteAllText(Path.Combine(outDir, "run.log"), log.ToString());
            Object.Destroy(tex); rt.Release(); Time.captureDeltaTime = 0f; HlGame.SaveDirOverride = null;
        }

        static Vector3 Env(string k, Vector3 d)
        {
            var s = System.Environment.GetEnvironmentVariable(k); if (string.IsNullOrEmpty(s)) return d;
            var p = s.Split(','); return new Vector3(float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture));
        }
        static float Env(string k, float d) { var s = System.Environment.GetEnvironmentVariable(k); return string.IsNullOrEmpty(s) ? d : float.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }
    }
}
#endif
