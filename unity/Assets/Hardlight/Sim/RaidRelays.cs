using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // GDD-D167 (accepted 2026-11-21). The numbers live here, not in HlTune or MissionTune (held by other branches); tune them here.
    public static class RelayTune
    {
        public const float HoldTime = 2.5f;        // seconds of E a splice takes (kept on a let-go); GDD-D207: 2.5 (was 3)
        public const float Reach = 7f;             // a splicing mech within this of the relay in plan (GDD-D207: 7, was 4) ...
        public const float ReachDy = 4f;           // ... its feet within this of the relay's floor (GDD-D207: 4, was 2), with a clear line from its chest or head to the splice box (EX-6)
        public const float PostR = 60f;            // the guards take their posts when a living mech first comes this close (plan): a raid that never nears a relay hashes as before
        public const float PostOff = 6f;           // the drone posts stand this far from the relay
        public const int Drones = 2, WalkerFrom = 3;   // 2 riot drones on posts, plus 1 Police walker from alert 3
        public const int DronesEase = 1, RespAliveEase = 1, ResponseRaidEase = 2;   // GDD-D226 (2), alert-1 Uplink: 1 drone on its post, 1 response drone alive, 2 a mission
        public const float Mul = 0.5f;             // Garrison.Mul: a response every 30 s, at most 2 alive
        public const float FirstResponse = 5f;     // EX-2: the first response drone comes this long after the alert
        public const float AwakeR = 25f;           // EX-2: the site stays awake while a splice is held or a living mech stands this close
        public const int ResponseRaid = 4;         // EX-4: response drones one relay site calls in a whole raid
        public const float CheckEvery = 2f;        // the fail-safe's reachability check
        public const float Unreach = 3f;           // ... a relay unreachable this long re-seats (an integer tick count, AH-8)
        public const float JetMargin = 2f;         // AH-3: a Roof relay needs a rise this much under the raid's own jet peak
        // GDD-D209 (S2): the splice responses. Architect defaults; kr0 settles them in play.
        public const float RespDelay = 1.75f;      // a response's first drop lands this long after the splice completes (GF-10)
        public const float RespLo = 60f, RespHi = 100f;   // ... this far from the splicing pilot (plan) ...
        public const float RespCos = 0.5f;         // ... within 60 degrees of the line to its next goal (the next relay, or the terminal)
    }

    /// <summary>An Uplink relay (GDD-D167). Views poll it; only the sim writes it.</summary>
    public sealed class Relay
    {
        public int Index { get; internal set; }
        public int Mark { get; internal set; }                                // its index in Raid.Relays and in Level.Marks
        public RelayKind Kind { get; internal set; }                          // where it stands now (Street after a re-seat)
        public RelayKind HomeKind { get; internal set; }                      // where Gen placed it
        public float X { get; internal set; }
        public float Floor { get; internal set; }
        public float Z { get; internal set; }                                 // the spot: centre in plan and its floor (sim units, the feet height)
        public float BoxY => Floor + RelaySites.RelayMid;                     // the splice box (the chest line's end)
        public bool HasJet { get; internal set; }
        public float JetX { get; internal set; }
        public float JetY { get; internal set; }
        public float JetZ { get; internal set; }                              // a Roof relay's jet cell (centre and feet height)
        public bool Spliced { get; internal set; }
        public bool Cut { get; internal set; }                                // counted as spliced by the fail-safe (its whole chain was cut)
        public int SplicedTick { get; internal set; } = -1;
        public int SplicedBy { get; internal set; } = -1;
        public int HoldTicks { get; internal set; }                           // the kept progress (ticks)
        public int HoldBy { get; internal set; } = -1;                        // the pilot holding E on it now (-1 none)
        /// <summary>The kept progress, 0..1 of RelayTune.HoldTime (the notched ring).</summary>
        public float Hold => Math.Min(1f, HoldTicks / (float)Raid.RelayHoldTicks);
        public int Site { get; internal set; } = -1;                          // its guard site (Raid.Garrisons index; -1 until the guards take their posts)
        public bool Posted { get; internal set; }                             // its guards are on their posts
        public bool SiteAlerted { get; internal set; }                        // its site is awake
        public int Responses { get; internal set; }                           // response drones its site has called this raid (EX-4: at most 4)
        public int Moves { get; internal set; }                               // re-seats so far
        public int MovedTick { get; internal set; } = -1;
        public float OldX { get; internal set; }
        public float OldFloor { get; internal set; }
        public float OldZ { get; internal set; }                              // where it stood before the last re-seat (the ghost glow)
        public int Chain { get; internal set; }                               // the next fallback of its chain to try (0 to 3)
        public int UnreachSince { get; internal set; } = -1;                  // the tick the fail-safe first found it unreachable (-1: reachable)
        internal int[] Fall = Array.Empty<int>();                             // the fallback chain: x, feet y, z per cell (metres, AH-2)
        internal int[] Guards = Array.Empty<int>();                           // its guards' enemy ids
    }

    public sealed partial class Enemy
    {
        /// <summary>GDD-D167: a relay's guard or response drone (also Trickle: never the wave, never marked, half scrap; no Perfect double; recalled at the
        /// activation). RelayOf: the relay's index. Hashed only when set.</summary>
        public bool Relay; public int RelayOf = -1;
        /// <summary>GDD-D226 (3): a roster unit within SendHomeRadius of a mech at a later response's landing: it fights on but never re-drops as a
        /// straggler. Hashed only when set.</summary>
        public bool Kept;
    }

    // GDD-D167 and D197: Uplink relays. A district's Relay marks are its relays: the ones its authored map lists (RelaySites.PlaceAuthored), every
    // one at every alert; a map with none (the Foundry today) leaves the rule inert and its terminal open. Until every relay is spliced the Uplink
    // terminal refuses the activation hold. An authored relay has no fallback chain, so the fail-safe below counts one it cannot reach as spliced.
    // A splice: a living mech in reach (4 m in plan, feet within 2 m of the relay's floor, a clear line from its chest to the box) holds E 3 s; a
    // let-go keeps the progress, two pilots never stack, a downed pilot cannot splice, the nearest of a relay, a vault door and the terminal takes
    // the hold (holdTarget). Each relay is a small guard site (RaidGarrison, through its API): the guards take their posts when a mech first comes
    // within 60 m; a splice starting, sight or gunfire wakes it; the first response drone ~5 s after the alert, then one every 30 s, at most 2
    // alive and 4 a raid; it stays awake while a splice is held or a mech stands within 25 m. The fail-safe: every 2 s each unspliced relay is
    // checked for a walk from the terminal or a living mech into its reach (a Roof relay: a jet from its standing jet cell); unreachable for 3 s
    // (or its floor gone: at once) it re-seats on the next reachable fallback of its chain with its site and unalerted guards and its progress;
    // a chain with none left counts it spliced. At the activation the sites are quieted and pinned (AH-5); no relay work after it.
    // Every draw is the raid Rng in tick order (the guards' drop-in, the trail's jitter); nothing is drawn or hashed until a relay is touched
    // (posted, held, re-seated or found unreachable), so a raid that never nears one plays and hashes as before. No new HlEv: views poll Relays.
    public sealed partial class Raid
    {
        List<Relay> relays;
        bool relaysTouched;
        int trailBank, trailLegs;   // the trail's cubes still to lay and the legs left (EX-6 of the trail: today's total split across the legs)
        // GF-4 and GF-5 (game-feel 2026-11-23, the Foundry relay tour): the order the trail walks the relays (the shortest whole tour from the
        // wave-4 clear to the terminal, plan metres) and each leg's share of the same cube total by its length (no cube added)
        readonly List<int> trailOrder = new List<int>(4); int[] trailShares = new int[0]; int trailLeg;
        readonly Nav.Field relayFlow = new Nav.Field(); int relayFlowTick = -1;
        readonly Nav.Field trailFlow = new Nav.Field();
        readonly List<int> relaySeeds = new List<int>(), trailPath = new List<int>(), trailGoal1 = new List<int>(1);

        internal static int RelayHoldTicks => (int)Math.Round(RelayTune.HoldTime * FixedClock.Hz);

        /// <summary>This raid's relays (empty without Relay marks for its alert, or outside an Uplink raid). Read-only for views.</summary>
        public IReadOnlyList<Relay> Relays { get { initRelays(); return relays; } }
        /// <summary>Relays placed (the HUD's N).</summary>
        public int RelaysPlaced => Relays.Count;
        /// <summary>Relays the lock asks for: every one (GDD-D197).</summary>
        public int RelaysRequired => RelaysPlaced;
        /// <summary>Relays spliced so far (a cut chain counts).</summary>
        public int RelaysSpliced { get { int n = 0; foreach (var r in Relays) if (r.Spliced) n++; return n; } }
        /// <summary>Splices still needed before the terminal opens (0: open).</summary>
        public int RelaysNeeded => Math.Max(0, RelaysRequired - RelaysSpliced);
        /// <summary>The Uplink terminal refuses the activation hold.</summary>
        public bool RelaysLocked => RelaysNeeded > 0;
        /// <summary>GF-1 (kr0 2026-11-23, "Show the relays on the HUD from wave 1"): the relays are shown and guided to (the HUD strip, the
        /// trail's goal, the beacon segments, the sky beams) from wave 1's clear while the lock holds, not only from wave 4's. Splicing was
        /// always allowed; the terminal's lock is unchanged.</summary>
        public bool RelaysShown => RelaysLocked && State == RaidState.Playing && RelaysPlaced > 0
            && (Phase == ExtractPhase.Approach || (Phase == ExtractPhase.Waves && (Wave > 1 || (Wave == 1 && Breather > 0))));
        /// <summary>The trail's goal now (the views' guide): a relay's index, or -1 for the terminal; and where it stands.</summary>
        public int TrailGoalRelay { get; private set; } = -1;
        public float TrailGoalX { get; private set; }
        public float TrailGoalY { get; private set; }
        public float TrailGoalZ { get; private set; }
        /// <summary>The last tick a living pilot held E at the locked terminal, and who (GF-4: the HUD pulses the relays left).</summary>
        public int LockedPressTick { get; private set; } = -1;
        public int LockedPressBy { get; private set; } = -1;
        /// <summary>Counters for the views (poll and compare): the last splice, the last re-seat and chains cut.</summary>
        public int LastSpliceTick { get; private set; } = -1;
        public int LastSpliceRelay { get; private set; } = -1;
        public int LastMoveTick { get; private set; } = -1;
        public int LastMoveRelay { get; private set; } = -1;
        public int RelaysCut { get; private set; }

        void initRelays()
        {
            if (relays != null) return;
            relays = new List<Relay>();
            if (Spec.Kind != RaidKind.Uplink) return;
            var marks = Level.Marks;
            for (int i = 0; i < marks.Count; i++)
            {
                var m = marks[i];
                if (m.Kind != MarkKind.Relay) continue;   // GDD-D197: every relay the map lists stands, at every alert
                var r = new Relay { Index = relays.Count, Mark = i, Kind = RelaySites.KindOf(m), HomeKind = RelaySites.KindOf(m), X = m.X + 0.5f, Floor = RelaySites.Floor(m), Z = m.Z + 0.5f };
                if (RelaySites.HasJet(m, out int jx, out int jy, out int jz)) { r.HasJet = true; r.JetX = jx + 0.5f; r.JetY = jy; r.JetZ = jz + 0.5f; }
                var fb = new List<int>();
                for (int k = 0; k < RelaySites.Fallbacks; k++) if (RelaySites.Fallback(m, k, out int fx, out int fy, out int fz)) { fb.Add(fx); fb.Add(fy); fb.Add(fz); }
                r.Fall = fb.ToArray();
                relays.Add(r);
                immuneRelaySpot(r);
            }
        }

        // GDD-D199 (kr0 2026-11-23, "Make relay spots unbreakable"; exploit EX-1/EX-2): a relay's floor chunk and every chunk over its spot
        // cannot be shot, dropped or charged (District.RelaySpots): each stands on its own, so a slab over a relay stays up when its legs go,
        // but it grounds nothing else (the walls and legs round it still break). Its 3 x 3 m cells, floor to the grid's top.
        void immuneRelaySpot(Relay r)
        {
            int cx = (int)Math.Floor(r.X), cz = (int)Math.Floor(r.Z), fy = Math.Max(1, (int)r.Floor - 1), h = District.Grid.H;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                    for (int y = fy; y < h; y++)
                    {
                        var c = District.ChunkAtCell(cx + dx, y, cz + dz);
                        if (c != null && c.Kind != ChunkKind.Ground) District.RelaySpots.Add(c.Id);
                    }
        }

        // ---- the reach rule (AH-1: one predicate for the splice and the fail-safe)

        /// <summary>EX-6: feet at (x, y, z) splice relay r: within Reach in plan, within ReachDy of its floor, a clear line from the chest or head to the box.</summary>
        internal bool relayReach(Relay r, float x, float y, float z)
        {
            if (Dist2(x, z, r.X, r.Z) > RelayTune.Reach * RelayTune.Reach || Math.Abs(y - r.Floor) > RelayTune.ReachDy) return false;
            return HoldLine(x, y, z, r.X, r.BoxY, r.Z);
        }

        /// <summary>GDD-D207: the hold's line rule for a relay, a vault door and the terminal: a clear line from the mech's chest or its head
        /// (feet at x, y, z) to the object's point, so no hold works through a wall or a deck.</summary>
        internal bool HoldLine(float x, float y, float z, float tx, float ty, float tz)
            => Los(x, y + Move.ChestY, z, tx, ty, tz) || Los(x, y + Move.EyeHeight, z, tx, ty, tz);

        /// <summary>A living mech in reach of relay r.</summary>
        public bool InRelayReach(Mech q, Relay r) => !q.Dead && relayReach(r, q.X, q.Y, q.Z);

        // ---- the hold's target (AH-9, EX-10, GDD-D207 (3)): one arbitration for vaults, relays and the terminal

        public const int HoldNone = 0, HoldVault = 1, HoldRelay = 2, HoldTerminal = 3, HoldBox = 4;   // HoldBox: GDD-D213, First Light's Krew junction box (RaidTutorial)
        public const int HoldDroid = 5;   // GDD-D278: a field repair droid (RaidDroids): fix a broken one, use a ready one
        /// <summary>GDD-D207 (3): with two in reach the hold goes to the one nearest the pilot's aim within this many degrees, else the nearest.</summary>
        public const float HoldAimDeg = 60f;
        const float HoldAimCos = 0.5f;   // cos(HoldAimDeg): a constant, so no System.Math trig in the sim (detmath-ban)
        int[] htTick = Array.Empty<int>(), htKind = Array.Empty<int>(), htIdx = Array.Empty<int>();
        float[] htKey = Array.Empty<float>();   // the mech's x, y, z, aim x, aim z the cached pick was taken at (a teleport between ticks re-picks)

        /// <summary>What pilot i's E hold works on this tick: HoldVault, HoldRelay or HoldTerminal and its index (HoldPick), or HoldNone when E is up.</summary>
        public int HoldTarget(int i, PilotInput[] inputs, out int idx)
        {
            idx = -1;
            if (i < 0 || i >= Mechs.Count) return HoldNone;
            bool using_ = inputs != null && i < inputs.Length && inputs[i].Using;
            if (!using_) return HoldNone;
            return HoldPick(i, out idx);
        }

        /// <summary>GDD-D207 (3, 4): what pilot i's E hold would work on now, E held or not (the prompt names the same one): of the shut vaults, unspliced
        /// relays, field repair droids (GDD-D278) and the lit terminal in reach, the one nearest the pilot's aim within HoldAimDeg, else the nearest in plan; HoldNone when none.</summary>
        public int HoldPick(int i, out int idx)
        {
            idx = -1;
            if (i < 0 || i >= Mechs.Count) return HoldNone;
            var q = Mechs[i];
            if (htTick.Length < Mechs.Count)
            {
                int was = htTick.Length;
                Array.Resize(ref htTick, Mechs.Count); Array.Resize(ref htKind, Mechs.Count); Array.Resize(ref htIdx, Mechs.Count); Array.Resize(ref htKey, Mechs.Count * 5);
                for (int k = was; k < htTick.Length; k++) htTick[k] = -1;
            }
            int b5 = i * 5;
            if (htTick[i] == Tick && htKey[b5] == q.X && htKey[b5 + 1] == q.Y && htKey[b5 + 2] == q.Z && htKey[b5 + 3] == q.AimX && htKey[b5 + 4] == q.AimZ) { idx = htIdx[i]; return htKind[i]; }
            int kind = HoldNone, aKind = HoldNone, aIdx = -1; float best = float.MaxValue, bestCos = HoldAimCos;
            float ax = q.AimX - q.X, az = q.AimZ - q.Z, al = (float)Math.Sqrt(ax * ax + az * az);
            bool aims = al > 0.5f;
            if (aims) { ax /= al; az /= al; }
            if (!q.Dead)
            {
                initVaults();
                if (!VaultsSealed)
                    foreach (var v in vaults)
                    {
                        if (v.Cracked || !vaultReach(v, q.X, q.Y, q.Z)) continue;
                        float d = Dist2(q.X, q.Z, v.X, v.Z);
                        if (d < best) { best = d; kind = HoldVault; idx = v.Index; }
                        if (aims && aimCos(ax, az, q, v.X, v.Z, out float c) && c > bestCos) { bestCos = c; aKind = HoldVault; aIdx = v.Index; }
                    }
                if (Phase < ExtractPhase.Boss)
                    foreach (var r in Relays)
                    {
                        if (r.Spliced || !relayReach(r, q.X, q.Y, q.Z)) continue;
                        float d = Dist2(q.X, q.Z, r.X, r.Z);
                        if (d < best) { best = d; kind = HoldRelay; idx = r.Index; }
                        if (aims && aimCos(ax, az, q, r.X, r.Z, out float c) && c > bestCos) { bestCos = c; aKind = HoldRelay; aIdx = r.Index; }
                    }
                if (TutStage == TutStep.Box && tutBoxReach(q.X, q.Y, q.Z))   // GDD-D213 (EX-2): the box, its own kind: no relay count, guard, alert or trail
                {
                    float d = Dist2(q.X, q.Z, TutBoxX, TutBoxZ);
                    if (d < best) { best = d; kind = HoldBox; idx = 0; }
                    if (aims && aimCos(ax, az, q, TutBoxX, TutBoxZ, out float c) && c > bestCos) { bestCos = c; aKind = HoldBox; aIdx = 0; }
                }
                foreach (var dr in Droids)   // GDD-D278: a broken droid, or a ready one (a repair droid not while the pilot's armour is full)
                {
                    if (!droidPickable(dr, q) || !droidReach(dr, q.X, q.Y, q.Z)) continue;
                    float d = Dist2(q.X, q.Z, dr.X, dr.Z);
                    if (d < best) { best = d; kind = HoldDroid; idx = dr.Index; }
                    if (aims && aimCos(ax, az, q, dr.X, dr.Z, out float c) && c > bestCos) { bestCos = c; aKind = HoldDroid; aIdx = dr.Index; }
                }
                if ((Phase == ExtractPhase.Approach || ExtractArmed) && InReach(q))   // GDD-D265: and the extract hold
                {
                    float d = Dist2(q.X, q.Z, ExtractX, ExtractZ);
                    if (d < best) { best = d; kind = HoldTerminal; idx = 0; }
                    if (aims && aimCos(ax, az, q, ExtractX, ExtractZ, out float c) && c > bestCos) { bestCos = c; aKind = HoldTerminal; aIdx = 0; }
                }
            }
            if (aKind != HoldNone) { kind = aKind; idx = aIdx; }
            htTick[i] = Tick; htKind[i] = kind; htIdx[i] = idx;
            htKey[b5] = q.X; htKey[b5 + 1] = q.Y; htKey[b5 + 2] = q.Z; htKey[b5 + 3] = q.AimX; htKey[b5 + 4] = q.AimZ;
            return kind;
        }

        // The cosine between the pilot's aim (unit ax, az in plan) and the line from it to (tx, tz); false when it stands on the object.
        static bool aimCos(float ax, float az, Mech q, float tx, float tz, out float c)
        {
            float dx = tx - q.X, dz = tz - q.Z, l = (float)Math.Sqrt(dx * dx + dz * dz);
            c = -2f;
            if (l < 0.25f) return false;
            c = (dx * ax + dz * az) / l;
            return true;
        }

        internal bool holdIs(int i, PilotInput[] inputs, int kind, int index) => HoldTarget(i, inputs, out int idx) == kind && idx == index;

        // ---- once a tick (Step, right after the garrisons)

        void updateRelays(PilotInput[] inputs)
        {
            hunterShed();   // relays build audit EX-2 (RaidHunters)
            initRelays();
            if (relays.Count == 0 || Phase >= ExtractPhase.Boss || Choosing) return;   // AH-5: no relay work from the activation on
            relayFlowTick = -1;
            if (Phase == ExtractPhase.Waves && RelaysShown && (Tick % 30) == 0) setTrailGoal();   // GF-1: the guide from wave 1's clear (twice a second)
            var g = District.Grid;
            // AH-3: a relay whose floor is gone is unreachable at once
            foreach (var r in relays)
                if (!r.Spliced && g.Get((int)Math.Floor(r.X), (int)r.Floor - 1, (int)Math.Floor(r.Z)) == 0) reseat(r);
            // the guards take their posts when a living mech first comes near
            foreach (var r in relays)
                if (!r.Posted && !r.Spliced && mechWithin(r.X, r.Z, RelayTune.PostR)) postGuards(r);
            // the fail-safe: every CheckEvery, and Unreach after the first miss (whole ticks, AH-8)
            int every = (int)Math.Round(RelayTune.CheckEvery * FixedClock.Hz), late = (int)Math.Round(RelayTune.Unreach * FixedClock.Hz);
            foreach (var r in relays)
            {
                if (r.Spliced) continue;
                bool due = Tick % every == 0 || (r.UnreachSince >= 0 && Tick - r.UnreachSince >= late);
                if (!due || !relayField()) continue;
                if (relayReachable(r)) { if (r.UnreachSince >= 0) { r.UnreachSince = -1; relaysTouched = true; } continue; }
                if (r.UnreachSince < 0) { r.UnreachSince = Tick; relaysTouched = true; }
                else if (Tick - r.UnreachSince >= late) reseat(r);
            }
            updateRelaySites();
            updateSplices(inputs);
        }

        bool mechWithin(float x, float z, float d)
        {
            foreach (var q in Mechs) if (!q.Dead && Dist2(q.X, q.Z, x, z) <= d * d) return true;
            return false;
        }

        // Two riot drones on posts PostOff out (on a Roof relay they hover over the roof or the street beside it), plus a Police walker from alert 3
        // on the reachable node nearest the relay (a Roof relay: its jet cell). AH-6: Trickle and Relay are set in the same call as AddGuard.
        void postGuards(Relay r)
        {
            Garrison gs;
            if (r.Site < 0) { gs = AddGarrison(r.X, r.Z); gs.Mul = RelayTune.Mul; r.Site = gs.Id; }
            else { gs = Garrisons[r.Site]; gs.X = r.X; gs.Z = r.Z; }
            var ids = new List<int>();
            int drones = UplinkEase ? RelayTune.DronesEase : RelayTune.Drones;   // GDD-D226 (2)
            for (int k = 0; k < drones; k++)
            {
                postSpot(r, k, out float px, out float py, out float pz);
                var e = AddGuard(gs, EnemyKind.Drone, false, px, py, pz, k); e.Trickle = true; e.Relay = true; e.RelayOf = r.Index;
                ids.Add(e.Id);
            }
            if (LevelNo >= RelayTune.WalkerFrom)
            {
                postSpot(r, drones, out float px, out float py, out float pz);
                var e = AddGuard(gs, EnemyKind.Walker, false, px, py, pz, drones); e.Trickle = true; e.Relay = true; e.RelayOf = r.Index;
                ids.Add(e.Id);
            }
            r.Guards = ids.ToArray(); r.Posted = true; relaysTouched = true;
        }

        // Post k of relay r: the drones PostOff out on opposite sides (the side from the relay's index, no draw), standing on the floor under that
        // spot; the walker on the reachable node nearest the relay (its jet cell on a Roof).
        void postSpot(Relay r, int k, out float x, out float y, out float z)
        {
            if (k < RelayTune.Drones)
            {
                float a = r.Index * 1.3f + k * (float)Math.PI;
                x = r.X + DetMath.Cos(a) * RelayTune.PostOff; z = r.Z + DetMath.Sin(a) * RelayTune.PostOff;
                y = FloorAt(x, z, HlTune.DroneRadius, r.Floor + 3f);
                return;
            }
            if (r.Kind == RelayKind.Roof && r.HasJet) { x = r.JetX; y = r.JetY; z = r.JetZ; return; }
            int n = Nav.NodeAt(r.X, r.Floor, r.Z);
            if (n >= 0 && Nav.Alive[n]) { x = Nav.NX[n] + 0.5f; y = Nav.NY[n]; z = Nav.NZ[n] + 0.5f; return; }
            x = r.X; y = r.Floor; z = r.Z;
        }

        // The walk field from the terminal and every living mech (AH-4): Nav.Flow grows from its goals along each node's steps (up 2, down 6), so a
        // finite distance at a node means a walk from a seed to it, the mech's own direction. No living mech: no check (never a splice on a dead seed).
        bool relayField()
        {
            if (relayFlowTick == Tick) return relaySeeds.Count > 0;
            relayFlowTick = Tick;
            relaySeeds.Clear();
            bool alive = false;
            foreach (var q in Mechs) if (!q.Dead) { alive = true; int n = Nav.NodeAt(q.X, q.Y, q.Z); if (n >= 0 && Nav.Alive[n]) relaySeeds.Add(n); }
            if (!alive) { relaySeeds.Clear(); return false; }
            int t = Nav.NodeAt(ExtractX, ExtractY + 1, ExtractZ);
            if (t >= 0 && Nav.Alive[t] && Math.Abs(Nav.NY[t] - (ExtractY + 1)) <= 2) relaySeeds.Add(t);
            if (relaySeeds.Count == 0) return false;
            Nav.Flow(relayFlow, relaySeeds);
            return true;
        }

        bool relayReached(int n) => n >= 0 && n < relayFlow.Dist.Length && Nav.Alive[n] && relayFlow.Dist[n] != int.MaxValue;

        // A walk reaches a node in the relay's reach (AH-1: the splice predicate on every node within Reach), or, for a Roof relay, its jet cell
        // stands, is reached, and a jet from it rises to the relay under the raid's own jet peak less JetMargin with a clear column and line (AH-3).
        bool relayReachable(Relay r)
        {
            var g = District.Grid;
            int bx = (int)Math.Floor(r.X), bz = (int)Math.Floor(r.Z);
            if (g.Get(bx, (int)r.Floor - 1, bz) == 0) return false;                                       // the floor is gone
            if (g.Get(bx, (int)r.Floor, bz) != 0 || g.Get(bx, (int)Math.Floor(r.BoxY), bz) != 0) return false;   // buried
            if (reachNodes(r)) return true;
            if (!r.HasJet || r.Kind != RelayKind.Roof) return false;
            int j = Nav.NodeAt(r.JetX, r.JetY, r.JetZ);
            if (!relayReached(j) || Math.Abs(Nav.NY[j] - r.JetY) > 1 || Math.Abs(Nav.NX[j] + 0.5f - r.JetX) > 1.5f || Math.Abs(Nav.NZ[j] + 0.5f - r.JetZ) > 1.5f) return false;
            float rise = r.Floor - Nav.NY[j];
            if (rise > RelaySites.JetPeak(Move.JetVy, Move.JetTime, Move.JetGravity, Move.Gravity) - RelayTune.JetMargin) return false;
            return RelaySites.JetClear(g, Nav.NX[j], Nav.NY[j], Nav.NZ[j], bx, (int)r.Floor, bz);
        }

        bool reachNodes(Relay r)
        {
            int c0 = (int)Math.Floor((r.X - RelayTune.Reach) / Nav.S), c1 = (int)Math.Floor((r.X + RelayTune.Reach) / Nav.S);
            int r0 = (int)Math.Floor((r.Z - RelayTune.Reach) / Nav.S), r1 = (int)Math.Floor((r.Z + RelayTune.Reach) / Nav.S);
            for (int cz = Math.Max(0, r0); cz <= Math.Min(Nav.ND - 1, r1); cz++)
                for (int cx = Math.Max(0, c0); cx <= Math.Min(Nav.NW - 1, c1); cx++)
                    foreach (int n in Nav.Cols[cz * Nav.NW + cx])
                        if (relayReached(n) && relayReach(r, Nav.NX[n] + 0.5f, Nav.NY[n], Nav.NZ[n] + 0.5f)) return true;
            return false;
        }

        // The fail-safe's move (EX-5, EX-7): the next fallback of the chain whose floor stands and that a walk reaches; the site's centre and its
        // unalerted guards move with it (AH-6: never a new guard), the progress stays. None left: it counts as spliced (Cut).
        void reseat(Relay r)
        {
            if (!relayField()) return;   // AH-4: no living mech, no move and never a splice on a dead seed
            relaysTouched = true;
            const bool field = true;
            float ox = r.X, of = r.Floor, oz = r.Z;
            var kind = r.Kind; bool jet = r.HasJet;
            while (r.Chain * 3 + 2 < r.Fall.Length)
            {
                int k = r.Chain++;
                r.X = r.Fall[3 * k] + 0.5f; r.Floor = r.Fall[3 * k + 1]; r.Z = r.Fall[3 * k + 2] + 0.5f; r.Kind = RelayKind.Street; r.HasJet = false;
                if (field && relayReachable(r))
                {
                    r.OldX = ox; r.OldFloor = of; r.OldZ = oz; r.Moves++; r.MovedTick = Tick; r.UnreachSince = -1;
                    LastMoveTick = Tick; LastMoveRelay = r.Index;
                    if (r.Site >= 0) { var gs = Garrisons[r.Site]; gs.X = r.X; gs.Z = r.Z; }
                    foreach (var e in Enemies)
                    {
                        if (!e.Alive || !e.Relay || e.RelayOf != r.Index || e.RespOf >= 0 || e.Alerted) continue;
                        postSpot(r, e.Post, out float px, out float py, out float pz);
                        e.X = px; e.Z = pz; e.Y = py + (e.Kind == EnemyKind.Drone ? HlTune.DroneHover : 0f); e.Vx = e.Vy = e.Vz = 0;
                    }
                    if (TrailGoalRelay == r.Index) setTrailGoal();
                    return;
                }
            }
            r.X = ox; r.Floor = of; r.Z = oz; r.Kind = kind; r.HasJet = jet;   // the chain is spent: it stays where it was and counts as spliced
            r.Cut = true; RelaysCut++;
            splice(r, -1);
        }

        // ---- the guard sites (after updateGarrisons ran this tick)

        void updateRelaySites()
        {
            var T = Tune;
            foreach (var r in relays)
            {
                if (r.Site < 0) continue;
                var gs = Garrisons[r.Site];
                for (int i = garrEv; i < Events.Count; i++)
                {
                    var ev = Events[i];
                    if (ev.Type == HlEv.ResponseDrop && ev.B == gs.Id)
                    {
                        foreach (var e in Enemies) if (e.Id == ev.A)
                        {
                            e.Trickle = true; e.Relay = true; e.RelayOf = r.Index; r.Responses++; relaysTouched = true; chargeHunter(e);   // EX-4
                            if (HunterRoomAt(e.X, e.Z) < 0) { e.Alive = false; e.Hp = 0; Emit(HlEv.TrickleRecalled, e.Id, (int)e.Kind, e.X, e.Y, e.Z); }   // review R3: never onto a full partner (it lifts off; the site's count is spent)
                            break;
                        }
                    }
                    else if (ev.Type == HlEv.SiteAlert && ev.A == gs.Id) { gs.RespT = RelayTune.FirstResponse; relaysTouched = true; }   // EX-2: the first response ~5 s after the alert
                }
                if (gs.Alerted && !r.Spliced && (r.HoldBy >= 0 || mechWithin(gs.X, gs.Z, RelayTune.AwakeR))) gs.Calm = 0;   // EX-2: awake while held or a mech is close
                int raidMax = UplinkEase ? RelayTune.ResponseRaidEase : RelayTune.ResponseRaid;   // GDD-D226 (2): 2 a mission at alert 1
                bool done = r.Responses >= raidMax || (r.Spliced && !gs.Alerted);
                gs.RespCount = done ? T.ResponseMax : T.ResponseMax - (raidMax - r.Responses);   // EX-4: 4 a raid; a new alert never resets it
                if (UplinkEase && gs.Alerted)
                {   // GDD-D226 (2): at most RespAliveEase alive; the clock waits while it is full
                    int alive = 0; foreach (var e in Enemies) if (e.Alive && e.RespOf == gs.Id) alive++;
                    if (alive >= RelayTune.RespAliveEase) gs.RespT = Math.Max(gs.RespT, 2f * FixedClock.Dt);
                }
                if (gs.Alerted && HunterRoomAt(gs.X, gs.Z) <= 0) gs.RespT = Math.Max(gs.RespT, 2f * FixedClock.Dt);   // GDD-D167 (5): the clock waits while the pilot it would hunt is full
                if (r.SiteAlerted != gs.Alerted) { r.SiteAlerted = gs.Alerted; relaysTouched = true; }
            }
        }

        // ---- the splice

        void updateSplices(PilotInput[] inputs)
        {
            int need = RelayHoldTicks;
            foreach (var r in relays)
            {
                if (r.Spliced) continue;
                if (r.HoldBy >= 0 && holdIs(r.HoldBy, inputs, HoldRelay, r.Index)) r.HoldTicks++;
                else
                {
                    r.HoldBy = -1;
                    for (int i = 0; i < Mechs.Count; i++)
                        if (holdIs(i, inputs, HoldRelay, r.Index))
                        {
                            r.HoldBy = i; r.HoldTicks++; relaysTouched = true;
                            if (!r.Posted) postGuards(r);
                            var gs = Garrisons[r.Site];
                            if (!gs.Alerted) { alertSite(gs, 3); gs.RespT = RelayTune.FirstResponse; r.SiteAlerted = true; }   // a splice starting wakes the site (B 3: the splice)
                            break;
                        }
                }
                if (r.HoldTicks >= need) splice(r, r.HoldBy);
            }
        }

        void splice(Relay r, int by)
        {
            r.Spliced = true; r.SplicedTick = Tick; r.SplicedBy = by; r.HoldBy = -1; if (!r.Cut) r.HoldTicks = Math.Max(r.HoldTicks, RelayHoldTicks);
            relaysTouched = true;
            LastSpliceTick = Tick; LastSpliceRelay = r.Index;
            if (Phase == ExtractPhase.Approach && trailLegs > 0) layTrailLeg();
            else if (RelaysShown || Phase == ExtractPhase.Approach) setTrailGoal();   // GF-1: the guide moves on at a splice during the waves too
            scheduleResponse(r, by);   // GDD-D209: the splice kicks the hornet's nest (after the guide moved on: the response lands toward the next goal)
        }

        // ---- GDD-D209 (S2), D228: the Uplink raid's splice responses replace waves 1 to 4. The drop lands no roster (GDD-D228: the Uplink
        // director's stream starts there, RaidDirector); splice k lands the response roster of table row k + 1 (the first splice wave 2's with its ticks, the
        // second wave 3's with the mission's Elite and its crate, the third wave 4's in its three groups), its first drop RespDelay after the
        // splice, RespLo to RespHi from the splicing pilot toward its next goal. They are wave units (full scrap, pods, marks and re-drops), but
        // no counter shows them and nothing waits on them: the hack needs only the splices. At the activation every response not landed yet is
        // cancelled (cancelResponses); the living ones count inside wave 5's cap on minors (Wave5Minors). Every draw is the raid Rng in tick order.

        struct RespPend { public int Due, N, Relay; public float AX, AY, AZ, GX, GZ; }
        readonly List<RespPend> respPend = new List<RespPend>(4);
        readonly List<float> respPods = new List<float>(2);
        int sendHomeIn = -1;   // GDD-D226 (3): queue drops left before a response's first unit (then the send-home); -1 none
        /// <summary>GDD-D226: an Uplink raid at alert 1 (the trickle gate, the lighter relay sites, the send-home and the damage share).</summary>
        public bool UplinkEase => Spec.Kind == RaidKind.Uplink && LevelNo == 1;
        /// <summary>GDD-D226 (3), (5): a unit of a splice response's roster (wave 1's at the drop included): not the trickle, a relay unit, a patrol,
        /// a pack call, a site response, a training unit, the boss or what it owns.</summary>
        static bool rosterUnit(Enemy e) => e.Alive && !e.Trickle && !e.Called && e.RespOf < 0 && !e.Crack && e.Tut == 0 && e.Kind != EnemyKind.Boss && e.Kind != EnemyKind.Part && e.Owner == 0;
        /// <summary>GDD-D209: true when this raid is an Uplink raid with splice responses (no counted waves before the boss).</summary>
        public bool Responses => Spec.Kind == RaidKind.Uplink && WavesOn && Rules.Waves.Length > 1;
        /// <summary>GDD-D209: the drops land at the response's anchor (from its due tick until its last group has landed).</summary>
        public bool RespOn { get; private set; }
        public float RespAX { get; private set; }
        public float RespAY { get; private set; }
        public float RespAZ { get; private set; }
        public float RespGX { get; private set; }
        public float RespGZ { get; private set; }
        /// <summary>GDD-D209: responses scheduled by a splice and not landing yet (their first drop is RespDelay after the splice).</summary>
        public int ResponsesPending => respPend.Count;
        /// <summary>GDD-D209 (3): the splices that turn the Crackdown late (x2 and the walk's hunter cap): the one that lands the last response
        /// roster (the third), or every relay on a map with fewer.</summary>
        public int LateSplices => Math.Min(RelaysPlaced, Math.Max(1, Rules.Waves.Length - 2));
        /// <summary>GDD-D209 (3): an Uplink raid with responses is past its third splice (or past the activation): Crackdown counts double and a
        /// pilot's hunter cap is the walk's.</summary>
        public bool UplinkLate => Responses && (Phase >= ExtractPhase.Boss || Phase == ExtractPhase.Approach && RelaysSpliced >= LateSplices);

        // A splice (or a cut chain) lands the next roster: wave (spliced + 1)'s, while one before the boss's is left.
        void scheduleResponse(Relay r, int by)
        {
            if (!Responses || Phase >= ExtractPhase.Boss || State != RaidState.Playing) return;
            reviveCheck();   // G (off by default, GDD-D152): a down partner comes back at a splice, as it did at the clears of waves 1 to 3
            int n = RelaysSpliced + 1;
            UplinkStage = Math.Max(UplinkStage, Math.Min(Rules.Waves.Length - 1, n));   // GDD-D228: the stage moves at the splice
            if (n >= Rules.Waves.Length) return;   // the last roster is the boss's (the activation)
            Mech a = by >= 0 && by < Mechs.Count && !Mechs[by].Dead ? Mechs[by] : nearestPlayer(r.X, r.Z);
            holdStream(a);   // GDD-D229 (8): the response holds the stream off its splicer
            var p = new RespPend { Due = Tick + Ticks(RelayTune.RespDelay), N = n, Relay = r.Index };
            if (a != null) { p.AX = a.X; p.AY = a.Y; p.AZ = a.Z; } else { p.AX = r.X; p.AY = r.Floor; p.AZ = r.Z; }
            p.GX = RelaysLocked ? TrailGoalX : ExtractX; p.GZ = RelaysLocked ? TrailGoalZ : ExtractZ;
            respPend.Add(p);
            respMid(p.AX, p.AZ, p.GX, p.GZ, out float mx, out float mz);
            Emit(HlEv.SpliceResponse, n, r.Index, mx, p.AY, mz, RelayTune.RespDelay);
        }

        // The middle of a response's arc: (RespLo + RespHi) / 2 from the anchor toward the goal (the anchor itself when it stands on the goal).
        static void respMid(float ax, float az, float gx, float gz, out float x, out float z)
        {
            float ux = gx - ax, uz = gz - az, l = (float)Math.Sqrt(ux * ux + uz * uz), m = (RelayTune.RespLo + RelayTune.RespHi) * 0.5f;
            if (l < 1f) { x = ax; z = az; return; }
            x = ax + ux / l * m; z = az + uz / l * m;
        }

        /// <summary>GDD-D209: wave n's roster joins the drop list now (after any roster still dropping); anchored: at the due splice's anchor.</summary>
        void beginResponse(int n, bool anchored)
        {
            bool idle = Queue.Count == 0 && Held.Count == 0;
            Breather = 0; TailT = 0; FinalClear = false; WaveKills = 0; WaveQuota = 0;   // GDD-D228: no wave index (UplinkStage moved at the splice)
            foreach (var m in Mechs) m.PackCalls = 0;
            if (!anchored) RespOn = false;
            if (anchored && UplinkEase) sendHomeIn = Queue.Count;   // GDD-D226 (3): after the drops still ahead of this roster
            rosterInto(n);
            if (idle) { SpawnT = 0; LullT = 0; }
            // its own pods (PodRules, the draw a wave makes), timed from now on the running wave clock, after any still due
            PodRules.PlanTimes(Rules, LevelNo, ref Rng, respPods);
            foreach (var t in respPods) podAt.Add(WaveT + t);
            podAt.Sort();
            if (!anchored && Mechs.Count > 0)   // the drop's roster (or a dev jump's): no splice called it
            {
                respMid(Mechs[0].X, Mechs[0].Z, ExtractX, ExtractZ, out float mx, out float mz);
                Emit(HlEv.SpliceResponse, n, -1, mx, Mechs[0].Y, mz, 0f);
            }
        }

        // Once a tick while the terminal is lit and not yet activated (updateWave hands over): the responses due join the drop list, which is released at
        // the wave stagger; wave 4's later groups land after a lull once every wave unit is down; the last few are marked so they close in.
        void updateResponses(float dt)
        {
            for (int i = 0; i < respPend.Count;)
            {
                var p = respPend[i];
                if (Tick < p.Due) { i++; continue; }
                respPend.RemoveAt(i);
                RespOn = true; RespAX = p.AX; RespAY = p.AY; RespAZ = p.AZ; RespGX = p.GX; RespGZ = p.GZ;
                beginResponse(p.N, true);
            }
            if (UplinkStage < 1) return;
            WaveT += dt; Stats.At(0, Row).Time += dt;
            int alive = 0; foreach (var e in Enemies) if (isWaveUnit(e)) alive++;
            if (Queue.Count > 0)
            {
                if ((SpawnT -= dt) <= 0)
                {
                    SpawnT = Rules.WaveStagger; byte k = Queue[0]; Queue.RemoveAt(0);
                    if (sendHomeIn == 0) { sendHomeIn = -1; sendHome(); } else if (sendHomeIn > 0) sendHomeIn--;   // GDD-D226 (3): as the response's first unit lands
                    Spawn(k);
                    if (CodeOf(k) == 4 && Queue.Count > 0 && CodeOf(Queue[0]) == 4) SpawnT = HlRoster.TickPackGap;   // a tick pack lands together
                }
            }
            else if (alive == 0 && Held.Count > 0)
            {
                if (LullT <= 0) LullT = HlTune.Wave4Lull;   // GDD-D155: the group is down: a lull, then the next lands
                else if ((LullT -= dt) <= 0)
                {
                    LullT = 0; SpawnT = 0; TailT = 0;
                    while (Held.Count > 0) { byte k = Held[0]; Held.RemoveAt(0); if (k == 255) { if (Queue.Count > 0) break; continue; } Queue.Add(k); }
                }
            }
            else if (alive > 0 && (alive <= HlTune.MarkLast || (TailT += dt) >= HlTune.CloseInAfter))   // the last few, or any straggler once the roster has dragged on
                foreach (var e in Enemies) if (isWaveUnit(e) && !e.Marked) { e.Marked = true; Emit(HlEv.Marked, e.Id, 0, e.X, e.Y, e.Z); }
            if (Queue.Count == 0 && Held.Count == 0) RespOn = false;
        }

        // GDD-D209 (EX-4, GF-4): at the activation every response not landed yet is cancelled: the splices' pending rosters, the drop list and the held groups.
        void cancelResponses()
        {
            if (!Responses) return;
            int units = Unlanded, rosters = respPend.Count;
            respPend.Clear(); RespOn = false; sendHomeIn = -1;
            Queue.Clear(); Held.Clear(); LullT = 0;
            if (units > 0 || rosters > 0) Emit(HlEv.ResponseCancelled, units, rosters);
            liftFarResponses();
        }

        // GDD-D226 (3): every roster unit more than SendHomeRadius from every living mech lifts off, paying nothing; nearer ones stay, Kept (no
        // straggler re-drop). The crate's carrier never lifts off.
        void sendHome()
        {
            foreach (var e in Enemies)
            {
                if (!rosterUnit(e) || e.Id == CarrierId) continue;
                if (mechWithin(e.X, e.Z, HlTune.SendHomeRadius)) { e.Kept = true; continue; }
                e.Alive = false; e.Hp = 0;
                Emit(HlEv.TrickleRecalled, e.Id, (int)e.Kind, e.X, e.Y, e.Z);
            }
        }

        // GDD-D226 (5), QA-3, every alert: at the activation every roster unit FarResponseLift or more from every living mech lifts off, paying
        // nothing, so it cannot hold wave 5's cap. The crate's carrier stays.
        void liftFarResponses()
        {
            foreach (var e in Enemies)
            {
                if (!rosterUnit(e) || e.Id == CarrierId || mechWithin(e.X, e.Z, HlTune.FarResponseLift)) continue;
                e.Alive = false; e.Hp = 0;
                Emit(HlEv.TrickleRecalled, e.Id, (int)e.Kind, e.X, e.Y, e.Z);
            }
        }

        // Dev (a wave jump): pending responses are forgotten with the rest of the wave.
        void responsesDevReset() { respPend.Clear(); RespOn = false; sendHomeIn = -1; }

        /// <summary>GDD-D209: a response's drop: RespLo to RespHi from its anchor within RespCos of the line to its goal, near the anchor's floor; then
        /// without the floor; then anywhere on the ring. Never within AroundLo of the terminal or HlTune.SpawnNear of a living mech. -1 when the ring has no node (the band rule picks).</summary>
        int pickResponse(bool walks)
        {
            float ux = RespGX - RespAX, uz = RespGZ - RespAZ, ul = (float)Math.Sqrt(ux * ux + uz * uz);
            bool cone = ul >= 1f; if (cone) { ux /= ul; uz /= ul; }
            float lo2 = RelayTune.RespLo * RelayTune.RespLo, hi2 = RelayTune.RespHi * RelayTune.RespHi, near2 = HlTune.AroundLo * HlTune.AroundLo, mech2 = HlTune.SpawnNear * HlTune.SpawnNear;
            for (int pass = cone ? 0 : 2; pass < 3; pass++)
            {
                cands.Clear();
                for (int n = 0; n < Nav.Count; n++)
                {
                    if (!Nav.Alive[n]) continue;
                    float dx = Nav.NX[n] - RespAX, dz = Nav.NZ[n] - RespAZ, d2 = dx * dx + dz * dz;
                    if (d2 < lo2 || d2 > hi2) continue;
                    if (pass == 0 && Math.Abs(Nav.NY[n] - RespAY) > HlTune.AroundFloor) continue;
                    if (pass < 2 && (dx * ux + dz * uz) < RelayTune.RespCos * (float)Math.Sqrt(d2)) continue;
                    if (Dist2(Nav.NX[n], Nav.NZ[n], ExtractX, ExtractZ) < near2) continue;
                    if (mechNear(Nav.NX[n], Nav.NZ[n], mech2)) continue;   // review M1: never on or by a living mech (the splicer may walk into the arc; a partner may stand in it)
                    if (walks && Nav.PathMetres(Flow, n) == float.MaxValue) continue;
                    cands.Add(n);
                }
                if (cands.Count > 0) return cands[Rng.Range(0, cands.Count)];
            }
            return -1;
        }

        bool mechNear(float x, float z, float d2)
        {
            foreach (var q in Mechs) if (!q.Dead && Dist2(q.X, q.Z, x, z) < d2) return true;
            return false;
        }

        void HashResponses(ref StateHasher h)
        {
            if (sendHomeIn >= 0) { h.U(0x5E4DUL); h.U((ulong)sendHomeIn); }   // GDD-D226 (3): only while one is due
            foreach (var e in Enemies) if (e.Kept && e.Alive) { h.U(0x5E4EUL); h.U((ulong)e.Id); }
            if (respPend.Count == 0 && !RespOn) return;   // no response pending or landing: nothing to hash
            h.U(0x5E5BUL); h.U((ulong)respPend.Count);
            foreach (var p in respPend) { h.U((ulong)p.Due); h.U((ulong)p.N); h.U((ulong)(p.Relay + 1)); h.F(p.AX); h.F(p.AY); h.F(p.AZ); h.F(p.GX); h.F(p.GZ); }
            if (RespOn) { h.U(0x5E5CUL); h.F(RespAX); h.F(RespAY); h.F(RespAZ); h.F(RespGX); h.F(RespGZ); }
        }

        // ---- the activation (RaidExtract.activate, after recallTrickle): every relay site goes quiet and calls nothing more (AH-5)

        internal void relaysActivated()
        {
            initRelays();
            foreach (var r in relays)
            {
                r.HoldBy = -1;
                if (r.Site < 0) continue;
                var gs = Garrisons[r.Site];
                if (gs.Alerted) quietSite(gs);
                gs.RespCount = Tune.ResponseMax; gs.RespT = Tune.ResponseEvery; r.SiteAlerted = false;
            }
        }

        // ---- the trail (RaidExtract.scrapTrail hands over when relays are needed at the wave-4 clear)

        /// <summary>At the wave-4 clear with relays still needed: today's cube total (the same draw per Route waypoint ahead), laid in legs: to the
        /// nearest unspliced relay now, the next at each splice, the last to the terminal. Returns false when no relay is needed (today's trail).</summary>
        internal bool relayTrail(int total)
        {
            initRelays();
            if (!RelaysLocked) { setTrailGoal(); return false; }
            trailBank = total; trailLegs = RelaysNeeded + 1;
            relaysTouched = true;
            planTrail(total);
            layTrailLeg();
            return true;
        }

        // GF-4: every order of the unspliced relays (at most 4, so 24 tries), from the first living mech (slot 0's
        // when alive), the order whose whole plan walk to the terminal is shortest (the first found on a tie); GF-5: the total split by leg.
        void planTrail(int total)
        {
            trailOrder.Clear(); trailLeg = 0;
            var open = new List<int>(); foreach (var r in relays) if (!r.Spliced) open.Add(r.Index);
            Mech from = null; foreach (var q in Mechs) if (!q.Dead) { from = q; break; }
            if (from == null || open.Count == 0 || open.Count > 4) { trailShares = new int[0]; return; }
            var best = new List<int>(open); float bestLen = float.MaxValue; var perm = new List<int>(open);
            void Try(int k)
            {
                if (k == perm.Count) { float l = TourLen(from.X, from.Z, perm); if (l < bestLen) { bestLen = l; best.Clear(); best.AddRange(perm); } return; }
                for (int j = k; j < perm.Count; j++) { (perm[k], perm[j]) = (perm[j], perm[k]); Try(k + 1); (perm[k], perm[j]) = (perm[j], perm[k]); }
            }
            Try(0);
            trailOrder.AddRange(best);
            // the legs' lengths, start to each relay in order, then the last to the terminal
            var legs = new float[trailOrder.Count + 1]; float x = from.X, z = from.Z, sum = 0f;
            for (int k = 0; k <= trailOrder.Count; k++)
            {
                float nx = k < trailOrder.Count ? relays[trailOrder[k]].X : ExtractX, nz = k < trailOrder.Count ? relays[trailOrder[k]].Z : ExtractZ;
                legs[k] = (float)Math.Sqrt(Dist2(x, z, nx, nz)); sum += legs[k]; x = nx; z = nz;
            }
            trailShares = new int[legs.Length]; int given = 0;
            for (int k = 0; k < legs.Length; k++) { trailShares[k] = sum > 0f ? (int)(total * legs[k] / sum) : total / legs.Length; given += trailShares[k]; }
            trailShares[legs.Length - 1] += total - given;   // the rounding's rest to the last leg: the total is today's
        }

        float TourLen(float x, float z, List<int> order)
        {
            float l = 0f;
            foreach (int i in order) { var r = relays[i]; l += (float)Math.Sqrt(Dist2(x, z, r.X, r.Z)); x = r.X; z = r.Z; }
            return l + (float)Math.Sqrt(Dist2(x, z, ExtractX, ExtractZ));
        }

        // The goal now: the unspliced relay nearest any living mech while any is needed (plan distance), else the terminal.
        void setTrailGoal()
        {
            TrailGoalRelay = -1; TrailGoalX = ExtractX; TrailGoalY = ExtractY; TrailGoalZ = ExtractZ;
            if (!RelaysLocked) return;
            foreach (int i in trailOrder) if (!relays[i].Spliced) { TrailGoalRelay = i; break; }   // GF-4: the planned order first
            float bd = TrailGoalRelay >= 0 ? -1f : float.MaxValue;
            foreach (var r in Relays)
            {
                if (r.Spliced) continue;
                foreach (var q in Mechs)
                {
                    if (q.Dead) continue;
                    float d = Dist2(q.X, q.Z, r.X, r.Z);
                    if (d < bd) { bd = d; TrailGoalRelay = r.Index; }
                }
            }
            if (TrailGoalRelay < 0) return;
            var g = relays[TrailGoalRelay];
            TrailGoalX = g.HasJet && g.Kind == RelayKind.Roof ? g.JetX : g.X; TrailGoalY = g.HasJet && g.Kind == RelayKind.Roof ? g.JetY : g.Floor; TrailGoalZ = g.HasJet && g.Kind == RelayKind.Roof ? g.JetZ : g.Z;
        }

        // One leg: bank / legs cubes along the nav walk from the mech nearest the goal to it (a Roof relay's leg ends at its jet cell).
        void layTrailLeg()
        {
            setTrailGoal();
            if (trailLegs <= 0) return;
            int n = trailLegs == 1 ? trailBank : trailLeg < trailShares.Length ? Math.Min(trailBank, trailShares[trailLeg]) : trailBank / trailLegs;   // GF-5: by leg length
            trailBank -= n; trailLegs--; trailLeg++;
            var m = nearestPlayer(TrailGoalX, TrailGoalZ);
            if (m == null || n <= 0) return;
            int goal = Nav.NodeAt(TrailGoalX, TrailGoalY + 1, TrailGoalZ), from = Nav.NodeAt(m.X, m.Y, m.Z);
            trailPath.Clear();
            if (goal >= 0 && from >= 0)
            {
                trailGoal1.Clear(); trailGoal1.Add(goal);
                Nav.Flow(trailFlow, trailGoal1);
                for (int at = from, k = 0; at >= 0 && k < 600; k++) { trailPath.Add(at); at = Nav.Downhill(trailFlow, at); }
            }
            if (trailPath.Count < 2) { trailPath.Clear(); if (goal >= 0) trailPath.Add(goal); else return; }
            for (int k = 0; k < n; k++)
            {
                int at = trailPath[Math.Min(trailPath.Count - 1, (k + 1) * trailPath.Count / (n + 1))];
                float x = Nav.NX[at] + 0.5f + (Rng.Float() - 0.5f) * 6f, z = Nav.NZ[at] + 0.5f + (Rng.Float() - 0.5f) * 6f;
                Scraps.Add(new ScrapCube { X = x, Y = Nav.NY[at] + 1.5f, Z = z, Worth = 1, Source = RaidStats.SrcKill });
            }
            Emit(HlEv.ScrapDropped, n, 1, TrailGoalX, TrailGoalY + 1.5f, TrailGoalZ);
        }

        // ---- the gate (RaidExtract.updateActivation): a pilot holding E at the locked terminal is refused and the views are told

        internal bool relaysRefuse(int i)
        {
            initRelays();
            if (!RelaysLocked) return false;
            LockedPressTick = Tick; LockedPressBy = i;
            return true;
        }

        // ---- dev (AH-10): a wave jump, a kill-all or a clear wipes the guards; each unspliced relay forgets them and posts again when a mech comes near

        internal void relaysDevReset()
        {
            if (relays == null) return;
            foreach (var r in relays)
            {
                if (r.Spliced || !r.Posted) continue;
                r.Posted = false; r.Guards = Array.Empty<int>(); r.HoldBy = -1;
                foreach (var e in Enemies) if (e.Relay && e.RelayOf == r.Index) e.GuardHp = 0;   // a kill-all's corpses are no hit: the site stays quiet
                if (r.Site >= 0) { var gs = Garrisons[r.Site]; gs.Alerted = false; gs.Calm = 0; r.SiteAlerted = false; }
                relaysTouched = true;
            }
        }

        /// <summary>Dev and test hook: splices relay i now (by -1: no pilot). No-op when spliced or after the activation.</summary>
        public void DevSpliceRelay(int i, int by = -1)
        {
            initRelays();
            if (i < 0 || i >= relays.Count || relays[i].Spliced || Phase >= ExtractPhase.Boss) return;
            splice(relays[i], by);
        }

        /// <summary>Dev and test hook: splices every relay (the terminal opens).</summary>
        public void DevSpliceRelays() { initRelays(); for (int i = 0; i < relays.Count; i++) DevSpliceRelay(i); }

        void HashRelays(ref StateHasher h)
        {
            HashResponses(ref h);   // GDD-D209
            if (!relaysTouched) return;   // a raid that never nears a relay hashes as before GDD-D167
            h.U(0x2E1AUL); h.U((ulong)trailBank); h.U((ulong)trailLegs);
            foreach (var r in relays)
            {
                h.F(r.X); h.F(r.Floor); h.F(r.Z); h.U((ulong)r.Kind); h.B(r.HasJet); h.B(r.Spliced); h.B(r.Cut); h.U((ulong)(r.SplicedTick + 1));
                h.U((ulong)r.HoldTicks); h.U((ulong)(r.HoldBy + 1)); h.U((ulong)(r.Site + 1)); h.B(r.Posted); h.U((ulong)r.Responses);
                h.U((ulong)r.Moves); h.U((ulong)r.Chain); h.U((ulong)(r.UnreachSince + 1));
            }
            foreach (var e in Enemies) if (e.Relay) { h.U((ulong)e.Id); h.U((ulong)(e.RelayOf + 1)); }
        }
    }
}
