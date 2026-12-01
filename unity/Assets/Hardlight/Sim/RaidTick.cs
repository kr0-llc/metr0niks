using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // The tick drone (GDD-D66; the GDD's Scuttler, and the Scuttler's role in Hardlight). A small, fast pack that runs at the
    // nearest mech and latches on, adding heat every second until it is shaken off: a dash flings the ticks off (and stuns them for
    // a moment), a heavy hit smashes them. They have 18 health, so any burst kills them, and the Cryo vent and the mortar's splash
    // hurt them three times over. They ride the back of the mech so they never soak its shots. Not a port: sim.js has no latch.
    public sealed partial class Raid
    {
        // Wave placement: the first tick of a pack picks a street node; the rest land in a spiral round it a tenth of a second apart.
        void spawnTick()
        {
            if (packLeft <= 0)
            {
                int n = pickSpawn(BandOf(Row), true);
                if (n < 0) return;
                packLeft = 1; packIdx = 0;
                foreach (var k in Queue) { if (CodeOf(k) == 4) packLeft++; else break; }
                packX = Nav.NX[n]; packY = Nav.NY[n]; packZ = Nav.NZ[n];
            }
            float x, z, floor;
            PackSlot(packX, packZ, packIdx, out x, out z);
            floor = FloorAt(x, z, HlRoster.TickRadius, packY + 2f);
            if (Blocked(x, z, floor, HlRoster.TickRadius, HlRoster.TickHeight)) { x = packX; z = packZ; floor = packY; }
            packIdx++; packLeft--;
            dropIn(EnemyKind.Tick, false, x, z, floor);
        }

        // The i-th place round a centre: the first in the middle, then a sunflower spiral.
        static void PackSlot(float cx, float cz, int i, out float x, out float z)
        {
            float r = i == 0 ? 0f : HlRoster.TickPackSpread * (float)Math.Sqrt(i), a = i * 2.39996f;
            x = cx + DetMath.Cos(a) * r; z = cz + DetMath.Sin(a) * r;
        }

        void tickAI(Enemy b, float dt)
        {
            if (b.Latch >= 0) { latchedStep(b, dt); return; }
            var p = nearestPlayer(b.X, b.Z);
            if (p == null) { if (b.Climbing) letGo(b); Fall(b, dt); return; }
            float dx = p.X - b.X, dz = p.Z - b.Z, dist = (float)Math.Sqrt(dx * dx + dz * dz);
            bool lured = DecoyFor(b.X, b.Z, out var dec);       // a Decoy beats the hunt, as for drones and walkers
            float gx = p.X, gz = p.Z;
            if (lured) { gx = dec.X; gz = dec.Z; }
            else
            {
                bool sees = dist < HlRoster.TickSight && Math.Abs(p.Y - b.Y) < 6 && Los(b.X, b.Y + b.H * 0.5f, b.Z, p.X, p.Y + Move.ChestY, p.Z);
                if (!sees || dist > HlRoster.TickChaseNear)
                {   // the flow field; where it has no route (a mech on a roof or a deck no street reaches) the goal stays the mech, and the walls in the way are climbed (GDD-D104)
                    int n = Nav.NodeAt(b.X, b.Y, b.Z), nx = Nav.Downhill(Flow, n);
                    if (nx >= 0) { gx = Nav.NX[nx]; gz = Nav.NZ[nx]; }
                }
            }
            if (!lured && dist < HlRoster.TickLatchRange && Math.Abs(p.Y + Move.ChestY - b.Y) < 6) { latch(b, p); return; }
            float mx = gx - b.X, mz = gz - b.Z, ml = (float)Math.Sqrt(mx * mx + mz * mz);
            if (b.Climbing) { climbStep(b, mx, mz, dt); return; }
            if (ml > 0.2f && !(lured && ml < HlTune.DecoyStop))
            {
                b.Head = AngTo(b.Head, DetMath.Atan2(mx, mz), 14f, dt);
                b.Vx = DetMath.Sin(b.Head) * HlRoster.TickSpeed; b.Vz = DetMath.Cos(b.Head) * HlRoster.TickSpeed;
            }
            else { b.Vx *= 0.8f; b.Vz *= 0.8f; }
            float ox = b.X, oy = b.Y, oz = b.Z;
            bool stood = oy - FloorAt(ox, oz, b.R, oy) < 0.05f;
            bool g = true;
            int blk = MoveBody(ref b.X, ref b.Y, ref b.Z, ref b.Vy, ref g, b.Vx * dt, b.Vz * dt, b.R, b.H, Move.Gravity, dt);
            if (!stood) return;                                  // in the air: no grabbing a wall while falling
            if (blk != 0 && ml > 0.2f) grabWall(b, blk, mx, mz, ml);
            else if (!g && oy - FloorAt(b.X, b.Z, b.R, oy) > HlRoster.TickClimbDrop) grabEdge(b, ox, oy, oz);
        }

        // ---- GDD-D104: wall climbing. A free tick that runs into a wall on its way to the mech climbs the face at TickClimbSpeed (half its
        // ground speed) and steps onto the top; one that runs off an edge higher than TickClimbDrop climbs down the face instead of falling.
        // On a face it climbs up while its goal lies into the wall and down while it lies out from it. Nx, Nz is the face's outward normal
        // (an axis of the 1 m grid). No RNG, no timers: the body tests are the 1 x 1 cell ones the walk already uses.

        // The move was blocked (bit 1 x, bit 2 z): if the goal lies into that wall, it grabs it.
        void grabWall(Enemy b, int blk, float mx, float mz, float ml)
        {
            bool alongX = (blk & 1) != 0 && ((blk & 2) == 0 || Math.Abs(b.Vx) >= Math.Abs(b.Vz));
            int nx = alongX ? (b.Vx > 0 ? -1 : 1) : 0, nz = alongX ? 0 : (b.Vz > 0 ? -1 : 1);
            if ((mx * nx + mz * nz) > -HlRoster.TickClimbInto * ml) return;   // it only grazed a corner on its way past
            int wx = (int)Math.Floor(b.X) - nx, wz = (int)Math.Floor(b.Z) - nz;
            var gr = District.Grid;
            if (wx < 0 || wz < 0 || wx >= gr.W || wz >= gr.D) return;          // the map edge is not a wall to climb
            b.Climbing = true; b.ClimbUp = true; b.Nx = nx; b.Nz = nz; b.Vx = b.Vz = 0; b.Vy = 0; b.StuckY = b.Y;
            Emit(HlEv.TickClimb, b.Id, 1, b.X, b.Y, b.Z, 0, Grade.None, nx, 0, nz);
        }

        // It ran off an edge taller than TickClimbDrop: it hangs on the face it left and climbs down.
        void grabEdge(Enemy b, float ox, float oy, float oz)
        {
            float ddx = b.X - ox, ddz = b.Z - oz;
            int nx = Math.Abs(ddx) >= Math.Abs(ddz) ? Math.Sign(ddx) : 0, nz = nx == 0 ? Math.Sign(ddz) : 0;
            if (nx == 0 && nz == 0) return;
            int wx = (int)Math.Floor(b.X) - nx, wz = (int)Math.Floor(b.Z) - nz, wy = (int)Math.Floor(oy) - 1;
            if (!District.Solid(wx, wy, wz)) return;            // no face under the lip: it just drops
            b.Y = oy; b.Vy = 0; b.Vx = b.Vz = 0;
            b.Climbing = true; b.ClimbUp = false; b.Nx = nx; b.Nz = nz; b.StuckY = b.Y;   // it holds the height it left the lip at
            Emit(HlEv.TickClimb, b.Id, 2, b.X, b.Y, b.Z, 0, Grade.None, nx, 0, nz);
        }

        // One step on a face: up toward a goal over the wall (stepping onto the top when the wall ends), down toward a goal out from it.
        // It keeps its way (ClimbUp) until the goal lies clearly the other way (TickClimbFlip), so a goal straight along the face or a juking
        // mech does not turn it every tick.
        void climbStep(Enemy b, float mx, float mz, float dt)
        {
            float v = HlRoster.TickClimbSpeed * dt;
            b.Vx = b.Vz = 0; b.Vy = 0;
            b.Head = DetMath.Atan2(-b.Nx, -b.Nz);           // it faces the wall
            float dot = mx * b.Nx + mz * b.Nz, ml = (float)Math.Sqrt(mx * mx + mz * mz);
            if (dot < -HlRoster.TickClimbFlip * ml) b.ClimbUp = true; else if (dot > HlRoster.TickClimbFlip * ml) b.ClimbUp = false;
            if (b.ClimbUp)
            {
                float wx = (float)Math.Floor(b.X) - b.Nx + 0.5f, wz = (float)Math.Floor(b.Z) - b.Nz + 0.5f;
                if (!Blocked(wx, wz, b.Y, b.R, b.H))            // the wall ends at its feet: the top, or a hole in the face (a window, a breach)
                {
                    b.X = wx; b.Z = wz;                          // it goes in either way: onto the top, or into the hole, dropping to whatever floor is behind
                    if (b.Y - FloorAt(wx, wz, b.R, b.Y) <= HlTune.StepUp) b.Y = FloorAt(wx, wz, b.R, b.Y);
                    letGo(b); return;
                }
                if (b.Y + b.H + v >= District.Grid.H || Blocked(b.X, b.Z, b.Y + v, b.R, b.H)) return;   // an overhang: it holds (unstick moves it after a while)
                b.Y += v; b.Vy = HlRoster.TickClimbSpeed;      // Vy says it is moving on the face (unstick and the view read it)
            }
            else
            {
                float f = FloorAt(b.X, b.Z, b.R, b.Y);
                b.Y = Math.Max(f, b.Y - v); b.Vy = -HlRoster.TickClimbSpeed;
                if (b.Y <= f) letGo(b);                          // down: back on a floor
            }
        }

        void letGo(Enemy b)
        {
            b.Climbing = false; b.Vy = 0;
            Emit(HlEv.TickClimb, b.Id, 0, b.X, b.Y, b.Z, 0, Grade.None, b.Nx, 0, b.Nz);
            b.Nx = b.Nz = 0;
        }

        void latch(Enemy b, Mech p)
        {
            if (b.Climbing) letGo(b);
            b.Latch = p.Idx; b.Vx = b.Vz = 0; b.T = 0;
            Emit(HlEv.TickLatched, b.Id, p.Idx, b.X, b.Y, b.Z);
        }

        // A latched tick sits on the back of its mech and adds TickHeat a second while the mech is not locked out.
        void latchedStep(Enemy b, float dt)
        {
            var p = b.Latch < Mechs.Count ? Mechs[b.Latch] : null;
            if (p == null || p.Dead) { b.Latch = -1; return; }
            float slot = (b.Id % 5 - 2) * 0.5f;                                         // spread behind the torso, never in front of the gun
            float a = p.Aim + (float)Math.PI + slot;
            b.X = p.X + DetMath.Sin(a) * Move.MechRadius * 0.9f; b.Z = p.Z + DetMath.Cos(a) * Move.MechRadius * 0.9f;
            b.Y = p.Y + Move.ChestY - b.H * 0.5f + (b.Id % 3) * 0.35f;
            b.Head = a; b.Vy = 0;
            if (p.Over <= 0) addHeat(p, HlRoster.TickHeat * dt);
            float was = b.T; b.T += dt;
            float from = HlRoster.TickFuse - HlRoster.TickBeepFrom;
            if (b.T >= from && b.T < HlRoster.TickFuse && (int)((b.T - from) / HlRoster.TickBeepEvery) > (was >= from ? (int)((was - from) / HlRoster.TickBeepEvery) : -1))
                Emit(HlEv.TickBeep, b.Id, p.Idx, b.X, b.Y, b.Z, HlRoster.TickFuse - b.T);   // the tell: it beeps, faster as the end nears
            if (b.T >= HlRoster.TickFuse) detonate(b, p);   // it has been on long enough: it goes off
        }

        // A latched tick blows up: modest damage to the mech it rides, and the tick is gone with no scrap, no kill and no credit.
        void detonate(Enemy b, Mech p)
        {
            b.Alive = false; b.Hp = 0; b.Latch = -1;
            Emit(HlEv.TickBoom, b.Id, p.Idx, b.X, b.Y, b.Z, HlRoster.TickBlastDmg * b.DmgMul);
            hitMech(p, HlRoster.TickBlastDmg * b.DmgMul, 2, b.X, b.Y, b.Z, b.Id);
        }

        // True when the mech's aim point is on its own body: a shot or beam aimed that close is aimed at the ticks riding it.
        static bool pointBlank(Mech p)
        {
            float dx = p.AimX - p.X, dz = p.AimZ - p.Z;
            return dx * dx + dz * dz < HlRoster.TickPointBlank * HlRoster.TickPointBlank;
        }

        // A plasma burst or a rail slug fired point-blank kills every tick riding this mech.
        void shootTicks(Mech p)
        {
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.Kind != EnemyKind.Tick || e.Latch != p.Idx) continue;
                e.Latch = -1;
                Emit(HlEv.TickShaken, e.Id, p.Idx, e.X, e.Y, e.Z, 2);
                hitEnemy(e, 999f, p.Idx, HitKind.Light, Grade.None, true);
            }
        }

        // GDD-D159: ticks riding this mech (a heavy smashes them, so a pile Perfect that smashes one connected). Pure.
        internal int ticksRiding(Mech p)
        {
            int n = 0;
            foreach (var e in Enemies) if (e.Alive && e.Kind == EnemyKind.Tick && e.Latch == p.Idx) n++;
            return n;
        }

        // A dash (how 0) flings every tick riding this mech off and stuns it; a heavy (how 1) smashes them with the pile's damage.
        // how: 0 flung (dash, jet, vent), 1 smashed by a heavy, 3 thrown off by a partner's mag-winch (GDD-D170 (8): flung like 0, credited to `by`)
        void shakeTicks(Mech p, int how, Grade grade, int by = -1)
        {
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.Kind != EnemyKind.Tick || e.Latch != p.Idx) continue;
                e.Latch = -1;
                Emit(HlEv.TickShaken, e.Id, p.Idx, e.X, e.Y, e.Z, how);
                if (how == 1) { hitEnemy(e, Move.PileDmg, p.Idx, HitKind.Heavy, grade); continue; }
                float a = e.Id * 2.4f;                                                   // thrown clear, a different way each
                e.KnockT = HlTune.KnockTime; e.KVx = DetMath.Sin(a) * HlRoster.TickShakeDist / HlTune.KnockTime; e.KVz = DetMath.Cos(a) * HlRoster.TickShakeDist / HlTune.KnockTime;
                e.KStruct = 0; e.KnockBy = by >= 0 ? by : p.Idx; e.Stag = HlRoster.TickShakeStun;
            }
        }
    }
}
