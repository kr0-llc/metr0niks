// SailOut U-4: the QA playthrough video of the whole Uplink mission. Enters Play in SailOutUplink at a 1280x720 Game view, records it with
// SoRecorder (20 fps of game time, Time.captureFramerate) and plays like a pilot through the real input seams, not by teleport: the chase
// camera turns toward where it goes and SoMech.TestMove walks camera-relative (W plus mouse), Bell-E's saw and the RMB rocket lock ring
// (Perfect and Good releases) fight the drones on the move, E is held at the relays, a vault, a maintenance droid and the terminal, the slum
// roof is a real jump with the jet. The Juggernaut is fought with god mode (the console's `god`), circled, rocket-locked, then F5 to the
// Breaker for pile-bunker Perfects. Long walks with no enemy in sight are time-lapsed (one frame in 3); fights are captured every frame.
// A stuck pilot jumps, then is nudged to the next waypoint (logged as a bug). Timeline with video timestamps: /tmp/claude-1000/qa-run/qa-log.txt.
// After Play: ffmpeg makes /tmp/claude-1000/qa-run/sailout-uplink-qa.mp4 (H.264, yuv420p) and the 12-frame sheet.jpg.
// Menu: Metr0niks/SailOut/QA Playthrough Video. From eval: SailOut.EditorTools.SoQaRun.Start(); Status() reads the log.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace SailOut.EditorTools
{
    [InitializeOnLoad]
    public static class SoQaRun
    {
        public const string Root = "/tmp/claude-1000/qa-run/", Frames = Root + "frames/", LogPath = Root + "qa-log.txt";
        public const string Mp4 = Root + "sailout-uplink-qa.mp4", Sheet = Root + "sheet.jpg";
        public const int Fps = 20, Lapse = 3;
        public const float RunLimit = 720f;
        const string On = "SoQaRun.On", Encode = "SoQaRun.Encode";
        static Pilot run;

        static SoQaRun() { EditorApplication.update -= Tick; EditorApplication.update += Tick; }

        [MenuItem("Metr0niks/SailOut/QA Playthrough Video")]
        public static void Start()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("QA Playthrough: the Editor is already in Play."); return; }
            Directory.CreateDirectory(Root);
            File.WriteAllText(LogPath, $"QA PLAYTHROUGH started {DateTime.Now:HH:mm:ss}\n");
            EditorSceneManager.OpenScene(SoUplinkScene.ScenePath, OpenSceneMode.Single);
            try { PlayModeWindow.SetCustomRenderingResolution(1280, 720, "QA 720p"); } catch (Exception e) { L("could not set the Game view to 1280x720: " + e.Message); }
            SessionState.SetBool(On, true); SessionState.SetBool(Encode, false);
            run = null;
            EditorApplication.EnterPlaymode();
        }

        public static string Status() => File.Exists(LogPath) ? File.ReadAllText(LogPath) : "no log";
        static void L(string s) { try { File.AppendAllText(LogPath, s + "\n"); } catch { } }

        static void Tick()
        {
            if (SessionState.GetBool(Encode, false) && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                SessionState.SetBool(Encode, false);
                MakeVideo();
                return;
            }
            if (!SessionState.GetBool(On, false)) return;
            if (!EditorApplication.isPlaying) { if (run != null) { run.Abort("play ended before the run finished"); run = null; } return; }
            if (run == null)
            {
                var m = UnityEngine.Object.FindFirstObjectByType<SoUplinkMission>();
                if (!m || !m.Mech) return;
                run = new Pilot(m);
            }
            if (run.Step()) run = null;
        }

        // ffmpeg the frames into the mp4, then a 4x3 sheet of 12 evenly spaced frames. Runs detached; its output goes to the log.
        public static void MakeVideo()
        {
            int n = Directory.Exists(Frames) ? Directory.GetFiles(Frames, "*.jpg").Length : 0;
            if (n == 0) { L("ENCODE: no frames"); return; }
            int every = Mathf.Max(1, n / 12);
            string cmd = $"/usr/bin/ffmpeg -y -loglevel error -framerate {Fps} -i {Frames}f%05d.jpg -c:v libx264 -preset slow -crf 28 -maxrate 3M -bufsize 6M -pix_fmt yuv420p -movflags +faststart {Mp4}"
                + $" && /usr/bin/ffmpeg -y -loglevel error -i {Frames}f%05d.jpg -vf \"select='not(mod(n\\,{every}))',scale=640:360,tile=4x3\" -frames:v 1 -q:v 3 {Sheet}"
                + $" && echo ENCODE DONE {n} frames, $(stat -c %s {Mp4}) bytes";
            L($"ENCODE: {n} frames ({n / (float)Fps:0.0} s of video)");
            var psi = new ProcessStartInfo("/bin/bash", "-c \"" + cmd.Replace("\\", "\\\\").Replace("\"", "\\\"") + $" >> {LogPath} 2>&1\"") { UseShellExecute = false, CreateNoWindow = true };
            Process.Start(psi);
        }

        sealed class Pilot
        {
            readonly SoUplinkMission m;
            readonly SoMech mech;
            readonly SoChaseCam chase;
            readonly SoRecorder rec;
            readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
            readonly float t0;
            int lastFrame = -1; bool finished;
            string lastPhase = "";
            int errors, noise, nudges, perfects, goods, misses, pileP, lastBellSeq, lastBrkSeq;
            string firstError;
            float engageUntil, strafeFlip; int strafe = 1;
            bool droidDone, godOn; Vector3? lastGood;

            public Pilot(SoUplinkMission mission)
            {
                m = mission; mech = m.Mech; t0 = Time.time;
                chase = mech.View ? mech.View.GetComponent<SoChaseCam>() : null;
                AudioListener.volume = 0f;
                Application.logMessageReceived += OnLog;
                rec = SoRecorder.Begin(Frames, Fps);
                rec.Every = 2;
                stack.Push(Main());
                Log($"pilot armed; recording {rec.Width}x{rec.Height} at {Fps} fps of game time");
            }

            static string Fmt(Vector3 v) => $"({v.x:0},{v.y:0.0},{v.z:0})";
            static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
            Vector3 Pos => mech.transform.position;
            SoBellE Bell => SoFrames.Instance && SoFrames.Instance.Current != SoFrame.BellE ? null : mech.GetComponent<SoBellE>();
            SoBreakerArms Brk => SoBreakerArms.Instance && SoBreakerArms.Instance.Active ? SoBreakerArms.Instance : null;

            void OnLog(string msg, string st, LogType type)
            {
                if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
                if (st != null && st.Contains("TDZoneTrigger")) { noise++; return; }
                if (errors++ == 0) firstError = msg;
                Log($"CONSOLE {type}: {msg.Split('\n')[0]}");
            }

            void Log(string s)
            {
                float v = rec ? rec.VideoTime : 0f;
                string line = $"[video {(int)(v / 60)}:{v % 60:00.0}  game {Time.time - t0,6:0.0}] {s}";
                L(line);
            }

            public void Abort(string why) { Finish(false, why); }

            void Finish(bool ok, string why)
            {
                if (finished) return; finished = true;
                Release();
                Application.logMessageReceived -= OnLog;
                Log($"SCORE: lock releases Perfect {perfects}, Good {goods}, Miss {misses}; pile-bunker Perfects {pileP}; nudges {nudges}; console errors {errors}{(errors > 0 ? " (first: " + firstError + ")" : "")}; TDZoneTrigger noise {noise}");
                Log((ok ? "DONE" : "FAIL") + ": " + why + $"  frames {(rec ? rec.Written : 0)}");
                L(ok ? "RESULT DONE" : "RESULT FAIL: " + why);
                SessionState.SetBool(On, false);
                SessionState.SetBool(Encode, true);
                if (rec) rec.End();
                Time.captureFramerate = 0; AudioListener.volume = 1f; SoHealth.God = false; SoMaintDroids.TestE = false;
                if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            }

            void Release()
            {
                if (!mech) return;
                mech.TestMove = Vector2.zero; mech.TestRun = false; mech.TestJumpHeld = false;
                if (m) m.TestE = false;
                var b = mech.GetComponent<SoBellE>(); if (b) { b.TestSaw = false; b.TestLockHold = false; }
                var k = SoBreakerArms.Instance; if (k) { k.TestLight = false; k.TestHold = false; }
            }

            public bool Step()
            {
                if (finished) return true;
                if (Time.frameCount == lastFrame) return false;
                lastFrame = Time.frameCount;
                if (!m || !mech) { Finish(false, "the mission or the mech vanished"); return true; }
                try
                {
                    Observe();
                    if (Time.time - t0 > RunLimit) { Finish(false, $"the run did not finish within {RunLimit:0} s (phase {m.PhaseName})"); return true; }
                    while (stack.Count > 0)
                    {
                        var top = stack.Peek();
                        if (!top.MoveNext()) { stack.Pop(); continue; }
                        if (top.Current is IEnumerator sub) { stack.Push(sub); continue; }
                        break;
                    }
                    if (stack.Count == 0 && !finished) Finish(false, "script ended without a verdict");
                }
                catch (Exception e) { Finish(false, "pilot exception " + e); }
                return finished;
            }

            void Observe()
            {
                if (m.PhaseName != lastPhase) { Log($"PHASE {lastPhase} -> {m.PhaseName}  {State()}"); lastPhase = m.PhaseName; }
                var hp = SoHealth.Player;
                if (!godOn && hp && hp.Hp < hp.Max * 0.35f) God($"armour low ({hp.Hp:0}/{hp.Max:0})");
                var b = mech.GetComponent<SoBellE>();
                if (b && b.LockSeq != lastBellSeq)
                {
                    if (!b.Locking && b.GradeT < 0.2f && b.LockSeq > 0)
                    {
                        var g = b.LastGrade; if (g == SoGrade.Perfect) perfects++; else if (g == SoGrade.Good) goods++; else if (g == SoGrade.Miss) misses++;
                        Log($"ROCKET LOCK released: {g.ToString().ToUpperInvariant()}");
                    }
                    lastBellSeq = b.LockSeq;
                }
                var k = SoBreakerArms.Instance;
                if (k && k.Seq != lastBrkSeq)
                {
                    if (!k.RingActive && k.GradeT < 0.2f) { if (k.LastGrade == SoGrade.Perfect) pileP++; Log($"PILE BUNKER: {k.LastGrade.ToString().ToUpperInvariant()} (combo x{k.Combo})"); }
                    lastBrkSeq = k.Seq;
                }
            }

            void God(string why)
            {
                godOn = true;
                SoCmd.Scan();
                string r = SoCmd.All.TryGetValue("god", out var c) ? c.Run(new[] { "on" }) : null;
                if (r == null) SoHealth.God = true;
                Log($"CONSOLE `god on` ({why}): {SoHealth.God}");
            }

            string State()
            {
                var hp = SoHealth.Player; var j = SoJuggernaut.Instance;
                return $"[hp {(hp ? hp.Hp : 0):0}/{(hp ? hp.Max : 0):0}, spliced {m.Spliced}/{m.RelayCount}, charge {m.Charge * 100f:0}%, drones {SoDrones.Alive}{(j ? $", boss {j.Hp:0}/{j.MaxHp:0} {j.MoveName}" : "")}, pos {Fmt(Pos)}]";
            }

            // ---------------------------------------------------------------- the pilot's hands

            // Turns the chase camera toward a world point (the mouse); returns the angle still to go.
            float Look(Vector3 p, float rate = 260f, bool pitchToo = true, float restPitch = 14f)
            {
                if (!chase) return 0f;
                var pivot = Pos + Vector3.up * chase.Height; var d = p - pivot;
                float flat = new Vector2(d.x, d.z).magnitude;
                if (flat < 0.5f) return 0f;
                float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                float pitch = pitchToo ? Mathf.Clamp(-Mathf.Atan2(d.y, flat) * Mathf.Rad2Deg, -20f, 45f) : restPitch;
                float dt = Mathf.Max(Time.deltaTime, 0.001f);
                chase.Yaw = Mathf.MoveTowardsAngle(chase.Yaw, yaw, rate * dt);
                chase.Pitch = Mathf.MoveTowards(chase.Pitch, pitch, rate * 0.5f * dt);
                return Mathf.Abs(Mathf.DeltaAngle(chase.Yaw, yaw)) + (pitchToo ? Mathf.Abs(chase.Pitch - pitch) : 0f);
            }

            // W/A/S/D toward a world direction, relative to where the camera faces now.
            void Stick(Vector3 worldDir, float amount = 1f)
            {
                worldDir.y = 0f;
                if (worldDir.sqrMagnitude < 0.0001f || amount <= 0f) { mech.TestMove = Vector2.zero; return; }
                var local = Quaternion.Euler(0f, -(chase ? chase.Yaw : mech.transform.eulerAngles.y), 0f) * worldDir.normalized;
                mech.TestMove = new Vector2(local.x, local.z) * amount;
            }

            static bool Visible(Vector3 from, Vector3 to)
            {
                var d = to - from;
                return !Physics.Raycast(from, d.normalized, d.magnitude - 1.5f, SoDrones.LevelMask, QueryTriggerInteraction.Ignore);
            }

            SoDrone Threat(float range = 34f)
            {
                SoDrone best = null; float bd = range;
                var eye = Pos + Vector3.up * 4f;
                foreach (var d in SoDrone.All)
                {
                    if (!d || d.Dead || d.Asleep || d.Lifting) continue;
                    float x = Vector3.Distance(eye, d.LockPoint);
                    if (x < bd && Visible(eye, d.LockPoint)) { bd = x; best = d; }
                }
                return best;
            }

            // Fire at a point this frame: the saw when on target, the rocket lock ring on a hovered mob (two Perfects in three, else a Good).
            void Shoot(Vector3 at, float err, bool lockOk = true)
            {
                var b = Bell; var k = Brk;
                if (b)
                {
                    b.TestSaw = err < 6f;
                    if (b.Locking) { if (!b.TestLockHold && b.LockT < 0.05f) b.TestLockHold = true; }
                    else
                    {
                        b.TestLockHold = false;
                        if (lockOk && err < 4f && b.RocketLeft <= 0f && b.Hover.Valid && b.Hover.Alive)
                        {
                            b.TestReleaseAt = UnityEngine.Random.value < 0.67f ? 1.0f : 0.78f;
                            b.TestLockPress = true; b.TestLockHold = true;
                        }
                    }
                }
                if (k)
                {
                    k.TestLight = err < 6f && k.Heat < 0.65f && !k.Overheated && !k.RingActive;
                }
            }

            void HoldFire()
            {
                var b = mech.GetComponent<SoBellE>(); if (b) { b.TestSaw = false; if (!b.Locking) b.TestLockHold = false; }
                var k = SoBreakerArms.Instance; if (k) k.TestLight = false;
            }

            // One frame of run-and-gun toward a waypoint: aim at the nearest awake drone if one is in sight and keep walking.
            bool CombatFrame(Vector3 goal, float moveAmount)
            {
                var t = Threat();
                if (!t) { HoldFire(); return false; }
                float err = Look(t.LockPoint, 300f);
                Shoot(t.LockPoint, err);
                var toGoal = goal - Pos;
                if (Flat(goal, Pos) > 1.5f) Stick(toGoal, moveAmount); else Stick(Vector3.zero);
                return true;
            }

            // ---------------------------------------------------------------- the route

            List<Vector3> Plan(Vector3 to, float tol, string what)
            {
                var start = Pos; float yaw = mech.transform.eulerAngles.y;
                Physics.IgnoreLayerCollision(0, SoDrone.Layer, true);
                mech.Warp(new Vector3(0f, 3000f, 0f), 0f, true);   // out of the walker's way, back the same frame
                Physics.SyncTransforms();
                List<Vector3> p;
                try { p = SoRoute.Walk(start, to, tol, 200000, out int ex); }
                finally { Physics.IgnoreLayerCollision(0, SoDrone.Layer, false); mech.Warp(start, yaw, false); Physics.SyncTransforms(); }
                if (p.Count == 0) Log($"NO ROUTE to {what} {Fmt(to)} from {Fmt(start)}");
                return p;
            }

            IEnumerator Go(Vector3 to, float tol, string what, float lapseOk = 1f)
            {
                { float g = Time.time + 3f; while (mech.Move != SoMove.Ground && Time.time < g) yield return null; }   // plan from the ground, not mid-fall
                var path = Plan(to, tol, what);
                if (path.Count == 0 && lastGood.HasValue && Flat(Pos, lastGood.Value) > 1.5f)
                {
                    // back to the last spot a route reached, then plan again (a pilot backs out of a dead end)
                    Log($"backing out to {Fmt(lastGood.Value)} to find a way to {what}");
                    yield return Straight(lastGood.Value, 1.5f, 6f, "the last good spot");
                    if (finished) yield break;
                    path = Plan(to, tol, what);
                }
                if (path.Count == 0)
                {
                    path = new List<Vector3>();   // a straight line in 2 m steps
                    var a = Pos; int n = Mathf.Max(1, Mathf.CeilToInt(Flat(a, to) / 2f));
                    for (int i = 0; i <= n; i++) path.Add(Vector3.Lerp(a, to, i / (float)n));
                }
                else lastGood = path[path.Count - 1];
                float len = 0f; for (int i = 1; i < path.Count; i++) len += Vector3.Distance(path[i - 1], path[i]);
                Log($"WALK to {what}: {len:0} m, {path.Count} nodes");
                yield return Follow(path, tol, what);
            }

            IEnumerator Follow(List<Vector3> path, float tol, string what)
            {
                int idx = 1; float checkT = Time.time + 2.5f; Vector3 checkP = Pos; int stuck = 0;
                float limit = Time.time + 40f + path.Count * 2f;
                mech.TestRun = true;
                var end = path[path.Count - 1];
                while (true)
                {
                    if (finished) yield break;
                    while (idx < path.Count - 1 && Flat(Pos, path[idx]) < 3f) idx++;
                    if (Flat(Pos, end) < Mathf.Max(1.5f, tol) && Mathf.Abs(Pos.y - end.y) < 3f) break;
                    if (Time.time > limit) { nudges++; Log($"BUG? walk to {what} timed out at {Fmt(Pos)}: nudged to the end {Fmt(end)}"); mech.Warp(end + Vector3.up * 0.05f, mech.transform.eulerAngles.y, false); break; }
                    var wp = path[idx];
                    bool fighting = CombatFrame(wp, 1f);
                    rec.Every = fighting ? 1 : Lapse;
                    if (!fighting)
                    {
                        // look a little further along the path than the next node, as a pilot does
                        var ahead = path[Mathf.Min(idx + 2, path.Count - 1)];
                        float err = Look(ahead + Vector3.up * 3f, 200f, false);
                        Stick(wp - Pos, err > 70f ? 0.4f : 1f);
                    }
                    if (Time.time >= checkT)
                    {
                        if (Vector3.Distance(Pos, checkP) < 1.0f)
                        {
                            stuck++;
                            if (stuck == 1) { mech.TestJump = true; Log($"stuck at {Fmt(Pos)} on the way to {what}: jump"); }
                            else { nudges++; var n = path[Mathf.Min(idx + 1, path.Count - 1)]; Log($"BUG? stuck at {Fmt(Pos)} on the way to {what}: nudged to {Fmt(n)}"); mech.Warp(n + Vector3.up * 0.05f, mech.transform.eulerAngles.y, false); idx = Mathf.Min(idx + 1, path.Count - 1); stuck = 0; }
                        }
                        else stuck = 0;
                        checkT = Time.time + 2.5f; checkP = Pos;
                    }
                    yield return null;
                }
                mech.TestMove = Vector2.zero; HoldFire();
            }

            // Straight-line steps for short hops (cubes, a pod): no route, a few seconds at most.
            IEnumerator Straight(Vector3 to, float tol, float secs, string what)
            {
                float e = Time.time + secs; mech.TestRun = true;
                while (Time.time < e && Flat(Pos, to) > tol)
                {
                    if (finished) yield break;
                    if (!CombatFrame(to, 1f)) { Look(to + Vector3.up * 2f, 260f, false); Stick(to - Pos); }
                    yield return null;
                }
                mech.TestMove = Vector2.zero;
                if (Flat(Pos, to) > tol) Log($"did not reach {what} at {Fmt(to)} in {secs:0} s (at {Fmt(Pos)})");
            }

            IEnumerator Wait(float secs, Vector3? fightFrom = null)
            {
                float e = Time.time + secs;
                while (Time.time < e) { if (finished) yield break; if (fightFrom.HasValue) { if (!CombatFrame(fightFrom.Value, 0.6f)) mech.TestMove = Vector2.zero; } yield return null; }
            }

            IEnumerator HoldE(Func<bool> done, float limit, string what, bool droid = false)
            {
                mech.TestMove = Vector2.zero; mech.TestRun = false;
                float s = Time.time; rec.Every = 1;
                if (droid) SoMaintDroids.TestE = true; else m.TestE = true;
                while (!done())
                {
                    if (finished) yield break;
                    if (Time.time - s > limit) { Log($"BUG? {what}: not done after {limit:0} s of holding E  {State()}"); break; }
                    var t = Threat(28f);
                    mech.TestMove = Vector2.zero;
                    if (t) { float err = Look(t.LockPoint, 300f); Shoot(t.LockPoint, err); } else HoldFire();
                    yield return null;
                }
                m.TestE = false; SoMaintDroids.TestE = false; HoldFire();
                Log($"E held {Time.time - s:0.0} s: {what}");
            }

            // ---------------------------------------------------------------- the mission

            static readonly Vector3 JumpBase = new Vector3(-37f, -0.5f, -6f), RoofLanding = new Vector3(-33.3f, 7.9f, -6f);

            IEnumerator Main()
            {
                Log("DROP: the pilot walks out");
                float s = Time.time;
                while (!(m.RunId > 0 && m.Running && !m.Hold && !SoInput.Intro))
                {
                    if (Time.time - s > 60f) { Finish(false, "the run did not start within 60 s"); yield break; }
                    yield return null;
                }
                if (chase) { chase.Distance = 15f; chase.Pitch = 14f; }
                Log($"CONTROL at {Fmt(Pos)}, {m.RelayCount} relays  {State()}");
                yield return Wait(1.5f);

                // the relays, in order; the first is on the slum roof (a real jump), then the slum vault and a droid
                for (int i = 0; i < m.RelayCount; i++)
                {
                    var rb = m.RelayBase(i); bool roof = i == 0 && rb.y > 5f;   // the slum roof is the one jump; the overpass relay has a ramp
                    int idx = i;
                    for (int attempt = 0; attempt < 3 && !m.RelayDone(idx); attempt++)
                    {
                        if (roof)
                        {
                            yield return Go(JumpBase, 1.2f, $"relay {i + 1} (the jump base under the slum roof)");
                            if (finished) yield break;
                            yield return RoofJump();
                            if (finished) yield break;
                        }
                        else { yield return Go(rb, 3f, $"relay {i + 1}"); if (finished) yield break; yield return Straight(rb, 2f, 3f, $"relay {i + 1}'s pad"); }
                        if (Flat(Pos, rb) > 4.5f || Mathf.Abs(Pos.y - rb.y) > 3f) { Log($"BUG? missed relay {i + 1} {Fmt(rb)}: at {Fmt(Pos)} (try {attempt + 1})"); continue; }
                        Log($"AT relay {i + 1}  {State()}");
                        yield return HoldE(() => m.RelayDone(idx), 12f, $"splice relay {i + 1}");
                        if (finished) yield break;
                    }
                    if (!m.RelayDone(idx))
                    {
                        nudges++; Log($"BUG? three tries did not splice relay {i + 1}: put beside it");
                        mech.Warp(rb + Vector3.up * 0.1f, mech.transform.eulerAngles.y, false); yield return null;
                        yield return HoldE(() => m.RelayDone(idx), 12f, $"splice relay {i + 1}");
                        if (finished) yield break;
                    }
                    Log($"{(m.RelayDone(idx) ? "SPLICED" : "NOT SPLICED")} relay {i + 1}/{m.RelayCount}  {State()}");
                    if (roof)
                    {
                        // off the roof the way it came: walk west off the edge
                        float e = Time.time + 3f; mech.TestRun = true;
                        while (Time.time < e && Pos.y > 5f) { Look(JumpBase + Vector3.up * 2f, 260f, false); Stick(JumpBase - Pos); yield return null; }
                        if (Pos.y > 5f) { nudges++; Log($"BUG? could not walk off the roof at {Fmt(Pos)}: dropped to the jump base"); mech.Warp(JumpBase + Vector3.up * 0.05f, 270f, false); }
                        else Log($"DROPPED off the roof to {Fmt(Pos)}");
                    }
                    if (i == 0) { yield return Vault(); if (finished) yield break; }
                    if (!droidDone) { yield return Droid(); if (finished) yield break; }
                }

                yield return Go(m.TerminalBase, 3f, "the Uplink terminal");
                if (finished) yield break;
                yield return Straight(m.TerminalBase, 2f, 3f, "the terminal's pad");
                {
                    float w = Time.time;
                    while (m.PhaseName != "Ready" && Time.time - w < 5f) yield return null;
                }
                Log($"AT the terminal  {State()}");
                yield return HoldE(() => m.PhaseName == "Charging", 15f, "hack the Uplink terminal");
                if (finished) yield break;
                Log("HACKED: the zone opens, the Juggernaut's marker drops");
                yield return Boss();
                if (finished) yield break;
                yield return Extract();
            }

            // The proven jump (SoRoute.JumpTest): from the jump base facing east, the jump and the jet 0.4 s later, Space held; the stick lets go over the roof.
            IEnumerator RoofJump()
            {
                rec.Every = 1;
                var rb = m.RelayBase(0);
                for (int tries = 0; tries < 2; tries++)
                {
                    var dir = RoofLanding - JumpBase; dir.y = 0f; dir.Normalize();
                    yield return Straight(JumpBase, 0.8f, 4f, "the jump base");
                    mech.TestMove = Vector2.zero; mech.TestRun = false;
                    float e = Time.time + 1.5f;
                    while (Time.time < e && Look(RoofLanding + Vector3.up * 4f, 300f, false) > 2f) yield return null;
                    yield return Wait(0.3f);
                    mech.TestRun = true; Stick(dir); mech.TestJump = true; mech.TestJumpHeld = true; Log("JUMP at the slum roof");
                    float jt = Time.time; bool jet = false;
                    e = Time.time + 3f;
                    while (Time.time < e)
                    {
                        if (!jet && Time.time - jt >= 0.4f) { jet = true; mech.TestJump = true; Log("JET"); }
                        if (Pos.y > rb.y - 1f && Pos.x > RoofLanding.x - 1.5f) mech.TestMove = Vector2.zero;   // over the roof: let go of the stick
                        if (jet && Time.time - jt > 0.6f && mech.Move == SoMove.Ground) break;
                        yield return null;
                    }
                    mech.TestJumpHeld = false; mech.TestMove = Vector2.zero;
                    if (Pos.y > rb.y - 1.5f)
                    {
                        Log($"LANDED on the roof at {Fmt(Pos)}");
                        mech.TestRun = false;
                        float w = Time.time + 5f;
                        while (Time.time < w && Flat(Pos, rb) > 2.5f && Pos.y > rb.y - 1.5f) { Look(rb + Vector3.up * 2f, 200f, false); Stick(rb - Pos, 0.6f); yield return null; }
                        mech.TestMove = Vector2.zero;
                        if (Pos.y > rb.y - 1.5f) yield break;
                        Log($"fell off the roof walking to the relay (at {Fmt(Pos)})");
                    }
                    else Log($"jump {tries + 1} missed the roof (at {Fmt(Pos)})");
                }
            }

            IEnumerator Vault()
            {
                var vt = SoVault.Instance;
                if (!vt || vt.Count == 0) { Log("no vaults in this run"); yield break; }
                int best = 0; float bd = 1e9f;
                for (int i = 0; i < vt.Count; i++) { float d = Flat(vt.Door(i), Pos); if (!vt.IsOpened(i) && d < bd) { bd = d; best = i; } }
                var door = vt.Door(best); var fwd = vt.Forward(best);
                Log($"VAULT detour to vault {best + 1} ({bd:0} m away), door {Fmt(door)}");
                yield return Go(door + fwd * 5f, 2f, $"vault {best + 1}'s door");
                if (finished) yield break;
                { float e = Time.time + 1.2f; while (Time.time < e && Look(door + Vector3.up * 3f, 260f) > 3f) yield return null; }
                yield return HoldE(() => vt.IsOpened(best), 10f, $"crack vault {best + 1}");
                if (finished) yield break;
                Log($"VAULT CRACKED: squad {vt.Squad.Count}, cubes {vt.CubesAlive}  {State()}");
                yield return Wait(1.6f, Pos);
                foreach (var c in vt.CubePositions()) { yield return Straight(c, 1.2f, 3f, "a scrap cube"); if (finished) yield break; }
                Log($"VAULT scrap {vt.Scrap}");
                { float e = Time.time + 4f; while (Time.time < e && !vt.PodLanded() && vt.PodPosition() != null) { CombatFrame(Pos, 0f); yield return null; } }
                var pp = vt.PodPosition();
                if (pp != null) { yield return Straight(pp.Value, 1.5f, 6f, "the vault's pod"); Log($"VAULT pod {(vt.PodsAlive == 0 ? "taken" : "NOT taken")} ({vt.LastPod})  {State()}"); }
                // the squad: stay and fight it for a few seconds if it is up
                { float e = Time.time + 8f; while (Time.time < e && Threat(40f)) { CombatFrame(Pos, 0f); rec.Every = 1; yield return null; } }
                HoldFire();
            }

            IEnumerator Droid()
            {
                SoMaintDroid best = null; float bd = 70f;
                foreach (var d in SoMaintDroid.All) { if (!d || !(d.CanFix || d.CanUse)) continue; float x = Flat(d.Home, Pos); if (x < bd) { bd = x; best = d; } }
                if (!best) yield break;
                droidDone = true;
                Log($"DROID: a {best.Type} droid ({best.Mode}) {bd:0} m away at {Fmt(best.Home)}");
                yield return Go(best.Home, 7f, "the maintenance droid");
                if (finished) yield break;
                { float e = Time.time + 1f; while (Time.time < e && Look(best.Home + Vector3.up * 2f, 260f) > 3f) yield return null; }
                if (best.CanFix) yield return HoldE(() => !best.CanFix, 6f, "fix the droid", true);
                if (finished) yield break;
                { float e = Time.time + 4f; while (Time.time < e && !best.CanUse) yield return null; }
                if (best.CanUse) { SoMaintDroids.TestE = true; yield return null; yield return null; SoMaintDroids.TestE = false; Log($"DROID activated: {best.Mode}"); }
                yield return Wait(4f, Pos);
                Log($"DROID now {best.Mode}  {State()}");
            }

            IEnumerator Boss()
            {
                if (!godOn) God("the Juggernaut is coming");
                float s = Time.time;
                while (!SoJuggernaut.Instance && Time.time - s < 3f) yield return null;
                var j = SoJuggernaut.Instance;
                if (!j) { Log("BUG? no Juggernaut after the hack"); yield break; }
                j.OnBeat += (w, at) => { if (w != "hit mech" && w != "blocked") Log($"BOSS {w}  [hp {j.Hp:0}, move {j.MoveName}]"); };
                Log($"BOSS marker at {Fmt(j.LandAt)}, {Flat(j.LandAt, Pos):0} m from Bell-E");
                rec.Every = 1;
                // watch the marker while it falls, fighting what comes
                while (!j.Landed && Time.time - s < 14f)
                {
                    if (finished) yield break;
                    var t = Threat(30f);
                    if (t && Time.time - s < 5f) { Shoot(t.LockPoint, Look(t.LockPoint, 300f)); }
                    else { HoldFire(); Look(j.LandAt + Vector3.up * 5f, 160f); }
                    mech.TestMove = Vector2.zero;
                    yield return null;
                }
                Log($"BOSS LANDED {Time.time - s:0.0} s after the hack  {State()}");

                float fight0 = Time.time, angle = Mathf.Atan2(Pos.x - j.transform.position.x, Pos.z - j.transform.position.z) * Mathf.Rad2Deg;
                bool breaker = false; float dodgeCd = 0f;
                while (!j.Dead)
                {
                    if (finished) yield break;
                    float t = Time.time - fight0;
                    if (t > 260f) { Log($"BUG? the Juggernaut still lives after {t:0} s of fighting  {State()}"); break; }
                    // F5 to the Breaker once Bell-E has had her turn
                    if (!breaker && (t > 15f || j.Hp < j.MaxHp * 0.45f))
                    {
                        breaker = true; HoldFire();
                        SoFrames.Instance.Cycle(); SoFrames.Instance.Set(SoFrame.Breaker);
                        Log($"F5: the Breaker for the close fight  {State()}");
                    }
                    var bp = j.transform.position;
                    var aim = j.CoreOpen ? j.CorePoint : bp + Vector3.up * j.Height * 0.5f;
                    float want = breaker ? j.Radius + 4.5f : 18f;
                    angle += (j.Blocking ? 55f : 22f) * strafe * Time.deltaTime;
                    if (Time.time > strafeFlip) { strafeFlip = Time.time + UnityEngine.Random.Range(6f, 11f); if (UnityEngine.Random.value < 0.35f) strafe = -strafe; }
                    var spot = bp + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * want;
                    if (!m.Inside(spot, false)) { var c = m.TerminalBase; var d = spot - c; d.y = 0f; spot = c + d.normalized * Mathf.Min(d.magnitude, m.ZoneRadiusNow * 0.8f); }
                    float err = Look(aim, 320f);
                    var go = spot - Pos; go.y = 0f;
                    Stick(go, Mathf.Clamp01(go.magnitude / 4f));
                    mech.TestRun = go.magnitude > 6f;
                    // dodge the charge and the smash with a dash sideways
                    dodgeCd -= Time.deltaTime;
                    if (dodgeCd <= 0f && (j.MoveName == "ChargeTell" || j.MoveName == "SmashTell") && Flat(bp, Pos) < 30f)
                    {
                        dodgeCd = 2.5f; var side = Vector3.Cross(Vector3.up, (Pos - bp).normalized) * strafe;
                        Stick(side); mech.TestDash = true; Log($"DASH away from the {j.MoveName}");
                    }
                    Shoot(aim, err, true);
                    if (breaker)
                    {
                        var k = Brk;
                        if (k && !k.RingActive && k.Atb >= 1f && Flat(bp, Pos) < j.Radius + SoBreakerArms.PileReach - 0.5f && err < 8f)
                        {
                            k.TestReleaseAt = UnityEngine.Random.value < 0.75f ? 1.0f : 0.8f; k.TestPress = true; k.TestHold = true;
                        }
                        if (k && !k.RingActive && k.Atb < 1f) k.TestHold = false;
                    }
                    yield return null;
                }
                HoldFire();
                Log($"BOSS DOWN after {Time.time - fight0:0} s of fighting  {State()}");
            }

            IEnumerator Extract()
            {
                // hold the zone: stay by the terminal and clear what comes until the extract, then the receipt
                float s = Time.time;
                while (m.PhaseName == "Charging" && Time.time - s < 150f)
                {
                    if (finished) yield break;
                    var home = m.TerminalBase + (Pos - m.TerminalBase).normalized * 6f;
                    bool f = CombatFrame(home, 0.7f);
                    rec.Every = f ? 1 : Lapse;
                    if (!f) { Look(m.TerminalBase + Vector3.up * 2f, 120f); mech.TestMove = Vector2.zero; }
                    yield return null;
                }
                Log($"HOLD over after {Time.time - s:0} s  {State()}");
                rec.Every = 1;
                s = Time.time;
                while (m.PhaseName == "Extract" && Time.time - s < m.ExtractSeconds + 10f) { CombatFrame(Pos, 0f); yield return null; }
                HoldFire(); mech.TestMove = Vector2.zero;
                yield return Wait(4f);
                Log($"END phase {m.PhaseName}: \"{m.Summary}\"");
                Finish(m.PhaseName == "Taken", m.PhaseName == "Taken" ? "extracted" : "no extract (phase " + m.PhaseName + ")");
            }
        }
    }
}
