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
                int n = pickSpawn(BandOf(Wave), true);
                if (n < 0) return;
                packLeft = 1; packIdx = 0;
                foreach (var k in Queue) { if (k == 4) packLeft++; else break; }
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
            x = cx + (float)Math.Cos(a) * r; z = cz + (float)Math.Sin(a) * r;
        }

        void tickAI(Enemy b, float dt)
        {
            if (b.Latch >= 0) { latchedStep(b, dt); return; }
            var p = nearestPlayer(b.X, b.Z);
            if (p == null) { Fall(b, dt); return; }
            float dx = p.X - b.X, dz = p.Z - b.Z, dist = (float)Math.Sqrt(dx * dx + dz * dz);
            bool lured = DecoyFor(b.X, b.Z, out var dec);       // a Decoy beats the hunt, as for drones and walkers
            float gx = p.X, gz = p.Z;
            if (lured) { gx = dec.X; gz = dec.Z; }
            else
            {
                bool sees = dist < SightAt(b.X, b.Z, HlRoster.TickSight) && Math.Abs(p.Y - b.Y) < 6 && Los(b.X, b.Y + b.H * 0.5f, b.Z, p.X, p.Y + HlTune.ChestY, p.Z);
                if (!sees || dist > 30)
                {
                    int n = Nav.NodeAt(b.X, b.Y, b.Z), nx = Nav.Downhill(Flow, n);
                    if (nx >= 0) { gx = Nav.NX[nx]; gz = Nav.NZ[nx]; }
                }
            }
            if (!lured && dist < HlRoster.TickLatchRange && Math.Abs(p.Y + HlTune.ChestY - b.Y) < 6) { latch(b, p); return; }
            float mx = gx - b.X, mz = gz - b.Z, ml = (float)Math.Sqrt(mx * mx + mz * mz);
            if (ml > 0.2f && !(lured && ml < HlTune.DecoyStop))
            {
                b.Head = AngTo(b.Head, (float)Math.Atan2(mx, mz), 14f, dt);
                b.Vx = (float)Math.Sin(b.Head) * HlRoster.TickSpeed; b.Vz = (float)Math.Cos(b.Head) * HlRoster.TickSpeed;
            }
            else { b.Vx *= 0.8f; b.Vz *= 0.8f; }
            bool g = true;
            MoveBody(ref b.X, ref b.Y, ref b.Z, ref b.Vy, ref g, b.Vx * dt, b.Vz * dt, b.R, b.H, Move.Gravity, dt);
        }

        void latch(Enemy b, Mech p)
        {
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
            b.X = p.X + (float)Math.Sin(a) * HlTune.MechRadius * 0.9f; b.Z = p.Z + (float)Math.Cos(a) * HlTune.MechRadius * 0.9f;
            b.Y = p.Y + HlTune.ChestY - b.H * 0.5f + (b.Id % 3) * 0.35f;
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
            hitMech(p, HlRoster.TickBlastDmg * b.DmgMul, 2, b.X, b.Y, b.Z);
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

        // A dash (how 0) flings every tick riding this mech off and stuns it; a heavy (how 1) smashes them with the pile's damage.
        void shakeTicks(Mech p, int how, Grade grade)
        {
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.Kind != EnemyKind.Tick || e.Latch != p.Idx) continue;
                e.Latch = -1;
                Emit(HlEv.TickShaken, e.Id, p.Idx, e.X, e.Y, e.Z, how);
                if (how == 1) { hitEnemy(e, Move.PileDmg, p.Idx, HitKind.Heavy, grade); continue; }
                float a = e.Id * 2.4f;                                                   // thrown clear, a different way each
                e.KnockT = HlTune.KnockTime; e.KVx = (float)Math.Sin(a) * HlRoster.TickShakeDist / HlTune.KnockTime; e.KVz = (float)Math.Cos(a) * HlRoster.TickShakeDist / HlTune.KnockTime;
                e.KStruct = 0; e.KnockBy = p.Idx; e.Stag = HlRoster.TickShakeStun;
            }
        }
    }
}
