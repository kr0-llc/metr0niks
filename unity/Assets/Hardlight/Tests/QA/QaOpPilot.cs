using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;

using Metr0niks.Core;

namespace Hardlight.Tests.QA
{
    // Added by the playtester (2026-11-21, op 2 and the smarter mobs). Engine-free, no Sim edits: one pilot (camper, roof camper, kiter, ace) for every
    // raid kind (Uplink, Strike, Convoy), with the objective as a place to be, and QaHitAttrib, which names the source of every MechHit.
    // QaHitAttrib: names the source of every MechHit from the raid's public state, snapshotting projectiles and enemies before each Step.
    public sealed class QaHitAttrib
    {
        struct P { public float X, Y, Z; public int From; public string Kind; }
        readonly List<P> pre = new List<P>();
        readonly Dictionary<int, string> lastLabel = new Dictionary<int, string>();
        readonly Dictionary<int, Enemy> known = new Dictionary<int, Enemy>();
        readonly List<(Enemy e, EState s, float t, float x, float z)> preE = new List<(Enemy, EState, float, float, float)>();
        public readonly Dictionary<string, float> By = new Dictionary<string, float>();
        public float Total, Telegraphed;
        public int Deaths;
        public float FirstDeathSec = -1;

        static string KindOf(Enemy e)
        {
            if (e == null) return "?";
            string k = e.Kind.ToString().ToLowerInvariant();
            if (e.Elite && e.Kind == EnemyKind.Walker) k = "captain";
            return k;
        }

        public void Before(Raid r)
        {
            pre.Clear(); preE.Clear();
            foreach (var e in r.Enemies) { known[e.Id] = e; preE.Add((e, e.State, e.T, e.X, e.Z)); }
            foreach (var o in r.Orbs) pre.Add(new P { X = o.X, Y = o.Y, Z = o.Z, From = o.From, Kind = o.Red ? "bolt" : "orb" });
            foreach (var l in r.Lobs) pre.Add(new P { X = l.X, Y = l.Y, Z = l.Z, From = l.From, Kind = l.Slab ? "hurl" : "throw" });
        }

        public void After(Raid r)
        {
            foreach (var ev in r.Events)
            {
                if (ev.Type == HlEv.MechDead) { Deaths++; if (FirstDeathSec < 0) FirstDeathSec = r.Clock; }
                if (ev.Type != HlEv.MechHit) continue;
                string lab = Label(r, ev, out bool tele);
                By.TryGetValue(lab, out float v); By[lab] = v + ev.V; Total += ev.V; if (tele) Telegraphed += ev.V;
            }
        }

        string Label(Raid r, HlEvent ev, out bool tele)
        {
            tele = true;
            var m = r.Mechs[ev.A];
            if (ev.B == 0)
            {
                float bd = 1e9f; P best = default; bool f = false;
                foreach (var p in pre) { float d = (p.X - ev.X) * (p.X - ev.X) + (p.Y - ev.Y) * (p.Y - ev.Y) + (p.Z - ev.Z) * (p.Z - ev.Z); if (d < bd) { bd = d; best = p; f = true; } }
                if (f && bd < 64f)
                {
                    known.TryGetValue(best.From, out var src);
                    if (best.Kind == "hurl") return "boss-hurl";
                    if (best.Kind == "throw") return "boss-throw";
                    if (best.Kind == "bolt") return "boss-bolt";
                    return KindOf(src) + "-orb";
                }
                foreach (var e in r.Enemies) if (e.Kind == EnemyKind.Sniper) return "sniper";
                return "ranged-other";
            }
            if (ev.B == 4) return "captain-spear";
            if (ev.B == 5) return "wall-slam";
            if (ev.B == 6) return "captain-surge";
            if (ev.B == 3) return "drop-or-blast";
            if (ev.B == 2) { foreach (var q in r.Quakes) if (known.TryGetValue(q.From, out var src) ) return KindOf(src) + "-quake"; tele = false; return "collapse-or-tick"; }
            // melee: the nearest enemy before the step, with its state
            float nd = 1e9f; Enemy ne = null; EState ns = EState.Hunt;
            foreach (var t in preE) { float d = (t.x - m.X) * (t.x - m.X) + (t.z - m.Z) * (t.z - m.Z); if (t.e.Kind == EnemyKind.Boss) d *= 0.25f; if (d < nd) { nd = d; ne = t.e; ns = t.s; } }
            foreach (var q in r.Quakes) if (known.TryGetValue(q.From, out var src) && src.Kind != EnemyKind.Boss) return KindOf(src) + "-stomp";
            if (ne == null) { tele = false; return "melee-other"; }
            string k = KindOf(ne);
            if (ne.Kind == EnemyKind.Boss) return "boss-" + ns.ToString().ToLowerInvariant();
            if (ns == EState.Stomp || ns == EState.Recover) return k + "-stomp";
            return k + "-ram";
        }

