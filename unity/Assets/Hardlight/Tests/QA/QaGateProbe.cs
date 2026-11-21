using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests.QA
{
    // The furnace gate solo sweep (BOARD plan "Convoy furnace gate solo tuning", 2026-11-21; GDD-D169 Proposed). All [Explicit] (minutes; not in the suite).
    // One Convoy at alert 2 (op 2's), 1 or 2 QaOpPilots of one style, the rung's MissionTune by With (rungs are cumulative: R1 the response scale,
    // R2 + the solo truck armour, R3 + the gate's response end). Two starts: natural (from the depot, cap 900 s) and staged (DevConvoyTo(2), the
    // pilots full by the truck, the truck at GP_SHARE_SOLO / GP_SHARE_DUO of its max, cap 240 s). Success: the truck alive when stop 2 is done and the
    // truck reaches stop 3 (StopStart A=3). Truck damage at the gate (StopStart 2 to StopStart 3) is split by the source's first-seen class:
    // guard (the gate's garrison), response (its response drones), crack (Crackdown), carry (everything else: leg drops, ambushes, the weigh-gate's).
    // Env: GP_RUNGS (0,1,2,3), GP_SIZES (1,2), GP_STYLES (ace,kiter), GP_SEEDS (1-40), GP_START (natural|staged), GP_THREADS (12), GP_OUT (jsonl, appended).
    public static class QaGate
    {
        public static MissionTune Rung(int k) => MissionTune.Default.With(t =>
        {
            t.SoloStopRespMul = k >= 1 ? 0.5f : 1f;
            t.SoloTruckArmor = k >= 2 ? 1.5f : 1.25f;
            t.SoloGateRespEnd = k >= 3 ? 1f : 0f;
        });

        public sealed class Result
        {
            public int Rung, Pilots, Seed; public string Style, Start; public bool ReachedGate, Success, PilotDead, Lost; public float GateSec = -1, TruckIn = -1, TruckOut = -1, TruckMax, PreGate, Melee;
            public int EnemiesPeak, RespCalled, RespAlivePeak, Ticks; public float FirstRespSec = -1; public ulong Hash; public string Outcome, Exception;
            public readonly Dictionary<string, float> Dmg = new Dictionary<string, float> { { "guard", 0 }, { "response", 0 }, { "carry", 0 }, { "crack", 0 }, { "none", 0 } };
        }

        static Raid Build(int rung, int pilots, QaStyle style, int seed)
        {
            var spec = RaidSpec.Convoy(2).With(s => s.Tune = Rung(rung));
            var lo = new Loadout[pilots];
            for (int i = 0; i < pilots; i++) lo[i] = QaOpRun.LoadoutFor(style, seed + 500 * i, 2);
            return new Raid(spec, seed, pilots, true, HlTune.Seed, null, lo);
        }

        // Stands the pilots by the truck the way the raid start does (Raid.standNearTruck is private).
        static void StandNear(Raid r)
        {
            var t = r.Truck;
            for (int i = 0; i < r.Mechs.Count; i++)
            {
                float px = -t.Dz, pz = t.Dx, side = (i % 2 == 0 ? 1 : -1) * (6f + (i / 2) * 5f);
                var m = r.Mechs[i]; m.X = t.X - t.Dx * 8f + px * side; m.Z = t.Z - t.Dz * 8f + pz * side; m.Y = r.FloorAt(m.X, m.Z, HlTune.MechRadius, t.Y + 4f);
                m.Vx = m.Vz = m.Vy = 0; m.Grounded = true; for (int k = 0; k < m.HistX.Length; k++) { m.HistX[k] = m.X; m.HistZ[k] = m.Z; }
            }
        }

        public static Result Run(int rung, int pilots, QaStyle style, int seed, bool staged, float share, int capOverride = 0)
        {
            var res = new Result { Rung = rung, Pilots = pilots, Seed = seed, Style = QaOpRun.Name(style), Start = staged ? "staged" : "natural" };
            Raid r = null;
            try
            {
                r = Build(rung, pilots, style, seed);
                if (staged)
                {
                    r.DevConvoyTo(2); StandNear(r);
                    r.Truck.Armor = share * r.Truck.MaxArmor; r.Events.Clear();
                }
                res.TruckMax = r.Truck.MaxArmor;
                int gateG = r.StopGarrisonOf(2);
                var cls = new Dictionary<int, string>();
                var pl = new QaOpPilot[pilots]; var ap = new HlAutopilot[pilots];
                for (int i = 0; i < pilots; i++) { pl[i] = new QaOpPilot(i, seed + 1000 * i, style); ap[i] = new HlAutopilot(i); }
                var inp = new PilotInput[pilots];
                int cap = r.Tick + (capOverride > 0 ? capOverride : (staged ? 240 : 900)) * FixedClock.Hz;
                bool inGate = staged; int gateT0 = staged ? r.Tick : -1, alertT = -1;
                if (staged) { res.ReachedGate = true; res.TruckIn = r.Truck.Armor / r.Truck.MaxArmor; }
                while (r.State == RaidState.Playing && r.Tick < cap)
                {
                    bool guards = false;
                    if (r.CurStop == 2) foreach (var e in r.Enemies) if (e.Alive && e.Site == gateG && e.RespOf < 0) { guards = true; break; }
                    for (int i = 0; i < pilots; i++)
                    {
                        inp[i] = pl[i].Next(r); var a = ap[i].Next(r);
                        // QaObjective aims every pilot within 30 m of a crane gate's console at the hook, so a pilot that walks in fresh (the staged
                        // start) never shoots the guards. While they live, the pilot keeps its feet but takes the autopilot's aim and trigger.
                        if (guards && !r.Mechs[i].Dead) inp[i] = Fight(inp[i], a);
                    }
                    r.Step(inp);
                    foreach (var e in r.Enemies)
                        if (!cls.ContainsKey(e.Id)) cls[e.Id] = e.Site == gateG && gateG >= 0 ? "guard" : e.RespOf == gateG && gateG >= 0 ? "response" : e.Crack ? "crack" : "carry";
                    bool reached3 = false;
                    foreach (var e in r.Events)
                    {
                        switch (e.Type)
                        {
                            case HlEv.StopStart:
                                if (e.A == 2 && !inGate) { inGate = true; gateT0 = r.Tick; res.ReachedGate = true; res.TruckIn = r.Truck.Armor / r.Truck.MaxArmor; }
                                if (e.A == 3) reached3 = true;
                                break;
                            case HlEv.StopDone:
                                if (e.A == 2) { res.GateSec = (r.Tick - gateT0) * FixedClock.Dt; res.TruckOut = r.Truck.Armor / r.Truck.MaxArmor; }
                                break;
                            case HlEv.TruckHit:
                                if (inGate)
                                {
                                    int by = e.A;
                                    if (by < 0)
                                    {   // a hit on the truck as a hunt target (Raid.hitMech on TruckMech) names no enemy: the nearest one to the hit within 10 m did it
                                        float bd = 100f; foreach (var q in r.Enemies) { float d2 = (q.X - e.X) * (q.X - e.X) + (q.Z - e.Z) * (q.Z - e.Z); if (d2 < bd) { bd = d2; by = q.Id; } }
                                        res.Melee += e.V;
                                    }
                                    string k = by < 0 ? "none" : cls.TryGetValue(by, out var c) ? c : "carry"; res.Dmg[k] += e.V;
                                }
                                else res.PreGate += e.V;
                                break;
                            case HlEv.ResponseDrop:
                                if (inGate && e.B == gateG) { res.RespCalled++; if (res.FirstRespSec < 0 && alertT >= 0) res.FirstRespSec = (r.Tick - alertT) * FixedClock.Dt; }
                                break;
                            case HlEv.SiteAlert:
                                if (e.A == gateG && alertT < 0) alertT = r.Tick;
                                break;
                            case HlEv.MechDead: res.PilotDead = true; break;
                        }
                    }
                    r.Events.Clear();
                    if (inGate)
                    {
                        int alive = 0, resp = 0;
                        foreach (var e in r.Enemies) if (e.Alive) { alive++; if (e.RespOf == gateG) resp++; }
                        res.EnemiesPeak = Math.Max(res.EnemiesPeak, alive); res.RespAlivePeak = Math.Max(res.RespAlivePeak, resp);
                    }
                    if (reached3) { res.Success = r.Truck.Alive; break; }
                }
                res.Lost = r.State == RaidState.Lost;
                res.Outcome = res.Success ? "reached3" : r.State == RaidState.Lost ? (r.Truck.Alive ? "wiped" : "truckLost") : "timeout";
            }
            catch (Exception ex) { res.Exception = ex.GetType().Name + ": " + ex.Message; res.Outcome = "exception"; }
            if (r != null) { res.Ticks = r.Tick; res.Hash = r.StateHash(); }
            return res;
        }

        static PilotInput Fight(PilotInput feet, PilotInput hands)
        {
            byte b = (byte)((feet.Buttons & ~PilotInput.Fire) | (hands.Buttons & PilotInput.Fire));
            return PilotInput.Make(feet.MoveXf, feet.MoveZf, hands.AimXf, hands.AimYf, hands.AimZf, b);
        }

        static string F(float v) => Math.Round(v, 3).ToString("0.###", CultureInfo.InvariantCulture);

        public static string Line(Result x, string build)
        {
            var t = Rung(x.Rung); var sb = new StringBuilder();
            sb.Append("{\"date\":\"2026-11-21\",\"build\":\"").Append(build).Append("\",\"branch\":\"claude/foundry-convoy-gate-tune\",\"probe\":\"convoy-gate\",\"rung\":\"R").Append(x.Rung)
              .Append("\",\"tune\":{\"SoloStopRespMul\":").Append(F(t.SoloStopRespMul)).Append(",\"SoloTruckArmor\":").Append(F(t.SoloTruckArmor)).Append(",\"SoloGateRespEnd\":").Append(F(t.SoloGateRespEnd))
              .Append("},\"pilots\":").Append(x.Pilots).Append(",\"style\":\"").Append(x.Style).Append("\",\"seed\":").Append(x.Seed).Append(",\"start\":\"").Append(x.Start)
              .Append("\",\"alert\":2,\"reachedGate\":").Append(x.ReachedGate ? "true" : "false").Append(",\"gateSec\":").Append(F(x.GateSec))
              .Append(",\"truckIn\":").Append(F(x.TruckIn)).Append(",\"truckOut\":").Append(F(x.TruckOut)).Append(",\"truckMax\":").Append(F(x.TruckMax))
              .Append(",\"success\":").Append(x.Success ? "true" : "false").Append(",\"pilotDead\":").Append(x.PilotDead ? "true" : "false").Append(",\"outcome\":\"").Append(x.Outcome)
              .Append("\",\"enemiesPeak\":").Append(x.EnemiesPeak).Append(",\"respCalled\":").Append(x.RespCalled).Append(",\"respAlivePeak\":").Append(x.RespAlivePeak).Append(",\"firstRespSec\":").Append(F(x.FirstRespSec))
              .Append(",\"preGateDmg\":").Append(F(x.PreGate)).Append(",\"meleeDmg\":").Append(F(x.Melee)).Append(",\"dmgBySrc\":{");
            bool first = true; foreach (var kv in x.Dmg) { if (!first) sb.Append(','); first = false; sb.Append('"').Append(kv.Key).Append("\":").Append(F(kv.Value)); }
            sb.Append("},\"ticks\":").Append(x.Ticks).Append(",\"hash\":\"").Append(x.Hash.ToString(CultureInfo.InvariantCulture)).Append('"');
            if (x.Exception != null) sb.Append(",\"exception\":\"").Append(x.Exception.Replace("\"", "'")).Append('"');
            sb.Append('}');
            return sb.ToString();
        }
    }

    public class QaGateProbe
    {
        static int[] Ints(string k, string d)
        {
            var s = Environment.GetEnvironmentVariable(k) ?? d; var l = new List<int>();
            foreach (var p in s.Split(',')) { var q = p.Split('-'); if (q.Length == 2) for (int i = int.Parse(q[0]); i <= int.Parse(q[1]); i++) l.Add(i); else l.Add(int.Parse(p)); }
            return l.ToArray();
        }
        static float Env(string k, float d) => float.TryParse(Environment.GetEnvironmentVariable(k), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : d;

        [Test, Explicit]
        public void Sweep()
        {
            bool staged = Environment.GetEnvironmentVariable("GP_START") == "staged";
            float shareSolo = Env("GP_SHARE_SOLO", 1f), shareDuo = Env("GP_SHARE_DUO", 1f);
            var styles = (Environment.GetEnvironmentVariable("GP_STYLES") ?? "ace,kiter").Split(',').Select(s => s == "kiter" ? QaStyle.Kiter : s == "camper" ? QaStyle.Camper : QaStyle.Ace).ToArray();
            var jobs = new List<(int rung, int n, QaStyle st, int seed)>();
            foreach (int rung in Ints("GP_RUNGS", "0,1,2,3")) foreach (int n in Ints("GP_SIZES", "1,2")) foreach (var st in styles) foreach (int seed in Ints("GP_SEEDS", "1-40")) jobs.Add((rung, n, st, seed));
            QaOpRun.LoadoutFor(QaStyle.Ace, 1, 2); bool _ = MissionTune.Default.IsDefault;   // warm the lazy statics before the threads
            var res = new QaGate.Result[jobs.Count];
            Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = (int)Env("GP_THREADS", 12) }, i =>
            {
                var j = jobs[i];
                res[i] = QaGate.Run(j.rung, j.n, j.st, j.seed, staged, j.n == 1 ? shareSolo : shareDuo);
            });
            string build = Environment.GetEnvironmentVariable("GP_BUILD") ?? "dev";
            var outPath = Environment.GetEnvironmentVariable("GP_OUT") ?? Path.Combine(Path.GetTempPath(), "hl-gate.jsonl");
            var sb = new StringBuilder(); foreach (var x in res) sb.AppendLine(QaGate.Line(x, build));
            File.AppendAllText(outPath, sb.ToString());
            Assert.Pass($"{res.Length} runs to {outPath}");
        }

        // One staged solo run traced every second: the pilot's armour and position, what hit it, the enemies near (a sanity check of the staged start).
        [Test, Explicit]
        public void TraceStaged()
        {
            int seed = (int)Env("GP_SEED", 2); var sb = new StringBuilder();
            var spec = RaidSpec.Convoy(2).With(s => s.Tune = QaGate.Rung(0));
            var r = new Raid(spec, seed, 1, true, HlTune.Seed, null, new[] { QaOpRun.LoadoutFor(QaStyle.Ace, seed, 2) });
            if (Environment.GetEnvironmentVariable("GP_START") != "natural") { r.DevConvoyTo(2); QaOpRun.Put(r, r.Truck.X - r.Truck.Dx * 8f - r.Truck.Dz * 6f, r.Truck.Z - r.Truck.Dz * 8f + r.Truck.Dx * 6f, r.Truck.Y + 4f); r.Events.Clear(); }
            var pl = new QaOpPilot(0, seed, QaStyle.Ace); var hits = new QaHitAttrib(); var inp = new PilotInput[1];
            var m = r.Mechs[0];
            sb.AppendLine($"start mech {m.X:0},{m.Y:0},{m.Z:0} armour {m.Armor:0}/{m.MaxArmor:0} truck {r.Truck.X:0},{r.Truck.Y:0},{r.Truck.Z:0} cur {r.CurStop}");
            for (int t = 0; t < 120 * 60 && r.State == RaidState.Playing && !m.Dead; t++)
            {
                inp[0] = pl.Next(r); hits.Before(r); r.Step(inp); hits.After(r); r.Events.Clear();
                if (t % 60 == 0) { int near = r.Enemies.Count(e => e.Alive && (e.X - m.X) * (e.X - m.X) + (e.Z - m.Z) * (e.Z - m.Z) < 900); sb.AppendLine($"{t / 60}s mech {m.X:0},{m.Y:0},{m.Z:0} arm {m.Armor:0} heat {m.Heat:0} near30 {near} all {r.Enemies.Count(e => e.Alive)} truck {r.Truck.Armor:0} cur {r.CurStop} next {r.NextStop}"); }
            }
            foreach (var kv in hits.By) sb.AppendLine($"hit {kv.Key}: {kv.Value:0}");
            sb.AppendLine("dead " + m.Dead + " state " + r.State);
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "hl-gate-trace.txt"), sb.ToString());
            Assert.Pass(sb.ToString());
        }

        // Determinism of the threaded sweep: a few runs again on one thread must hash the same as on many.
        [Test, Explicit]
        public void ThreadedMatchesSerial()
        {
            var jobs = new[] { (0, 1, QaStyle.Ace, 3), (3, 1, QaStyle.Kiter, 5), (0, 2, QaStyle.Ace, 7), (2, 2, QaStyle.Kiter, 9) };
            QaOpRun.LoadoutFor(QaStyle.Ace, 1, 2); bool _ = MissionTune.Default.IsDefault;
            var par = new QaGate.Result[jobs.Length];
            Parallel.For(0, jobs.Length, i => par[i] = QaGate.Run(jobs[i].Item1, jobs[i].Item2, jobs[i].Item3, jobs[i].Item4, true, 0.8f, 60));
            for (int i = 0; i < jobs.Length; i++)
            {
                var s = QaGate.Run(jobs[i].Item1, jobs[i].Item2, jobs[i].Item3, jobs[i].Item4, true, 0.8f, 60);
                Assert.AreEqual(s.Hash, par[i].Hash, "job " + i);
            }
        }
    }
}
