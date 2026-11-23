using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // The scripted good team of the Convoy tests: kinematic bots (a mech is set where the script wants it, at 9 m/s), no autopilot. The anchor stays by the truck; the point works the
    // stop's control (ring, console, valves, barricade, the fork's lane) and comes back. Every enemy a mech has had within 60 m for five seconds dies (a good team's kills, not a fight).
    // A timing model, not a playtest.
    public sealed class ConvoyBot
    {
        public readonly Raid R; readonly Dictionary<int, float> seen = new Dictionary<int, float>();
        public int Lane = 1;               // the fork lane the team locks: 1 A, 2 B
        public float KillEvery = 6f, KillAfter = 6f, killT, killN, NearEvery = 3f, Speed = 7f, Regroup = 30f, LagEvery = 30f, LagFor = 4f;
        public ConvoyBot(Raid r) { R = r; foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f; }

        int lastStop = -2; float stopClock, lagClock;
        public float Briefing = 28f;
        bool Hostile(float cx, float cz, float r) { foreach (var e in R.Enemies) if (e.Alive && !e.Dropping && (e.X - cx) * (e.X - cx) + (e.Z - cz) * (e.Z - cz) < r * r) return true; return false; }

        void Goto(Mech m, float x, float z, float dt, bool snap = false)
        {
            float dx = x - m.X, dz = z - m.Z, d = (float)Math.Sqrt(dx * dx + dz * dz), s = Speed * dt;
            if (snap || d <= s) { m.X = x; m.Z = z; }
            else
            {
                float nx = m.X + dx / d * s, nz = m.Z + dz / d * s;
                var t = R.Truck;   // protocol 54's solid truck box: a straight walk through it is pushed back every tick, so step round it on its near side
                if (t != null && R.TruckGap(nx, nz) < HlTune.MechRadius + 0.5f)
                {
                    float px = -t.Dz, pz = t.Dx; if ((m.X - t.X) * px + (m.Z - t.Z) * pz < 0f) { px = -px; pz = -pz; }
                    nx = m.X + px * s; nz = m.Z + pz * s;
                }
                m.X = nx; m.Z = nz;
            }
            m.Y = R.FloorAt(m.X, m.Z, 3f, m.Y + 4f); m.Vx = m.Vz = 0;
        }

        // What the point should do now: where to stand, what to aim at (or null), whether to hold E.
        void Plan(out float x, out float z, out float[] aim, out bool use)
        {
            var t = R.Truck; x = t.X - 6; z = t.Z - 5; aim = null; use = false;
            int s = R.CurStop; var M = R.Level.Mission;
            foreach (var p in R.Pods) if (p.Landed && p.TruckShare > 0 && s < 0 && !R.BarOn && !R.ClampOn) { x = p.X; z = p.Z; return; }   // a truck pod (the fork's, branch B's) is fetched between stops
            if (R.BarOn && t.Arc >= R.BarArc - 45f) { var b = M.Barricade; x = b[0] - 10; z = b[2]; aim = new float[] { b[0], t.Y + 2f, b[2] }; return; }
            if (R.ClampOn) { x = t.X - 10; z = t.Z; aim = new float[] { t.X, t.Y + 2f, t.Z }; return; }   // GDD-D161: a clamp on the truck is shot off first
            if (R.ExitLit) { x = R.ExitX; z = R.ExitZ; use = true; return; }
            if (s < 0) return;
            var st = M.Stops[s];
            if (st.Kind != StopKind.Depot && st.Kind != StopKind.Refuel && st.Kind != StopKind.PlateStore && st.Kind != StopKind.Dock && st.Kind != StopKind.Fork && st.Kind != StopKind.Checkpoint && stopClock < Regroup) return;   // the team reads the stop and clears what it can
            switch (st.Kind)
            {
                case StopKind.Depot: x = t.X - 3; z = t.Z - 2; use = R.StopT >= Briefing; break;   // E at the cab: within ConsoleR
                case StopKind.Capture: case StopKind.RailCrossing:
                    if (Hostile(st.Controls[0][0], st.Controls[0][2], 20f)) break;   // the point waits at the truck until the plaza is clear
                    x = st.Controls[0][0]; z = st.Controls[0][2]; break;
                case StopKind.Fork: { var c = st.Controls[Math.Min(Lane, st.Controls.Length) - 1]; x = c[0]; z = c[2]; break; }
                case StopKind.Checkpoint: { var c = st.Controls[0]; x = c[0]; z = c[2]; break; }   // GDD-D183: checkpoint 2, hold the ring
                case StopKind.CraneGate: { var c = st.Controls[0]; x = c[0]; z = c[2]; use = true; aim = new float[] { M.CraneHook[0], M.CraneHook[1], M.CraneHook[2] }; break; }
                case StopKind.QuayGate: { var c = st.Controls[0]; x = c[0]; z = c[2]; use = true; break; }
                case StopKind.SlagSpill:
                    for (int i = 0; i < R.ValveHp.Length; i++) if (R.ValveHp[i] > 0) { x = M.Valves[i][0] - 8; z = M.Valves[i][2]; aim = new float[] { M.Valves[i][0], t.Y + 1.5f, M.Valves[i][2] }; return; }
                    break;
            }
        }

        public PilotInput[] Tick()
        {
            float dt = FixedClock.Dt; var r = R;
            if (r.CurStop != lastStop) { lastStop = r.CurStop; stopClock = 0; }
            stopClock += dt; lagClock += dt; var inp = new PilotInput[r.Mechs.Count];
            if (r.Truck != null && r.Truck.Alive)
            {
                Plan(out float px, out float pz, out float[] aim, out bool use);
                for (int i = 0; i < r.Mechs.Count; i++)
                {
                    var m = r.Mechs[i]; if (m.Dead) continue; m.Heat = 0;
                    bool point = i == r.Mechs.Count - 1;
                    if (point) Goto(m, px, pz, dt); else if (r.Truck.Rolling && lagClock % LagEvery < LagFor) Goto(m, r.Truck.X - 5 - r.Truck.Dx * 2, r.Truck.Z + 4 + 16f, dt, true);   // the anchor steps off 16 m: the truck holds
                    else Goto(m, r.Truck.X - 5, r.Truck.Z + 4, dt, true);
                    byte b = 0; float ax, ay, az;
                    if (point && aim != null) { ax = aim[0]; ay = aim[1]; az = aim[2]; b = PilotInput.Fire; }
                    else { Raid.Forward(m.Aim, out float fx, out float fz); ax = m.X + fx * 40; ay = m.Y + HlTune.EyeHeight; az = m.Z + fz * 40; }
                    inp[i] = PilotInput.Make(0, 0, ax, ay, az, b).WithUse(point && use || (!point && use && r.Mechs.Count == 1));
                }
                // kills: the team kills one enemy every KillEvery seconds (the nearest to the truck that a mech has within 60 m), after it has stood KillAfter seconds in sight
                killT += dt; killN += dt;
                foreach (var e in r.Enemies)
                {
                    if (!e.Alive || e.Dropping) continue;
                    bool near = false; foreach (var m in r.Mechs) if (!m.Dead && Dist(e, m) < 60f) near = true;
                    seen.TryGetValue(e.Id, out float t0); seen[e.Id] = near ? t0 + dt : t0;
                }
                if (killT >= KillEvery || killN >= NearEvery)
                {
                    Enemy pick = null; float bd = float.MaxValue;
                    foreach (var e in r.Enemies)
                    {
                        if (!e.Alive || e.Dropping || !seen.TryGetValue(e.Id, out float t0) || t0 < KillAfter) continue;
                        float d = Dist(e, r.Truck.X, r.Truck.Z); if (d < bd) { bd = d; pick = e; }
                    }
                    if (pick != null && bd >= 50f && killT < KillEvery) pick = null;   // far ones wait for the slow rate
                    if (pick != null) { if (bd < 50f) killN = 0; else killT = 0; pick.Hp = -1f; r.Enemies.Remove(pick); }
                }
            }
            for (int i = 0; i < inp.Length; i++) if (inp[i].Buttons == 0 && inp[i].Ext == 0 && inp[i].AimXf == 0) inp[i] = RaidFixtures.Idle(r.Mechs[i]);
            return inp;
        }
        static float Dist(Enemy e, float x, float z) => (float)Math.Sqrt((e.X - x) * (e.X - x) + (e.Z - z) * (e.Z - z));
        static float Dist(Enemy e, Mech m) => (float)Math.Sqrt((e.X - m.X) * (e.X - m.X) + (e.Z - m.Z) * (e.Z - m.Z));
    }
}