        public string KindOfId(int id) { known.TryGetValue(id, out var e); return id < 0 ? "none" : KindOf(e); }

        public JObj Report()
        {
            var by = new JObj(); foreach (var kv in By) by.Put(kv.Key, (float)Math.Round(kv.Value, 1));
            return new JObj().Put("armourLost", (float)Math.Round(Total, 1)).Put("by", by).Put("telegraphedShare", Total > 0 ? (float)Math.Round(Telegraphed / Total, 3) : 1f).Put("deaths", Deaths).Put("firstDeathSec", FirstDeathSec);
        }
    }

    // Walks to a point over the nav (the QaMover's steer, which is private there).
    public sealed class QaNavWalk
    {
        readonly Nav.Field walk = new Nav.Field(); readonly int[] one = new int[1]; int walkGoal = -1, walkTick = -1000;
        public void Steer(Raid r, Mech p, float tx0, float tz0, out float mx, out float mz)
        {
            var nav = r.Nav; int g = nav.NodeAt(tx0, p.Y, tz0);
            if (g < 0) g = nav.NodeAt(tx0, p.Y + 6, tz0);
            if (g < 0) { float ddx = tx0 - p.X, ddz = tz0 - p.Z, ll = (float)Math.Sqrt(ddx * ddx + ddz * ddz); if (ll < 0.5f) { mx = mz = 0; return; } mx = ddx / ll; mz = ddz / ll; return; }
            one[0] = g;
            if (g != walkGoal || r.Tick - walkTick > 20) { walkGoal = g; walkTick = r.Tick; nav.Flow(walk, one); }
            int n = nav.NodeAt(p.X, p.Y, p.Z), nx = n >= 0 ? nav.Downhill(walk, n) : -1, nn = nx >= 0 ? nav.Downhill(walk, nx) : -1;
            float tx = tx0, tz = tz0;
            if (nn >= 0) { tx = nav.NX[nn]; tz = nav.NZ[nn]; } else if (nx >= 0) { tx = nav.NX[nx]; tz = nav.NZ[nx]; }
            float dx = tx - p.X, dz = tz - p.Z, l = (float)Math.Sqrt(dx * dx + dz * dz);
            if (l < 0.3f) { dx = tx0 - p.X; dz = tz0 - p.Z; l = (float)Math.Sqrt(dx * dx + dz * dz); if (l < 0.5f) { mx = mz = 0; return; } }
            mx = dx / l; mz = dz / l;
        }
    }

    // What the objective wants of the pilot now, for Strike and Convoy raids (Uplink: null, the autopilot's own route).
    public struct QaGoal { public bool Has; public float X, Z, Leash; public bool Use; public bool Aim; public float Ax, Ay, Az; public bool Exact; }

    public static class QaObjective
    {
        public static QaGoal For(Raid r, Mech m, ref int stopSeen, ref float stopClock)
        {
            var g = new QaGoal();
            if (r.Spec.Kind == RaidKind.Strike) return Strike(r, m);
            if (r.Spec.Kind == RaidKind.Convoy && r.Truck != null) return Convoy(r, m, ref stopSeen, ref stopClock);
            if (r.Spec.Kind == RaidKind.Liberation) return Liberation(r, m);
            return g;
        }

