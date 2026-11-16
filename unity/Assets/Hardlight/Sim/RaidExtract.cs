using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // Where a raid stands on its way out (GDD-D101, D103). Waves: waves 1 to 4. Approach: wave 4 is clear, the uplink terminal is lit, the approach
    // trickle drops ahead and wave 5 waits for a pilot to hold Use at the terminal. Boss: wave 5 is down on the point and the zone grows out of
    // the terminal. Charge: its boss (or Elite) is dead and the zone fills while living mechs stand in it. Choose: 100%, the Extract prompt
    // (GDD-D102: Overtime is gone).
    public enum ExtractPhase : byte { Waves, Approach, Boss, Charge, Choose }

    // GDD-D101: activate the boss, then hold the extraction zone. The point is the Route's end (RaidLevel.Extract), where the uplink terminal
    // stands (GDD-D103): no zone exists until a mech activates the terminal; then the zone grows from 0 to HlTune.ZoneRadius over ZoneGrowTime.
    // Every random draw here comes from the raid Rng, in tick order.
    public sealed partial class Raid
    {
        public ExtractPhase Phase;
        public float Charge;                              // 0..1: the zone's charge
        public int Activator = -1;                        // GDD-D105: the mech whose E hold activated the terminal (-1 none: a dev jump); wave 5's boss lands away from it
        public int ActivatedAt = -1;                      // GDD-D111 look: the tick the activation hold completed (-1 until then); set in activate() and by the dev jump to wave 5; hashed only once set
        /// <summary>Day to night, 0 to 1 (GDD-D111 look): 0 before the activation, an ease-out 1 - (1 - t)^2 over HlTune.NightTime from it, 1 after (it stays 1 through Charge and Choose). Ease-out so the sky dims as the giant drops: 0.09 at 2 s (the landing), 0.40 at 10 s (dusk), 0.69 at 20 s, 0.95 at 35 s, 1 at 45 s. An accessor: it is not hashed, so no Sim state hash moves.
        /// A pure function of Tick, so every co-op machine reads the same value.</summary>
        public float NightBlend
        {
            get
            {
                if (ActivatedAt < 0) return 0f;
                float t = (Tick - ActivatedAt) / (HlTune.NightTime * FixedClock.Hz);
                if (t <= 0f) return 0f; if (t >= 1f) return 1f;
                float u = 1f - t; return 1f - u * u;
            }
        }
        public int ChargeBossId;                          // the wave-5 boss or Elite whose death starts the charge (0 none yet)
        public bool FinalClear;                           // wave 5 is clear (the charge may still be running)
        public int CubesLost;                             // floor cubes left behind at the extract (the report; not hashed, set at the end)
        public int PhaseTick;                             // the tick the current phase began (the timers count whole ticks from the next one)
        public float ApproachT => Phase == ExtractPhase.Approach ? (Tick - PhaseTick) * FixedClock.Dt : 0;   // seconds since the point lit
        public float ChargeT => Phase == ExtractPhase.Charge ? (Tick - PhaseTick) * FixedClock.Dt : 0;       // seconds since the boss died (the charge trickle's clock)
        /// <summary>GDD-D112: the zone charges from the activation on, alongside the boss fight (Boss) and after it (Charge).</summary>
        public bool Charging => Phase == ExtractPhase.Boss || Phase == ExtractPhase.Charge;
        /// <summary>GDD-D112: the zone is at 100% and wave 5's boss (or Elite) still lives: the charge holds ("CHARGED · KILL THE BOSS").</summary>
        public bool ChargedHold => Phase == ExtractPhase.Boss && Charge >= 1f;
        float chargeTickT;
        static int Ticks(float s) => Math.Max(1, (int)Math.Round(s * FixedClock.Hz));
        int trickleStep, lastInside = -1;

        /// <summary>GDD-D107: seconds left of the approach's grace (no trickle drop yet after the wave-4 clear); 0 outside the approach.</summary>
        public float ApproachGraceLeft => Phase == ExtractPhase.Approach ? Math.Max(0f, (Ticks(Rules.ApproachGrace) - (Tick - PhaseTick)) * FixedClock.Dt) : 0f;

        public float ExtractX => Level.Extract[0];
        public float ExtractY => Level.Extract[1];
        public float ExtractZ => Level.Extract[2];

        /// <summary>The zone's radius now (GDD-D103): 0 before the activation, growing from 0 to ZoneRadius over ZoneGrowTime from the
        /// activation tick, the full ZoneRadius from the charge on (it is always full by the time the charge starts).</summary>
        public float ZoneR
        {
            get
            {
                switch (Phase)
                {
                    case ExtractPhase.Waves: case ExtractPhase.Approach: return 0f;
                    case ExtractPhase.Boss: return ZoneFull * ZoneGrowth;
                    default: return ZoneFull;
                }
            }
        }

        /// <summary>The zone's full radius for this district: HlTune.ZoneRadius, or the generator's smaller pad when the fallback had to shrink it (RaidGen; never on seeds checked).</summary>
        public float ZoneFull => Math.Min(HlTune.ZoneRadius, Level.ExtractR);

        /// <summary>How far the zone has grown, 0 to 1: the activation tick is 0, ZoneGrowTime after it is 1.</summary>
        public float ZoneGrowth => Phase < ExtractPhase.Boss ? 0f : Phase > ExtractPhase.Boss ? 1f : Math.Min(1f, (Tick - PhaseTick) * FixedClock.Dt / HlTune.ZoneGrowTime);

        /// <summary>True when the mech is in the extraction zone: within the zone's radius now (ZoneR) of the point, and standing within ZoneHeight of
        /// its floor or in the air over the ring up to ZoneAirCeiling (a jump, jet or air dash keeps the charge going; a deck far above does not count).</summary>
        public bool InZone(Mech q)
        {
            float zr = ZoneR;
            if (q.Dead || zr <= 0f || Dist2(q.X, q.Z, ExtractX, ExtractZ) > zr * zr) return false;
            float up = q.Y - ExtractY;
            return up >= -HlTune.ZoneHeight && up <= (q.Grounded ? HlTune.ZoneHeight : HlTune.ZoneAirCeiling);
        }

        /// <summary>True when the living mech can reach the uplink terminal (GDD-D103): within TerminalReach of it on the floor plan, and standing
        /// within TerminalReachUp of its floor or in the air over it up to ZoneAirCeiling (a jump or jet keeps the E hold going, as in the zone).
        /// Only a mech in reach can hold E to activate it.</summary>
        public bool InReach(Mech q)
        {
            if (q.Dead || Dist2(q.X, q.Z, ExtractX, ExtractZ) > HlTune.TerminalReach * HlTune.TerminalReach) return false;
            float up = q.Y - ExtractY;
            return up >= -HlTune.TerminalReachUp && up <= (q.Grounded ? HlTune.TerminalReachUp : HlTune.ZoneAirCeiling);
        }

        /// <summary>Living mechs in the zone now (the HUD's "2/2 IN ZONE").</summary>
        public int InsideCount() { int n = 0; foreach (var q in Mechs) if (InZone(q)) n++; return n; }

        // Wave 5's boss and Elite drop on the point itself.
        bool atPoint() => Phase == ExtractPhase.Boss && Wave == Rules.Waves.Length;

        // GDD-D105: where wave 5's boss (or the Elite in its slot) lands: never on the terminal. LandFromNode out from it on the side away from
        // the activating mech (no activator, as after a dev jump: the living mech nearest the terminal; standing on the terminal: away from its
        // facing), on the alive node nearest that spot whose floor fits a body of radius r and height h, inside the full zone, within AroundFloor
        // of the terminal's floor, at least LandNodeClear from the terminal and LandMechClear from every living mech. With no such node the
        // mech rule is dropped; with none at all, the terminal's node. No RNG: a replay lands it in the same place.
        internal int pickPointLanding(float r, float h)
        {
            Mech a = Activator >= 0 && Activator < Mechs.Count && !Mechs[Activator].Dead ? Mechs[Activator] : nearestPlayer(ExtractX, ExtractZ);
            float ux = 1f, uz = 0f;
            if (a != null)
            {
                float ax = ExtractX - a.X, az = ExtractZ - a.Z, al = (float)Math.Sqrt(ax * ax + az * az);
                if (al > 0.5f) { ux = ax / al; uz = az / al; }
                else { Forward(a.Aim, out float fx, out float fz); ux = -fx; uz = -fz; }
            }
            float ix = ExtractX + ux * HlRoster.LandFromNode, iz = ExtractZ + uz * HlRoster.LandFromNode;
            float zin = ZoneFull - r, zin2 = zin * zin, near2 = HlRoster.LandNodeClear * HlRoster.LandNodeClear, clear2 = HlRoster.LandMechClear * HlRoster.LandMechClear;
            int best = -1, loose = -1; float bd = float.MaxValue, ld = float.MaxValue;
            for (int n = 0; n < Nav.Count; n++)
            {
                if (!Nav.Alive[n]) continue;
                float d2 = Dist2(Nav.NX[n], Nav.NZ[n], ExtractX, ExtractZ);
                if (d2 > zin2 || d2 < near2 || Math.Abs(Nav.NY[n] - ExtractY) > HlTune.AroundFloor) continue;
                float k = Dist2(Nav.NX[n], Nav.NZ[n], ix, iz);
                if (k >= ld && k >= bd) continue;
                if (Blocked(Nav.NX[n], Nav.NZ[n], Nav.NY[n], r, h)) continue;
                if (k < ld) { ld = k; loose = n; }
                bool clear = true;
                foreach (var q in Mechs) if (!q.Dead && Dist2(q.X, q.Z, Nav.NX[n], Nav.NZ[n]) < clear2) { clear = false; break; }
                if (clear && k < bd) { bd = k; best = n; }
            }
            return best >= 0 ? best : loose >= 0 ? loose : pointNode();
        }

        internal int pointNode()
        {
            int n = Nav.NodeAt(ExtractX, ExtractY, ExtractZ);
            if (n < 0 || !Nav.Alive[n]) n = nearestNode(ExtractX, ExtractZ);
            return n;
        }

        // ---- the phases

        void updateExtract(float dt, PilotInput[] inputs)
        {
            if (Phase == ExtractPhase.Approach)
            {
                if (Tick == PhaseTick) return;   // it opened this tick: the timers start on the next
                updateActivation(dt, inputs);
                if (Phase == ExtractPhase.Approach) approachTrickle(dt);
            }
            else if (Phase == ExtractPhase.Boss)
            {
                if (Tick - PhaseTick == Ticks(HlTune.ZoneGrowTime)) Emit(HlEv.ZoneGrown, 0, 0, ExtractX, ExtractY, ExtractZ, ZoneFull);
                if (Tick > PhaseTick) chargeStep(dt);   // GDD-D112: the zone charges alongside the boss and holds at 100% until it dies
            }
            else if (Phase == ExtractPhase.Charge && Tick > PhaseTick) updateCharge(dt);
        }

        // Wave 4 is clear (WaveCleared has fired): the terminal lights (no zone yet), a trail of scrap runs from the mech nearest it along the Route,
        // and after ApproachGrace the light approach trickle starts (GDD-D107). The revive check (G) runs here, before the point lights: the wave-4
        // clear is the last one that revives. A wave-4 pod not yet due never drops (its wave is clear), as after any other clear.
        void openExtract()
        {
            reviveCheck();
            podAt.Clear();
            Phase = ExtractPhase.Approach; PhaseTick = Tick;
            foreach (var q in Mechs) q.ActivateT = 0;
            Emit(HlEv.ExtractOpen, 0, 0, ExtractX, ExtractY, ExtractZ, ZoneFull);
            scrapTrail();
        }

        // TrailLo to TrailHi cubes at each Route waypoint ahead of the mech nearest the point (not on the point itself).
        void scrapTrail()
        {
            var m = nearestPlayer(ExtractX, ExtractZ);
            if (m == null) return;
            var route = Level.Route;
            routeProject(m.X, m.Z, out float sm, out _, out _);
            float arc = 0;
            for (int i = 0; i < route.Length - 1; i++)
            {
                if (i > 0) arc += (float)Math.Sqrt(Dist2(route[i - 1][0], route[i - 1][2], route[i][0], route[i][2]));
                if (arc < sm) continue;
                int n = HlTune.TrailLo + Rng.Range(0, HlTune.TrailHi - HlTune.TrailLo + 1);
                for (int k = 0; k < n; k++)
                {
                    float x = route[i][0] + (Rng.Float() - 0.5f) * 6f, z = route[i][2] + (Rng.Float() - 0.5f) * 6f;
                    Scraps.Add(new ScrapCube { X = x, Y = route[i][1] + 1.5f, Z = z, Worth = 1, Source = RaidStats.SrcKill });
                }
                Emit(HlEv.ScrapDropped, n, 1, route[i][0], route[i][1] + 1.5f, route[i][2]);
            }
        }

        // A living mech in reach of the terminal holding Use for ActivateHold without a break starts wave 5 (GDD-D103); a let-go or a step out of
        // reach starts the count over.
        void updateActivation(float dt, PilotInput[] inputs)
        {
            for (int i = 0; i < Mechs.Count; i++)
            {
                var q = Mechs[i];
                bool use = !q.Dead && inputs != null && i < inputs.Length && inputs[i].Using && InReach(q);
                if (use)
                {
                    bool first = q.ActivateT <= 0;
                    q.ActivateT += dt;
                    if (q.ActivateT >= Rules.ActivateHold - 1e-4f) { activate(q); return; }
                    if (first || (int)Math.Round(q.ActivateT * FixedClock.Hz) % 15 == 0) Emit(HlEv.ActivateHold, q.Idx, 1, q.X, q.Y, q.Z, q.ActivateT / Rules.ActivateHold);
                }
                else if (q.ActivateT > 0) { Emit(HlEv.ActivateHold, q.Idx, 0, q.X, q.Y, q.Z, q.ActivateT / Rules.ActivateHold); q.ActivateT = 0; }
            }
        }

        void activate(Mech q)
        {
            Phase = ExtractPhase.Boss; ChargeBossId = 0; PhaseTick = Tick; Activator = q.Idx; ActivatedAt = Tick;   // the zone grows from this tick (ZoneGrowth)
            Charge = 0; lastInside = -1; chargeTickT = 0;   // GDD-D112: and charges from it
            foreach (var m in Mechs) m.ActivateT = 0;
            Emit(HlEv.Activated, q.Idx, 0, ExtractX, ExtractY, ExtractZ, HlTune.ZoneGrowTime);
            beginWave(Rules.Waves.Length);
        }

        // The approach trickle (GDD-D107): nothing for ApproachGrace, then one drone every ApproachEvery ahead along the Route, at most ApproachCap
        // alive; it never grows, however long the team waits (so farming before E stays possible but light).
        void approachTrickle(float dt)
        {
            int el = Tick - PhaseTick - Ticks(Rules.ApproachGrace);
            if (el < 0 || el % Ticks(Rules.ApproachEvery) != 0) return;
            dropTrickle(false, 1, Rules.ApproachCap, false);
        }

        // Wave 5's boss (or Elite) is down: the charge trickle comes, and the zone goes on charging from where it stood (GDD-D112: it has charged
        // since the activation; at 100% the prompt opens on the next tick).
        internal void startCharge()
        {
            Phase = ExtractPhase.Charge; PhaseTick = Tick; trickleStep = 0; lastInside = -1; chargeTickT = 0;
            Emit(HlEv.ChargeStart, 0, 0, ExtractX, ExtractY, ExtractZ);
        }

        // After the boss: the charge goes on; at 100% the prompt opens; the charge trickle comes.
        void updateCharge(float dt)
        {
            chargeStep(dt);
            if (Charge >= 1f) { Emit(HlEv.ChargeDone, 0); beginChoose(); return; }
            int el = Tick - PhaseTick;
            if (el % Ticks(Rules.TrickleEvery) != 0) return;
            int step = el / Ticks(Rules.TrickleStepEvery);
            if (step > trickleStep) { trickleStep = step; Emit(HlEv.TrickleStep, 1, step); }
            bool walker = el >= Ticks(Rules.TrickleWalkerAt);
            dropTrickle(true, 1 + step + (walker ? 1 : 0), Rules.TrickleCap, walker);
        }

        // Charge += dt / ChargeTime x inside / living (living mechs only): nobody inside pauses it, it never drains, it stops at 100%.
        void chargeStep(float dt)
        {
            int living = 0, inside = 0;
            foreach (var q in Mechs) { if (q.Dead) continue; living++; if (InZone(q)) inside++; }
            bool wasFull = Charge >= 1f;
            if (living > 0 && inside > 0) Charge = Math.Min(1f, Charge + dt / Rules.ChargeTime * inside / living);
            if (Charge >= 1f - 1e-5f) Charge = 1f;
            if (inside != lastInside || (chargeTickT -= dt) <= 0 || (Charge >= 1f && !wasFull))
            {
                lastInside = inside; chargeTickT = HlTune.ChargeTickEvery;
                Emit(HlEv.ChargeTick, living, inside, ExtractX, ExtractY, ExtractZ, Charge * 100f);
            }
        }

        // Up to n enemies (the first a walker when asked), never past cap living trickle enemies. Approach: ahead along the Route; charge: TrickleLo to
        // TrickleHi from the terminal, outside the full zone (GDD-D103).
        void dropTrickle(bool charge, int n, int cap, bool walker)
        {
            int living = 0;
            foreach (var e in Enemies) if (e.Alive && e.Trickle) living++;
            for (int k = 0; k < n && living < cap; k++)
            {
                bool w = walker && k == 0;
                int node = charge ? pickOutside(HlTune.TrickleLo, HlTune.TrickleHi, w) : pickTrickle();
                if (node < 0) break;
                var e = dropIn(w ? EnemyKind.Walker : EnemyKind.Drone, false, Nav.NX[node], Nav.NZ[node], Nav.NY[node]);
                e.Trickle = true; living++;
            }
        }

        // ---- where the trickle and wave 5 land

        // A node lo to hi metres from the point, near its floor height (and with a walk to a mech for a walker), or -1.
        internal int pickAround(float lo, float hi, bool walks)
        {
            cands.Clear();
            float lo2 = lo * lo, hi2 = hi * hi;
            for (int n = 0; n < Nav.Count; n++)
            {
                if (!Nav.Alive[n] || Math.Abs(Nav.NY[n] - ExtractY) > HlTune.AroundFloor) continue;
                float d2 = Dist2(Nav.NX[n], Nav.NZ[n], ExtractX, ExtractZ);
                if (d2 < lo2 || d2 > hi2) continue;
                if (walks && Nav.PathMetres(Flow, n) == float.MaxValue) continue;
                cands.Add(n);
            }
            return cands.Count > 0 ? cands[Rng.Range(0, cands.Count)] : -1;
        }

        /// <summary>GDD-D103: from the activation on, a node closer than AroundLo (the full zone + 15 m) to the terminal takes no drop or
        /// redeploy (wave 5's boss and Elite land 18 m from the terminal by pickPointLanding, not through here; GDD-D105).</summary>
        internal bool nearZone(int n) => Phase >= ExtractPhase.Boss && Dist2(Nav.NX[n], Nav.NZ[n], ExtractX, ExtractZ) < HlTune.AroundLo * HlTune.AroundLo;

        // A node lo to hi metres from the point (pickAround); with none, lo to hi x OutsideWiden: the near edge never moves, so a drop with lo past
        // the zone's full radius never lands inside it (GDD-D103: the charge trickle and wave 5).
        internal int pickOutside(float lo, float hi, bool walks)
        {
            int n = pickAround(lo, hi, walks);
            return n >= 0 ? n : pickAround(lo, hi * HlTune.OutsideWiden, walks);
        }

        // The approach trickle: ApproachLo to ApproachHi metres along the Route ahead of the mech nearest the point, within ApproachLateral of the
        // Route and near its floor, never within AroundLo of the terminal (GDD-D103: no drone waits where the zone will grow); with nothing ahead
        // it lands AroundLo to AroundHi around the terminal.
        internal int pickTrickle()
        {
            var m = nearestPlayer(ExtractX, ExtractZ);
            if (m == null) return -1;
            routeProject(m.X, m.Z, out float sm, out _, out _);
            cands.Clear();
            for (int n = 0; n < Nav.Count; n++)
            {
                if (!Nav.Alive[n]) continue;
                routeProject(Nav.NX[n], Nav.NZ[n], out float s, out float lat, out float ry);
                float ahead = s - sm;
                if (ahead < HlTune.ApproachLo || ahead > HlTune.ApproachHi || lat > HlTune.ApproachLateral || Math.Abs(Nav.NY[n] - ry) > HlTune.AroundFloor) continue;
                if (Dist2(Nav.NX[n], Nav.NZ[n], ExtractX, ExtractZ) < HlTune.AroundLo * HlTune.AroundLo) continue;
                cands.Add(n);
            }
            if (cands.Count > 0) return cands[Rng.Range(0, cands.Count)];
            return pickOutside(HlTune.AroundLo, HlTune.AroundHi, false);
        }

        /// <summary>Projects (x, z) on the Route: arc metres from the insertion, distance off the Route, and the Route's floor height there.</summary>
        public void routeProject(float x, float z, out float s, out float lat, out float y)
        {
            var r = Level.Route; float acc = 0, best = float.MaxValue; s = 0; y = r[0][1];
            for (int i = 0; i < r.Length - 1; i++)
            {
                float ax = r[i][0], az = r[i][2], bx = r[i + 1][0], bz = r[i + 1][2], dx = bx - ax, dz = bz - az, l2 = dx * dx + dz * dz, l = (float)Math.Sqrt(l2);
                float t = l2 > 0 ? Math.Max(0, Math.Min(1, ((x - ax) * dx + (z - az) * dz) / l2)) : 0;
                float d2 = Dist2(ax + dx * t, az + dz * t, x, z);
                if (d2 < best) { best = d2; s = acc + t * l; y = r[i][1] + (r[i + 1][1] - r[i][1]) * t; }
                acc += l;
            }
            lat = (float)Math.Sqrt(best);
        }

        // Dev: a jump to wave n puts the raid in that wave's phase (wave 5 lands on the point).
        void resetExtract(int n)
        {
            Phase = n == Rules.Waves.Length ? ExtractPhase.Boss : ExtractPhase.Waves;
            ChargeBossId = 0; FinalClear = false; Charge = 0; PhaseTick = Tick; Activator = -1;
            ActivatedAt = n == Rules.Waves.Length ? Tick : -1;
            foreach (var q in Mechs) q.ActivateT = 0;
        }

        void HashExtract(ref StateHasher h)
        {
            if (Phase == ExtractPhase.Waves && ChargeBossId == 0 && !FinalClear) return;   // waves 1 to 4 hash as before the point existed
            h.U(0xE47); h.U((ulong)Phase); h.F(Charge); h.U((ulong)ChargeBossId); h.B(FinalClear); h.U((ulong)PhaseTick);
            h.F(chargeTickT); h.U((ulong)trickleStep); h.U((ulong)(lastInside + 1));
            if (Activator >= 0) { h.U(0xAC1); h.U((ulong)Activator); }
            if (ActivatedAt >= 0) { h.U(0xACA); h.U((ulong)ActivatedAt); }
        }
    }
}
