using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    /// <summary>A hazard's family (GDD-D195 (2)): Pour and Drop (the kit thread's H1 to H6), Sweep (H8), and Burst and Live (GDD-D206 slice A, at D195 (2)'s numbers).</summary>
    public enum HazardKind : byte { Pour, Drop, Burst, Live, Sweep }   // Sweep (M4b's H8): a crane arm swung once round a pivot

    /// <summary>Armed (lamp lit), Tell (tripped: HazardTell to the first damage), Live (a pour's pools burn), Spent (fired; the prop is wrecked).</summary>
    public enum HazardState : byte { Armed, Tell, Live, Spent }

    /// <summary>An area of a hazard: X0..X1, Z0..Z1 whole metres (X1 and Z1 exclusive) on floor Y.</summary>
    public sealed class HazardRect
    {
        public int X0, Z0, X1, Z1; public float Y;
        public bool Contains(float x, float z) => x >= X0 && x < X1 && z >= Z0 && z < Z1;
    }

    /// <summary>A hazard record off the authored map (the kit thread's M5, foundry.json): Trigger TX, TY, TZ the box's low corner and TW, TH, TD its size;
    /// Rects its areas; Door the door a drop shuts (-1 none); Blocks: the fallen piece stands as rubble (read, not built yet); Life a pour's seconds (0: HazPourTime).</summary>
    public sealed class ConvoyHazardRec
    {
        public int Id, Stop = -1, Door = -1;
        /// <summary>The map's id ("H2a"); records that share the id before its letter (H2a, H2b) are one hazard for the "N of M fire" count.</summary>
        public string Name = "";
        /// <summary>Voxel boxes (x, y, z, w, h, d) that must clear when the hazard fires (the 40 m H3 stack); read and hashed, the District clear is the kit thread's.</summary>
        public int[][] Clears = new int[0][];
        /// <summary>The record's `seconds` (a pour's length); 0 or missing: HazPourTime. Same field as Life.</summary>
        public float Seconds { get => Life; set => Life = value; }
        public string Group { get { var n = Name ?? ""; int k = n.Length; while (k > 1 && char.IsLower(n[k - 1])) k--; return n.Length == 0 ? "#" + Id : n.Substring(0, k); } }
        public HazardKind Kind;
        public float TX, TY, TZ, TW, TH, TD, Life;
        public HazardRect[] Rects = new HazardRect[0];
        public bool Blocks;
        /// <summary>A sweep: the pivot's foot (PX, PY, PZ), the arm's reach, the arc From to To (whole degrees, 0 along +x, 90 along +z), the load's
        /// underside over the floor (Height) and the arm's hit band (Width). Seconds (Life) is one sweep's length.</summary>
        public float PX, PY, PZ, Arm, From, To, Height, Width;
        /// <summary>A burst (GDD-D206): its centre DX, DY, DZ (the record's disc on the floor there plus 2 m) and its radius DR (0: HazBurstR).</summary>
        public float DX, DY, DZ, DR;
        public float CX => TX + TW * 0.5f;
        public float CY => TY + TH * 0.5f;
        public float CZ => TZ + TD * 0.5f;
    }

    /// <summary>A hazard as the raid runs it. Hit: pilot damage on the trigger so far; By: the pilot who dealt the last of it (-1 none); T: ticks in this state.</summary>
    public sealed class ConvoyHazard
    {
        public ConvoyHazardRec Rec;
        public HazardState State;
        public float Hit; public int By = -1, T, TellTicks;
        public readonly List<int> PoolIds = new List<int>();
        /// <summary>A sweep: the arm's angle now (degrees), the ticks it swings, and who it has hit (enemy ids, then -1 - mech index): each once.</summary>
        public float Angle; public int SweepTicks;
        public readonly List<int> SweepHit = new List<int>();
        /// <summary>A live floor (GDD-D206): the ticks it stays live from its fire (set on the fire, hashed).</summary>
        public int LiveTicks;
        /// <summary>Enemies this hazard killed (its blows and its pools): HazardEnd's V. A counter for the view, not hashed (no rule reads it).</summary>
        public int Kills;
        /// <summary>GF-5: the pilot hits on the trigger still inside HazTripWindow (the tick each landed and its damage); Hit is their sum.</summary>
        public readonly List<int> HitTicks = new List<int>();
        public readonly List<float> HitDmg = new List<float>();
        public readonly List<int> HitBy = new List<int>();
    }

    // GDD-D206, Proposed: the same crew-fired hazards in every raid kind (Uplink, Sabotage, Convoy): the names keep "Convoy" until a rename pass;
    // the loader (RaidConvoyDoors.FromAuthoredMap) keeps a record when its missions name the raid's kind, and Raid / RaidObjective init, tick and
    // hash them for the Uplink and the Sabotage. Burst: one tick, every enemy (not a Part, not hosted, drones too) whose centre is within the disc's
    // r in 3D takes HazBurstCentre down to HazBurstEdge by squared distance, a mech (its feet + 2 m) HazBurstMech down to half; no shove, no block.
    // Live: the rects are live HazLiveTime (or the record's seconds): each PoolPulse a ground enemy on the floor takes HazLiveEnemyDps (EnemyHit B
    // LiveHitB), a grounded mech HazLiveMechDps (MechHit B 10) and HazLiveHeat; drones and jetting mechs are untouched.
    // GDD-D195 (2), Proposed: the Convoy's one-shot hazards. A pilot's hits on the trigger (primary, heavy or splash) reach MissionTune.HazTripHits (weighted hits, kr0 2026-12-01): HazardTell of tell,
    // then it fires once and is spent. Pour: one slag pool per rect (RaidHazards.PourAt), D165's numbers, HazPourTime (or the record's Life). Drop: HazDropEnemy
    // to every ground enemy in a rect, drones under HazDropDroneY over it killed, HazDropMech to a mech and a shove HazDropShove out; its door stays shut.
    // A hazard never hurts the truck or a clamp (it walks Enemies and Mechs only, never TruckMech). Enemy fire and other hazards never count: the trigger reads
    // this tick's pilot events (Shot, Heavy, BusterBlast) and the mortar shells landing this tick. No random draw, no trig. Hashed once one has been tripped.
    public sealed partial class Raid
    {
        /// <summary>The map's hazards, in record order (empty: none).</summary>
        public readonly List<ConvoyHazard> Hazards = new List<ConvoyHazard>();
        /// <summary>Hazards that have fired, counted once per group (H2a and H2b are one): the fun criterion's "N of M fire".</summary>
        // A crew wipe's resume (convoyResume; anomaly F10): the field is cleared and the retried leg replays its beats, so every slag pool goes,
        // a hazard at the checkpoint's next stop or beyond is armed again as at the leg's start, one behind it that was telling or live is spent,
        // and a door that a re-armed drop had shut opens. All of it is hashed state already (hazards, doors, pools).
        internal void resumeConvoyHazards(int next)
        {
            Pools.Clear();
            foreach (var hz in Hazards)
            {
                bool running = hz.State == HazardState.Tell || hz.State == HazardState.Live;
                if (hz.Rec.Stop >= next)
                {
                    if (hz.State != HazardState.Armed && running) endHazard(hz);
                    hz.State = HazardState.Armed; hz.Hit = 0f; hz.By = -1; hz.HitTicks.Clear(); hz.HitDmg.Clear(); hz.HitBy.Clear(); hz.Kills = 0; hz.T = 0; hz.TellTicks = 0; hz.PoolIds.Clear(); hz.SweepHit.Clear(); hz.Angle = hz.Rec.From; hz.SweepTicks = 0;
                    foreach (var d in Doors) if (d.Shut && d.ShutBy == hz.Rec.Id) { d.Shut = false; d.ShutBy = -1; Emit(HlEv.DoorOpen, d.Rec.Id, 0, d.Rec.X, d.Rec.Y, d.Rec.Z); }
                }
                else if (running) { hz.State = HazardState.Spent; hz.PoolIds.Clear(); endHazard(hz); }
            }
        }

        public int HazardGroupsFired { get { var g = new HashSet<string>(); foreach (var h in Hazards) if (h.State == HazardState.Live || h.State == HazardState.Spent) g.Add(h.Rec.Group); return g.Count; } }
        /// <summary>The number of hazard groups on the map (the M of "N of M").</summary>
        public int HazardGroups { get { var g = new HashSet<string>(); foreach (var h in Hazards) g.Add(h.Rec.Group); return g.Count; } }
        bool hazTripped;
        /// <summary>MechHit's B for a drop hazard's blow.</summary>
        public const int HazardHitB = 9;
        /// <summary>MechHit's B for a live floor's pulse; EnemyHit's B for its pulse on an enemy (quiet, as slag's -2).</summary>
        public const int LiveMechB = 10, LiveHitB = -3;
        const float TriggerPad = 0.3f;

        void initConvoyHazards(ConvoyMap map)
        {
            Hazards.Clear(); hazTripped = false;
            if (map?.Hazards == null) return;
            foreach (var r in map.Hazards) if (r != null) Hazards.Add(new ConvoyHazard { Rec = r });
        }

        // Once a tick, from updateConvoy (after the pilots acted, before the shells land and the enemies think).
        internal void updateConvoyHazards()
        {
            if (Hazards.Count == 0) return;
            tripHazards();
            for (int i = 0; i < Hazards.Count; i++)
            {
                var hz = Hazards[i];
                if (hz.State == HazardState.Armed || hz.State == HazardState.Spent) continue;
                hz.T++;
                if (hz.State == HazardState.Tell && hz.T >= hz.TellTicks) fireHazard(hz);
                else if (hz.State == HazardState.Live && hz.Rec.Kind == HazardKind.Sweep) sweepTick(hz);
                else if (hz.State == HazardState.Live && hz.Rec.Kind == HazardKind.Live) liveTick(hz);
                else if (hz.State == HazardState.Live)
                {
                    bool any = false;
                    foreach (var p in Pools) if (hz.PoolIds.Contains(p.Id)) { any = true; break; }
                    if (!any) { hz.State = HazardState.Spent; hz.T = 0; endHazard(hz); }
                }
            }
        }

        // This tick's pilot hits on each armed trigger.
        void tripHazards()
        {
            int n = Mechs.Count;
            for (int i = garrEv; i < Events.Count; i++)
            {
                var ev = Events[i];
                if (ev.A < 0 || ev.A >= n) continue;
                switch (ev.Type)
                {
                    case HlEv.Shot:
                        {
                            float dmg = ev.V == 1 || ev.V == 3 ? HazHitBig : HazHitOne;   // kr0 2026-12-01: hits, not damage (a shotgun or rail shot counts 2)
                            foreach (var hz in Hazards) if (hz.State == HazardState.Armed && segBox(hz.Rec, ev.X, ev.Y, ev.Z, ev.X2, ev.Y2, ev.Z2)) addTrip(hz, dmg, ev.A);
                            break;
                        }
                    case HlEv.Heavy:
                        if (ev.G == Grade.Miss && ev.X == Mechs[ev.A].X && ev.Z == Mechs[ev.A].Z) break;   // a whiff in place (RaidCombat's no-ATB heavy)
                        foreach (var hz in Hazards) if (hz.State == HazardState.Armed && ballBox(hz.Rec, ev.X, ev.Y, ev.Z, 1.5f)) addTrip(hz, HazHitBig, ev.A);
                        break;
                    case HlEv.BusterBlast:
                        foreach (var hz in Hazards) if (hz.State == HazardState.Armed && ballBox(hz.Rec, ev.X, ev.Y, ev.Z, ev.V)) addTrip(hz, HazHitBlast, ev.A);
                        break;
                }
            }
            float dt = FixedClock.Dt;
            foreach (var s in Shells)   // a mortar shell landing this tick (updateShells resolves it later in the tick)
            {
                if (s.T > dt || s.By < 0 || s.By >= n) continue;
                foreach (var hz in Hazards) if (hz.State == HazardState.Armed && ballBox(hz.Rec, s.X, s.Y, s.Z, Move.MortarSplash)) addTrip(hz, HazHitBig, s.By);
            }
        }

        /// <summary>kr0 2026-12-01 (09508d2a): what one pilot hit on a trigger counts toward MissionTune.HazTripHits: a minigun or plasma round 1, a
        /// shotgun or rail shot, a heavy or a mortar shell 2, a bunker-buster blast 4. A few deliberate hits trip it; a stray round never does.</summary>
        public const float HazHitOne = 1f, HazHitBig = 2f, HazHitBlast = 4f;

        void addTrip(ConvoyHazard hz, float dmg, int by)
        {
            if (hz.State != HazardState.Armed) return;
            int win = Tune.HazTripWindow > 0f ? Math.Max(1, DetMath.ToInt(Tune.HazTripWindow * FixedClock.Hz + 0.5f)) : 0;
            if (win > 0)
            {
                // GF-5: only the hits of the last HazTripWindow count; older ones fall out, so stray fire over a raid never adds up to a trip
                while (hz.HitTicks.Count > 0 && Tick - hz.HitTicks[0] >= win) { hz.HitTicks.RemoveAt(0); hz.HitDmg.RemoveAt(0); hz.HitBy.RemoveAt(0); }
            }
            hz.HitTicks.Add(Tick); hz.HitDmg.Add(dmg); hz.HitBy.Add(by);
            float sum = 0f; foreach (float d in hz.HitDmg) sum += d;
            hz.Hit = sum;
            if (hz.Hit < Tune.HazTripHits - 1e-4f) return;
            by = topHitter(hz, by);   // EX-5: the credit is the pilot with the most damage in the window, not whoever crossed the line
            hz.By = by; hz.State = HazardState.Tell; hz.T = 0; hazTripped = true; hz.HitTicks.Clear(); hz.HitDmg.Clear(); hz.HitBy.Clear();
            hz.TellTicks = Math.Max(1, DetMath.ToInt(Tune.HazTell * FixedClock.Hz + 0.5f));
            var r = hz.Rec;
            Emit(HlEv.HazardTripped, r.Id, by, r.CX, r.CY, r.CZ, hz.TellTicks / (float)FixedClock.Hz, Grade.None, (int)r.Kind, hz.TellTicks);
        }

        // The pilot with the most trigger damage in the window (ties to the lower index); `fallback` when the list is empty.
        int topHitter(ConvoyHazard hz, int fallback)
        {
            int best = fallback; float bd = -1f;
            for (int p = 0; p < Mechs.Count; p++)
            {
                float s = 0f; for (int k = 0; k < hz.HitBy.Count; k++) if (hz.HitBy[k] == p) s += hz.HitDmg[k];
                if (s > bd + 1e-4f) { bd = s; best = p; }
            }
            return bd > 0f ? best : fallback;
        }

        void fireHazard(ConvoyHazard hz)
        {
            var r = hz.Rec; hz.T = 0;
            Emit(HlEv.HazardFire, r.Id, (int)r.Kind, r.CX, r.CY, r.CZ);
            if (r.Kind == HazardKind.Pour)
            {
                float life = r.Life > 0 ? r.Life : Tune.HazPourTime;
                foreach (var a in r.Rects) hz.PoolIds.Add(PourAt(a, hz.By, life).Id);
                hz.State = hz.PoolIds.Count > 0 ? HazardState.Live : HazardState.Spent;
                if (hz.State == HazardState.Spent) endHazard(hz);
                return;
            }
            if (r.Kind == HazardKind.Sweep)
            {
                float secs = r.Life > 0 ? r.Life : 4f;
                hz.SweepTicks = Math.Max(1, DetMath.ToInt(secs * FixedClock.Hz + 0.5f)); hz.Angle = r.From; hz.State = HazardState.Live;
                sweepTick(hz);   // the arm leaves From on the fire tick
                return;
            }
            if (r.Kind == HazardKind.Live)
            {
                float secs = r.Life > 0 ? r.Life : Tune.HazLiveTime;
                hz.LiveTicks = Math.Max(1, DetMath.ToInt(secs * FixedClock.Hz + 0.5f)); hz.State = HazardState.Live;
                return;   // the first pulse lands PoolPulse after the fire (liveTick)
            }
            if (r.Kind == HazardKind.Drop) dropHazard(hz);
            else if (r.Kind == HazardKind.Burst) burstHazard(hz);
            hz.State = HazardState.Spent;   // a drop and a burst are one tick
            endHazard(hz);
        }

        void dropHazard(ConvoyHazard hz)
        {
            var T = Tune; var r = hz.Rec;
            foreach (var a in r.Rects)
            {
                for (int k = 0; k < Enemies.Count; k++)
                {
                    var e = Enemies[k];
                    if (!e.Alive || e.Dropping || e.Kind == EnemyKind.Part || e.Host != 0 || !a.Contains(e.X, e.Z)) continue;   // EX-2: not one still dropping in
                    if (e.Kind == EnemyKind.Drone)
                    {
                        if (e.Y - a.Y < T.HazDropDroneY) hazHit(hz, e, Math.Max(e.Hp, 1f) * 1000f);   // crushed outright (D194, "hazards crush drones")
                        continue;
                    }
                    if (e.Y < a.Y - 1f || e.Y - a.Y > T.HazDropReachY) continue;   // a ground enemy on this floor (not one on a roof over it)
                    hazHit(hz, e, T.HazDropEnemy);
                }
                foreach (var m in Mechs)
                {
                    if (m.Dead || !a.Contains(m.X, m.Z) || m.Y < a.Y - 1f || m.Y - a.Y > T.HazDropReachY) continue;
                    hitMech(m, T.HazDropMech, HazardHitB, m.X, m.Y, m.Z);
                    if (m.Dead || m.Stats.Immune || hazUsing(m.Idx)) continue;   // EX-3: a pilot holding E (a splice, a plant, a vault, the terminal) keeps its feet
                    // out of the rect over its nearest edge (west, east, south, north on a tie)
                    float w = m.X - a.X0, e_ = a.X1 - m.X, s = m.Z - a.Z0, nn = a.Z1 - m.Z, ux = -1f, uz = 0f, best = w;
                    if (e_ < best) { best = e_; ux = 1f; uz = 0f; }
                    if (s < best) { best = s; ux = 0f; uz = -1f; }
                    if (nn < best) { ux = 0f; uz = 1f; }
                    m.ShoveT = 0.3f; m.ShoveX = ux * T.HazDropShove / 0.3f; m.ShoveZ = uz * T.HazDropShove / 0.3f;
                }
            }
            if (r.Door >= 0)
                foreach (var d in Doors)
                    if (d.Rec.Id == r.Door && !d.Shut) { d.Shut = true; d.ShutBy = r.Id; Emit(HlEv.DoorShut, d.Rec.Id, r.Id, d.Rec.X, d.Rec.Y, d.Rec.Z); }
        }

        // A hazard's blow on an enemy, credited to the tripper (a collapse hit, armour ignored); a kill counts toward HazardEnd's V.
        // EX-1: a boss takes HazBossMul of it and never its weak-point or outside multipliers (hazardHit, RaidCombat.hitEnemy).
        void hazHit(ConvoyHazard hz, Enemy e, float dmg)
        {
            if (e.Kind == EnemyKind.Boss) dmg *= Tune.HazBossMul;
            hazardHit = true;
            hitEnemy(e, dmg, hz.By, HitKind.Collapse, Grade.None, true);
            hazardHit = false;
            if (!e.Alive) hz.Kills++;
        }
        bool hazardHit;   // a crew hazard's blow is resolving (not state, not hashed)

        // EX-3: this tick's E holds, by pilot (bit i), set in updateObjective before any hazard ticks (not state: this tick's input).
        int hazUseMask;
        internal void hazInputs(PilotInput[] inputs)
        {
            hazUseMask = 0;
            if (inputs != null) for (int i = 0; i < inputs.Length && i < 31; i++) if (inputs[i].Using) hazUseMask |= 1 << i;
        }
        bool hazUsing(int i) => i >= 0 && i < 31 && (hazUseMask & (1 << i)) != 0;

        // HazardEnd carries the hazard's kills in V (the view's "xN"; a pour's pool kills count, RaidHazards.updatePools).
        void endHazard(ConvoyHazard hz) { var r = hz.Rec; Emit(HlEv.HazardEnd, r.Id, (int)r.Kind, r.CX, r.CY, r.CZ, hz.Kills); }

        /// <summary>A crew-hazard pool's kill (RaidHazards.updatePools): counted on the hazard that poured it.</summary>
        internal void poolKill(int poolId)
        {
            foreach (var hz in Hazards) if (hz.PoolIds.Contains(poolId)) { hz.Kills++; return; }
        }

        // A burst (GDD-D206): one tick round the disc's centre. Squared distances only (no square root): deterministic and cheap.
        void burstHazard(ConvoyHazard hz)
        {
            var T = Tune; var r = hz.Rec;
            float rad = r.DR > 0f ? r.DR : T.HazBurstR, r2 = rad * rad, floor = r.DY - BurstUp;
            for (int k = 0; k < Enemies.Count; k++)
            {
                var e = Enemies[k];
                if (!e.Alive || e.Dropping || e.Kind == EnemyKind.Part || e.Host != 0) continue;
                if (e.Kind != EnemyKind.Drone && (e.Y < floor - 1f || e.Y - floor > T.HazDropReachY)) continue;   // EX-7: a ground body on the burst's floor (not one on a roof over it)
                float dx = e.X - r.DX, dy = e.CentreY - r.DY, dz = e.Z - r.DZ, d2 = dx * dx + dy * dy + dz * dz;
                if (d2 > r2) continue;
                hazHit(hz, e, T.HazBurstCentre - (T.HazBurstCentre - T.HazBurstEdge) * d2 / r2);
            }
            foreach (var m in Mechs)
            {
                if (m.Dead || m.Y < floor - 1f || m.Y - floor > T.HazDropReachY) continue;   // EX-7: on the burst's floor
                float dx = m.X - r.DX, dy = m.Y + BurstMechUp - r.DY, dz = m.Z - r.DZ, d2 = dx * dx + dy * dy + dz * dz;
                if (d2 > r2) continue;
                hitMech(m, T.HazBurstMech * (1f - 0.5f * d2 / r2), HazardHitB, m.X, m.Y, m.Z);
            }
        }
        /// <summary>A burst's centre over its floor, and the height on a mech (from its feet) it is measured to: a pilot on the floor at the centre takes the whole HazBurstMech.</summary>
        public const float BurstUp = 2f, BurstMechUp = 2f;

        // One tick of a live floor (GDD-D206; T counts its ticks from the fire): every PoolPulse its rects hit what stands on them; at LiveTicks it ends.
        void liveTick(ConvoyHazard hz)
        {
            var T = Tune; var r = hz.Rec;
            int pulse = Math.Max(1, DetMath.ToInt(T.PoolPulse * FixedClock.Hz + 0.5f));
            float per = pulse / (float)FixedClock.Hz;
            if (hz.T % pulse == 0)
            {
                for (int k = 0; k < Enemies.Count; k++)
                {
                    var e = Enemies[k];
                    if (!e.Alive || e.Dropping || e.Kind == EnemyKind.Part || e.Kind == EnemyKind.Drone || e.Host != 0 || liveRect(r, e.X, e.Y, e.Z) < 0) continue;   // burns()'s filter, drones aside
                    slagHit = true;   // as a slag pulse: a Bulwark's shield neither blocks nor breaks
                    float flash = e.Flash; int at = Events.Count;
                    hazHit(hz, e, T.HazLiveEnemyDps * per);
                    slagHit = false; e.Flash = flash;
                    for (int q = at; q < Events.Count; q++)
                        if (Events[q].Type == HlEv.EnemyHit && Events[q].A == e.Id) { var ev = Events[q]; ev.B = LiveHitB; Events[q] = ev; }
                }
                foreach (var m in Mechs)
                {
                    if (m.Dead || !m.Grounded || liveRect(r, m.X, m.Y, m.Z) < 0) continue;
                    hitMech(m, T.HazLiveMechDps * per, LiveMechB, m.X, m.Y, m.Z);
                    if (!m.Dead) addHeat(m, T.HazLiveHeat * per);
                }
            }
            if (hz.T >= hz.LiveTicks)
            {
                hz.State = HazardState.Spent; hz.T = 0;
                endHazard(hz);
            }
        }

        // The first rect of r whose floor the feet at (x, y, z) stand on (within HazLiveReachY); -1 none.
        int liveRect(ConvoyHazardRec r, float x, float y, float z)
        {
            for (int i = 0; i < r.Rects.Length; i++) { var a = r.Rects[i]; if (a.Contains(x, z) && Math.Abs(y - a.Y) <= Tune.HazLiveReachY) return i; }
            return -1;
        }

        // One tick of a sweep (T counts its ticks from the fire): the arm at From + (To - From) T / SweepTicks; a body in the band under it is hit once:
        // a drone lower than Height over the floor is crushed, a ground enemy takes HazDropEnemy, a mech HazDropMech and a shove along the swing.
        void sweepTick(ConvoyHazard hz)
        {
            var T = Tune; var r = hz.Rec;
            int t = Math.Min(hz.T, hz.SweepTicks);
            hz.Angle = r.From + (r.To - r.From) * t / (float)hz.SweepTicks;
            float rad = hz.Angle * (float)(Math.PI / 180.0), dx = DetMath.Cos(rad), dz = DetMath.Sin(rad), half = Math.Max(0.5f, r.Width) * 0.5f;
            Emit(HlEv.HazardSweep, r.Id, 0, r.PX, r.PY, r.PZ, hz.Angle, Grade.None, r.Arm, r.Height, r.Width);
            for (int k = 0; k < Enemies.Count; k++)
            {
                var e = Enemies[k];
                if (!e.Alive || e.Dropping || e.Kind == EnemyKind.Part || e.Host != 0 || hz.SweepHit.Contains(e.Id) || !inArm(r, dx, dz, half + e.R, e.X, e.Z)) continue;
                if (e.Kind == EnemyKind.Drone)
                {
                    if (e.Y - r.PY < r.Height) { hz.SweepHit.Add(e.Id); hazHit(hz, e, Math.Max(e.Hp, 1f) * 1000f); }
                    continue;
                }
                if (e.Y < r.PY - 1f || e.Y - r.PY > T.HazDropReachY) continue;
                hz.SweepHit.Add(e.Id);
                hazHit(hz, e, T.HazDropEnemy);
            }
            foreach (var m in Mechs)
            {
                if (m.Dead || hz.SweepHit.Contains(-1 - m.Idx) || m.Y < r.PY - 1f || m.Y - r.PY > T.HazDropReachY || !inArm(r, dx, dz, half + Move.MechRadius, m.X, m.Z)) continue;
                hz.SweepHit.Add(-1 - m.Idx);
                hitMech(m, T.HazDropMech, HazardHitB, m.X, m.Y, m.Z);
                if (m.Dead || m.Stats.Immune || hazUsing(m.Idx)) continue;   // EX-3
                float sx = r.To >= r.From ? -dz : dz, sz = r.To >= r.From ? dx : -dx;   // along the swing
                m.ShoveT = 0.3f; m.ShoveX = sx * T.HazDropShove / 0.3f; m.ShoveZ = sz * T.HazDropShove / 0.3f;
            }
            if (hz.T >= hz.SweepTicks)
            {
                hz.State = HazardState.Spent; hz.T = 0;
                endHazard(hz);
            }
        }

        // (x, z) is within `reach` of the arm's segment, pivot to tip.
        static bool inArm(ConvoyHazardRec r, float dx, float dz, float reach, float x, float z)
        {
            float wx = x - r.PX, wz = z - r.PZ, s = wx * dx + wz * dz;
            if (s < -reach || s > r.Arm + reach) return false;
            float c = s < 0f ? 0f : s > r.Arm ? r.Arm : s, px = wx - dx * c, pz = wz - dz * c;
            return px * px + pz * pz <= reach * reach;
        }

        // The segment (x0..x1) meets the trigger box (padded).
        static bool segBox(ConvoyHazardRec r, float x0, float y0, float z0, float x1, float y1, float z1)
        {
            float t0 = 0f, t1 = 1f;
            return slab(x0, x1 - x0, r.TX - TriggerPad, r.TX + r.TW + TriggerPad, ref t0, ref t1)
                && slab(y0, y1 - y0, r.TY - TriggerPad, r.TY + r.TH + TriggerPad, ref t0, ref t1)
                && slab(z0, z1 - z0, r.TZ - TriggerPad, r.TZ + r.TD + TriggerPad, ref t0, ref t1);
        }

        static bool slab(float o, float d, float lo, float hi, ref float t0, ref float t1)
        {
            if (Math.Abs(d) < 1e-6f) return o >= lo && o <= hi;
            float a = (lo - o) / d, b = (hi - o) / d;
            if (a > b) { float c = a; a = b; b = c; }
            if (a > t0) t0 = a; if (b < t1) t1 = b;
            return t0 <= t1;
        }

        // A ball of radius rad round (x, y, z) meets the trigger box.
        static bool ballBox(ConvoyHazardRec r, float x, float y, float z, float rad)
        {
            float cx = Math.Max(r.TX, Math.Min(x, r.TX + r.TW)), cy = Math.Max(r.TY, Math.Min(y, r.TY + r.TH)), cz = Math.Max(r.TZ, Math.Min(z, r.TZ + r.TD));
            float dx = x - cx, dy = y - cy, dz = z - cz, rr = rad + TriggerPad;
            return dx * dx + dy * dy + dz * dz <= rr * rr;
        }

        // ---- dev and tests

        /// <summary>Dev and tests: trip hazard i now as pilot `by` (the tell starts). False when it is not armed.</summary>
        public bool DevTripHazard(int i, int by = 0)
        {
            if (i < 0 || i >= Hazards.Count || Hazards[i].State != HazardState.Armed) return false;
            addTrip(Hazards[i], Math.Max(0f, Tune.HazTripHits - Hazards[i].Hit), by);
            return true;
        }

        // Only once a hazard has been tripped: an untouched raid (and every raid without records) hashes as before.
        void HashConvoyHazards(ref StateHasher h)
        {
            if (!hazTripped) return;
            h.U(0x4A2D); h.U((ulong)Hazards.Count);
            foreach (var hz in Hazards)
            {
                var r = hz.Rec;
                h.U((ulong)(uint)r.Id); h.U((ulong)r.Kind); h.F(r.TX); h.F(r.TY); h.F(r.TZ); h.F(r.TW); h.F(r.TH); h.F(r.TD); h.F(r.Life); h.U((ulong)(r.Door + 1)); h.B(r.Blocks);
                if (r.Clears != null) foreach (var c in r.Clears) if (c != null) foreach (int v in c) h.U((ulong)(uint)v);
                foreach (var a in r.Rects) { h.U((ulong)(uint)a.X0); h.U((ulong)(uint)a.Z0); h.U((ulong)(uint)a.X1); h.U((ulong)(uint)a.Z1); h.F(a.Y); }
                if (r.Kind == HazardKind.Burst) { h.F(r.DX); h.F(r.DY); h.F(r.DZ); h.F(r.DR); }
                if (r.Kind == HazardKind.Live) h.U((ulong)hz.LiveTicks);
                if (r.Kind == HazardKind.Sweep) { h.F(r.PX); h.F(r.PY); h.F(r.PZ); h.F(r.Arm); h.F(r.From); h.F(r.To); h.F(r.Height); h.F(r.Width); h.F(hz.Angle); h.U((ulong)hz.SweepTicks); foreach (int k in hz.SweepHit) h.U((ulong)(uint)k); }
                if (hz.HitTicks.Count > 0) { h.U(0x7219); for (int k = 0; k < hz.HitTicks.Count; k++) { h.U((ulong)hz.HitTicks[k]); h.F(hz.HitDmg[k]); h.U((ulong)(hz.HitBy[k] + 1)); } }   // GF-5: only while hits are in the window
                h.U((ulong)hz.State); h.F(hz.Hit); h.U((ulong)(hz.By + 1)); h.U((ulong)hz.T); h.U((ulong)hz.TellTicks);
                foreach (int p in hz.PoolIds) h.U((ulong)p);
            }
        }
    }
}
