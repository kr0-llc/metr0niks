using System;
using System.Collections.Generic;
using System.Text;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests.QA
{
    // Undercity polish round P1 step 1 (2026-11-30, BOARD.md): attribute before tuning. Op 1's Uplink raid (the plain Undercity Uplink at alert 1,
    // the starter kit, the op's Crackdown meter PT_CRACK, default 0 as after First Light), three seeds (PT_SEEDS, default 4,5,6), a strafing
    // pilot (QaOpPilot Kiter: the HlAutopilot route with the QaMover strafe) until extraction or PT_CAP s (default 900). Survive-and-count
    // (PT_SURVIVE, default 1; 0 stops at death): the armour is refilled every tick so the pilot reaches the splices, the hack and the boss, and
    // every hit is still counted, split by phase (pre-splice, after each splice, the road and the hack, the boss and after).
    // Logs armour lost by source group (wave 1 roster, a later wave roster, response, approach trickle, relay guard, other guard, patrol,
    // vault squad, pack call, boss) and each engaged riot drone's height over its target's floor (sampled every 0.5 s, and at every wind-up
    // tell). Engaged: alive, landed, within 1.2 x DroneRange of the mech on the floor plan. A probe: it never fails on numbers; the table goes
    // to the test output and to PT_OUT/uplink-damage/<seed>.json. Run: npm run simtest -- --class QaUplinkDamageProbe.
    [Category("Nightly")]
    public class QaUplinkDamageProbe
    {
        static int[] Seeds()
        {
            var s = Environment.GetEnvironmentVariable("PT_SEEDS") ?? "4,5,6";
            var l = new List<int>(); foreach (var p in s.Split(',')) if (int.TryParse(p.Trim(), out int v)) l.Add(v); return l.ToArray();
        }
        static int Env(string k, int d) => int.TryParse(Environment.GetEnvironmentVariable(k), out int v) ? v : d;

        /// <summary>The source group an enemy belongs to; `wave` is the raid's wave when it was first seen.</summary>
        public static string Group(Enemy e, int wave)
        {
            if (e == null) return "unknown";
            if (e.Kind == EnemyKind.Boss || e.Kind == EnemyKind.Part) return "boss";
            if (e.Vault >= 0) return "vault squad";
            if (e.Crack) return "patrol";
            if (e.Relay) return e.Site >= 0 ? "relay guard" : "response";
            if (e.RespOf >= 0) return "response";
            if (e.Site >= 0) return "guard";
            if (e.PackOf > 0) return "pack call";
            if (e.Trickle) return "approach trickle";
            if (e.Kind == EnemyKind.Sniper) return "sniper";
            return wave <= 1 ? "wave 1 roster" : "wave " + wave + " roster";
        }

        sealed class Run
        {
            public readonly Dictionary<int, string> GroupOf = new Dictionary<int, string>();
            public readonly Dictionary<string, float> By = new Dictionary<string, float>();
            public readonly List<float> Engaged = new List<float>(), AtTell = new List<float>();
            public readonly Dictionary<string, int> HighBy = new Dictionary<string, int>(), HighWhy = new Dictionary<string, int>();
            public float Total;
            public readonly Dictionary<string, Dictionary<string, float>> Ph = new Dictionary<string, Dictionary<string, float>>();
            public readonly Dictionary<string, float> PhT = new Dictionary<string, float>();
            public readonly List<string> PhOrder = new List<string>();
        }

        static readonly string[] PhaseNames = { "pre-splice", "after splice 1", "after splice 2", "after splice 3 (road)", "hack", "boss", "charge", "choose", "waves" };
        /// <summary>The raid's phase for the table: before the first splice, after each splice, at the terminal (the mech within 20 m of it with
        /// every relay spliced), the boss, and the charge and choose phases after it.</summary>
        static string PhaseOf(Raid r)
        {
            switch (r.Phase)
            {
                case ExtractPhase.Boss: return "boss";
                case ExtractPhase.Charge: return "charge";
                case ExtractPhase.Choose: return "choose";
                case ExtractPhase.Waves: return "waves";
            }
            int n = r.RelaysSpliced;
            if (n == 0) return "pre-splice";
            if (n < r.RelaysPlaced) return "after splice " + n;
            var m = r.Mechs[0]; float dx = m.X - r.ExtractX, dz = m.Z - r.ExtractZ;
            return dx * dx + dz * dz < 20f * 20f ? "hack" : "after splice 3 (road)";
        }

        static void Seen(Raid r, Run run)
        {
            foreach (var e in r.Enemies) if (!run.GroupOf.ContainsKey(e.Id)) run.GroupOf[e.Id] = Group(e, Math.Max(1, r.Wave));
        }

        // The enemy a MechHit came from: a ranged hit (B 0) from the nearest pre-step orb or lob; anything else from the nearest pre-step
        // enemy on the floor plan (the boss weighted closer, as QaHitAttrib does).
        static int Source(HlEvent ev, Mech m, List<(float x, float y, float z, int from)> shots, List<(int id, float x, float z, bool boss)> near)
        {
            if (ev.B == 0)
            {
                float bd = 64f; int best = -1;
                foreach (var s in shots) { float d = (s.x - ev.X) * (s.x - ev.X) + (s.y - ev.Y) * (s.y - ev.Y) + (s.z - ev.Z) * (s.z - ev.Z); if (d < bd) { bd = d; best = s.from; } }
                if (best >= 0) return best;
            }
            float nd = 1e9f; int ne = -1;
            foreach (var t in near) { float d = (t.x - m.X) * (t.x - m.X) + (t.z - m.Z) * (t.z - m.Z); if (t.boss) d *= 0.25f; if (d < nd) { nd = d; ne = t.id; } }
            return ne;
        }

        static string Stats(List<float> v)
        {
            if (v.Count == 0) return "n 0";
            var s = new List<float>(v); s.Sort();
            float sum = 0; int over = 0, over16 = 0; foreach (var x in s) { sum += x; if (x > 12f) over++; if (x > 16f) over16++; }
            return $"n {s.Count}, mean {sum / s.Count:0.0}, p50 {s[s.Count / 2]:0.0}, p90 {s[Math.Min(s.Count - 1, s.Count * 9 / 10)]:0.0}, max {s[s.Count - 1]:0.0}, over 12 m {100f * over / s.Count:0}%, over 16 m {100f * over16 / s.Count:0}%";
        }

        [Test]
        public void Op1Uplink_DamageBySource_AndDroneHeights()
        {
            int cap = Env("PT_CAP", 900), crack = Env("PT_CRACK", 0); bool survive = Env("PT_SURVIVE", 1) != 0; int trace = Env("PT_TRACE", 0);
            var sb = new StringBuilder();
            var allBy = new Dictionary<string, float>(); float allTotal = 0; var allPh = new Dictionary<string, Dictionary<string, float>>(); var allPhT = new Dictionary<string, float>(); var allEng = new List<float>(); var allTell = new List<float>();
            foreach (int seed in Seeds())
            {
                var rules = crack > 0 ? RulesProfile.Default.With(q => q.CrackStart = crack) : null;
                var r = new Raid(RaidSpec.Uplink(1), seed, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, null, rules);
                var pilot = new QaOpPilot(0, seed, QaStyle.Kiter);
                var run = new Run();
                var inp = new PilotInput[1]; int end = r.Tick + cap * FixedClock.Hz;
                var shots = new List<(float, float, float, int)>(); var near = new List<(int, float, float, bool)>();
                float range = r.Move.DroneRange * 1.2f;
                string exc = null;
                try
                {
                    while (r.State == RaidState.Playing && r.Tick < end && !r.Mechs[0].Dead)
                    {
                        inp[0] = pilot.Next(r);
                        Seen(r, run);
                        shots.Clear(); near.Clear();
                        foreach (var o in r.Orbs) shots.Add((o.X, o.Y, o.Z, o.From));
                        foreach (var l in r.Lobs) shots.Add((l.X, l.Y, l.Z, l.From));
                        foreach (var e in r.Enemies) if (e.Alive) near.Add((e.Id, e.X, e.Z, e.Kind == EnemyKind.Boss));
                        r.Step(inp);
                        Seen(r, run);
                        var m = r.Mechs[0];
                        float mf = r.FloorAt(m.X, m.Z, HlTune.MechRadius, m.Y);
                        string ph = PhaseOf(r);
                        run.PhT.TryGetValue(ph, out float pt); run.PhT[ph] = pt + FixedClock.Dt;
                        if (!run.PhOrder.Contains(ph)) run.PhOrder.Add(ph);
                        foreach (var ev in r.Events)
                        {
                            if (ev.Type == HlEv.MechHit && ev.A == 0)
                            {
                                int src = Source(ev, m, shots, near);
                                string g = src >= 0 && run.GroupOf.TryGetValue(src, out var gg) ? gg : "unknown";
                                run.By.TryGetValue(g, out float v); run.By[g] = v + ev.V; run.Total += ev.V;
                                if (!run.Ph.TryGetValue(ph, out var pd)) run.Ph[ph] = pd = new Dictionary<string, float>();
                                pd.TryGetValue(g, out float pv); pd[g] = pv + ev.V;
                            }
                            else if (ev.Type == HlEv.DroneTell)
                            {
                                foreach (var e in r.Enemies) if (e.Id == ev.A) { run.AtTell.Add(e.Y - mf); break; }
                            }
                        }
                        if (r.Tick % 30 == 0)
                            foreach (var e in r.Enemies)
                            {
                                if (!e.Alive || e.Dropping || e.Kind != EnemyKind.Drone) continue;
                                float dx = e.X - m.X, dz = e.Z - m.Z;
                                if (dx * dx + dz * dz > range * range) continue;
                                run.Engaged.Add(e.Y - mf);
                                if (e.Y - mf > 12f)
                                {
                                    string g = run.GroupOf.TryGetValue(e.Id, out var gg) ? gg : "unknown"; run.HighBy.TryGetValue(g, out int c); run.HighBy[g] = c + 1;
                                    string why = e.Site >= 0 && !e.Alerted ? "at its post" : r.FloorAt(e.X, e.Z, 1f, e.Y) + 4f > mf + 12f ? "over a high roof" : e.Sq == 1 || e.Sq == 2 ? "in cover" : e.Wind > 0 ? "winding up" : m.Y - mf > 1f ? "mech airborne" : "coming down";
                                    run.HighWhy.TryGetValue(why, out int w); run.HighWhy[why] = w + 1;
                                }
                            }
                        r.Events.Clear();
                        if (trace > 0 && r.Tick % (trace * FixedClock.Hz) == 0)
                        {   // PT_TRACE n: every n s, where the pilot is and what is alive near it
                            var tl = new StringBuilder($"  t {r.Clock:0} at {m.X:0},{m.Y:0},{m.Z:0} phase {PhaseOf(r)}:");
                            foreach (var e in r.Enemies) if (e.Alive) { float d = (float)Math.Sqrt((e.X - m.X) * (e.X - m.X) + (e.Z - m.Z) * (e.Z - m.Z)); if (d < 120f) tl.Append($" {e.Kind}#{e.Id}[{(run.GroupOf.TryGetValue(e.Id, out var tg) ? tg : "?")}]@{d:0}{(e.Marked ? "m" : "")}"); }
                            sb.AppendLine(tl.ToString());
                        }
                        if (survive && !m.Dead && m.Armor < m.MaxArmor) m.Armor = m.MaxArmor;   // survive-and-count: armour back to full each tick, every hit still counted
                    }
                }
                catch (Exception e) { exc = e.GetType().Name + ": " + e.Message; }
                var mm = r.Mechs[0];
                string outcome = r.State == RaidState.Extracted ? "extracted" : mm.Dead ? "dead" : r.State == RaidState.Lost ? "lost" : "timeout";
                sb.AppendLine($"seed {seed}: {outcome} at {r.Clock:0} s, phase {r.Phase}, relays {r.RelaysSpliced}/{r.RelaysPlaced}, armour left {Math.Max(0, mm.Armor):0}/{mm.MaxArmor:0}, crackdown tier {r.CrackdownTier}{(exc != null ? ", exception " + exc : "")}");
                sb.AppendLine("  lost " + run.Total.ToString("0") + ": " + Split(run.By, run.Total));
                foreach (var ph in run.PhOrder)
                {
                    run.Ph.TryGetValue(ph, out var pd); pd = pd ?? new Dictionary<string, float>(); float pt = 0; foreach (var v in pd.Values) pt += v;
                    sb.AppendLine($"    {ph} ({run.PhT[ph]:0} s): lost {pt:0} ({(run.PhT[ph] > 0 ? pt / run.PhT[ph] * 60f : 0):0}/min): {Split(pd, pt)}");
                    if (!allPh.TryGetValue(ph, out var ad)) allPh[ph] = ad = new Dictionary<string, float>();
                    foreach (var kv in pd) { ad.TryGetValue(kv.Key, out float av); ad[kv.Key] = av + kv.Value; }
                    allPhT.TryGetValue(ph, out float at); allPhT[ph] = at + run.PhT[ph];
                }
                sb.AppendLine("  engaged drone height over the mech's floor: " + Stats(run.Engaged));
                sb.AppendLine("  ... at each wind-up tell: " + Stats(run.AtTell));
                var hb = new StringBuilder(); foreach (var kv in run.HighBy) hb.Append($"{kv.Key} {kv.Value}, ");
                sb.AppendLine("  samples over 12 m by group: " + (hb.Length > 0 ? hb.ToString(0, hb.Length - 2) : "none"));
                var hw = new StringBuilder(); foreach (var kv in run.HighWhy) hw.Append($"{kv.Key} {kv.Value}, ");
                sb.AppendLine("  ... and why: " + (hw.Length > 0 ? hw.ToString(0, hw.Length - 2) : "none"));
                foreach (var kv in run.By) { allBy.TryGetValue(kv.Key, out float v); allBy[kv.Key] = v + kv.Value; }
                allTotal += run.Total; allEng.AddRange(run.Engaged); allTell.AddRange(run.AtTell);
            }
            sb.AppendLine($"all seeds{(survive ? " (survive-and-count: armour refilled every tick)" : "")}: lost {allTotal:0}: {Split(allBy, allTotal)}");
            foreach (var ph in PhaseNames)
            {
                if (!allPhT.ContainsKey(ph)) continue; allPh.TryGetValue(ph, out var ad); ad = ad ?? new Dictionary<string, float>(); float t = 0; foreach (var v in ad.Values) t += v;
                sb.AppendLine($"  {ph} ({allPhT[ph]:0} s): lost {t:0} ({(allPhT[ph] > 0 ? t / allPhT[ph] * 60f : 0):0}/min): {Split(ad, t)}");
            }
            sb.AppendLine("  engaged drone height: " + Stats(allEng));
            sb.AppendLine("  at tell: " + Stats(allTell));
            QaOpRun.Save("uplink-damage", "probe.txt", sb.ToString());
            TestContext.Out.WriteLine(sb.ToString());
            Assert.Pass(sb.ToString());
        }

        static string Split(Dictionary<string, float> by, float total)
        {
            var l = new List<KeyValuePair<string, float>>(by); l.Sort((a, b) => b.Value.CompareTo(a.Value));
            var s = new StringBuilder();
            foreach (var kv in l) s.Append($"{kv.Key} {kv.Value:0} ({(total > 0 ? 100f * kv.Value / total : 0):0}%), ");
            return s.Length > 0 ? s.ToString(0, s.Length - 2) : "none";
        }
    }
}
