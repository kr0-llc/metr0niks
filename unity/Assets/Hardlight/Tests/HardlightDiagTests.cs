using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Hardlight.InkKit;
using Hardlight.Runtime;
using Hardlight.Runtime.Diag;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hardlight.Tests
{
    // Mac performance and diagnostics (kr0 2026-11-15): the frame stats, display and diagnostics settings, the bug report zip, the perf log,
    // the frame clock, the Breaker's frame-rate-independent body lag and the Mac build's Retina switch. One rule per test; views only.
    public class HardlightDiagTests
    {
        static readonly string[] Keys = { DisplaySettings.VSyncKey, DisplaySettings.ScaleKey, DiagSettings.OverlayKey, DiagSettings.LogKey };
        readonly Dictionary<string, (bool has, int i, float f)> saved = new Dictionary<string, (bool, int, float)>();
        string tmp;

        [SetUp]
        public void SetUp()
        {
            saved.Clear();
            foreach (var k in Keys) saved[k] = (PlayerPrefs.HasKey(k), PlayerPrefs.GetInt(k, 0), PlayerPrefs.GetFloat(k, 0f));
            tmp = Path.Combine(Path.GetTempPath(), "hl-diag-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var kv in saved)   // kr0's own Editor settings come back as they were
            {
                if (!kv.Value.has) PlayerPrefs.DeleteKey(kv.Key);
                else if (kv.Key == DisplaySettings.ScaleKey) PlayerPrefs.SetFloat(kv.Key, kv.Value.f);
                else PlayerPrefs.SetInt(kv.Key, kv.Value.i);
            }
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
        }

        // ---- FrameStats

        [Test]
        public void FrameStats_AvgP99AndWorst_OnAKnownSeries()
        {
            var s = new FrameStats();
            for (int i = 0; i < 200; i++) s.Add(i * 0.01f, i % 50 == 49 ? 0.040f : 0.010f);   // 196 frames of 10 ms, 4 of 40 ms
            s.Compute(1.99f);
            Assert.AreEqual(200, s.Frames);
            Assert.AreEqual(10.6f, s.AvgMs, 1e-3f);
            Assert.AreEqual(40f, s.P99Ms, 1e-3f);
            Assert.AreEqual(40f, s.WorstMs, 1e-3f);
        }

        [Test]
        public void FrameStats_ReadsOnlyTheLastTwoSeconds()
        {
            var s = new FrameStats();
            s.Add(0f, 0.5f);                               // an old hitch
            for (int i = 1; i <= 10; i++) s.Add(3f + i * 0.016f, 0.016f);
            s.Compute(3.2f);
            Assert.AreEqual(10, s.Frames);
            Assert.AreEqual(16f, s.WorstMs, 1e-3f);
        }

        // ---- settings

        [Test]
        public void Settings_Defaults_VSyncOnScaleOneOverlayOffLogOff()
        {
            DisplaySettings.ResetAll(); DiagSettings.ResetAll();
            Assert.IsTrue(DisplaySettings.VSync);
            Assert.AreEqual(1f, DisplaySettings.RenderScale);
            Assert.IsFalse(DiagSettings.Overlay);
            Assert.IsFalse(DiagSettings.Log);
        }

        [Test]
        public void Settings_RoundTrip()
        {
            DisplaySettings.VSync = false; DisplaySettings.RenderScale = 0.75f; DiagSettings.Overlay = true; DiagSettings.Log = true;
            Assert.IsFalse(DisplaySettings.VSync);
            Assert.AreEqual(0.75f, DisplaySettings.RenderScale);
            Assert.IsTrue(DiagSettings.Overlay);
            Assert.IsTrue(DiagSettings.Log);
        }

        [Test]
        public void RenderScale_SnapsToOneThreeQuartersOrHalf()
        {
            Assert.AreEqual(1f, DisplaySettings.Snap(2f));
            Assert.AreEqual(1f, DisplaySettings.Snap(0.9f));
            Assert.AreEqual(0.75f, DisplaySettings.Snap(0.8f));
            Assert.AreEqual(0.5f, DisplaySettings.Snap(0.6f));
            Assert.AreEqual(0.5f, DisplaySettings.Snap(0.1f));
            PlayerPrefs.SetFloat(DisplaySettings.ScaleKey, 0.7f);
            Assert.AreEqual(0.75f, DisplaySettings.RenderScale);
        }

        [Test]
        public void RenderScale_DefaultIsHalfOnAHighDpiWebCanvas()
        {
            Assert.AreEqual(1f, DisplaySettings.DefaultScaleFor(false, 2160));
            Assert.AreEqual(1f, DisplaySettings.DefaultScaleFor(false, 720));
            Assert.AreEqual(0.5f, DisplaySettings.DefaultScaleFor(true, 1520));   // report 99c53e7c: a retina laptop's browser window
            Assert.AreEqual(0.75f, DisplaySettings.DefaultScaleFor(true, 1200));
            Assert.AreEqual(0.75f, DisplaySettings.DefaultScaleFor(true, 950));
        }

        [Test]
        public void RenderDistance_DefaultIsThreeQuartersOnTheWeb()
        {
            Assert.AreEqual(DisplaySettings.Distances[0], DisplaySettings.DefaultDistanceFor(false));
            Assert.AreEqual(DisplaySettings.Distances[1], DisplaySettings.DefaultDistanceFor(true));
        }

        [Test]
        public void DistanceCull_RunsOnAMoveASettingChangeOrEveryFifteenFrames()
        {
            var at = new Vector3(10f, 5f, 10f);
            Assert.IsFalse(HlRunner.CullNeeded(at + new Vector3(1f, 30f, 1f), at, 260f, 260f, false, false, 3));   // under 2 m in x and z, height ignored
            Assert.IsTrue(HlRunner.CullNeeded(at + new Vector3(2f, 0f, 0f), at, 260f, 260f, false, false, 3));
            Assert.IsTrue(HlRunner.CullNeeded(at, at, 175f, 260f, false, false, 3));
            Assert.IsTrue(HlRunner.CullNeeded(at, at, 260f, 260f, true, false, 3));
            Assert.IsTrue(HlRunner.CullNeeded(at, at, 260f, 260f, false, false, HlRunner.CullEvery));
        }

        [Test]
        public void LensHide_ALensFarFromTheMechNeverHidesIt()
        {
            var mech = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var hide = new MechLensHide();
                hide.Tick(mech.transform, mech.transform.position + Vector3.back * (MechLensHide.FarSkip + 1f), true);
                Assert.IsFalse(hide.Hidden);
                Assert.IsFalse(mech.GetComponent<MeshRenderer>().forceRenderingOff);
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.On, mech.GetComponent<MeshRenderer>().shadowCastingMode);
            }
            finally { UnityEngine.Object.DestroyImmediate(mech); }
        }

        [Test]
        public void VSync_PreflightForceWins()
        {
            Assert.AreEqual(1, DisplaySettings.VSyncCount(true, false));
            Assert.AreEqual(0, DisplaySettings.VSyncCount(false, false));
            Assert.AreEqual(0, DisplaySettings.VSyncCount(true, true));
        }

        // ---- bug report

        [Test]
        public void BugReport_SettingsJsonHoldsOnlyHlKeys()
        {
            var json = BugReport.SettingsJson(new Dictionary<string, string> { { "hl.volume", "0.8" }, { "hl.vsync", "1" }, { "hardlight.reducedEffects", "1" }, { "other", "x" } });
            StringAssert.Contains("\"hl.volume\": \"0.8\"", json);
            StringAssert.Contains("\"hl.vsync\": \"1\"", json);
            StringAssert.DoesNotContain("hardlight.reducedEffects", json);
            StringAssert.DoesNotContain("\"other\"", json);
        }

        [Test]
        public void BugReport_SettingKeysNeverCarryTheNameOrTheNetToken()
        {
            CollectionAssert.DoesNotContain(BugReport.SettingKeys, "hl.name");
            CollectionAssert.DoesNotContain(BugReport.SettingKeys, "hl.nettoken");
            CollectionAssert.DoesNotContain(BugReport.SettingKeys, "hl.lastsession");
        }

        [Test]
        public void BugReport_SystemTextHasNoDeviceNameOrUniqueId()
        {
            var text = BugReport.SystemText();
            StringAssert.Contains("GPU:", text);
            StringAssert.DoesNotContain("deviceName", text);
            StringAssert.DoesNotContain("deviceUniqueIdentifier", text);
            var name = SystemInfo.deviceName; if (!string.IsNullOrEmpty(name) && name.Length > 3) StringAssert.DoesNotContain(name, text);
            var uid = SystemInfo.deviceUniqueIdentifier; if (!string.IsNullOrEmpty(uid) && uid.Length > 8) StringAssert.DoesNotContain(uid, text);
        }

        [Test]
        public void BugReport_DescriptionIsCutAt500()
        {
            Assert.AreEqual(500, BugReport.Trim(new string('a', 700)).Length);
            Assert.AreEqual("", BugReport.Trim(null));
        }




        [Test]
        public void BugReport_RedactsTheHomeFolderAndRelayCodes()
        {
            Assert.AreEqual("Loading ~/Library/Logs/x and ~/y", BugReport.Redact("Loading /Users/pilot/Library/Logs/x and /Users/pilot/y", "/Users/pilot"));
            Assert.AreEqual("C ~/AppData and ~\\AppData", BugReport.Redact("C C:/Users/pilot/AppData and C:\\Users\\pilot\\AppData", "C:\\Users\\pilot"));
            Assert.AreEqual("[Net] hosting relay code=**** on", BugReport.Redact("[Net] hosting relay code=AB12CD on", "/home/pilot"));
        }

        [Test]
        public void BugReport_RedactKeepsOtherCodes()
        {
            Assert.AreEqual("error code: 404, exit code=1", BugReport.Redact("error code: 404, exit code=1", "/home/pilot"));
        }


        // ---- perf log

        [Test]
        public void PerfLog_WritesNothingWhenOff()
        {
            var dir = Path.Combine(tmp, "logs");
            Assert.IsNull(PerfLogWriter.Begin(false, dir, DateTime.Now));
            Assert.IsFalse(Directory.Exists(dir));
        }

        [Test]
        public void PerfLog_KeepsTheLastThreeSessions()
        {
            var dir = Path.Combine(tmp, "logs");
            var t = new DateTime(2026, 11, 15, 9, 0, 0);
            for (int i = 0; i < 5; i++) { var w = PerfLogWriter.Begin(true, dir, t.AddMinutes(i)); w.Row(1f, 0.016f, 1, 0f, 0.5f, true, false, false, 0f); w.Dispose(); File.SetLastWriteTimeUtc(w.Path, DateTime.UtcNow.AddMinutes(i - 10)); }
            var left = PerfLogWriter.Sessions(dir).Select(Path.GetFileName).ToArray();
            CollectionAssert.AreEqual(new[] { "perf-20261115-090200.csv", "perf-20261115-090300.csv", "perf-20261115-090400.csv" }, left);
        }

        [Test]
        public void PerfLog_StopsAtTheCap()
        {
            var w = PerfLogWriter.Begin(true, Path.Combine(tmp, "logs"), DateTime.Now, 300);
            for (int i = 0; i < 100; i++) w.Row(i, 0.016f, 1, 0f, 0.5f, true, false, false, 0f);
            w.Dispose();
            Assert.IsTrue(w.Capped);
            Assert.LessOrEqual(new FileInfo(w.Path).Length, 300 + 80);
        }

        [Test]
        public void PerfLog_RowIsInvariantCsv()
        {
            var w = PerfLogWriter.Begin(true, Path.Combine(tmp, "logs"), DateTime.Now);
            w.Row(12.5f, 0.0167f, 2, 0.15f, 0.25f, false, true, true, 1f);
            w.Dispose();
            var lines = File.ReadAllLines(w.Path);
            Assert.AreEqual(DiagLog.Header, lines[0]);
            Assert.AreEqual("12.500,16.70,2,150.0,0.250,0,1,1,1.00", lines[1]);
        }

        // ---- frame clock

        [Test]
        public void FrameClock_ALongFrameStepsFifteenTicksAndLosesTheRest()
        {
            float acc = 0f;
            int n = FrameClock.Advance(ref acc, 0.4f, 1f, out float lost);
            Assert.AreEqual(15, n);
            Assert.AreEqual(0.15f, lost, 1e-5f);
        }

        [Test]
        public void FrameClock_SteppingMatchesTheOldLoop()
        {
            float a = 0f, b = 0f;
            for (int f = 0; f < 2000; f++)
            {
                float dt = f % 7 == 3 ? 1f / 30f : 1f / 144f;
                int n = FrameClock.Advance(ref a, dt, 1f, out _);
                int old = 0; b += Mathf.Min(dt, 0.25f) * 1f; while (b >= FixedClock.Dt) { old++; b -= FixedClock.Dt; }   // HlRunner before the change
                Assert.AreEqual(old, n, "frame " + f);
                Assert.AreEqual(b, a, "frame " + f);
            }
        }

        // ---- Breaker body lag (review M1, S1)

        // A dash read from the sim at 60 Hz the way the game does it: the velocity jumps in ONE tick (0 to 22 m/s forward-right, as
        // Raid.cs sets it), holds, then drops back to 8 in one tick (the dash end). Frames are rendered at fixed fps, or (fps 0) with an
        // uneven pattern that steps 0, 1 or 2 ticks a frame; the Breaker's lag is fed through TickLag, as ActorViews does.
        // Returns the hips' most negative and most positive pitch, the peak roll, and the number of times the pitch turns.
        static (float minPitch, float maxPitch, float roll, int turns) Lag(int fps)
        {
            Vector3 V(int tick) => tick < 20 ? Vector3.zero : tick < 50 ? new Vector3(0.6f, 0f, 0.8f) * 22f : new Vector3(0.6f, 0f, 0.8f) * 8f;
            var lag = new TickLag();
            float acc = 0f, pitch = 0f, pv = 0f, roll = 0f, minP = 0f, maxP = 0f, maxR = 0f, lastD = 0f; int turns = 0;
            float[] uneven = { 0.004f, 0.026f, 0.012f, 0.031f, 0.002f, 0.0167f, 0.009f, 0.024f };   // 0, 1 or 2 ticks a frame
            int f = 0;
            for (float t = 0f; t < 2f; f++)
            {
                float dt = fps > 0 ? 1f / fps : uneven[f % uneven.Length];
                t += dt;
                int n = FrameClock.Advance(ref acc, dt, 1f, out _);
                for (int k = 0; k < n; k++) lag.Tick(V(lag.Ticks));
                var imp = lag.Impulse(acc / FixedClock.Dt, 0f);
                var target = imp / dt;
                float before = pitch;
                Breaker.LagStep(ref pitch, ref pv, ref roll, new Vector2(Mathf.Clamp(target.x, -18f, 18f), Mathf.Clamp(target.y, -12f, 12f)), 0f, dt);
                float d = pitch - before;
                if (Mathf.Abs(d) > 1e-4f) { if (lastD != 0f && Mathf.Sign(d) != Mathf.Sign(lastD)) turns++; lastD = d; }
                minP = Mathf.Min(minP, pitch); maxP = Mathf.Max(maxP, pitch); maxR = Mathf.Max(maxR, roll);
            }
            return (minP, maxP, maxR, turns);
        }

        [Test]
        public void BreakerLag_OneTickDash_PeaksMatchAt30_45_60_144FpsAndUneven()
        {
            var r60 = Lag(60);
            Assert.Less(r60.minPitch, -0.1f); Assert.Greater(r60.maxPitch, 0.05f); Assert.Greater(r60.roll, 0.05f);
            foreach (var fps in new[] { 30, 45, 144, 0 })
            {
                var r = Lag(fps); string at = fps == 0 ? "uneven 0/1/2 ticks" : fps + " fps";
                Assert.AreEqual(r60.minPitch, r.minPitch, Mathf.Abs(r60.minPitch) * 0.1f, at + " dash pitch");
                Assert.AreEqual(r60.maxPitch, r.maxPitch, Mathf.Abs(r60.maxPitch) * 0.1f, at + " dash-end pitch");
                Assert.AreEqual(r60.roll, r.roll, Mathf.Abs(r60.roll) * 0.1f, at + " roll");
            }
        }

        [Test]
        public void BreakerLag_NoFrameToFrameFlipAtAnyFps()
        {
            // into the dash lean and out, into the dash-end lean and out: three turns at most, never a frame-to-frame wobble
            foreach (var fps in new[] { 30, 45, 60, 144, 0 }) Assert.LessOrEqual(Lag(fps).turns, 3, fps + " fps");
        }

        [Test]
        public void TickLag_ATickReachesTheLagOnceForOneTickOfTime()
        {
            var lag = new TickLag();
            lag.Tick(Vector3.zero); lag.Tick(Vector3.zero); lag.Impulse(1f, 0f);
            lag.Tick(new Vector3(0f, 0f, 1f));                       // 60 m/s^2 forward: pitch target -9 (clamped), for one tick
            var a = lag.Impulse(0.5f, 0f); var b = lag.Impulse(1f, 0f);
            Assert.AreEqual(-9f * FixedClock.Dt, a.x + b.x, 1e-5f);
            Assert.AreEqual(a.x, b.x, 1e-5f);
        }

        [Test]
        public void TickLag_NoTickNoTimeGivesNoLean()
        {
            var lag = new TickLag();
            lag.Tick(Vector3.zero); lag.Tick(new Vector3(0f, 0f, 22f)); lag.Impulse(0.2f, 0f);
            Assert.AreEqual(Vector2.zero, lag.Impulse(0.2f, 0f));   // paused, Held or the raid over: the frame's visual time did not move
        }

        [Test]
        public void TickLag_FirstTickHasNoAcceleration()
        {
            var lag = new TickLag();
            lag.Impulse(0f, 0f);
            lag.Tick(new Vector3(0f, 0f, 22f)); lag.Tick(new Vector3(0f, 0f, 22f));   // spawned moving: no jump from zero
            Assert.AreEqual(Vector2.zero, lag.Impulse(1f, 0f));
        }

        // ---- Mac build

        [Test]
        public void MacBuild_TurnsRetinaOffAndPutsItBack()
        {
            var t = Type.GetType("Hardlight.Runtime.HardlightBuild, Hardlight.Runtime.Editor");
            Assert.IsNotNull(t, "HardlightBuild");
            var off = t.GetMethod("MacRetinaOff");
            bool was = PlayerSettings.macRetinaSupport;
            try
            {
                PlayerSettings.macRetinaSupport = true;
                bool found = (bool)off.Invoke(null, new object[] { BuildTarget.StandaloneOSX });
                Assert.IsTrue(found);
                Assert.IsFalse(PlayerSettings.macRetinaSupport, "Mac target: Retina off");
                PlayerSettings.macRetinaSupport = true;
                off.Invoke(null, new object[] { BuildTarget.StandaloneWindows64 });
                Assert.IsTrue(PlayerSettings.macRetinaSupport, "other targets leave it alone");
            }
            finally { PlayerSettings.macRetinaSupport = was; }
        }

        [Test]
        public void MacBuild_RestoresRetinaInItsFinally()
        {
            var src = File.ReadAllText(Path.Combine(Application.dataPath, "Hardlight/Runtime/Editor/HardlightBuild.cs"));
            int fin = src.IndexOf("finally", src.IndexOf("static void Build(", StringComparison.Ordinal), StringComparison.Ordinal);
            Assert.Greater(fin, 0);
            StringAssert.Contains("PlayerSettings.macRetinaSupport = retina;", src.Substring(fin));
        }
    }
}
