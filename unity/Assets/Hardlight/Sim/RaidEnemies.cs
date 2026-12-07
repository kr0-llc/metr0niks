using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // Riot drones (the GDD patrol bot's role) and police walkers (the heavy loader's role). They hunt the nearest mech
    // from the moment they land (game-feel review, item 8). sim.js updateBot, loaderAI.
    public sealed partial class Raid
    {
        void updateBot(Enemy b, float dt)
        {
            b.Flash -= dt;
            float realDt = dt;                                  // the circle runs in real time, whatever a Cryo slow does to the enemy's own clock
            if (b.Ping > 0) b.Ping = Math.Max(0, b.Ping - dt);
            if (b.SlowT > 0) { b.SlowT = Math.Max(0, b.SlowT - dt); dt *= HlTune.VentSlow; }   // Cryo flash-vent: its whole clock runs slow
            if (b.HeldBy != 0) { if (b.Off > 0 && (b.Off -= realDt) <= 0) reboot(b); return; }   // GDD-D111: a drone in the Juggernaut's fist is carried (RaidBoss), it does nothing of its own; a Blackout's timer and a Ping still run out
            if (b.Kind == EnemyKind.Part) { partTick(b, realDt); return; }   // GDD-D133 (RaidWarden): a Warden's leg or platform is carried by its host
            if (b.Dropping) { stepDrop(b, dt); return; }
            if (b.W != null) { wardenTick(b, dt, realDt); return; }   // GDD-D133 (RaidWarden): the Warden runs its own Blackout, stagger and AI
            if (b.Kind == EnemyKind.Boss) bossClock(b, realDt);   // GDD-D105: the core window and the block's hold run in real time, staggered or shut off
            if (b.Off > 0 && (b.Off -= realDt) <= 0) reboot(b);   // the circle is over: wake with the grace and the charge reset
            if (b.DeckStep == DeckRide) { deckRide(b); return; }   // GDD-D134 (RaidDeckBoss): it rides its span down, shut off or staggered alike
            if (LeapAirborne(b)) { bossLeapAir(b, dt); return; }   // kr0 2026-11-18 (RaidBoss): a leap in the air is committed: it lands, shut off or staggered alike
            if (b.DeckStep == DeckHold || b.DeckStep == DeckTell || b.DeckStep == DeckOpen) b.DeckT += realDt;   // GDD-D134: the 3 s and 10 s count real time since it landed, through a stagger or Blackout
            if (b.Climbing && (b.KnockT > 0 || b.Off > 0 || b.Stag > 0)) letGo(b);   // GDD-D104: knocked, shut off or stunned on a wall, it falls
            if (b.KnockT > 0) { stepKnock(b, dt); return; }
            if (b.Off > 0) { stepOff(b, dt); return; }          // shut off: no AI, no orbs, no charge, no pod; only gravity and a stagger timer
            if (b.Stag > 0)
            {
                b.Stag = Math.Max(0, b.Stag - dt);
                if (b.Kind == EnemyKind.Sniper) { b.Wind = 0; sniperBody(b, dt); }   // a stunned sniper's shot is cancelled; its perch may still go
                else if (b.Kind != EnemyKind.Drone) { Fall(b, dt); }
                return;
            }
            if (b.Id == Puppet) { puppetTick(b, dt); return; }   // TDD-D47 (RaidLab): the Lab's possessed enemy; Puppet is 0 in every real raid
            if (b.Site >= 0 && !b.Alerted) { if (b.Kind != EnemyKind.Drone && b.Kind != EnemyKind.Sniper) Fall(b, dt); return; }                 // RaidGarrison: a guard stands at its post until its site is alerted
            if (stragglerRecall(b, dt)) return;
            switch (b.Kind)
            {
                case EnemyKind.Drone: droneAI(b, dt); break;
                case EnemyKind.Sniper: sniperAI(b, dt); return;      // it holds a perch: nothing to unstick
                case EnemyKind.Tick: tickAI(b, dt); if (b.Latch >= 0) return; break;   // a tick wedged somewhere is dropped in again like a walker
                case EnemyKind.Bulwark: bulwarkAI(b, dt); break;
                case EnemyKind.Boss: bossAI(b, dt); break;
                default: loaderAI(b, dt); break;
            }
            unstick(b, dt);
        }

        // An enemy that has not moved 2 m in 6 s while hunting (wedged on a parapet, boxed in under the deck) is
        // dropped in again near the mechs, so a wave can always be finished.
        void unstick(Enemy b, float dt)
        {
            if (b.Trickle) { b.StuckT = 0; return; }   // GDD-D101: trickle enemies never get the Unstuck drop-in near the mechs
            if (b.Climbing && Math.Abs(b.Y - b.StuckY) > HlRoster.TickClimbStuck) { b.StuckT = 0; b.StuckX = b.X; b.StuckZ = b.Z; b.StuckY = b.Y; return; }   // GDD-D104: real progress up or down a face counts as moving; a hold or a dither does not
            if (b.State != EState.Hunt || !b.Alive || b.Lurking) { b.StuckT = 0; b.StuckX = b.X; b.StuckZ = b.Z; return; }   // GDD-D149: a lurker waits on purpose
            if (Dist2(b.X, b.Z, b.StuckX, b.StuckZ) > 4f) { b.StuckT = 0; b.StuckX = b.X; b.StuckZ = b.Z; return; }
            var p = nearestPlayer(b.X, b.Z);
            // holding position near the mech is fine, but only in sight of it (not on the deck right over its head)
            if (p == null || (Dist2(p.X, p.Z, b.X, b.Z) < 30 * 30 && Los(b.X, b.CentreY, b.Z, p.X, p.Y + 6f * Move.MechScale, p.Z))) { b.StuckT = 0; return; }
            if ((b.StuckT += dt) < 6f) return;
            RedeployUnstuck++; if (b.Elite) EliteUnstuck++; redeploy(b, b.Elite ? pickEliteSpawn(0) : pickSpawn(0, b.Kind != EnemyKind.Drone));
        }

        void redeploy(Enemy b, int n)
        {
            if (n < 0) return;
            if (b.Climbing) letGo(b);
            b.X = b.StuckX = Nav.NX[n]; b.Z = b.StuckZ = Nav.NZ[n]; b.StuckT = 0; b.Strag = 0; b.Away = 0; b.Vy = 0; b.Dropping = true; b.Sq = 0; b.SqAll = 0;
            b.Y = Nav.NY[n] + (b.Kind == EnemyKind.Drone ? HlTune.DroneHover : 0) + HlTune.DropHeight * 0.6f;
            if (Level.Interiors.Any) b.Y = Math.Max(Nav.NY[n], CapDropY(b.X, b.Z, b.Y, b.H, b.Kind == EnemyKind.Drone ? 1f : b.R));   // RaidInteriors (GDD-D202): under a hall's roof the redeploy starts under the ceiling
            Emit(HlEv.EnemySpawn, b.Id, (int)b.Kind, b.X, Nav.NY[n], b.Z, b.Elite ? 1 : 0);
        }

        // The straggler rule (QA 2026-11-03: marked walkers, Bulwarks, snipers and a parked boss hunted from 40 to 80 m for minutes, 4 of 18 ace runs
        // hit the cap). A marked ground enemy that has stayed farther than StragRange from every mech for StragAfter seconds is dropped in again
        // near the mechs, whether or not it is "moving". Drones and ticks fly or sprint and close on their own. Returns true when it redeployed.
        internal bool stragglerRecall(Enemy b, float dt)
        {
            if (b.Kept) { b.Strag = 0; b.Away = 0; return false; }   // GDD-D226 (3): kept at a send-home: it never re-drops
            if (!b.Marked || b.Latch >= 0 || b.Host != 0 || b.State != EState.Hunt && b.Kind != EnemyKind.Sniper) { b.Strag = 0; b.Away = 0; return false; }   // Host: GDD-D133, a seated Warden rider
            var p = nearestPlayer(b.X, b.Z);
            if (b.Kind != EnemyKind.Boss && p != null)       // QA-1: a Bulwark circling at 30 m under a kiting mech stalled a wave for 7 minutes, inside StragRange
            {
                if (Dist2(p.X, p.Z, b.X, b.Z) < HlTune.StragNear * HlTune.StragNear && Math.Abs(p.Y - b.Y) < HlTune.StragNearDy) b.Away = 0;   // round 3: on a deck high over it is not near
                else if ((b.Away += dt) >= HlTune.StragStall) { b.Away = 0; RedeployStall++; if (b.Elite) EliteStall++; redeploy(b, b.Elite ? pickEliteNear() : pickNear(b.Kind != EnemyKind.Drone)); if (b.Dropping) return true; }
            }
            if (b.Kind == EnemyKind.Drone || b.Kind == EnemyKind.Tick) { b.Strag = 0; return false; }
            if (p == null || Dist2(p.X, p.Z, b.X, b.Z) < HlTune.StragRange * HlTune.StragRange) { b.Strag = Math.Max(0, b.Strag - dt); return false; }
            if ((b.Strag += dt) < HlTune.StragAfter) return false;
            RedeployFar++; if (b.Elite) EliteFar++; redeploy(b, b.Kind == EnemyKind.Boss ? pickBossNear() : b.Elite ? pickEliteNear() : pickNear(true));   // the boss too: a band drop 90 m or more out is a straggler again before it arrives (district 1.8x, 2026-11-03)
            return b.Dropping;
        }

        // QA-1: a straggler is dropped in again close to the mechs (StragDropLo to StragDropHi m, in sight of one, reachable on foot); with no such spot, the usual redeploy.
        int pickNear(bool walks)
        {
            cands.Clear();
            for (int n = 0; n < Nav.Count; n++)
            {
                if (!Nav.Alive[n] || nearZone(n) || (walks && Nav.PathMetres(Flow, n) == float.MaxValue)) continue;   // GDD-D103: never in or by the zone
                foreach (var q in Mechs)
                {
                    if (q.Dead) continue;
                    float d2 = Dist2(Nav.NX[n], Nav.NZ[n], q.X, q.Z);
                    if (d2 < HlTune.StragDropLo * HlTune.StragDropLo || d2 > HlTune.StragDropHi * HlTune.StragDropHi) continue;
                    if (Los(q.X, q.Y + Move.EyeHeight, q.Z, Nav.NX[n] + 0.5f, Nav.NY[n] + 5f, Nav.NZ[n] + 0.5f)) { cands.Add(n); break; }
                }
            }
            return cands.Count > 0 ? cands[Rng.Range(0, cands.Count)] : pickSpawn(0, walks);
        }

        void stepDrop(Enemy b, float dt)
        {
            b.Vy -= HlTune.DropGravity * dt;
            if (b.Kind == EnemyKind.Drone) b.Vy = Math.Max(b.Vy, -25f);
            b.Y += b.Vy * dt;
            float floor = FloorAt(b.X, b.Z, b.Kind == EnemyKind.Drone ? 1f : b.R, b.Y);
            float land = b.Kind == EnemyKind.Drone ? floor + HlTune.DroneHover : floor;
            if (b.Y > land) return;
            b.Y = land; b.Vy = 0; b.Dropping = false;
            if ((Wave == 1 && !Responses || b.Stream == 2) && b.Kind == EnemyKind.Drone) b.Cd = Math.Max(b.Cd, HlTune.OpeningGrace);   // opening grace: its first orb waits (Cd counts down while it hunts)
            Emit(HlEv.EnemyLanded, b.Id, (int)b.Kind, b.X, b.Y, b.Z);
            // GDD-D103, GDD-D105: wave 5's boss (or Elite) lands by the terminal (LandFromNode out, LandMechClear from every mech): that first
            // drop is never the plain landing hit. Only that one: every later redeploy lands AroundLo or more from the terminal (nearZone), so it hits as usual.
            // GDD-D116: when the landing was staged (a marker shown BossLandDelay ahead), the boss's touch-down is the stomp: BossStompDmg within BossStompR.
            bool pointDrop = b.Id == ChargeBossId && Dist2(b.X, b.Z, ExtractX, ExtractZ) < HlTune.AroundLo * HlTune.AroundLo;
            if (pointDrop) { wave5Landed(b); if (b.Kind == EnemyKind.Boss && BossLandAt >= 0) landingStomp(b); }
            if (b.Armored && !pointDrop)
                foreach (var q in Mechs)
                    if (!q.Dead && Math.Abs(q.Y - b.Y) < 4 && Dist2(q.X, q.Z, b.X, b.Z) < (b.R + Move.MechRadius) * (b.R + Move.MechRadius))
                        hitMech(q, 10 * b.DmgMul, 3, q.X, q.Y, q.Z);   // T: 10 x emul(b), x the level's damage
            if (b.Roster) landRoster(b);
            if (Blackouts.Count > 0) blackoutOnLand(b);
        }

        // Line of sight between two points through the grid.
        public bool Los(float ax, float ay, float az, float bx, float by, float bz)
        {
            float dx = bx - ax, dy = by - ay, dz = bz - az, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (d < 0.5f) return true;
            return !District.Grid.Raycast(ax, ay, az, dx, dy, dz, d - 0.5f, out _, out _, out _);
        }

        public bool DroneSolid(float x, float y, float z, float r)
        {
            int x0 = (int)Math.Floor(x - r * .7f), x1 = (int)Math.Floor(x + r * .7f), y0 = (int)Math.Floor(y - .8f), y1 = (int)Math.Floor(y + .8f);
            int z0 = (int)Math.Floor(z - r * .7f), z1 = (int)Math.Floor(z + r * .7f);
            var g = District.Grid;
            for (int cy = y0; cy <= y1; cy++)
                for (int cz = z0; cz <= z1; cz++)
                    for (int cx = x0; cx <= x1; cx++)
                    {
                        if (cx < 0 || cz < 0 || cx >= g.W || cz >= g.D || cy < 0) return true;
                        if (g.Get(cx, cy, cz) != 0) return true;
                    }
            return false;
        }

        /// <summary>GDD-D138: a trickle or Crackdown unit (never a wave unit) more than CatchUpRange from the pilot it hunts hurries by CatchUpMul, so a team that
        /// walks on is not left with a quiet map (the QA-1 stall: the pack was 60 to 285 m behind and slower than a walking mech).</summary>
        /// GDD-D166 (EX-7): a vault squad's walker hurries by VaultTune.WalkerCatchUp, so it keeps pace with a walking mech.
        internal float catchUp(Enemy b, float dist) => b.Trickle && dist > HlTune.CatchUpRange ? (b.Vault >= 0 && b.Kind == EnemyKind.Walker ? VaultTune.WalkerCatchUp : HlTune.CatchUpMul) : 1f;

        // ---- riot drone: flies at hover height, closes to range, strafes, fires slow orbs the mech can sidestep

        void droneAI(Enemy b, float dt)
        {
            var p = huntTarget(b);
            float gx = b.X, gz = b.Z, want = 0;
            float floor = FloorAt(b.X, b.Z, 1f, b.Y);
            bool roam = b.Patrol != 0 && flPatrolling(b, p);   // kr0 2026-12-02: a First Light patrol drone roams its camera loop until a pilot comes within FlTune.AggroR or hits it
            float alt = Math.Max(floor + 4f, (p != null ? p.Y : floor) + HlTune.DroneHover);
            bool lured = DecoyFor(b.X, b.Z, out var dec);       // a Decoy beats the hunt: it flies at the hologram and holds its fire
            if (lured || p == null || !squadOn(b, p)) squadLeave(b);   // GDD-D145: a Decoy, a pod, Marked or the truck: out of the squad (and out of cover at once, EX-6)
            if (lured)
            {
                b.Wind = 0;
                if (b.Burst != 0) { b.Burst = 0; b.Cd = Math.Max(b.Cd, Move.DroneFireEvery); }   // GDD-D138: a Decoy breaks a burst too
                float lx = dec.X - b.X, lz = dec.Z - b.Z, ll = (float)Math.Sqrt(lx * lx + lz * lz);
                if (ll > HlTune.DecoyStop) { gx = dec.X; gz = dec.Z; want = Move.DroneSpeed; }
                b.Head = AngTo(b.Head, DetMath.Atan2(lx, lz), 4f, dt);
                alt = Math.Max(alt, dec.Y + HlTune.DroneHover);
            }
            else if (roam) flPatrolGoal(b, floor, dt, ref gx, ref gz, ref want, ref alt);
            else if (p != null)
            {
                float dx = p.X - b.X, dz = p.Z - b.Z, dist = (float)Math.Sqrt(dx * dx + dz * dz);
                bool sees = dist < Move.DroneSight && Los(b.X, b.Y, b.Z, p.X, p.Y + 6, p.Z);
                if (!sees && b.Burst != 0) { b.Burst = 0; b.Cd = Math.Max(b.Cd, Move.DroneFireEvery); }   // GDD-D138: sight lost mid-burst, the burst is off and the full cooldown runs (no fast single)
                if (b.Burst != 0 && b.Wind <= 0 && dist >= Move.DroneRange * 1.2f) { b.Burst = 0; b.Cd = Math.Max(b.Cd, Move.DroneFireEvery); }   // reviewer F2: out of its fire range mid-burst, the same
                // one of the last of a wave closes in to MarkedRange instead of holding at range (pacing)
                float range = b.Marked ? HlTune.MarkedRange : Move.DroneRange;
                if (b.Tut == 1 && TutEased) range = Math.Min(range, TutTune.EaseRange);   // GDD-D213 (GF-3): the ease brings the training drones closer
                if (squadOn(b, p)) squadStep(b, p, sees, dt);                  // GDD-D145 (RaidSquad): the squad brain, every SquadThink
                bool hiding = b.Sq == 1 || b.Sq == 2;
                if (hiding) { gx = b.SqX; gz = b.SqZ; alt = Math.Max(floor + 4f, b.SqY); want = HlTune.CoverSpeed; }   // ducking to cover, or popping out
                else if (b.Wind > 0) { want = 0; }                                   // winding up: holds still
                else if (!sees || dist > range)
                {
                    // close in: down the walkers' flow field while it leads somewhere, straight at the mech otherwise
                    int n = Nav.NodeAt(b.X, floor, b.Z), nx = Nav.Downhill(Flow, n);
                    if (nx >= 0 && !sees) { gx = Nav.NX[nx]; gz = Nav.NZ[nx]; alt = Math.Max(alt, Nav.NY[nx] + HlTune.DroneHover); }
                    else { gx = p.X; gz = p.Z; }
                    want = Move.DroneSpeed * catchUp(b, dist);
                }
                else if (b.Sq >= 3)
                {   // GDD-D145: from its slot (strafing round it); the flank slot behind a camping pilot is taken at a dart
                    if ((b.StrafeT -= dt) <= 0) { b.StrafeT = 1.5f + Rng.Float() * 2; b.Strafe = -b.Strafe; }
                    float ox = b.SqX - b.X, oz = b.SqZ - b.Z;
                    if (ox * ox + oz * oz > HlTune.SlotRush * HlTune.SlotRush) { gx = b.SqX; gz = b.SqZ; want = b.Sq == 4 ? HlTune.CoverSpeed : Move.DroneSpeed * HlTune.SlotSpeedMul; }
                    else
                    {
                        float ux = dx / dist, uz = dz / dist;
                        gx = b.SqX - uz * b.Strafe * 4; gz = b.SqZ + ux * b.Strafe * 4;
                        want = Move.DroneSpeed * .6f;
                    }
                }
                else
                {
                    if ((b.StrafeT -= dt) <= 0) { b.StrafeT = 1.5f + Rng.Float() * 2; b.Strafe = -b.Strafe; }
                    float ux = dx / dist, uz = dz / dist, back = dist < range * .55f ? -1 : 0;
                    gx = b.X - uz * b.Strafe * 4 + ux * back * 4; gz = b.Z + ux * b.Strafe * 4 + uz * back * 4;
                    want = Move.DroneSpeed * .6f;
                }
                float ta = DetMath.Atan2(dx, dz);
                b.Head = AngTo(b.Head, ta, 4f, dt);
                b.Cd -= dt * (b.Overclocked ? Rules.EnemyOverclockMul : 1f);
                float off = Math.Abs(DetMath.Atan2(DetMath.Sin(ta - b.Head), DetMath.Cos(ta - b.Head)));
                // a wind-up tell (DroneTell), then the orb goes where the mech is at the end of it
                if (b.Wind <= 0 && sees && b.Cd <= 0 && off < .2f && dist < Move.DroneRange * 1.2f && !hiding && turnFree(p, b))   // GDD-D145: on its turn, never from cover
                {
                    b.Wind = HlTune.DroneWindUp; takeTurn(p, b);
                    Emit(HlEv.DroneTell, b.Id, 0, b.X, b.Y, b.Z, HlTune.DroneWindUp);
                }
                if (b.Wind > 0 && (b.Wind -= dt) <= 0)
                {
                    b.Wind = 0;
                    b.Cd = Move.DroneFireEvery * (.85f + Rng.Float() * .3f);
                    if (LevelNo >= HlTune.DroneBurstFrom) { if (b.Burst == 0) { b.Burst = 1; b.Cd = HlTune.DroneBurstGap; } else b.Burst = 0; }   // GDD-D138: the burst's second orb, then the normal cooldown
                    float ox = b.X + DetMath.Sin(b.Head) * 1.5f, oz = b.Z + DetMath.Cos(b.Head) * 1.5f, oy = b.Y - .4f;
                    float tx = p.X - ox, ty = p.Y + Move.ChestY + 0.5f * Move.MechScale - oy, tz = p.Z - oz, td = (float)Math.Sqrt(tx * tx + ty * ty + tz * tz);
                    float s = Move.DroneShotSpeed;
                    Orbs.Add(new Orb { X = ox, Y = oy, Z = oz, Vx = tx / td * s, Vy = ty / td * s, Vz = tz / td * s, Life = HlTune.DroneShotLife, Dmg = Move.DroneShotDmg * b.DmgMul, From = b.Id });
                    Emit(HlEv.EnemyShot, b.Id, 0, ox, oy, oz);
                }
            }
            if (!lured && !roam && p != null) hoverCap(b, p, floor, ref gx, ref gz, ref want, ref alt);   // P1 (DP-1): in reach, never more than DroneHoverMax over the target's floor
            var pod = roam ? null : podFor(b);            // a pod it wants beats the hunt (M2); a roaming patrol drone wants none
            b.PodId = pod != null ? pod.Id : -1;
            if (pod != null) { gx = pod.X; gz = pod.Z; want = Move.DroneSpeed; alt = pod.Y + HlTune.DroneHover; }
            var droid = roam || pod != null ? null : droidFor(b); seekDroid(b, droid);   // GDD-D278: else a working field repair droid, by the pod rule
            if (droid != null) { gx = droid.X; gz = droid.Z; want = Move.DroneSpeed; alt = droid.Floor + HlTune.DroneHover; }
            float mx = gx - b.X, mz = gz - b.Z, ml = (float)Math.Sqrt(mx * mx + mz * mz);
            float vx = ml > .1f ? mx / ml * want : 0, vz = ml > .1f ? mz / ml * want : 0;
            b.Vx += (vx - b.Vx) * Math.Min(1, 4 * dt); b.Vz += (vz - b.Vz) * Math.Min(1, 4 * dt);
            if (b.Tut == 1 && TutEased) alt = Math.Min(alt, floor + TutTune.EaseAlt);   // GDD-D213 (GF-3): ... and lower
            // under a ceiling (the deck) fly below it
            if (District.Ray(b.X, b.Y, b.Z, 0, 1, 0, 12, out _, out int cy, out _, out _)) alt = Math.Min(alt, cy - 2f);
            float vy = Math.Max(-6, Math.Min(6, (alt - b.Y) * 2));
            float nxp = b.X + b.Vx * dt, nzp = b.Z + b.Vz * dt;
            if (!DroneSolid(nxp, b.Y, nzp, b.R)) { b.X = nxp; b.Z = nzp; b.T = 0; }
            else if (!DroneSolid(nxp, b.Y, b.Z, b.R)) { b.X = nxp; b.Vz = 0; }                  // slide along what is in the way
            else if (!DroneSolid(b.X, b.Y, nzp, b.R)) { b.Z = nzp; b.Vx = 0; }
            else
            {
                // boxed in: climb over it, or drop under it when it is a ceiling
                b.T += dt;
                float sy = b.T < 1.5f || DroneSolid(b.X, b.Y - 6 * dt, b.Z, b.R) ? 6 * dt : -6 * dt;
                if (!DroneSolid(b.X, b.Y + sy, b.Z, b.R)) b.Y += sy;
                else if (!DroneSolid(b.X, b.Y - sy, b.Z, b.R)) b.Y -= sy;
                if (b.T > 3f) b.T = 0;
                return;
            }
            if (!DroneSolid(b.X, b.Y + vy * dt, b.Z, b.R)) b.Y += vy * dt;
        }

        /// <summary>Undercity polish P1 (2026-11-30, the deep playtest's DP-1: drones rode roofs 20 to 31 m up, out of frame; the GDD's riot drone
        /// hovers at 8 m). A drone within its fire reach (DroneRange x 1.2) of its target flies at most HlTune.DroneHoverMax over the target's
        /// floor. When the floor under it is a roof too high for that (or the roof's edge still holds it up), it keeps clear of the roof and flies
        /// off it (unless it is in cover or winding up): toward the lowest floor round it, the target's side on a tie, over a higher part of the
        /// roof in its way.</summary>
        void hoverCap(Enemy b, Mech p, float floor, ref float gx, ref float gz, ref float want, ref float alt)
        {
            float dx = p.X - b.X, dz = p.Z - b.Z, reach = Move.DroneRange * 1.2f;
            if (dx * dx + dz * dz > reach * reach) return;
            float cap = FloorAt(p.X, p.Z, Move.MechRadius, p.Y) + HlTune.DroneHoverMax;
            bool roof = floor + 4f > cap;
            if (roof) alt = floor + 4f;                                   // over a roof too high: clear of it, never pressed into it
            else { alt = Math.Min(alt, cap); if (alt >= b.Y - 0.5f || !DroneSolid(b.X, b.Y - 1f, b.Z, b.R)) return; }   // off it, unless the roof's edge still holds it up
            if (b.Sq == 1 || b.Sq == 2 || b.Wind > 0) return;             // in cover, or winding up: it leaves after
            // the way off: of 8 headings, the one whose floor 6 m out is lowest, the one nearest the target's bearing on a tie
            float l = (float)Math.Sqrt(dx * dx + dz * dz), ux = l > 0.1f ? dx / l : 0f, uz = l > 0.1f ? dz / l : 0f, bestF = float.MaxValue, bestDot = -2f, hx = ux, hz = uz;
            for (int k = 0; k < 8; k++)
            {
                float ax = HoverDX[k], az = HoverDZ[k], f = FloorAt(b.X + ax * 6f, b.Z + az * 6f, 1f, b.Y), dot = ax * ux + az * uz;
                if (f < bestF - 0.5f || (f <= bestF + 0.5f && dot > bestDot)) { if (f < bestF) bestF = f; bestDot = dot; hx = ax; hz = az; }
            }
            gx = b.X + hx * 6f; gz = b.Z + hz * 6f; want = Math.Max(want, Move.DroneSpeed);
            if (roof && DroneSolid(b.X + hx * 2f, b.Y, b.Z + hz * 2f, b.R)) alt = b.Y + 3f;   // a higher part of the roof in the way: over it
        }
        static readonly float[] HoverDX = { 1f, -1f, 0f, 0f, .7071f, .7071f, -.7071f, -.7071f }, HoverDZ = { 0f, 0f, 1f, -1f, .7071f, -.7071f, .7071f, -.7071f };

        // ---- police walker: hunts down the flow field, tells for 0.5 s, then rams in a straight line (sim.js loaderAI)

        void loaderAI(Enemy b, float dt)
        {
            var p = packTarget(b);                             // GDD-D149 EX-4: the grounded mech a lurker left its lurk for, else huntTarget
            b.Cd -= dt;
            walkerClocks(b, dt);                                // GDD-D146 (RaidWalker): the sprint and stomp clocks
            if ((b.State == EState.Sprint || b.State == EState.Stomp) && walkerMove(b, p, dt)) return;
            float dmgMul = b.DmgMul;
            if (b.K != null) { eliteClock(b, dt); if (eliteStates(b, dt)) return; }   // GDD-D142 (RaidEliteKit): the spear's wind-up, the lock's tell, the surge
            if (b.State == EState.Tell)
            {
                b.Head = AngTo(b.Head, DetMath.Atan2(b.Cx, b.Cz), 12, dt);
                if ((b.T -= dt) <= 0) { b.State = EState.Charge; b.T = HlTune.WalkerCharge; b.HitDone = false; Emit(HlEv.WalkerCharge, b.Id, 0, b.X, b.Y, b.Z); }
                Fall(b, dt); return;
            }
            if (b.State == EState.Charge)
            {
                b.Head = DetMath.Atan2(b.Cx, b.Cz);
                bool g = true;
                int bl = MoveBody(ref b.X, ref b.Y, ref b.Z, ref b.Vy, ref g, b.Cx * Move.WalkerChargeSpeed * dt, b.Cz * Move.WalkerChargeSpeed * dt, b.R, b.H, Move.Gravity, dt);
                if (p != null && !b.HitDone && Math.Abs(p.Y - b.Y) < 6 && Dist2(p.X, p.Z, b.X, b.Z) < (b.R + Move.MechRadius + .3f) * (b.R + Move.MechRadius + .3f))
                {
                    b.HitDone = true;
                    hitMech(p, Move.WalkerDmg * dmgMul, 1, p.X, p.Y + Move.ChestY, p.Z, b.Id);
                    if (!p.Stats.Immune) { p.ShoveT = 0.3f; p.ShoveX = b.Cx * HlTune.WalkerShove / 0.3f; p.ShoveZ = b.Cz * HlTune.WalkerShove / 0.3f; }
                }
                if (bl != 0 && District.Ray(b.X, b.Y + 2, b.Z, b.Cx, 0, b.Cz, b.R + 2, out int hx, out int hy, out int hz, out _))
                    District.Damage(hx, hy, hz, 40, -1);   // a ram plows into what it hits
                if (b.HitDone || bl != 0 || (b.T -= dt) <= 0) { b.State = EState.Recover; b.T = HlTune.WalkerRecover; b.Cd = HlTune.WalkerCooldown * (b.Elite ? HlTune.EliteCooldownMul : 1f); }   // GDD-D138: an Elite rams again at once
                return;
            }
            if (b.K != null && b.Id != Puppet && b.Pk < 3 && (b.State == EState.Hunt || b.State == EState.Recover) && eliteStart(b)) return;   // GDD-D142: surge, then lock (the Lab's puppet keeps the ram only)
            if (b.State == EState.Recover) { Fall(b, dt); if ((b.T -= dt) <= 0) b.State = EState.Hunt; return; }
            if (DecoyFor(b.X, b.Z, out var dec))            // a Decoy: it walks at the hologram and does not tell or charge
            {
                if (b.K != null) gunStop(b);                 // GDD-D142: nor fire or throw
                if (b.Pk != 0) packOff(b);                   // GDD-D149: a Decoy beats every part of the pack
                float lx = dec.X - b.X, lz = dec.Z - b.Z, ll = (float)Math.Sqrt(lx * lx + lz * lz);
                if (ll > HlTune.DecoyStop)
                {
                    float th = DetMath.Atan2(lx, lz);
                    b.Head = AngTo(b.Head, th, 3f, dt);
                    float fw = Math.Max(0, DetMath.Cos(DetMath.Atan2(DetMath.Sin(th - b.Head), DetMath.Cos(th - b.Head))));
                    b.Vx = DetMath.Sin(b.Head) * Move.WalkerSpeed * fw; b.Vz = DetMath.Cos(b.Head) * Move.WalkerSpeed * fw;
                }
                else { b.Vx *= .8f; b.Vz *= .8f; }
                bool gd = true;
                MoveBody(ref b.X, ref b.Y, ref b.Z, ref b.Vy, ref gd, b.Vx * dt, b.Vz * dt, b.R, b.H, Move.Gravity, dt);
                return;
            }
            if (b.Patrol >= 10 && flWalkerRoam(b, p, dt)) return;   // kr0 2026-12-02: a First Light patrol walker paces its beat until a pilot comes near or hits it
            if (p == null) { Fall(b, dt); return; }
            if (packStep(b, p, dt)) return;                // GDD-D149 (RaidPack): lurking out of sight of a roof camper, or the rush when it comes down
            float dx = p.X - b.X, dz = p.Z - b.Z, dist = (float)Math.Sqrt(dx * dx + dz * dz);
            bool sees = dist < Move.DroneSight && Math.Abs(p.Y - b.Y) < 4 && Los(b.X, b.Y + b.H * .6f, b.Z, p.X, p.Y + Move.ChestY, p.Z);
            bool tutCalm = b.Tut == 2 && !TutHeavyLanded;   // GDD-D213 (review minor 1): the training walker walks in without a ram, sprint or stomp until HEAVY passes
            if (!tutCalm && walkerStart(b, p, dx, dz, dist, sees)) { Fall(b, dt); return; }   // GDD-D146: a stomp at a mech beside or behind it, a sprint at one far off
            if (!tutCalm && sees && dist < Move.WalkerEngage && b.Cd <= 0 && ramFree(p))   // GDD-D149: ram tells at one mech start PackRamGap apart
            {
                if (b.K != null) gunStop(b);                 // GDD-D142: no bolts while it tells and charges
                takeRam(p);
                b.State = EState.Tell; b.T = HlTune.WalkerTell * (Truck != null && Mechs.Count == 1 ? (lastDone < 2 ? Tune.SoloEarlyRamTell : 1f) * Tune.SoloRamTell : 1f); b.Cx = dx / dist; b.Cz = dz / dist;
                Emit(HlEv.WalkerTell, b.Id, 0, b.X, b.Y, b.Z); return;
            }
            if (tutCalm && sees && dist < TutTune.WalkerStand)   // QA 2026-12-06 (F2): the training walker stands in the heavy's ring, never on the mech
            {
                if (dist > 0.1f) b.Head = AngTo(b.Head, DetMath.Atan2(dx, dz), 3f, dt);
                b.Vx = 0; b.Vz = 0; Fall(b, dt); return;
            }
            if (b.K != null && b.Id != Puppet && p.Idx >= 0)   // GDD-D142: the spear, else the gun (a sub-clock: it keeps walking)
            {
                if (spearStart(b, p, dist)) return;
                gunTick(b, p, dist, dt);
            }
            float gx = p.X, gz = p.Z, cu = catchUp(b, dist);
            if (packGoal(b, out float fx, out float fz)) { gx = fx; gz = fz; }   // GDD-D149: a flanker walks to its place
            else if (!sees || (dist > 12 && b.PkHunt == 0))   // EX-4: one hunting the mech it saw walks straight at it while it sees it
            {
                int n = Nav.NodeAt(b.X, b.Y, b.Z), nx = b.Elite ? NextNode(b) : Nav.Downhill(Flow, n);
                if (nx >= 0) { gx = Nav.NX[nx]; gz = Nav.NZ[nx]; }
            }
            float mx = gx - b.X, mz = gz - b.Z, ml = (float)Math.Sqrt(mx * mx + mz * mz);
            if (ml > .05f)
            {
                float th = DetMath.Atan2(mx, mz);
                b.Head = AngTo(b.Head, th, 3f, dt);
                float fw = Math.Max(0, DetMath.Cos(DetMath.Atan2(DetMath.Sin(th - b.Head), DetMath.Cos(th - b.Head))));
                b.Vx = DetMath.Sin(b.Head) * Move.WalkerSpeed * fw * cu; b.Vz = DetMath.Cos(b.Head) * Move.WalkerSpeed * fw * cu;
            }
            else { b.Vx *= .8f; b.Vz *= .8f; }
            bool gr = true;
            MoveBody(ref b.X, ref b.Y, ref b.Z, ref b.Vy, ref gr, b.Vx * dt, b.Vz * dt, b.R, b.H, Move.Gravity, dt);
        }

        // Gravity only, for a walker standing still (its floor may have fallen away).
        void Fall(Enemy b, float dt)
        {
            bool g = true;
            MoveBody(ref b.X, ref b.Y, ref b.Z, ref b.Vy, ref g, 0, 0, b.R, b.H, Move.Gravity, dt);
        }

        // ---- drone orbs: slow, visible, dodgeable

        // kr0 2026-12-01 (543ed50c): a drone orb (not a red bolt) starts at full speed and damage and loses both with the distance flown,
        // on a square curve, down to HlTune.DroneShotEndSpeed / DroneShotEndDmg at HlTune.DroneShotRange, where it is gone.
        /// 0 at launch, 1 at DroneShotRange: (flown / range)^2.
        public static float OrbFalloff(float flown) { float t = flown <= 0 ? 0 : flown >= HlTune.DroneShotRange ? 1 : flown / HlTune.DroneShotRange; return t * t; }
        /// A drone orb's speed as a share of its launch speed after `flown` metres.
        public static float OrbSpeedMul(float flown) => 1f - (1f - HlTune.DroneShotEndSpeed) * OrbFalloff(flown);
        /// A drone orb's damage as a share of its launch damage after `flown` metres.
        public static float OrbDmgMul(float flown) => 1f - (1f - HlTune.DroneShotEndDmg) * OrbFalloff(flown);
        /// The damage this orb does if it lands now: a red bolt its whole Dmg, a drone orb Dmg x OrbDmgMul(Flown).
        public static float OrbDamage(in Orb o) => o.Red ? o.Dmg : o.Dmg * OrbDmgMul(o.Flown);
        /// Views: 0 while a drone orb flies, rising to 1 over the last (1 - DroneShotFadeFrom) of its range (red bolts: always 0).
        public static float OrbFade(in Orb o)
        {
            if (o.Red) return 0;
            float f = (o.Flown / HlTune.DroneShotRange - HlTune.DroneShotFadeFrom) / (1f - HlTune.DroneShotFadeFrom);
            return f <= 0 ? 0 : f >= 1 ? 1 : f;
        }

        // GDD-D263 (kr0 accepted 2026-12-07): a red bolt off the Juggernaut's shield hits the first non-boss mob it flies through (never the boss that fired it, a
        // Warden part or a fixed prop) for its Dmg x RicochetMobMul as an Impact and stops there (no pierce). The kill is the shooter's (its scrap and Bandwidth as a gun
        // kill; a called unit still pays nothing, EX-2). A block's bolts kill at most RicochetMobCap mobs; past that they fly through mobs (no point-blank room clear).
        bool boltHitsMob(in Orb o)
        {
            Enemy boss = null;
            foreach (var b in Enemies) if (b.Id == o.From) { boss = b; break; }
            if (boss != null && boss.BoltKills >= HlRoster.RicochetMobCap) return false;
            for (int k = 0; k < Enemies.Count; k++)
            {
                var e = Enemies[k];
                if (!e.Alive || e.Dropping || e.Fixed || e.Kind == EnemyKind.Boss || e.Kind == EnemyKind.Part || e.Id == o.From) continue;
                float dx = o.X - e.X, dy = o.Y - e.CentreY, dz = o.Z - e.Z, r = HitRadius(e);
                if (dx * dx + dy * dy + dz * dz >= r * r) continue;
                int by = o.Shooter - 1;
                if (by >= 0 && by < Mechs.Count) e.LastBy = by;   // the kill credit; the hit itself carries no pilot, so Overclock and power are not applied twice
                hitEnemy(e, o.Dmg * HlRoster.RicochetMobMul / (e.Kind == EnemyKind.Tick ? HlRoster.TickImpactMul : 1f), -1, HitKind.Impact, Grade.None);   // review: the row's x1.0, so a tick does not take the Impact's x3
                if (!e.Alive && boss != null) boss.BoltKills++;
                return true;
            }
            return false;
        }

        void updateOrbs(float dt)
        {
            for (int i = Orbs.Count - 1; i >= 0; i--)
            {
                var o = Orbs[i];
                o.X += o.Vx * dt; o.Y += o.Vy * dt; o.Z += o.Vz * dt; o.Life -= dt;
                bool spent = false;
                if (!o.Red)
                {   // the drone orb's falloff (kr0 2026-12-01 (543ed50c)): slow it by the ratio of the speed curve over this tick's flight
                    float was = o.Flown;
                    o.Flown += (float)Math.Sqrt(o.Vx * o.Vx + o.Vy * o.Vy + o.Vz * o.Vz) * dt;
                    float k = OrbSpeedMul(o.Flown) / OrbSpeedMul(was);
                    o.Vx *= k; o.Vy *= k; o.Vz *= k;
                    spent = o.Flown >= HlTune.DroneShotRange;
                }
                bool dead = spent || o.Life <= 0 || District.Solid((int)Math.Floor(o.X), (int)Math.Floor(o.Y), (int)Math.Floor(o.Z));
                if (!dead)
                    foreach (var q in Mechs)
                    {
                        if (q.Dead) continue;
                        float dx = o.X - q.X, dz = o.Z - q.Z, dy = o.Y - (q.Y + Move.ChestY);
                        if (dx * dx + dz * dz < Move.OrbHitR * Move.OrbHitR && Math.Abs(dy) < Move.OrbHitHalfH) { hitMech(q, OrbDamage(o), 0, o.X, o.Y, o.Z); dead = true; break; }   // a drone orb or a ricochet bolt (GDD-D105): mechs only
                    }
                if (!dead && o.Shooter > 0) dead = boltHitsMob(o);   // GDD-D263: a ricochet bolt also hurts the State's mobs in its line
                if (!dead && Truck != null && orbHitsTruck(o)) dead = true;
                if (dead) Orbs.RemoveAt(i); else Orbs[i] = o;
            }
        }
    }
}
