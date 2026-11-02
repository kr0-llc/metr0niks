using System;

namespace Hardlight.Sim
{
    // The mech's weapons and the hit path (sim.js fireMinigun, updatePile, gradeRing, firePile, hitEnemy, knockBot, killBot).
    public sealed partial class Raid
    {
        public static void Forward(float yaw, out float fx, out float fz) { fx = (float)Math.Sin(yaw); fz = (float)Math.Cos(yaw); }

        // The minigun's barrel tip: on the left arm, at chest height, a little forward of the torso.
        public static void Muzzle(Mech p, out float x, out float y, out float z)
        {
            Forward(p.Aim, out float fx, out float fz);
            x = p.X + fx * 4f - fz * 2.8f; z = p.Z + fz * 4f + fx * 2.8f; y = p.Y + HlTune.EyeHeight - 1.2f;
        }

        // ---- minigun: hitscan with GDD spread and heat

        void fireMinigun(Mech p)
        {
            Muzzle(p, out float tx, out float ty, out float tz);
            float dx = p.AimX - tx, dy = p.AimY - ty, dz = p.AimZ - tz, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (d < 4f) { Forward(p.Aim, out dx, out dz); dy = 0; d = 1; }
            float sp = HlTune.GunSpread;
            float ux = dx / d + (Rng.Float() - .5f) * sp, uy = dy / d + (Rng.Float() - .5f) * sp * .5f, uz = dz / d + (Rng.Float() - .5f) * sp;
            float ul = (float)Math.Sqrt(ux * ux + uy * uy + uz * uz); ux /= ul; uy /= ul; uz /= ul;
            float best = HlTune.GunRange; Enemy hit = null;
            foreach (var e in Enemies)
            {
                if (!e.Alive) continue;
                if (RaySphere(tx, ty, tz, ux, uy, uz, e.X, e.CentreY, e.Z, HitRadius(e), out float t) && t < best) { best = t; hit = e; }
            }
            int kind = 0;
            if (District.Ray(tx, ty, tz, ux, uy, uz, best, out int hx, out int hy, out int hz, out float wd) && wd < best)
            {
                best = wd; hit = null; kind = 2;
                District.Damage(hx, hy, hz, HlTune.GunStruct, p.Idx);
            }
            if (hit != null) { kind = 1; hitEnemy(hit, HlTune.GunDmg, p.Idx, HitKind.Light, Grade.None); }
            Emit(HlEv.Shot, p.Idx, kind, tx, ty, tz, 0, Grade.None, tx + ux * best, ty + uy * best, tz + uz * best);
            addHeat(p, HlTune.GunHeat);
        }

        public static float HitRadius(Enemy e) => e.Kind == EnemyKind.Drone ? e.R * 1.4f : e.R * 1.35f;

        public static bool RaySphere(float ox, float oy, float oz, float dx, float dy, float dz, float cx, float cy, float cz, float r, out float t)
        {
            float lx = ox - cx, ly = oy - cy, lz = oz - cz;
            float b = lx * dx + ly * dy + lz * dz, c = lx * lx + ly * ly + lz * lz - r * r, disc = b * b - c;
            t = 0;
            if (disc < 0) return false;
            t = -b - (float)Math.Sqrt(disc);
            if (t < 0) t = 0;
            return -b + Math.Sqrt(disc) > 0;
        }

        // ---- heavy: the ATB fills, a press starts the ring, the release grades it (GDD timing ring)

        public static Grade gradeRing(float t)
        {
            float e = Math.Abs(t - HlTune.RingTarget);
            return e <= HlTune.RingPerfect + 1e-4f ? Grade.Perfect : e <= HlTune.RingGood + 1e-4f ? Grade.Good : Grade.Miss;
        }

        void updatePile(Mech p, float dt, bool press, bool down)
        {
            p.PileT -= dt; p.Retract = Math.Max(0, p.Retract - dt); p.Cue -= dt;
            if (p.Ring < 0)
            {
                p.Atb = Math.Min(HlTune.AtbFill, p.Atb + dt * (p.Combo >= HlTune.ComboMax ? 1 + HlTune.ComboAtbAt4 : 1));
                if (press)
                {
                    if (p.Over > 0 || p.Retract > 0 || p.Atb < HlTune.AtbFill) { if (p.Cue <= 0) { p.Cue = .6f; Emit(HlEv.HeavyDenied, p.Idx); } }
                    else { p.Ring = 0; Emit(HlEv.RingStart, p.Idx, 0, p.X, p.Y, p.Z); }
                }
                return;
            }
            p.Ring += dt;
            if (p.Over > 0)
            {
                p.Ring = -1; p.Atb = 0; p.Retract = HlTune.PileRetract; p.LastGrade = Grade.Miss; p.ComboT = 0; setCombo(p, 1);
                Emit(HlEv.Heavy, p.Idx, 0, p.X, p.Y, p.Z, 0, Grade.Miss);
            }
            else if (!down) firePile(p, gradeRing(p.Ring));
            else if (p.Ring >= HlTune.RingAutoMiss - 1e-4f) firePile(p, Grade.Miss);   // the ring closed on the target without a release
        }

