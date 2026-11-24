using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // The Convoy race (GDD-D161, plan design/plans/2026-11-21-convoy-race.md section 2, Slice A): the IMPOUND clock and its adds, overtime with its fuse
    // and budget, the clamper and the clamp, the route markers (the Krew pickup is gone, GDD-D182). Every number is MissionTune's race block.
    // The clock never reads or feeds Crackdown. A Convoy only: nothing here runs, or is hashed, in another raid.
    public sealed partial class Raid
    {
        // ---- what the views read
        public bool RaceOn;                                    // the clock runs: from the depot to the delivery
        public float RaceT;                                    // seconds left on the clock (0 in overtime)
        public bool Overtime; public float OtFuse, OtBudget;   // overtime: the fuse (burns while nobody holds) and the budget (burns regardless)
        public bool ClampOn; public float ClampHp, ClampMax;   // a clamp bolted on the truck: it stops, and its armour is shot off
        public int ClamperId; public float ClampBoltT;         // the clamper still carrying its clamp (0 none) and its bolt progress
        int raceMarks, clampMarks; float clampFarT, clampCarryT;
        int awayMask, leftMask;                                // fun round 1: partner slots whose pilot dropped (Away) or is gone for good (Left), off the host's input

        /// <summary>The fuse when full: by pilots in the mission (a duo with one down keeps the duo fuse, plan section 5).</summary>
        public float FuseFull => Mechs.Count == 1 ? Tune.OvertimeFuseSolo : Tune.OvertimeFuse;
        /// <summary>True when the stop `i` is skipped by this Convoy (the truck rolls past it).</summary>
        public bool StopSkipped(int i) => i > 0 && i < LastStopIdx && i < 31 && (Tune.ConvoySkip & (1 << i)) != 0;
        /// <summary>True when the old stop spot `i` is a route marker on the fork-to-dock leg.</summary>
        public bool IsRaceMark(int i) => i > Tune.Act3After && i < LastStopIdx && i < 31 && (Tune.RaceMarkStops & (1 << i)) != 0;
        /// <summary>True once the truck has passed the marker `i` (its time added).</summary>
        public bool MarkPassed(int i) => i >= 0 && i < 31 && (raceMarks & (1 << i)) != 0;
        int aliveCount { get { int n = 0; foreach (var m in Mechs) if (!m.Dead) n++; return n; } }
        // fun round 1: the clamper's numbers by pilots in the mission (EX-2)
        float clampAhead => Mechs.Count == 1 ? Tune.ClampAheadSolo : Tune.ClampAhead;
        float clampBolt => Mechs.Count == 1 ? Tune.ClampBoltSolo : Tune.ClampBolt;
        float clampLeash => Mechs.Count == 1 ? Tune.ClampLeashSolo : Tune.ClampLeash;
        /// <summary>The clamper's bolt seconds for this team (the view's bolt ring).</summary>
        public float ClampBoltTime => clampBolt;

        // ---- a dropped or departed partner (fun round 1, GDD Co-op: "a pilot who leaves mid-mission takes a death; if the guest leaves, the host fights on alone")

        /// <summary>True while mech `i`'s pilot is Away (its connection dropped; it may rejoin): it holds nothing.</summary>
        public bool IsAway(int i) => i > 0 && i < 31 && (awayMask & (1 << i)) != 0;
        /// <summary>The input an Away (or Left) mech plays: it stands still, fires nothing and keeps its aim (review #3, the plan's "stands still").</summary>
        PilotInput awayInput(int i, PilotInput inp)
        {
            if (!IsAway(i) || i >= Mechs.Count) return inp;
            var m = Mechs[i]; return PilotInput.Make(0f, 0f, m.AimX, m.AimY, m.AimZ, 0);
        }

        /// <summary>True once mech `i`'s pilot Left (the rejoin window ran out): down for good.</summary>
        public bool HasLeft(int i) => i > 0 && i < 31 && (leftMask & (1 << i)) != 0;

        // Reads the host's partner bits (slot 0's Ext; PilotInput.AwayBit/LeftBit). A rejoin clears Away and changes nothing else; Left downs the mech for good.
        void readPartners(PilotInput[] inputs)
        {
            byte x = inputs != null && inputs.Length > 0 ? inputs[0].Ext : (byte)0;
            for (int i = 1; i < Mechs.Count && i <= 3; i++)
            {
                var m = Mechs[i];
                bool away = (x & PilotInput.AwayBit(i)) != 0, left = (x & PilotInput.LeftBit(i)) != 0 || HasLeft(i);
                if (left && !HasLeft(i))
                {
                    leftMask |= 1 << i;
                    if (!m.Dead) { m.Armor = 0; m.Dead = true; m.Ring = -1; winchDrop(m, 4); Emit(HlEv.MechDead, i, 2, m.X, m.Y, m.Z); }
                    Emit(HlEv.PilotLeft, i, 0, m.X, m.Y, m.Z);
                }
                else if (left && !m.Dead) { m.Armor = 0; m.Dead = true; m.Ring = -1; }   // no way back once gone (no revive, no Relink)
                away |= left;
                if (away != IsAway(i)) { awayMask ^= 1 << i; Emit(HlEv.PilotAway, i, away ? 1 : 0, m.X, m.Y, m.Z); }
            }
        }

        // The next stop the truck works at or after `i` (a skipped stop is rolled past).
        int nextLiveStop(int i) { while (i < LastStopIdx && StopSkipped(i)) i++; return i; }

        // ---- the clock

        void raceStart()
        {
            if (RaceOn || Delivered) return;
            RaceOn = true; RaceT = Tune.RaceStart; Overtime = false;
            Emit(HlEv.RaceClock, 1, 0, Truck.X, Truck.Y, Truck.Z, RaceT);
        }

        // Adds `add` seconds (up to RaceCap; a clock already above the cap, a dev value, is kept) and ends an overtime. `src`: 0 a stop, 1 the dock, 2 a marker.
        void raceAdd(float add, int src, int idx)
        {
            if (!RaceOn || Delivered) return;
            if (Overtime) { Overtime = false; RaceT = 0f; Emit(HlEv.Overtime, 0, 0, Truck.X, Truck.Y, Truck.Z, OtBudget); }
            float before = RaceT;
            if (RaceT < Tune.RaceCap) RaceT = Math.Min(Tune.RaceCap, RaceT + add);
            float got = Math.Max(0f, RaceT - before);
            Emit(HlEv.RaceAdd, (int)Math.Round(got), src, Truck.X, Truck.Y, Truck.Z, add - got, Grade.None, idx);
        }

        // A cleared stop (not the depot): its time (GDD-D182: no bail pickup after checkpoint 2).
        void raceStopDone(int i)
        {
            if (i <= 0) return;
            raceAdd(Tune.RaceStopAdd, 0, i);   // fun round 1 (EX-2): one value for any team
            if ((Level.Mission.Stops[i].Kind == StopKind.Fork || Level.Mission.Stops[i].Kind == StopKind.Checkpoint) && Tune.RaceForkPod > 0f)   // GDD-D183: checkpoint 2 lays it   // plan R3: the refuel's mend moves to the fork's calm, as a pod a pilot fetches
            { var pl = Level.Mission.Stops[i].Plaza; layTruckPod(pl.CX, pl.CZ, Tune.RaceForkPod); }
        }

        // The dock reached: its own add (fun round 1: RaceDockAdd, any team; the dock's clear is the delivery).
        void raceDockReached() => raceAdd(Tune.RaceDockAdd, 1, LastStopIdx);

        // The route markers the truck has passed (each once, read by the pilots alive at the moment).
        internal void raceMarkers()
        {
            if (Branch == 0) return;
            for (int k = Tune.Act3After + 1; k < LastStopIdx; k++)
            {
                if (!IsRaceMark(k) || MarkPassed(k) || Truck.Arc < stopArc(k) - 0.01f) continue;
                raceMarks |= 1 << k;
                raceAdd(aliveCount == 1 ? Tune.RaceMarkAddSolo : Tune.RaceMarkAdd, 2, k);
                if (Tune.MarkerPilotPod != 0 && Mechs.Count == 1) layTruckPod(Truck.X - Truck.Dz * Tune.StopPodSide, Truck.Z + Truck.Dx * Tune.StopPodSide, 0f);   // off by default (measurement)
            }
        }

        /// <summary>True when the living mech `m` holds overtime: within the stay-near radius of the truck, or inside the current stop's control.</summary>
        public bool Holds(Mech m)
        {
            if (m == null || m.Dead || Truck == null || IsAway(m.Idx)) return false;   // an Away mech never holds (fun round 1)
            if (Dist2(m.X, m.Z, Truck.X, Truck.Z) <= Tune.ConvoyNearR * Tune.ConvoyNearR && Math.Abs(m.Y - Truck.Y) <= Tune.PayDy || OnDeck(m)) return true;   // 1b: the crane deck holds
            if (CurStop < 0) return false;
            var st = Level.Mission.Stops[CurStop];
            if (st.Controls == null || st.Controls.Length == 0) return false;
            float r;
            switch (st.Kind)
            {
                case StopKind.Capture: r = Tune.CaptureR; break;
                case StopKind.RailCrossing: r = Tune.ControlR; break;
                case StopKind.CraneGate: case StopKind.QuayGate: r = Tune.ConsoleR; break;
                case StopKind.Checkpoint: r = st.ControlR != null && st.ControlR.Length > 0 ? st.ControlR[0] : Tune.ControlR; break;   // GDD-D183
                case StopKind.Fork:
                    for (int k = 0; k < st.Controls.Length; k++)
                    {
                        float rk = st.ControlR != null && k < st.ControlR.Length ? st.ControlR[k] : Tune.ControlR;
                        if (Dist2(m.X, m.Z, st.Controls[k][0], st.Controls[k][2]) <= rk * rk && Math.Abs(m.Y - st.Controls[k][1]) <= Tune.PayDy) return true;
                    }
                    return false;
                default: return false;
            }
            var c = st.Controls[0];
            return Dist2(m.X, m.Z, c[0], c[2]) <= r * r && Math.Abs(m.Y - c[1]) <= Tune.PayDy;   // the control's floor, not a roof over it
        }

        void updateRace(float dt)
        {
            if (!RaceOn || Delivered || State != RaidState.Playing) return;
            raceMarkers();
            if (!Overtime)
            {
                RaceT -= dt;
                if (RaceT > 0f) return;
                RaceT = 0f; Overtime = true; OtFuse = FuseFull; OtBudget = Tune.OvertimeBudget;
                Emit(HlEv.Overtime, 1, 0, Truck.X, Truck.Y, Truck.Z, OtBudget);
                return;
            }
            bool held = false;
            foreach (var m in Mechs) if (Holds(m)) { held = true; break; }
            OtBudget -= dt;
            if (held) OtFuse = FuseFull; else OtFuse -= dt;
            if (OtFuse <= 0f) impound(0);
            else if (OtBudget <= 0f) impound(1);
        }

        // The truck is impounded: the mission is lost (GDD-D156, D158: and with it the op).
        void impound(int why)
        {
            Overtime = false;
            Emit(HlEv.Impounded, why, 0, Truck.X, Truck.Y, Truck.Z);
            State = RaidState.Lost; Banked = 0;
            Emit(HlEv.RaidLost, Wave);
        }

        // The delivery: the clock stops and what is left pays (RaceTimePay x the alert scale per 10 s) to each pilot with the truck. Overtime leaves 0.
        void raceDelivered()
        {
            if (!RaceOn) return;
            float left = Overtime ? 0f : Math.Max(0f, RaceT);
            Overtime = false;
            int pay = (int)Math.Round(Math.Floor(left / 10f) * Tune.RaceTimePay * scrapScale);
            if (pay > 0) payAll(pay);
            Emit(HlEv.RaceTimePay, pay, 0, Truck.X, Truck.Y, Truck.Z, left);
        }

        // ---- the clamp

        bool clampFree => !ClampOn && ClamperId == 0;

        // A segment drop's clamper: from act 2, every ClampEvery-th drop, and the drop before each route marker (the truck reaches the marker before the next drop).
        bool clampDropDue()
        {
            if (Act < 2 || Delivered) return false;
            bool due = Tune.ClampEvery > 0 && segCount % Tune.ClampEvery == 0;
            if (Branch != 0)
                for (int k = Tune.Act3After + 1; k < LastStopIdx; k++)
                {
                    if (!IsRaceMark(k) || MarkPassed(k) || (clampMarks & (1 << k)) != 0) continue;
                    float ahead = stopArc(k) - Truck.Arc;
                    if (ahead > 0f && ahead <= Tune.TruckSpeed * Math.Max(1f, dropT)) { clampMarks |= 1 << k; due = true; }
                }
            return due;
        }

        // The first plain walker of a drop takes the clamp job (at most one clamper still carrying alive, and none while a clamp is on: EX-10).
        void clampFrom(List<Enemy> made)
        {
            if (!clampFree || made == null) return;
            foreach (var e in made)
            {
                if (!e.Alive || e.Kind != EnemyKind.Walker || e.Elite) continue;
                ClamperId = e.Id; ClampBoltT = 0f; clampFarT = 0f; clampCarryT = 0f;
                Emit(HlEv.ClamperDrop, e.Id, 0, e.X, e.Y, e.Z);
                return;
            }
        }

        // The clamper of a segment drop: one Police walker `ClampAhead` metres ahead of the truck on the route, in the lane, so the truck drives into it. `again` 1: a recall.
        internal void dropClamper(int again)
        {
            float ahead = clampAhead;
            if (doorsOn)   // GDD-D195 (1): out of the door nearest ClampAhead in the band, so the truck still drives into it
            {
                int di = PickDoor(ahead);
                var made = di >= 0 ? DoorSpawn(new List<EnemyKind> { EnemyKind.Walker }, false, di, false) : null;
                if (made != null && made.Count > 0)
                {
                    var c = made[0]; ClamperId = c.Id; ClampBoltT = 0f; clampFarT = 0f; clampCarryT = 0f;
                    Emit(HlEv.ClamperDrop, c.Id, again, c.X, c.Y, c.Z);
                    return;
                }
            }
            routeAt(Branch == 2 ? 1 : 0, Math.Max(0f, Math.Min(routeEnd - 2f, Truck.Arc + ahead)), out float x, out float z, out _, out _);
            int n = Nav.NodeAt(x, Truck.Y, z);
            if (n < 0 || !Nav.Alive[n] || Dist2(Nav.NX[n], Nav.NZ[n], x, z) > 144f) { ClampFallbackBand(out float lo, out float hi); n = pickAroundTruck(lo, hi, true, false); }
            if (n < 0) return;
            var e = dropIn(EnemyKind.Walker, false, Nav.NX[n], Nav.NZ[n], Nav.NY[n]);
            ClamperId = e.Id; ClampBoltT = 0f; clampFarT = 0f; clampCarryT = 0f;
            Emit(HlEv.ClamperDrop, e.Id, again, e.X, e.Y, e.Z);
        }

        /// <summary>The ring round the truck a clamper lands in when the route point ahead has no node: 0.6 to 1.4 x the lead plus 10 m, but never past the
        /// leash less 10 m (fun round 1, EX-8: a fallback landing is not recalled at once). Solo 36 to 60 m, duo 24 to 35 m.</summary>
        public void ClampFallbackBand(out float lo, out float hi)
        {
            float ahead = clampAhead; lo = ahead * 0.6f;
            hi = Math.Max(lo + 1f, Math.Min(ahead * 1.4f + 10f, clampLeash - 10f));
        }

        // The marker's clamper when no segment drop brought one (a calm or a lull held the drops): as the truck comes within ClampAhead plus 10 s of rolling of an
        // unclamped marker, a clamper lands ahead (when none is out and no clamp is on; otherwise the marker's turn passes, EX-10).
        void markerClamper()
        {
            if (Branch == 0 || Act < 2 || Delivered) return;
            for (int k = Tune.Act3After + 1; k < LastStopIdx; k++)
            {
                if (!IsRaceMark(k) || MarkPassed(k) || (clampMarks & (1 << k)) != 0) continue;
                float ahead = stopArc(k) - Truck.Arc;
                if (ahead <= 0f || ahead > clampAhead + Tune.TruckSpeed * 10f) continue;
                clampMarks |= 1 << k;
                if (clampFree) dropClamper(0);
            }
        }

        void updateClamp(float dt)
        {
            if (Truck == null || !Truck.Alive) return;
            markerClamper();
            if (ClamperId != 0)
            {
                Enemy c = null;
                foreach (var e in Enemies) if (e.Id == ClamperId && e.Alive) { c = e; break; }
                if (c == null || Delivered)
                {   // killed before the bolt (or the cargo is down): no clamp
                    Emit(HlEv.ClampOff, ClamperId, c == null ? 1 : 2, Truck.X, Truck.Y, Truck.Z);
                    ClamperId = 0; ClampBoltT = 0f; clampFarT = 0f; clampCarryT = 0f;
                }
                else if (!c.Dropping && ((clampFarT = Dist2(c.X, c.Z, Truck.X, Truck.Z) > clampLeash * clampLeash ? clampFarT + dt : 0f) >= Tune.ClampLeashT
                                         || ((clampCarryT += dt) >= Tune.ClampCarryMax && Tune.ClampCarryMax > 0f && ClampBoltT <= 0f)))
                {   // left behind (the flow field led it to a mech, or the truck outran it), or carrying too long (held in a stagger loop beside the truck, EX-8):
                    // it lifts off and lands ahead again, so a clamp is always a beat
                    int why = clampFarT >= Tune.ClampLeashT ? 3 : 4;
                    c.Alive = false; c.Hp = 0;
                    Emit(HlEv.TrickleRecalled, c.Id, (int)c.Kind, c.X, c.Y, c.Z);
                    Emit(HlEv.ClampOff, c.Id, why, Truck.X, Truck.Y, Truck.Z);
                    ClamperId = 0; ClampBoltT = 0f;
                    dropClamper(1);
                }
                else
                {
                    bool can = !c.Dropping && c.Stag <= 0f && c.Off <= 0f && !ClampOn
                               && TruckGap(c.X, c.Z) <= Tune.ClampReach && c.Y >= Truck.Y - 1f && c.Y <= Truck.Y + ConvoyTruck.BoxH && Los(c.X, c.CentreY, c.Z, Truck.X, Truck.Y + ConvoyTruck.BoxH * 0.5f, Truck.Z);   // review: on the truck's floor and in sight of it (not from the bay roof, a catwalk or through a wall)   // ClampReach from the truck's box (protocol 54 made it solid: a walker's centre stops 6.2 m off the centre, so the old centre reach never bolted)
                    if (can)
                    {
                        if (ClampBoltT <= 0f) Emit(HlEv.ClampTell, c.Id, 0, c.X, c.Y, c.Z, clampBolt);
                        ClampBoltT += dt;
                        if (ClampBoltT >= clampBolt) boltClamp(c);
                    }
                    else if (ClampBoltT > 0f) { ClampBoltT = 0f; Emit(HlEv.ClampTell, c.Id, 1, c.X, c.Y, c.Z); }   // a stagger or a step away: it tries again
                }
            }
            if (!ClampOn) return;
            ClampHp -= shotAt(Truck.X, Truck.Y + ConvoyTruck.ClampY, Truck.Z, Tune.ClampHitR, dt, out int by);
            if (ClampHp > 0f) return;
            ClampHp = 0f; ClampOn = false;
            Emit(HlEv.ClampOff, by, 0, Truck.X, Truck.Y, Truck.Z);
        }

        void boltClamp(Enemy c)
        {
            ClampOn = true; ClampBoltT = 0f; ClamperId = 0;   // from now a plain walker
            ClampMax = ClampHp = Tune.ClampHp * LevelScale.WalkerHp(Rules, LevelNo) * (Mechs.Count == 1 ? Tune.ClampSoloScale : 1f);
            Emit(HlEv.ClampOn, c.Id, 0, Truck.X, Truck.Y, Truck.Z, ClampHp);
        }

        // ---- the bail-out: removed (GDD-D182, kr0 2026-11-23: "remove the bail mechanic its bad"); checkpoint 2 lights nothing, the delivery is the only way out

        // ---- dev and tests

        // A dev jump: markers (and their clamper drops) behind the truck count as passed, with no add.
        void raceJumpMarks()
        {
            for (int k = Tune.Act3After + 1; k < LastStopIdx; k++)
                if (IsRaceMark(k) && Truck.Arc >= stopArc(k) - 0.01f) { raceMarks |= 1 << k; clampMarks |= 1 << k; }
        }

        /// <summary>Dev and tests: sets the clock (and leaves overtime). The cap is not applied.</summary>
        public void DevRace(float seconds) { if (Truck == null) return; RaceOn = true; Overtime = false; RaceT = Math.Max(0f, seconds); }

        void HashRace(ref StateHasher h)
        {
            h.U(0xC0A2); h.B(RaceOn); h.F(RaceT); h.B(Overtime); h.F(OtFuse); h.F(OtBudget);
            h.B(ClampOn); h.F(ClampHp); h.F(ClampMax); h.U((ulong)ClamperId); h.F(ClampBoltT); h.F(clampFarT);
            h.U((ulong)raceMarks); h.U((ulong)clampMarks);
            h.F(clampCarryT); h.U((ulong)awayMask); h.U((ulong)leftMask);
        }
    }
}
