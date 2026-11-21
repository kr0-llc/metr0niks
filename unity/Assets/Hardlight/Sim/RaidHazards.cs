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
        public int X0, Z0, X1, Z1;                  // the square, whole metres, X1 and Z1 exclusive
        public float Y;                             // its floor
        public int Age, Life;                       // ticks since the spill; ticks it burns (PoolTime)
        public float Left => Math.Max(0, Life - Age) / (float)FixedClock.Hz;   // seconds left
        public float CX => (X0 + X1) * 0.5f;
        public float CZ => (Z0 + Z1) * 0.5f;
        public bool Contains(float x, float z) => x >= X0 && x < X1 && z >= Z0 && z < Z1;
    }

    /// <summary>A steam vent (GDD-D131): its group and its phase, worked out from the raid clock every tick (stateless: vents hash nothing).</summary>
    public sealed class SteamVent
    {
        public int Id, Group;
        public float X, Y, Z;                       // its base
        public int Phase = -1;                      // 0 calm, 1 cue, 2 jet (-1 before the first tick)
        public float Left;                          // seconds left of the phase
        public bool Jetting => Phase == 2;
    }

    // The Foundry Belt's hazards (GDD-D131, build plan slice 8): slag vats that spill a pool where they land, the chimney stack that
    // topples along its fall rect (District runs it; this file sets it up), steam vents that hide a mech while they jet, and, in a Convoy,
    // the gallery's legs that stand (EX-8). Everything is read from the marks FoundryGen already makes (Vat, Vent, Chimney, the mission's
    // Support marks) and from RaidLevel.Foundry (ChimneyFall, Profile.Stack); a district without them (the Undercity) has no hazard,
    // no event and no hash term. No random draw, no trig.
    public sealed partial class Raid
    {
        public readonly List<SlagPool> Pools = new List<SlagPool>();
        public readonly List<SteamVent> Vents = new List<SteamVent>();

        bool hazInit, hazOn;
        int[][] vatChunks;                // per vat: the chunks holding its cells
        int[] vatX, vatZ;                 // per vat: its centre (the mark)
        bool[] vatSpilled;
        int spills, poolIds;
        int ventGroups;
        int ventShift;                    // a dev shift of every vent's clock, in ticks (hashed only when set)
        bool[] steamNow = new bool[0], steamWas = new bool[0];   // per mech, this tick (derived from positions and the clock, not hashed)
        bool slagHit;                     // a slag pulse is resolving: a Bulwark's shield neither blocks nor breaks (EX-4)

        /// <summary>True while the mech stands in a jetting vent's steam (VentJetR across, under VentJetH): hidden from guards beyond SteamSeeR and from snipers.</summary>
        public bool InSteam(Mech m) => m != null && m.Idx >= 0 && m.Idx < steamNow.Length && steamNow[m.Idx];

        /// <summary>True while the enemy stands in a live pool (the view's white-hot feet).</summary>
        public bool InPool(Enemy e)
        {
            if (e == null || !e.Alive) return false;
            foreach (var p in Pools) if (burns(p, e)) return true;
            return false;
        }

        /// <summary>The chimney's fall rect (the stack lies there once it has fallen); default when the district has no stack.</summary>
        public Rect2 ChimneyLane => District.HasTopple ? District.ToppleFall : default;

        /// <summary>True once the stack is going to fall: a trigger chunk is damaged or gone, or a charge is planted at its site (the view's dashed lane, GF-10).</summary>
        public bool ChimneyCracked
        {
            get
            {
                if (!District.HasTopple) return false;
                if (District.ToppleStep >= 0) return true;
                foreach (int id in District.ToppleTriggers) { var c = District.Chunks[id]; if (c.State != ChunkState.Standing || c.Hp < c.MaxHp) return true; }
                foreach (var s in Strikes) if (s.State == StrikeSite.Planted) foreach (int id in s.Chunks) if (id >= 0 && District.InTopple(id)) return true;
                return false;
            }
        }

        // ---- setup, on the first tick

        void initHazards()
        {
            hazInit = true;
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
                    District.SetTopple(st, F.ChimneyFall, District.SupportChunkAt(st.CX, st.CZ), T.CollapseR, st.W, T.ChimneyCreak, T.ChimneySwing);
                    break;
                }
            // vents: single-link groups within VentGroupR, in mark order (GF-11, EX-3)
            foreach (var m in Level.Marks)
                if (m.Kind == MarkKind.Vent) Vents.Add(new SteamVent { Id = Vents.Count, Group = -1, X = m.X + 0.5f, Y = m.Y + 1, Z = m.Z + 0.5f });
            var root = new int[Vents.Count];
            for (int i = 0; i < root.Length; i++) root[i] = i;
            int Find(int a) { while (root[a] != a) a = root[a] = root[root[a]]; return a; }
            for (int i = 0; i < Vents.Count; i++)
                for (int j = 0; j < i; j++)
                    if (Dist2(Vents[i].X, Vents[i].Z, Vents[j].X, Vents[j].Z) <= T.VentGroupR * T.VentGroupR) { int a = Find(i), b = Find(j); if (a != b) root[Math.Max(a, b)] = Math.Min(a, b); }
            var groupOf = new Dictionary<int, int>();
            foreach (var v in Vents) { int r = Find(v.Id); if (!groupOf.TryGetValue(r, out int gi)) groupOf[r] = gi = groupOf.Count; v.Group = gi; }
            ventGroups = groupOf.Count;
            // the Convoy: the gallery's legs stand (EX-8)
            if (Spec.Kind == RaidKind.Convoy && Level.Mission != null)
                foreach (var m in Level.Mission.Marks)
                    if (m.Kind == FoundryMarkKind.Support && m.Ref == 0) { int id = District.SupportChunkAt(m.X, m.Z); if (id > District.GroundId) District.Immune.Add(id); }
            steamNow = new bool[Mechs.Count]; steamWas = new bool[Mechs.Count];
            hazOn = vats.Count > 0 || Vents.Count > 0 || District.HasTopple;
        }

        // Once a tick, from updateObjective (after the objective, so a charge blown this tick is seen by the chimney next tick, before its creak runs).
        void updateHazards(float dt)
        {
            if (!hazInit) initHazards();
            if (!hazOn) return;
            spillVats();
            updatePools();
            updateVents(dt);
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

        // GF-1: the slag pours off the rubble. The square sits on the nearest street floor past the rubble edge from the vat's (x, z), inner edge flush
        // with it, searched out to PoolPourR (south, north, west, east on a tie); with no street floor in reach it sits on the rubble top.
        void spill(int vat, int by)
        {
            var T = Tune;
            int S = Math.Max(1, DetMath.ToInt(T.PoolSize + 0.5f)), R = Math.Max(1, DetMath.ToInt(T.PoolPourR + 0.5f));
            int mx = vatX[vat], mz = vatZ[vat], h = S / 2;
            int x0 = mx - h, z0 = mz - h; float y = -1;
            for (int k = 1; k <= R && y < 0; k++)
                for (int d = 0; d < 4 && y < 0; d++)
                {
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

        // Every column of the square is street floor: the ground under it and nothing on it.
        bool streetSquare(int x0, int z0, int s)
        {
            var g = District.Grid;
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
                        hitEnemy(e, T.PoolEnemyDps * per, e.LastBy >= 0 ? e.LastBy : p.By, HitKind.Collapse, Grade.None);
                        slagHit = false;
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

        // ---- steam vents

        int ventTicks(float s) => Math.Max(0, DetMath.ToInt(s * FixedClock.Hz + 0.5f));

        // Each vent cycles calm, cue, jet off the raid clock (VentCalm, VentCue, VentJet); group g runs g x cycle / groups ahead. A mech in a jet is in
        // steam for the whole jet, and sheds VentCool heat a second there, not scaled by the Furnace draft (EX-7, kr0 q-hazard-vent-draft default).
        void updateVents(float dt)
        {
            if (steamNow.Length != Mechs.Count) { steamNow = new bool[Mechs.Count]; steamWas = new bool[Mechs.Count]; }
            for (int i = 0; i < steamNow.Length; i++) { steamWas[i] = steamNow[i]; steamNow[i] = false; }
            if (Vents.Count == 0) return;
            var T = Tune;
            int calm = ventTicks(T.VentCalm), cue = ventTicks(T.VentCue), jet = ventTicks(T.VentJet), cyc = calm + cue + jet;
            if (cyc <= 0) return;
            foreach (var v in Vents)
            {
                long at = ((long)Tick + ventShift + (long)v.Group * cyc / Math.Max(1, ventGroups)) % cyc;
                if (at < 0) at += cyc;
                int u = (int)at, ph = u < calm ? 0 : u < calm + cue ? 1 : 2, end = ph == 0 ? calm : ph == 1 ? calm + cue : cyc;
                v.Left = (end - u) / (float)FixedClock.Hz;
                if (ph != v.Phase) { v.Phase = ph; Emit(HlEv.VentPhase, v.Id, ph, v.X, v.Y, v.Z, v.Left, Grade.None, T.VentJetR); }
            }
            float r2 = T.VentJetR * T.VentJetR;
            foreach (var m in Mechs)
            {
                if (m.Dead) continue;
                foreach (var v in Vents)
                    if (v.Jetting && Dist2(m.X, m.Z, v.X, v.Z) <= r2 && m.Y >= v.Y - 1f && m.Y < v.Y + T.VentJetH) { steamNow[m.Idx] = true; break; }
                if (steamNow[m.Idx]) m.Heat = Math.Max(0f, m.Heat - T.VentCool * dt);
            }
            for (int i = 0; i < steamNow.Length; i++)
                if (steamNow[i] != steamWas[i]) { var m = Mechs[i]; Emit(HlEv.SteamHide, i, steamNow[i] ? 1 : 0, m.X, m.Y, m.Z); }
        }

        // RaidGarrison's hook (slice 3): steam hides a mech from a guard's eyes, except from a guard within SteamSeeR (kr0 q-hazard-steam-guards default). Gunfire is still heard.
        bool steamHides(Mech m, Enemy guard) => InSteam(m) && Dist2(m.X, m.Z, guard.X, guard.Z) > Tune.SteamSeeR * Tune.SteamSeeR;

        // The snipers' target (EX-2, GF-3): the nearest living mech not in steam, or null when every one is.
        Mech nearestOpen(float x, float z)
        {
            Mech best = null; float bd = float.MaxValue;
            foreach (var q in Mechs)
            {
                if (q.Dead || InSteam(q)) continue;
                float d = Dist2(q.X, q.Z, x, z);
                if (d < bd) { bd = d; best = q; }
            }
            return best;
        }

        // The mech a winding laser is on: the living mech nearest its aim point (the laser follows its mech until the lock).
        Mech laserMech(Enemy b)
        {
            Mech best = null; float bd = float.MaxValue;
            foreach (var q in Mechs)
            {
                if (q.Dead) continue;
                float d = Dist2(q.X, q.Z, b.Ax, b.Az);
                if (d < bd) { bd = d; best = q; }
            }
            return best;
        }

        // ---- dev entry points (the console's `hazard` command, solo only)

        /// <summary>Dev: spill a pool PoolSize square centred 10 m ahead of the mech, on the floor there (nobody's credit). Null with no hazards on this district.</summary>
        public SlagPool DevPool(Mech m)
        {
            if (!hazInit) initHazards();
            Forward(m.Aim, out float fx, out float fz);
            int S = Math.Max(1, DetMath.ToInt(Tune.PoolSize + 0.5f));
            int x0 = DetMath.ToInt((float)Math.Floor(m.X + fx * 10f)) - S / 2, z0 = DetMath.ToInt((float)Math.Floor(m.Z + fz * 10f)) - S / 2;
            return DevPoolAt(x0, z0, FloorAt(x0 + S * 0.5f, z0 + S * 0.5f, S * 0.5f, m.Y + 2f));
        }

        /// <summary>Dev and tests: a pool with its south-west corner at (x0, z0) on floor y, nobody's credit.</summary>
        public SlagPool DevPoolAt(int x0, int z0, float y)
        {
            if (!hazInit) initHazards();
            int S = Math.Max(1, DetMath.ToInt(Tune.PoolSize + 0.5f));
            var p = new SlagPool { Id = ++poolIds, Vat = -1, By = -1, X0 = x0, Z0 = z0, X1 = x0 + S, Z1 = z0 + S, Y = y, Life = Math.Max(1, DetMath.ToInt(Tune.PoolTime * FixedClock.Hz + 0.5f)) };
            Pools.Add(p); hazOn = true; spills++;
            Emit(HlEv.PoolStart, p.Id, -1, p.CX, p.Y, p.CZ, p.Life / (float)FixedClock.Hz, Grade.None, S);
            return p;
        }

        /// <summary>Dev: break the gallery's legs (site 1's supports) as the given pilot's shots would. Returns how many broke.</summary>
        public int DevBreakGallery(int by = -1)
        {
            if (Level.Mission == null) return 0;
            int n = 0;
            foreach (var m in Level.Mission.Marks)
            {
                if (m.Kind != FoundryMarkKind.Support || m.Ref != 0) continue;
                int id = District.SupportChunkAt(m.X, m.Z);
                if (id <= District.GroundId) continue;
                var c = District.Chunks[id];
                if (c.State != ChunkState.Standing || c.Cells.Count == 0) continue;
                int i = c.Cells[0], g = District.Grid.W;
                if (District.Damage(i % g, i / (g * District.Grid.D), (i / g) % District.Grid.D, c.Hp + 1f, by)) n++;
            }
            return n;
        }

        /// <summary>Dev: start the chimney's topple by breaking its support chunk. False when there is no stack or it has begun.</summary>
        public bool DevTopple(int by = -1)
        {
            if (!hazInit) initHazards();
            if (!District.HasTopple || District.ToppleStep >= 0 || District.ToppleTriggers.Count == 0) return false;
            var c = District.Chunks[District.ToppleTriggers[0]];
            if (c.State != ChunkState.Standing || c.Cells.Count == 0) return false;
            int i = c.Cells[0], g = District.Grid.W;
            return District.Damage(i % g, i / (g * District.Grid.D), (i / g) % District.Grid.D, c.Hp + 1f, by);
        }

        /// <summary>Dev: shift every vent's clock so group 0 starts the phase now (0 calm, 1 cue, 2 jet); the groups keep their offsets. Hashed from then on.</summary>
        public void DevVentPhase(int phase)
        {
            var T = Tune;
            int calm = ventTicks(T.VentCalm), cue = ventTicks(T.VentCue), jet = ventTicks(T.VentJet), cyc = calm + cue + jet;
            if (cyc <= 0) return;
            int start = phase <= 0 ? 0 : phase == 1 ? calm : calm + cue;
            // at the next tick, (Tick + 1 + shift) mod cyc == start
            ventShift = (int)((((long)start - (Tick + 1)) % cyc + cyc) % cyc);
            if (ventShift == 0) ventShift = cyc;   // a shift of a whole cycle is the same clock, but marks the raid as shifted
        }

        /// <summary>Dev: the vats (centre, spilled), for the `hazard` listing.</summary>
        public int VatCount => vatX == null ? 0 : vatX.Length;
        public bool VatSpilled(int i) => vatSpilled != null && i >= 0 && i < vatSpilled.Length && vatSpilled[i];
        public int VatX(int i) => vatX[i];
        public int VatZ(int i) => vatZ[i];

        // A tagged block only while a pool lives, a vat has spilled or the vents were shifted: an untouched raid hashes as before.
        void HashHazards(ref StateHasher h)
        {
            if (spills > 0 || Pools.Count > 0)
            {
                h.U(0x51A6); h.U((ulong)spills); h.U((ulong)poolIds); h.U((ulong)Pools.Count);
                if (vatSpilled != null) foreach (bool b in vatSpilled) h.B(b);
                foreach (var p in Pools) { h.U((ulong)p.Id); h.U((ulong)(p.Vat + 1)); h.U((ulong)(p.By + 1)); h.U((ulong)(uint)p.X0); h.U((ulong)(uint)p.Z0); h.U((ulong)(uint)p.X1); h.U((ulong)(uint)p.Z1); h.F(p.Y); h.U((ulong)p.Age); h.U((ulong)p.Life); }
            }
            if (ventShift != 0) { h.U(0x7E47); h.U((ulong)ventShift); }
        }
    }
}