        static readonly float[] LanceHeights = { 2.5f, 6f };

        void firePile(Mech p, Grade grade)
        {
            bool perfect = grade == Grade.Perfect;
            p.Atb = 0; p.Ring = -1; p.PileT = 0.4f; p.LastGrade = grade; p.ComboT = 0;
            if (perfect) setCombo(p, Math.Min(HlTune.ComboMax, p.Combo + 1));
            else if (grade == Grade.Miss) { setCombo(p, 1); p.Retract = HlTune.PileRetract; }
            Forward(p.Aim, out float ca, out float sa);
            float reach = HlTune.PileReach;
            Emit(HlEv.Heavy, p.Idx, 0, p.X + ca * reach, p.Y + HlTune.EyeHeight - 1.5f, p.Z + sa * reach, 0, grade);
            addHeat(p, HlTune.PileHeat);
            foreach (var b in Enemies)
            {
                if (!b.Alive || b.Dropping) continue;
                if (b.Y > p.Y + HlTune.MechHeight + 2 || b.Y + b.H < p.Y - 2) continue;
                float dx = b.X - p.X, dz = b.Z - p.Z, d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d > reach + b.R + HlTune.MechRadius) continue;
                float ang = Math.Abs((float)Math.Atan2(ca * dz - sa * dx, ca * dx + sa * dz));
                if (d > b.R && ang > HlTune.PileCone + Math.Atan2(b.R, d)) continue;
                hitEnemy(b, HlTune.PileDmg, p.Idx, HitKind.Heavy, grade);
                float k = HlTune.PileKnock(grade);
                if (b.Alive && k > 0) knockBot(b, ca, sa, k, perfect ? HlTune.KnockStruct : HlTune.KnockStruct * 0.5f, p.Idx);
            }
            // the lance into the world: two heights straight ahead, each chunk once
            float st = perfect ? HlTune.PileStructPerfect : grade == Grade.Good ? HlTune.PileStructGood : HlTune.PileStructMiss;
            int done = -1;
            foreach (float h in LanceHeights)
            {
                if (!District.Ray(p.X + ca * HlTune.MechRadius * .5f, p.Y + h, p.Z + sa * HlTune.MechRadius * .5f, ca, 0, sa, reach + HlTune.MechRadius, out int hx, out int hy, out int hz, out _)) continue;
                var c = District.ChunkAtCell(hx, hy, hz);
                if (c == null || c.Id == done) continue;
                done = c.Id;
                District.Damage(hx, hy, hz, st, p.Idx);
            }
        }

        // ---- the hit path (GDD-D48): base x grade (heavy) x 1.5 if staggered x armour resist, rounded once; a Perfect staggers

        public float hitEnemy(Enemy e, float base_, int by, HitKind kind, Grade grade)
        {
            if (!e.Alive) return 0;
            float d = base_;
            if (kind == HitKind.Heavy) d *= HlTune.PileMult(grade);
            if (e.Stag > 0) d *= 1 + HlTune.StaggerTaken;
            if (e.Kind == EnemyKind.Walker && kind == HitKind.Light) d *= HlTune.WalkerMinigun;
            d = (float)Math.Round(d);
            if (by >= 0) e.LastBy = by;
            e.LastKind = kind; e.LastGrade = grade;
            e.Hp -= d; e.Flash = 0.12f;
            Emit(HlEv.EnemyHit, e.Id, by, e.X, e.CentreY, e.Z, d, grade);
            if (e.Hp <= 0) { killBot(e); return d; }
            if (grade == Grade.Perfect && kind == HitKind.Heavy)
            {
                e.Stag = HlTune.StaggerTime;
                if (e.State == EState.Tell || e.State == EState.Charge) { e.State = EState.Recover; e.T = HlTune.WalkerRecover; e.Cd = HlTune.WalkerCooldown; }
                Emit(HlEv.Stagger, e.Id, by, e.X, e.CentreY, e.Z);
            }
            return d;
        }

