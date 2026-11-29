using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests.QA
{
    // Verifier measurement (2026-11-23): Convoy round 2 sweep on the Foundry map (design/plans/2026-11-23-convoy-fun-rounds.md, "Fun criteria", round 2).
    // Seeds 4 to 13 at alert 2: a solo ace with hazard hands, a solo ace without, the scripted pair (ConvoyBot). Asserts nothing about balance.
    // Hazard hands: the ace trips (DevTripHazard) an armed hazard when 3 or more State enemies stand in its area or arm band, the pilot is within HandsRange of the trigger
    // (it must see it to shoot it) and is not itself inside the area. Attribution comes from the event order inside a tick (see Acc): a drop's or sweep's EnemyHit by the
    // hazard's By inside its area, a slag pulse (B -2) inside a live pour's rects; a kill is credited when its EnemyKilled follows that hit.
    // Output: one JSON line per run to TestContext.Out and to tuning-runs/2026-11-23-convoy-r2-sweep.jsonl (repo root, rewritten each run).
    public class QaConvoyRound2Sweep
    {
        const float HandsRange = 70f;

        [Test, Explicit, Timeout(7200000)]   // Explicit: utest leaves it out of --final and --changed; run it by --class. The run takes about 18 min (the default 180 s timeout fails the test after it has written its lines)
        public void Sweep()
        {
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            var outp = Path.Combine(root, "tuning-runs", "2026-11-23-convoy-r2-sweep.jsonl");
            File.WriteAllText(outp, "");
            for (int seed = 4; seed <= 13; seed++)
                foreach (var who in new[] { "solo-base", "solo-st30", "solo-p2", "solo-st30-p2" })
                {
                    var o = who == "uplink-op1" ? Opening(seed) : Run(who, seed, 2);
                    var line = QaJson.Write(o).Replace("\n", " ").Replace("  ", "").Trim();
                    File.AppendAllText(outp, line + "\n");
                    TestContext.Out.WriteLine(line); UnityEngine.Debug.Log("[r2sweep] " + line);   // keeps the Editor log moving (the sentinel closed a quiet 21 min run as hung)
                }
        }

        static float D(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
        static int Q(float v) => (int)Math.Round(v * 16f);
        static float R1(float v) => (float)Math.Round(v, 1);
        static float R3(float v) => (float)Math.Round(v, 3);

        static PilotInput ClampHands(Raid r, PilotInput inp)
        {
            var m = r.Mechs[0]; if (m.Dead) return inp;
            Enemy c = null;
            if (r.ClamperId != 0) foreach (var e in r.Enemies) if (e.Id == r.ClamperId && e.Alive && !e.Dropping) c = e;
            if (c != null && D(m.X, m.Z, c.X, c.Z) < 70f) { inp.AimX = Q(c.X); inp.AimY = Q(c.CentreY); inp.AimZ = Q(c.Z); inp.Buttons |= PilotInput.Fire; }
            else if (r.ClampOn && D(m.X, m.Z, r.Truck.X, r.Truck.Z) < 40f) { inp.AimX = Q(r.Truck.X); inp.AimY = Q(r.Truck.Y + 2f); inp.AimZ = Q(r.Truck.Z); inp.Buttons |= PilotInput.Fire; }
            return inp;
        }

        sealed class Acc
        {
            public bool Fired; public int Tripper = -1;
            public int KillWalker, KillDrone, KillOther, Hurt, MechHits, PilotDeaths; public float Dmg, MechDmg;
            public int RunnerKills;
            public readonly HashSet<int> HurtIds = new HashSet<int>(), RunArmed = new HashSet<int>(), RunLive = new HashSet<int>();
            public bool HandsTripped; public int HandsSkippedInside;
        }

        // The enemy is inside the hazard's area: a drop or pour's rects (on its floors), or a sweep's arm band (the swept sector).
        static bool In(Raid r, ConvoyHazardRec h, float x, float y, float z, float pad)
        {
            if (h.Kind == HazardKind.Sweep)
            {
                float wx = x - h.PX, wz = z - h.PZ;
                if (D(x, z, h.PX, h.PZ) > h.Arm + pad || y - h.PY > r.Tune.HazDropReachY || y < h.PY - 1f) return false;
                double a = Math.Atan2(wz, wx) * 180.0 / Math.PI; if (a < 0) a += 360.0;
                double lo = Math.Min(h.From, h.To), hi = Math.Max(h.From, h.To);
                if (a >= lo - 8 && a <= hi + 8) return true;
                return D(x, z, h.PX, h.PZ) < 2f;
            }
            foreach (var a in h.Rects)
            {
                if (x < a.X0 - pad || x >= a.X1 + pad || z < a.Z0 - pad || z >= a.Z1 + pad) continue;
                if (y < a.Y - 1f || y - a.Y > r.Tune.HazDropReachY) continue;
                return true;
            }
            return false;
        }

        // Undercity op 1 (the Uplink, level 1) solo opening for comparison: the ace's first 3 minutes, walkers spawned, rams and shots landed per minute.
        static JObj Opening(int seed)
        {
            var r = new Raid(seed, 1, true, seed, null, new[] { QaOpRun.LoadoutFor(QaStyle.Ace, seed, 1) });
            var pilot = new QaOpPilot(0, seed, QaStyle.Ace);
            var wsp = new int[3]; var rams = new int[3]; var shots = new int[3]; float deathT = -1f;
            while (r.State == RaidState.Playing && r.Tick < 180 * 60)
            {
                r.Step(new[] { pilot.Next(r) }); float t = r.Tick * FixedClock.Dt;
                foreach (var ev in r.Events)
                {
                    if (t >= 180f) break;
                    if (ev.Type == HlEv.EnemySpawn && ev.B == (int)EnemyKind.Walker) wsp[(int)(t / 60f)]++;
                    if (ev.Type == HlEv.MechHit && ev.A == 0) { if (ev.B == 1) rams[(int)(t / 60f)]++; else if (ev.B == 0) shots[(int)(t / 60f)]++; }
                    if (ev.Type == HlEv.MechDead && deathT < 0f) deathT = t;
                }
                r.Events.Clear();
            }
            return new JObj().Put("who", "uplink-op1").Put("seed", seed).Put("kind", r.Spec.Kind.ToString()).Put("deathT", R1(deathT)).Put("walkersPerMin", string.Join(",", wsp)).Put("ramsPerMin", string.Join(",", rams)).Put("shotsPerMin", string.Join(",", shots)).Put("armourEnd", R1(r.Mechs[0].Armor));
        }

        static JObj Run(string who, int seed, int alert)
        {
            var sw = Stopwatch.StartNew();
            Raid r; QaOpPilot pilot = null; ConvoyBot bot = null;
            bool hands = who.StartsWith("ace-hands") || who.StartsWith("solo");
            if (who.StartsWith("pair")) { var pt = MissionTune.Default.With(t => { if (who.Contains("-a1")) t.SoloAct3Drops = 0.75f; if (who.EndsWith("-b")) t.SoloRamTell = 1.5f; }); r = new Raid(RaidSpec.Convoy(alert).With(s => s.Tune = pt), seed, 2, true, seed); bot = new ConvoyBot(r); }
            else
            {
                // each run builds its own tune (a switch set on the shared MissionTune.Default leaked into every later run, 2026-11-23)
                var tune = MissionTune.Default.With(t => { if (who.EndsWith("-9c")) t.TruckRunPeel = 0f; if (who.EndsWith("-w075")) t.SoloLegWalkerScale = 0.75f; if (who.EndsWith("-w050")) t.SoloLegWalkerScale = 0.5f; if (who.Contains("arm15")) t.SoloPilotArmor = 1.5f; if (who.Contains("tell15")) t.SoloEarlyRamTell = 1.5f; if (who.Contains("small")) t.SoloEarlyLegWalkers = 0.5f; if (who.Contains("epod")) t.SoloEarlyPodArc = 95f; if (who.Contains("ring18")) t.SoloNearR = 18f; if (who.Contains("-a1")) t.SoloAct3Drops = 0.75f; if (who.Contains("-a2")) t.SoloAct3Drops = 0.5f; if (who.EndsWith("-b")) t.SoloRamTell = 1.5f; if (who.Contains("-c4")) t.SoloAct3LiveCap = 4; if (who.Contains("-st30")) t.SoloAct3Stagger = 30f; if (who.Contains("-st20")) t.SoloAct3Stagger = 20f; if (who.Contains("-p2")) t.HazPourEnemyMul = 2f; });   // GDD-D195 (9c), Proposed: runners peel only on a hit
                r = new Raid(RaidSpec.Convoy(alert).With(s => s.Tune = tune), seed, 1, true, seed, null, new[] { QaOpRun.LoadoutFor(QaStyle.Ace, seed, 2) });
                pilot = new QaOpPilot(0, seed, QaStyle.Ace);
            }
            float dt = FixedClock.Dt; int cap = (int)(1500f * FixedClock.Hz); var inp1 = new PilotInput[1];
            Assert.AreEqual(who.EndsWith("-9c") ? 0f : 10f, r.Tune.TruckRunPeel, who + " seed " + seed + ": the run's own peel switch (a leak fails here)");
            Assert.AreEqual(10f, MissionTune.Default.TruckRunPeel, "the shared default is never touched");
            Assert.AreNotSame(MissionTune.Default, r.Tune, "each run owns its tune");
            int nh = r.Hazards.Count; var acc = new Acc[nh]; for (int i = 0; i < nh; i++) acc[i] = new Acc();
            var idxOf = new Dictionary<int, int>(); for (int i = 0; i < nh; i++) idxOf[r.Hazards[i].Rec.Id] = i;
            var runnerIds = new HashSet<int>();
            int cp = -1; var stops = r.Level.Mission.Stops; for (int i = 0; i < stops.Length; i++) if (stops[i].Kind == StopKind.Checkpoint) cp = i;
            int last = r.LastStopIdx;
            bool cp2 = false, cp2Clear = false; float dockClock = -1, deliveredAt = -1, clockAtDock = -1, truckMin = 1f, truckEnd = 1f; int deaths = 0, killsAll = 0, killsHaz = 0, handsTrips = 0;
            float truckDmg = 0, truckRunner = 0, truckOther = 0, truckNoSrc = 0; int truckHitsRunner = 0, truckHitsOther = 0; string exc = null;
            int lastHitId = -1, lastHitHaz = -1; bool lastMechHitHaz = false;
            var wsp = new int[3]; var rams = new int[3]; var shots = new int[3]; float deathT = -1f;
            var inPour = new Dictionary<int, int>();
            var lateDmg = new SortedDictionary<int, float>(); string deathCtx = ""; var pieces = new List<float>(); float lastPiece = -1f;
            try
            {
                while (r.State == RaidState.Playing && r.Tick < cap)
                {
                    PilotInput[] inp;
                    if (bot != null) inp = bot.Tick(); else { inp1[0] = ClampHands(r, pilot.Next(r)); inp = inp1; }
                    if (hands && !r.Mechs[0].Dead)
                    {
                        var m = r.Mechs[0];
                        for (int i = 0; i < nh; i++)
                        {
                            var hz = r.Hazards[i]; if (hz.State != HazardState.Armed) continue;
                            var rc = hz.Rec; if (D(m.X, m.Z, rc.CX, rc.CZ) > HandsRange) continue;
                            int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Kind != EnemyKind.Part && e.Host == 0 && In(r, rc, e.X, e.Y, e.Z, 0f)) n++;
                            int runIn = 0; foreach (var e in r.Enemies) if (e.Alive && e.Runner && In(r, rc, e.X, e.Y, e.Z, 0f)) runIn++;
                            if (n < (r.Tune.SoloAct3Stagger > 0f ? 2 : 3) && runIn == 0) continue;   // under the stagger the pack comes in smaller groups: trip for 2 or more   // a pilot protecting the truck trips on one runner too (coordinator 2026-11-23)
                            if (In(r, rc, m.X, m.Y, m.Z, 2f)) { acc[i].HandsSkippedInside++; continue; }
                            if (r.DevTripHazard(i, 0)) { acc[i].HandsTripped = true; handsTrips++; }
                        }
                    }
                    int bodies0 = r.Enemies.Count;
                    r.Step(inp);
                    float t = r.Tick * dt;
                    if (r.Act >= 3 && (r.Events.Exists(e => e.Type == HlEv.AmbushDrop) || r.Enemies.Count >= bodies0 + 2) && t - lastPiece > 1f) { pieces.Add(t); lastPiece = t; }   // act 3 set pieces landing (for the stagger read)
                    // ground walkers inside a live pour, this tick (time in band)
                    foreach (var e in r.Enemies) { if (!e.Alive || e.Kind != EnemyKind.Walker) continue; foreach (var hz in r.Hazards) if (hz.State == HazardState.Live && hz.Rec.Kind == HazardKind.Pour && In(r, hz.Rec, e.X, e.Y, e.Z, 0f)) { inPour.TryGetValue(e.Id, out int c); inPour[e.Id] = c + 1; break; } }
                    // runners crossing hazard areas, this tick
                    foreach (var e in r.Enemies)
                    {
                        if (!e.Alive || !e.Runner) continue;
                        runnerIds.Add(e.Id);
                        for (int i = 0; i < nh; i++)
                        {
                            var hz = r.Hazards[i]; if (hz.State == HazardState.Spent) continue;
                            if (!In(r, hz.Rec, e.X, e.Y, e.Z, 0f)) continue;
                            if (hz.State == HazardState.Live) acc[i].RunLive.Add(e.Id); else acc[i].RunArmed.Add(e.Id);
                        }
                    }
                    int cur = -1;
                    foreach (var ev in r.Events)
                    {
                        switch (ev.Type)
                        {
                            case HlEv.HazardFire: if (idxOf.TryGetValue(ev.A, out int fi)) { acc[fi].Fired = true; acc[fi].Tripper = r.Hazards[fi].By; if (r.Hazards[fi].Rec.Kind == HazardKind.Drop) cur = fi; } break;
                            case HlEv.HazardSweep: if (idxOf.TryGetValue(ev.A, out int si)) { acc[si].Fired = true; cur = si; } break;
                            case HlEv.EnemyHit:
                                {
                                    int hi = -1;
                                    if (ev.B == Raid.SlagHitB)
                                    {
                                        for (int i = 0; i < nh; i++) { var hz = r.Hazards[i]; if (hz.Rec.Kind == HazardKind.Pour && hz.State != HazardState.Armed && hz.State != HazardState.Tell && In(r, hz.Rec, ev.X, ev.Y - 1.5f, ev.Z, 1f)) { hi = i; break; } }
                                        if (hi < 0) for (int i = 0; i < nh; i++) { var hz = r.Hazards[i]; if (hz.Rec.Kind == HazardKind.Pour && hz.State != HazardState.Armed && hz.State != HazardState.Tell && In(r, hz.Rec, ev.X, ev.Y, ev.Z, 1.5f)) { hi = i; break; } }
                                    }
                                    else if (cur >= 0 && ev.B == r.Hazards[cur].By && In(r, r.Hazards[cur].Rec, ev.X, ev.Y, ev.Z, 3f)) hi = cur;
                                    lastHitId = ev.A; lastHitHaz = hi;
                                    if (hi >= 0) { acc[hi].Dmg += ev.V; if (acc[hi].HurtIds.Add(ev.A)) acc[hi].Hurt++; }
                                    break;
                                }
                            case HlEv.EnemyKilled:
                                {
                                    killsAll++;
                                    if (ev.A == lastHitId && lastHitHaz >= 0)
                                    {
                                        killsHaz++; var a = acc[lastHitHaz];
                                        if (ev.B == (int)EnemyKind.Walker || ev.B == (int)EnemyKind.Bulwark) a.KillWalker++; else if (ev.B == (int)EnemyKind.Drone) a.KillDrone++; else a.KillOther++;
                                        if (runnerIds.Contains(ev.A)) a.RunnerKills++;
                                    }
                                    lastHitId = -1; lastHitHaz = -1;
                                    break;
                                }
                            case HlEv.EnemySpawn: if (t < 180f && ev.B == (int)EnemyKind.Walker) wsp[(int)(t / 60f)]++; break;
                            case HlEv.MechHit:
                                {
                                    if (t < 180f && ev.A == 0) { if (ev.B == 1) rams[(int)(t / 60f)]++; else if (ev.B == 0) shots[(int)(t / 60f)]++; }
                                    if (cp2 && ev.A == 0) { lateDmg.TryGetValue(ev.B, out float ld); lateDmg[ev.B] = ld + ev.V; }   // after reaching checkpoint 2: what hurts the pilot (B: 0 shot, 1 ram, 2 collapse or blast, 3 drop-in, 8 pool, 9 hazard)
                                    int hi = -1;
                                    if (ev.B == Raid.HazardHitB) hi = cur;
                                    else if (ev.B == 8) for (int i = 0; i < nh; i++) { var hz = r.Hazards[i]; if (hz.Rec.Kind == HazardKind.Pour && hz.State == HazardState.Live && In(r, hz.Rec, ev.X, ev.Y, ev.Z, 1f)) { hi = i; break; } }
                                    lastMechHitHaz = hi >= 0;
                                    if (hi >= 0) { acc[hi].MechHits++; acc[hi].MechDmg += ev.V; }
                                    lastHitHazMech = hi;
                                    break;
                                }
                            case HlEv.MechDead: if (deathT < 0f) { deathT = t; var pm = r.Mechs[0]; deathCtx = $"stop {r.CurStop}/{r.NextStop} arc {r.Truck.Arc:0} truck {r.Truck.Armor:0} clamp {r.ClampOn} near30 " + string.Join(" ", r.Enemies.Where(e => e.Alive && (e.X - pm.X) * (e.X - pm.X) + (e.Z - pm.Z) * (e.Z - pm.Z) < 900f).GroupBy(e => e.Kind.ToString() + (e.Elite ? "E" : "")).Select(g => g.Key + "x" + g.Count())); } deaths++; if (lastMechHitHaz && lastHitHazMech >= 0) acc[lastHitHazMech].PilotDeaths++; break;
                            case HlEv.TruckHit:
                                {
                                    truckDmg += ev.V; bool run = false;
                                    if (ev.A >= 0) { foreach (var e in r.Enemies) if (e.Id == ev.A) { run = e.Runner || runnerIds.Contains(e.Id); break; } if (run) { truckRunner += ev.V; truckHitsRunner++; } else { truckOther += ev.V; truckHitsOther++; } }
                                    else { truckNoSrc += ev.V; truckHitsOther++; }
                                    break;
                                }
                            case HlEv.StopStart:
                                if (ev.A == cp) cp2 = true;
                                if (ev.A == last) clockAtDock = r.RaceT;
                                break;
                            case HlEv.StopDone: if (ev.A == cp) cp2Clear = true; break;
                            case HlEv.RaceAdd: if (ev.B == 1) dockClock = r.RaceT - ev.A; break;
                            case HlEv.ConvoyDelivered: deliveredAt = t; break;
                        }
                    }
                    r.Events.Clear();
                    float tf = r.Truck.Armor / Math.Max(1f, r.Truck.MaxArmor); truckEnd = tf; if (tf < truckMin) truckMin = tf;
                    if (r.Delivered) break;
                    if (bot == null && r.Mechs[0].Dead) break;
                }
            }
            catch (Exception e) { exc = e.GetType().Name + ": " + e.Message + " | " + (e.StackTrace ?? "").Split('\n')[0]; }
            float sec = r.Tick * dt;
            string outcome = r.Delivered ? "delivered" : r.State == RaidState.Lost ? (r.Truck != null && !r.Truck.Alive ? "truck-destroyed" : deaths > 0 ? "wipe" : "lost") : bot == null && r.Mechs[0].Dead ? "pilot-dead" : "timeout";
            var hl = new List<JObj>();
            for (int i = 0; i < nh; i++)
            {
                var hz = r.Hazards[i]; var a = acc[i];
                hl.Add(new JObj().Put("id", hz.Rec.Name).Put("rec", hz.Rec.Id).Put("kind", hz.Rec.Kind.ToString()).Put("fired", a.Fired || hz.State == HazardState.Live || hz.State == HazardState.Spent)
                    .Put("by", a.Tripper).Put("handsTripped", a.HandsTripped).Put("handsSkippedInside", a.HandsSkippedInside)
                    .Put("killWalker", a.KillWalker).Put("killDrone", a.KillDrone).Put("killOther", a.KillOther).Put("hurt", a.Hurt).Put("dmg", R1(a.Dmg)).Put("runnerKills", a.RunnerKills)
                    .Put("runnersArmed", a.RunArmed.Count).Put("runnersLive", a.RunLive.Count).Put("pilotHits", a.MechHits).Put("pilotDmg", R1(a.MechDmg)).Put("pilotDeaths", a.PilotDeaths));
            }
            var o = new JObj().Put("who", who).Put("seed", seed).Put("alert", alert).Put("outcome", outcome).Put("delivered", r.Delivered).Put("reachedCp2", cp2).Put("clearedCp2", cp2Clear)
                .Put("seconds", R1(sec)).Put("runMin", R1((deliveredAt > 0 ? deliveredAt : sec) / 60f)).Put("clockAtDock", R1(clockAtDock)).Put("dockClock", R1(dockClock)).Put("pilotDeaths", deaths)
                .Put("deathT", R1(deathT)).Put("pourSecs", string.Join(",", inPour.Values.OrderBy(v => v).Select(v => R1(v * dt)))).Put("act3Pieces", string.Join(",", pieces.Select(x => Math.Round(x)))).Put("deathCtx", deathCtx).Put("lateDmg", string.Join(" ", lateDmg.Select(k => k.Key + ":" + Math.Round(k.Value)))).Put("walkersPerMin", string.Join(",", wsp)).Put("ramsPerMin", string.Join(",", rams)).Put("shotsPerMin", string.Join(",", shots)).Put("truckMin", R3(truckMin)).Put("truckEnd", R3(truckEnd)).Put("truckDmg", R1(truckDmg)).Put("truckDmgRunner", R1(truckRunner)).Put("truckDmgOther", R1(truckOther + truckNoSrc))
                .Put("truckHitsRunner", truckHitsRunner).Put("truckHitsOther", truckHitsOther).Put("runnersSeen", runnerIds.Count)
                .Put("kills", killsAll).Put("hazardKills", killsHaz).Put("handsTrips", handsTrips).Put("hazardsFired", r.HazardGroupsFired).Put("hazardGroups", r.HazardGroups)
                .Put("hazards", hl).Put("cpuMs", (int)sw.ElapsedMilliseconds);
            if (exc != null) o.Put("exception", exc);
            return o;
        }

        static int lastHitHazMech = -1;
    }
}
