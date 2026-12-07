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
    // Holograms and ads pass captures (tech-artist build 2026-11-30; run by hand, never in a suite). Env: UCHA_OUT (folder). The same build shoots the
    // review's TopDown frames (feedback/synthetic/tech-artist/2026-11-30-undercity-holograms-ads.md, run.log: the same lens positions, pitch 40, FOV 52)
    // at night with the eight switches off (<out>/before--*) and on (<out>/after--*), then a frame at each street projector and route mast (after only), and
    // the Krew takeover's splice, front, hold and taken frames (<out>/takeover-*, GDD-D269; the clock is the raid's tick). The mech stands where the review's did (the dim and the wet lobes follow it).
    [Explicit("capture harness: needs a GPU and UCHA_OUT")]
    public class UndercityHoloAdCapture
    {
        // name, mech, lens, yaw (the review's run.log; 07 and 07b were TopDown there too)
        public static readonly (string Name, Vector3 Mech, Vector3 Cam, float Yaw)[] Views =
        {
            ("01-insertion-street", new Vector3(60.5f, 1f, 205.5f), new Vector3(37.21f, 24.54f, 205.5f), 90f),
            ("01b-uplink-insertion-street", new Vector3(14f, 1f, 418f), new Vector3(-9.29f, 24.54f, 418f), 90f),
            ("02-liberation-market-square", new Vector3(132f, 1f, 205f), new Vector3(108.71f, 24.54f, 205f), 90f),
            ("03-overpass-deck", new Vector3(337f, 15f, 440f), new Vector3(337f, 38.54f, 463.29f), 180f),
            ("04-megablock-row-x440", new Vector3(440f, 1f, 110f), new Vector3(440f, 49.37f, 86.92f), 0f),
            ("05-uplink-terminal", new Vector3(615f, 21f, 262f), new Vector3(591.71f, 44.54f, 262f), 90f),
            ("07-state-plaza", new Vector3(600f, 21f, 200f), new Vector3(579.83f, 44.54f, 188.36f), 60f),
            ("07b-avenue-x470", new Vector3(470f, 1f, 262f), new Vector3(446.71f, 24.54f, 262f), 90f),
            ("08-ad-screen-street", new Vector3(458.3f, 1f, 125.5f), new Vector3(467.4f, 13.36f, 129.54f), -113.9625f),
            ("09-ad-screen-market", new Vector3(145.19f, 1f, 210.19f), new Vector3(128.72f, 24.54f, 193.72f), 45f),
        };

        static void SetAll(bool on)
        {
            LookProfile.UcHolos = LookProfile.HoloCanon = LookProfile.AdPics = LookProfile.AdMotion = LookProfile.AdFace = LookProfile.WashSrc = LookProfile.LineNear = on; LookProfile.AdPirate = false;
            LookProfile.Set("adpirate", true); LookProfile.Set("adpirate", false);   // two flips raise Changed: the dressing and the landmark rebuild with all eight
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator Capture()
        {
            var outDir = System.Environment.GetEnvironmentVariable("UCHA_OUT"); Assert.IsNotEmpty(outDir);
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var run = Object.FindFirstObjectByType<HlRunner>(); var game = HlGame.Instance;
            game.NewCampaign(); game.ShowGarage(); game.DropIn(); yield return null;
            { run.Spec = Hardlight.Sim.RaidSpec.Uplink(1); run.Restart(game.Campaign.ToLoadout(), 1, Metr0niks.Core.LevelPlan.For(4242, 1), 4242); yield return null; }   // a new campaign opens on First Light's walled slum: the full Undercity needs an Uplink raid (as UndercityCritiqueCapture)
            run.Raid.WavesOn = false; run.Raid.Enemies.Clear(); run.Raid.Queue.Clear(); run.Paused = true; run.CameraFree = true; Time.timeScale = 0f;
            for (int i = 0; i < 20; i++) yield return null;
            var cam = run.Cam; var rt = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
            Debug.Log("UCHA district " + run.Raid.District.Level.Profile + " t " + Time.timeSinceLevelLoad);
            var d = run.Raid.District;

            IEnumerator Shot(string dir, string name, Vector3 m, Vector3 pos, float yaw, float pitch = 40f)
            {
                var m0 = run.Raid.Mechs[0]; m0.X = m.x; m0.Y = m.y; m0.Z = m.z; m0.Grounded = true; run.Actors.Stand(0, m);
                cam.transform.SetPositionAndRotation(pos, Quaternion.Euler(pitch, yaw, 0f)); cam.fieldOfView = 52f;
                { float t0 = Time.realtimeSinceStartup; int f = 0; while (f++ < 8 || Time.realtimeSinceStartup - t0 < 1.0f) yield return null; }   // the wet lobes fade in on real time
                var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
                int dc = UnityEditor.UnityStats.drawCalls, sp = UnityEditor.UnityStats.setPassCalls, tr = UnityEditor.UnityStats.triangles;
                var old = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = old;
                cam.targetTexture = prev;
                Directory.CreateDirectory(outDir);   // one flat folder, <dir>--<name>: the Review Desk keys a gallery by 48 characters of its path
                File.WriteAllBytes(Path.Combine(outDir, dir + "--" + name + ".jpg"), tex.EncodeToJPG(85)); Object.Destroy(tex);
                Debug.Log($"UCHA shot {dir}/{name} mech {m} cam {pos} yaw {yaw} draws {dc} setpass {sp} tris {tr}");
            }

            IEnumerator Set(bool on)
            {
                LookProfile.SetNight(NightMode.On); SetAll(on);
                for (int i = 0; i < 30; i++) yield return null;
            }

            bool full = System.Environment.GetEnvironmentVariable("UCHA_ONLY64") != "1";   // 3b-2: UCHA_ONLY64=1 shoots only the screen past index 64 (the takeover's reach)
            foreach (bool on in full ? new[] { false, true } : new[] { true })
            {
                if (!full) { yield return Set(true); break; }
                yield return Set(on);
                foreach (var v in Views) yield return Shot(on ? "after" : "before", v.Name, v.Mech, v.Cam, v.Yaw);
            }
            // after only: a frame at each street projector (the mech 30 m short of it, facing it) and each route mast (28 m in front of its face)
            foreach (var h in full ? UndercityLandmark.PlanHolos(d) : new List<UndercityLandmark.Holo>())
            {
                var m = h.Foot - Vector3.right * 30f; var c = m - Vector3.right * 23.29f + Vector3.up * 23.54f;
                Debug.Log($"UCHA holo {h.Name} at {h.Foot}");
                yield return Shot("after", "h-" + h.Name.Replace(' ', '-'), m, c, 90f);
            }
            foreach (var s in full ? UndercityLandmark.PlanScreens(d) : new List<UndercityLandmark.Screen>())
            {
                Debug.Log($"UCHA screen look {s.Look} route {s.Route} market {s.Market} mast {s.Mast} pos {s.Pos} n {s.N} {s.W}x{s.H} cant {s.Cant}");
                if (!s.Route) continue;
                var fwd = -s.N; var m = new Vector3(s.Pos.x, s.MastFoot, s.Pos.z) + s.N * 28f; float yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
                var c = m - fwd * 23.29f + Vector3.up * 23.54f;
                yield return Shot("after", "m-route-" + s.Look, m, c, yaw);
            }
            // the Krew's takeover (GDD-D269): the raid stays paused and its clock is Raid.Tick x Dt, so each frame is one set tick. The relays are spliced at t0, the Uplink
            // activates 5 s later, the zone is taken at 35 s. Captures: the splice's tear and flash, the front passing (1.5 s and 3 s in), the hold, and the taken block.
            var raid = run.Raid; int t0 = 600; raid.Spec.Kind = Hardlight.Sim.RaidKind.Uplink; raid.Tick = t0; raid.DevSpliceRelays(); raid.ActivatedAt = t0 + 5 * 60; raid.Phase = Hardlight.Sim.ExtractPhase.Boss;
            IEnumerator Take(string name, float secs, string view)
            {
                raid.Tick = t0 + Mathf.RoundToInt(secs * 60f); raid.Phase = name == "taken" ? Hardlight.Sim.ExtractPhase.Choose : Hardlight.Sim.ExtractPhase.Boss; raid.Charge = Mathf.Clamp01((secs - 5f) / 90f);   // the zone's real 90 s charge, from the activation
                for (int i = 0; i < 4; i++) yield return null;
                foreach (var v in Views) if (v.Name.StartsWith(view)) yield return Shot("takeover-" + name, v.Name, v.Mech, v.Cam, v.Yaw);
                if (view == "09") foreach (var s in UndercityLandmark.PlanScreens(d))   // a straight-on frame of each screen (14 m out, level), the faces read whole
                {
                    var fwd = -s.N; var mm = new Vector3(s.Pos.x, 1f, s.Pos.z) + s.N * 30f; var cc = new Vector3(s.Pos.x, s.Pos.y, s.Pos.z) + s.N * 16f;
                    yield return Shot("takeover-" + name, "s" + s.Look, mm, cc, Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg, 4f);
                }
            }
            foreach (var view in full ? new[] { "04", "09", "05" } : new string[0])
            {
                yield return Take("splice-flash", 0.55f, view); yield return Take("front-1p5s", 5f + 1.5f, view); yield return Take("front-3s", 5f + 3f, view);
                yield return Take("hold-15s", 5f + 15f, view); yield return Take("hold-45s", 5f + 45f, view); yield return Take("taken", 100f, view);
            }
            // 3b-2: the takeover reaches a screen past index 64 (KrewTakeover.MaxScreens 256): the first non-mast screen with a look of 66 or more, straight on, before the front, as the front passes and taken
            {
                UndercityLandmark.Screen? past = null; float best = 1e9f; var ex = raid.Level.Extract;
                foreach (var s in UndercityLandmark.PlanScreens(d))   // the front leaves the terminal at 60 m/s: a screen about 150 m out flips 2.5 s in, so the frames catch the pink mid-spread
                {
                    if (s.Look < 66 || s.Mast || s.Neon) continue;
                    UndercityLandmark.Basis(s, out _, out _, out _, out var cc); float dd = Mathf.Abs(Vector2.Distance(new Vector2(cc.x, cc.z), new Vector2(ex[0], ex[2])) - 150f);
                    if (dd < best) { best = dd; past = s; }
                }
                Assert.IsTrue(past.HasValue, "a screen past index 64"); var ps = past.Value;
                UndercityLandmark.Basis(ps, out _, out _, out _, out var pctr); float dist = Vector2.Distance(new Vector2(pctr.x, pctr.z), new Vector2(ex[0], ex[2])), arr = Mathf.Min(dist / KrewTakeover.FrontSpeed, KrewTakeover.FrontCap);
                Debug.Log($"UCHA past64 look {ps.Look} of {UndercityLandmark.PlanScreens(d).Count} pos {ps.Pos} n {ps.N} {ps.W}x{ps.H} {dist:0} m from the terminal, front arrives {arr:0.00} s after the activation");
                var pf = -ps.N; var pm = new Vector3(ps.Pos.x, 1f, ps.Pos.z) + ps.N * 30f; var pc = new Vector3(ps.Pos.x, ps.Pos.y, ps.Pos.z) + ps.N * 24f; float pyaw = Mathf.Atan2(pf.x, pf.z) * Mathf.Rad2Deg;
                raid.ActivatedAt = -1; raid.Tick = t0; raid.Phase = Hardlight.Sim.ExtractPhase.Waves; for (int i = 0; i < 4; i++) yield return null;
                yield return Shot("takeover-past64", "s" + ps.Look + "-0-before", pm, pc, pyaw, 4f);
                raid.ActivatedAt = t0 + 5 * 60; raid.Phase = Hardlight.Sim.ExtractPhase.Boss;
                foreach (var st in new[] { ("1-front-1s-ahead", arr - 1f), ("2-front-0p2s-in", arr + 0.2f), ("3-front-1p5s-after", arr + 1.5f), ("4-hold", 15f), ("5-taken", 100f - 5f) })
                {
                    float secs = 5f + Mathf.Max(0f, st.Item2); raid.Tick = t0 + Mathf.RoundToInt(secs * 60f); raid.Phase = st.Item1.StartsWith("5") ? Hardlight.Sim.ExtractPhase.Choose : Hardlight.Sim.ExtractPhase.Boss; raid.Charge = Mathf.Clamp01((secs - 5f) / 90f);
                    for (int i = 0; i < 4; i++) yield return null;
                    yield return Shot("takeover-past64", "s" + ps.Look + "-" + st.Item1, pm, pc, pyaw, 4f);
                }
            }
            raid.ActivatedAt = -1; raid.Phase = Hardlight.Sim.ExtractPhase.Waves; raid.Tick = t0;
            if (!full) { rt.Release(); Time.timeScale = 1f; HlGame.SaveDirOverride = null; yield break; }
            // day: the lit boards and the screens by day
            LookProfile.SetNight(NightMode.Off); for (int i = 0; i < 30; i++) yield return null;
            foreach (var v in Views) if (v.Name.StartsWith("04") || v.Name.StartsWith("09") || v.Name.StartsWith("07b")) yield return Shot("after-day", v.Name, v.Mech, v.Cam, v.Yaw);
            LookProfile.SetAll(true);
            rt.Release(); Time.timeScale = 1f; HlGame.SaveDirOverride = null;
        }
    }
}
#endif
