using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests.QA
{
    // Verifier probe (2026-11-23): the Convoy fun rounds 1, 1b and GDD-D182 sweep (design/plans/2026-11-23-convoy-fun-rounds.md, tuning-runs/2026-11-23-convoy-fun-r1.jsonl).
    // Ignored unless the open Editor's project has Temp/hl-convoy-sweep (an Editor has no PT_* env vars). Its lines: 1 the output .jsonl (appended a run at a time),
    // 2 who (ace | acegod | kiter | pair | perch), 3 alerts (csv), 4 seeds (csv), 5 ConvoyLevelParts steps (csv; 0 none, 1 bay, 3 plus dock walls and perch, 7 plus cover).
    // Solo: QaOpPilot plus one rule of the playtester's hands: aim and fire at a carrying clamper within 70 m, else a bolted clamp within 40 m. Pair: ConvoyBot (the scripted
    // pair, immortal mechs; a timing model). Perch: a solo ace pinned on the dock's crane deck from the dock's start (it aims and fires, never moves) with its real armour.
    public class QaConvoyFunProbe
    {
        static int[] Ints(string s) { var p = s.Split(','); var o = new int[p.Length]; for (int i = 0; i < p.Length; i++) o[i] = int.Parse(p[i].Trim()); return o; }

        [Test]
        public void Sweep()
        {
            var cfg = Path.Combine("Temp", "hl-convoy-sweep");
            if (!File.Exists(cfg)) { Assert.Ignore("no Temp/hl-convoy-sweep"); return; }
            var l = File.ReadAllLines(cfg); string outp = l[0].Trim(), who = l[1].Trim();
            int keep = DistrictProfile.ConvoyLevelPartsDefault;
            try
            {
                foreach (int parts in Ints(l[4]))
                    foreach (int alert in Ints(l[2]))
                        foreach (int seed in Ints(l[3]))
                        {
                            DistrictProfile.ConvoyLevelPartsDefault = parts;
                            var o = who == "perch" ? Perch(seed, alert) : Run(who, seed, alert);
                            o.Put("parts", parts);
                            File.AppendAllText(outp, QaJson.Write(o).Replace("\n", " ").Replace("  ", "").Trim() + "\n");
                        }
            }
            finally { DistrictProfile.ConvoyLevelPartsDefault = keep; }
        }

        static float D(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
        static int Q(float v) => (int)Math.Round(v * 16f);
        static float R1(float v) => (float)Math.Round(v, 1);
        static string Mmss(float s) => s < 0 ? "-" : $"{(int)(s / 60)}:{(int)(s % 60):00}";

        // The playtester's clamp hands: shoot the clamper while it carries, else a bolted clamp.
        static PilotInput ClampHands(Raid r, PilotInput inp)
        {
            var m = r.Mechs[0]; if (m.Dead) return inp;
            Enemy c = null;
            if (r.ClamperId != 0) foreach (var e in r.Enemies) if (e.Id == r.ClamperId && e.Alive && !e.Dropping) c = e;
            if (c != null && D(m.X, m.Z, c.X, c.Z) < 70f) { inp.AimX = Q(c.X); inp.AimY = Q(c.CentreY); inp.AimZ = Q(c.Z); inp.Buttons |= PilotInput.Fire; }
            else if (r.ClampOn && D(m.X, m.Z, r.Truck.X, r.Truck.Z) < 40f) { inp.AimX = Q(r.Truck.X); inp.AimY = Q(r.Truck.Y + 2f); inp.AimZ = Q(r.Truck.Z); inp.Buttons |= PilotInput.Fire; }
            return inp;
        }

        static JObj Run(string who, int seed, int alert)
        {
            var sw = Stopwatch.StartNew();
            Raid r; QaOpPilot pilot = null; ConvoyBot bot = null;
            if (who == "pair") { r = new Raid(RaidSpec.Convoy(alert), seed, 2, true, seed); bot = new ConvoyBot(r); }
            else
            {
                var st = who == "kiter" ? QaStyle.Kiter : QaStyle.Ace;
                r = new Raid(RaidSpec.Convoy(alert), seed, 1, true, seed, null, new[] { QaOpRun.LoadoutFor(st, seed, 2) });
                pilot = new QaOpPilot(0, seed, st);
                if (who == "acegod") foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f;   // the route and the clock with the pilot kept alive (an honest solo ace dies at the furnace gate)
            }
            float dt = FixedClock.Dt; int cap = (int)(1500f * FixedClock.Hz); var inp1 = new PilotInput[1];
            var arrive = new JObj(); var clearAt = new JObj(); var truckAtClear = new JObj();
            float capLost = 0, otUsed = 0, dockClock = -1, deliveredAt = -1, truckAtDock = -1, truckAtDelivery = -1, gateIn = -1, gateOut = -1, raceStartT = -1, lastBeat = -1, act3Gap = 0;
            bool cp2Reached = false, cp2Cleared = false; int bolts = 0, clampsOn = 0, drops = 0, impound = -1, deaths = 0, ots = 0; string exc = null;
            int cp = -1; var stops = r.Level.Mission.Stops; for (int i = 0; i < stops.Length; i++) if (stops[i].Kind == StopKind.Checkpoint) cp = i;
            int last = r.LastStopIdx;
            try
            {
                while (r.State == RaidState.Playing && r.Tick < cap)
                {
                    PilotInput[] inp;
                    if (bot != null) inp = bot.Tick(); else { inp1[0] = ClampHands(r, pilot.Next(r)); inp = inp1; }
                    r.Step(inp);
                    float t = r.Tick * dt;
                    if (r.Overtime) otUsed += dt;
                    bool beat = false;
                    foreach (var e in r.Events)
                    {
                        switch (e.Type)
                        {
                            case HlEv.RaceClock: if (raceStartT < 0) raceStartT = t; break;
                            case HlEv.StopStart:
                                arrive.Put("s" + e.A, R1(r.RaceOn ? r.RaceT : -1)); beat = true;
                                if (e.A == cp) cp2Reached = true;
                                if (e.A == last) truckAtDock = r.Truck.Armor / Math.Max(1f, r.Truck.MaxArmor);
                                if (stops[e.A].Kind == StopKind.CraneGate) gateIn = r.Truck.Armor / Math.Max(1f, r.Truck.MaxArmor);
                                break;
                            case HlEv.StopDone:
                                clearAt.Put("s" + e.A, R1(r.RaceT)); truckAtClear.Put("s" + e.A, (float)Math.Round(r.Truck.Armor / Math.Max(1f, r.Truck.MaxArmor), 3)); beat = true;
                                if (e.A == cp) cp2Cleared = true;
                                if (stops[e.A].Kind == StopKind.CraneGate) gateOut = r.Truck.Armor / Math.Max(1f, r.Truck.MaxArmor);
                                break;
                            case HlEv.RaceAdd: capLost += e.V; beat = true; if (e.B == 1) dockClock = r.RaceT - e.A; break;
                            case HlEv.Overtime: if (e.A == 1) ots++; beat = true; break;
                            case HlEv.ClampTell: if (e.B == 0) bolts++; beat = true; break;
                            case HlEv.ClampOn: clampsOn++; beat = true; break;
                            case HlEv.ClamperDrop: drops++; beat = true; break;
                            case HlEv.Impounded: impound = e.A; break;
                            case HlEv.MechDead: deaths++; break;
                            case HlEv.ConvoyDelivered: deliveredAt = t; truckAtDelivery = r.Truck.Armor / Math.Max(1f, r.Truck.MaxArmor); break;
                        }
                    }
                    if (r.Act == 3 && !r.Delivered && r.CurStop != last) { if (beat || lastBeat < 0) lastBeat = t; act3Gap = Math.Max(act3Gap, t - lastBeat); }
                    r.Events.Clear();
                    if (r.Delivered) break;
                    if (bot == null && r.Mechs[0].Dead) break;
                }
            }
            catch (Exception e) { exc = e.GetType().Name + ": " + e.Message + " | " + (e.StackTrace ?? "").Split('\n')[0]; }
            float sec = r.Tick * dt;
            string outcome = r.Delivered ? "delivered" : r.State == RaidState.Lost ? (impound == 0 ? "impound-fuse" : impound == 1 ? "impound-budget" : r.Truck != null && !r.Truck.Alive ? "truck-destroyed" : deaths > 0 ? "wipe" : "lost") : bot == null && r.Mechs[0].Dead ? "pilot-dead" : "timeout";
            var o = new JObj().Put("who", who).Put("seed", seed).Put("alert", alert).Put("outcome", outcome).Put("delivered", r.Delivered)
                .Put("reachedCp2", cp2Reached).Put("clearedCp2", cp2Cleared).Put("seconds", R1(sec)).Put("runMin", R1((deliveredAt > 0 ? deliveredAt : sec) / 60f))
                .Put("truckLeft", (float)Math.Round(r.Truck.Armor / Math.Max(1f, r.Truck.MaxArmor), 3)).Put("truckAtDelivery", (float)Math.Round(truckAtDelivery, 3))
                .Put("truckAtDock", (float)Math.Round(truckAtDock, 3)).Put("dockArmourLost", truckAtDock >= 0 && truckAtDelivery >= 0 ? (float)Math.Round(truckAtDock - truckAtDelivery, 3) : -1f)
                .Put("gateIn", (float)Math.Round(gateIn, 3)).Put("gateOut", (float)Math.Round(gateOut, 3))
                .Put("clockAtArrival", arrive).Put("clockAfterClear", clearAt).Put("truckAtClear", truckAtClear)
                .Put("dockClock", R1(dockClock)).Put("dockClockMmss", Mmss(dockClock)).Put("capLost", R1(capLost)).Put("overtimeSec", R1(otUsed)).Put("overtimes", ots)
                .Put("clamperDrops", drops).Put("boltStarts", bolts).Put("clampsOn", clampsOn).Put("deaths", deaths).Put("act3LongestGap", R1(act3Gap))
                .Put("lastStop", r.NextStop).Put("cpuMs", (int)sw.ElapsedMilliseconds);
            if (exc != null) o.Put("exception", exc);
            return o;
        }

        // EX-3, GF-5: a pilot camping the crane deck for the whole last load. Pass: it loses at least half its armour (or the truck loses more than a hand-played run).
        static JObj Perch(int seed, int alert)
        {
            var sw = Stopwatch.StartNew();
            var r = new Raid(RaidSpec.Convoy(alert), seed, 1, true, seed, null, new[] { QaOpRun.LoadoutFor(QaStyle.Ace, seed, 2) });
            var pilot = new QaOpPilot(0, seed, QaStyle.Ace);
            r.DevConvoyTo(r.LastStopIdx); r.DevRace(r.Tune.RaceDockAdd + 60f); r.Events.Clear();
            var ds = r.Level.Foundry.DeckSpot; var m = r.Mechs[0];
            float a0 = m.Armor, t0 = r.Truck.Armor, took = 0, fromDrone = 0; int ticks = 0, onDeck = 0, cap = (int)(400f * FixedClock.Hz); bool lastLoad = false;
            var inp = new PilotInput[1];
            while (r.State == RaidState.Playing && !r.Delivered && !m.Dead && ticks < cap)
            {
                m.X = ds[0] + 0.5f; m.Z = ds[2] + 0.5f; m.Y = r.FloorAt(m.X, m.Z, 2f, r.Truck.Y + ds[1] + 4f); m.Vx = m.Vz = m.Vy = 0;
                var p = ClampHands(r, pilot.Next(r)); p.MoveX = 0; p.MoveZ = 0; p.Buttons = (byte)(p.Buttons & ~(PilotInput.Jet | PilotInput.Dash)); inp[0] = p;
                if (r.OnDeck(m)) onDeck++;
                r.Step(inp); ticks++;
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.MechHit && e.A == 0) took += e.V;
                    if (e.Type == HlEv.LastLoad) lastLoad = true;
                }
                r.Events.Clear();
            }
            return new JObj().Put("who", "perch").Put("seed", seed).Put("alert", alert).Put("outcome", r.Delivered ? "delivered" : m.Dead ? "pilot-dead" : r.State == RaidState.Lost ? "lost" : "timeout")
                .Put("seconds", R1(ticks * FixedClock.Dt)).Put("lastLoad", lastLoad).Put("onDeckShare", (float)Math.Round(onDeck / Math.Max(1f, ticks), 3))
                .Put("pilotArmourLostShare", (float)Math.Round(Math.Min(1f, (a0 - Math.Max(0f, m.Armor)) / Math.Max(1f, m.MaxArmor)), 3)).Put("hitsTaken", (float)Math.Round(took))
                .Put("truckLostShare", (float)Math.Round((t0 - r.Truck.Armor) / Math.Max(1f, r.Truck.MaxArmor), 3)).Put("dead", m.Dead).Put("cpuMs", (int)sw.ElapsedMilliseconds);
        }
    }
}
