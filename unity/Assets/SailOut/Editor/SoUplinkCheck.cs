// SailOut: the end-to-end check of the Uplink run (plan 2026-12-01 task R-6). Enters Play in SailOutUplink and drives the mission by state
// steps, not by autopilot play: Bell-E is Warp-stepped along A* route legs (SoRoute.Walk) at run speed so the stream and the splice
// responses land as for a moving player; E is held through SoUplinkMission.TestE (the same path as the key); the activation, the zone
// charge and the extract follow. Bell-E takes damage normally on a test-only armour boost; awake drones near her are killed every few
// seconds so they do not pile up. A timeline goes to /tmp/claude-1000/uplink-check.log. Fails on a stuck step, a console error or
// exception, a missing route, or a run that does not finish within 8 minutes of game time.
// Menu: Metr0niks/SailOut/Check Uplink Run. From eval: SailOut.EditorTools.SoUplinkCheck.Start(). Read the result with Status().
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SailOut.EditorTools
{
    [InitializeOnLoad]
    public static class SoUplinkCheck
    {
        public static string LogPath = "/tmp/claude-1000/uplink-check.log";
        // Foundry v2 (SailOutFoundryUplink): no vaults and no roof jump; every relay and the terminal are walked to
        public static bool Foundry;
        public static float TimeScale = 2f;            // game seconds per real second while it runs
        public const float RunLimit = 600f;            // 10 minutes of game time (U-1: the boss fight)
        const string On = "SoUplinkCheck.On";

        static Run run;

        static SoUplinkCheck()
        {
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
        }

        [MenuItem("Metr0niks/SailOut/Check Foundry Uplink Run")]
        public static void StartFoundry()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("Check Uplink Run: the Editor is already in Play."); return; }
            const string scene = "Assets/SailOut/Scenes/SailOutFoundryUplink.unity";
            if (!File.Exists(Path.Combine(Application.dataPath, "..", scene)))
            {   // build it first (SailOut.Foundry is a separate editor assembly that references this one, so by reflection)
                var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("SailOut.Foundry.SoFoundryUplinkScene")).FirstOrDefault(x => x != null);
                var r = t?.GetMethod("Build")?.Invoke(null, null); Debug.Log("Check Foundry Uplink Run: the scene was missing, built it: " + r);
            }
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scene);
            Foundry = true; LogPath = "/tmp/claude-1000/foundry-uplink-check.log";
            Begin();
        }

        [MenuItem("Metr0niks/SailOut/Check Uplink Run")]
        public static void Start()
        {
            Foundry = false; LogPath = "/tmp/claude-1000/uplink-check.log";
            Begin();
        }

        static void Begin()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("Check Uplink Run: the Editor is already in Play."); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            File.WriteAllText(LogPath, $"UPLINK CHECK started {DateTime.Now:HH:mm:ss}\n");
            SessionState.SetBool(On, true);
            SessionState.SetBool(On + ".Foundry", Foundry);
            run = null;
            EditorApplication.EnterPlaymode();
        }

        // Q1 2026-12-07: every renderer's materials are there and compile (a null or error-shader material draws pink); "name (slot)" for each one that is not
        public static List<string> MaterialAudit(IEnumerable<Renderer> renderers)
        {
            var bad = new List<string>();
            foreach (var r in renderers)
            {
                if (!r) continue; var ms = r.sharedMaterials;
                if (ms.Length == 0 && !(r is ParticleSystemRenderer)) continue;
                if (r is ParticleSystemRenderer && ms.Length == 0) { bad.Add(r.name + " (no material)"); continue; }
                for (int i = 0; i < ms.Length; i++)
                    if (!ms[i] || !ms[i].shader || ms[i].shader.name == "Hidden/InternalErrorShader" || !ms[i].shader.isSupported) bad.Add($"{r.name} ({i})");
            }
            return bad;
        }

        public static string Status() => File.Exists(LogPath) ? File.ReadAllText(LogPath) : "no log";

        static void Tick()
        {
            if (!SessionState.GetBool(On, false)) return;
            if (!EditorApplication.isPlaying)
            {
                if (run != null) { run.Abort("play ended before the check finished"); run = null; }
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying) return;
            if (run == null)
            {
                var m = UnityEngine.Object.FindFirstObjectByType<SoUplinkMission>();
                if (!m || !m.Mech) return;
                Foundry = SessionState.GetBool(On + ".Foundry", false);
                if (Foundry) LogPath = "/tmp/claude-1000/foundry-uplink-check.log";
                run = new Run(m);
            }
            if (run.Step()) { run = null; }
        }

        sealed class Run
        {
            readonly SoUplinkMission m;
            readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
            readonly List<string> errors = new List<string>();
            readonly float t0;
            int lastFrame = -1; bool finished;
            string lastPhase = ""; int lastCharge; bool zoneFull, opener;
            float nextKill, nextStatus, hpStart, dmgTaken; int kills;
            readonly Dictionary<SoDrone, bool> seen = new Dictionary<SoDrone, bool>();   // drone -> was asleep
            int noise; string noiseFirst;

            public Run(SoUplinkMission mission)
            {
                m = mission; t0 = Time.time;
                Application.logMessageReceived += OnLog;
                var h = SoHealth.Player;
                if (h) { h.Max = 3000f; h.Hp = 3000f; }   // test-only armour boost (damage still lands)
                hpStart = h ? h.Hp : 0f;
                m.OnSpliced += (n, at) => Log($"SPLICE {n}/{m.RelayCount} done at {Fmt(at)}  [responses {Dr()?.ResponseCount}, guards {Dr()?.GuardCount}]");
                stack.Push(Main());
                Log($"check armed: timeScale {TimeScale}, armour boosted to 3000, {m.RelayCount} relays");
            }

            SoDrones Dr() => SoDrones.Instance;
            static string Fmt(Vector3 v) => $"({v.x:0},{v.y:0.0},{v.z:0})";

            void OnLog(string msg, string stack, LogType type)
            {
                if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
                // known asset noise, reported once and not a failure: the Neon City pack's TDZoneTrigger finds no TdLevelManager in this map and throws when Bell-E enters one
                if (stack != null && stack.Contains("TDZoneTrigger")) { if (noise++ == 0) noiseFirst = msg; return; }
                errors.Add($"{type}: {msg}\n{stack}");
            }

            void Log(string s)
            {
                string line = $"[g {Time.time - t0,6:0.0} run {(m ? m.RunTime : 0f),6:0.0}] {s}";
                try { File.AppendAllText(LogPath, line + "\n"); } catch { }
                Debug.Log("UPLINK CHECK " + line);
            }

            public void Abort(string why) { if (finished) return; Finish(false, why); }

            void Finish(bool ok, string why)
            {
                if (finished) return; finished = true;
                Application.logMessageReceived -= OnLog;
                if (noise > 0) Log($"NOTE: {noise} TDZoneTrigger NullReferenceExceptions (pack script, no TdLevelManager in the map), ignored");
                Log((ok ? "PASS" : "FAIL") + ": " + why);
                try { File.AppendAllText(LogPath, (ok ? "RESULT PASS\n" : "RESULT FAIL: " + why + "\n")); } catch { }
                SessionState.SetBool(On, false);
                Time.timeScale = 1f;   // the run's sound plays (kr0 2026-12-07: just allow music)
                if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            }

            // One editor tick; true when the check is over.
            public bool Step()
            {
                if (finished) return true;
                if (Time.frameCount == lastFrame) return false;
                lastFrame = Time.frameCount;
                if (!m) { Finish(false, "the mission object vanished"); return true; }
                try
                {
                    Observe();
                    if (errors.Count > 0) { Finish(false, "console " + errors[0]); return true; }
                    if (Time.time - t0 > RunLimit + 20f) { Finish(false, $"the run did not finish within {RunLimit:0} s of game time (phase {m.PhaseName})"); return true; }
                    while (stack.Count > 0)
                    {
                        var top = stack.Peek();
                        if (!top.MoveNext()) { stack.Pop(); continue; }
                        if (top.Current is IEnumerator sub) { stack.Push(sub); continue; }
                        break;
                    }
                    if (stack.Count == 0 && !finished) Finish(false, "script ended without a verdict");
                }
                catch (Exception e) { Finish(false, "check exception " + e); }
                return finished;
            }

            // ------------------------------------------------------------ the timeline

            void Observe()
            {
                var dr = Dr(); var hp = SoHealth.Player;
                if (hp) dmgTaken = Mathf.Max(dmgTaken, hpStart - hp.Hp);
                string ph = m.PhaseName;
                if (ph != lastPhase)
                {
                    Log($"PHASE {lastPhase} -> {ph}   {Status()}");
                    lastPhase = ph;
                }
                if (dr)
                {
                    int ns = 0, nr = 0, ng = 0;
                    foreach (var d in SoDrone.All)
                    {
                        if (!d) continue;
                        if (!seen.TryGetValue(d, out bool wasAsleep))
                        {
                            seen[d] = d.Asleep;
                            if (d.Guard) ng++; else if (d.Response) nr++; else ns++;
                        }
                        else if (wasAsleep && !d.Asleep) { seen[d] = false; Log($"GUARD WOKEN at {Fmt(d.transform.position)}  [{Status()}]"); }
                    }
                    if (ns > 0) { Log($"STREAM {(opener ? "group" : "OPENER")} x{ns}   {Status()}"); opener = true; }
                    if (nr > 0) Log($"RESPONSE units x{nr}   {Status()}");
                    if (ng > 0) Log($"GUARDS present x{ng}");
                    if (Time.time >= nextKill)
                    {
                        nextKill = Time.time + 4f;
                        foreach (var d in SoDrone.All.ToArray())
                            if (d && !d.Asleep && !d.Dead && Flat(d.transform.position, m.Mech.transform.position) < 50f) { d.Die(); kills++; }
                    }
                }
                if (m.PhaseName == "Charging" && !zoneFull && m.ZoneRadiusNow >= m.ZoneMax - 0.05f) { zoneFull = true; Log("ZONE FULL " + Status()); }
                int c = Mathf.FloorToInt(m.Charge * 4f) * 25;
                if (m.PhaseName == "Charging" || m.PhaseName == "Extract") { if (c > lastCharge && c <= 100) { lastCharge = c; Log($"CHARGE {c}%   {Status()}"); } }
                if (Time.time >= nextStatus) { nextStatus = Time.time + 10f; Log("status " + Status()); }
            }

            static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

            string Status()
            {
                var dr = Dr(); var hp = SoHealth.Player;
                return $"[phase {m.PhaseName}, alive stream {SoDrones.StreamAlive}/{(dr ? dr.Cap : 0)} total {SoDrones.Alive}, credits {(dr ? dr.Credits : 0):0.0}, next try {(dr ? dr.NextTry : 0):0.0}, hp {(hp ? hp.Hp : 0):0}/{(hp ? hp.Max : 0):0}, charge {m.Charge * 100f:0}%, pos {Fmt(m.Mech.transform.position)}]";
            }

            // ------------------------------------------------------------ the script

            IEnumerator Until(Func<bool> cond, float limit, string what)
            {
                float s = Time.time;
                while (!cond())
                {
                    if (Time.time - s > limit) { Finish(false, $"STUCK: {what} not reached within {limit:0} s of game time  {Status()}"); yield break; }
                    yield return null;
                    if (finished) yield break;
                }
            }

            IEnumerator Main()
            {
                yield return Until(() => m.RunId > 0 && m.Running, 30f, "the run to start (drop)");
                if (finished) yield break;
                var mech = m.Mech;
                Log($"DROP at {Fmt(mech.transform.position)}  {Status()}");
                if (Foundry) { yield return HazardTour(); if (finished) yield break; }
                // plan the legs while the clock is frozen (the walks are synchronous): relays west to east as the rebuild places them, then the terminal.
                // The slum roof is the one jump: the proven route (SoRoute.JumpTest, M-2) walks to the jump base, jumps with the jet at 0.4 s and
                // lands on the roof 5.5 m from the beacon; here that jump is a state step (a Warp to the landing) and the way back is a drop to the base.
                var legs = new List<Leg>();
                var from = mech.transform.position;
                var start = from;
                Physics.IgnoreLayerCollision(0, SoDrone.Layer, true);
                mech.Warp(new Vector3(0f, 3000f, 0f), 0f, true);   // out of the walker's way
                Physics.SyncTransforms();
                for (int i = 0; i < m.RelayCount; i++)
                {
                    bool roof = !Foundry && m.RelayBase(i).y > 5f && i == 0;
                    var to = roof ? JumpBase : m.RelayBase(i);
                    var p = SoRoute.Walk(from, to, roof ? 1.5f : 3f, 200000, out int ex);
                    // a deck high above wide ground (the Foundry's 16 m conveyor bridge): A* uphill floods the ground under it; the same way searched downhill is cheap
                    if (p.Count == 0 && Foundry) { p = SoRoute.Walk(to + Vector3.up * 0.3f, from, 3f, 200000, out int ex2); p.Reverse(); ex += ex2; }
                    if (p.Count == 0) { Physics.IgnoreLayerCollision(0, SoDrone.Layer, false); Finish(false, $"NO ROUTE to relay {i + 1} {(roof ? "jump base " : "")}{Fmt(to)} from {Fmt(from)} ({ex} expansions)"); yield break; }
                    legs.Add(new Leg { Name = "relay " + (i + 1), Relay = i, Path = p, Jump = roof });
                    from = p[p.Count - 1];
                    Log($"leg planned to relay {i + 1}{(roof ? " (jump base, then the jump)" : "")}: {p.Count} nodes, {PathLen(p):0} m ({ex} expansions)");
                }
                {
                    var p = SoRoute.Walk(from, m.TerminalBase, 3f, 200000, out int ex);
                    if (p.Count == 0 && Foundry) { p = SoRoute.Walk(m.TerminalBase + Vector3.up * 0.3f, from, 3f, 200000, out int ex2); p.Reverse(); ex += ex2; }
                    if (p.Count == 0) { Physics.IgnoreLayerCollision(0, SoDrone.Layer, false); Finish(false, $"NO ROUTE to the terminal from {Fmt(from)} ({ex} expansions)"); yield break; }
                    legs.Add(new Leg { Name = "terminal", Relay = -1, Path = p });
                    Log($"leg planned to the terminal: {p.Count} nodes, {PathLen(p):0} m ({ex} expansions)");
                }
                Physics.IgnoreLayerCollision(0, SoDrone.Layer, false);
                mech.Warp(start, mech.transform.eulerAngles.y, false);
                Time.timeScale = TimeScale;
                Log($"route planned, {legs.Count} legs, clock running x{TimeScale}");

                foreach (var leg in legs)
                {
                    yield return WalkPath(leg.Path, leg.Name);
                    if (finished) yield break;
                    if (leg.Relay >= 0)
                    {
                        Log($"ARRIVED at {leg.Name}, holding E   {Status()}");
                        int idx = leg.Relay;
                        if (leg.Jump) { mech.Warp(RoofLanding, 270f, false); Log($"JUMP (state step) to the roof at {Fmt(RoofLanding)}  [{Fmt(mech.transform.position)}]"); yield return null; }
                        m.TestE = true;
                        yield return Until(() => m.RelayDone(idx), 20f, $"{leg.Name} splice");
                        m.TestE = false;
                        if (finished) yield break;
                        if (leg.Jump) { mech.Warp(JumpBase + Vector3.up * 0.05f, 90f, false); Log("DROP from the roof to the jump base"); yield return null; }
                        // V-2: on the way, breach the slum vault (one camera shot out, the squad, the spray, a repair pod), then the avenue's by the console (an Overclock pod)
                        if (leg.Relay == 0 && !Foundry) { yield return VaultDetour(); if (finished) yield break; }
                        // keep walking regardless of the response, as a player would
                    }
                    else
                    {
                        Log($"ARRIVED at the terminal   {Status()}");
                        yield return Until(() => m.PhaseName == "Ready", 5f, "terminal ready after the last splice");
                        if (finished) yield break;
                        m.TestE = true;
                        yield return Until(() => m.PhaseName == "Charging", 15f, "activation (hold E 2 s at the terminal)");
                        m.TestE = false;
                        if (finished) yield break;
                    }
                }
                Log("ACTIVATED, standing in the zone");
                {
                    var vt = SoVault.Instance;
                    if (!Foundry && vt && !vt.Sealed) { Finish(false, "the vault doors did not seal at the activation"); yield break; }
                    Log($"VAULT doors sealed at the activation: {(vt ? vt.DevBreach(3, null) : "no vaults")}");
                }
                yield return Boss();
                if (finished) yield break;
                Log("EXTRACT prompt up, waiting out the timer");
                yield return Until(() => m.PhaseName == "Taken", m.ExtractSeconds + 10f, "the extract to finish");
                if (finished) yield break;
                var dr = Dr(); var hp = SoHealth.Player;
                Log($"SUMMARY \"{m.Summary}\"  our kills {kills}, drones downed {(dr ? dr.Kills : 0)}, damage taken {dmgTaken:0}, run time {m.RunTime:0.0} s");
                if (m.Spliced != m.RelayCount) { Finish(false, $"only {m.Spliced} of {m.RelayCount} spliced at the end"); yield break; }
                Finish(true, $"run complete in {m.RunTime:0.0} s of game time, {m.Spliced} splices, armour {hp.Hp:0}/{hp.Max:0}");
            }

            // U-1 -------------------------------------------------------------------------------------------------------
            // The Juggernaut: its marker (18 m from the terminal, away from the pilot, 12 m clear of the mech), the 8 s landing, a tour of
            // distances so its kit fires (smash and charge range, hurl range, hugging it for the bash), the armour rules through the same
            // SoTarget.Hit the weapons call, the hold at 100% while it lives, the phases, then a scripted kill: its drones die with it and
            // the extract opens. Bell-E stays inside the zone between the tour's stops.
            IEnumerator Boss()
            {
                var mech = m.Mech; float t0a = Time.time;
                yield return Until(() => SoJuggernaut.Instance, 2f, "the Juggernaut's marker at the activation");
                if (finished) yield break;
                var j = SoJuggernaut.Instance;
                j.OnBeat += (w, at) => { if (w != "hit mech" && w != "blocked") Log($"BOSS {w} at {Fmt(at)}  [hp {j.Hp:0}, phase {j.Phase}, move {j.MoveName}]"); };
                float fromT = Flat(j.LandAt, m.TerminalBase), fromM = Flat(j.LandAt, mech.transform.position);
                Log($"BOSS marker at {Fmt(j.LandAt)}: {fromT:0.0} m from the terminal, {fromM:0.0} m from Bell-E, prefab {(m.JuggernautPrefab ? m.JuggernautPrefab.name : "none (stand-in)")}, height {j.Height:0.0} m");
                if (fromM < 11.9f) { Finish(false, $"the boss marker is {fromM:0.0} m from Bell-E (want 12 or more)"); yield break; }
                yield return Until(() => j.Landed, 10f, "the Juggernaut to land");
                if (finished) yield break;
                float landAfter = Time.time - t0a;
                Log($"BOSS LANDED {landAfter:0.0} s after the activation  {Status()}");
                if (landAfter < 7.5f || landAfter > 8.6f) { Finish(false, $"the boss landed {landAfter:0.0} s after the activation (want 8)"); yield break; }
                if (m.Charge > 0.001f) { Finish(false, "the charge started before the boss landed"); yield break; }

                // the armour, through the weapons' own path: a heavy hit on its back 60%, a light one 30%
                var tg = j.Target; var back = j.transform.position + Vector3.up * j.Height * 0.45f - j.transform.forward * j.Radius;
                float h0 = j.Hp; tg.Hit(100f, back, Vector3.zero); float heavy = h0 - j.Hp;
                h0 = j.Hp; tg.Hit(100f, back, Vector3.zero, true); float light = h0 - j.Hp;
                Log($"BOSS armour: heavy 100 -> {heavy:0.0}, light 100 -> {light:0.0}");
                if (Mathf.Abs(heavy - 60f) > 0.01f || Mathf.Abs(light - 30f) > 0.01f) { Finish(false, $"armour wrong: heavy {heavy}, light {light} (want 60, 30)"); yield break; }

                // the tour: stops at 15 m, 40 m and hugging it, each on the terminal's side so Bell-E stays in the zone
                foreach (var (dist, secs, what) in new[] { (15f, 9f, "15 m (smash, charge)"), (40f, 9f, "40 m (hurl, throw)"), (j.Radius + 3f, 7f, "hugging it (bash)"), (15f, 8f, "15 m again") })
                {
                    var bp = j.transform.position; var dir = m.TerminalBase - bp; dir.y = 0f; dir = dir.sqrMagnitude > 0.1f ? dir.normalized : Vector3.forward;
                    var spot = Ground(bp + dir * dist);
                    mech.Warp(spot + Vector3.up * 0.05f, Quaternion.LookRotation(-dir).eulerAngles.y, false);
                    Log($"BOSS tour: Bell-E {what} at {Fmt(spot)}");
                    yield return Wait(secs);
                    if (finished) yield break;
                }
                // a hit into the front while it blocks does nothing; into the open core, double with armour ignored
                yield return Until(() => j.Blocking, 20f, "a shield block");
                if (finished) yield break;
                var front = j.transform.position + Vector3.up * j.Height * 0.45f + j.transform.forward * j.Radius;
                h0 = j.Hp; tg.Hit(100f, front, Vector3.zero); float blocked = h0 - j.Hp;
                yield return Until(() => j.CoreOpen && !j.Blocking, 20f, "the chest core to open");
                if (finished) yield break;
                h0 = j.Hp; tg.Hit(50f, j.CorePoint, Vector3.zero); float core = h0 - j.Hp;
                Log($"BOSS shield front 100 -> {blocked:0.0}; open core 50 -> {core:0.0}; hp {j.Hp:0}, phase {j.Phase}");
                if (blocked > 0.001f || Mathf.Abs(core - 100f) > 0.01f) { Finish(false, $"shield {blocked} (want 0) or core {core} (want 100) wrong"); yield break; }
                if (j.Phase != 1) { Finish(false, $"at {j.Hp:0} of {j.MaxHp:0} the phase is {j.Phase}, want 1"); yield break; }

                var moves = new[] { "block", "block ricochet", "smash", "charge", "hurl", "throw", "call", "bash", "grab" };
                var seen = new List<string>(); foreach (var mv in moves) if (j.Counts.ContainsKey(mv)) seen.Add(mv + " x" + j.Counts[mv]);
                Log("BOSS moves seen: " + string.Join(", ", seen));
                if (seen.Count < 4) { Finish(false, $"only {seen.Count} of the boss's moves fired in the tour: {string.Join(", ", seen)}"); yield break; }

                // back to the terminal; the charge runs to 100% and holds while the boss lives
                yield return Until(() => m.ZoneRadiusNow >= m.ZoneMax - 0.05f, 15f, "the zone to grow");
                if (finished) yield break;
                float tc = Time.time;
                while (m.Charge < 1f)
                {
                    if (!m.Inside(mech.transform.position, false)) mech.Warp(m.TerminalBase + Vector3.up * 0.05f, mech.transform.eulerAngles.y, false);
                    yield return Wait(2f);
                    if (finished) yield break;
                    if (Time.time - tc > m.ChargeSeconds + 40f) { Finish(false, "STUCK: the charge did not reach 100% " + Status()); yield break; }
                }
                yield return Wait(2f);
                if (finished) yield break;
                if (m.PhaseName != "Charging" || !m.BossAlive) { Finish(false, $"at 100% with the boss alive the run should hold (phase {m.PhaseName}, boss alive {m.BossAlive})"); yield break; }
                Log("CHARGED, KILL THE BOSS: the run holds at 100% while the boss lives");
                for (int i = 0; i < 12 && j.Hp > j.MaxHp / 3f; i++)   // heavy hits on its back (fresh each time: it turns) into its last third
                {
                    var bk = j.transform.position + Vector3.up * j.Height * 0.45f - j.transform.forward * j.Radius;
                    tg.Hit(60f, bk, Vector3.zero);
                }
                Log($"BOSS hp {j.Hp:0}, phase {j.Phase}, enraged {j.Enraged}");
                if (!j.Enraged) { Finish(false, "the boss did not enrage in its last third"); yield break; }
                int called = j.CalledAlive;
                Log($"BOSS scripted kill: {j.DevKill()} ({called} called drones alive)");
                yield return Wait(1f);
                if (finished) yield break;
                int left = 0; foreach (var d in SoDrone.All) if (d && !d.Dead && d.name.Contains("Juggernaut")) left++;
                if (left > 0) { Finish(false, $"{left} of the boss's drones outlived it"); yield break; }
                yield return Until(() => m.PhaseName == "Extract", 5f, "the extract once the boss is dead at 100%");
                if (finished) yield break;
            }

            // Round 3: each hazard kind fires and hurts what it should: a Burst and a Drop (tripped as four hits would) each kill a drone put next to them,
            // a Slag pool and the Pour burn the pilot standing in them. Then every hazard is armed again and Bell-E goes back to the drop for the run.
            IEnumerator HazardTour()
            {
                var mech = m.Mech; var home = mech.transform.position; float yaw0 = mech.transform.eulerAngles.y; var hp = SoHealth.Player;
                var byKind = new Dictionary<SoHazard.Kind, SoHazard>();
                foreach (var hz in SoHazard.All) if (hz && !byKind.ContainsKey(hz.Type)) byKind[hz.Type] = hz;
                Log($"HAZARDS: {SoHazard.All.Count} in the map ({string.Join(", ", byKind.Keys)})");
                var badMats = MaterialAudit(UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None));   // Q1: pink sparks
                Log(badMats.Count == 0 ? "MATERIALS ok: no renderer with a null or broken material" : $"MATERIALS: {badMats.Count} broken: {string.Join(", ", badMats.Take(10))}");
                if (badMats.Count > 0) { Finish(false, badMats.Count + " renderers with a null or broken material, first " + badMats[0]); yield break; }
                foreach (var k in new[] { SoHazard.Kind.Slag, SoHazard.Kind.Burst, SoHazard.Kind.Drop, SoHazard.Kind.Pour })
                    if (!byKind.ContainsKey(k)) { Finish(false, "no " + k + " hazard in the map"); yield break; }
                foreach (var k in new[] { SoHazard.Kind.Burst, SoHazard.Kind.Drop })
                {
                    var hz = byKind[k]; var dr = Dr(); if (!dr) { Finish(false, "no SoDrones to test the hazards with"); yield break; }
                    var d = dr.SpawnAt(hz.transform.position + new Vector3(2f, 3f, 1f), true); if (!d) { Finish(false, "could not spawn a drone at " + k); yield break; }
                    d.HoldFire = 999f; d.Speed = 0f; d.Hover = 3f; yield return null;   // it holds still, 3 m up, under the hazard (disabled it would leave SoDrone.All)
                    mech.Warp(hz.transform.position + Vector3.forward * 70f + Vector3.up * 0.05f, 180f, false);   // past the check's 50 m clean-up of awake drones
                    hz.Trip(); float t0h = Time.time;
                    var spot = hz.transform.position + new Vector3(2f, 3f, 1f);   // pinned there every frame (the drone's AI would climb out of the blast)
                    yield return Until(() => { if (d && !d.Dead) d.transform.position = spot; return hz.Spent && (k != SoHazard.Kind.Drop || hz.Landed); }, 4f, k + " hazard to fire after its tell" + (k == SoHazard.Kind.Drop ? " and its load to land" : ""));
                    if (finished) yield break;
                    yield return Wait(0.3f); if (finished) yield break;
                    Log($"HAZARD {k} {hz.name} fired {Time.time - t0h:0.00} s after the trip, drone {(d && !d.Dead ? "alive " + d.Health.ToString("0") + " at " + Fmt(d.transform.position) : "dead")} (hazard at {Fmt(hz.transform.position)}), dealt {hz.DamageDealt:0}");
                    if (d && !d.Dead) { Finish(false, $"the {k} hazard did not kill the drone beside it (health {d.Health:0})"); yield break; }
                }
                foreach (var k in new[] { SoHazard.Kind.Slag, SoHazard.Kind.Pour })
                {
                    var hz = byKind[k]; float h0 = hp.Hp;
                    if (k == SoHazard.Kind.Pour) hz.PourNow();
                    mech.Warp(hz.transform.position + Vector3.up * 0.3f, 0f, false);
                    yield return Wait(k == SoHazard.Kind.Pour ? 4.2f : 1.5f); if (finished) yield break;
                    float lost = h0 - hp.Hp;
                    Log($"HAZARD {k} {hz.name}: the pilot standing in it lost {lost:0.0} armour");
                    if (lost < 5f) { Finish(false, $"the {k} hazard did not burn the pilot standing in it ({lost:0.0})"); yield break; }
                    hp.Hp = hp.Max;
                }
                foreach (var hz in SoHazard.All) if (hz) hz.Arm();
                yield return null;
                foreach (var hz in SoHazard.All) if (hz && !hz.LookRestored) { Finish(false, $"{hz.name} is armed again but some of its renderers stay off"); yield break; }
                mech.Warp(home, yaw0, false); yield return null;
                Log("HAZARDS ok: burst and drop killed their drones, slag and pour burned the pilot; all armed again");
            }

            static Vector3 Ground(Vector3 p) => Physics.Raycast(p + Vector3.up * 15f, Vector3.down, out var h, 40f, SoDrones.LevelMask, QueryTriggerInteraction.Ignore) ? h.point : p;

            IEnumerator Wait(float secs) { float e = Time.time + secs; while (Time.time < e) { yield return null; if (finished) yield break; } }

            // V-2 -------------------------------------------------------------------------------------------------------
            IEnumerator VaultDetour()
            {
                var vt = SoVault.Instance; var mech = m.Mech; var hp = SoHealth.Player;
                if (!vt) { Finish(false, "no SoVault in the run (wire it in Build Uplink Scene)"); yield break; }
                yield return Until(() => vt.Count == 4, 5f, "four vaults bound");
                if (finished) yield break;
                var back = mech.transform.position; float backYaw = mech.transform.eulerAngles.y;
                var door = vt.Door(0); var fwd = vt.Forward(0);
                Log($"VAULT detour: {vt.Count} vaults, slum door {Fmt(door)}, cameras {vt.CamsStanding(0)}/2");
                hp.Hp = hp.Max - 1500f; float hp0 = hp.Hp;
                vt.DevPodKind = "repair";
                mech.Warp(door + fwd * 5f + Vector3.up * 0.05f, Quaternion.LookRotation(-fwd).eulerAngles.y, false);
                yield return null; yield return null;
                // a camera first: one hit, one down
                vt.DevHitCamera(0, 0); yield return null; yield return null;
                if (vt.CamsStanding(0) != 1) { Finish(false, $"one hit did not break one camera (standing {vt.CamsStanding(0)})"); yield break; }
                Log("VAULT camera 1 broken by one hit, 1 standing");
                float t0b = Time.time;
                m.TestE = true;
                yield return Until(() => vt.IsOpened(0), 8f, "vault breach (hold E 2.5 s)");
                m.TestE = false;
                if (finished) yield break;
                Log($"VAULT breached in {Time.time - t0b:0.0} s of game time (hold {SoVault.HoldSeconds} s)");
                if (Time.time - t0b < SoVault.HoldSeconds - 0.2f) { Finish(false, "the breach finished faster than the 2.5 s hold"); yield break; }
                if (vt.Squad.Count != 2) { Finish(false, $"the squad has {vt.Squad.Count} drones, not 2"); yield break; }
                if (vt.LastSquadMin < 34.9f || vt.LastSquadMax > 55.1f) { Finish(false, $"the squad landed {vt.LastSquadMin:0.0} to {vt.LastSquadMax:0.0} m from the breacher (want 35 to 55)"); yield break; }
                foreach (var d in vt.Squad) if (!d || d.Lifting || !d.Response) { Finish(false, "a squad drone is missing, lifting or not a response unit"); yield break; }
                Log($"VAULT squad 2 drones {vt.LastSquadMin:0} to {vt.LastSquadMax:0} m from the breacher, seen at landing: {vt.LastSquadSeen}");
                if (vt.CubesAlive + vt.Scrap != SoVault.CubeCount) { Finish(false, $"the spray is {vt.CubesAlive} cubes + {vt.Scrap} taken, not {SoVault.CubeCount}"); yield break; }
                yield return Until(() => vt.PodLanded(), 4f, "the pod to land");
                if (finished) yield break;
                if (vt.LastPod != "repair" || vt.LastPodDist < 5.95f || vt.LastPodDist > 8.05f) { Finish(false, $"pod {vt.LastPod} {vt.LastPodDist:0.0} m from the door (want repair, 6 to 8 m)"); yield break; }
                Log($"VAULT pod {vt.LastPod} landed {vt.LastPodDist:0.0} m from the door at {Fmt(vt.LastPodAt)}");
                yield return Wait(1.5f);
                foreach (var p in vt.CubePositions()) { mech.Warp(p + Vector3.up * 0.05f, 0f, false); yield return null; }
                yield return null;
                if (vt.Scrap != SoVault.CubeCount) { Finish(false, $"walking through the cubes counted {vt.Scrap} scrap, not {SoVault.CubeCount}"); yield break; }
                Log($"VAULT scrap {vt.Scrap} picked up by walking through");
                var pp = vt.PodPosition();
                // the pod lands 6 to 8 m out at a random spot; the cube walk can pass within its 3.2 m pickup radius and take it first (then armour is already up)
                if (pp == null && vt.PodsAlive == 0 && hp.Hp >= hp0 + 1000f) Log("VAULT repair pod taken on the cube walk");
                else
                {
                    if (pp == null) { Finish(false, "the pod is gone before it was touched"); yield break; }
                    for (int tries = 0; tries < 6 && vt.PodsAlive != 0; tries++) { mech.Warp(pp.Value + Vector3.up * 0.05f, 0f, false); yield return null; yield return null; }
                }
                if (vt.PodsAlive != 0 || hp.Hp < hp0 + 1000f) { Finish(false, $"the repair pod did not heal (hp {hp0:0} -> {hp.Hp:0}, pods left {vt.PodsAlive})"); yield break; }
                Log($"VAULT repair pod taken: armour {hp0:0} -> {hp.Hp:0}");
                // the avenue's vault by the console: an Overclock pod
                var d2 = vt.Door(1); var f2 = vt.Forward(1);
                mech.Warp(d2 + f2 * 5f + Vector3.up * 0.05f, Quaternion.LookRotation(-f2).eulerAngles.y, false); yield return null;
                Log("VAULT console: " + vt.DevBreach(2, "overclock"));
                yield return Until(() => vt.PodLanded(), 4f, "the second pod to land");
                if (finished) yield break;
                yield return Wait(0.5f);
                pp = vt.PodPosition();
                if (pp == null) { Finish(false, "no second pod"); yield break; }
                mech.Warp(pp.Value + Vector3.up * 0.05f, 0f, false); yield return null; yield return null;
                if (!SoOverdrive.On) { Finish(false, "the Overclock pod did not start the overdrive"); yield break; }
                Log($"VAULT overclock pod taken: overdrive {SoOverdrive.Left:0.0} s left; vaults opened {vt.Opened}");
                mech.Warp(back, backYaw, false); yield return null;
            }

            static readonly Vector3 JumpBase = new Vector3(-37f, -0.5f, -6f), RoofLanding = new Vector3(-33.3f, 7.9f, -6f);
            sealed class Leg { public string Name; public int Relay; public List<Vector3> Path; public bool Jump; }

            static float PathLen(List<Vector3> p) { float l = 0; for (int i = 1; i < p.Count; i++) l += Vector3.Distance(p[i - 1], p[i]); return l; }

            // Short Warp steps at run speed (8 m/s of game time), one per frame.
            IEnumerator WalkPath(List<Vector3> path, string name)
            {
                var mech = m.Mech; float total = PathLen(path), d = 0f, limit = total / 8f * 1.5f + 30f, s = Time.time;
                Log($"WALK to {name}: {total:0} m");
                int seg = 1; float segStart = 0f;
                while (d < total)
                {
                    if (Time.time - s > limit) { Finish(false, $"STUCK: walk to {name} took over {limit:0} s  {Status()}"); yield break; }
                    d += 8f * Time.deltaTime;
                    while (seg < path.Count - 1 && d > segStart + Vector3.Distance(path[seg - 1], path[seg])) { segStart += Vector3.Distance(path[seg - 1], path[seg]); seg++; }
                    float L = Vector3.Distance(path[seg - 1], path[seg]);
                    var pos = Vector3.Lerp(path[seg - 1], path[seg], L > 0.001f ? Mathf.Clamp01((d - segStart) / L) : 1f);
                    var dir = path[seg] - path[seg - 1]; dir.y = 0f;
                    float yaw = dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir).eulerAngles.y : mech.transform.eulerAngles.y;
                    mech.Warp(pos + Vector3.up * 0.05f, yaw, false);
                    yield return null;
                    if (finished) yield break;
                }
                var end = path[path.Count - 1];
                mech.Warp(end + Vector3.up * 0.05f, mech.transform.eulerAngles.y, false);
            }
        }
    }
}
