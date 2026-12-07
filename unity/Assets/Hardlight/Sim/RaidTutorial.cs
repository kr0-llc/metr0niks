using System;
using Hardlight.Gen;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    /// <summary>GDD-D213's numbers (architect defaults; kr0 settles them in play).</summary>
    public static class TutTune
    {
        public const float MoveR = 5f;               // MOVE passes with the mech's centre this close to the mark (plan)
        public const float Hint1 = 15f, Hint2 = 30f, Hint3 = 45f;   // GF-3: the line again, the plain line, the ease
        public const int Drones = 2;                 // SHOOT: two State riot drones
        public const float DroneSpread = 5f;         // ... dropped this far either side of the drones' mark (across the street)
        public const float WalkerHp = 80f;           // HEAVY: so a Perfect (pile 45 x 2 = 90) kills it and a Good (45) does not
        public const float LightMul = 0.25f;         // HEAVY: the light guns do a quarter to the walker until a Good heavy lands
        public const float AtbRefill = 2f;           // HEAVY: the heavy's bar refills in this many seconds during the beat
        public const float RingR = 7.3f;             // HEAVY: the reach ring on the walker's marker (the pile's reach from the mech's centre; a view reads it)
        public const float MissCount = 1f;           // HEAVY: Dz33's count after a Miss (the views'; the sim emits TutTick with it)
        public const float WalkerLeash = 90f;        // HEAVY: a walker knocked or strayed this far from the mech lifts off and another drops (past the whole beat path, so a walker on its way is never lifted)
        public const float DroneDmgMul = 0.4f;       // SHOOT: the training drones' damage on top of DmgMul (a fresh pilot's first fight: kr0 2026-12-02 playtest, dead in 45 s)
        public const float DmgMul = 0.5f;            // the tutorial's State units deal half damage
        public const float WalkerNear = 45f, WalkerDrop = 28f;   // HEAVY (QA F2): a walker mark this far from the pilot drops the walker this far from the pilot instead
        public const float WalkerStand = 6f;         // HEAVY (QA F2): the calm training walker stops this far from the mech (inside the 7.3 m ring, not on top of it)
        public const float ArmorFloor = 0.3f;        // QA 2026-12-06 (F1, twice reported): a hit during the beats never takes the pilot under this share of max armour
        public const float BoxReach = RelayTune.Reach, BoxReachDy = RelayTune.ReachDy;   // HOLD E: the relay's reach (GDD-D207) ...
        public const float BoxHold = RelayTune.HoldTime;   // ... and its 2.5 s hold, kept on a let-go
        public const float EaseReach = 2f;           // the ease (45 s): the box's reach x2
        public const float EaseRange = 18f, EaseAlt = 4f;   // the ease: the drones close to this range and hover this far over their floor
        public const float SkipHintFor = 10f;        // GF-8: ESC · SKIP TRAINING under the line for MOVE's first 10 s (the views')
        public const float FallbackMove = 25f, FallbackDrones = 58f, FallbackWalker = 64f;   // a map without `tut-*` marks: along the line from the insertion to the zone
    }

    /// <summary>GDD-D213: First Light's beats, in order. Off: no training on this raid; Done: the beats ended or were skipped.</summary>
    public enum TutStep : byte { Off = 0, Move = 1, JetDash = 2, Shoot = 3, Heavy = 4, Box = 5, Done = 6 }

    public sealed partial class Enemy
    {
        /// <summary>GDD-D213: a First Light training unit: 1 a SHOOT drone, 2 the HEAVY walker (0 none). Not a wave unit (isWaveUnit), never contests the
        /// zone, deals TutTune.DmgMul, pays as usual. Hashed only when set.</summary>
        public byte Tut;
    }

    // GDD-D213 First Light, the tutorial (kr0 2026-11-30: "The Krew needs to clear the area near the insertion point you have the only mech do it.
    // User gets onboarded, including for heavy weapon use."). Only a solo Liberation whose spec trains (RaidSpec.Tutorial; co-op never does). Five
    // beats along the street from the insertion to the zone, before the zone's waves, each ended only by its own input: MOVE (reach the move mark),
    // JET AND DASH (one of each: a tick per verb; legs that cannot dash, which in the sim cannot jet either, skip it), SHOOT (two riot drones down),
    // HEAVY (a Good or Perfect heavy hit on the 80-armour walker; light guns x0.25 on it until then; its bar refills in 2 s; a Miss gets another try;
    // a walker lost before a Good hit is replaced, so the beat never ends without one and never softlocks), HOLD E (a Krew junction box at the zone's
    // near edge: the relay's reach, line and 2.5 s hold through HoldPick, but no guards, alert, noise, response, trail or relay count). Each beat
    // counts its seconds (TutT): at 15 s and 30 s the line and Dz33 again (TutBeat B 1, 2), at 45 s the ease (the drones lower and closer, the
    // Perfect window widened to the Good band, the box's reach doubled). While the beats run: no wave is called (RaidLiberation), Crackdown time
    // stands still but noise counts and no patrol lands (RaidCrackdown), the band-2 vault stays sealed (RaidVaults.VaultShut). Wave 1 then comes on
    // the first zone entry or 20 s after the beats end. SkipTutorial (SKIP TRAINING) ends them at once: its units lift off unpaid. Every draw is the
    // raid Rng in tick order (the units' drop-in); a raid that does not train hashes as before.
    public sealed partial class Raid
    {
        /// <summary>The beat now (Off on a raid that does not train).</summary>
        public TutStep TutStage { get; private set; }
        /// <summary>Seconds into the beat now (the hint ladder's clock).</summary>
        public float TutT { get; private set; }
        /// <summary>The hint ladder's step in this beat: 0, then 1 at 15 s, 2 at 30 s, 3 at 45 s (the ease).</summary>
        public int TutHint { get; private set; }
        public bool TutJetDone { get; private set; }
        public bool TutDashDone { get; private set; }
        /// <summary>GDD-D279 (kr0 2026-12-07, report c503f6eb): JET AND DASH also wants one air dash, a dash while airborne (a ground dash never counts).</summary>
        public bool TutAirDashDone { get; private set; }
        /// <summary>GDD-D279: this raid's JET AND DASH asks for the air dash (the rules have it).</summary>
        public bool TutWantsAirDash => Rules.Has(Features.AirDash);
        /// <summary>SHOOT: tutorial drones down so far (0 to TutTune.Drones).</summary>
        public int TutDronesDown { get; private set; }
        /// <summary>HEAVY: a Good or Perfect heavy hit has landed on the tutorial walker (the beat's pass; the light guns do full damage from then).</summary>
        public bool TutHeavyLanded { get; private set; }
        public int TutMisses { get; private set; }
        /// <summary>HEAVY: the tutorial walker in play (its enemy id; 0 none yet or between two).</summary>
        public int TutWalkerId { get; private set; }
        /// <summary>HOLD E: the kept hold on the box, in ticks.</summary>
        public int TutBoxTicks { get; private set; }
        public bool TutBoxSpliced { get; private set; }
        public bool TutSkipped { get; private set; }
        /// <summary>The tick the beats ended or were skipped (-1 not yet, or no training).</summary>
        public int TutDoneTick { get; private set; } = -1;
        /// <summary>The beats' spots: the move mark, the drones' drop, the walker's drop, the box (centres in plan, floor heights).</summary>
        public float TutMoveX, TutMoveY, TutMoveZ, TutDroneX, TutDroneY, TutDroneZ, TutWalkerX, TutWalkerY, TutWalkerZ, TutBoxX, TutBoxY, TutBoxZ;
        public bool HasTutMarks;                      // the map has the four `tut-*` marks (else the spots fall back along the street)

        /// <summary>This raid trains: a solo Liberation whose spec asks for it.</summary>
        public bool TutOn => Spec.Tutorial && Spec.Kind == RaidKind.Liberation && Mechs.Count == 1;
        /// <summary>The beats are running (from the first tick until the box is spliced or the pilot skips).</summary>
        public bool TutActive => TutStage >= TutStep.Move && TutStage < TutStep.Done;
        /// <summary>The beats ended or were skipped this raid (the game marks Opening.Trained).</summary>
        public bool TutFinished => TutStage == TutStep.Done;
        /// <summary>The 45 s ease is on in the beat now.</summary>
        public bool TutEased => TutActive && TutHint >= 3;
        /// <summary>HOLD E: the box's kept hold, 0..1.</summary>
        public float TutBoxHold => Math.Min(1f, TutBoxTicks / (float)RelayHoldTicks);
        /// <summary>HOLD E: the box's reach in plan now (x2 under the ease).</summary>
        public float TutBoxReach => TutTune.BoxReach * (TutStage == TutStep.Box && TutEased ? TutTune.EaseReach : 1f);
        /// <summary>The box's splice point (the hold's line ends here).</summary>
        public float TutBoxPointY => TutBoxY + RelaySites.RelayMid;
        /// <summary>GDD-D213 (2): a Liberation's State cameras show once the box is spliced (or with no training at all, or skipped); First Light's (kr0 2026-12-02) once the hunt begins, after the Netsight look: in the world, on the radar, hittable.</summary>
        public bool LibCamsShown => LibFirstLight ? FlCamsRevealed : !TutOn || TutStage == TutStep.Done;
        /// <summary>The beat's target now (the views' marker): the move mark, the nearest tutorial drone, the walker, the box. False when none.</summary>
        public bool TutTarget(out float x, out float y, out float z)
        {
            x = y = z = 0;
            switch (TutStage)
            {
                case TutStep.Move: x = TutMoveX; y = TutMoveY; z = TutMoveZ; return true;
                case TutStep.Shoot: foreach (var e in Enemies) if (e.Alive && e.Tut == 1) { x = e.X; y = e.Y; z = e.Z; return true; } x = TutDroneX; y = TutDroneY; z = TutDroneZ; return true;
                case TutStep.Heavy: foreach (var e in Enemies) if (e.Alive && e.Id == TutWalkerId) { x = e.X; y = e.Y; z = e.Z; return true; } x = TutWalkerX; y = TutWalkerY; z = TutWalkerZ; return true;
                case TutStep.Box: x = TutBoxX; y = TutBoxY; z = TutBoxZ; return true;
                default: return false;
            }
        }

        int tutEv;   // the first event of this tick the beats read (Step's garrEv)
        internal bool tutBeam;   // set while the plasma cutter's beam hits (RaidItems.firePlasma): its Light hit is the cutter's heavy here

        /// <summary>The pilot's heavy in HEAVY: none fitted (the beat is skipped), the plasma cutter (a beam hit passes, no ring), or a ringed heavy.</summary>
        public bool TutNoHeavy => Mechs.Count > 0 && Mechs[0].Loadout != null && Mechs[0].Loadout.Fitted[(int)Slot.ArmL] == null;
        public bool TutCutter => Mechs.Count > 0 && !TutNoHeavy && Mechs[0].Stats.Heavy == HeavyKind.Plasma;

        // From the constructor, once the mechs and the zone are placed: the spots from the map's `tut-*` marks, or along the street.
        void initTutorial()
        {
            if (!TutOn) return;
            HasTutMarks = false;
            foreach (var m in Level.Marks)
            {
                if (m.Kind != MarkKind.Tutorial || m.Holds == null || m.Holds.Length < 1) continue;
                float x = m.X + 0.5f, z = m.Z + 0.5f, y = FloorAt(x, z, 0.5f, m.Y + 4f);
                switch (m.Holds[0])
                {
                    case 0: TutMoveX = x; TutMoveY = y; TutMoveZ = z; break;
                    case 1: TutDroneX = x; TutDroneY = y; TutDroneZ = z; break;
                    case 2: TutWalkerX = x; TutWalkerY = y; TutWalkerZ = z; break;
                    case 3: TutBoxX = x; TutBoxY = y; TutBoxZ = z; HasTutMarks = true; break;
                }
            }
            if (HasTutMarks) return;
            var q = Mechs[0];   // no marks (not the Undercity): the spots lie along the line from the insertion to the zone's near edge
            float dx = LibX - q.X, dz = LibZ - q.Z, d = Math.Max(1f, (float)Math.Sqrt(dx * dx + dz * dz)), ux = dx / d, uz = dz / d, edge = Math.Max(0f, d - LibR - 1f);
            void at(float t, out float x, out float y, out float z) { t = Math.Min(t, edge); x = q.X + ux * t; z = q.Z + uz * t; y = FloorAt(x, z, 0.5f, q.Y + 4f); }
            at(TutTune.FallbackMove, out TutMoveX, out TutMoveY, out TutMoveZ);
            at(TutTune.FallbackDrones, out TutDroneX, out TutDroneY, out TutDroneZ);
            at(TutTune.FallbackWalker, out TutWalkerX, out TutWalkerY, out TutWalkerZ);
            at(edge, out TutBoxX, out TutBoxY, out TutBoxZ);
        }

        // ---- once a tick (updateObjective, before the Liberation's own rules)

        void updateTutorial(float dt, PilotInput[] inputs)
        {
            if (!TutOn || State != RaidState.Playing) return;
            tutEv = garrEv;
            if (TutStage == TutStep.Off) { tutBegin(TutStep.Move); return; }
            if (!TutActive) return;
            var p = Mechs[0];
            if (p.Dead) return;
            TutT += dt;
            int hint = TutT >= TutTune.Hint3 ? 3 : TutT >= TutTune.Hint2 ? 2 : TutT >= TutTune.Hint1 ? 1 : 0;
            if (hint > TutHint) { TutHint = hint; tutSay(); }
            switch (TutStage)
            {
                case TutStep.Move:
                    if (Dist2(p.X, p.Z, TutMoveX, TutMoveZ) <= TutTune.MoveR * TutTune.MoveR) tutBegin(TutStep.JetDash);
                    break;
                case TutStep.JetDash:
                    for (int i = tutEv; i < Events.Count; i++)
                    {
                        var e = Events[i];
                        if (e.A != p.Idx) continue;
                        if (e.Type == HlEv.Jet && !TutJetDone) { TutJetDone = true; Emit(HlEv.TutTick, (int)TutStep.JetDash, 1, p.X, p.Y, p.Z); }
                        else if (e.Type == HlEv.Dash)
                        {
                            if (!TutDashDone) { TutDashDone = true; Emit(HlEv.TutTick, (int)TutStep.JetDash, 2, p.X, p.Y, p.Z); }
                            if (e.B == 1 && TutWantsAirDash && !TutAirDashDone) { TutAirDashDone = true; Emit(HlEv.TutTick, (int)TutStep.JetDash, 3, p.X, p.Y, p.Z); }   // GDD-D279: only a dash while airborne
                        }
                    }
                    if (p.Stats.NoDash || TutJetDone && TutDashDone && (TutAirDashDone || !TutWantsAirDash)) tutBegin(TutStep.Shoot);   // legs that cannot dash cannot jet in the sim either: nothing to teach
                    break;
                case TutStep.Shoot:
                {
                    int alive = 0; foreach (var e in Enemies) if (e.Alive && e.Tut == 1) alive++;
                    int down = TutTune.Drones - alive;
                    if (down > TutDronesDown) { TutDronesDown = down; Emit(HlEv.TutTick, (int)TutStep.Shoot, down, TutDroneX, TutDroneY, TutDroneZ); }
                    if (alive == 0) tutBegin(TutStep.Heavy);
                    break;
                }
                case TutStep.Heavy:
                    for (int i = tutEv; i < Events.Count; i++)
                    {
                        var e = Events[i];
                        if (e.Type == HlEv.Heavy && e.A == p.Idx && e.G == Grade.Miss && !TutHeavyLanded) { TutMisses++; Emit(HlEv.TutTick, (int)TutStep.Heavy, 0, p.X, p.Y, p.Z, TutTune.MissCount); }
                    }
                    if (TutHeavyLanded || TutNoHeavy) { tutBegin(TutStep.Box); break; }   // review M2: no heavy fitted, nothing to teach
                    if (!TutCutter && p.Ring < 0 && p.WinchOn == 0) p.Atb = Math.Min(Rules.AtbFill, p.Atb + Rules.AtbFill * dt / TutTune.AtbRefill);   // GF-2: the bar refills in 2 s
                    tutWalkerKeep(p);
                    break;
                case TutStep.Box:
                    if (HoldTarget(p.Idx, inputs, out _) == HoldBox)
                    {
                        if (TutBoxTicks == 0) Emit(HlEv.TutTick, (int)TutStep.Box, 1, TutBoxX, TutBoxPointY, TutBoxZ);
                        TutBoxTicks++;
                        if (TutBoxTicks >= RelayHoldTicks)
                        {
                            TutBoxSpliced = true;
                            Emit(HlEv.TutTick, (int)TutStep.Box, 2, TutBoxX, TutBoxPointY, TutBoxZ);
                            tutFinish(false);
                        }
                    }
                    break;
            }
        }

        // The next beat: its clock and ladder from 0, its units (SHOOT's drones, HEAVY's walker and a full bar), and the line.
        void tutBegin(TutStep s)
        {
            TutStage = s; TutT = 0f; TutHint = 0;
            var p = Mechs[0];
            if (s == TutStep.Shoot)
                for (int k = 0; k < TutTune.Drones; k++)
                {
                {
                    // in front of the pilot: the pair spreads across the line from the mech to the mark (never behind or to the side)
                    float ox = TutDroneX - p.X, oz = TutDroneZ - p.Z, od = Math.Max(1f, (float)Math.Sqrt(ox * ox + oz * oz));
                    float px = -oz / od, pz = ox / od, off = (k == 0 ? -1f : 1f) * TutTune.DroneSpread;
                    tutDrop(EnemyKind.Drone, 1, TutDroneX + px * off, TutDroneZ + pz * off, TutDroneY);
                }
                }
            else if (s == TutStep.Heavy) { if (TutNoHeavy) { tutBegin(TutStep.Box); return; } p.Atb = Rules.AtbFill; tutWalker(); }
            else if (s == TutStep.Box) tutLiftWalkers();   // review minor 2: a walker left after the pass leaves the box to the pilot
            tutSay();
        }

        void tutSay()
        {
            TutTarget(out float x, out float y, out float z);
            Emit(HlEv.TutBeat, (int)TutStage, TutHint, x, y, z, TutT);
        }

        Enemy tutDrop(EnemyKind kind, byte tut, float x, float z, float floorY)
        {
            var e = dropIn(kind, false, x, z, floorY);
            e.Tut = tut; e.DmgMul *= TutTune.DmgMul * (kind == EnemyKind.Drone ? TutTune.DroneDmgMul : 1f);
            if (kind == EnemyKind.Walker) e.Hp = e.MaxHp = TutTune.WalkerHp;
            return e;
        }

        // QA 2026-12-06 (F2): a pilot who kited the SHOOT drones far from the walker's mark waited ~35 s for it to walk 78 m; past WalkerNear the
        // walker drops WalkerDrop metres from the pilot toward its mark instead, on the nearest nav node (walkable floor).
        void tutWalker()
        {
            float x = TutWalkerX, y = TutWalkerY, z = TutWalkerZ;
            var p = Mechs[0];
            float dx = x - p.X, dz = z - p.Z, d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d > TutTune.WalkerNear)
            {
                float k = TutTune.WalkerDrop / d;
                int n = Nav.NodeAt(p.X + dx * k, p.Y, p.Z + dz * k);
                if (n >= 0) { x = Nav.NX[n]; z = Nav.NZ[n]; y = Nav.NY[n]; }
            }
            var e = tutDrop(EnemyKind.Walker, 2, x, z, y); TutWalkerId = e.Id;
        }

        // HEAVY never ends without a Good hit and never softlocks: a walker killed by the gun (or anything else) before it, or one left over
        // TutTune.WalkerLeash from the mech (knocked away, strayed), lifts off unpaid and another drops at the walker's mark.
        void tutWalkerKeep(Mech p)
        {
            Enemy w = null;
            foreach (var e in Enemies) if (e.Id == TutWalkerId) { w = e; break; }
            bool gone = w == null || !w.Alive;
            if (!gone && !w.Dropping && Dist2(w.X, w.Z, p.X, p.Z) > TutTune.WalkerLeash * TutTune.WalkerLeash)
            {
                w.Alive = false; w.Hp = 0; gone = true;
                Emit(HlEv.TrickleRecalled, w.Id, (int)w.Kind, w.X, w.Y, w.Z);
            }
            if (!gone) return;
            tutWalker();
            Emit(HlEv.TutTick, (int)TutStep.Heavy, 2, TutWalkerX, TutWalkerY, TutWalkerZ);
        }

        // The training walkers still up lift off unpaid (TrickleRecalled).
        void tutLiftWalkers()
        {
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.Tut != 2) continue;
                e.Alive = false; e.Hp = 0;
                Emit(HlEv.TrickleRecalled, e.Id, (int)e.Kind, e.X, e.Y, e.Z);
            }
        }

        /// <summary>RaidCombat.killBot (review M1): a training walker downed before HEAVY has passed pays nothing (no scrap, Bandwidth or kill stats);
        /// the one downed by the passing hit pays as usual (the pass is set before the kill).</summary>
        internal bool tutNoPay(Enemy b) => b.Tut == 2 && !TutHeavyLanded;

        void tutFinish(bool skipped)
        {
            TutStage = TutStep.Done; TutDoneTick = Tick; TutSkipped = skipped; TutT = 0f; TutHint = 0;
            Emit(HlEv.TutDone, skipped ? 1 : 0, 0, LibX, LibY, LibZ);
        }

        // ---- the hooks the other rules call

        /// <summary>RaidCombat.hitEnemy: a heavy hit on the tutorial walker. A Good or Perfect one, or a plasma cutter beam hit (tutBeam), passes
        /// HEAVY; a Miss does not.</summary>
        internal void tutHeavyHit(Enemy e, int by, HitKind kind, Grade grade)
        {
            if (TutStage != TutStep.Heavy || e.Tut != 2 || by != 0) return;
            bool beam = tutBeam && kind == HitKind.Light;   // review M2: the cutter's beam passes
            if (!beam && (kind != HitKind.Heavy || grade == Grade.Miss)) return;
            TutHeavyLanded = true;
        }

        /// <summary>RaidCombat.hitEnemy: the light guns' scale on a tutorial unit (x0.25 on the walker until a Good heavy has landed, else 1).</summary>
        internal float tutLightMul(Enemy e) => e.Tut == 2 && !TutHeavyLanded ? TutTune.LightMul : 1f;

        /// <summary>RaidCombat.updatePile: the ease widens the Perfect window to the Good band in HEAVY.</summary>
        internal Grade tutGrade(Grade g) => g == Grade.Good && TutStage == TutStep.Heavy && TutEased ? Grade.Perfect : g;

        /// <summary>HoldPick: feet at (x, y, z) splice the box: within TutBoxReach in plan, within the relay's height reach, a clear line to the box.</summary>
        internal bool tutBoxReach(float x, float y, float z)
        {
            if (TutStage != TutStep.Box) return false;
            float r = TutBoxReach;
            if (Dist2(x, z, TutBoxX, TutBoxZ) > r * r || Math.Abs(y - TutBoxY) > TutTune.BoxReachDy) return false;
            if (Dist2(x, z, LibX, LibZ) <= LibR * LibR) return false;   // review minor 3: never from inside the zone, so the splice never calls wave 1 on its own tick
            return HoldLine(x, y, z, TutBoxX, TutBoxPointY, TutBoxZ);
        }

        /// <summary>SKIP TRAINING (the pause row, solo, between ticks; the dev console): the beats end now, their units lift off unpaid, and wave 1
        /// comes as after the beats (the zone entry or 20 s). No-op when the beats are not running.</summary>
        public void SkipTutorial()
        {
            if (!TutOn || TutStage == TutStep.Done) return;
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.Tut == 0) continue;
                e.Alive = false; e.Hp = 0;
                Emit(HlEv.TrickleRecalled, e.Id, (int)e.Kind, e.X, e.Y, e.Z);
            }
            tutFinish(true);
        }

        /// <summary>Dev and test hook (the console's `tutorial beat N`): beat n (1 MOVE to 5 HOLD E) starts now, the beats before it done; the
        /// tutorial units in play lift off unpaid. No-op off a training raid.</summary>
        public void DevTutorialBeat(int n)
        {
            if (!TutOn) return;
            n = Math.Max((int)TutStep.Move, Math.Min((int)TutStep.Box, n));
            foreach (var e in Enemies) if (e.Alive && e.Tut != 0) { e.Alive = false; e.Hp = 0; Emit(HlEv.TrickleRecalled, e.Id, (int)e.Kind, e.X, e.Y, e.Z); }
            TutJetDone = TutDashDone = TutAirDashDone = n > (int)TutStep.JetDash;
            TutDronesDown = n > (int)TutStep.Shoot ? TutTune.Drones : 0;
            TutHeavyLanded = n > (int)TutStep.Heavy; TutBoxTicks = 0; TutBoxSpliced = false; TutDoneTick = -1; TutSkipped = false;
            tutBegin((TutStep)n);
        }

        void HashTutorial(ref StateHasher h)
        {
            if (!TutOn) return;
            h.U(0x7E7B); h.U((ulong)TutStage); h.F(TutT); h.U((ulong)TutHint); h.B(TutJetDone); h.B(TutDashDone); h.U((ulong)TutDronesDown);
            h.B(TutHeavyLanded); h.U((ulong)TutMisses); h.U((ulong)TutWalkerId); h.U((ulong)TutBoxTicks); h.B(TutBoxSpliced); h.B(TutSkipped); h.U((ulong)(TutDoneTick + 1));
            h.F(TutMoveX); h.F(TutMoveZ); h.F(TutBoxX); h.F(TutBoxY); h.F(TutBoxZ);
            if (TutAirDashDone) h.U(0x7E7C);   // GDD-D279
        }
    }
}