        static QaGoal Strike(Raid r, Mech m)
        {
            var g = new QaGoal { Has = true, Leash = 12f };
            if (r.PickupOn) { g.X = r.PickupX; g.Z = r.PickupZ; g.Use = true; g.Exact = true; g.Leash = 3f; return g; }
            float bd = 1e9f; bool any = false;
            foreach (var s in r.Strikes)
            {
                if (s.State != StrikeSite.Open) continue;
                for (int k = 0; k < s.Legs.Count; k++)
                {
                    if (s.Chunks[k] < 0) continue;
                    var c = r.District.Chunks[s.Chunks[k]];
                    if (c.State != ChunkState.Standing && c.State != ChunkState.Creaking) continue;
                    // stand at the support's edge nearest the mech
                    float cx = Math.Max(c.MinX - 1.5f, Math.Min(c.MaxX + 2.5f, m.X)), cz = Math.Max(c.MinZ - 1.5f, Math.Min(c.MaxZ + 2.5f, m.Z));
                    float d = (cx - m.X) * (cx - m.X) + (cz - m.Z) * (cz - m.Z);
                    if (d < bd) { bd = d; g.X = cx; g.Z = cz; any = true; }
                }
            }
            if (!any)
            {   // every site planted: wait clear of the blasts, near the pickup
                var P = r.Level.Mission.Pickup; g.X = P[0] + 0.5f; g.Z = P[2] + 0.5f; g.Leash = 20f; return g;
            }
            g.Use = bd < 3.5f * 3.5f; g.Exact = true; g.Leash = 3f;
            return g;
        }

        // GDD-D208 Liberation: hold the 25 m zone while the bar fills (kite inside a leash of 0.6 R: the fill needs a pilot inside and no wave unit contesting),
        // and, GDD-D214, break the State cameras: a standing camera when the bar sits at this wave's cap and nothing is within 15 m, or once every wave has ended
        // and only cameras are left. A camera is shot from inside 28 m with a clear line: aim at its lens and fire (one hit breaks it).
        static QaGoal Liberation(Raid r, Mech m)
        {
            var g = new QaGoal { Has = true, X = r.LibX, Z = r.LibZ, Leash = Math.Max(6f, r.LibR * 0.6f) };
            if (r.Liberated) return g;
            bool wavesDone = r.LibWavesEnded >= r.Rules.Waves.Length;
            bool capped = r.LibStarted && r.LibFill >= r.LibCap - 1e-3f && r.LibNext == 0;
            if (!(wavesDone || capped) || Hostile(r, m.X, m.Z, wavesDone ? 8f : 15f)) return g;
            VaultCamera cam = null; float bd = 1e9f;
            foreach (var c in r.LibCameras) { if (c.Broken) continue; float d = (c.X - m.X) * (c.X - m.X) + (c.Z - m.Z) * (c.Z - m.Z); if (d < bd) { bd = d; cam = c; } }
            if (cam == null) return g;
            bool clear = bd < 28f * 28f && r.Los(m.X, m.Y + HlTune.EyeHeight, m.Z, cam.X, cam.Y, cam.Z);
            return new QaGoal { Has = true, X = cam.X, Z = cam.Z, Leash = clear ? 30f : 4f, Aim = clear, Ax = cam.X, Ay = cam.Y, Az = cam.Z };
        }

        static bool Hostile(Raid R, float cx, float cz, float rr) { foreach (var e in R.Enemies) if (e.Alive && !e.Dropping && (e.X - cx) * (e.X - cx) + (e.Z - cz) * (e.Z - cz) < rr * rr) return true; return false; }

