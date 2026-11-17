using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Tests.QA
{
    // Watches one raid, tick by tick, through its public state and event list only (no Sim edits), and turns it into the
    // numbers a QA reader agent needs. Call Before(raid, inputs) ahead of Step and After(raid, inputs) behind it;
    // the runner clears raid.Events after After.
    public sealed class QaRecorder
    {
        const int PendingLimit = 30;                      // ticks an input may wait for any response before it counts as unanswered
        static readonly float Dt = FixedClock.Dt;

        readonly Dictionary<int, Enemy> enemies = new Dictionary<int, Enemy>();
        readonly int[] evCount = new int[Enum.GetValues(typeof(HlEv)).Length + 1];
        readonly byte[] prevButtons;
        readonly int[,] pending;                          // [mech, 0 heavy / 1 dash / 2 jet] -> tick of the press, or -1
        readonly int[] answered = new int[3], unanswered = new int[3], delaySum = new int[3], delayMax = new int[3];
        public readonly int Players;

        // contact and quiet
        int firstContactTick = -1, lastContactTick, longestQuiet, curQuietEnemies, longestQuietEnemies;
        // damage
        readonly float[] takenBy = new float[4]; float dealt;
        // kills
        int killsDrone, killsWalker, deaths;
        readonly Dictionary<string, int> killsByWeapon = new Dictionary<string, int>(), killsByGrade = new Dictionary<string, int>();
        // scrap, pods, bandwidth, powers
        int scrapDropped, scrapCollected, podMarkers, podsTaken, podsStolen, podsGone, heatLockouts, heavyDenied;
        float scrapFromKills, bwBefore, bwEarned, bwSpent; int ticksAtCap, wasteEvents;
        readonly int[] powerCast = new int[3], powerDeniedNoBw = new int[3], powerDeniedNoPillar = new int[3];
        int peakCombo = 1, chooseByTimer = -1, extractPressed;
        // waves, density, feedback
        readonly List<JObj> waves = new List<JObj>(); int waveStartTick = -1, curWave;
        int maxEventsInTick, ticksWith8Plus, fireHeldLocked, totalEvents, shotsFired;
        readonly List<int> deathTicks = new List<int>();
        // End-state dump (2026-11-16, the coop 3 timeout): the last 20 events that are not shot noise, as text, for a run that does not end.
        readonly List<string> lastEvents = new List<string>();

        public QaRecorder(int players)
        {
            Players = players; prevButtons = new byte[players]; pending = new int[players, 3];
            for (int i = 0; i < players; i++) for (int k = 0; k < 3; k++) pending[i, k] = -1;
        }

        // Per-pilot meters (GDD-D79): the team's total, so earned and final read as before in a pair.
        static float TeamBw(Raid r) { float t = 0; foreach (var m in r.Mechs) t += m.Bw.Value; return t; }

        public void Before(Raid r, PilotInput[] inputs)
        {
            foreach (var e in r.Enemies) if (!enemies.ContainsKey(e.Id)) enemies[e.Id] = e;
            bwBefore = TeamBw(r);
            for (int i = 0; i < Players && i < inputs.Length; i++)
            {
                byte rise = (byte)(inputs[i].Buttons & ~prevButtons[i]); prevButtons[i] = inputs[i].Buttons;
                if (r.Mechs[i].Dead) continue;
                if ((rise & PilotInput.Heavy) != 0) pending[i, 0] = r.Tick;
                if ((rise & PilotInput.Dash) != 0) pending[i, 1] = r.Tick;
                if ((rise & PilotInput.Jet) != 0) pending[i, 2] = r.Tick;
                if (inputs[i].Has(PilotInput.Fire) && r.Mechs[i].Over > 0) fireHeldLocked++;
                if (inputs[i].Has(PilotInput.Extract) && r.Choosing) extractPressed++;
            }
        }

        public void After(Raid r, PilotInput[] inputs)
        {
            int tick = r.Tick, n = r.Events.Count; totalEvents += n;
            if (n > maxEventsInTick) maxEventsInTick = n;
            if (n >= 8) ticksWith8Plus++;
            float bw = TeamBw(r);
            if (bw > bwBefore) bwEarned += bw - bwBefore;
            if (bw >= HlTune.BandwidthMax - 0.01f) ticksAtCap++;
            bool capBefore = bwBefore >= HlTune.BandwidthMax - 0.01f, credit = false, contact = false;
            foreach (var e in r.Events)
            {
                evCount[(int)e.Type]++;
                if (e.Type != HlEv.Shot && e.Type != HlEv.EnemyHit && e.Type != HlEv.EnemyShot && e.Type != HlEv.DroneTell && e.Type != HlEv.ChunkDamaged && e.Type != HlEv.ChunkStage && e.Type != HlEv.ScrapCollected && e.Type != HlEv.Still)
                { lastEvents.Add($"t{tick} {e.Type} a{e.A} b{e.B} ({e.X:0},{e.Y:0},{e.Z:0}) v{e.V:0.##}"); if (lastEvents.Count > 20) lastEvents.RemoveAt(0); }
                switch (e.Type)
                {
                    case HlEv.Shot: shotsFired++; break;
                    case HlEv.EnemyHit: dealt += e.V; contact = true; break;
                    case HlEv.MechHit: takenBy[Math.Max(0, Math.Min(3, e.B))] += e.V; contact = true; break;
                    case HlEv.MechDead: deaths++; deathTicks.Add(tick); break;
                    case HlEv.EnemyKilled:
                        credit = true; scrapFromKills += e.V;
                        if (e.B == (int)EnemyKind.Drone) killsDrone++; else killsWalker++;
                        Bump(killsByGrade, e.G == Grade.None ? "none" : e.G.ToString().ToLowerInvariant());
                        Bump(killsByWeapon, WeaponName(r, e.A));
                        break;
                    case HlEv.Heavy: if (e.G == Grade.Perfect) credit = true; break;
                    case HlEv.ChunkBroken: credit = true; break;
                    case HlEv.Combo: if (e.B > peakCombo) peakCombo = e.B; break;
                    case HlEv.Overheat: heatLockouts++; break;
                    case HlEv.HeavyDenied: heavyDenied++; Answer(e.A, 0, tick); break;
                    case HlEv.RingStart: Answer(e.A, 0, tick); break;
                    case HlEv.BeamOn: Answer(e.A, 0, tick); break;   // the plasma cutter answers a heavy press with its beam, not a ring (QA pass 2026-11-03)
                    case HlEv.Dash: Answer(e.A, 1, tick); break;
                    case HlEv.Jet: Answer(e.A, 2, tick); break;
                    case HlEv.ScrapDropped: scrapDropped += e.A; break;
                    case HlEv.ScrapCollected: scrapCollected++; break;
                    case HlEv.PodMarker: podMarkers++; break;
                    case HlEv.PodTaken: if (e.V >= 0) podsTaken++; else podsStolen++; break;
                    case HlEv.PodGone: podsGone++; break;
                    case HlEv.PowerCast: powerCast[Math.Min(2, e.B)]++; bwSpent += e.V; break;
                    case HlEv.PowerDenied: if (e.V < 0.5f) powerDeniedNoBw[Math.Min(2, e.B)]++; else powerDeniedNoPillar[Math.Min(2, e.B)]++; break;
                    case HlEv.WaveStart: curWave = e.A; waveStartTick = tick; break;
                    case HlEv.WaveCleared:
                        waves.Add(new JObj().Put("wave", e.A).Put("startSec", waveStartTick * Dt).Put("durationSec", (tick - waveStartTick) * Dt).Put("cleared", true));
                        waveStartTick = -1; break;
                    case HlEv.ChooseEnd: if (e.A == 1) chooseByTimer = extractPressed == 0 ? 1 : 0; break;
                }
            }
            if (capBefore && credit) wasteEvents++;
            // contact, quiet gaps
            if (contact)
            {
                if (firstContactTick < 0) firstContactTick = tick;
                lastContactTick = tick; curQuietEnemies = 0;
            }
            else
            {
                longestQuiet = Math.Max(longestQuiet, tick - lastContactTick);
                if (r.Enemies.Count > 0 && !r.Choosing) { curQuietEnemies++; longestQuietEnemies = Math.Max(longestQuietEnemies, curQuietEnemies); }
                else curQuietEnemies = 0;
            }
            // inputs with no response in 30 ticks
            for (int i = 0; i < Players; i++)
                for (int k = 0; k < 3; k++)
                    if (pending[i, k] >= 0 && tick - pending[i, k] > PendingLimit) { pending[i, k] = -1; unanswered[k]++; }
        }

        void Answer(int mech, int kind, int tick)
        {
            if (mech < 0 || mech >= Players || pending[mech, kind] < 0) return;
            int d = tick - pending[mech, kind]; pending[mech, kind] = -1;
            answered[kind]++; delaySum[kind] += d; if (d > delayMax[kind]) delayMax[kind] = d;
        }

        static void Bump(Dictionary<string, int> d, string k) { d.TryGetValue(k, out int v); d[k] = v + 1; }

        // The enemy object outlives its removal from the raid's list; the recorder holds it from the tick before it died.
        string WeaponName(Raid r, int enemyId)
        {
            if (!enemies.TryGetValue(enemyId, out var en)) return "unknown";
            int m = Math.Max(0, Math.Min(en.LastBy, r.Mechs.Count - 1));
            switch (en.LastKind)
            {
                case HitKind.Heavy: return r.Mechs[m].Stats.Heavy == HeavyKind.Buster ? "buster" : "pile";
                case HitKind.Collapse: return "collapse";
                case HitKind.Impact: return "knock";
                default: return r.Mechs[m].Stats.Gun == GunKind.Shotgun ? "shotgun" : "minigun";
            }
        }

        static JObj Map(Dictionary<string, int> d)
        {
            var o = new JObj(); var keys = new List<string>(d.Keys); keys.Sort(StringComparer.Ordinal);
            foreach (var k in keys) o.Put(k, d[k]);
            return o;
        }

        // Where every pilot stands when the run ends (outcome timeout most of all): alive or dead, distance to the uplink terminal, its height off the terminal's floor,
        // whether it is in reach of the terminal or in the zone, plus the wave, the extraction phase and the last events.
        static JObj EndState(Raid r)
        {
            var pilots = new List<object>();
            foreach (var m in r.Mechs)
            {
                float dx = m.X - r.ExtractX, dz = m.Z - r.ExtractZ;
                pilots.Add(new JObj().Put("idx", m.Idx).Put("dead", m.Dead).Put("armour", m.Armor).Put("grounded", m.Grounded)
                    .Put("distToTerminal", (float)Math.Sqrt(dx * dx + dz * dz)).Put("dyToTerminal", m.Y - r.ExtractY)
                    .Put("inReach", r.InReach(m)).Put("inZone", r.InZone(m)).Put("activateHold", m.ActivateT)
                    .Put("x", m.X).Put("y", m.Y).Put("z", m.Z));
            }
            return new JObj().Put("tick", r.Tick).Put("wave", r.Wave).Put("phase", r.Phase.ToString()).Put("choosing", r.Choosing).Put("queue", r.Queue.Count)
                .Put("enemiesAlive", r.Enemies.FindAll(e => e.Alive).Count).Put("pilots", pilots);
        }

        public JObj Finish(Raid r, float wallMs)
        {
            float secs = r.Tick * Dt, mins = Math.Max(1f / 60f, secs / 60f);
            var total = new WaveStats();
            for (int p = 0; p < Players; p++)
            {
                var t = r.Stats.Total(p);
                total.Perfect += t.Perfect; total.Good += t.Good; total.Miss += t.Miss; total.Chunks += t.Chunks; total.Spans += t.Spans;
                total.KillsLight += t.KillsLight; total.KillsHeavy += t.KillsHeavy; total.KillsCollapse += t.KillsCollapse; total.KillsKnock += t.KillsKnock;
                total.ScrapKills += t.ScrapKills; total.ScrapCollapse += t.ScrapCollapse; total.ScrapContract += t.ScrapContract;
            }
            if (waveStartTick >= 0) waves.Add(new JObj().Put("wave", curWave).Put("startSec", waveStartTick * Dt).Put("durationSec", (r.Tick - waveStartTick) * Dt).Put("cleared", false));
            int graded = total.Perfect + total.Good + total.Miss;
            int held = 0; foreach (var m in r.Mechs) held += m.Scrap;
            var evByType = new JObj();
            foreach (HlEv t in Enum.GetValues(typeof(HlEv))) if (evCount[(int)t] > 0) evByType.Put(t.ToString(), evCount[(int)t]);
            string[] pn = { "heavy", "dash", "jet" };
            var resp = new JObj();
            for (int k = 0; k < 3; k++)
                resp.Put(pn[k] + "PressToCueTicks", new JObj().Put("answered", answered[k]).Put("unanswered", unanswered[k])
                    .Put("mean", answered[k] > 0 ? (double)delaySum[k] / answered[k] : 0.0).Put("max", delayMax[k]));
            var deathSecs = new List<float>(); foreach (var t in deathTicks) deathSecs.Add(t * Dt);
            return new JObj()
                .Put("outcome", r.State == RaidState.Extracted ? "extracted" : r.State == RaidState.Lost ? "dead" : "timeout")
                .Put("endWave", r.Wave)
                .Put("durationSec", secs).Put("wallMs", wallMs).Put("ticks", r.Tick)
                .Put("timeToFirstContactSec", firstContactTick < 0 ? (object)null : firstContactTick * Dt)
                .Put("longestQuietGapSec", longestQuiet * Dt)
                .Put("longestQuietGapWithEnemiesSec", longestQuietEnemies * Dt)
                .Put("deaths", deaths).Put("deathSecs", deathSecs)
                .Put("damageTakenBySource", new JObj().Put("shot", takenBy[0]).Put("ram", takenBy[1]).Put("collapse", takenBy[2]).Put("dropIn", takenBy[3]))
                .Put("damageTaken", takenBy[0] + takenBy[1] + takenBy[2] + takenBy[3])
                .Put("damageDealt", dealt)
                .Put("redeploys", new JObj().Put("unstuck", r.RedeployUnstuck).Put("stall", r.RedeployStall).Put("far", r.RedeployFar))
                .Put("elites", new JObj().Put("spawned", r.EliteSpawned).Put("unstuck", r.EliteUnstuck).Put("stall", r.EliteStall).Put("far", r.EliteFar))
                .Put("kills", new JObj().Put("total", killsDrone + killsWalker).Put("drone", killsDrone).Put("walker", killsWalker)
                    .Put("byWeapon", Map(killsByWeapon)).Put("byGrade", Map(killsByGrade))
                    .Put("byHitKind", new JObj().Put("light", total.KillsLight).Put("heavy", total.KillsHeavy).Put("collapse", total.KillsCollapse).Put("knock", total.KillsKnock)))
                .Put("ring", new JObj().Put("perfect", total.Perfect).Put("good", total.Good).Put("miss", total.Miss)
                    .Put("perfectRate", graded > 0 ? (object)((double)total.Perfect / graded) : null).Put("heavyDenied", heavyDenied).Put("peakCombo", peakCombo))
                .Put("scrap", new JObj().Put("dropped", scrapDropped).Put("fromKills", scrapFromKills).Put("held", held).Put("banked", r.Banked)
                    .Put("perMinute", held / mins).Put("fromKillsCredited", total.ScrapKills).Put("fromCollapse", total.ScrapCollapse).Put("fromContract", total.ScrapContract))
                .Put("pods", new JObj().Put("spawned", podMarkers).Put("taken", podsTaken).Put("stolenByEnemies", podsStolen).Put("despawnedUntaken", podsGone))
                .Put("bandwidth", new JObj().Put("earned", bwEarned).Put("spent", bwSpent).Put("secondsAtCap", ticksAtCap * Dt).Put("creditsWhileAtCap", wasteEvents).Put("final", TeamBw(r)))
                .Put("powers", new JObj()
                    .Put("blackoutCast", powerCast[1]).Put("markCast", powerCast[2])
                    .Put("blackoutDeniedNoBandwidth", powerDeniedNoBw[1]).Put("markDeniedNoBandwidth", powerDeniedNoBw[2]).Put("markDeniedNoPillar", powerDeniedNoPillar[2]))
                .Put("heatLockouts", heatLockouts).Put("chunksBroken", total.Chunks).Put("spansDropped", total.Spans)
                .Put("waves", waves)
                .Put("extractPrompt", new JObj().Put("pressedExtract", extractPressed > 0).Put("endedByTimerWithoutPress", chooseByTimer == 1))
                .Put("events", new JObj().Put("total", totalEvents).Put("perMinute", totalEvents / mins).Put("perMinuteWithoutShots", (totalEvents - shotsFired) / mins)
                    .Put("maxInOneTick", maxEventsInTick).Put("ticksWith8OrMore", ticksWith8Plus).Put("byType", evByType))
                .Put("feelTiming", new JObj().Put("tickMs", 1000f * Dt).Put("pressToCue", resp).Put("fireHeldWhileHeatLockedTicks", fireHeldLocked))
                .Put("endState", EndState(r).Put("lastEvents", lastEvents.ToArray()))
                .Put("stateHash", r.StateHash().ToString("x16"));
        }
    }
}
