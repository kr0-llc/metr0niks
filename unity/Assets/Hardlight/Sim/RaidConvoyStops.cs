using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // The Convoy's stop machine (GDD-D132, build plan slice 4): the truck arrives at a stop's spot, the stop's handler runs (one per StopKind),
    // and clearing it is a checkpoint. Stop numbers are city planning section 12's: 0 the depot, 1 weigh-gate (Capture), 2 furnace gate (CraneGate),
    // 3 rail crossing (held control), 4 fork (Branch), 5 plate store (Loading), 6 refuel, 7 slag spill, 8 quay gate, 9 the dock.
    public sealed partial class Raid
    {
        public int NextStop, CurStop = -1;                     // the next stop to begin; the stop being worked (-1 none)
        public float StopLimit; public byte StopWhy = 1;       // the farthest arc the truck may roll while a stop is worked, and why it holds there
        public float StopT;                                    // the stop's progress in seconds (ring, hold, lift, refuel)
        public float DockFill;                                 // 0 to 1
        public int Lifts;                                      // plate store lifts done
        public bool BarOn; public float BarHp, BarArc;         // the lane barricade
        public bool LastLoadOn, DockLocked;
        public float[] ValveHp; public int ValvesBroken; public float CrustMoved;
        public int LastStopIdx => Level.Mission.Stops.Length - 1;

        float cont, gateT, halfT, hookT, liftT, refuelT, spillDropT, dockDropT, crustArc0, lockT, eliteHp; int halfN, liftPhase, liftLo, liftHi, dockEliteId, spillDrops, lastDrops;
        bool lockBroken;
        bool pinged, shieldGiven, hookDown, ckDock;
        int dockGate;                                          // GDD-D183 (EX-4): the gate the next last-load surge comes through (0 west, 1 east)

        void initStops(MissionLayout m)
        {
            NextStop = 0; CurStop = -1; BarOn = m.Barricade != null; BarHp = Tune.BarricadeHp; BarArc = m.BarricadeArc;
            ValveHp = new float[m.Valves.Length];
        }

        float stopArc(int i) => Level.Mission.Stops[i].Arc;   // GDD-D183: one route (branch A); ArcB is the gen tests' only

        void resetStopState()
        {
            StopT = 0; cont = 0; gateT = 0; halfT = 0; halfN = 0; liftT = 0; liftPhase = 0; refuelT = 0; pinged = false; shieldGiven = false;
            dockGate = 0; spillDropT = 0; dockDropT = 0; ckDock = false; spillDrops = 0; lastDrops = 0; lockT = 0; lockBroken = false; eliteHp = 0; restT = 0; restOn = false;
        }

        int placeGarrison(int stop, int wave, float share, bool bulwark)
        {
            var st = Level.Mission.Stops[stop];
            var g = AddGarrison(st.Plaza.CX, st.Plaza.CZ);
            if (Mechs.Count == 1) g.Mul = Tune.SoloStopRespMul;   // R1 (GDD-D169 tuning): a solo stop calls its response slower and fewer at once; co-op stays 1
            WaveTable.Counts(Rules, wave, LevelNo, null, out int dr, out int wk, out int el);
            if (Mechs.Count == 1) share *= Tune.SoloGarrisonScale;   // a solo pilot's garrison is smaller
            dr = (int)Math.Round(dr * share); wk = (int)Math.Round(wk * share);
            if (share >= 1f && wave >= 3) wk += el;
            var kinds = new List<EnemyKind>();
            for (int i = 0; i < dr; i++) kinds.Add(EnemyKind.Drone);
            for (int i = 0; i < wk; i++) kinds.Add(EnemyKind.Walker);
            if (bulwark && HlRoster.BulwarksOn) kinds.Add(EnemyKind.Bulwark);
            if (kinds.Count == 0) kinds.Add(EnemyKind.Drone);
            for (int k = 0; k < kinds.Count; k++)
            {
                float px = st.Plaza.CX, pz = st.Plaza.CZ;
                if (st.Posts != null && st.Posts.Length > 0) { var p = st.Posts[k % st.Posts.Length]; px = p[0] + 0.5f + (k / st.Posts.Length) * 4f; pz = p[2] + 0.5f; }
                float y = FloorAt(px, pz, 3f, 8f);
                if (Blocked(px, pz, y, 2.6f, 7f))   // round 2 step 2: M4's walls moved; a post (or a later guard's 4 m step) inside one goes to the nearest live nav node
                {
                    int n = Nav.NodeAt(px, y, pz);
                    if (n < 0 || !Nav.Alive[n] || Math.Abs(Nav.NY[n] - y) > 3f) n = nearestNode(px, pz);
                    if (n >= 0 && Math.Abs(Nav.NY[n] - y) <= 3f) n = openNodeNear(n, px, pz);   // review: same level only, and a node a walker fits on (openNodeNear's clearance)
                    if (n >= 0 && Math.Abs(Nav.NY[n] - y) <= 3f && Dist2(Nav.NX[n], Nav.NZ[n], px, pz) <= 400f) { px = Nav.NX[n]; pz = Nav.NZ[n]; y = Nav.NY[n]; }
                }
                AddGuard(g, kinds[k], false, px, y, pz, k);
            }
            return g.Id;
        }

        bool garrisonAlive(int stop)
        {
            int g = stopGarr[stop]; if (g < 0) return false;
            foreach (var e in Enemies) if (e.Alive && e.Site == g && e.RespOf < 0) return true;
            return false;
        }

        // GDD-D195 (8), deep playtest round 1: a gate cleared while two Riot Captains stood on its plaza. They were Crackdown patrol Elites, not the gate's
        // garrison (the furnace gate's garrison is wave 1, no Elite), and garrisonAlive counts only the stop's own Site. Any living ground enemy (walker,
        // Elite, Bulwark, boss; not a drone, tick or sniper) on the plaza, padded StopAreaPad, now holds the console as a guard does, and so does any living
        // Elite within StopEliteHold (15 m) of the console.
        internal bool strayInStop(int stop)
        {
            var st = Level.Mission.Stops;
            if (stop < 0 || stop >= st.Length) return false;
            var a = st[stop].Plaza; float pad = Tune.StopAreaPad;
            var c = st[stop].Controls != null && st[stop].Controls.Length > 0 ? st[stop].Controls[0] : null;
            float eh = Tune.StopEliteHold;
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.Dropping) continue;
                if (e.Elite && c != null && Dist2(e.X, e.Z, c[0], c[2]) <= eh * eh) return true;   // a Captain within StopEliteHold of the console
                if (e.RespOf >= 0 || a.W <= 0 || a.D <= 0) continue;
                if (e.Kind != EnemyKind.Walker && e.Kind != EnemyKind.Bulwark && e.Kind != EnemyKind.Boss) continue;
                if (e.X >= a.X0 - pad && e.X < a.X1 + pad && e.Z >= a.Z0 - pad && e.Z < a.Z1 + pad) return true;
            }
            return false;
        }

        float holdScale => Mechs.Count == 1 ? Tune.SoloHoldScale : 1f;
        /// <summary>Fun round 1: the dock's unload seconds and the last load's drops, by pilots in the mission (EX-2).</summary>
        public float DockUnloadTime => Mechs.Count == 1 ? Tune.DockUnloadSolo : Tune.DockUnload;
        public int LastLoadDropsMax => Mechs.Count == 1 ? Tune.LastLoadDropsCapSolo : Tune.LastLoadDropsCap;

        // ---- begin and done

        void beginStop(int i, bool resumed = false)
        {
            var st = Level.Mission.Stops[i];
            CurStop = i; reached = Math.Max(reached, i);
            StopLimit = Truck.Arc; StopWhy = 1;
            if (!resumed) resetStopState(); else { StopT = 0; shieldGiven = false; liftPhase = 0; liftT = 0; }
            Emit(HlEv.StopStart, i, (int)st.Kind, Truck.X, Truck.Y, Truck.Z);
            switch (st.Kind)
            {
                case StopKind.Fork: case StopKind.Checkpoint:   // GDD-D183: checkpoint 2 keeps the fork's calm and sniper
                    if (!resumed) { Calm = Math.Max(Calm, Tune.ForkCalm); if (!sniperSpawned) { sniperSpawned = true; if (st.Kind == StopKind.Checkpoint && st.Controls.Length > 0) spawnRingSniper(st.Controls[0]); else spawnSniper(); } }
                    break;
                case StopKind.SlagSpill:
                    if (Act < 3) startAct(3);
                    var P = DistrictProfile.Foundry; var q = Branch == 2 ? FoundryGen.BranchB(P) : P.ConvoyRoute;
                    crustArc0 = FoundryGen.ArcMm(q, 416, 242, P.FilletR) / 1000f;
                    float hp = Tune.ValveHp * LevelScale.WalkerHp(Rules, LevelNo);
                    for (int v = 0; v < ValveHp.Length; v++) ValveHp[v] = hp;
                    ValvesBroken = 0; CrustMoved = 0; spillDropT = Tune.SegmentDrop2;
                    break;
                case StopKind.Refuel:
                    var pp = DistrictProfile.Foundry.PodPad; layTruckPod(pp.CX, pp.CZ, 0f);
                    break;
                case StopKind.Dock:
                    if (!resumed) { DockFill = 0f; raceDockReached(); }   // GDD-D161: reaching the dock adds a stop's time (the unloading)
                    ckDock = DockFill >= Tune.DockCheckpointAt;
                    break;
            }
        }

        void stopDone(int i)
        {
            var kind = Level.Mission.Stops[i].Kind;
            if (kind == StopKind.Dock) { deliver(); return; }
            int pay = (int)Math.Round(Tune.StopPay * scrapScale);
            payAll(pay); repairTruck(Tune.RaceStopRepair);   // GDD-D161 (plan R3); GDD-D195 (8): a third of 0.25
            if (Tune.StopPilotPod != 0) layTruckPod(Truck.X - Truck.Dz * Tune.StopPodSide, Truck.Z + Truck.Dx * Tune.StopPodSide, 0f);   // GDD-D195 (8): a field repair for the pilots, none for the truck
            Emit(HlEv.StopDone, i, pay, Truck.X, Truck.Y, Truck.Z);
            lastDone = i; NextStop = nextLiveStop(i + 1); CurStop = -1; Calm = Math.Max(Calm, Tune.StopLull);   // GDD-D161: the truck rolls past a skipped stop
            if (i == Tune.ActStart1) { shuntPend = true; restT = 0; startAct(2); }   // the shunt calm starts on a clear field or after RestClearAfter
            else if (i == Tune.Act3After && Act < 3) startAct(3);                    // GDD-D161: act 3 from the fork
            raceStopDone(i);                                                         // the stop's time on the clock; the pickup after the fork
            makeCheckpoint(0, i);
        }

        void deliver()
        {
            if (Delivered) return;
            Delivered = true; CurStop = -1; NextStop = LastStopIdx + 1;
            int pay = (int)Math.Round(Rules.ConvoyDelivery * scrapScale);
            payAll(pay);
            raceDelivered();   // GDD-D161: the clock stops and the time left pays
            var d = Level.Mission.Dock; ExitX = d[0] + Tune.ExitDx; ExitZ = d[2] + Tune.ExitDz; ExitLit = true;
            Emit(HlEv.ConvoyDelivered, pay, 0, ExitX, Truck.Y, ExitZ);
        }

        // ---- the tick

        void updateBarricade(float dt)
        {
            if (!BarOn) return;
            var b = Level.Mission.Barricade;
            BarHp -= shotAt(b[0], Truck.Y + 2f, b[2], Tune.BarricadeHitR, dt, out _);
            if (BarHp <= 0) { BarOn = false; Emit(HlEv.BarricadeDown, 0, 0, b[0], Truck.Y, b[2]); }
        }

        void startShield() { if (!shieldGiven && Mechs.Count == 1) Truck.Shield = Tune.TruckShield; shieldGiven = true; }

        void updateStop(float dt, PilotInput[] inputs)
        {
            updateBarricade(dt);
            if (CurStop < 0) return;
            var st = Level.Mission.Stops[CurStop];
            switch (st.Kind)
            {
                case StopKind.Depot: depot(dt, inputs); break;
                case StopKind.Capture:
                    if (ring(st.Controls[0], Tune.CaptureR, Tune.CaptureTime * holdScale, dt, 0)) stopDone(CurStop);
                    break;
                case StopKind.CraneGate: case StopKind.QuayGate: gate(st, dt, inputs); break;
                case StopKind.RailCrossing: rail(st, dt); break;
                case StopKind.Checkpoint:   // GDD-D183 (2): checkpoint 2, the rail crossing's held ring (no train)
                    if (ring(st.Controls[0], st.ControlR != null && st.ControlR.Length > 0 ? st.ControlR[0] : Tune.ControlR, Tune.ControlHold * holdScale, dt, 2)) stopDone(CurStop);
                    break;
                case StopKind.PlateStore: plate(dt); break;
                case StopKind.Refuel:
                    restT += dt; if (!restOn && (fieldClear() || restT >= Tune.RestClearAfter)) restOn = true;   // the rest starts on a clear field or after RestClearAfter
                    if (restOn && anyNearTruck()) { refuelT += dt; repairTruck(Tune.RefuelRepair * dt / Tune.RefuelTime); }
                    StopT = refuelT; Emit(HlEv.StopProgress, CurStop, 5, 0, 0, 0, Math.Min(1f, refuelT / Tune.RefuelTime));
                    if (refuelT >= Tune.RefuelTime) stopDone(CurStop);
                    break;
                case StopKind.SlagSpill: spill(dt); break;
                case StopKind.Dock: dock(dt); break;
            }
        }

        void depot(float dt, PilotInput[] inputs)
        {
            StopT += dt;
            bool hold = false;
            for (int i = 0; i < Mechs.Count; i++)
                if (!Mechs[i].Dead && inputs != null && i < inputs.Length && inputs[i].Using && TruckGap(Mechs[i].X, Mechs[i].Z) <= ConvoyTruck.UseGap) hold = true;   // the cab's reach from the truck's box (web feedback 2026-11-23: the box keeps a mech out of ConsoleR of the centre)
            gateT = hold ? gateT + dt : 0f;
            if (gateT >= Tune.DepotHold || StopT >= Tune.LoadOutWait) { CurStop = -1; NextStop = 1; startAct(1); raceStart(); }   // GDD-D161: the IMPOUND clock starts as the truck leaves
        }

        // The ring rule (Capture and HeldControl): progress never drains and persists when the pilot steps away; an enemy in the ring (under RingHeightCap above the ground) freezes it;
        // a contesting enemy is pinged after RingTraceAt s and the ring gains RingCredit s at RingCreditAt s contested. True when `need` seconds are in.
        bool ring(int[] c, float r, float need, float dt, int kindB)
        {
            bool mechIn = false, contested = false;
            foreach (var m in Mechs) if (!m.Dead && !IsAway(m.Idx) && Dist2(m.X, m.Z, c[0], c[2]) <= r * r) { mechIn = true; break; }
            float gy = FloorAt(c[0], c[2], 2f, c[1] + 4f);   // the ground under the ring: the street may sit a metre over the mark
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.Dropping || Dist2(e.X, e.Z, c[0], c[2]) > r * r) continue;
                float h = e.Y - (e.Kind == EnemyKind.Drone ? HlTune.DroneHover : 0f) - gy;
                if (h <= Tune.RingHeightCap) { contested = true; break; }
            }
            StopWhy = contested ? (byte)3 : (byte)1;
            if (contested)
            {
                if (mechIn)
                {
                    cont += dt;
                    if (cont >= Tune.RingTraceAt && !pinged)
                    {
                        pinged = true;
                        foreach (var e in Enemies)
                            if (e.Alive && !e.Dropping && Dist2(e.X, e.Z, c[0], c[2]) <= r * r) { e.Ping = HlTune.PingTime; Emit(HlEv.Pinged, e.Id, -1, e.X, e.CentreY, e.Z, HlTune.PingTime); }
                    }
                    if (cont >= Tune.RingCreditAt) { StopT += Tune.RingCredit; cont = 0; pinged = false; }
                }
            }
            else if (mechIn) { if (StopT <= 0) startShield(); StopT += dt; cont = 0; pinged = false; }
            Emit(HlEv.StopProgress, CurStop, kindB, c[0], c[1], c[2], Math.Min(1f, StopT / need));
            return StopT >= need;
        }

        void gate(Stop st, float dt, PilotInput[] inputs)
        {
            var c = st.Controls[0];
            if (st.Kind == StopKind.CraneGate && !hookDown)
            {
                var h = Level.Mission.CraneHook;
                float d = shotAt(h[0], h[1], h[2], Tune.HookHitR, dt, out int by);
                if (d > 0 && (hookT += dt) >= Tune.HookTime)
                {
                    hookDown = true; Emit(HlEv.CraneHookDown, 1, 0, h[0], h[1], h[2]);
                    var r = DistrictProfile.Foundry.CraneDrop;
                    foreach (var e in Enemies) if (e.Alive && e.X >= r.X0 && e.X <= r.X1 && e.Z >= r.Z0 && e.Z <= r.Z1) hitEnemy(e, Tune.CraneDropDmg, by, HitKind.Collapse, Grade.None);
                }
            }
            if (garrisonAlive(CurStop) || strayInStop(CurStop)) { StopWhy = 5; return; }   // GDD-D195 (8): a Captain or stray walker on the plaza holds the console too
            if (st.Kind == StopKind.CraneGate && Mechs.Count == 1 && Tune.SoloGateRespEnd > 0f) endGateResponse(CurStop);
            StopWhy = 1;
            bool hold = false;
            for (int i = 0; i < Mechs.Count; i++)
                if (!Mechs[i].Dead && inputs != null && i < inputs.Length && inputs[i].Using && Dist2(Mechs[i].X, Mechs[i].Z, c[0], c[2]) <= Tune.ConsoleR * Tune.ConsoleR) hold = true;
            if (hold) startShield();
            gateT = hold ? gateT + dt : 0f; StopT = gateT;
            Emit(HlEv.StopProgress, CurStop, 1, c[0], c[1], c[2], Math.Min(1f, gateT / Tune.GateHold));
            if (gateT >= Tune.GateHold) stopDone(CurStop);
        }

        // R3 (GDD-D169 tuning, solo only): the gate has fallen, so its site calls no more help (the drones already in stay).
        void endGateResponse(int stop)
        {
            int gi = stopGarr[stop]; if (gi < 0) return;
            var g = Garrisons[gi]; if (g.RespCount < Tune.ResponseMax) g.RespCount = Tune.ResponseMax;
        }

        // The rail crossing: the signal box's ring held ControlHold s while two half-waves come off the spur's ends StopWaveStagger apart; then the train is shunted.
        void rail(Stop st, float dt)
        {
            var c = st.Controls[0];
            bool done = ring(c, Tune.ControlR, Tune.ControlHold * holdScale, dt, 2);
            if (StopT > 0 || halfN > 0)
            {
                halfT += dt;
                if (halfN < 2 && halfT >= halfN * Tune.StopWaveStagger)
                {
                    int w = Math.Max(1, Act);
                    actCounts(Tune.HalfWaveShare, w, out int d, out int k);
                    d += Math.Max(0, Mechs.Count - 1); if (d + k < 2) d = 2 - k;
                    var kinds = new List<EnemyKind>(); for (int a = 0; a < d; a++) kinds.Add(EnemyKind.Drone); for (int a = 0; a < k; a++) kinds.Add(EnemyKind.Walker);
                    var t = Level.Mission.Train; float dz = (DistrictProfile.Foundry.TrainLen / 2 + 24) * (halfN == 0 ? 1 : -1);
                    int n = Nav.NodeAt(t[0], 0, t[2] + dz);
                    if (n >= 0) spawnGroup(kinds, Nav.NX[n], Nav.NZ[n], Nav.NY[n]);
                    halfN++;
                }
            }
            if (done) { Emit(HlEv.TrainShunt, 0, 0, c[0], c[1], c[2], Tune.ShuntCalm); stopDone(CurStop); }
        }

        // The plate store: LoadLifts crane lifts; a lift runs only while a mech is within ConvoyNearR of the truck, the next starts when the last lift's wave is dead.
        /// The plate store's lift wave still alive after a lift has filled (the stop waits for it): how many, and the nearest to (x, z).
        /// A read for the HUD (playtest 2026-11-21: "DEFEND THE LIFT" over a full bar never said that the wave, a rooftop sniper too, must die). Not hashed.
        public int LiftWaveLeft(float x, float z, out Enemy nearest)
        {
            nearest = null; int n = 0; float bd = float.MaxValue;
            if (Truck == null || CurStop < 0 || liftPhase != 2 || Level.Mission.Stops[CurStop].Kind != StopKind.PlateStore) return 0;
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.Id <= liftLo || e.Id > liftHi) continue;
                n++; float d = Dist2(e.X, e.Z, x, z); if (d < bd) { bd = d; nearest = e; }
            }
            return n;
        }

        void plate(float dt)
        {
            var pk = Level.Mission.LiftPockets;
            if (liftPhase == 0)
            {
                if (Lifts >= Tune.LoadLifts) { Truck.Loaded = true; stopDone(CurStop); return; }
                int k = Lifts; var kinds = new List<EnemyKind>();
                actCounts(1f, 2, out int d, out int w); d += Math.Max(0, Mechs.Count - 1);
                for (int a = 0; a < d; a++) kinds.Add(k == 1 && a < 3 ? EnemyKind.Tick : EnemyKind.Drone);
                for (int a = 0; a < w; a++) kinds.Add(EnemyKind.Walker);
                var made = new List<Enemy>();
                if (pk != null && pk.Length > 0) { var p = pk[Math.Min(k, pk.Length - 1)]; made = spawnGroup(kinds, p[0], p[2], p[1]); }
                if (made.Count == 0)   // no pocket (or no node under it): the wave lands round the truck instead, never nowhere
                {
                    int c = pickAroundTruck(Tune.SegDropLo, Tune.SegDropHi, true, false);
                    if (c >= 0) made = spawnGroup(kinds, Nav.NX[c], Nav.NZ[c], Nav.NY[c]);
                }
                liftLo = made.Count > 0 ? made[0].Id - 1 : EnemyIds;   // the wave is the ids from the first body of the group through the sniper's
                if (k == 2) spawnSniper();
                liftHi = EnemyIds; liftPhase = 1; liftT = 0; StopT = 0;
                Emit(HlEv.LiftStart, k + 1, 0, Truck.X, Truck.Y, Truck.Z, Tune.LoadLiftTime * holdScale);
                startShield();
                return;
            }
            if (liftPhase == 1)
            {
                if (anyNearTruck()) liftT += dt;
                float need = Tune.LoadLiftTime * holdScale;
                Emit(HlEv.StopProgress, CurStop, 3, Truck.X, Truck.Y, Truck.Z, Math.Min(1f, liftT / need));
                if (liftT < need) return;
                Lifts++; liftPhase = 2;
                if (Lifts < Tune.LoadLifts) makeCheckpoint(1, -1);
                return;   // the last lift too waits for its wave to clear before the stop is done
            }
            bool waveAlive = false;
            foreach (var e in Enemies) if (e.Alive && e.Id > liftLo && e.Id <= liftHi) { waveAlive = true; break; }
            if (waveAlive) return;
            if (Lifts >= Tune.LoadLifts) { Truck.Loaded = true; stopDone(CurStop); return; }
            liftPhase = 0; shieldGiven = false;
        }

        void spill(float dt)
        {
            var v = Level.Mission.Valves;
            if (ValvesBroken < ValveHp.Length)
            {
                StopWhy = 4;
                for (int i = 0; i < ValveHp.Length; i++)
                {
                    if (ValveHp[i] <= 0) continue;
                    float d = shotAt(v[i][0], Truck.Y + 1.5f, v[i][2], Tune.ValveHitR, dt, out _);
                    if (d > 0) startShield();
                    ValveHp[i] -= d;
                    if (ValveHp[i] <= 0) { ValvesBroken++; Emit(HlEv.ValveBroken, i, 0, v[i][0], Truck.Y, v[i][2]); }
                }
                StopLimit = Truck.Arc; return;
            }
            CrustMoved = Math.Min(Tune.SpillLen, CrustMoved + Tune.CrustSpeed * dt);
            Emit(HlEv.CrustStep, 0, 0, 0, 0, 0, CrustMoved);
            StopLimit = Math.Max(Truck.Arc, crustArc0 + CrustMoved - Tune.TruckR); StopWhy = 4;
            if (CrustMoved >= Tune.SpillLen) stopDone(CurStop);
        }

        void dock(float dt)
        {
            bool contest = false;
            foreach (var e in Enemies)
                if (e.Alive && !e.Dropping && Dist2(e.X, e.Z, Truck.X, Truck.Z) <= Tune.DockContestR * Tune.DockContestR) { contest = true; break; }
            StopWhy = contest ? (byte)3 : (byte)1;
            bool eliteAlive = false; float hpNow = 0;
            foreach (var e in Enemies) if (e.Alive && e.Id == dockEliteId) { eliteAlive = true; hpNow = e.Hp; break; }
            bool lockOn = LastLoadOn && eliteAlive && !lockBroken;
            // the lock lets go after LockBreak s with no damage to the Elite (a stuck or unreachable one cannot hold the dock for ever)
            if (lockOn && DockFill >= Tune.DockLockAt)
            {
                if (eliteHp > 0 && hpNow < eliteHp - 1e-3f) lockT = 0; else lockT += dt;
                if (lockT >= Tune.LockBreak) { lockBroken = true; lockOn = false; }
            }
            eliteHp = hpNow;
            DockLocked = lockOn && DockFill >= Tune.DockLockAt;
            if (anyNearTruck() && !DockLocked && !ClampOn)   // GDD-D161: a clamp pauses the unloading
            {
                startShield();
                float cap = lockOn ? Tune.DockLockAt : 1f;
                DockFill = Math.Min(cap, DockFill + dt / DockUnloadTime * (contest ? Tune.DockContestFill : 1f));
            }
            if (DockFill >= Tune.DockCheckpointAt && !ckDock) { ckDock = true; makeCheckpoint(2, -1); }
            if (DockFill >= Tune.LastLoadAt && !LastLoadOn)
            {
                if (lastLoadSurge(true))   // on when its Elite is down; no drop-in spot this tick: try again the next
                {
                    LastLoadOn = true; dockDropT = Tune.LastLoadDropEvery; lastDrops = 0; lockT = 0; eliteHp = 0;
                    Emit(HlEv.LastLoad, 0, 0, Truck.X, Truck.Y, Truck.Z);
                }
            }
            if (DockLocked) Emit(HlEv.DockLocked, 0, 0, Truck.X, Truck.Y, Truck.Z, DockFill);
            Emit(HlEv.DockProgress, 0, 0, 0, 0, 0, DockFill);
            if (DockFill >= 1f) stopDone(CurStop);
        }

        // The last load: a wave-3-sized group (with the alert's Elite on the first surge), then a smaller one every LastLoadDropEvery.
        internal bool lastLoadSurge(bool first)
        {
            actCounts(Tune.LastLoadSize, 3, out int d, out int w);
            WaveTable.Roster(Rules, 3, LevelNo, out _, out int ticks, out _);
            d += Math.Max(0, Mechs.Count - 1);
            var kinds = new List<EnemyKind>();
            if (first) kinds.Add(EnemyKind.Walker);   // the Elite
            for (int a = 0; a < d; a++) kinds.Add(EnemyKind.Drone);
            for (int a = 0; a < w; a++) kinds.Add(EnemyKind.Walker);
            if (first && w == 0 && clampFree) kinds.Add(EnemyKind.Walker);   // GDD-D161: the surge always brings its clamper, even when the act's roster has no plain walker
            for (int a = 0; a < ticks && !first; a++) kinds.Add(EnemyKind.Tick);
            int n = dockWalled ? pickDockGate() : pickAroundTruck(Tune.SegDropLo, Tune.SegDropHi, true, false);
            if (n < 0) return false;
            var made = spawnGroup(kinds, Nav.NX[n], Nav.NZ[n], Nav.NY[n], first);
            if (made.Count == 0) return false;
            if (first) { dockEliteId = 0; foreach (var e in made) if (e.Elite) { dockEliteId = e.Id; break; } clampFrom(made); }   // GDD-D161: the last load's lead walker is a clamper
            return true;
        }

        // ---- the walled dock (GDD-D183 (5)): the last load comes through the gates, the crane deck

        // the district's own Convoy level (built from its profile's ConvoyLevelParts): read off the level, never a fresh DistrictProfile.Foundry
        bool dockWalled => Level.Foundry != null && Level.Foundry.DeckSpot != null && Level.Foundry.DockGates != null;

        /// <summary>The gate the next last-load surge comes through: 0 west, 1 east (they alternate).</summary>
        public int DockGateNext => dockGate;

        // A last-load surge's spot (EX-4): a node DockSpawnLo to DockSpawnHi m beyond the next gate, outside the walls, on the gate's line (the route's z)
        // and the truck's floor, that a walker can reach, 20 m or more from every mech when one exists; else the profile's fixed spot for that gate.
        // The gates alternate, west first. Never -1, so the surge (and with it the lock and the Elite) always lands.
        int pickDockGate()
        {
            var P = Level.Foundry.Profile; var d = P.Dock; int gi = dockGate; dockGate = 1 - dockGate;
            float gx = gi == 0 ? d.X0 : d.X1, dir = gi == 0 ? -1f : 1f, gz = Truck.Z, half = P.DockGateW / 2f;
            for (int pass = 0; pass < 2; pass++)
            {
                convoyCands.Clear();
                for (int n = 0; n < Nav.Count; n++)
                {
                    if (!Nav.Alive[n]) continue;
                    float out_ = (Nav.NX[n] - gx) * dir;
                    if (out_ < P.DockSpawnLo || out_ > P.DockSpawnHi || Math.Abs(Nav.NZ[n] - gz) > half || Math.Abs(Nav.NY[n] - Truck.Y) > 3f) continue;
                    if (Nav.PathMetres(Flow, n) == float.MaxValue) continue;
                    bool near = false;
                    if (pass == 0) foreach (var q in Mechs) if (!q.Dead && Dist2(Nav.NX[n], Nav.NZ[n], q.X, q.Z) < 400f) { near = true; break; }
                    if (!near) convoyCands.Add(n);
                }
                if (convoyCands.Count > 0) return convoyCands[Rng.Range(0, convoyCands.Count)];
            }
            var fs = P.DockGateSpawn[gi];
            int f = Nav.NodeAt(fs[0], Truck.Y, fs[1]);
            if (f < 0 || !Nav.Alive[f]) f = nearestNode(fs[0], fs[1]);
            return f;
        }

        /// <summary>True when mech `m` stands on the dock's crane deck (GDD-D183 (5), EX-1): it counts as with the truck for the stay-near, overtime, the unload and the pay,
        /// though it stands DeckTop over the truck, past PayDy (the deck sits at DeckY so a mech walks under it).</summary>
        public bool OnDeck(Mech m)
        {
            if (m == null || m.Dead || Truck == null || !dockWalled) return false;
            var P = Level.Foundry.Profile; var ds = Level.Foundry.DeckSpot;
            float dy = m.Y - Truck.Y;
            return Math.Abs(m.X - ds[0]) <= P.DeckHalfX && Math.Abs(m.Z - ds[2]) <= P.DeckHalfZ && dy >= ds[1] - 2f && dy <= ds[1] + 3f
                && Dist2(Truck.X, Truck.Z, ds[0], ds[2]) <= 4f;
        }

        /// <summary>A living, present pilot standing on the dock's crane deck while the dock is worked (EX-3: drones and snipers hunt them first), or null.</summary>
        public Mech PerchMech()
        {
            if (Truck == null || !dockWalled || CurStop != LastStopIdx || Delivered) return null;
            foreach (var m in Mechs)
                if (!IsAway(m.Idx) && OnDeck(m)) return m;
            return null;
        }

        /// <summary>The deck pilot a hunter at (x, z) takes first: only within PerchRange m of it (review #7; a drone or sniper farther off keeps its normal target).</summary>
        public const float PerchRange = 60f;
        public Mech PerchMech(float x, float z)
        {
            var m = PerchMech();
            return m != null && Dist2(m.X, m.Z, x, z) <= PerchRange * PerchRange ? m : null;
        }

        // Checkpoint 2's sniper (GDD-D183 (2)): a perch with a line onto the ring, so it covers the pilot who holds it; the usual draw when no perch sees it.
        void spawnRingSniper(int[] c)
        {
            var at = new Mech { X = c[0] + 0.5f, Z = c[2] + 0.5f, Y = FloorAt(c[0] + 0.5f, c[2] + 0.5f, 3f, Truck.Y + 4f) };
            gatherPerches(at, -1);
            if (perches.Count > 0) { var p = perches[Rng.Range(0, perches.Count)]; dephase(dropIn(EnemyKind.Sniper, false, p.X, p.Z, p.Y)); return; }
            spawnSniper();
        }

        // Drops a stop makes itself: the slag spill's from the spire side, the dock's last load.
        bool stopDrops(float dt)
        {
            if (CurStop < 0) return false;
            var k = Level.Mission.Stops[CurStop].Kind;
            // the spill drops at most SpillDropsCap groups until a valve breaks (a stalled valve is not a farm); the last load, LastLoadDropsCap after its surge
            if (k == StopKind.SlagSpill && (spillDropT -= dt) <= 0) { spillDropT = Tune.SegmentDrop2; if (ValvesBroken > 0 || spillDrops < Tune.SpillDropsCap) { spillDrops++; segmentDrop(true); } }
            else if (k == StopKind.Dock && LastLoadOn && (dockDropT -= dt) <= 0) { dockDropT = Tune.LastLoadDropEvery; if (lastDrops < LastLoadDropsMax) { lastDrops++; lastLoadSurge(false); } }
            return true;
        }

        /// <summary>Dev and tests: the truck stands at `stop`'s spot with every stop before it cleared, the act of that stop on, and the stop begun (no pay, no checkpoint, no enemies cleared).</summary>
        public void DevConvoyTo(int stop, int branch = 1)
        {
            if (Truck == null) return;
            Branch = 1;   // GDD-D183: one route; the branch argument is ignored
            lastDone = stop - 1; NextStop = stop; CurStop = -1; Act = stop >= Tune.ActStart2 || stop > Tune.Act3After ? 3 : stop > Tune.ActStart1 ? 2 : 1;
            if (stop > 0) raceStart();   // the clock runs from the depot: a jump past it starts it (at RaceStart)
            if (stop > 3) BarOn = false;
            placeTruck(stopArc(stop)); reached = Math.Max(reached, stop - 1); Calm = 0; dropT = actInterval();
            raceJumpMarks();   // GDD-D161: route markers behind the jump are passed with no add
            if (stop > 5) Truck.Loaded = true;
            beginStop(stop);
        }

        /// <summary>Dev and tests: the stop being worked counts as cleared (no pay, no checkpoint, no calm) and the truck is free to roll to the next.</summary>
        public void DevConvoyLeave() { if (CurStop < 0) return; lastDone = CurStop; NextStop = nextLiveStop(CurStop + 1); CurStop = -1; }
        public int SegDrops => segCount;
        public float DockArc => stopArc(LastStopIdx);   // metres along the route to the dock
        /// <summary>Metres along the route (the chosen branch) to stop `i`'s spot, a skipped one too.</summary>
        public float StopArc(int i) => stopArc(i);
        public int SpillDrops => spillDrops;
        public int LastDrops => lastDrops;
        public bool LockBroken => lockBroken;
        public int StopGarrisonOf(int stop) => stopGarr != null && stop >= 0 && stop < stopGarr.Length ? stopGarr[stop] : -1;

        /// <summary>The two recipes the leg's set ambushes use (null before the truck enters it).</summary>
        public int[] LegRecipesOf(int leg) => legRecipe != null && leg >= 0 && leg < legRecipe.Length && legRecipe[leg] != null ? (int[])legRecipe[leg].Clone() : null;

        void HashStops(ref StateHasher h)
        {
            h.U(0xC0A1); h.U((ulong)NextStop); h.U((ulong)(CurStop + 1)); h.F(StopLimit); h.U(StopWhy); h.F(StopT); h.F(DockFill); h.U((ulong)Lifts);
            h.B(BarOn); h.F(BarHp); h.B(LastLoadOn); h.B(DockLocked); h.U((ulong)ValvesBroken); h.F(CrustMoved);
            foreach (float v in ValveHp) h.F(v);
            h.F(cont); h.F(gateT); h.F(halfT); h.F(hookT); h.F(liftT); h.F(refuelT); h.F(spillDropT); h.F(dockDropT); h.F(crustArc0);
            h.U((ulong)halfN); h.U((ulong)liftPhase); h.U((ulong)liftLo); h.U((ulong)liftHi); h.U((ulong)dockEliteId);
            h.F(lockT); h.F(eliteHp); h.B(lockBroken); h.U((ulong)spillDrops); h.U((ulong)lastDrops);
            h.B(pinged); h.B(shieldGiven); h.B(hookDown); h.B(ckDock); h.U((ulong)dockGate); h.U((ulong)(Level.Foundry != null ? Level.Foundry.Profile.ConvoyLevelParts : 0));   // RaidLevel.Foundry is unhashed: the parts the dock rules read are hashed here
        }
    }
}
