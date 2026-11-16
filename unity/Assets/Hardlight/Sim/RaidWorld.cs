using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // Bodies on the 1 m grid: standing, stepping up 1 m, falling, and walls. Mechs and walkers use the same rules;
    // nothing here touches Unity physics.
    public sealed partial class Raid
    {
        // The footprint: the cell under the point and k cells either side (k = 1 for the 6.5 m mech: 3 x 3; 2 for a walker
        // or Bulwark: 5 x 5, the nav's square, so they fit wherever a node stands; NavRules.HalfFoot).
        static void Foot(float x, float z, float r, out int x0, out int x1, out int z0, out int z1)
        {
            int k = Math.Max(0, (int)Math.Round(r - 0.5f)), cx = (int)Math.Floor(x), cz = (int)Math.Floor(z);
            x0 = cx - k; x1 = cx + k; z0 = cz - k; z1 = cz + k;
        }

        // The highest floor under a square footprint of half-width r, at most a step above fromY.
        public float FloorAt(float x, float z, float r, float fromY)
        {
            var g = District.Grid;
            Foot(x, z, r, out int x0, out int x1, out int z0, out int z1);
            int top = Math.Min(g.H - 1, (int)Math.Floor(fromY + HlTune.StepUp - 0.001f)), best = 0;
            for (int cz = z0; cz <= z1; cz++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    if (cx < 0 || cz < 0 || cx >= g.W || cz >= g.D) { best = Math.Max(best, g.H); continue; }   // the map edge is a wall
                    for (int y = top; y >= best; y--)
                        if (g.Cells[g.Index(cx, y, cz)] != 0) { if (y + 1 > best) best = y + 1; break; }
                }
            return best;
        }

        // True if any cell of the body box (footprint r, from feet to feet + h) is solid.
        public bool Blocked(float x, float z, float feet, float r, float h)
        {
            var g = District.Grid;
            Foot(x, z, r, out int x0, out int x1, out int z0, out int z1);
            int y0 = Math.Max(0, (int)Math.Floor(feet + 0.05f)), y1 = Math.Min(g.H - 1, (int)Math.Floor(feet + h - 0.05f));
            for (int cz = z0; cz <= z1; cz++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    if (cx < 0 || cz < 0 || cx >= g.W || cz >= g.D) return true;
                    for (int y = y0; y <= y1; y++) if (g.Cells[g.Index(cx, y, cz)] != 0) return true;
                }
            return false;
        }

        // Moves a body by (dx, dz) one axis at a time, steps up at most StepUp, then applies gravity.
        // Returns bit 1 if x was blocked, bit 2 if z was.
        public int MoveBody(ref float x, ref float y, ref float z, ref float vy, ref bool grounded, float dx, float dz, float r, float h, float gravity, float dt)
        {
            int blocked = 0;
            // long moves (a dash) go in steps no longer than half a metre so they never skip a wall
            int n = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Abs(dx), Math.Abs(dz)) / 0.5f));
            for (int s = 0; s < n; s++)
            {
                if ((blocked & 1) == 0 && dx != 0 && !TryAxis(ref x, ref y, ref z, dx / n, 0, r, h)) blocked |= 1;
                if ((blocked & 2) == 0 && dz != 0 && !TryAxis(ref x, ref y, ref z, 0, dz / n, r, h)) blocked |= 2;
            }
            float f = FloorAt(x, z, r, y);
            if (grounded && vy <= 0 && y - f <= 1.05f) { y = f; vy = 0; return blocked; }   // walk down a step
            grounded = false;
            vy -= gravity * dt;
            float ny = y + vy * dt;
            if (vy > 0 && Blocked(x, z, ny, r, h)) { vy = 0; ny = y; }
            if (ny <= f) { ny = f; vy = 0; grounded = true; }
            y = ny;
            return blocked;
        }

        bool TryAxis(ref float px, ref float py, ref float pz, float ax, float az, float r, float h)
        {
            float nx = px + ax, nz = pz + az;
            float fl = FloorAt(nx, nz, r, py);
            if (fl > py + HlTune.StepUp) return false;
            float ny = Math.Max(py, fl);
            if (Blocked(nx, nz, ny, r, h)) return false;
            px = nx; py = ny; pz = nz;
            return true;
        }

        // Bodies don't overlap: enemies push apart, and a mech and a walker push each other out.
        void Separate()
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                var a = Enemies[i];
                if (!a.Alive || a.Dropping) continue;
                // perched snipers hold still; latched ticks ride a mech; a climbing tick is not pushed into its wall (GDD-D104).
                // Nothing in the pair loop changes these on a, so when a holds still the loop would only skip every pair; the mech push below still runs.
                bool aStill = a.Kind == EnemyKind.Sniper || a.Latch >= 0 || a.Climbing;
                for (int j = i + 1; j < Enemies.Count && !aStill; j++)
                {
                    var b = Enemies[j];
                    if (!b.Alive || b.Dropping || !(a.Kind == b.Kind || (a.Armored && b.Armored))) continue;
                    if (b.Latch >= 0 || b.Climbing) continue;
                    Push(ref a.X, ref a.Z, ref b.X, ref b.Z, a.R + b.R, a, b);
                }
                if (!a.Armored) continue;
                foreach (var m in Mechs)
                {
                    if (m.Dead || Math.Abs(m.Y - a.Y) > 6) continue;
                    float mx = m.X, mz = m.Z;
                    Push(ref mx, ref mz, ref a.X, ref a.Z, Move.MechRadius + a.R, null, a);
                    if (!Blocked(mx, mz, m.Y, Move.MechRadius, Move.MechHeight)) { m.X = mx; m.Z = mz; }
                }
            }
        }

        // Two mechs push each other apart (co-op; T separates mech against mech too).
        void SeparateMechs()
        {
            for (int i = 0; i < Mechs.Count; i++)
                for (int j = i + 1; j < Mechs.Count; j++)
                {
                    var a = Mechs[i]; var b = Mechs[j];
                    if (a.Dead || b.Dead || Math.Abs(a.Y - b.Y) > 6) continue;
                    float ax = a.X, az = a.Z, bx = b.X, bz = b.Z;
                    Push(ref ax, ref az, ref bx, ref bz, 2 * Move.MechRadius, null, null);
                    if (!Blocked(ax, az, a.Y, Move.MechRadius, Move.MechHeight)) { a.X = ax; a.Z = az; }
                    if (!Blocked(bx, bz, b.Y, Move.MechRadius, Move.MechHeight)) { b.X = bx; b.Z = bz; }
                }
        }

        void Push(ref float ax, ref float az, ref float bx, ref float bz, float min, Enemy ea, Enemy eb)
        {
            float dx = bx - ax, dz = bz - az, d2 = dx * dx + dz * dz;
            if (d2 >= min * min) return;
            float d = (float)Math.Sqrt(d2);
            if (d < 0.01f) { dx = 1; dz = 0; d = 1; }
            float over = (min - d) * 0.5f, ux = dx / d, uz = dz / d;
            float nax = ax - ux * over, naz = az - uz * over, nbx = bx + ux * over, nbz = bz + uz * over;
            if (ea == null || ea.Kind == EnemyKind.Drone || !Blocked(nax, naz, ea.Y, ea.R, ea.H)) { ax = nax; az = naz; }
            if (eb == null || eb.Kind == EnemyKind.Drone || !Blocked(nbx, nbz, eb.Y, eb.R, eb.H)) { bx = nbx; bz = nbz; }
        }

        // A landed piece crushes what is under its footprint, then anything it buried is lifted on top.
        void ApplyLandings()
        {
            foreach (var l in District.Landings)
            {
                collapseScrap(l);
                foreach (var e in Enemies)
                {
                    if (!e.Alive || !Under(l, e.X, e.Z, e.R, e.Y, e.Y + e.H)) continue;
                    if (l.By >= 0) { e.LastBy = l.By; }
                    hitEnemy(e, HlTune.LandEnemyDmg, e.LastBy, HitKind.Collapse, Grade.None);
                }
                foreach (var m in Mechs)
                    if (!m.Dead && Under(l, m.X, m.Z, Move.MechRadius, m.Y, m.Y + Move.MechHeight))
                    {
                        // two spans landing together hurt once: every landing does LandMechDmg, so the first is the largest
                        if (m.LandCd > 0) continue;
                        m.LandCd = HlTune.LandMechWindow;
                        hitMech(m, HlTune.LandMechDmg, 2, m.X, m.Y, m.Z);
                    }
            }
            // only after every landing of this tick has hurt what it fell on: lift whatever is buried
            foreach (var l in District.Landings)
            {
                foreach (var m in Mechs)
                    if (!m.Dead && Blocked(m.X, m.Z, m.Y, Move.MechRadius, Move.MechHeight)) { m.Y = FloorAt(m.X, m.Z, Move.MechRadius, l.TopY + 1); m.Vy = 0; }
                foreach (var e in Enemies)
                    if (e.Alive && e.Kind == EnemyKind.Walker && Blocked(e.X, e.Z, e.Y, e.R, e.H)) e.Y = FloorAt(e.X, e.Z, e.R, l.TopY + 1);
            }
            District.Landings.Clear();
        }

        static bool Under(Landing l, float x, float z, float r, float y0, float y1) =>
            x + r > l.MinX && x - r < l.MaxX + 1 && z + r > l.MinZ && z - r < l.MaxZ + 1 && y1 > l.BottomY - 1 && y0 < l.TopY;

        // ---- scrap cubes: drop, settle, and pulled in by a mech within the magnet range

        void updateScrap(float dt)
        {
            for (int i = Scraps.Count - 1; i >= 0; i--)
            {
                var s = Scraps[i];
                Mech near = null; float nd = float.MaxValue;
                foreach (var q in Mechs)
                {
                    if (q.Dead) continue;
                    float dx = q.X - s.X, dz = q.Z - s.Z, dy = (q.Y + 4) - s.Y, d = (float)Math.Sqrt(dx * dx + dz * dz + dy * dy * 0.25f);
                    if (d < nd) { nd = d; near = q; }
                }
                if (near != null && nd < HlTune.ScrapPick + Move.MechRadius)
                {
                    near.Scrap += s.Worth; Scraps.RemoveAt(i);
                    var cs = Stats.At(near.Idx, Wave); if (s.Source == RaidStats.SrcCollapse) cs.ScrapCollapse += s.Worth; else cs.ScrapKills += s.Worth;
                    Emit(HlEv.ScrapCollected, near.Idx, near.Scrap, s.X, s.Y, s.Z);
                    continue;
                }
                if (near != null && nd < near.Stats.Magnet && s.Settled)
                {
                    float dx = near.X - s.X, dy = near.Y + 4 - s.Y, dz = near.Z - s.Z, l = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                    s.X += dx / l * HlTune.ScrapPull * dt; s.Y += dy / l * HlTune.ScrapPull * dt; s.Z += dz / l * HlTune.ScrapPull * dt;
                    Scraps[i] = s; continue;
                }
                if (!s.Settled)
                {
                    s.Vy -= Move.Gravity * dt;
                    float nx = s.X + s.Vx * dt, nz = s.Z + s.Vz * dt;
                    if (!District.Solid((int)Math.Floor(nx), (int)Math.Floor(s.Y), (int)Math.Floor(nz))) { s.X = nx; s.Z = nz; }
                    float f = FloorAt(s.X, s.Z, 0.3f, s.Y);
                    s.Y += s.Vy * dt;
                    if (s.Y <= f) { s.Y = f; s.Settled = true; s.Vx = s.Vz = s.Vy = 0; }
                }
                Scraps[i] = s;
            }
        }
    }
}
