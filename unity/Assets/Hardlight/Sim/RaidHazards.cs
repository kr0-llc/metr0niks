using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    /// <summary>A slag pool (slice 8): a PoolSize square where a vat's slag poured when the vat landed. X0..X1, Z0..Z1 is its hit test (the view draws the rim exactly there); Y its floor.</summary>
    public sealed class SlagPool
    {
        public int Id, Vat, By;                     // By: the vat's dropper (-1 nobody), credited when a burning enemy has no last hitter
        public bool Convoy;                         // poured by a crew hazard (PourAt) in any raid kind (GDD-D206): State enemies burn x MissionTune.HazPourEnemyMul (GDD-D195 (12)) and its tripper takes the credit (GF-7)
        public int X0, Z0, X1, Z1;                  // the square, whole metres, X1 and Z1 exclusive
        public float Y;                             // its floor
        public int Age, Life;                       // ticks since the spill; ticks it burns (PoolTime)
        public float Left => Math.Max(0, Life - Age) / (float)FixedClock.Hz;   // seconds left
        public float CX => (X0 + X1) * 0.5f;
        public float CZ => (Z0 + Z1) * 0.5f;
        public bool Contains(float x, float z) => x >= X0 && x < X1 && z >= Z0 && z < Z1;
    }

    // The Foundry Belt's hazards (GDD-D131, build plan slice 8): slag vats that spill a pool where they land and the chimney stack that
    // topples along its fall rect (District runs it; this file sets it up). Every mission support and the stack stand to anything but a
    // Sabotage charge (GDD-D164). Steam was dropped (GDD-D163): Vent marks are not read. Everything is read from the marks FoundryGen
    // already makes (Vat, Chimney, the mission's Support marks) and from RaidLevel.Foundry (ChimneyFall, Profile.Stack); a district
    // without them (the Undercity) has no hazard, no event and no hash term. No random draw, no trig.
    public sealed partial class Raid
    {
        public readonly List<SlagPool> Pools = new List<SlagPool>();

        bool hazOn;
        int[][] vatChunks;                // per vat: the chunks holding its cells
        int[] vatX, vatZ;                 // per vat: its centre (the mark)
        bool[] vatSpilled;
        int spills, poolIds;
        bool slagHit;                     // a slag pulse is resolving: a Bulwark's shield neither blocks nor breaks (EX-4)
        /// <summary>EnemyHit's B for a slag pulse (not a mech): the views keep it quiet (no impact click, no flash, no hit marker).</summary>
        public const int SlagHitB = -2;

        /// <summary>True while the enemy stands in a live pool (the view's white-hot feet).</summary>
        public bool InPool(Enemy e)
        {
            if (e == null || !e.Alive) return false;
            foreach (var p in Pools) if (burns(p, e)) return true;
            return false;
        }

        /// <summary>The chimney's fall rect (the stack lies there once it has fallen); default when the district has no stack.</summary>
        public Rect2 ChimneyLane => District.HasTopple ? District.ToppleFall : default;

        /// <summary>True once the stack is going to fall: a charge is planted at its site, or the topple has begun (the view's dashed lane, GF-10). The stack takes no other damage (GDD-D164).</summary>
        public bool ChimneyCracked
        {
            get
            {
                if (!District.HasTopple) return false;
                if (District.ToppleStep >= 0) return true;
                foreach (int id in District.ToppleTriggers) if (District.Chunks[id].State != ChunkState.Standing) return true;
                foreach (var s in Strikes) if (s.State == StrikeSite.Planted) foreach (int id in s.Chunks) if (id >= 0 && District.InTopple(id)) return true;
                return false;
            }
        }

        // ---- setup, in the constructor (after initConvoy), so a support is immune from tick 1

        void initHazards()
        {
            var F = Level.Foundry;
            if (F == null) return;   // the Undercity and the arena: no hazard
            var T = Tune;
            // vats: the chunks holding each vat's VatSize x VatSize x VatH cells over the deck
            var vats = new List<Mark>();
            foreach (var m in Level.Marks) if (m.Kind == MarkKind.Vat) vats.Add(m);
            int vs = Math.Max(1, F.Profile.VatSize), vh = Math.Max(1, F.Profile.VatH);
            vatChunks = new int[vats.Count][]; vatX = new int[vats.Count]; vatZ = new int[vats.Count]; vatSpilled = new bool[vats.Count];
            var g = District.Grid;
            for (int i = 0; i < vats.Count; i++)
            {
                var m = vats[i]; var ids = new List<int>();
                vatX[i] = m.X; vatZ[i] = m.Z;
                for (int y = m.Y + 1; y <= m.Y + vh; y++)
                    for (int z = m.Z - vs / 2; z < m.Z - vs / 2 + vs; z++)
                        for (int x = m.X - vs / 2; x < m.X - vs / 2 + vs; x++)
                        {
                            if (!g.InBounds(x, y, z)) continue;
                            int id = District.ChunkOf[g.Index(x, y, z)];
                            if (id > District.GroundId && !ids.Contains(id)) ids.Add(id);
                        }
                vatChunks[i] = ids.ToArray();
            }
            // the chimney: District runs the topple; the group and its triggers are fixed now (EX-9)
            foreach (var m in Level.Marks)
                if (m.Kind == MarkKind.Chimney)
                {
                    var st = F.Profile.Stack;
                    District.SetTopple(st, F.ChimneyFall, District.SupportChunkAt(st.CX, st.CZ), st.W, T.ChimneyCreak, T.ChimneySwing);
                    break;
                }
            // GDD-D164: every mission support (the gallery's legs, the stack's support, the pump house) and the whole stack fall only to a Sabotage charge
            if (Level.Mission != null)
                foreach (var m in Level.Mission.Marks)
                    if (m.Kind == FoundryMarkKind.Support) { int id = District.SupportChunkAt(m.X, m.Z); if (id > District.GroundId) District.Immune.Add(id); }
            if (District.HasTopple) foreach (int id in District.ToppleGroup) District.Immune.Add(id);
            hazOn = vats.Count > 0 || District.HasTopple;
        }

        // Once a tick, from updateObjective (after the objective, so a charge blown this tick is seen by the chimney next tick, before its creak runs).
        void updateHazards(float dt)
        {
            if (!hazOn) return;
            spillVats();
            updatePools();
        }

        // ---- vats and pools

        // The first landing of any chunk holding a vat spills that vat's one pool. A chunk that landed is Gone with its piece kept (TryLand);
        // one that was shot away (Break) has no piece and spills nothing.
        void spillVats()
        {
            if (vatChunks == null) return;
            for (int i = 0; i < vatChunks.Length; i++)
            {
                if (vatSpilled[i]) continue;
                foreach (int id in vatChunks[i])
                {
                    var c = District.Chunks[id];
                    if (c.State != ChunkState.Gone || c.PieceX == null) continue;
                    vatSpilled[i] = true; spills++;
                    spill(i, c.LastBy);
                    break;
                }
            }
        }

        // GF-1: the slag pours off the rubble toward the garrison. The square sits on the street floor past the rubble edge, inner edge flush with
        // it, searched out to PoolPourR from the vat's cell: first on the side the vat's Strike site posts its guards (pourSide), then the
        // nearest on any side (south, north, west, east on a tie); with no street floor in reach it sits on the rubble top.
        void spill(int vat, int by)
        {
            var T = Tune;
            int S = Math.Max(1, DetMath.ToInt(T.PoolSize + 0.5f)), R = Math.Max(1, DetMath.ToInt(T.PoolPourR + 0.5f));
            int mx = vatX[vat], mz = vatZ[vat], h = S / 2;
            int x0 = mx - h, z0 = mz - h; float y = -1;
            int side = pourSide(mx, mz);
            for (int pass = side < 0 ? 1 : 0; pass < 2 && y < 0; pass++)
                for (int k = 1; k <= R && y < 0; k++)
                    for (int d = 0; d < 4 && y < 0; d++)
                    {
                        if (pass == 0 && d != side) continue;
                        int ax = d == 0 || d == 1 ? mx - h : d == 2 ? mx - k + 1 - S : mx + k;
                        int az = d == 0 ? mz - k + 1 - S : d == 1 ? mz + k : mz - h;
                        if (!streetSquare(ax, az, S)) continue;
                        x0 = ax; z0 = az; y = 1;
                    }
            if (y < 0) y = FloorAt(mx, mz, h, District.Grid.H);   // no street floor in reach: on the rubble top
            var p = new SlagPool { Id = ++poolIds, Vat = vat, By = by, X0 = x0, Z0 = z0, X1 = x0 + S, Z1 = z0 + S, Y = y, Life = Math.Max(1, DetMath.ToInt(T.PoolTime * FixedClock.Hz + 0.5f)) };
            Pools.Add(p);
            Emit(HlEv.PoolStart, p.Id, vat, p.CX, p.Y, p.CZ, p.Life / (float)FixedClock.Hz, Grade.None, S);
        }

        // The side (0 south, 1 north, 2 west, 3 east) of the gallery that faces the guard posts of the Strike site holding the vat: the mean post
        // against the gallery's centre, the larger axis. -1 when no site holds it or it has no posts (any side, nearest first).
        int pourSide(int x, int z)
        {
            var M = Level.Mission;
            if (M == null || M.Strike == null) return -1;
            var gal = Level.Foundry.Profile.Gallery;
            foreach (var site in M.Strike)
            {
                if (x < site.X || x >= site.X + site.W || z < site.Z || z >= site.Z + site.D || site.Posts == null || site.Posts.Length == 0) continue;
                long sx = 0, sz = 0;
                foreach (var p in site.Posts) { sx += 2 * p[0] + 1; sz += 2 * p[2] + 1; }   // twice the post cells' centres, whole numbers
                long n = site.Posts.Length, dx = sx - n * (gal.X0 + gal.X1), dz = sz - n * (gal.Z0 + gal.Z1);   // against twice the centre
                if (dx == 0 && dz == 0) return -1;
                return Math.Abs(dz) >= Math.Abs(dx) ? (dz < 0 ? 0 : 1) : (dx < 0 ? 2 : 3);
            }
            return -1;
        }

        // Every column of the square is street floor: the ground under it and nothing on it, and none under the gallery's deck. The rest of the deck
        // is still falling when the first vat chunk lands, so its footprint counts as rubble already (the pool lies flush past it, GF-1).
        bool streetSquare(int x0, int z0, int s)
        {
            var g = District.Grid; var gal = Level.Foundry.Profile.Gallery;
            if (x0 < gal.X1 && gal.X0 < x0 + s && z0 < gal.Z1 && gal.Z0 < z0 + s) return false;
            for (int z = z0; z < z0 + s; z++)
                for (int x = x0; x < x0 + s; x++)
                    if (!g.InBounds(x, 1, z) || g.Get(x, 0, z) == 0 || g.Get(x, 1, z) != 0) return false;
            return true;
        }

        bool burns(SlagPool p, Enemy e) =>
            e.Alive && !e.Dropping && e.Kind != EnemyKind.Part && e.Host == 0 && p.Contains(e.X, e.Z) && e.Y >= p.Y - 0.5f && e.Y - p.Y <= Tune.PoolReachY;

        bool burns(SlagPool p, Mech m) => !m.Dead && p.Contains(m.X, m.Z) && m.Y >= p.Y - 0.5f && m.Y - p.Y <= Tune.PoolReachY;

        // Every PoolPulse: a ground enemy in a pool takes PoolEnemyDps as a collapse hit (the demolition bonus) credited to the last pilot who hit it,
        // else the vat's dropper (EX-6); a pool never breaks a Bulwark's shield (EX-4). A mech takes PoolMechDps (MechHit B 8) and PoolHeat.
        // Pools walk Mechs only, so the Convoy truck is never hurt; they are not solid and change no nav.
        void updatePools()
        {
            if (Pools.Count == 0) return;
            var T = Tune;
            int pulse = Math.Max(1, DetMath.ToInt(T.PoolPulse * FixedClock.Hz + 0.5f));
            float per = pulse / (float)FixedClock.Hz;
            for (int i = 0; i < Pools.Count; i++)
            {
                var p = Pools[i];
                p.Age++;
                if (p.Age % pulse == 0)
                {
                    for (int k = 0; k < Enemies.Count; k++)
                    {
                        var e = Enemies[k];
                        if (!burns(p, e)) continue;
                        slagHit = true;
                        float flash = e.Flash; int at = Events.Count;
                        hazardHit = p.Convoy;   // EX-1: a crew pour on a boss as any crew hazard
                        hitEnemy(e, T.PoolEnemyDps * per * (p.Convoy ? T.HazPourEnemyMul * (e.Kind == EnemyKind.Boss ? T.HazBossMul : 1f) : 1f), p.Convoy && p.By >= 0 ? p.By : e.LastBy >= 0 ? e.LastBy : p.By, HitKind.Collapse, Grade.None);   // GF-7 (GDD-D206): a crew hazard's pour credits its tripper; a vat pool keeps D165's last hitter
                        hazardHit = false;
                        if (p.Convoy && !e.Alive) poolKill(p.Id);
                        slagHit = false;
                        e.Flash = flash;   // S2: no white flash per pulse (view only, not hashed)
                        for (int q = at; q < Events.Count; q++)   // and its EnemyHit is tagged B -2 (a slag pulse, no pilot's hit marker); the credit stays with LastBy (a crew pour's with its tripper)
                            if (Events[q].Type == HlEv.EnemyHit && Events[q].A == e.Id) { var ev = Events[q]; ev.B = SlagHitB; Events[q] = ev; }
                    }
                    foreach (var m in Mechs)
                    {
                        if (!burns(p, m)) continue;
                        hitMech(m, T.PoolMechDps * per, 8, m.X, m.Y, m.Z);
                        if (!m.Dead) addHeat(m, T.PoolHeat * per);
                    }
                }
                if (p.Age >= p.Life)
                {
                    Emit(HlEv.PoolEnd, p.Id, p.Vat, p.CX, p.Y, p.CZ);
                    Pools.RemoveAt(i--);
                }
            }
        }

        // ---- dev entry points (the console's `hazard` command, solo only)

        /// <summary>Dev: spill a pool PoolSize square centred 10 m ahead of the mech, on the floor there (nobody's credit). Never null.</summary>
        public SlagPool DevPool(Mech m)
        {
            Forward(m.Aim, out float fx, out float fz);
            int S = Math.Max(1, DetMath.ToInt(Tune.PoolSize + 0.5f));
            int x0 = DetMath.ToInt((float)Math.Floor(m.X + fx * 10f)) - S / 2, z0 = DetMath.ToInt((float)Math.Floor(m.Z + fz * 10f)) - S / 2;
            return DevPoolAt(x0, z0, FloorAt(x0 + S * 0.5f, z0 + S * 0.5f, S * 0.5f, m.Y + 2f));
        }

        /// <summary>Dev and tests: a pool with its south-west corner at (x0, z0) on floor y, nobody's credit.</summary>
        public SlagPool DevPoolAt(int x0, int z0, float y)
        {
            int S = Math.Max(1, DetMath.ToInt(Tune.PoolSize + 0.5f));
            var p = new SlagPool { Id = ++poolIds, Vat = -1, By = -1, X0 = x0, Z0 = z0, X1 = x0 + S, Z1 = z0 + S, Y = y, Life = Math.Max(1, DetMath.ToInt(Tune.PoolTime * FixedClock.Hz + 0.5f)) };
            Pools.Add(p); hazOn = true; spills++;
            Emit(HlEv.PoolStart, p.Id, -1, p.CX, p.Y, p.CZ, p.Life / (float)FixedClock.Hz, Grade.None, S);
            return p;
        }

        /// <summary>GDD-D195 (2): a Convoy pour hazard's pool over the record's rect on its floor, credited to the pilot who tripped it, burning `seconds`. Vat -1 (no vat).</summary>
        internal SlagPool PourAt(HazardRect a, int by, float seconds)
        {
            var p = new SlagPool { Id = ++poolIds, Vat = -1, By = by, Convoy = true, X0 = a.X0, Z0 = a.Z0, X1 = a.X1, Z1 = a.Z1, Y = a.Y, Life = Math.Max(1, DetMath.ToInt(seconds * FixedClock.Hz + 0.5f)) };
            Pools.Add(p); hazOn = true; spills++;
            Emit(HlEv.PoolStart, p.Id, -1, p.CX, p.Y, p.CZ, p.Life / (float)FixedClock.Hz, Grade.None, Math.Max(a.X1 - a.X0, a.Z1 - a.Z0));
            return p;
        }

        /// <summary>Dev: bring the gallery's legs (site 1's supports) down as a Sabotage charge would, credited to the given pilot (no pay). Returns how many let go.</summary>
        public int DevBreakGallery(int by = -1)
        {
            if (Level.Mission == null) return 0;
            var legs = new List<Chunk>();
            foreach (var m in Level.Mission.Marks)
            {
                if (m.Kind != FoundryMarkKind.Support || m.Ref != 0) continue;
                int id = District.SupportChunkAt(m.X, m.Z);
                if (id > District.GroundId) legs.Add(District.Chunks[id]);
            }
            return District.Collapse(legs, by, true);
        }

        /// <summary>Dev: start the chimney's topple by bringing its support down as a Sabotage charge would. False when there is no stack or it has begun.</summary>
        public bool DevTopple(int by = -1)
        {
            if (!District.HasTopple || District.ToppleStep >= 0 || District.ToppleTriggers.Count == 0) return false;
            return District.Collapse(new List<Chunk> { District.Chunks[District.ToppleTriggers[0]] }, by, true) > 0;
        }

        /// <summary>Dev: the vats (centre, spilled), for the `hazard` listing.</summary>
        public int VatCount => vatX == null ? 0 : vatX.Length;
        public bool VatSpilled(int i) => vatSpilled != null && i >= 0 && i < vatSpilled.Length && vatSpilled[i];
        public int VatX(int i) => vatX[i];
        public int VatZ(int i) => vatZ[i];

        // A tagged block only while a pool lives or a vat has spilled: an untouched raid hashes as before.
        void HashHazards(ref StateHasher h)
        {
            if (spills > 0 || Pools.Count > 0)
            {
                h.U(0x51A6); h.U((ulong)spills); h.U((ulong)poolIds); h.U((ulong)Pools.Count);
                if (vatSpilled != null) foreach (bool b in vatSpilled) h.B(b);
                foreach (var p in Pools) { h.U((ulong)p.Id); h.U((ulong)(p.Vat + 1)); h.U((ulong)(p.By + 1)); h.U((ulong)(uint)p.X0); h.U((ulong)(uint)p.Z0); h.U((ulong)(uint)p.X1); h.U((ulong)(uint)p.Z1); h.F(p.Y); h.U((ulong)p.Age); h.U((ulong)p.Life); }
            }
        }
    }
}
