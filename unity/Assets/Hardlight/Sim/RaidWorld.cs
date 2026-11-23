using System;
using System.Collections.Generic;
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

        // Bodies don't overlap: enemies push apart, and a mech and a walker push each other out. Two passes give the same
        // positions to the bit (TDD-D35, Proposed): SeparateBrute, every pair i < j, is the oracle; SeparateGrid visits only the
        // pairs a live grid says can touch, in the same order. Fewer than SeparateGridMin pushable enemies run the brute force.
        internal void Separate()
        {
            if (SeparateBruteOnly || !sepGrid.Build(Enemies, SeparateGridMin)) { SeparateBrute(); return; }
            SeparateGridPasses++;
            SeparateGrid();
        }

        /// <summary>Tests only (TDD-D35; tests may also call Separate and SeparateBrute directly): per raid, never static: true runs the brute-force pass every tick, the oracle the grid is proven against.</summary>
        internal bool SeparateBruteOnly;
        /// <summary>Below this many pushable enemies the brute force runs (it is the same answer, and cheaper). Tests lower it.</summary>
        internal int SeparateGridMin = 24;
        /// <summary>Ticks whose Separate ran on the grid (not hashed; tests read it).</summary>
        internal int SeparateGridPasses;
        internal readonly SepGrid sepGrid = new SepGrid();

        // The Gauss-Seidel pass over every pair, i ascending then j ascending; Push moves both bodies in place.
        internal void SeparateBrute()
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                var a = Enemies[i];
                if (!a.Alive || a.Dropping) continue;
                // perched snipers hold still; latched ticks ride a mech; a climbing tick is not pushed into its wall (GDD-D104).
                // Nothing in the pair loop changes these on a, so when a holds still the loop would only skip every pair; the mech push below still runs.
                bool aStill = a.Kind == EnemyKind.Sniper || a.Latch >= 0 || a.Climbing || a.Fixed || Carried(a);
                for (int j = i + 1; j < Enemies.Count && !aStill; j++)
                {
                    var b = Enemies[j];
                    if (!b.Alive || b.Dropping || !Spaces(a, b)) continue;
                    if (b.Latch >= 0 || b.Climbing || b.Fixed || Carried(b)) continue;   // Fixed: GDD-D133, the Warden and its parts
                    Spread(ref a.X, ref a.Z, ref b.X, ref b.Z, a.R + b.R, a, b);
                }
                if (a.Armored && !a.Fixed && !Carried(a)) PushMechs(a);   // GDD-D133: mechs walk under the Warden
            }
        }

        // The same pass with the pair loop limited to the grid's candidates. Why no pair the brute force pushes is missed:
        // - Spread is an exact no-op when the pair is past its spacing margin (it returns before writing), so skipping such a pair changes nothing.
        // - The pair (i, j) moves only Enemies[i] and Enemies[j]. So when the loop reaches (i, j), b = Enemies[j] (j > i) has not moved
        //   since the start of iteration i, and every earlier move of b (as the second body of some (i', j), i' < i) re-bucketed it.
        //   The grid therefore holds b where it is now. a may have moved earlier in iteration i: whenever a's cell changes, the
        //   candidates still to come (j greater than the last one visited) are gathered again around a's new cell.
        // - A pair Spread moves is closer than a.R + b.R + gap <= 2 maxR + MaxGap < the cell size (2 maxR + MaxGap + 1 m), so b's cell is a's or a neighbour
        //   (SepGrid.Axis keeps that with clamping and float rounding), and the 3 x 3 gather finds it.
        // - The candidates are visited in ascending j with the brute force's filter, so the pushes that act run in the same order on
        //   the same floats. The pushes of a body that has had its turn as a (index < i) are never needed again: a gather takes j > i only.
        void SeparateGrid()
        {
            var g = sepGrid;
            for (int i = 0; i < Enemies.Count; i++)
            {
                var a = Enemies[i];
                if (!a.Alive || a.Dropping) continue;
                bool aStill = a.Kind == EnemyKind.Sniper || a.Latch >= 0 || a.Climbing || a.Fixed || Carried(a);   // as SeparateBrute
                if (!aStill)
                {
                    int cell = g.CellOf(a.X, a.Z), n = g.Gather(cell, i), at = 0;
                    while (at < n)
                    {
                        int j = g.Cand[at++];
                        var b = Enemies[j];
                        if (!b.Alive || b.Dropping || !Spaces(a, b)) continue;
                        if (b.Latch >= 0 || b.Climbing || b.Fixed || Carried(b)) continue;   // Fixed: GDD-D133, the Warden and its parts
                        float ax = a.X, az = a.Z, bx = b.X, bz = b.Z;
                        Spread(ref a.X, ref a.Z, ref b.X, ref b.Z, a.R + b.R, a, b);
                        if (b.X != bx || b.Z != bz) g.Move(j, b.X, b.Z);
                        if (a.X == ax && a.Z == az) continue;
                        int now = g.CellOf(a.X, a.Z);
                        if (now != cell) { cell = now; n = g.Gather(cell, j); at = 0; g.Regathers++; }   // the rest of a's pairs, around where a is now
                    }
                }
                if (a.Armored && !a.Fixed && !Carried(a)) PushMechs(a);   // GDD-D133: mechs walk under the Warden
            }
        }

        // GDD-D174: a walker in the Juggernaut's fist is carried: it neither pushes nor is pushed (a held drone is pushed by drones as before, so no hash moves).
        static bool Carried(Enemy e) => e.HeldBy != 0 && e.Kind != EnemyKind.Drone;

        // A walker, Bulwark or boss and each living mech within 6 m of its height push each other out (the mech only where it fits).
        void PushMechs(Enemy a)
        {
            foreach (var m in Mechs)
            {
                if (m.Dead || Math.Abs(m.Y - a.Y) > 6) continue;
                float mx = m.X, mz = m.Z;
                Push(ref mx, ref mz, ref a.X, ref a.Z, Move.MechRadius + a.R, null, a);
                if (!Blocked(mx, mz, m.Y, Move.MechRadius, Move.MechHeight)) { m.X = mx; m.Z = mz; }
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

        // kr0 2026-11-22 (playtest: "mobs travel very close together and stack"): which pairs keep apart. Same kind, two armoured bodies, and
        // now a tick and an armoured body (ticks ran under the walkers' feet as one blob).
        /// <summary>Tests only (never hashed): 0 turns the spacing margin off, for a test that parks bodies closer than it on purpose.</summary>
        internal float SpaceMul = 1f;
        internal static bool Spaces(Enemy a, Enemy b) =>
            a.Kind == b.Kind || (a.Armored && b.Armored) || (a.Kind == EnemyKind.Tick && b.Armored) || (b.Kind == EnemyKind.Tick && a.Armored);

        /// <summary>The spacing margin a pair keeps on top of touching (HlTune.SpaceGap*): the larger of the two bodies' margins.</summary>
        internal static float GapOf(Enemy a, Enemy b) => Math.Max(GapOf(a), GapOf(b));
        internal static float GapOf(Enemy e) => e.Kind == EnemyKind.Tick ? HlTune.SpaceGapTick : e.Kind == EnemyKind.Drone ? HlTune.SpaceGapDrone : HlTune.SpaceGapBody;

        // Two enemies: an overlap is pushed out in full (Push); inside the spacing margin past touching, each tick pushes SpaceK of what is
        // left, so a pack spreads out over a few ticks and walks as a loose group instead of a pile. An exact no-op past min + gap.
        void Spread(ref float ax, ref float az, ref float bx, ref float bz, float min, Enemy ea, Enemy eb)
        {
            float gap = GapOf(ea, eb) * SpaceMul, soft = min + gap;
            float dx = bx - ax, dz = bz - az, d2 = dx * dx + dz * dz;
            if (d2 >= soft * soft) return;
            if (d2 < min * min) { Push(ref ax, ref az, ref bx, ref bz, min, ea, eb); return; }
            float d = (float)Math.Sqrt(d2);
            float over = (soft - d) * 0.5f * HlTune.SpaceK, ux = dx / d, uz = dz / d;
            float nax = ax - ux * over, naz = az - uz * over, nbx = bx + ux * over, nbz = bz + uz * over;
            if (ea.Kind == EnemyKind.Drone || !Blocked(nax, naz, ea.Y, ea.R, ea.H)) { ax = nax; az = naz; }
            if (eb.Kind == EnemyKind.Drone || !Blocked(nbx, nbz, eb.Y, eb.R, eb.H)) { bx = nbx; bz = nbz; }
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
                    if (!e.Alive || e.DeckStep == DeckRide || !Under(l, e.X, e.Z, e.R, e.Y, e.Y + e.H)) continue;   // GDD-D134: the Juggernaut riding the span takes no collapse damage
                    if (l.By >= 0) { e.LastBy = l.By; }
                    hitEnemy(e, HlTune.LandEnemyDmg, e.LastBy, HitKind.Collapse, Grade.None);
                }
                foreach (var m in Mechs)
                    if (!m.Dead && Under(l, m.X, m.Z, Move.MechRadius, m.Y, m.Y + Move.MechHeight))
                    {
                        // two spans landing together hurt once: every landing does LandMechDmg, so the first is the largest
                        if (m.LandCd > 0) continue;
                        m.LandCd = HlTune.LandMechWindow;
                        hitMech(m, District.Charged.Contains(l.Chunk) ? Tune.ChargeMechDmg : HlTune.LandMechDmg, 2, m.X, m.Y, m.Z);   // a Strike charge's collapse hurts for ChargeMechDmg (RaidStrike)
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
                    var cs = Stats.At(near.Idx, Wave); if (s.Source == RaidStats.SrcCollapse) cs.ScrapCollapse += s.Worth; else if (s.Source == RaidStats.SrcVault) cs.ScrapVault += s.Worth; else cs.ScrapKills += s.Worth;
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

    // The live uniform grid behind Raid.SeparateGrid (TDD-D35, Proposed). A cell is 2 x the largest pushable radius + 1 m square,
    // over the box the pushable enemies stand in when the pass starts (at most MaxSide cells a side). A body outside the box counts
    // in the edge cell: clamping keeps neighbouring cells neighbours. Each cell is a doubly linked list of enemy indices, so a body
    // that moves is re-bucketed in O(1). The arrays grow with the enemy count and are reused: a steady tick allocates nothing.
    // Only which pairs are looked at depends on it, never a position, so its own float maths needs no determinism.
    sealed class SepGrid
    {
        const int MaxSide = 256;      // cells a side at most
        const float Far = 16384f;     // a position this far out, or not a number, runs the brute force (the cell maths below needs it)
        const float MaxR = 16f;
        static readonly float MaxGap = Math.Max(HlTune.SpaceGapBody, Math.Max(HlTune.SpaceGapTick, HlTune.SpaceGapDrone));       // so does a radius above this (the 1 m slack must beat the rounding; the largest body is 3.7 m)
        int[] head = new int[64 * 64];
        int[] next = new int[512], prev = new int[512], cellOf = new int[512];
        /// <summary>The candidates of the last Gather, ascending, in [0, its count).</summary>
        public int[] Cand = new int[512];
        int cols, rows, ox, oz; float inv;
        /// <summary>Counters for tests (never hashed): bodies moved to another cell mid-pass; gathers redone because a changed cell.</summary>
        internal int Rebuckets, Regathers;

        // What Separate can move as the second body of a pair: alive, landed, not riding a mech, not on a wall. None of these
        // changes during the pass.
        static bool Pushable(Enemy e) => e.Alive && !e.Dropping && e.Latch < 0 && !e.Climbing;

        // Buckets every pushable enemy. False when the brute force should run instead: fewer than minCount of them, or a
        // position or radius the cell maths cannot vouch for.
        public bool Build(List<Enemy> es, int minCount)
        {
            int n = es.Count, live = 0;
            float maxR = 0, x0 = Far, x1 = -Far, z0 = Far, z1 = -Far;
            for (int i = 0; i < n; i++)
            {
                var e = es[i];
                if (!Pushable(e)) continue;
                if (!(Math.Abs(e.X) < Far && Math.Abs(e.Z) < Far && e.R >= 0 && e.R <= MaxR)) return false;   // NaN fails too
                live++;
                if (e.R > maxR) maxR = e.R;
                if (e.X < x0) x0 = e.X;
                if (e.X > x1) x1 = e.X;
                if (e.Z < z0) z0 = e.Z;
                if (e.Z > z1) z1 = e.Z;
            }
            if (live == 0 || live < minCount) return false;
            inv = 1f / (2 * maxR + MaxGap + 1f);   // the reach of a pair now includes the spacing margin (Spread)
            ox = (int)Math.Floor(x0 * inv) - 1; oz = (int)Math.Floor(z0 * inv) - 1;
            cols = Math.Max(1, Math.Min(MaxSide, (int)Math.Floor(x1 * inv) - ox + 2));
            rows = Math.Max(1, Math.Min(MaxSide, (int)Math.Floor(z1 * inv) - oz + 2));
            int cells = cols * rows;
            if (head.Length < cells) head = new int[Math.Max(cells, head.Length * 2)];
            for (int c = 0; c < cells; c++) head[c] = -1;
            if (next.Length < n)
            {
                int cap = Math.Max(n, next.Length * 2);
                next = new int[cap]; prev = new int[cap]; cellOf = new int[cap]; Cand = new int[cap];
            }
            for (int i = 0; i < n; i++)
            {
                var e = es[i];
                if (Pushable(e)) Insert(i, CellOf(e.X, e.Z)); else cellOf[i] = -1;
            }
            return true;
        }

        // The cell a point is in. Two points closer than the cell size land in the same or neighbouring cells: |v| < Far keeps the
        // rounding of v * inv under 0.001 of a cell, and the pair reach 2 maxR is at most 32/33 of the cell; clamping and the
        // floor both keep neighbours neighbours.
        public int CellOf(float x, float z) => Axis(x, ox, cols) + cols * Axis(z, oz, rows);

        int Axis(float v, int o, int n)
        {
            float f = v * inv - o;
            if (!(f >= 0)) return 0;
            if (f >= n) return n - 1;
            return (int)f;
        }

        // Re-buckets body i after it moved.
        public void Move(int i, float x, float z)
        {
            if (cellOf[i] < 0) return;
            int c = CellOf(x, z);
            if (c == cellOf[i]) return;
            Remove(i); Insert(i, c); Rebuckets++;
        }

        // Fills Cand with every body in the 3 x 3 cells around cell whose index is above after, ascending. Returns the count.
        public int Gather(int cell, int after)
        {
            int cx = cell % cols, cz = cell / cols, k = 0;
            for (int z = Math.Max(0, cz - 1); z <= Math.Min(rows - 1, cz + 1); z++)
                for (int x = Math.Max(0, cx - 1); x <= Math.Min(cols - 1, cx + 1); x++)
                    for (int j = head[x + cols * z]; j >= 0; j = next[j])
                        if (j > after) Cand[k++] = j;
            if (k > 1) Array.Sort(Cand, 0, k);
            return k;
        }

        void Insert(int i, int c)
        {
            cellOf[i] = c; prev[i] = -1; next[i] = head[c];
            if (head[c] >= 0) prev[head[c]] = i;
            head[c] = i;
        }

        void Remove(int i)
        {
            int c = cellOf[i];
            if (prev[i] >= 0) next[prev[i]] = next[i]; else head[c] = next[i];
            if (next[i] >= 0) prev[next[i]] = prev[i];
            cellOf[i] = -1;
        }
    }
}
