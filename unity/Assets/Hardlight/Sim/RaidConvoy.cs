using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    /// <summary>The Convoy's truck (GDD-D129, D132): a point on the route polyline. It rolls only while a living mech is within MissionTune.ConvoyNearR, never rolls back, and loses the raid when its armour runs out.</summary>
    public sealed class ConvoyTruck
    {
        public float X, Y, Z, Dx, Dz = 1f;       // where it is and which way it faces (a unit vector on the ground)
        public float Arc;                        // metres along the chosen branch
        public float Armor, MaxArmor, Shield;    // Shield: seconds of no damage left (solo: the TruckShield when a stop's timer starts)
        public bool Alive = true, Loaded, Rolling;
        public byte Why;                         // while not Rolling: why (HlEv.TruckMove): 0 no pilot near, 1 stop work, 2 blocked, 3 contested, 4 spill, 5 waiting at a gate

        /// The truck's solid footprint (web feedback 2026-11-23, 308a8877 and da200013: mechs and enemies clipped into it): a box on the ground, HalfW across
        /// and HalfL along its heading (Dx, Dz) about (X, Z), BoxH tall. It matches the drawn truck (ConvoyLook.TruckScale x its parts, wheels included).
        /// UseGap: the cab's use reach for the depot's E, metres from the box's side (the box keeps a mech's centre MechRadius out).
        public const float HalfW = 3.6f, HalfL = 6.2f, BoxH = 4.8f, UseGap = 4f;
        /// The clamp's hit centre over the truck's floor (the view's clamp straddles the bed there).
        public const float ClampY = 3f;
    }

    /// <summary>A checkpoint (every cleared stop, each lift, the dock at 50%): what a resume restores. Phase 0 the stop Next-1 is cleared; 1 the plate store's lift Lifts is done; 2 the dock is half unloaded.</summary>
    public sealed class ConvoyCheckpoint
    {
        public int No, Next, Phase, Branch, Lifts, Act;
        public float Arc, Armor, Fill; public bool Loaded;
    }

    // The Convoy (GDD-D129, D132, build plan slice 4, TDD-D37): the truck, stay-near, the route, the acts, the segment drops, the set ambushes,
    // the barricade, the lulls, the checkpoints and the resume. The stop machine is RaidConvoyStops. Every number is MissionTune; nothing here
    // reads a wall clock or System trig. A Convoy raid runs no waves: its own drops and the stops' garrisons are its enemies.
    public sealed partial class Raid
    {
        public ConvoyTruck Truck;                              // null in every raid but a Convoy on the Foundry
        bool earlyPodLaid;   // SoloEarlyPodArc (measurement, off by default)
        /// <summary>The truck's roll ring: ConvoyNearR (GDD), or SoloNearR for a solo pilot when that measurement override is set.</summary>
        public float NearR => Mechs.Count == 1 && Tune.SoloNearR > 0f ? Tune.SoloNearR : Tune.ConvoyNearR;
        internal Mech TruckMech;                               // the truck as a hunt target: never in Mechs; hitMech on it is the truck's damage
        public int Branch;                                     // 0 not chosen, 1 branch A, 2 branch B
        public int Act;                                        // 0 the depot, 1 to 3
        public float Calm;                                     // seconds of no drops left (a lull or calm)
        public int CheckpointNo, Resumes;
        public ConvoyCheckpoint Cp;
        public bool Delivered;
        public float ExitX, ExitZ; public bool ExitLit;        // the extraction ring that lights beside the dock after the delivery
        public int ResumeStop => Cp != null ? Cp.Next : 0;     // the stop a resume goes back to (the next one to reach)
        public const int NoStop = -1;

        // Tunables (kr0 2026-11-21: a Convoy team wipe loses the mission, like every other mission). Not MissionTune: pinned in HardlightConvoyFixTests.
        /// <summary>Crew wipes a Convoy forgives before the delivery; 0 (kr0's rule): the first wipe loses. Read with MissionTune.MaxResumes, the lower wins.</summary>
        public static int MaxResumes = 0;
        /// <summary>Crew wipes the Convoy still forgives before the delivery (a read for the views, not hashed): 0 means a wipe loses, so a checkpoint is no safety net.</summary>
        public int ResumesLeft => Math.Max(0, Math.Min(Tune.MaxResumes, MaxResumes) - Resumes);

        float[][] routeX, routeZ; float[] routeLen;            // branch A (0) and B (1), a sample every metre
        float dropT, exitT; int segCount, lastDone = -1, reached;
        int[] stopGarr; int[][] legRecipe; int[] legFired; int legDrawn;
        float pieceT = -1e9f;   // SoloAct3Stagger: the raid clock when the last act 3 set piece landed (hashed only while the stagger is on)
        bool staggerOn => Mechs.Count == 1 && Tune.SoloAct3Stagger > 0f && Act >= 3;
        bool pieceWaits => staggerOn && Clock - pieceT < Tune.SoloAct3Stagger;
        void pieceLanded() { if (staggerOn) pieceT = Clock; }
        bool bulwarkSpawned, sniperSpawned, tickSpawned, eliteOn;
        bool lastTruckRolling; byte lastTruckWhy = 255;
        float nearT;                                           // the stay-near grace left (a rolling truck keeps rolling a moment after the last mech leaves the radius)
        float restT; bool restOn, shuntPend;                   // the refuel's and the shunt's calm clock: they start on a clear field or after RestClearAfter
        readonly List<int> convoyCands = new List<int>();

        void initConvoy()
        {
            var m = Level.Mission;
            if (m == null || Spec.Profile != ProfileId.FoundryBelt) return;   // a Convoy needs the Foundry's route
            var P = DistrictProfile.Foundry;
            routeX = new float[2][]; routeZ = new float[2][]; routeLen = new float[2];
            for (int b = 0; b < 2; b++)
            {
                var q = b == 0 ? P.ConvoyRoute : FoundryGen.BranchB(P);
                long mm = FoundryGen.LengthMm(q, P.FilletR); int n = (int)(mm / 1000) + 2;
                routeLen[b] = mm / 1000f; routeX[b] = new float[n]; routeZ[b] = new float[n];
                int lastX = q[0][0], lastZ = q[0][1];
                for (int k = 0; k < n; k++)
                {
                    var pt = FoundryGen.PointAt(q, k * 1000L, P.FilletR);
                    if (pt != null) { lastX = pt[0]; lastZ = pt[1]; }
                    routeX[b][k] = lastX; routeZ[b][k] = lastZ;
                }
            }
            float scale = LevelScale.Dmg(Rules, LevelNo);
            float soloArm = Mechs.Count == 1 ? Tune.SoloTruckArmor : Mechs.Count == 2 ? Tune.DuoTruckArmor : 1f;   // fun round 1: x1.5 solo, x1.15 duo (Mechs.Count, EX-2)
            Truck = new ConvoyTruck { MaxArmor = Tune.TruckArmor * scale * soloArm, Armor = Tune.TruckArmor * scale * soloArm };
            TruckMech = new Mech { Idx = -1, Armor = 1e9f, MaxArmor = 1e9f };
            placeTruck(0f);
            for (int i = 0; i < Mechs.Count; i++) standNearTruck(Mechs[i], i);
            if (Mechs.Count == 1 && Tune.SoloPilotArmor != 1f) { var sm = Mechs[0]; sm.MaxArmor *= Tune.SoloPilotArmor; sm.Armor = sm.MaxArmor; }   // off by default (measurement)
            // the garrisons of the weigh-gate (0.7 of wave 1), the furnace gate (wave 1) and the quay gate (wave 3 and a Bulwark)
            stopGarr = new int[m.Stops.Length];
            for (int i = 0; i < stopGarr.Length; i++) stopGarr[i] = -1;
            stopGarr[1] = placeGarrison(1, 1, Tune.Stop1GarrisonShare, false);
            stopGarr[2] = placeGarrison(2, 1, 1f, false);
            if (m.Stops[4].Kind == StopKind.Checkpoint) stopGarr[4] = placeGarrison(4, 2, 1f, LevelNo >= 2);   // GDD-D183 (2, GF-2): checkpoint 2, a full act-2 wave and a Bulwark from alert 2
            if (!StopSkipped(8)) stopGarr[8] = placeGarrison(8, 3, 1f, true);   // GDD-D161: the quay gate is rolled past; its garrison is not placed
            legRecipe = new int[m.Stops.Length][]; legFired = new int[m.Stops.Length];
            initStops(m);
            BarHp = barricadeHp();   // EX-4: one function for the start and a resume
            RaceT = Tune.RaceStart;  // GDD-D161: the IMPOUND clock shows its start and holds until the truck leaves the depot (raceStart)
            Branch = 1;   // GDD-D183: no fork, the route is branch A from the start
            Cp = new ConvoyCheckpoint { No = 0, Next = 1, Phase = 0, Arc = 0f, Armor = Truck.Armor, Act = 1, Branch = 1 };   // act 1: a wipe before the first stop resumes on the road with its drops, not at the depot
            initConvoyMap();   // GDD-D195: the authored map's doors and hazards (none until the kit thread's loader hands them over)
            Emit(HlEv.ConvoyStart, m.Stops.Length - 2, 0, Truck.X, Truck.Y, Truck.Z);
            beginStop(0);
        }

        // ---- the tick

        void updateConvoy(float dt, PilotInput[] inputs)
        {
            if (Truck == null || State != RaidState.Playing) return;
            readPartners(inputs);   // fun round 1: a dropped partner (Away) or one gone for good (Left), off the host's input
            if (State != RaidState.Playing) return;
            peelRunners();
            if (Mechs.Count == 1 && Tune.SoloEarlyPodArc > 0f && !earlyPodLaid && Truck.Arc >= Tune.SoloEarlyPodArc) { earlyPodLaid = true; layTruckPod(Truck.X - Truck.Dz * Tune.StopPodSide, Truck.Z + Truck.Dx * Tune.StopPodSide, 0f); }   // measurement only, off           // GDD-D195 (9)
            updateConvoyHazards();   // GDD-D195 (RaidConvoyHazards): this tick's pilot hits on the triggers, the tells, the fires
            if (Calm > 0) Calm = Math.Max(0, Calm - dt);
            if (Truck.Shield > 0) Truck.Shield = Math.Max(0, Truck.Shield - dt);
            if (shuntPend)
            {
                restT += dt;
                if (fieldClear() || restT >= Tune.RestClearAfter) { Calm = Math.Max(Calm, Tune.ShuntCalm); shuntPend = false; }
            }
            updateStop(dt, inputs);
            moveTruck(dt);
            if (CurStop < 0 && NextStop <= LastStopIdx && Truck.Arc >= stopArc(NextStop) - 0.01f) beginStop(NextStop);
            updateRace(dt); updateClamp(dt);   // GDD-D161 (RaidConvoyRace): the clock, overtime, the clamp (GDD-D182: no pickup)
            if (State != RaidState.Playing) { TruckMech.X = Truck.X; TruckMech.Y = Truck.Y; TruckMech.Z = Truck.Z; return; }   // impounded
            updateDrops(dt);
            updateExit(dt, inputs);
            TruckMech.X = Truck.X; TruckMech.Y = Truck.Y; TruckMech.Z = Truck.Z; TruckMech.Dead = !Truck.Alive;
        }

        bool anyNearTruck()
        {
            float r2 = NearR * NearR;
            foreach (var m in Mechs) if (!m.Dead && !IsAway(m.Idx) && (Dist2(m.X, m.Z, Truck.X, Truck.Z) <= r2 && Math.Abs(m.Y - Truck.Y) <= Tune.PayDy || OnDeck(m))) return true;   // an Away mech holds nothing (fun round 1); the dock's crane deck counts (1b)
            return false;
        }

        // No living enemy within RestClearR of the truck (a dropping one counts): the field is quiet enough for a rest to start.
        bool fieldClear()
        {
            float r2 = Tune.RestClearR * Tune.RestClearR;
            foreach (var e in Enemies) if (e.Alive && Dist2(e.X, e.Z, Truck.X, Truck.Z) <= r2) return false;
            return true;
        }

        // ---- the route and the truck

        float routeEnd => routeLen[Branch == 2 ? 1 : 0];

        void routeAt(int b, float arc, out float x, out float z, out float dx, out float dz)
        {
            var X = routeX[b]; var Z = routeZ[b];
            arc = Math.Max(0f, Math.Min(arc, X.Length - 1.001f));
            int i = (int)arc; float f = arc - i;
            x = X[i] + (X[i + 1] - X[i]) * f; z = Z[i] + (Z[i + 1] - Z[i]) * f;
            int j = Math.Min(X.Length - 1, i + 2), h = Math.Max(0, i - 1);
            dx = X[j] - X[h]; dz = Z[j] - Z[h]; float l = (float)Math.Sqrt(dx * dx + dz * dz);
            if (l > 1e-4f) { dx /= l; dz /= l; } else { dx = 0; dz = 1; }
        }

        /// <summary>The route point `arc` metres along the chosen branch (branch A until one is chosen).</summary>
        public void RoutePoint(float arc, out float x, out float z) { routeAt(Branch == 2 ? 1 : 0, arc, out x, out z, out _, out _); }

        internal void placeTruck(float arc)
        {
            Truck.Arc = arc;
            routeAt(Branch == 2 ? 1 : 0, arc, out float x, out float z, out float dx, out float dz);
            Truck.X = x; Truck.Z = z; Truck.Dx = dx; Truck.Dz = dz;
            Truck.Y = FloorAt(x, z, Tune.TruckR, Truck.Y);
        }

        // A mech stands at (x, z) on floor y: on the lane's floor, its body clear of walls, off the truck's box and 4 m from every mech placed before it.
        bool mechSpotFree(Mech m, float x, float z, float y)
        {
            if (Math.Abs(y - Truck.Y) > 3f || Blocked(x, z, y, Move.MechRadius, Move.MechHeight) || TruckGap(x, z) < Move.MechRadius + 0.5f) return false;
            foreach (var q in Mechs) { if (q == m) break; if (Dist2(q.X, q.Z, x, z) < 16f) return false; }
            return true;
        }

        internal void standNearTruck(Mech m, int i)
        {
            float px = -Truck.Dz, pz = Truck.Dx;                         // across the lane
            float side = (i % 2 == 0 ? 1 : -1) * (6f + (i / 2) * 5f);
            m.X = Truck.X - Truck.Dx * 8f + px * side; m.Z = Truck.Z - Truck.Dz * 8f + pz * side;
            m.Y = FloorAt(m.X, m.Z, Move.MechRadius, Truck.Y + 4f);
            if (!mechSpotFree(m, m.X, m.Z, m.Y))   // anomaly F10: in the 10 m pinch 6 m across is inside the lane wall; take the nearest lane node a mech fits on
            {
                int best = -1; float bd = 40f * 40f, tx = m.X, tz = m.Z;
                for (int k = 0; k < Nav.Count; k++)
                {
                    if (!Nav.Alive[k] || Math.Abs(Nav.NY[k] - Truck.Y) > 3f) continue;
                    float d = Dist2(Nav.NX[k], Nav.NZ[k], tx, tz);
                    if (d < bd && mechSpotFree(m, Nav.NX[k], Nav.NZ[k], FloorAt(Nav.NX[k], Nav.NZ[k], Move.MechRadius, Truck.Y + 0.5f))) { bd = d; best = k; }
                }
                if (best >= 0) { m.X = Nav.NX[best]; m.Z = Nav.NZ[best]; m.Y = FloorAt(m.X, m.Z, Move.MechRadius, Truck.Y + 0.5f); }
            } m.Vx = m.Vz = m.Vy = 0; m.Grounded = true; m.LedgeReady = true; m.LedgeCd = 0;
            m.AimX = Truck.X; m.AimY = m.Y + Move.EyeHeight; m.AimZ = Truck.Z;
            for (int k = 0; k < m.HistX.Length; k++) { m.HistX[k] = m.X; m.HistZ[k] = m.Z; }
        }

        // The arc the truck may reach this tick and why it stops there; then the move itself.
        void moveTruck(float dt)
        {
            float lim; byte why = 1;
            if (CurStop >= 0) { lim = StopLimit; why = StopWhy; }
            else if (NextStop <= LastStopIdx) lim = stopArc(NextStop);
            else lim = routeEnd;
            if (BarOn && BarArc - Tune.TruckR - 2f < lim) { lim = BarArc - Tune.TruckR - 2f; why = 2; }
            if (ClampOn) { lim = Truck.Arc; why = 6; }   // GDD-D161: a clamped truck stops (never rolls back); the clock keeps running
            bool near = anyNearTruck();
            if (near) nearT = Tune.NearGrace;
            else if (nearT > 0 && lastTruckRolling) { nearT -= dt; near = true; }
            else nearT = 0;
            float a = Truck.Arc; bool roll = false; byte w = 0;
            if (a >= lim - 1e-3f)
            {
                w = why; if (lim < a) lim = a;
                if (CurStop >= 0 && !near)   // the lift, the refuel and the dock wait on a pilot: with none near the chip says so
                {
                    var sk = Level.Mission.Stops[CurStop].Kind;
                    if (sk == StopKind.PlateStore || sk == StopKind.Refuel || sk == StopKind.Dock) w = 0;
                }
            }
            else if (!near) w = 0;
            else { roll = true; a = Math.Min(lim, a + Tune.TruckSpeed * dt); }
            if (ClampOn) w = 6;
            if (a > Truck.Arc) placeTruck(a);
            Truck.Rolling = roll; Truck.Why = roll ? (byte)0 : w;
            if (roll != lastTruckRolling || Truck.Why != lastTruckWhy)
            {
                lastTruckRolling = roll; lastTruckWhy = Truck.Why;
                Emit(HlEv.TruckMove, roll ? 1 : 0, Truck.Why, Truck.X, Truck.Y, Truck.Z, Truck.MaxArmor > 0 ? Truck.Armor / Truck.MaxArmor : 0f);
            }
        }

        // ---- the truck as a body (web feedback 2026-11-23): a box that mechs and ground enemies are pushed out of every tick, after Separate

        /// Plan distance from (x, z) to the truck's box: 0 on or inside it.
        public float TruckGap(float x, float z)
        {
            if (Truck == null) return float.MaxValue;
            float dx = x - Truck.X, dz = z - Truck.Z;
            float f = Math.Abs(dx * Truck.Dx + dz * Truck.Dz) - ConvoyTruck.HalfL, s = Math.Abs(dx * Truck.Dz - dz * Truck.Dx) - ConvoyTruck.HalfW;
            if (f <= 0f && s <= 0f) return 0f;
            f = Math.Max(0f, f); s = Math.Max(0f, s);
            return (float)Math.Sqrt(f * f + s * s);
        }

        /// The point of the truck's box nearest to (x, z) in plan (the point itself when inside).
        public void TruckNearest(float x, float z, out float nx, out float nz)
        {
            float dx = x - Truck.X, dz = z - Truck.Z;
            float f = Math.Max(-ConvoyTruck.HalfL, Math.Min(ConvoyTruck.HalfL, dx * Truck.Dx + dz * Truck.Dz));
            float s = Math.Max(-ConvoyTruck.HalfW, Math.Min(ConvoyTruck.HalfW, dx * Truck.Dz - dz * Truck.Dx));
            nx = Truck.X + Truck.Dx * f + Truck.Dz * s; nz = Truck.Z + Truck.Dz * f - Truck.Dx * s;
        }

        // A body of radius r inside the box grown by r is pushed out along the shallower of the two axes (the other one if that spot is walled). False: not inside.
        const float TruckSlideStep = 0.08f;   // metres a tick (about 5 m/s) a body pushed out of the truck's end slides toward its nearer side
        bool truckPushOut(ref float x, ref float z, float y, float r, float h)
        {
            float dx = x - Truck.X, dz = z - Truck.Z;
            float f = dx * Truck.Dx + dz * Truck.Dz, s = dx * Truck.Dz - dz * Truck.Dx;
            float hl = ConvoyTruck.HalfL + r, hw = ConvoyTruck.HalfW + r;
            if (Math.Abs(f) >= hl || Math.Abs(s) >= hw) return false;
            float pf = hl - Math.Abs(f), ps = hw - Math.Abs(s);
            float fx = Truck.X + Truck.Dx * (f >= 0f ? hl : -hl) + Truck.Dz * s, fz = Truck.Z + Truck.Dz * (f >= 0f ? hl : -hl) - Truck.Dx * s;   // out the nearer end
            float sx = Truck.X + Truck.Dx * f + Truck.Dz * (s >= 0f ? hw : -hw), sz = Truck.Z + Truck.Dz * f - Truck.Dx * (s >= 0f ? hw : -hw);   // out the nearer side
            bool sideFirst = ps <= pf;
            if (!sideFirst)
            {   // out an end: slide a step toward the nearer side too, so a body walking into the nose or tail rounds the corner instead of standing
                // there for good (playtest C2: a pilot behind the truck at stop 1 walking at the ring never got past; the softlock oracle logged it)
                float s2 = s + (s >= 0f ? 1f : -1f) * Math.Min(TruckSlideStep, hw - Math.Abs(s));
                float gx = Truck.X + Truck.Dx * (f >= 0f ? hl : -hl) + Truck.Dz * s2, gz = Truck.Z + Truck.Dz * (f >= 0f ? hl : -hl) - Truck.Dx * s2;
                if (!Blocked(gx, gz, y, r, h)) { fx = gx; fz = gz; }
            }
            float ax = sideFirst ? sx : fx, az = sideFirst ? sz : fz, bx = sideFirst ? fx : sx, bz = sideFirst ? fz : sz;
            if (!Blocked(ax, az, y, r, h)) { x = ax; z = az; return true; }
            if (!Blocked(bx, bz, y, r, h)) { x = bx; z = bz; return true; }
            return false;   // walled in both ways: leave it (the truck rolls on and frees it)
        }

        // Every living mech and grounded enemy within the truck's height band is pushed out of its box. Drones fly over it; snipers perch; latched,
        // climbing, fixed, carried and dropping bodies are not pushed (as Separate).
        void truckSolid()
        {
            if (Truck == null) return;
            float y0 = Truck.Y - 1f, y1 = Truck.Y + ConvoyTruck.BoxH;
            foreach (var m in Mechs)
            {
                if (m.Dead || m.Y >= y1 || m.Y + Move.MechHeight <= y0) continue;
                truckPushOut(ref m.X, ref m.Z, m.Y, Move.MechRadius, Move.MechHeight);
            }
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.Dropping || e.Kind == EnemyKind.Drone || e.Kind == EnemyKind.Sniper || e.Kind == EnemyKind.Boss || e.Fixed || e.Latch >= 0 || e.Climbing || Carried(e)) continue;
                if (e.Y >= y1 || e.Y + e.H <= y0) continue;
                truckPushOut(ref e.X, ref e.Z, e.Y, e.R, e.H);
            }
        }

        // The truck as a hunt target stands at the box point nearest the enemy about to think, so a ram, a bash or an orb is ranged to the truck's side,
        // not its centre (which the footprint keeps out of reach). Put back on the centre after the enemies have moved.
        void truckFace(Enemy b)
        {
            if (TruckMech == null || Truck == null) return;
            TruckNearest(b.X, b.Z, out TruckMech.X, out TruckMech.Z); TruckMech.Y = Truck.Y;
        }

        void truckCentre() { if (TruckMech != null && Truck != null) { TruckMech.X = Truck.X; TruckMech.Y = Truck.Y; TruckMech.Z = Truck.Z; } }

        // ---- the truck as a target

        // The enemy's hunted body: the nearest living mech, or the truck while it is no more than TruckAggro times farther (the stay-near anchor soaks for it). Any other raid: the nearest mech.
        internal Mech huntTarget(Enemy b)
        {
            var m = nearestPlayer(b.X, b.Z);
            if (Truck == null || !Truck.Alive || Delivered) return m;   // GDD-D175: a delivered truck is no longer a target
            if (ClamperId != 0 && b.Id == ClamperId) return TruckMech;   // GDD-D161: a clamper ignores mechs and walks to the truck
            if (b.Runner) return TruckMech;   // GDD-D195 (9): a door walker that runs for the truck, until a pilot hurts it or comes near (peelRunners, hitEnemy)
            if (b.Kind == EnemyKind.Drone) { var pm = PerchMech(b.X, b.Z); if (pm != null) return pm; }   // within PerchRange (review #7)   // GDD-D183 (EX-3): at the dock a drone hunts a pilot on the crane deck first
            if (m == null) return TruckMech;
            float k = Mechs.Count == 1 ? Tune.SoloTruckAggro : Tune.TruckAggro;   // fun round 1 (GF-4): a solo pilot inside the ring draws the fire
            return Dist2(b.X, b.Z, Truck.X, Truck.Z) <= Dist2(b.X, b.Z, m.X, m.Z) * k * k ? TruckMech : m;
        }

        // The flow goals gain the truck's node, so enemies hunting it walk to it.
        void convoyGoals(List<int> g) { if (Truck != null && Truck.Alive && !Delivered) g.Add(Nav.NodeAt(Truck.X, Truck.Y, Truck.Z)); }

        internal void hitTruck(float dmg, int by, float x, float y, float z)
        {
            if (Truck == null || !Truck.Alive || dmg <= 0 || Dev.God || Dev.TruckGod || Truck.Shield > 0 || Delivered) return;   // GDD-D175 (kr0, 2026-11-23): a delivered truck takes no damage (shots still stop on it)
            Truck.Armor -= dmg;
            Emit(HlEv.TruckHit, by, 0, x, y, z, dmg);
            if (Truck.Armor > 0) return;
            Truck.Armor = 0; Truck.Alive = false; Truck.Rolling = false;
            Emit(HlEv.TruckDown, 0, 0, Truck.X, Truck.Y, Truck.Z);
            State = RaidState.Lost; Banked = 0;   // kr0, 2026-11-16: a destroyed truck loses the raid at once; no resumes
            Emit(HlEv.RaidLost, Wave);
        }

        bool orbHitsTruck(Orb o)
        {
            if (Truck == null || !Truck.Alive || TruckGap(o.X, o.Z) > 0.5f || o.Y < Truck.Y - 1f || o.Y > Truck.Y + Tune.TruckH) return false;   // the box (web feedback 2026-11-23), was the TruckR cylinder
            hitTruck(OrbDamage(o), o.From, o.X, o.Y, o.Z);
            return true;
        }

        // A Bulwark's blow lands on the truck when the truck is in its arc and reach.
        void bashTruck(Enemy b)
        {
            if (Truck == null || !Truck.Alive) return;
            TruckNearest(b.X, b.Z, out float nx, out float nz);   // reach to the box's side (web feedback 2026-11-23), was BashHitR + TruckR from the centre
            if (TruckGap(b.X, b.Z) <= HlRoster.BashHitR && InFront(b, nx, nz)) hitTruck(HlRoster.BashDmg * b.DmgMul, b.Id, Truck.X, Truck.Y + 2f, Truck.Z);
        }

        void repairTruck(float share)
        {
            if (!Truck.Alive || share <= 0) return;
            Truck.Armor = Math.Min(Truck.MaxArmor, Truck.Armor + Truck.MaxArmor * share);
        }

        // ---- shooting a fixture: a firing mech whose aim line passes within r of (x, y, z) hurts it at the minigun's rate (GunDmg x GunRate); heavy hits do not count
        // (the barricade, the crane's hook and the quench valves are marks, not voxels). Returns the damage this tick and the mech that dealt it (-1 none).
        float shotAt(float x, float y, float z, float r, float dt, out int by)
        {
            by = -1; float dmg = 0;
            foreach (var p in Mechs)
            {
                if (p.Dead || !(p.Firing || p.Beaming) || p.Over > 0) continue;
                Muzzle(p, out float tx, out float ty, out float tz, Move);
                float dx = p.AimX - tx, dy = p.AimY - ty, dz = p.AimZ - tz, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                if (d < 1f) continue;
                float ux = dx / d, uy = dy / d, uz = dz / d;
                float t = Math.Max(0f, Math.Min(Move.GunRange, (x - tx) * ux + (y - ty) * uy + (z - tz) * uz));
                float qx = tx + ux * t - x, qy = ty + uy * t - y, qz = tz + uz * t - z;
                if (qx * qx + qy * qy + qz * qz > r * r) continue;
                if (!Los(tx, ty, tz, x, y, z)) continue;
                dmg += Move.GunDmg * Move.GunRate * dt; if (by < 0) by = p.Idx;
            }
            return dmg;
        }

        // ---- scrap and revives at a checkpoint

        float scrapScale => LevelScale.Scrap(Rules, LevelNo);

        void payAll(int amount)
        {
            // only a pilot with the truck is paid: within PayR (the point mech at a control sits farther out than the stay-near radius) and PayDy of it
            foreach (var q in Mechs)
                if (!q.Dead && (Dist2(q.X, q.Z, Truck.X, Truck.Z) <= Tune.PayR * Tune.PayR && Math.Abs(q.Y - Truck.Y) <= Tune.PayDy || OnDeck(q)))
                { q.Scrap += amount; Stats.At(q.Idx, Row).ScrapPay += amount; }
        }

        void makeCheckpoint(int phase, int stopForEvent)
        {
            Cp = new ConvoyCheckpoint { No = ++CheckpointNo, Next = NextStop, Phase = phase, Arc = Truck.Arc, Armor = Truck.Armor, Branch = Branch, Lifts = Lifts, Fill = DockFill, Loaded = Truck.Loaded, Act = Act };
            Emit(HlEv.Checkpoint, Cp.No, stopForEvent, Truck.X, Truck.Y, Truck.Z);
            // GDD-D152 (kr0 2026-11-20): down means down in a Convoy too; the free stand-up beside the truck runs only when a rule turns revives on
            // (a future rare item). A full wipe still goes back to the last checkpoint with everyone standing (convoyResume).
            if (!Rules.ReviveAtClear) return;
            // a down mech stands up beside the truck, free: its death only cost it the way to here
            int k = 0;
            foreach (var d in Mechs)
            {
                if (!d.Dead) { k++; continue; }
                standNearTruck(d, k++);
                ReviveReset(d); d.Armor = Revive.Armor(Rules, d.MaxArmor);
                Emit(HlEv.Revived, d.Idx, -1, d.X, d.Y, d.Z, 0);
            }
        }

        // EX-4 (and GF-2 of the race plan): the barricade's armour reads the pilots in the raid only (Mechs.Count), at the start and at every resume.
        float barricadeHp() => Tune.BarricadeHp * (Mechs.Count == 1 ? Tune.SoloBarricadeScale : 1f);   // GDD-D161: solo 0.5 (350)
        /// <summary>The barricade's full armour in this raid (the solo scale applied): the view's bar divides by it.</summary>
        public float BarricadeMax => barricadeHp();

        // Everyone is down. Before the delivery: back to the last checkpoint (the truck as it stood, the crew whole, the field cleared) while Resumes < min(MissionTune.MaxResumes,
        // MaxResumes), else the loss; MaxResumes is 0 (kr0 2026-11-21: a team wipe loses the mission), so the first wipe loses. After the delivery: the loss too (GDD-D161).
        // The truck's own death is the loss (hitTruck).
        internal bool convoyResume()
        {
            if (Truck == null || !Truck.Alive || Cp == null) return false;
            if (Delivered) return false;   // GDD-D161 (kr0, q-convoy-after-delivery-wipe): a wipe after the delivery loses the mission like any wipe
            if (Resumes >= Math.Min(Tune.MaxResumes, MaxResumes)) return false;   // a Convoy forgives MaxResumes crew wipes; the next is the loss
            Resumes++;
            Branch = Cp.Branch; Act = Cp.Act; Lifts = Cp.Lifts; DockFill = Cp.Fill; Truck.Loaded = Cp.Loaded;
            placeTruck(Cp.Arc); Truck.Armor = Math.Min(Truck.Armor, Cp.Armor); Truck.Shield = Tune.TruckShield;
            Enemies.RemoveAll(e => !(e.Site >= 0 && e.RespOf < 0 && stopOfGarrison(e.Site) >= Cp.Next));   // only the guards of the stops still ahead stay
            Orbs.Clear(); Lobs.Clear(); Quakes.Clear(); Shells.Clear(); Pods.Clear();
            resumeConvoyHazards(Cp.Next);   // anomaly F10: pools, hazards and shut doors back to the retried leg's start
            foreach (var g in Garrisons) if (stopOfGarrison(g.Id) < Cp.Next) { g.Alerted = false; g.Calm = 0; }
            int k = 0;
            foreach (var d in Mechs) { standNearTruck(d, k++); ReviveReset(d); d.Armor = Revive.Armor(Rules, d.MaxArmor); }
            NextStop = Cp.Next; CurStop = -1; Calm = Tune.StopLull; dropT = actInterval(); segCount = 0;
            resetStopState();
            // the last load is not a state of the checkpoint: a retried dock starts it afresh (and its Elite, drops and lock with it)
            LastLoadOn = false; DockLocked = false; dockEliteId = 0; dockDropT = 0; lastDrops = 0; lockT = 0; lockBroken = false; eliteHp = 0;
            // the retried leg replays its beats: the set ambushes, the newcomer, the snipers, the barricade (the branch A pay is not replayed)
            for (int leg = Math.Max(0, Cp.Next - 1); leg < legFired.Length; leg++) legFired[leg] &= 1024;
            if (Cp.Next <= 4) { bulwarkSpawned = false; sniperSpawned = false; if (Level.Mission.Barricade != null) { BarOn = true; BarHp = barricadeHp(); } }
            nearT = 0; shuntPend = false; restT = 0; restOn = false;
            if (Cp.Phase == 1 || Cp.Phase == 2) { NextStop = Cp.Next; beginStop(Cp.Next, true); }   // a lift or the dock's half: back inside the stop, as it stood
            Emit(HlEv.Checkpoint, Cp.No, Cp.Next, Truck.X, Truck.Y, Truck.Z, 1f);   // V 1: a resume
            RefreshFlow();
            return true;
        }

        int stopOfGarrison(int g) { for (int i = 0; i < stopGarr.Length; i++) if (stopGarr[i] == g) return i; return int.MaxValue; }

        // ---- the acts, segment drops and set ambushes

        float actInterval() => Act <= 1 ? Tune.SegmentDrop0 : Act == 2 ? Tune.SegmentDrop1 : Tune.SegmentDrop2;

        void startAct(int act)
        {
            Act = act; dropT = actInterval();
            Emit(HlEv.ActStart, act, 0, Truck.X, Truck.Y, Truck.Z);
        }

        // The wave of an act: act 1 is wave 1, act 2 wave 2, act 3 wave 3.
        void actCounts(float share, int wave, out int drones, out int walkers)
        {
            WaveTable.Counts(Rules, wave, LevelNo, null, out int d, out int w, out _);
            drones = (int)Math.Round(d * share); walkers = (int)Math.Round(w * share);
        }

        bool onBranchB => Branch == 2 && CurStop < 0 && curLeg == 4;

        void updateDrops(float dt)
        {
            if (Delivered || Act == 0) return;
            if (stopDrops(dt)) return;                                 // a stop that drops on its own (the slag spill, the dock's last load)
            if (!Truck.Rolling || Calm > 0 || CurStop >= 0) return;
            if ((dropT -= dt) <= 0)
            {
                dropT = onBranchB ? Tune.BranchBDropEvery : actInterval();
                bool solo3 = Mechs.Count == 1 && Act >= 3;   // measurement levers, off by default
                if (solo3 && Tune.SoloAct3Drops < 1f && Tune.SoloAct3Drops > 0f) dropT /= Tune.SoloAct3Drops;
                int legWalkers = 0; if (solo3 && Tune.SoloAct3LiveCap > 0) foreach (var e in Enemies) if (e.Alive && e.Kind == EnemyKind.Walker && e.Site < 0) legWalkers++;
                if (pieceWaits) dropT = 0.5f;   // GDD-D195 (11): the drop waits for the stagger, then lands
                else if (!(solo3 && Tune.SoloAct3LiveCap > 0 && legWalkers >= Tune.SoloAct3LiveCap)) { segmentDrop(); pieceLanded(); }
            }
            updateLegBeats();
        }

        // Which leg the truck is on: leg k runs from stop k to stop k+1. GDD-D161: a skipped stop's spot still splits the road, so the legs (and their set ambushes and
        // branch beats) keep their places while the truck rolls past it: leg k is the last skipped spot behind the truck.
        int curLeg { get { int k = NextStop - 1; while (k > 0 && StopSkipped(k) && Truck.Arc < stopArc(k) - 0.01f) k--; return k; } }

        void updateLegBeats()
        {
            int leg = curLeg;
            if (leg < 1 || leg >= LastStopIdx) return;                 // no ambush on the first leg: the weigh-gate is the first fight
            if (legRecipe[leg] == null)
            {
                int a = Rng.Range(0, Tune.AmbushRecipes), b = (a + 1 + Rng.Range(0, Tune.AmbushRecipes - 1)) % Tune.AmbushRecipes;
                legRecipe[leg] = new[] { a, b };                       // two different recipes: none twice in a leg
            }
            float a0 = stopArc(leg), a1 = stopArc(leg + 1), at = (Truck.Arc - a0) / Math.Max(1f, a1 - a0);
            for (int k = 0; k < 2 && k < Tune.AmbushesPerLeg; k++)
            {
                if ((legFired[leg] & (1 << k)) != 0 || at < (k == 0 ? Tune.AmbushAt1 : Tune.AmbushAt2)) continue;
                if (pieceWaits) break;
                legFired[leg] |= 1 << k;
                ambush(legRecipe[leg][k], leg); pieceLanded();
                break;
            }
            // the newcomers (GF-4): the first Bulwark stands in the avenue ahead on the stop 3 to 4 leg
            // GDD-D161 (GF-2): not solo unless SoloLeg3Bulwark (a solo pilot meets it in the act 3 drops)
            if (HlRoster.BulwarksOn && leg == 3 && !bulwarkSpawned && at >= 0.20f) { bulwarkSpawned = true; if (Mechs.Count > 1 || Tune.SoloLeg3Bulwark != 0) spawnAhead(EnemyKind.Bulwark, false, 50f, 0f); }
            // branch A is the heavy ambush: roof snipers both sides
            if (leg == 4 && Branch == 1 && (legFired[leg] & 4) == 0 && at >= 0.45f && !pieceWaits)
            {
                legFired[leg] |= 4; pieceLanded();
                for (int i = 0; i < 2; i++) if (sniperOnNow()) spawnSniper(); else spawnAhead(EnemyKind.Drone, false, 45f, 0f);
                spawnAhead(EnemyKind.Walker, false, 40f, 6f); spawnAhead(EnemyKind.Walker, false, 40f, -6f);
            }
            // branch B: the two sniper pings and the pod at the midpoint (the west road's open sightlines)
            if (leg == 4 && Branch == 2)
            {
                for (int k = 0; k < Tune.BranchBSniperPings; k++)
                    if ((legFired[leg] & (8 << k)) == 0 && at >= (k + 1) / (float)(Tune.BranchBSniperPings + 1) * 0.8f) { legFired[leg] |= 8 << k; if (sniperOnNow()) spawnSniper(); }
                if ((legFired[leg] & 2048) == 0 && at >= 0.5f) { legFired[leg] |= 2048; var pb = DistrictProfile.Foundry.PodPadB; layTruckPod(pb.CX, pb.CZ, Tune.BranchBPodRepair); }
            }
            // branch A pays and rests at its end (the rejoin)
            if (leg == 4 && Branch == 1 && (legFired[leg] & 1024) == 0 && at >= 0.97f)
            {
                legFired[leg] |= 1024;
                payAll((int)Math.Round(Tune.BranchAPay)); Calm = Math.Max(Calm, Tune.BranchALull);
            }
        }

        bool sniperOnNow() => reached >= 4;
        bool ticksOn => reached >= 5 || Act >= 3;

        // One segment drop: a small group from the act's table at 40 to 70 m from the truck on a node the walkers can reach.
        internal void segmentDrop(bool spire = false)
        {
            segCount++;
            int n = Tune.SegDropSize + Math.Max(0, Mechs.Count - 1);
            var kinds = new List<EnemyKind>();
            for (int i = 0; i < n; i++) kinds.Add(Act <= 1 ? (i % 3 == 2 ? EnemyKind.Walker : EnemyKind.Drone) : (i % 3 == 0 ? EnemyKind.Drone : EnemyKind.Walker));
            if (HlRoster.BulwarksOn && Act >= 3 && Tune.ActBulwarkEvery > 0 && segCount % Tune.ActBulwarkEvery == 0) kinds[kinds.Count - 1] = EnemyKind.Bulwark;
            if (ticksOn && segCount % 3 == 0) for (int i = 0; i < kinds.Count; i++) kinds[i] = EnemyKind.Tick;   // a tick pack now and then once the plate store is reached, or in act 3 (GDD-D161: after the fork)
            float wscale = Mechs.Count == 1 ? Tune.SoloLegWalkerScale * (lastDone < 2 ? Tune.SoloEarlyLegWalkers : 1f) * (Act >= 3 ? Tune.SoloAct3Drops : 1f) : 1f;
            if (wscale < 1f)   // round 2 sweep: fewer walkers on a solo pilot's legs (the drones stay)
            {
                int w = 0; foreach (var k in kinds) if (k == EnemyKind.Walker) w++;
                int keep = w == 0 ? 0 : Math.Max(1, (int)Math.Round(w * wscale));
                for (int i = kinds.Count - 1; i >= 0 && w > keep; i--) if (kinds[i] == EnemyKind.Walker) { kinds.RemoveAt(i); w--; }
            }
            bool clamp = clampDropDue() && clampFree;   // GDD-D161: the clamper leads (none when one is already out or a clamp is on, EX-10)
            if (clamp && kinds.Count > 1) kinds.RemoveAt(0);   // it lands on its own, ahead of the truck on the route (dropClamper); the rest as ever
            if (doorsOn && DoorSpawn(kinds) != null) { if (clamp) dropClamper(0); return; }   // GDD-D195 (1): out of a door ahead
            int c = pickAroundTruck(Tune.SegDropLo, Tune.SegDropHi, kinds.Contains(EnemyKind.Walker) || kinds.Contains(EnemyKind.Bulwark), spire);
            if (c < 0) return;
            spawnGroup(kinds, Nav.NX[c], Nav.NZ[c], Nav.NY[c]);
            if (clamp) dropClamper(0);
        }

        // A drop-in node lo to hi metres from the truck, 20 m or more from every mech, that a walker can reach; `spire` prefers the quay's north side. -1 when none.
        int pickAroundTruck(float lo, float hi, bool walks, bool spire)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                convoyCands.Clear();
                float clear = pass == 0 ? 20f : 0f;
                for (int n = 0; n < Nav.Count; n++)
                {
                    if (!Nav.Alive[n]) continue;
                    float d2 = Dist2(Nav.NX[n], Nav.NZ[n], Truck.X, Truck.Z);
                    if (d2 < lo * lo || d2 > hi * hi * (pass == 2 ? 2.25f : 1f)) continue;
                    if (spire && pass < 2 && Nav.NZ[n] < Truck.Z) continue;
                    if (walks && Nav.PathMetres(Flow, n) == float.MaxValue) continue;
                    bool near = false;
                    foreach (var q in Mechs) if (!q.Dead && Dist2(Nav.NX[n], Nav.NZ[n], q.X, q.Z) < clear * clear) { near = true; break; }
                    if (!near) convoyCands.Add(n);
                }
                if (convoyCands.Count > 0) return convoyCands[Rng.Range(0, convoyCands.Count)];
            }
            return -1;
        }

        // The node `n` when a walker fits on it; else the nearest alive node within 12 m of (cx, cz) it does fit on (the group's centre side first); else `n`. No draw.
        int openNodeNear(int n, float cx, float cz, float r = HlTune.WalkerRadius, float h = HlTune.WalkerHeight)
        {
            if (bodyFits(n, r, h)) return n;
            float lane = Truck != null ? Truck.Y : Nav.NY[n];
            int best = -1; float bd = 30f * 30f;   // review: 12 m left some M4 spots with no fit (the blocked node was kept); 30 m, same level
            for (int k = 0; k < Nav.Count; k++)
            {
                if (!Nav.Alive[k] || Math.Abs(Nav.NY[k] - lane) > 3f) continue;   // the lane's level (the first node may sit on a roof over it)
                float d = Dist2(Nav.NX[k], Nav.NZ[k], cx, cz);
                if (d < bd && bodyFits(k, r, h)) { bd = d; best = k; }
            }
            return best >= 0 ? best : n;
        }

        // A body (r, h) stands on node k on the lane's floor: its feet found from the truck's floor (a ledge over a kerb is not the lane), within 3 m of it, its box clear.
        bool bodyFits(int k, float r, float h)
        {
            float lane = Truck != null ? Truck.Y : Nav.NY[k];
            float feet = FloorAt(Nav.NX[k], Nav.NZ[k], r, lane + 0.5f);
            return Math.Abs(feet - lane) <= 3f && !Blocked(Nav.NX[k], Nav.NZ[k], feet, r, h);
        }

        // The group lands round a centre in a sunflower spiral, 4 m apart (a node under each, the centre's when there is none).
        List<Enemy> spawnGroup(List<EnemyKind> kinds, float cx, float cz, float cy, bool elite = false)
        {
            var made = new List<Enemy>();
            for (int i = 0; i < kinds.Count; i++)
            {
                float x, z; PackSlot(cx, cz, i, out x, out z);
                if (i > 0) { float k = 4f / HlRoster.TickPackSpread; x = cx + (x - cx) * k; z = cz + (z - cz) * k; }
                int n = Nav.NodeAt(x, cy, z);
                if (n < 0 || !Nav.Alive[n] || Math.Abs(Nav.NY[n] - cy) > 3f || Dist2(Nav.NX[n], Nav.NZ[n], cx, cz) > 100f) n = Nav.NodeAt(cx, cy, cz);
                if (n < 0) continue;
                if (kinds[i] != EnemyKind.Drone) { BodyOf(kinds[i], elite && i == 0 && kinds[i] == EnemyKind.Walker, out float br, out float bh); n = openNodeNear(n, cx, cz, br, bh); }   // M4 lane: a body that would stand inside a wall takes the nearest node it fits on
                made.Add(dropIn(kinds[i], elite && i == 0 && kinds[i] == EnemyKind.Walker, Nav.NX[n], Nav.NZ[n], Nav.NY[n]));
            }
            return made;
        }

        // One body `ahead` metres along the route (negative: behind), `side` metres across the lane.
        internal void spawnAhead(EnemyKind kind, bool elite, float ahead, float side)
        {
            if (doorsOn && kind != EnemyKind.Sniper && doorOne(kind, elite)) return;   // GDD-D195 (1): a door ahead, never behind the truck before the dock
            routeAt(Branch == 2 ? 1 : 0, Math.Max(0f, Math.Min(routeEnd - 2f, Truck.Arc + ahead)), out float x, out float z, out float dx, out float dz);
            x += -dz * side; z += dx * side;
            int n = Nav.NodeAt(x, Truck.Y, z);
            if (n < 0 || !Nav.Alive[n] || Dist2(Nav.NX[n], Nav.NZ[n], x, z) > 144f) n = pickAroundTruck(Math.Abs(ahead) * 0.6f, Math.Abs(ahead) * 1.4f + 10f, kind != EnemyKind.Drone, false);
            if (n < 0) return;
            if (kind != EnemyKind.Drone) { BodyOf(kind, elite, out float br, out float bh); n = openNodeNear(n, x, z, br, bh); }   // M4 lane: never a body inside a wall
            if (kind == EnemyKind.Tick) { dropIn(kind, false, Nav.NX[n], Nav.NZ[n], Nav.NY[n]); return; }
            dropIn(kind, elite, Nav.NX[n], Nav.NZ[n], Nav.NY[n]);
        }

        // The six recipes (GF-6). Newcomers a recipe wants but the raid has not reached yet drop as their predecessors.
        internal void ambush(int recipe, int leg)
        {
            int act = Math.Max(1, Act); bool bul = HlRoster.BulwarksOn && lastDone >= 3 && (leg != 3 || Mechs.Count > 1 || Tune.SoloLeg3Bulwark != 0), sn = reached >= 4, tk = ticksOn;   // GDD-D161 (GF-2): no Bulwark on the solo stop 3 to 4 leg
            int extra = Math.Max(0, Mechs.Count - 1);
            int pk = leg == 4 && Branch == 2 ? 9 : leg;
            float sx = Truck.X, sz = Truck.Z;
            var pockets = new List<int[]>();
            foreach (var a in Level.Mission.Ambush) if (a[0] == pk) pockets.Add(a);
            Emit(HlEv.AmbushDrop, recipe, leg, pockets.Count > 0 ? pockets[0][2] : sx, 0, pockets.Count > 0 ? pockets[0][4] : sz);
            switch (recipe)
            {
                case 0:   // roof pincer: walkers off both sides
                    for (int i = 0; i < pockets.Count && i < 2; i++) dropAtPocket(EnemyKind.Walker, pockets[i]);
                    for (int i = pockets.Count; i < 2; i++) spawnAhead(EnemyKind.Walker, false, 40f, i == 0 ? 8f : -8f);
                    for (int i = 0; i < extra + act - 1; i++) spawnAhead(EnemyKind.Drone, false, 45f, i % 2 == 0 ? 6f : -6f);
                    break;
                case 1:   // rear chase: drones close in behind the truck
                    for (int i = 0; i < 3 + extra; i++) spawnAhead(EnemyKind.Drone, false, -(35f + 4f * i), i % 2 == 0 ? 5f : -5f);
                    break;
                case 2:   // lane block: a wall of walkers (and the Bulwark, once seen) ahead in the lane
                    spawnAhead(bul ? EnemyKind.Bulwark : EnemyKind.Walker, false, 55f, 0f);
                    for (int i = 0; i < 1 + extra + act - 1; i++) spawnAhead(EnemyKind.Walker, false, 48f + 5f * i, i % 2 == 0 ? 5f : -5f);
                    break;
                case 3:   // flank pair: a walker and a drone off one side
                    { var p = pockets.Count > 0 ? pockets[segCount % pockets.Count] : null;
                      if (p != null) { dropAtPocket(EnemyKind.Walker, p); dropAtPocket(EnemyKind.Drone, p); } else { spawnAhead(EnemyKind.Walker, false, 40f, 8f); spawnAhead(EnemyKind.Drone, false, 40f, 8f); }
                      for (int i = 0; i < extra + act - 1; i++) spawnAhead(EnemyKind.Drone, false, 50f, -7f); }
                    break;
                case 4:   // sniper and screen: a roof sniper (a drone before the snipers arrive) behind two drones
                    if (sn) spawnSniper(); else spawnAhead(EnemyKind.Drone, false, 55f, 7f);
                    for (int i = 0; i < 2 + extra; i++) spawnAhead(EnemyKind.Drone, false, 42f, i % 2 == 0 ? 4f : -4f);
                    break;
                default:  // tick rush: a pack runs down the lane
                    for (int i = 0; i < 4 + extra; i++) spawnAhead(tk ? EnemyKind.Tick : EnemyKind.Drone, false, 45f, (i - 1.5f) * 3f);
                    break;
            }
        }

        void dropAtPocket(EnemyKind kind, int[] p)
        {
            if (doorsOn && doorOne(kind, false)) return;   // GDD-D195 (1): the doors are the side openings
            int n = Nav.NodeAt(p[2], p[3], p[4]);
            if (n < 0 || !Nav.Alive[n]) n = pickAroundTruck(35f, 60f, kind != EnemyKind.Drone, false);
            if (n >= 0) dropIn(kind, false, Nav.NX[n], Nav.NZ[n], Nav.NY[n]);
        }

        // A repair pod for the truck: it lands on the pad after its marker; a mech that takes it is repaired as by any pod and the truck regains `share` of its armour.
        void layTruckPod(float x, float z, float share)
        {
            int n = Nav.NodeAt(x, Truck.Y, z);
            if (n < 0 || !Nav.Alive[n]) n = nearestNode(x, z);
            if (n < 0) return;
            var o = new Pod { Id = ++podIds, Type = PodType.Repair, X = Nav.NX[n], Y = Nav.NY[n], Z = Nav.NZ[n], T = Tune.PodLandAfter, TruckShare = share };
            Pods.Add(o); PodsDropped++;
            Emit(HlEv.PodMarker, o.Id, (int)o.Type, o.X, o.Y, o.Z, o.T);
        }

        // ---- the extraction ring after the delivery

        void updateExit(float dt, PilotInput[] inputs)
        {
            if (!ExitLit) return;
            bool any = false;
            for (int i = 0; i < Mechs.Count; i++)
            {
                var m = Mechs[i];
                if (m.Dead || inputs == null || i >= inputs.Length || !inputs[i].Using || Dist2(m.X, m.Z, ExitX, ExitZ) > Tune.ExitR * Tune.ExitR) continue;
                any = true;
            }
            exitT = any ? exitT + dt : 0f;
            if (exitT >= Tune.ExitHold) extract();
        }

        // ---- hash (a Convoy only: every other raid hashes as before)

        void HashConvoy(ref StateHasher h)
        {
            if (Truck == null) return;
            h.U(0xC0A0); var t = Truck;
            h.F(t.X); h.F(t.Y); h.F(t.Z); h.F(t.Arc); h.F(t.Armor); h.F(t.MaxArmor); h.F(t.Shield); h.B(t.Alive); h.B(t.Loaded); h.B(t.Rolling); h.U(t.Why);
            h.U((ulong)Branch); h.U((ulong)(Act)); h.F(Calm); h.F(dropT); h.U((ulong)segCount); h.U((ulong)(lastDone + 1)); h.U((ulong)reached);
            h.U((ulong)CheckpointNo); h.U((ulong)Resumes); h.B(Delivered); h.B(ExitLit); h.F(exitT);
            h.B(bulwarkSpawned); h.B(sniperSpawned); h.B(tickSpawned); h.B(eliteOn);
            h.F(nearT); h.F(restT); h.B(restOn); h.B(shuntPend);
            foreach (var lr in legRecipe) if (lr != null) { h.U((ulong)(lr[0] + 1)); h.U((ulong)(lr[1] + 1)); } else h.U(0);
            foreach (int f in legFired) h.U((ulong)f);
            if (Mechs.Count == 1 && Tune.SoloAct3Stagger > 0f) h.F(pieceT);   // solo only: a team's hash does not carry it
            if (Cp != null) { h.U((ulong)Cp.No); h.U((ulong)Cp.Next); h.U((ulong)Cp.Phase); h.F(Cp.Arc); h.F(Cp.Armor); h.U((ulong)Cp.Branch); h.U((ulong)Cp.Lifts); h.F(Cp.Fill); h.B(Cp.Loaded); h.U((ulong)Cp.Act); }
            HashStops(ref h);
            HashRace(ref h);
            HashDoors(ref h);          // GDD-D195: only when the map has doors
            HashConvoyHazards(ref h);  // GDD-D195: only once a hazard has been tripped
        }
    }
}
