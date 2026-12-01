using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    public sealed partial class Enemy
    {
        /// <summary>GDD-D229: a stream unit of the Uplink director (1), or one of the alert-1 opener's two drones (2). Also Trickle (never marked,
        /// half scrap, no pod, catch-up past 40 m, inside the hunter cap). Hashed only when set.</summary>
        public byte Stream;
        /// <summary>GDD-D244: a swarm unit (the Swarm vow, RulesProfile.SwarmMul above 1): a drone or tick of a Liberation wave, a splice response or
        /// the stream, landed at RulesProfile.SwarmHp of its max health; it counts 1 / SwarmMul toward the drone and tick caps. Hashed only when set.</summary>
        public bool SwarmUnit;
    }

    // GDD-D229 (Accepted, kr0 2026-11-30 17:06Z): the Uplink director, Risk of Rain 2's Combat Director adapted. From the drop until the hack one
    // director for the team earns credits every tick (base x D x N, DirTune), faster as the op's Crackdown meter, the alert and the pilot count
    // climb, banked up to a cap. On each spawn attempt it picks one card it can afford (weight x cost, the too-cheap filter) and lands a group of it
    // at one spot near the pilot with the most room (35 to 60 m, toward its next goal, just out of its sight when the ring has such a spot), then
    // waits 6 s; a failed attempt waits 10, 8 or 6 s. Alert 1 opens with exactly 2 drones in sight of the insertion at 15 s. A splice response
    // holds the stream off its splicer (StreamHold). At the hack the stream's units lift off (recallTrickle) and the credits clear; at the Uplink
    // the charge trickle takes over. It runs in the approach trickle's slot (RaidExtract.updateExtract), credits first. Every draw is the raid Rng
    // in tick order: (a) the card, only with 2 or more in the set; (b) the spot; (c) each unit's own spawn draws in ring order. A failed attempt
    // draws nothing. No wave index anywhere (GDD-D228).
    public sealed partial class Raid
    {
        bool dirOn;                   // the stream runs (from the drop until the hack)
        long dirCredits;              // credits, in millionths (DirTune's thousandths of base, D and N multiply to millionths a second)
        int dirNext = -1;             // the tick of the next spawn attempt
        bool dirOpened;               // the alert-1 opener has landed (always true from alert 2)
        int dirGroups;                // groups landed so far
        long dirSpent;                // credits spent so far (millionths), for the tests' integral check
        long dirEarned;               // credits earned so far (millionths; before the bank cap)
        float dirInsX, dirInsY, dirInsZ;   // the insertion (the opener lands in its sight)
        int[] dirHold = Array.Empty<int>();   // a pilot's response hold: the splice tick (-1 none)
        int respDoneTick = -1;        // the tick the last response roster finished landing (-1 none yet)
        const long Micro = 1000000L;

        /// <summary>GDD-D229: the director runs now (from the drop until the hack, Uplink raids with splice responses).</summary>
        public bool StreamOn => dirOn;
        /// <summary>The director's credits now (whole credits, rounded down).</summary>
        public int StreamCredits => (int)(dirCredits / Micro);
        /// <summary>The director's credits now, exact (for tests).</summary>
        public double StreamCreditsExact => dirCredits / (double)Micro;
        /// <summary>Credits spent and earned so far (exact; earned counts what the bank cap later lost).</summary>
        public double StreamSpent => dirSpent / (double)Micro;
        public double StreamEarned => dirEarned / (double)Micro;
        /// <summary>Seconds to the next spawn attempt (0 when the stream is off).</summary>
        public float StreamNextT => !dirOn || dirNext < 0 ? 0f : Math.Max(0, dirNext - Tick) * FixedClock.Dt;
        /// <summary>The tick of the next spawn attempt (-1 none).</summary>
        public int StreamNextTick => dirOn ? dirNext : -1;
        /// <summary>Stream groups landed so far (the opener included).</summary>
        public int StreamGroups => dirGroups;
        /// <summary>The alert-1 opener has landed.</summary>
        public bool StreamOpened => dirOpened;
        /// <summary>True while a splice response holds the stream off pilot i.</summary>
        public bool StreamHeld(int i) => i >= 0 && i < dirHold.Length && dirHold[i] >= 0;

        // ---- the numbers now

        int dirAlert => Math.Max(1, Math.Min(5, LevelNo));
        int dirPilots => Math.Max(1, Mechs.Count);

        /// <summary>Credits a second now, in millionths (GDD-D229 (1)).</summary>
        long dirRate()
        {
            long b = DirTune.BaseMilli + DirTune.BasePerAlertMilli * (dirAlert - 1);
            long d = Math.Min(DirTune.DCapMilli, 1000L + (long)CrackdownPts * 1000L / DirTune.DPts);
            long n = 1000L + DirTune.NPerPilotMilli * (dirPilots - 1);
            return b * d * n / 1000L;   // thousandths x thousandths x thousandths / 1000 = millionths
        }

        /// <summary>The bank cap now, in whole credits (GDD-D229 (1)).</summary>
        public int StreamBankCap
        {
            get
            {
                int cap = DirTune.BankA1 + DirTune.BankPerAlert * (dirAlert - 1), dear = DirTune.DroneCost;
                if (cardOpen(1)) dear = Math.Max(dear, DirTune.WalkerCost);
                if (cardOpen(2)) dear = Math.Max(dear, DirTune.SniperCost);
                if (cardOpen(3)) dear = Math.Max(dear, DirTune.EliteCost);
                return Math.Max(cap, dear) * (1000 + DirTune.NPerPilotMilli * (dirPilots - 1)) / 1000;   // x N
            }
        }

        // The cards: 0 riot drone, 1 Police walker, 2 rooftop sniper, 3 Elite walker.
        internal static int cardCost(int c) => c == 0 ? DirTune.DroneCost : c == 1 ? DirTune.WalkerCost : c == 2 ? DirTune.SniperCost : DirTune.EliteCost;
        static int cardWeight(int c) => c == 0 ? DirTune.DroneWeight : c == 1 ? DirTune.WalkerWeight : c == 2 ? DirTune.SniperWeight : DirTune.EliteWeight;
        static int cardRoom(int c) => c == 3 ? 2 : 1;   // an Elite counts 2 toward the alive cap
        bool cardOpen(int c)
        {
            switch (c)
            {
                case 0: return true;
                case 1: return dirAlert >= 2 || RelaysSpliced >= 1 || RelaysPlaced == 0;
                case 2: return CrackdownTier >= DirTune.SniperFromTier || dirAlert >= DirTune.SniperFromAlert;
                default: return CrackdownTier >= DirTune.EliteFromTier || dirAlert >= DirTune.EliteFromAlert;
            }
        }

        /// <summary>GDD-D229 (6): stream units alive a pilot may have now: the alert's row, by splices (before the first, until the third, from it),
        /// + 1 from Crackdown tier 3, never past AliveMax.</summary>
        public int StreamAliveCap
        {
            get
            {
                int s = RelaysSpliced, col = RelaysPlaced == 0 ? 2 : s < 1 ? 0 : s < LateSplices ? 1 : 2;
                int cap = DirTune.AliveCap(dirAlert, col) + (CrackdownTier >= DirTune.AliveCrackTier ? 1 : 0);
                return Math.Min(DirTune.AliveMax, cap);
            }
        }

        /// <summary>GDD-D244 (build default kr0 can change, exploit-hunter EX-1): a swarm unit of the Uplink stream pays SwarmStreamScrap (half) of
        /// the cubes the same unit would pay unflagged, rounded up, at every combo (1 of 1 at combo 1); a Liberation wave's or a splice response's
        /// swarm unit, and any other unit, pays its cubes.</summary>
        public static int SwarmStreamCubes(Enemy b, RulesProfile rules, int cubes) =>
            b.SwarmUnit && b.Stream != 0 && cubes > 0 ? (int)Math.Ceiling(cubes * (double)rules.SwarmStreamScrap - 1e-9) : cubes;
        /// <summary>GDD-D244 (build default, EX-5): a swarm unit pays SwarmBandwidth (half) of its kill Bandwidth.</summary>
        public static float SwarmBandwidthMul(Enemy b, RulesProfile rules) => b.SwarmUnit ? rules.SwarmBandwidth : 1f;

        /// <summary>GDD-D244: the Swarm vow's multiplier on the stream's drones (1 without it).</summary>
        int swarmMul => Math.Max(1, Rules.SwarmMul);

        /// <summary>Stream units hunting pilot m now, in parts of 1 / SwarmMul (an Elite counts 2 units, a swarm unit 1 part, any other unit
        /// SwarmMul parts; without the vow a part is a unit).</summary>
        int streamLoadParts(Mech m)
        {
            if (m == null || m.Dead) return 0;
            int n = 0, s = swarmMul;
            foreach (var e in Enemies) if (e.Alive && e.Stream != 0 && HuntedAt(e.X, e.Z) == m) n += e.SwarmUnit ? 1 : e.Elite ? 2 * s : s;
            return n;
        }

        /// <summary>Stream units hunting pilot m now (an Elite counts 2; GDD-D244: a swarm unit counts 1 / SwarmMul, rounded up).</summary>
        public int StreamLoad(Mech m) { int s = swarmMul; return (streamLoadParts(m) + s - 1) / s; }

        /// <summary>Room for stream units on pilot m: its alive cap less its load, inside its hunter cap (which counts bodies, GDD-D244's build
        /// default). 0 for a dead or held pilot.</summary>
        public int StreamRoom(Mech m)
        {
            if (m == null || m.Dead || StreamHeld(m.Idx)) return 0;
            int s = swarmMul;
            int room = (StreamAliveCap * s - streamLoadParts(m)) / s;
            int hr = HunterRoom(m);
            return Math.Max(0, Math.Min(room, hr));
        }

        int streamCount(bool elite, EnemyKind kind)
        {
            int n = 0;
            foreach (var e in Enemies) if (e.Alive && e.Stream != 0 && e.Kind == kind && e.Elite == elite) n++;
            return n;
        }

        // ---- the drop and the hack

        // GDD-D229: the stream starts at the drop (RaidExtract.openUplink): the start credits, the first attempt FirstA1 / FirstLater on.
        void startStream()
        {
            dirOn = true;
            dirCredits = (dirAlert <= 1 ? DirTune.StartA1 : DirTune.StartLater) * Micro;
            dirNext = Tick + Ticks(dirAlert <= 1 ? DirTune.FirstA1 : DirTune.FirstLater);
            dirOpened = dirAlert > 1 || UplinkStage > 1;
            if (Mechs.Count > 0) { dirInsX = Mechs[0].X; dirInsY = Mechs[0].Y; dirInsZ = Mechs[0].Z; }
            if (dirHold.Length != Mechs.Count) { dirHold = new int[Mechs.Count]; }
            for (int i = 0; i < dirHold.Length; i++) dirHold[i] = -1;
        }

        // GDD-D229 (9): at the hack the stream stops and its credits clear; its living units lift off with the rest of the trickle (recallTrickle).
        void stopStream()
        {
            dirOn = false; dirCredits = 0; dirNext = -1;
            for (int i = 0; i < dirHold.Length; i++) dirHold[i] = -1;
        }

        // GDD-D229 (8): a splice (RaidRelays.scheduleResponse) holds the stream off the splicing pilot.
        void holdStream(Mech a)
        {
            if (!dirOn || a == null || a.Idx >= dirHold.Length) return;
            if (dirHold[a.Idx] < 0) Emit(HlEv.StreamHold, a.Idx, 1, a.X, a.Y, a.Z);
            dirHold[a.Idx] = Tick;
            respDoneTick = -1;
        }

        // ---- once a tick (RaidExtract.updateExtract, the Approach phase, after the activation hold)

        void updateDirector()
        {
            if (!dirOn) return;
            releaseHolds();
            bool anyFree = false;
            foreach (var q in Mechs) if (!q.Dead && !StreamHeld(q.Idx)) { anyFree = true; break; }
            if (anyFree)
            {
                long add = dirRate() / FixedClock.Hz;
                dirEarned += add;
                long cap = StreamBankCap * Micro;
                dirCredits = Math.Min(cap, dirCredits + add);
            }
            if (Tick < dirNext) return;
            if (!dirOpened) { opener(); return; }
            if (!attempt()) dirNext = Tick + Ticks(DirTune.AfterFail(dirAlert));
        }

        // A held pilot is free again once its response has landed and none of its units stands within HoldNear of it, or HoldMax after it landed.
        void releaseHolds()
        {
            bool landing = respPend.Count > 0 || Queue.Count > 0;   // review: a response has landed once its first group is down; its held groups (wave 4's lull) do not hold the stream
            if (landing) { respDoneTick = -1; return; }
            if (respDoneTick < 0) respDoneTick = Tick;
            bool late = Tick - respDoneTick >= Ticks(DirTune.HoldMax);
            float n2 = DirTune.HoldNear * DirTune.HoldNear;
            for (int i = 0; i < dirHold.Length && i < Mechs.Count; i++)
            {
                if (dirHold[i] < 0) continue;
                var q = Mechs[i];
                bool near = false;
                if (!late && !q.Dead) foreach (var e in Enemies) if (rosterUnit(e) && Dist2(e.X, e.Z, q.X, q.Z) <= n2) { near = true; break; }
                if (near) continue;
                dirHold[i] = -1;
                Emit(HlEv.StreamHold, i, 0, q.X, q.Y, q.Z);
            }
        }

        // The target: the living, unheld pilot with the most stream room (ties: the lower slot).
        Mech streamTarget(out int room)
        {
            Mech best = null; room = 0;
            foreach (var q in Mechs)
            {
                if (q.Dead || StreamHeld(q.Idx)) continue;
                int r = StreamRoom(q);
                if (best == null || r > room) { best = q; room = r; }
            }
            return best;
        }

        // ---- the alert-1 opener (GDD-D229 (7)): exactly 2 riot drones, no card draw, OpenerLo to OpenerHi ahead in sight of the insertion, holding fire OpeningGrace

        void opener()
        {
            var m = streamTarget(out _);   // a pilot a response holds gets no opener either (D229 (8)); it waits as a failed attempt
            if (m == null) { dirNext = Tick + Ticks(DirTune.AfterFail(dirAlert)); return; }
            streamGoal(m, out float gx, out float gz);
            if (!gatherSpots(dirInsX, dirInsY, dirInsZ, gx, gz, DirTune.OpenerLo, DirTune.OpenerHi, true, false))
                gatherSpots(m.X, m.Y, m.Z, gx, gz, DirTune.LandLo, DirTune.LandHi, false, true);
            if (spotsSeen.Count + spotsHidden.Count == 0) { dirNext = Tick + Ticks(DirTune.AfterFail(dirAlert)); return; }
            dirOpened = true;
            int spot = drawSpot();
            float sx = Nav.NX[spot] + 0.5f, sy = Nav.NY[spot], sz = Nav.NZ[spot] + 0.5f;
            int k = landRing(0, DirTune.OpenerDrones * swarmMul, sx, sy, sz, m, 2);   // GDD-D244: the Swarm vow's opener lands 4
            long pay = Math.Min(dirCredits, DirTune.OpenerCost * Micro);
            dirCredits -= pay; dirSpent += pay;
            dirGroups++;
            Emit(HlEv.StreamGroup, (int)EnemyKind.Drone, k, sx, sy, sz, StreamCreditsExactF, Grade.None, m.Idx, 0, 1);
            dirNext = Tick + Ticks(DirTune.AfterGroup);
        }

        float StreamCreditsExactF => (float)(dirCredits / (double)Micro);

        // ---- a spawn attempt (GDD-D229 (3) to (7))

        readonly int[] dirSet = new int[4];
        bool attempt()
        {
            var m = streamTarget(out int room);
            if (m == null || room <= 0) return false;
            streamGoal(m, out float gx, out float gz);
            if (!gatherSpots(m.X, m.Y, m.Z, gx, gz, DirTune.LandLo, DirTune.LandHi, false, true)) return false;
            int n = AffordableSet(dirCredits, cardOpen(0), cardOpen(1), cardOpen(2), cardOpen(3), room,
                streamCount(false, EnemyKind.Sniper) >= 1, streamCount(true, EnemyKind.Walker) >= 1, dirSet);
            if (n == 0) return false;
            int card = n >= 2 ? PickCard(dirSet, n, Rng.Range(0, SetWeight(dirSet, n))) : dirSet[0];   // (a) one weighted draw, only with 2 or more
            // (b) the spot
            int spot = drawSpot();
            float sx = Nav.NX[spot] + 0.5f, sy = Nav.NY[spot], sz = Nav.NZ[spot] + 0.5f;
            // (4) the group: again and again until the credits, the group cap or the room run out
            long cost = cardCost(card) * Micro;
            int max = DirTune.GroupCap(dirAlert);
            if (card == 1) max = Math.Min(max, DirTune.WalkersMax);
            if (card >= 2) max = 1;
            int units = 0;
            while (units < max && dirCredits - units * cost >= cost && room - (units + 1) * cardRoom(card) >= 0) units++;
            // GDD-D244: under the Swarm vow a drone card lands SwarmMul drones for its one cost (the group cap counts cards); the hunter cap still
            // counts bodies, so a pair may land one short of it
            int per = card == 0 ? swarmMul : 1;
            int bodies = per > 1 ? Math.Min(units * per, HunterRoom(m)) : units;
            int landed = landRing(card, bodies, sx, sy, sz, m, 1);
            if (landed == 0) return false;   // review: nothing landed: a failed attempt (no event, the failure wait)
            long pay = (landed + per - 1) / per * cost;
            dirCredits -= pay; dirSpent += pay;
            dirGroups++;
            Emit(HlEv.StreamGroup, card == 0 ? (int)EnemyKind.Drone : card == 2 ? (int)EnemyKind.Sniper : (int)EnemyKind.Walker, landed, sx, sy, sz, StreamCreditsExactF, Grade.None, m.Idx, card == 3 ? 1 : 0, 0);
            dirNext = Tick + Ticks(DirTune.AfterGroup);
            return true;
        }

        // The pilot's next goal: the nearest unspliced relay, or the terminal.
        void streamGoal(Mech m, out float gx, out float gz)
        {
            gx = ExtractX; gz = ExtractZ; float gd = float.MaxValue;
            foreach (var r in Relays) if (!r.Spliced) { float d = Dist2(m.X, m.Z, r.X, r.Z); if (d < gd) { gd = d; gx = r.X; gz = r.Z; } }
        }

        // ---- where a group lands (GDD-D229 (7))

        readonly List<int> spotsSeen = new List<int>(), spotsHidden = new List<int>();

        // The candidate spots lo to hi from (ax, ay, az), within 60 degrees of the line to (gx, gz) (anywhere on the ring when it stands on the goal),
        // LandMechClear from every living mech, never in the Uplink's full zone, room for an Elite walker, a walk to a mech. Passes: near the
        // anchor's floor and in the cone; any floor in the cone; the whole ring; the whole ring out to hi x Widen (by the terminal the zone takes most of it). Split by the anchor's sight (seen / hidden). insight: only seen count.
        bool gatherSpots(float ax, float ay, float az, float gx, float gz, float lo, float hi, bool insight, bool walks)
        {
            float ux = gx - ax, uz = gz - az, ul = (float)Math.Sqrt(ux * ux + uz * uz);
            bool cone = ul >= 1f; if (cone) { ux /= ul; uz /= ul; }
            float lo2 = lo * lo, near2 = ZoneFull * ZoneFull, clear2 = (DirTune.LandMechClear + DirTune.Ring) * (DirTune.LandMechClear + DirTune.Ring);   // every ring unit lands LandMechClear or more from every mech
            BodyOf(EnemyKind.Walker, true, out float er, out float eh);
            for (int pass = cone ? 0 : 2; pass < 4; pass++)
            {
                spotsSeen.Clear(); spotsHidden.Clear();
                float hi2 = pass == 3 ? hi * hi * DirTune.Widen * DirTune.Widen : hi * hi;
                for (int n = 0; n < Nav.Count; n++)
                {
                    if (!Nav.Alive[n]) continue;
                    float dx = Nav.NX[n] + 0.5f - ax, dz = Nav.NZ[n] + 0.5f - az, d2 = dx * dx + dz * dz;
                    if (d2 < lo2 || d2 > hi2) continue;
                    if (pass == 0 && Math.Abs(Nav.NY[n] - ay) > HlTune.AroundFloor) continue;
                    if (pass < 2 && (dx * ux + dz * uz) < DirTune.LandCos * (float)Math.Sqrt(d2)) continue;
                    if (Dist2(Nav.NX[n], Nav.NZ[n], ExtractX, ExtractZ) < near2) continue;
                    if (mechNear(Nav.NX[n] + 0.5f, Nav.NZ[n] + 0.5f, clear2)) continue;
                    if (walks && Nav.PathMetres(Flow, n) == float.MaxValue) continue;
                    if (Blocked(Nav.NX[n] + 0.5f, Nav.NZ[n] + 0.5f, Nav.NY[n], er, eh)) continue;
                    bool seen = Los(ax, ay + Move.EyeHeight, az, Nav.NX[n] + 0.5f, Nav.NY[n] + 2f, Nav.NZ[n] + 0.5f);
                    (seen ? spotsSeen : spotsHidden).Add(n);
                }
                if (insight ? spotsSeen.Count > 0 : spotsSeen.Count + spotsHidden.Count > 0) { if (insight) spotsHidden.Clear(); return true; }
            }
            spotsSeen.Clear(); spotsHidden.Clear();
            return false;
        }

        // One draw over the hidden spots when the ring has any, else over the seen ones.
        int drawSpot()
        {
            var l = spotsHidden.Count > 0 ? spotsHidden : spotsSeen;
            return l[Rng.Range(0, l.Count)];
        }

        // Lands up to n units of card c on a Ring-metre ring round the spot, evenly spaced, the first on the side toward the pilot. A sniper
        // takes a roof perch in the pilot's sight as snipers do (its own draws), else the spot. Returns how many landed.
        int landRing(int c, int n, float sx, float sy, float sz, Mech m, byte tag)
        {
            if (n <= 0) return 0;
            float ux = m.X - sx, uz = m.Z - sz, ul = (float)Math.Sqrt(ux * ux + uz * uz);
            if (ul < 0.5f) { ux = 1f; uz = 0f; } else { ux /= ul; uz /= ul; }
            int landed = 0;
            for (int k = 0; k < n; k++)
            {
                Enemy e;
                if (c == 2) e = streamSniper(m, sx, sy, sz);
                else
                {
                    float a = 2f * (float)Math.PI * k / n, ca = DetMath.Cos(a), sa = DetMath.Sin(a);
                    float px = sx + (ux * ca - uz * sa) * DirTune.Ring, pz = sz + (ux * sa + uz * ca) * DirTune.Ring, py = sy;
                    var kind = c == 0 ? EnemyKind.Drone : EnemyKind.Walker;
                    BodyOf(kind, c == 3, out float r, out float h);
                    int node = Nav.NodeAt(px, sy + 1, pz);
                    if (node >= 0 && Nav.Alive[node] && Math.Abs(Nav.NY[node] - sy) <= HlTune.AroundFloor && !Blocked(px, pz, Nav.NY[node], r, h)) py = Nav.NY[node];
                    else { px = sx; pz = sz; }
                    dirNoCrate = true; swarmNext = c == 0 && Rules.Swarming;   // GDD-D244: a stream drone under the Swarm vow is a swarm unit
                    e = dropIn(kind, c == 3, px, pz, py);
                    dirNoCrate = false; swarmNext = false;
                }
                if (e == null) continue;
                e.Trickle = true; e.Stream = tag; chargeHunter(e);
                landed++;
            }
            return landed;
        }

        bool dirNoCrate;   // a stream Elite carries no crate (dropIn)

        /// <summary>GDD-D229 (3): the affordable set for credits (millionths) into set (cards 0 drone, 1 walker, 2 sniper, 3 Elite): unlocked, its cost
        /// covered, its first unit fits the room (an Elite takes 2), no second stream sniper or Elite alive; then the too-cheap filter (cost x TooCheap
        /// below the credits leaves, unless that empties the set). Returns its size.</summary>
        internal static int AffordableSet(long credits, bool drone, bool walker, bool sniper, bool elite, int room, bool sniperUp, bool eliteUp, int[] set)
        {
            int n = 0;
            for (int c = 0; c < 4; c++)
            {
                bool open = c == 0 ? drone : c == 1 ? walker : c == 2 ? sniper : elite;
                if (!open || cardCost(c) * Micro > credits || cardRoom(c) > room) continue;
                if (c == 2 && sniperUp) continue;
                if (c == 3 && eliteUp) continue;
                set[n++] = c;
            }
            int keep = 0;
            for (int i = 0; i < n; i++) if (cardCost(set[i]) * DirTune.TooCheap * Micro >= credits) keep++;
            if (keep > 0 && keep < n)
            {
                int j = 0;
                for (int i = 0; i < n; i++) if (cardCost(set[i]) * DirTune.TooCheap * Micro >= credits) set[j++] = set[i];
                n = j;
            }
            return n;
        }

        /// <summary>The set's total weight x cost (the draw's range).</summary>
        internal static int SetWeight(int[] set, int n) { int t = 0; for (int i = 0; i < n; i++) t += cardWeight(set[i]) * cardCost(set[i]); return t; }

        /// <summary>GDD-D229 (3): the card a draw in [0, SetWeight) picks, each card's share its weight x its cost.</summary>
        internal static int PickCard(int[] set, int n, int draw)
        {
            for (int i = 0; i < n; i++) { int w = cardWeight(set[i]) * cardCost(set[i]); if (draw < w) return set[i]; draw -= w; }
            return set[n - 1];
        }

        Enemy streamSniper(Mech t, float sx, float sy, float sz)
        {
            gatherPerches(t, -1);
            Enemy s;
            if (perches.Count > 0) { var p = perches[Rng.Range(0, perches.Count)]; s = dropIn(EnemyKind.Sniper, false, p.X, p.Z, p.Y); }
            else s = dropIn(EnemyKind.Sniper, false, sx, sz, sy);
            dephase(s);
            return s;
        }

        // ---- dev (a stage jump): the stream restarts as at the drop, the opener spent when the jump is past stage 1

        void streamDevReset(int stage)
        {
            if (!Responses) return;
            if (stage >= Rules.Waves.Length) { stopStream(); return; }
            startStream();
            if (stage > 1) dirOpened = true;
        }

        void HashDirector(ref StateHasher h)
        {
            if (!dirOn && dirGroups == 0 && dirSpent == 0) return;   // a raid with no stream hashes as before GDD-D229
            h.U(0xD1C7UL); h.B(dirOn); h.U((ulong)dirCredits); h.U((ulong)(dirNext + 1)); h.B(dirOpened); h.U((ulong)dirGroups); h.U((ulong)dirSpent);
            h.U((ulong)(respDoneTick + 1));
            foreach (int t in dirHold) h.U((ulong)(t + 1));
            int s = 0, sn = 0, el = 0;
            foreach (var e in Enemies) if (e.Alive && e.Stream != 0) { s++; if (e.Kind == EnemyKind.Sniper) sn++; if (e.Elite) el++; }
            h.U((ulong)s); h.U((ulong)sn); h.U((ulong)el);
        }
    }
}