        // ConvoyBot.Plan for one pilot (it is both the anchor and the point), with real movement.
        static QaGoal Convoy(Raid R, Mech m, ref int lastStop, ref float stopClock)
        {
            var g = new QaGoal { Has = true, Leash = 7f };
            var t = R.Truck; g.X = t.X - 4 * t.Dx; g.Z = t.Z - 4 * t.Dz;
            if (R.CurStop != lastStop) { lastStop = R.CurStop; stopClock = 0; }
            stopClock += FixedClock.Dt;
            int s = R.CurStop; var M = R.Level.Mission;
            if (R.BarOn && t.Arc >= R.BarArc - 45f) { var b = M.Barricade; g.X = b[0] - 10; g.Z = b[2]; g.Aim = true; g.Ax = b[0]; g.Ay = t.Y + 2f; g.Az = b[2]; g.Leash = 6f; return g; }
            if (R.ExitLit) { g.X = R.ExitX; g.Z = R.ExitZ; g.Use = true; g.Exact = true; g.Leash = 3f; return g; }
            if (s < 0) return g;
            var st = M.Stops[s];
            switch (st.Kind)
            {
                case StopKind.Depot: g.X = t.X - 3; g.Z = t.Z - 2; g.Use = true; g.Exact = true; g.Leash = 2f; break;
                case StopKind.Capture: case StopKind.RailCrossing:
                    g.X = st.Controls[0][0]; g.Z = st.Controls[0][2]; g.Leash = 8f; break;
                case StopKind.Fork: { var c = st.Controls[0]; g.X = c[0]; g.Z = c[2]; g.Exact = true; g.Leash = 2f; break; }
                case StopKind.Checkpoint: g.X = st.Controls[0][0]; g.Z = st.Controls[0][2]; g.Leash = 6f; break;   // GDD-D183: checkpoint 2's ring
                case StopKind.CraneGate: { var c = st.Controls[0]; g.X = c[0]; g.Z = c[2]; g.Use = true; g.Exact = true; g.Leash = 3f; g.Aim = true; g.Ax = M.CraneHook[0]; g.Ay = M.CraneHook[1]; g.Az = M.CraneHook[2]; break; }
                case StopKind.QuayGate: { var c = st.Controls[0]; g.X = c[0]; g.Z = c[2]; g.Use = true; g.Exact = true; g.Leash = 3f; break; }
                case StopKind.SlagSpill:
                    for (int i = 0; i < R.ValveHp.Length; i++) if (R.ValveHp[i] > 0) { g.X = M.Valves[i][0] - 8; g.Z = M.Valves[i][2]; g.Aim = true; g.Ax = M.Valves[i][0]; g.Ay = t.Y + 1.5f; g.Az = M.Valves[i][2]; g.Leash = 4f; return g; }
                    break;
            }
            return g;
        }
    }

    public enum QaStyle { Camper, RoofCamper, Kiter, Ace }

    // One pilot for every raid kind: the objective gives the place, the style gives the feet and the hands.
    public sealed class QaOpPilot : IQaPolicy
    {
        readonly int idx; readonly QaStyle style; readonly HlAutopilot ap; readonly QaMover mv; readonly OptimizerPolicy opt; readonly QaNavWalk w2 = new QaNavWalk();
        public readonly QaFlairBrain Flair;   // the ace's skills layer (QaFlair): null for the other styles
        int stopSeen = -2; float stopClock; public float RoofX, RoofZ; public bool HasRoof;
        public int SecondsHolding; public static bool NoCamp = Environment.GetEnvironmentVariable("PT_NOCAMP") == "1";
        public QaOpPilot(int idx, int seed, QaStyle style)
        {
            this.idx = idx; this.style = style; ap = new HlAutopilot(idx);
            if (style == QaStyle.Kiter || style == QaStyle.Ace) mv = new QaMover(idx, seed) { PodHunt = style == QaStyle.Ace, Engage = style == QaStyle.Ace ? 16f : 0f };
            if (style == QaStyle.Ace)
            {
                Flair = new QaFlairBrain(idx, seed);
                opt = new OptimizerPolicy(idx, true);
                if (Flair.Active) { opt.CastGate = Flair.SafeGate; opt.HeavyGate = QaFlairBrain.HeavyGate; opt.Loose = true; } else opt.CastGate = SafeToBrace;
            }
        }
        public QaMover Mover => mv;
        public static bool NoTruckFirst = Environment.GetEnvironmentVariable("PT_NOTRUCKFIRST") == "1";   // the old pilot, for a before/after

        /// <summary>The enemy on the Convoy truck: the living, landed one nearest the truck within TruckR + 6 m (a walker ramming it, a Bulwark bashing it), or null.</summary>
        public static Enemy TruckThreat(Raid r)
        {
            var t = r.Truck; if (t == null || !t.Alive) return null;
            float lim = r.Spec.Tune.TruckR + 6f, bd = lim * lim; Enemy best = null;
            foreach (var e in r.Enemies)
            {
                if (!e.Alive || e.Dropping || e.Kind == EnemyKind.Drone || e.Kind == EnemyKind.Sniper) continue;   // drones and snipers shoot from range: not on the truck
                float d2 = (e.X - t.X) * (e.X - t.X) + (e.Z - t.Z) * (e.Z - t.Z);
                if (d2 < bd) { bd = d2; best = e; }
            }
            return best;
        }