namespace Hardlight.Tests
{
    // Shared staging for the Convoy tests (scripted frames only).
    public static class ConvoyFixtures
    {
        public static Raid Make(int players = 1, int seed = 4, int alert = 2, RulesProfile rules = null) { var r = new Raid(RaidSpec.Convoy(alert), seed, players, true, seed, rules: rules); foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f; return r; }

        /// A raid with the truck at `stop`'s spot, that stop begun and the field empty (the garrisons stay unless `keepGuards`).
        public static Raid Stage(int stop, int players = 1, bool keepGuards = false, int branch = 1, RulesProfile rules = null)
        {
            var r = Make(players, rules: rules); r.DevConvoyTo(stop, branch);
            r.Enemies.RemoveAll(e => !(keepGuards && e.Site >= 0));
            r.Events.Clear();
            return r;
        }

        /// Out of the depot: the mech stands at the cab and holds E for DepotHold.
        public static void LeaveDepot(Raid r) { Put(r, 0, r.Truck.X - 3, r.Truck.Z - 2); Run(r, 2.5f, use: true); }

        public static void Put(Raid r, int i, float x, float z) { var m = r.Mechs[i]; m.X = x; m.Z = z; m.Y = r.FloorAt(x, z, 3f, 40f); m.Vx = m.Vz = 0; }

        /// Runs `seconds`, keeping mech i where it is; buttons[i] and use[i] (E) per mech. Collects events.
        public static List<HlEvent> Run(Raid r, float seconds, bool use = false, byte buttons = 0, Action<Raid> each = null)
        {
            var seen = new List<HlEvent>(); int n = (int)Math.Round(seconds * 60);
            for (int t = 0; t < n && r.State == RaidState.Playing; t++)
            {
                var inp = new PilotInput[r.Mechs.Count];
                for (int i = 0; i < inp.Length; i++) { r.Mechs[i].Heat = 0; inp[i] = RaidFixtures.Idle(r.Mechs[i], buttons).WithUse(use); }
                r.Step(inp); each?.Invoke(r);
                seen.AddRange(r.Events); r.Events.Clear();
            }
            return seen;
        }

        /// A dummy drone that never fires or moves, standing `up` metres above the street at (x, z).
        public static Enemy Dummy(Raid r, float x, float z, float up = 0f)
        {
            var e = RaidFixtures.Drone(++r.EnemyIds, x, r.FloorAt(x, z, 1.6f, 40f) + HlTune.DroneHover + up, z);
            r.Enemies.Add(e); return e;
        }
    }
}