        void killBot(Enemy b)
        {
            b.Alive = false; b.Hp = 0;
            var pl = b.LastBy >= 0 && b.LastBy < Mechs.Count ? Mechs[b.LastBy] : null;
            int lo = b.Kind == EnemyKind.Drone ? HlTune.DroneScrapMin : HlTune.WalkerScrapMin, hi = b.Kind == EnemyKind.Drone ? HlTune.DroneScrapMax : HlTune.WalkerScrapMax;
            float n = lo + Rng.Range(0, hi - lo + 1), mul = 1, pct = 0;
            if (b.LastKind == HitKind.Heavy && b.LastGrade == Grade.Perfect) mul *= 2;
            if (b.Elite) mul *= HlTune.EliteScrap;
            if (pl != null && pl.Combo > 1) pct += HlTune.ComboStep * (pl.Combo - 1);
            if (b.LastKind == HitKind.Collapse) pct += 0.15f;   // T: the demolition bonus is for collapse and hazard kills only
            int count = (int)Math.Round(n * mul * (1 + pct));
            if (pl != null) pl.Kills++;
            float sy = b.Kind == EnemyKind.Drone ? b.Y : b.Y + 2;
            for (int k = 0; k < count; k++)
                Scraps.Add(new ScrapCube { X = b.X, Y = sy, Z = b.Z, Vx = (Rng.Float() - .5f) * 10, Vz = (Rng.Float() - .5f) * 10, Vy = 6 + Rng.Float() * 6 });
            Emit(HlEv.EnemyKilled, b.Id, (int)b.Kind, b.X, b.CentreY, b.Z, count, b.LastGrade);
            Emit(HlEv.ScrapDropped, count, 0, b.X, sy, b.Z);
        }

        // ---- knockback: along the torso aim, bent a little toward a standing pillar within reach; a body that hits a
        // chunk on the way puts structural damage into it (game-feel review, item 4)

        internal void knockBot(Enemy b, float ux, float uz, float dist, float structural, int by)
        {
            // the nearest standing pillar inside a 30 degree cone around the aim pulls the knock up to 9 degrees its way
            float best = HlTune.KnockPullRange * HlTune.KnockPullRange, turn = 0; bool found = false;
            float cone = (float)Math.Cos(HlTune.KnockPullCone * Math.PI / 180);
            foreach (var c in District.Chunks)
            {
                if (c.Kind != ChunkKind.Pillar || c.State != ChunkState.Standing) continue;
                if (c.MaxY + 1 < b.Y || c.MinY > b.Y + b.H) continue;
                float dx = c.CentreX - b.X, dz = c.CentreZ - b.Z, d2 = dx * dx + dz * dz;
                if (d2 >= best || d2 < 1e-4f || (dx * ux + dz * uz) / (float)Math.Sqrt(d2) < cone) continue;
                best = d2; found = true;
                turn = (float)Math.Atan2(ux * dz - uz * dx, ux * dx + uz * dz);   // signed angle from the aim to the pillar
            }
            if (found)
            {
                float max = HlTune.KnockPullDeg * (float)Math.PI / 180, a = Math.Max(-max, Math.Min(max, turn));
                float c0 = (float)Math.Cos(a), s0 = (float)Math.Sin(a);
                float nx = ux * c0 - uz * s0, nz = ux * s0 + uz * c0; ux = nx; uz = nz;
            }
            b.KnockT = HlTune.KnockTime; b.KVx = ux * dist / HlTune.KnockTime; b.KVz = uz * dist / HlTune.KnockTime;
            b.KStruct = structural; b.KnockBy = by;
            Emit(HlEv.Knock, b.Id, by, b.X, b.CentreY, b.Z, dist, Grade.None, ux, 0, uz);
        }

        // One tick of a knocked body. On a wall: damage the chunk it hit, stop.
        void stepKnock(Enemy b, float dt)
        {
            b.KnockT -= dt;
            float dx = b.KVx * dt, dz = b.KVz * dt; bool hitWall;
            if (b.Kind == EnemyKind.Walker)
            {
                bool g = true;
                int bl = MoveBody(ref b.X, ref b.Y, ref b.Z, ref b.Vy, ref g, dx, dz, b.R, b.H, HlTune.Gravity, dt);
                hitWall = bl != 0;
            }
            else
            {
                hitWall = DroneSolid(b.X + dx, b.Y, b.Z + dz, b.R);
                if (!hitWall) { b.X += dx; b.Z += dz; }
            }
            if (!hitWall) return;
            float l = (float)Math.Sqrt(b.KVx * b.KVx + b.KVz * b.KVz), ux = b.KVx / l, uz = b.KVz / l;
            b.KnockT = 0;
            if (b.KStruct <= 0) return;
            float cy = b.Kind == EnemyKind.Drone ? b.Y : b.Y + b.H * 0.5f;
            if (District.Ray(b.X, cy, b.Z, ux, 0, uz, b.R + 2.5f, out int hx, out int hy, out int hz, out _)
                || District.Ray(b.X, b.Y + 1.5f, b.Z, ux, 0, uz, b.R + 2.5f, out hx, out hy, out hz, out _))
            {
                var c = District.ChunkAtCell(hx, hy, hz);
                Emit(HlEv.KnockImpact, b.Id, c != null ? c.Id : 0, hx + .5f, hy + .5f, hz + .5f, b.KStruct);
                District.Damage(hx, hy, hz, b.KStruct, b.KnockBy);
            }
            b.KStruct = 0;
        }
    }
}
