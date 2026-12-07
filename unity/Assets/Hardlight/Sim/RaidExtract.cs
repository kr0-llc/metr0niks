using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // Where a raid stands on its way out (GDD-D101, D103). Waves: waves 1 to 4. Approach: wave 4 is clear, the uplink terminal is lit, the approach
    // trickle drops ahead and wave 5 waits for a pilot to hold Use at the terminal. Boss: wave 5 is down on the point and the zone grows out of
    // the terminal. Charge: its boss (or Elite) is dead and the zone fills while living mechs stand in it. Choose: 100%, the Extract prompt
    // (GDD-D102: Overtime is gone). GDD-D209: an Uplink raid with splice responses is in Approach from the drop (no counted waves); Waves is
    // Liberation's (and a one-wave or Strike/Convoy raid's) phase.
    // Secure (GDD-D265, appended): an Uplink raid after its boss fell: nothing lands, the zone stands as a marker, the terminal takes the extract hold.
    public enum ExtractPhase : byte { Waves, Approach, Boss, Charge, Choose, Secure }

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
        /// <summary>GDD-D112, D116: the zone charges from the boss's landing on (BossLanded), alongside the fight (Boss) and after it (Charge).</summary>
        public bool Charging => !QuietEnd && ((Phase == ExtractPhase.Boss && BossLanded) || Phase == ExtractPhase.Charge);   // GDD-D265: an Uplink raid has no charge

        // ---- GDD-D265 (kr0 accepted 2026-12-07): the quiet Uplink ending. The boss down, the raid goes Secure: nothing lands, the zone stays as the arena's
        // marker, and the terminal re-arms: HOLD E TO EXTRACT in its reach, ExtractHold seconds, no kill count (one holder at a time, a let-go keeps the
        // progress: the activation's arbitration, TerminalHoldT). A finished hold starts the shared ExtractLinger countdown (not cancellable); at 0 every
        // living mech goes with what it carries. No prompt, no timer, Enter does nothing.
        /// <summary>GDD-D265 is on for every Uplink raid; a static so the charge's own tests (and an A/B) can run the old ending.</summary>
        public static bool QuietUplinkEnd = true;
        public bool QuietEnd => Responses && QuietUplinkEnd;
        public int ExtractLingerAt = -1;                  // the tick the countdown ends (-1 none); hashed once set
        /// <summary>GDD-D265: seconds left of the shared extract countdown (0 when none runs).</summary>
        public float ExtractLingerLeft => ExtractLingerAt < 0 ? 0f : Math.Max(0, ExtractLingerAt - Tick) * FixedClock.Dt;
        /// <summary>GDD-D265: the terminal takes the extract hold now (Secure, no countdown yet).</summary>
        public bool ExtractArmed => Phase == ExtractPhase.Secure && ExtractLingerAt < 0;

        // ---- GDD-D116: the staged arrival. At the activation the landing spot is picked by GDD-D105's rule and fixed; the boss (or the Elite in its slot)
        // drops so that it touches down BossLandDelay later, on that spot. -1 / unset: no staging (a dev jump to wave 5 lands it at once, as before).
        public int BossLandAt = -1;                       // the tick it lands (ActivatedAt + BossLandDelay x Hz); hashed once set
        public int BossLandNode = -1;                     // the nav node of the fixed spot
        public float BossLandX, BossLandY, BossLandZ;     // the spot (the views' marker and ring)
        int bossDropAt = -1;                              // the tick its drop-in starts, so that the fall ends on BossLandAt
        /// <summary>GDD-D116: true once the staged boss is down (always true without staging): the charge counts from here.</summary>
        public bool BossLanded => BossLandAt < 0 || Tick >= BossLandAt;
        /// <summary>GDD-D116: seconds to the staged landing (0 once landed or without staging): the HUD's INCOMING count.</summary>
        public float BossIncomingT => BossLandAt < 0 || Phase != ExtractPhase.Boss ? 0f : Math.Max(0, BossLandAt - Tick) * FixedClock.Dt;

        // ---- GDD-D120: wave 5 in groups under a cap. w5Anchor: the tick its point lander touched down (groups count from it); w5Group: the tick the last group
        // began (-1 none yet); w5Left: drops still owed by the group being released. TrickleFrom: the tick the charge trickle counts from (-1 not started).
        int w5Anchor = -1, w5Group = -1, w5Left;
        public int TrickleFrom = -1;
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

        /// <summary>True when the living mech can reach the uplink terminal (GDD-D103, D207): within TerminalReach of it on the floor plan, standing
        /// within TerminalReachUp of its floor or in the air over it up to ZoneAirCeiling (a jump or jet keeps the E hold going, as in the zone), with a
        /// clear line from its chest or head to the console (no hack through a wall or from a deck above). Only a mech in reach can hold E to activate it.</summary>
        public bool InReach(Mech q)
        {
            if (q.Dead || Dist2(q.X, q.Z, ExtractX, ExtractZ) > HlTune.TerminalReach * HlTune.TerminalReach) return false;
            float up = q.Y - ExtractY;
            if (up < -HlTune.TerminalReachUp || up > (q.Grounded ? HlTune.TerminalReachUp : HlTune.ZoneAirCeiling)) return false;
            return HoldLine(q.X, q.Y, q.Z, ExtractX, ExtractY + HlTune.TerminalLineY, ExtractZ);
        }

        /// <summary>GDD-D207 (2): the hack's kept progress in seconds (0..ActivateHold): a let-go or a step out keeps it, two pilots never stack. Gone at the
        /// activation (and on a dev jump). The holder's own Mech.ActivateT mirrors it while it holds.</summary>
        public float TerminalHoldT { get; private set; }
        /// <summary>The pilot holding E on the terminal now (-1 none).</summary>
        public int TerminalHoldBy { get; private set; } = -1;
        /// <summary>The kept progress, 0..1 (the part ring).</summary>
        public float TerminalHold => Math.Min(1f, TerminalHoldT / Math.Max(1e-4f, Rules.ActivateHold));

        /// <summary>Living mechs in the zone now (the HUD's "2/2 IN ZONE").</summary>
        public int InsideCount() { int n = 0; foreach (var q in Mechs) if (InZone(q)) n++; return n; }

        // Wave 5's boss and Elite drop on the point itself.
        bool atPoint() => Phase == ExtractPhase.Boss && Row == Rules.Waves.Length;

        // GDD-D105: where wave 5's boss (or the Elite in its slot) lands: never on the terminal. LandFromNode out from it on the side away from
        // the activating mech (no activator, as after a dev jump: the living mech nearest the terminal; standing on the terminal: away from its
        // facing), on the alive node nearest that spot whose floor fits a body of radius r and height h, inside the full zone, within AroundFloor
        // of the terminal's floor, at least LandNodeClear from the terminal and LandMechClear from every living mech. With no such node the
        // mech rule is dropped; with none at all, the terminal's node. No RNG: a replay lands it in the same place.
        internal int pickPointLanding(float r, float h, float from = HlRoster.LandFromNode, float mechClear = HlRoster.LandMechClear)
        {
            Mech a = Activator >= 0 && Activator < Mechs.Count && !Mechs[Activator].Dead ? Mechs[Activator] : nearestPlayer(ExtractX, ExtractZ);
            float ux = 1f, uz = 0f;
            if (a != null)
            {
                float ax = ExtractX - a.X, az = ExtractZ - a.Z, al = (float)Math.Sqrt(ax * ax + az * az);
                if (al > 0.5f) { ux = ax / al; uz = az / al; }
                else { Forward(a.Aim, out float fx, out float fz); ux = -fx; uz = -fz; }
            }
            float ix = ExtractX + ux * from, iz = ExtractZ + uz * from;
            float zin = ZoneFull - r, zin2 = zin * zin, near2 = HlRoster.LandNodeClear * HlRoster.LandNodeClear, clear2 = mechClear * mechClear;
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
                if (Phase == ExtractPhase.Approach) { if (Responses) updateDirector(); else approachTrickle(dt); }   // GDD-D229: the Uplink director in the approach trickle's slot
            }
            else if (Phase == ExtractPhase.Boss)
            {
                if (Tick - PhaseTick == Ticks(HlTune.ZoneGrowTime)) Emit(HlEv.ZoneGrown, 0, 0, ExtractX, ExtractY, ExtractZ, ZoneFull);
                if (Tick == BossLandAt && !QuietEnd) Emit(HlEv.ChargeStart, 0, 1, ExtractX, ExtractY, ExtractZ);   // GDD-D116: the boss is down, the charge starts (B 1: the landing); GDD-D265: no charge in an Uplink raid
                if (!QuietEnd && Tick > PhaseTick && (BossLandAt < 0 || Tick > BossLandAt)) chargeStep(dt);   // GDD-D112, D116: the zone charges alongside the boss from its landing and holds at 100% until it dies
                if (HlTune.TrickleDuringCharge && TrickleFrom < 0 && w5Anchor >= 0 && Queue.Count == 0 && Row == Rules.Waves.Length) TrickleFrom = Tick;   // GDD-D120: wave 5's list is spent
                if (TrickleFrom >= 0) chargeTrickle();
            }
            else if (Phase == ExtractPhase.Charge && Tick > PhaseTick) updateCharge(dt);
            else if (Phase == ExtractPhase.Secure && Tick > PhaseTick) updateSecure(dt, inputs);
        }

        // Wave 5's boss (or Elite) is down, or wave 5 cleared without one: an Uplink raid goes Secure (GDD-D265), any other raid charges (GDD-D101).
        internal void bossDown() { if (QuietEnd) enterSecure(); else startCharge(); }

        void enterSecure()
        {
            Phase = ExtractPhase.Secure; PhaseTick = Tick; ExtractLingerAt = -1;
            TerminalHoldT = 0; TerminalHoldBy = -1; foreach (var q in Mechs) q.ActivateT = 0;
            TrickleFrom = -1; trickleStep = 0;
            podAt.Clear();       // no pod lands from here on
            cancelResponses();   // nor a splice response (none should be pending: the activation cancelled them)
            Queue.Clear(); Held.Clear();   // nor what was still queued or held for the boss stage
            Emit(HlEv.UplinkSecure, 0, 0, ExtractX, ExtractY, ExtractZ);
        }

        // GDD-D265: the extract hold (the activation's arbitration) and then the shared countdown.
        void updateSecure(float dt, PilotInput[] inputs)
        {
            if (ExtractLingerAt >= 0) { if (Tick >= ExtractLingerAt) extract(); return; }
            int by = -1;
            if (TerminalHoldBy >= 0 && terminalUse(TerminalHoldBy, inputs)) by = TerminalHoldBy;
            else for (int i = 0; i < Mechs.Count; i++) if (terminalUse(i, inputs)) { by = i; break; }
            for (int i = 0; i < Mechs.Count; i++)
            {
                var q = Mechs[i];
                if (i == by || q.ActivateT <= 0) continue;
                Emit(HlEv.ExtractHold, q.Idx, 0, q.X, q.Y, q.Z, ExtractHoldFill); q.ActivateT = 0;   // let go: the progress stays
            }
            TerminalHoldBy = by;
            if (by < 0) return;
            var h = Mechs[by];
            bool first = h.ActivateT <= 0;
            TerminalHoldT += dt; h.ActivateT = TerminalHoldT;
            if (TerminalHoldT >= HlTune.ExtractHold - 1e-4f)
            {
                ExtractLingerAt = Tick + Ticks(HlTune.ExtractLinger);
                foreach (var m in Mechs) m.ActivateT = 0;
                TerminalHoldBy = -1;
                Emit(HlEv.ExtractCountdown, h.Idx, 0, ExtractX, ExtractY, ExtractZ, HlTune.ExtractLinger);
                return;
            }
            if (first || (int)Math.Round(TerminalHoldT * FixedClock.Hz) % 15 == 0) Emit(HlEv.ExtractHold, h.Idx, 1, h.X, h.Y, h.Z, ExtractHoldFill);
        }

        /// <summary>GDD-D265: the extract hold's kept progress, 0..1.</summary>
        public float ExtractHoldFill => Phase != ExtractPhase.Secure ? 0f : ExtractLingerAt >= 0 ? 1f : Math.Min(1f, TerminalHoldT / Math.Max(1e-4f, HlTune.ExtractHold));

        // Wave 4 is clear (WaveCleared has fired): the terminal lights (no zone yet), a trail of scrap runs from the mech nearest it along the Route,
        // and after ApproachGrace the light approach trickle starts (GDD-D107). The revive check (G) runs here, before the point lights: the wave-4
        // clear is the last one that revives. A wave-4 pod not yet due never drops (its wave is clear), as after any other clear.
        void openExtract()
        {
            reviveCheck();
            podAt.Clear();
            Phase = ExtractPhase.Approach; PhaseTick = Tick;
            foreach (var q in Mechs) q.ActivateT = 0;
            TerminalHoldT = 0; TerminalHoldBy = -1;
            Emit(HlEv.ExtractOpen, 0, 0, ExtractX, ExtractY, ExtractZ, ZoneFull);
            scrapTrail();
        }

        // GDD-D209 (1): an Uplink raid with splice responses lights its terminal at the drop (locked while relays are needed): the relays show, the
        // trail runs from the insertion through them (in the shortest whole walk) to the terminal. GDD-D228, D229: no roster lands; the stream starts
        // (RaidDirector) and the raid is at stage 1. A dev jump back after it keeps the terminal lit: no second trail.
        bool uplinkOpened;
        void openUplink()
        {
            Breather = 0;
            if (!uplinkOpened) { uplinkOpened = true; UplinkStage = Math.Max(1, UplinkStage); openExtract(); startStream(); return; }
            Phase = ExtractPhase.Approach; PhaseTick = Tick;
        }

        // TrailLo to TrailHi cubes at each Route waypoint ahead of the mech nearest the point (not on the point itself).
        void scrapTrail()
        {
            var m = nearestPlayer(ExtractX, ExtractZ);
            if (m == null) return;
            var route = Level.Route;
            routeProject(m.X, m.Z, out float sm, out _, out _);
            float arc = 0;
            if (RelaysLocked)
            {   // GDD-D167 (6): the same cubes (one draw per waypoint ahead, as below), laid in legs through the relays still needed (RaidRelays)
                int total = 0;
                for (int i = 0; i < route.Length - 1; i++)
                {
                    if (i > 0) arc += (float)Math.Sqrt(Dist2(route[i - 1][0], route[i - 1][2], route[i][0], route[i][2]));
                    if (arc < sm) continue;
                    int n = HlTune.TrailLo + Rng.Range(0, HlTune.TrailHi - HlTune.TrailLo + 1);
                    for (int k = 0; k < n; k++) { Rng.Float(); Rng.Float(); }   // today's draws, so the total is today's to the cube
                    total += n;
                }
                relayTrail(total);
                return;
            }
            relayTrail(0);   // no relay needed: today's trail; the views' trail goal is the terminal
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

        // A living mech in reach of the terminal holding Use for ActivateHold in all starts wave 5 (GDD-D103). GDD-D207 (2): a let-go or a step out of
        // reach keeps the progress on the terminal (TerminalHoldT), as a splice; one pilot holds at a time (the holder keeps it while it holds, then the
        // first in slot order), so two pilots never stack. The holder's ActivateT mirrors the kept progress; everyone else's is 0.
        void updateActivation(float dt, PilotInput[] inputs)
        {
            int by = -1;
            if (TerminalHoldBy >= 0 && terminalUse(TerminalHoldBy, inputs)) by = TerminalHoldBy;
            else for (int i = 0; i < Mechs.Count; i++) if (terminalUse(i, inputs)) { by = i; break; }
            for (int i = 0; i < Mechs.Count; i++)
            {
                var q = Mechs[i];
                if (i == by || q.ActivateT <= 0) continue;
                Emit(HlEv.ActivateHold, q.Idx, 0, q.X, q.Y, q.Z, TerminalHold); q.ActivateT = 0;   // let go (or another took it): the progress stays on the terminal
            }
            TerminalHoldBy = by;
            if (by < 0) return;
            var h = Mechs[by];
            bool first = h.ActivateT <= 0;
            TerminalHoldT += dt; h.ActivateT = TerminalHoldT;
            if (TerminalHoldT >= Rules.ActivateHold - 1e-4f) { activate(h); return; }
            if (first || (int)Math.Round(TerminalHoldT * FixedClock.Hz) % 15 == 0) Emit(HlEv.ActivateHold, h.Idx, 1, h.X, h.Y, h.Z, TerminalHold);
        }

        // Pilot i holds E on the terminal this tick: alive, in reach, the terminal is its pick (GDD-D167, D207: one arbitration), not locked by the relays.
        bool terminalUse(int i, PilotInput[] inputs)
        {
            var q = Mechs[i];
            return !q.Dead && inputs != null && i < inputs.Length && inputs[i].Using && InReach(q) && HoldTarget(i, inputs, out _) == HoldTerminal && !relaysRefuse(i);
        }

        void activate(Mech q)
        {
            Phase = ExtractPhase.Boss; ChargeBossId = 0; PhaseTick = Tick; Activator = q.Idx; ActivatedAt = Tick;   // the zone grows from this tick (ZoneGrowth)
            Charge = 0; lastInside = -1; chargeTickT = 0;   // GDD-D112, D116: and charges from the boss's landing
            foreach (var m in Mechs) m.ActivateT = 0;
            TerminalHoldT = 0; TerminalHoldBy = -1;
            TrickleFrom = -1; trickleStep = 0;
            recallTrickle();     // GDD-D228 (4): the stream's units lift off with the rest of the trickle
            stopStream();        // GDD-D229 (9): the stream stops and its credits clear
            relaysActivated();   // GDD-D167 (AH-5): the relay sites go quiet and call nothing more
            cancelResponses();   // GDD-D209 (EX-4): every splice response not landed yet is cancelled (the living count inside wave 5's cap)
            Emit(HlEv.Activated, q.Idx, 0, ExtractX, ExtractY, ExtractZ, HlTune.ZoneGrowTime);
            bossOpening = Responses;   // kr0 2026-12-02: the boss stage's roster takes no Crackdown extra mobs (RaidCrackdown.BossFightUp)
            beginWave(Rules.Waves.Length);   // GDD-D228 (2): in an Uplink raid the boss stage (beginBossStage), no wave
            bossOpening = false;
            stageLanding();
        }

        // GDD-D120: the approach trickle's leftovers lift off at the activation: gone, with no scrap, Bandwidth, kill credit or stats.
        void recallTrickle()
        {
            foreach (var e in Enemies)
            {
                if (!e.Alive || !e.Trickle || e.Crack) continue;   // GDD-D137: a Crackdown patrol stays: the meter never clears
                e.Alive = false; e.Hp = 0; e.GuardHp = 0;   // EX-3: a recalled relay guard is no hit, so no quiet site wakes
                Emit(HlEv.TrickleRecalled, e.Id, (int)e.Kind, e.X, e.Y, e.Z);
            }
        }

        // GDD-D116: the landing spot is picked now by GDD-D105's rule (away from the activator, clear of every mech as they stand now) and fixed; the drop-in
        // starts so that its fall (stepDrop, from DropHeight) ends on ActivatedAt + BossLandDelay. Whoever stands on the marker then takes the landing stomp.
        void stageLanding()
        {
            BossLandAt = -1; BossLandNode = -1; bossDropAt = -1;
            if (Queue.Count == 0 || (Queue[0] != 6 && Queue[0] != 2)) return;   // no boss or Elite slot: nothing to stage
            float r, h;
            bool warden = Queue[0] == 6 && WardenWave;   // GDD-D133: the Warden's marker is LandFrom out and LandMechClear from every mech
            if (warden) { r = HlWarden.HitR; h = 2f * HlWarden.HitY; } else if (Queue[0] == 6) { r = HlRoster.BossRadius; h = Move.BossHeight; } else BodyOf(EnemyKind.Walker, true, out r, out h);
            int n = warden ? pickPointLanding(r, h, HlWarden.LandFrom, HlWarden.LandMechClear) : pickPointLanding(r, h);
            if (n < 0) return;
            BossLandNode = n; BossLandX = Nav.NX[n]; BossLandY = Nav.NY[n]; BossLandZ = Nav.NZ[n];
            BossLandAt = ActivatedAt + Ticks(HlTune.BossLandDelay);
            bossDropAt = BossLandAt - (DropTicks(BossLandX, BossLandZ, BossLandY, r) - 1);   // the drop-in's first fall step runs on its spawn tick
            Emit(HlEv.BossIncoming, Activator, BossLandAt, BossLandX, BossLandY, BossLandZ, HlTune.BossLandDelay);
        }

        // How many stepDrop ticks a body dropped in at (x, z) over floorY falls before it touches down (the same arithmetic as stepDrop).
        int DropTicks(float x, float z, float floorY, float r)
        {
            float y = floorY + HlTune.DropHeight, vy = 0, dt = FixedClock.Dt;
            for (int k = 1; k < 100000; k++)
            {
                vy -= HlTune.DropGravity * dt; y += vy * dt;
                if (y <= FloorAt(x, z, r, y)) return k;
            }
            return 1;
        }

        // GDD-D120: wave 5's minors alive now: everything but its boss (or the Elite in the boss slot) and the enraged tick swarm; the charge trickle counts.
        public int Wave5Minors()
        {
            int n = 0;
            foreach (var e in Enemies) if (e.Alive && e.Id != ChargeBossId && e.Kind != EnemyKind.Boss && e.Owner == 0) n++;
            return n;
        }

        bool Minors5Full() => Wave5Minors() > Wave5RefillNow && w5Left <= 0;   // more than Wave5Refill left (the queue is waiting on kills)

        /// <summary>GDD-D120: room left under the cap now (drops still owed by a group count as taken).</summary>
        public int Wave5Room => Math.Max(0, Wave5CapNow - Wave5Minors() - w5Left);
        /// <summary>GDD-D120's cap at this raid's level (GDD-D186: lower at level 1; GDD-D187: lower round the Warden, whose riders, legs and platforms are outside the cap).</summary>
        public int Wave5CapNow => SoloWarden ? HlTune.WardenSoloCap : LevelNo <= HlTune.Wave5LowLevels || WardenWave ? HlTune.Wave5CapLow : HlTune.Wave5Cap;
        /// <summary>GDD-D200: the Warden's wave with one pilot: the solo add cap, gap and refill.</summary>
        public bool SoloWarden => WardenWave && Mechs.Count == 1;
        int Wave5RefillNow => SoloWarden ? 0 : HlTune.Wave5Refill;
        float Wave5GapNow => SoloWarden ? HlTune.WardenSoloGap : HlTune.Wave5GroupGap;

        // GDD-D116, D120: wave 5's queue after the activation (updateWave calls it while the queue holds anything). The point lander drops first, on the staged
        // tick; the rest lands in groups that only fill up to Wave5Cap: the first Wave5First after the landing, the next when Wave5Refill or fewer are left or
        // Wave5GroupGap after the last group. Within a group the drops keep the wave's stagger (a tick pack still lands together).
        void wave5Release(float dt)
        {
            byte k0 = Queue[0];
            if ((k0 == 6 || k0 == 2) && ChargeBossId == 0 && w5Anchor < 0)
            {
                if (bossDropAt >= 0 && Tick < bossDropAt) return;   // GDD-D116: the marker is down, the boss is not yet
                Queue.RemoveAt(0); Spawn(k0); SpawnT = Rules.WaveStagger;
                if (ChargeBossId == 0) w5Anchor = Tick;              // it found nowhere to land: the groups count from now
                return;
            }
            if (w5Anchor < 0)
            {
                if (ChargeBossId != 0)
                {   // the lander is on its way down: wait for its touch-down (wave5Landed); if it died in the fall (killBot, a dev clear) the groups count from now, so the wave still lands
                    bool falling = false; foreach (var e in Enemies) if (e.Id == ChargeBossId && e.Alive) { falling = true; break; }
                    if (falling) return;
                    w5Anchor = Tick;
                }
                else w5Anchor = BossLandAt >= 0 ? BossLandAt : Tick;   // no lander in this wave: count from the staged tick
            }
            if (Tick < w5Anchor + Ticks(SoloWarden ? HlTune.WardenSoloFirst : HlTune.Wave5First)) return;   // GDD-D200: later for a solo Warden
            if (w5Left <= 0)
            {
                int minors = Wave5Minors();
                if (w5Group >= 0 && minors > Wave5RefillNow && Tick - w5Group < Ticks(Wave5GapNow)) return;
                int room = Wave5CapNow - minors;
                if (room <= 0) return;
                w5Left = room; w5Group = Tick; SpawnT = 0;
            }
            if ((SpawnT -= dt) > 0) return;
            SpawnT = Rules.WaveStagger; byte k = Queue[0]; Queue.RemoveAt(0); Spawn(k); w5Left--;
            if (CodeOf(k) == 4 && Queue.Count > 0 && CodeOf(Queue[0]) == 4 && w5Left > 0) SpawnT = HlRoster.TickPackGap;   // a tick pack lands together
            if (Queue.Count == 0) w5Left = 0;
        }

        /// <summary>GDD-D120: the lander's first touch-down (stepDrop): the groups count from it.</summary>
        internal void wave5Landed(Enemy b) { if (b.Id == ChargeBossId && w5Anchor < 0) w5Anchor = Tick; }

        // The approach trickle (GDD-D107): nothing for ApproachGrace, then one drone every ApproachEvery ahead along the Route, at most ApproachCap
        // alive; it never grows, however long the team waits (so farming before E stays possible but light).
        void approachTrickle(float dt)
        {
            int el = Tick - PhaseTick - Ticks(Rules.ApproachGrace);
            if (el < 0 || el % Ticks(Rules.ApproachEvery) != 0) return;
            int cap = Rules.ApproachCap;
            if (UplinkEase && Responses && RelaysPlaced > 0)   // GDD-D226 (1): at alert 1 none before the first splice, 1 alive until the second
            {
                if (RelaysSpliced < 1) return;
                if (RelaysSpliced < 2) cap = Math.Min(cap, 1);
            }
            if (HunterRoom(RelaysPlaced > 0 ? trickleTarget() : nearestPlayer(ExtractX, ExtractZ)) <= 0) return;   // GDD-D167 (5): a full pilot gets no trickle drone
            dropTrickle(false, 1, cap, false);
        }

        // Wave 5's boss (or Elite) is down: the charge trickle comes, and the zone goes on charging from where it stood (GDD-D112: it has charged
        // since the activation; at 100% the prompt opens on the next tick).
        internal void startCharge()
        {
            Phase = ExtractPhase.Charge; PhaseTick = Tick; lastInside = -1; chargeTickT = 0;
            if (TrickleFrom < 0) { TrickleFrom = Tick; trickleStep = 0; }   // GDD-D112: the trickle starts at the death (GDD-D120: unless wave 5's spent list started it already)
            Emit(HlEv.ChargeStart, 0, 0, ExtractX, ExtractY, ExtractZ);
        }

        // After the boss: the charge goes on; at 100% the prompt opens; the charge trickle comes.
        void updateCharge(float dt)
        {
            chargeStep(dt);
            if (Charge >= 1f) { Emit(HlEv.ChargeDone, 0); beginChoose(); return; }
            chargeTrickle();
        }

        // The charge trickle, counted from TrickleFrom: one more enemy a drop every TrickleStepEvery, a walker first from TrickleWalkerAt (GDD-D103), inside its own
        // TrickleCap and wave 5's cap (GDD-D120).
        void chargeTrickle()
        {
            int el = Tick - TrickleFrom;
            if (SoloWarden && el < Ticks(HlTune.WardenSoloFirst)) return;   // GDD-D200: a solo Warden's trickle starts late and comes slower
            if (el <= 0 || el % Ticks(SoloWarden ? HlTune.WardenSoloGap : Rules.TrickleEvery) != 0) return;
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
            foreach (var e in Enemies) if (e.Alive && e.Trickle && !e.Crack && !e.Relay) living++;   // GDD-D137: Crackdown patrols have their own cap; GDD-D167 (EX-1): so do relay guards and responses
            int room = charge ? Wave5Room : int.MaxValue;   // GDD-D120: the charge trickle fills only wave 5's room
            for (int k = 0; k < n && living < cap && room > 0; k++, room--)
            {
                bool w = walker && k == 0;
                int node = charge ? pickOutside(HlTune.TrickleLo, HlTune.TrickleHi, w) : pickTrickle();
                if (node < 0 || (!charge && HunterRoomAt(Nav.NX[node], Nav.NZ[node]) <= 0)) break;   // GDD-D167 (5): never onto a full pilot
                var e = dropIn(w ? EnemyKind.Walker : EnemyKind.Drone, false, Nav.NX[node], Nav.NZ[node], Nav.NY[node]);
                e.Trickle = true; living++; chargeHunter(e);   // relays build audit EX-2
            }
        }

        // ---- where the trickle and wave 5 land

        // A node lo to hi metres from the point, near its floor height (and with a walk to a mech for a walker), or -1.
        internal int pickAround(float lo, float hi, bool walks, bool pockets = false)
        {
            bool inPockets = pockets && Level.Pockets.Count > 0;
            cands.Clear();
            float lo2 = lo * lo, hi2 = hi * hi;
            for (int n = 0; n < Nav.Count; n++)
            {
                if (!Nav.Alive[n] || Math.Abs(Nav.NY[n] - ExtractY) > HlTune.AroundFloor) continue;
                float d2 = Dist2(Nav.NX[n], Nav.NZ[n], ExtractX, ExtractZ);
                if (d2 < lo2 || d2 > hi2) continue;
                if (inPockets && Level.PocketAt(Nav.NX[n], Nav.NZ[n]) < 0) continue;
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
            // GDD-D121: wave 5's rest and the charge trickle land in the spawn pockets around the plaza; with none usable, anywhere in the ring.
            int n = pickAround(lo, hi, walks, true);
            if (n < 0) n = pickAround(lo, hi * HlTune.OutsideWiden, walks, true);
            if (n < 0) n = pickAround(lo, hi, walks);
            return n >= 0 ? n : pickAround(lo, hi * HlTune.OutsideWiden, walks);
        }

        // The approach trickle: ApproachLo to ApproachHi metres along the Route ahead of the mech nearest the point, within ApproachLateral of the
        // Route and near its floor, never within AroundLo of the terminal (GDD-D103: no drone waits where the zone will grow); with nothing ahead
        // it lands AroundLo to AroundHi around the terminal.
        internal int pickTrickle()
        {
            var m = RelaysPlaced > 0 ? trickleTarget() : nearestPlayer(ExtractX, ExtractZ);   // GDD-D167 (EX-11): the pilot with the most room under the cap
            if (m == null) return -1;
            if (RelaysLocked) { int a = pickTrickleAhead(m); if (a >= 0) return a; }   // ... landing ahead of it toward its next relay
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

        // GDD-D167 (6): ApproachLo to ApproachHi from the mech, within 45 degrees of the line to its next goal (the nearest unspliced relay), near the
        // mech's floor, never within AroundLo of the terminal. -1 when none (the Route rule then picks).
        int pickTrickleAhead(Mech m)
        {
            Relay goal = null; float gd = float.MaxValue;
            foreach (var r in Relays) if (!r.Spliced) { float d = Dist2(m.X, m.Z, r.X, r.Z); if (d < gd) { gd = d; goal = r; } }
            if (goal == null) return -1;
            float ux = goal.X - m.X, uz = goal.Z - m.Z, ul = (float)Math.Sqrt(ux * ux + uz * uz);
            if (ul < 1f) return -1;
            ux /= ul; uz /= ul;
            cands.Clear();
            for (int n = 0; n < Nav.Count; n++)
            {
                if (!Nav.Alive[n] || Math.Abs(Nav.NY[n] - m.Y) > HlTune.AroundFloor) continue;
                float dx = Nav.NX[n] - m.X, dz = Nav.NZ[n] - m.Z, d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d < HlTune.ApproachLo || d > HlTune.ApproachHi || (dx * ux + dz * uz) < 0.7071f * d) continue;
                if (Dist2(Nav.NX[n], Nav.NZ[n], ExtractX, ExtractZ) < HlTune.AroundLo * HlTune.AroundLo) continue;
                cands.Add(n);
            }
            return cands.Count > 0 ? cands[Rng.Range(0, cands.Count)] : -1;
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
            Phase = n == Rules.Waves.Length ? ExtractPhase.Boss : Responses && uplinkOpened ? ExtractPhase.Approach : ExtractPhase.Waves;   // GDD-D209: a roster jump keeps the terminal lit
            responsesDevReset();
            ChargeBossId = 0; FinalClear = false; Charge = 0; PhaseTick = Tick; Activator = -1;
            BossLandAt = -1; BossLandNode = -1; bossDropAt = -1; TrickleFrom = -1; trickleStep = 0;   // GDD-D116: a dev jump lands wave 5 at once (no staging)
            ActivatedAt = n == Rules.Waves.Length ? Tick : -1;
            foreach (var q in Mechs) q.ActivateT = 0;
            TerminalHoldT = 0; TerminalHoldBy = -1; ExtractLingerAt = -1;
        }

        void HashExtract(ref StateHasher h)
        {
            if (Phase == ExtractPhase.Waves && ChargeBossId == 0 && !FinalClear) return;   // waves 1 to 4 hash as before the point existed
            h.U(0xE47); h.U((ulong)Phase); h.F(Charge); h.U((ulong)ChargeBossId); h.B(FinalClear); h.U((ulong)PhaseTick);
            h.F(chargeTickT); h.U((ulong)trickleStep); h.U((ulong)(lastInside + 1));
            if (Activator >= 0) { h.U(0xAC1); h.U((ulong)Activator); }
            if (ActivatedAt >= 0) { h.U(0xACA); h.U((ulong)ActivatedAt); }
            if (BossLandAt >= 0) { h.U(0xB1A); h.U((ulong)BossLandAt); h.U((ulong)BossLandNode); h.U((ulong)bossDropAt); }
            if (w5Anchor >= 0 || w5Group >= 0 || w5Left > 0) { h.U(0x5CA); h.U((ulong)(w5Anchor + 1)); h.U((ulong)(w5Group + 1)); h.U((ulong)w5Left); }
            if (TrickleFrom >= 0) { h.U(0x7F1); h.U((ulong)TrickleFrom); }
            if (TerminalHoldT > 0 || TerminalHoldBy >= 0) { h.U(0x7E2); h.F(TerminalHoldT); h.U((ulong)(TerminalHoldBy + 1)); }   // GDD-D207: the hack's kept progress
            if (ExtractLingerAt >= 0) { h.U(0x5EC); h.U((ulong)ExtractLingerAt); }   // GDD-D265: the shared extract countdown
        }
    }
}
