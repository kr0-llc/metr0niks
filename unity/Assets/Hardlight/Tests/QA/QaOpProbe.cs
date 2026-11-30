using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests.QA
{
    // 2026-11-21 (Convoy gate tuning): QaOpPilot now goes truck-first on Convoy (closes to 10 m and kills a walker or Bulwark
    // ramming the truck before its objective), so Convoy rows from this probe after that date are not comparable with older ones.
    // PT_NOTRUCKFIRST=1 gives the old pilot.
    public static class QaOpRun
    {
        public static string OutDir = Environment.GetEnvironmentVariable("PT_OUT") ?? Path.Combine(Path.GetTempPath(), "hl-qa-op");
        public static readonly QaStyle[] Styles = { QaStyle.Camper, QaStyle.Kiter, QaStyle.Ace };
        public static string Name(QaStyle s) => s == QaStyle.Camper ? "camper" : s == QaStyle.RoofCamper ? "roof" : s == QaStyle.Kiter ? "kiter" : "ace";

        // The op 2 step specs (OpFlow.SpecFor's, copied so the probe needs no Runtime).
        public static RaidSpec Op2(string step)
        {
            switch (step)
            {
                case "convoy": return RaidSpec.Convoy(2);
                case "strike": return RaidSpec.Strike(2);
                default: return new RaidSpec { Kind = RaidKind.Uplink, Profile = ProfileId.FoundryBelt, Rule = RaidRule.FurnaceDraft, Alert = 2, Boss = BossKind.Warden };   // GDD-D187: the Warden, the default tune
            }
        }

        public static Loadout LoadoutFor(QaStyle s, int seed, int level)
        {
            if (s != QaStyle.Ace) return Loadout.Starter();
            var save = CampaignSave.NewCampaign(seed * 10); save.Level = level; save.Highest = level; save.Bank = QaRunner.EntryBank(level);
            var c = new Campaign(save); new OptimizerPersona().Garage(c, 0, seed);
            return c.ToLoadout();
        }

        public sealed class Ctx
        {
            public Raid R; public QaOpPilot Pilot; public QaHitAttrib Hits = new QaHitAttrib(); public int Tick0;
            public readonly Dictionary<string, int> Ev = new Dictionary<string, int>();
            public int Kills, CampTicks, StillTicks; public float LastX, LastZ; public readonly QaTally Tally = new QaTally(0);
            public readonly Dictionary<string, float> TruckBy = new Dictionary<string, float>(), TruckByStop = new Dictionary<string, float>(); public readonly List<string> DeathsAt = new List<string>();
        }

        static void Count(Ctx c, string k) { c.Ev.TryGetValue(k, out int v); c.Ev[k] = v + 1; }

        // Steps a raid with one QaOpPilot until done(), the cap, or the raid ends. Returns the run's JSON.
        public static JObj Play(Raid r, QaStyle style, int seed, float capSec, Func<Raid, bool> done = null, Action<Ctx> setup = null, bool stopOnDeath = true)
        {
            var sw = Stopwatch.StartNew();
            var c = new Ctx { R = r, Pilot = new QaOpPilot(0, seed, style), Tick0 = r.Tick };
            setup?.Invoke(c);
            var inp = new PilotInput[1]; int cap = r.Tick + (int)(capSec * FixedClock.Hz);
            string exc = null;
            try
            {
                while (r.State == RaidState.Playing && r.Tick < cap)
                {
                    inp[0] = c.Pilot.Next(r);
                    c.Hits.Before(r);
                    r.Step(inp);
                    c.Hits.After(r);
                    var m = r.Mechs[0];
                    if (m.Camping) c.CampTicks++;
                    foreach (var e in r.Events)
                    {
                        switch (e.Type)
                        {
                            case HlEv.EnemyKilled: c.Kills++; break;
                            case HlEv.TruckHit: { string k = c.Hits.KindOfId(e.A); c.TruckBy.TryGetValue(k, out float v1); c.TruckBy[k] = v1 + e.V; string sk = "next" + r.NextStop + (r.CurStop >= 0 ? "-at" + r.CurStop : ""); c.TruckByStop.TryGetValue(sk, out float v2); c.TruckByStop[sk] = v2 + e.V; break; }
                            case HlEv.MechDead: c.DeathsAt.Add($"{(r.Tick - c.Tick0) * FixedClock.Dt:0}s stop{r.CurStop}/next{r.NextStop}"); break;
                            case HlEv.WalkerSprintTell: Count(c, "sprintTell"); break;
                            case HlEv.WalkerStompTell: Count(c, "stompTell"); break;
                            case HlEv.WalkerTell: Count(c, "ramTell"); break;
                            case HlEv.BossHurlTell: if (e.B >= 0) Count(c, "hurlTell"); break;
                            case HlEv.BossCall: Count(c, "bossCall"); break;
                            case HlEv.SpearThrow: Count(c, "spearThrow"); break;
                            case HlEv.SpearHit: if (e.B >= 0) Count(c, "spearHit"); break;
                            case HlEv.SurgeStart: Count(c, "surge"); break;
                            case HlEv.Camping: if (e.B == 1) Count(c, "campingOn"); break;
                            case HlEv.ChargePlanted: Count(c, "planted"); break;
                            case HlEv.StopDone: Count(c, "stopDone"); break;
                            case HlEv.WaveStart: Count(c, "waveStart"); break;
                        }
                    }
                    c.Tally.Feed(r, c.Pilot.Flair);
                    r.Events.Clear();
                    if (stopOnDeath && m.Dead && r.Spec.Kind != RaidKind.Convoy) break;
                    if (done != null && done(r)) break;
                }
            }
            catch (Exception e) { exc = e.GetType().Name + ": " + e.Message + " | " + (e.StackTrace ?? "").Split('\n')[0]; }
            float sec = (r.Tick - c.Tick0) * FixedClock.Dt;
            var mm = r.Mechs[0];
            string outcome = r.State == RaidState.Extracted ? "extracted" : r.State == RaidState.Lost ? "lost" : mm.Dead ? "dead" : (done != null && done(r)) ? "done" : "timeout";
            var ev = new JObj(); foreach (var kv in c.Ev) ev.Put(kv.Key, kv.Value);
            var o = new JObj().Put("style", Name(style)).Put("seed", seed).Put("outcome", outcome).Put("seconds", (float)Math.Round(sec, 1))
                .Put("wave", r.Wave).Put("phase", r.Phase.ToString()).Put("kills", c.Kills)
                .Put("armourLostPerMin", sec > 0 ? (float)Math.Round(c.Hits.Total / sec * 60f, 1) : 0f)
                .Put("campingShare", sec > 0 ? (float)Math.Round(c.CampTicks * FixedClock.Dt / sec, 3) : 0f)
                .Put("hits", c.Hits.Report()).Put("events", ev);
            if (r.Strikes.Count > 0) o.Put("strikeBlown", r.StrikeBlown).Put("pickupOn", r.PickupOn);
            if (r.Truck != null) { var tb = new JObj(); foreach (var kv in c.TruckBy) tb.Put(kv.Key, (float)Math.Round(kv.Value)); var ts = new JObj(); foreach (var kv in c.TruckByStop) ts.Put(kv.Key, (float)Math.Round(kv.Value)); o.Put("truckHitBy", tb).Put("truckHitAtStop", ts).Put("truckMax", (float)Math.Round(r.Truck.MaxArmor)).Put("resumes", r.Resumes); }
            if (c.DeathsAt.Count > 0) o.Put("deathsAt", new List<object>(c.DeathsAt));
            if (r.Truck != null) o.Put("truckArmourShare", (float)Math.Round(r.Truck.Armor / Math.Max(1f, r.Truck.MaxArmor), 3)).Put("truckArc", (float)Math.Round(r.Truck.Arc)).Put("curStop", r.CurStop).Put("nextStop", r.NextStop).Put("checkpoint", r.CheckpointNo).Put("delivered", r.Delivered).Put("exitLit", r.ExitLit);
            if (c.Pilot.Mover != null) o.Put("mover", c.Pilot.Mover.Report());
            if (c.Pilot.Flair != null) o.Put("flair", c.Pilot.Flair.Report()).Put("tally", c.Tally.Report());
            o.Put("cpuMs", (int)sw.ElapsedMilliseconds);
            if (exc != null) o.Put("exception", exc);
            return o;
        }

        public static void Save(string sub, string name, object o)
        {
            var dir = Path.Combine(OutDir, sub); Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, name), o is JObj j ? QaJson.Write(j) : o.ToString());
        }

        public static void Put(Raid r, float x, float z, float yHint = 60f)
        {
            var m = r.Mechs[0];
            m.X = x; m.Z = z; m.Y = r.FloorAt(x, z, HlTune.MechRadius, yHint); m.Vx = m.Vz = m.Vy = 0; m.Grounded = true;
            for (int k = 0; k < m.HistX.Length; k++) { m.HistX[k] = m.X; m.HistZ[k] = m.Z; }
        }
    }

    // Added by the playtester (2026-11-21): the op 2 and smarter-mobs sweep, all [Explicit] (minutes each; not in the suite). Env: PT_SEEDS (4,5,6,7,8,9),
    // PT_LEVEL, PT_WAVE, PT_STEP (convoy|strike|uplink), PT_STYLES (camper,roof,kiter,ace), PT_CAP, PT_NOCAMP=1, PT_KIT=ace, PT_OUT (the output folder).
    // Results: feedback/synthetic/qa/2026-11-21-playtester.md.
    public class QaOpProbe
    {
        static int[] Seeds()
        {
            var s = Environment.GetEnvironmentVariable("PT_SEEDS") ?? "4,5,6,7,8,9";
            var parts = s.Split(','); var o = new int[parts.Length]; for (int i = 0; i < parts.Length; i++) o[i] = int.Parse(parts[i]); return o;
        }
        static int Env(string k, int d) => int.TryParse(Environment.GetEnvironmentVariable(k), out int v) ? v : d;
        static QaStyle[] StylesEnv(string def)
        {
            var s = Environment.GetEnvironmentVariable("PT_STYLES") ?? def;
            var l = new List<QaStyle>(); foreach (var p in s.Split(',')) l.Add(p == "camper" ? QaStyle.Camper : p == "roof" ? QaStyle.RoofCamper : p == "kiter" ? QaStyle.Kiter : QaStyle.Ace); return l.ToArray();
        }
        const float CrossX = 84, CrossZ = 276, RoofX = 76, RoofZ = 262;   // HlTune.Seed's Undercity: the open crossing and the 14 m block beside it (HardlightWalkerPackTests)

        // A wave with the smarter mobs: jump to PT_WAVE at PT_LEVEL, armour huge (no death, so every style plays the same 90 s), starter kit for all.
        [Test, Explicit]
        public void Waves()
        {
            int level = Env("PT_LEVEL", 1), wave = Env("PT_WAVE", 3), secs = Env("PT_SECS", 90); var sb = new StringBuilder();
            foreach (var st in StylesEnv("camper,roof,kiter,ace"))
                foreach (int seed in Seeds())
                {
                    bool kit = Environment.GetEnvironmentVariable("PT_KIT") == "ace";
                    var r = new Raid(seed, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { kit ? QaOpRun.LoadoutFor(QaStyle.Ace, seed, level) : Loadout.Starter() }, level);
                    if (st == QaStyle.RoofCamper) QaOpRun.Put(r, RoofX, RoofZ); else QaOpRun.Put(r, CrossX, CrossZ);
                    r.DevJumpWave(wave);
                    var m = r.Mechs[0]; m.MaxArmor = m.Armor = 1e5f;
                    var o = QaOpRun.Play(r, st, seed, secs, null, c => { if (st == QaStyle.RoofCamper) { c.Pilot.HasRoof = true; } }, false);
                    o.Put("level", level).Put("startWave", wave).Put("endY", (float)Math.Round(m.Y, 1));
                    QaOpRun.Save($"waves-L{level}-w{wave}{(QaOpPilot.NoCamp ? "-nocamp" : "")}{(Environment.GetEnvironmentVariable("PT_KIT") == "ace" ? "-acekit" : "")}", $"{QaOpRun.Name(st)}-{seed}.json", o);
                    sb.AppendLine(QaJson.Write(o));
                }
            Assert.Pass(sb.ToString());
        }

        // The whole Uplink raid (Undercity, op 1's), real armour, the starter kit (ace: the optimizer garage).
        [Test, Explicit]
        public void FullUplink()
        {
            int level = Env("PT_LEVEL", 1), cap = Env("PT_CAP", 600); var sb = new StringBuilder();
            foreach (var st in StylesEnv("camper,kiter,ace"))
                foreach (int seed in Seeds())
                {
                    var r = new Raid(seed, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { QaOpRun.LoadoutFor(st, seed, level) }, level);
                    var o = QaOpRun.Play(r, st, seed, cap);
                    o.Put("level", level);
                    QaOpRun.Save($"uplink-L{level}", $"{QaOpRun.Name(st)}-{seed}.json", o);
                    sb.AppendLine(QaJson.Write(o));
                }
            Assert.Pass(sb.ToString());
        }

        // The Riot Captain (GDD-D142) alone: landed 40 m west of the crossing down the open street. Real armour. Until one of them dies, or PT_CAP.
        [Test, Explicit]
        public void Captain()
        {
            int level = Env("PT_LEVEL", 1), cap = Env("PT_CAP", 150), escort = Env("PT_ESCORT", 0); var sb = new StringBuilder();
            foreach (var st in StylesEnv("camper,kiter,ace"))
                foreach (int seed in Seeds())
                {
                    var r = new Raid(seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { QaOpRun.LoadoutFor(st, seed, level) }, level);
                    r.WavesOn = false; QaOpRun.Put(r, CrossX, CrossZ);
                    var cpt = r.SpawnAt(EnemyKind.Walker, true, CrossX - 40, CrossZ);
                    if (escort > 0) { r.SpawnAt(EnemyKind.Walker, false, CrossX - 34, CrossZ + 6); for (int k = 0; k < 3; k++) r.SpawnAt(EnemyKind.Drone, false, CrossX - 30 - k * 4, CrossZ - 6); }
                    float hp0 = cpt.MaxHp;
                    var o = QaOpRun.Play(r, st, seed, cap, rr => !cpt.Alive);
                    o.Put("level", level).Put("captainHp", hp0).Put("captainAlive", cpt.Alive).Put("captainHpLeftShare", (float)Math.Round(Math.Max(0, cpt.Hp) / hp0, 3)).Put("escort", escort);
                    QaOpRun.Save($"captain-L{level}{(escort > 0 ? "-escort" : "")}", $"{QaOpRun.Name(st)}-{seed}.json", o);
                    sb.AppendLine(QaJson.Write(o));
                }
            Assert.Pass(sb.ToString());
        }

        // The Uplink Juggernaut: wave 4 cleared, the terminal activated (god while staging), then real armour from the landing call.
        [Test, Explicit]
        public void Jugg()
        {
            int level = Env("PT_LEVEL", 1), cap = Env("PT_CAP", 240); var sb = new StringBuilder();
            foreach (var st in StylesEnv("camper,kiter,ace"))
                foreach (int seed in Seeds())
                {
                    var r = Stage(level, seed, QaOpRun.LoadoutFor(st, seed, level));
                    r.Dev.God = false; var m = r.Mechs[0]; m.Armor = m.MaxArmor;
                    Enemy boss = null;
                    var o = QaOpRun.Play(r, st, seed, cap, rr =>
                    {
                        if (boss == null) foreach (var e in rr.Enemies) if (e.Kind == EnemyKind.Boss) boss = e;
                        return rr.Phase == ExtractPhase.Charge || rr.Phase == ExtractPhase.Choose || (boss != null && !boss.Alive);
                    });
                    o.Put("level", level).Put("bossFound", boss != null);
                    if (boss != null) o.Put("bossHpLeftShare", (float)Math.Round(Math.Max(0, boss.Hp) / boss.MaxHp, 3)).Put("bossPhase", boss.Phase);
                    QaOpRun.Save($"jugg-L{level}", $"{QaOpRun.Name(st)}-{seed}.json", o);
                    sb.AppendLine(QaJson.Write(o));
                }
            Assert.Pass(sb.ToString());
        }

        // Op 2 steps, real armour, one style list, seeds; PT_STEP convoy|strike|uplink.
        [Test, Explicit]
        public void Op2Step()
        {
            string step = (Environment.GetEnvironmentVariable("PT_STEP") ?? "convoy"); var sb = new StringBuilder();
            float cap = float.Parse(Environment.GetEnvironmentVariable("PT_CAP") ?? "900");
            foreach (var st in StylesEnv("camper,kiter,ace"))
                foreach (int seed in Seeds())
                {
                    var r = new Raid(QaOpRun.Op2(step), seed, 1, true, HlTune.Seed, null, new[] { QaOpRun.LoadoutFor(st, seed, 2) });
                    var o = QaOpRun.Play(r, st, seed, cap);
                    QaOpRun.Save("op2-" + step, $"{QaOpRun.Name(st)}-{seed}.json", o);
                    sb.AppendLine(QaJson.Write(o));
                }
            Assert.Pass(sb.ToString());
        }

        static PilotInput Idle(Mech m, bool use = false)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            var p = PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, 0);
            return use ? p.WithUse(true) : p;
        }

        public static Raid Stage(int level, int seed, Loadout lo)
        {
            var r = new Raid(seed, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { lo }, level);
            r.Dev.God = true;
            r.DevSpliceRelays(); r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            r.Step(new[] { Idle(r.Mechs[0]) }); r.Events.Clear();
            r.DevTeleport(r.Mechs[0], r.ExtractX, r.ExtractZ);
            for (int t = 0; t < 240 && r.Phase == ExtractPhase.Approach; t++) { r.Step(new[] { Idle(r.Mechs[0], true) }); r.Events.Clear(); }
            return r;
        }

        // Open item (a): does a lone walker (or the Juggernaut) back away from a still mech before its sprint (hurl)? A god mech stands still, never fires;
        // a 0.25 s trace of the distance and the state, and the time of the first sprint tell, ram tell and hit.
        [Test, Explicit]
        public void Backoff()
        {
            var sb = new StringBuilder();
            foreach (bool camp in new[] { true, false })
                foreach (float d0 in new[] { 15f, 25f, 35f, 50f })
                {
                    var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
                    r.WavesOn = false; QaOpRun.Put(r, CrossX, CrossZ); var m = r.Mechs[0]; m.Armor = m.MaxArmor = 1e5f; float took = 0; int hits = 0;
                    var w = r.SpawnAt(EnemyKind.Walker, false, CrossX - d0, CrossZ);
                    var tr = new StringBuilder(); float maxD = 0, firstSprint = -1, firstRam = -1, firstHit = -1, minD = 999; float dAtLand = -1; float maxBefore = 0;
                    for (int t = 0; t < 25 * 60; t++)
                    {
                        if (!camp) { m.CampN = 0; m.CampT = 0; }
                        r.Step(new[] { Idle(m) });
                        float d = (float)Math.Sqrt((w.X - m.X) * (w.X - m.X) + (w.Z - m.Z) * (w.Z - m.Z));
                        if (!w.Dropping && dAtLand < 0) dAtLand = d;
                        foreach (var e in r.Events)
                        {
                            if (e.Type == HlEv.WalkerSprintTell && firstSprint < 0) firstSprint = r.Clock;
                            if (e.Type == HlEv.WalkerTell && firstRam < 0) firstRam = r.Clock;
                            if (e.Type == HlEv.MechHit) { if (firstHit < 0) firstHit = r.Clock; took += e.V; hits++; }
                        }
                        r.Events.Clear();
                        if (!w.Dropping) { maxD = Math.Max(maxD, d); minD = Math.Min(minD, d); if (firstSprint < 0 && firstRam < 0) maxBefore = Math.Max(maxBefore, d); }
                        if (t % 30 == 0) tr.Append($" {r.Clock:0.0}:{d:0.0}{w.State.ToString()[0]}{(m.Camping ? "c" : "")}");
                    }
                    sb.AppendLine($"walker camp={camp} d0={d0}: landed at {dAtLand:0.0} m; max dist before first sprint/ram {maxBefore:0.0} (backed off {Math.Max(0, maxBefore - dAtLand):0.0} m); first sprint tell {firstSprint:0.0} s, first ram tell {firstRam:0.0} s, first hit {firstHit:0.0} s; min {minD:0.0}; in 25 s: {hits} hits, {took:0} armour");
                    sb.AppendLine("  trace (s:dist state, c=camping):" + tr);
                }
            // the Juggernaut: the mech stands still at the terminal, or 35 m off it, from the landing
            foreach (float off in new[] { 0f, 35f })
                foreach (int lvl in new[] { 1, 3 })
                {
                    var r = Stage(lvl, HlTune.Seed, Loadout.Starter()); var m = r.Mechs[0]; r.Dev.God = false; m.Armor = m.MaxArmor = 1e5f; float took = 0; int nh = 0; var byB = new float[8];
                    if (off > 0) r.DevTeleport(m, r.ExtractX + off, r.ExtractZ);
                    Enemy b = null; float dLand = -1, maxBefore = 0, firstHurl = -1, firstHit = -1, firstCall = -1, landT = -1; var tr = new StringBuilder(); int hurls = 0, calls = 0; float tooCloseT = 0;
                    for (int t = 0; t < 40 * 60; t++)
                    {
                        r.Step(new[] { Idle(m) });
                        if (b == null) foreach (var e in r.Enemies) if (e.Kind == EnemyKind.Boss) b = e;
                        foreach (var e in r.Events)
                        {
                            if (e.Type == HlEv.BossHurlTell && e.B >= 0) { hurls++; if (firstHurl < 0) firstHurl = r.Clock; }
                            if (e.Type == HlEv.BossCall) { calls++; if (firstCall < 0) firstCall = r.Clock; }
                            if (e.Type == HlEv.MechHit && b != null && !b.Dropping) { if (firstHit < 0) firstHit = r.Clock; took += e.V; nh++; byB[Math.Max(0, Math.Min(7, e.B))] += e.V; }
                        }
                        r.Events.Clear();
                        if (b == null || b.Dropping) continue;
                        float d = (float)Math.Sqrt((b.X - m.X) * (b.X - m.X) + (b.Z - m.Z) * (b.Z - m.Z));
                        if (dLand < 0) { dLand = d; landT = r.Clock; }
                        if (firstHurl < 0) maxBefore = Math.Max(maxBefore, d);
                        if (t % 30 == 0) tr.Append($" {r.Clock - landT:0.0}:{d:0}{b.State.ToString()[0]}");
                    }
                    sb.AppendLine($"juggernaut L{lvl} mech {off} m off the terminal: landed {dLand:0.0} m away; max dist before first hurl {maxBefore:0.0} (backed off {Math.Max(0, maxBefore - dLand):0.0} m); first hurl tell {(firstHurl < 0 ? -1 : firstHurl - landT):0.0} s after landing; hurls {hurls}, calls {calls} (first {(firstCall < 0 ? -1 : firstCall - landT):0.0} s); first hit {(firstHit < 0 ? -1 : firstHit - landT):0.0} s; after landing: {nh} hits, {took:0} armour (ranged {byB[0]:0}, melee {byB[1]:0}, quake/collapse {byB[2]:0}, drop {byB[3]:0})");
                    sb.AppendLine("  trace (s since landing:dist state):" + tr);
                }
            QaOpRun.Save("backoff", "backoff.txt", sb.ToString());
            Assert.Pass(sb.ToString());
        }
    }
}