        static bool SafeToBrace(Raid r, Mech p)
        {
            foreach (var e in r.Enemies)
            {
                if (!e.Alive) continue; float dx = e.X - p.X, dz = e.Z - p.Z; float lim = e.Kind == EnemyKind.Tick ? 26f : 20f;
                if (dx * dx + dz * dz < lim * lim) return false; if (e.Kind == EnemyKind.Sniper && e.Wind > 0) return false;
            }
            foreach (var q in r.Orbs) { float dx = q.X - p.X, dz = q.Z - p.Z; if (dx * dx + dz * dz < 25f * 25f) return false; }
            return true;
        }

        public PilotInput Next(Raid r)
        {
            var p = r.Mechs[idx];
            if (NoCamp) { p.CampN = 0; p.CampT = 0; }
            if (p.Dead) return default;
            if (r.Choosing) return PilotInput.Make(0, 0, p.AimX, p.AimY, p.AimZ, PilotInput.Extract);
            var g = QaObjective.For(r, p, ref stopSeen, ref stopClock);
            // Convoy (gate re-plan Step A, 2026-11-21): the enemy hitting the truck comes first. The objective (a crane console, a valve) waits while
            // something is on the truck: go to it (inside 10 m, so a short gun reaches), aim at it and fire. Before this a pilot held the furnace
            // gate's console 37 m off and fired a 30 m shotgun at the guard walker ramming the truck until the truck died.
            var th = r.Spec.Kind == RaidKind.Convoy && !NoTruckFirst ? TruckThreat(r) : null;
            if (th != null) g = new QaGoal { Has = true, X = th.X, Z = th.Z, Leash = 10f, Aim = true, Ax = th.X, Ay = th.CentreY, Az = th.Z };
            // Convoy round 2 sweep: a hurt pilot (under 70%) fetches a landed repair pod within 50 m on its level when nothing is on the truck, as a player
            // would; the stop's field-repair pod (GDD-D195 (8)) was never taken, so the ace's armour only ever went down.
            if (th == null && r.Spec.Kind == RaidKind.Convoy && p.Armor < 0.7f * p.MaxArmor)
            {
                Pod best = null; float bd = 50f * 50f;
                foreach (var pod in r.Pods) { if (!pod.Landed || pod.Type != PodType.Repair || Math.Abs(pod.Y - p.Y) > 3f) continue; float d = (pod.X - p.X) * (pod.X - p.X) + (pod.Z - p.Z) * (pod.Z - p.Z); if (d < bd) { bd = d; best = pod; } }
                if (best != null) g = new QaGoal { Has = true, X = best.X, Z = best.Z, Leash = 1f, Exact = true };
            }
            var a = ap.Next(r);                                // the autopilot: aim, fire, and (Uplink) the route
            float gd = g.Has ? (float)Math.Sqrt((g.X - p.X) * (g.X - p.X) + (g.Z - p.Z) * (g.Z - p.Z)) : 0f;
            float fmx, fmz; byte b; QaMover.Out mo = default;
            float ax = a.AimXf, ay = a.AimYf, az = a.AimZf;
            if (style == QaStyle.Camper || style == QaStyle.RoofCamper)
            {
                b = (byte)(a.Buttons & ~(PilotInput.Dash | PilotInput.Jet));
                bool fighting = CamperPolicy.EnemyInSight(r, p) || a.Has(PilotInput.Fire);
                if (style == QaStyle.RoofCamper && HasRoof) { fighting = true; }
                if (g.Has) { w2.Steer(r, p, g.X, g.Z, out fmx, out fmz); if (gd < (g.Exact ? 1.0f : g.Leash)) { fmx = fmz = 0; } }
                else { fmx = a.MoveXf; fmz = a.MoveZf; }
                bool mustGo = g.Has && gd > 11f && r.Spec.Kind == RaidKind.Convoy;   // the truck holds without a pilot: even a camper keeps up
                if (fighting && !mustGo) { fmx = 0; fmz = 0; }
                if (r.Phase == ExtractPhase.Approach || r.Phase == ExtractPhase.Charge) { if (!(style == QaStyle.RoofCamper && HasRoof)) { fmx = a.MoveXf; fmz = a.MoveZf; if (fighting && r.Phase == ExtractPhase.Charge) { fmx = 0; fmz = 0; } } }
            }
            else
            {
                if (Flair != null)
                {   // the objective's own limits for the skills layer: E held or an exact spot (no dash, jump or brace), the extraction approach, and the leash
                    bool lockd = g.Has && (g.Use || g.Exact) || QaFlairBrain.NearSpot(r, p);
                    Flair.Ctx = new QaFlairCtx { NoDash = lockd, NoJet = lockd, NoBrace = lockd, HasGoal = g.Has, GoalX = g.X, GoalZ = g.Z, GoalLeash = g.Leash };
                }
                PilotInput oi = style == QaStyle.Ace ? opt.Next(r) : default;
                if (style == QaStyle.Ace && oi.Has(PilotInput.Netsight)) return oi;
                if (style == QaStyle.Ace) { ax = oi.AimXf; ay = oi.AimYf; az = oi.AimZf; }
                var m = mv.Next(r); mo = m;
                b = style == QaStyle.Ace ? (byte)((oi.Buttons & ~(PilotInput.Dash | PilotInput.Jet)) | m.Buttons) : m.Buttons;
                if (style == QaStyle.Kiter) { ax = m.Ax; ay = m.Ay; az = m.Az; }
                fmx = m.Mx; fmz = m.Mz;
                if (g.Has)
                {
                    if (gd > g.Leash) { w2.Steer(r, p, g.X, g.Z, out fmx, out fmz); if (g.Use || g.Exact) b = (byte)(b & ~PilotInput.Dash); }
                    else if (g.Exact) { if (!m.Danger || g.Use) { w2.Steer(r, p, g.X, g.Z, out fmx, out fmz); if (gd < 1f) { fmx = fmz = 0; } b = (byte)(b & ~(PilotInput.Dash | PilotInput.Jet)); } }
                    else
                    {   // kite inside the leash: lean back to the goal past half of it
                        float k = Math.Max(0f, (gd - g.Leash * 0.5f) / (g.Leash * 0.5f)) * 2.2f, l = Math.Max(0.1f, gd);
                        fmx += (g.X - p.X) / l * k; fmz += (g.Z - p.Z) / l * k;
                        float n = (float)Math.Sqrt(fmx * fmx + fmz * fmz); if (n > 1f) { fmx /= n; fmz /= n; }
                    }
                }
                if (r.Phase == ExtractPhase.Approach || r.Phase == ExtractPhase.Charge)
                {   // the uplink's zone: the ZoneAce leash
                    float cx = r.ExtractX - p.X, cz = r.ExtractZ - p.Z, dc = (float)Math.Sqrt(cx * cx + cz * cz);
                    if (dc > 10f || (r.Phase == ExtractPhase.Approach && dc > 8f)) { fmx = a.MoveXf; fmz = a.MoveZf; if (a.Has(PilotInput.Jet) && style == QaStyle.Ace) { b |= PilotInput.Jet; if (Flair != null) Flair.Ctx.ExtJet = "route"; } }   // the route's jet: a roof relay is reached from its jet cell
                    else if (dc > 5f) { float k = (dc - 5f) / 5f * 2.2f, l = Math.Max(0.1f, dc); fmx += cx / l * k; fmz += cz / l * k; float n = (float)Math.Sqrt(fmx * fmx + fmz * fmz); if (n > 1f) { fmx /= n; fmz /= n; } }
                }
            }
            if (g.Aim && (gd < 30f)) { ax = g.Ax; ay = g.Ay; az = g.Az; if (style != QaStyle.Kiter || true) b |= PilotInput.Fire; }
            var o = PilotInput.Make(fmx, fmz, ax, ay, az, b);
            if (Flair != null && style == QaStyle.Ace) o = Flair.Apply(r, o, mo);
            o.Ext = g.Has ? (byte)0 : a.Ext;
            if (g.Has && g.Use && gd < 4f) { o = o.WithUse(true); SecondsHolding++; }
            return o;
        }
    }
}
