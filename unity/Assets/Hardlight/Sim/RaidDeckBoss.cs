using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // GDD-D134 (Accepted 2026-11-18), with GDD-D133's switch on (WaveTable.DeckJuggernaut): the Juggernaut drops first on wave 3, in place of the
    // Elite, onto the overpass deck. It holds its span; DeckSmashFirst after it lands at the earliest, when a living mech comes within DeckSmashNear
    // or DeckSmashBy after it lands, it rears up (DeckSmashTell, EState.Smash with Span set), the fists come down (the ground smash's blow to mechs on
    // the deck) and its span breaks loose (District.Drop: the creak, then the usual fall and landing, which crush what is under it). It rides the
    // span down untouched, lands on the rubble with the stomp, its core opens DeckCore, and it fights on the street as the Juggernaut does, eased
    // (DeckEase, DeckBw, two phases). A stagger or a Blackout in the tell only delays the smash: it rears up again once it recovers.
    // kr0 2026-11-18 ("more terrifying"): the fallen span burns (HlRoster.Wreck*) and it leaps at a mech DeckLeapFirst after the landing; from phase 2 the quake ring.
    // No deck it may land on: it lands on the street in band 3 and opens with a ground smash no sooner than DeckStreetSmashFirst (RaidRoster.landRoster).
    // Every pick is in a fixed order with no random draw, so co-op machines drop the same span on the same tick.
    public sealed partial class Raid
    {
        public const byte DeckHold = 1, DeckTell = 2, DeckRide = 3, DeckOpen = 4, DeckLanded = 5;    // Enemy.DeckStep (0: on the street; DeckOpen: the fallback, on the street with its opening ground smash still to come)

        readonly List<int> deckCands = new List<int>();
        readonly Nav.Field deckField = new Nav.Field();
        readonly List<int> deckGoals = new List<int>(1);
        readonly List<int> deckCells = new List<int>(), deckPut = new List<int>();
        readonly List<byte> deckWas = new List<byte>();

        // Queue code 6 on a deck wave: the span it lands on, or the street when there is none.
        void spawnDeckBoss()
        {
            Enemy e;
            var s = pickDeckSpan(out float x, out float z, out float floor);
            if (s != null)
            {
                e = dropIn(EnemyKind.Boss, false, x, z, floor);
                e.Span = s.Id; e.DeckStep = DeckHold; e.State = EState.Recover;   // not Hunt: no straggler recall or unstick while it holds its span
            }
            else
            {
                int n = pickDeckStreet();
                if (n < 0) return;
                e = dropIn(EnemyKind.Boss, false, Nav.NX[n], Nav.NZ[n], Nav.NY[n]);
                e.DeckStep = DeckOpen;   // RaidBoss.bossAI: its first action is the ground smash, pillar in reach or not
            }
            e.Deck3 = true;
            e.Hp *= HlRoster.DeckEase; e.MaxHp = e.Hp;   // 450, 810, 1071, 1224, 1377 on levels 1 to 5 (BossHp 1500, kr0 2026-11-18)
        }

        /// <summary>GDD-D134: the span the wave-3 Juggernaut lands on: a standing deck span in band 3 whose two end caps stand and that can fall (not a relay spot, a shell or an immune span: Undercity S1), with a landing point
        /// (the body fits, it stands on that span) at least DeckMechClear from every living mech, and whose fall keeps the walk from the insertion to
        /// the uplink. The nearest such span to wave 3's anchor (DeckAnchor) on the floor plan, ties by the lower span id. Null: none (the fallback).</summary>
        internal Chunk pickDeckSpan(out float lx, out float lz, out float lf)
        {
            lx = lz = lf = 0;
            int band = BandOf(Row);
            deckCands.Clear();
            foreach (var c in District.Chunks)
            {
                if (c == null || c.Kind != ChunkKind.Span || c.State != ChunkState.Standing || c.Cells.Count == 0 || c.Holds.Count != 2) continue;
                if (District.Standing(c.Id) || (District.Immune.Count > 0 && District.Immune.Contains(c.Id))) continue;   // Undercity S1 (2026-12-01): a span over a relay spot (or an immune support) cannot be shot out or smashed down, so it is never the boss's perch
                bool caps = true;
                foreach (int h in c.Holds) if (District.Chunks[h].State != ChunkState.Standing) caps = false;
                if (!caps || !SpanInBand(c, band)) continue;
                deckCands.Add(c.Id);
            }
            if (deckCands.Count == 0) return null;
            DeckAnchor(out float ax, out float az);
            bool walkBefore = false, walkKnown = false;
            Chunk found = null;
            while (deckCands.Count > 0 && found == null)
            {
                int bi = NearestSpan(District.Chunks, deckCands, ax, az);
                var s = District.Chunks[deckCands[bi]]; deckCands.RemoveAt(bi);
                if (!DeckLanding(s, out float x, out float z, out float f)) continue;
                if (!walkKnown) { walkBefore = WalkInsertionToUplink(); walkKnown = true; }
                if (walkBefore && !(DeckWalkCheck != null ? DeckWalkCheck(s) : SpanFallKeepsWalk(s))) continue;   // no walk to begin with: nothing to keep
                found = s; lx = x; lz = z; lf = f;
            }
            // The walk check rebaked the nav in each tested span's box twice. Nav.Rebake frees and pops node ids through a stack, so ids inside those
            // boxes may come back permuted: deterministic (the same order on every machine), and every flow field is rebuilt here, but any node id
            // stored across this call (BossLandNode, w5Anchor, a walker's goal) in such a box would point elsewhere. None is live when wave 3's boss drops.
            if (walkKnown) { RefreshFlow(); bossFlowTick = -1; eliteFlowTick = -1; }
            return found;
        }

        // Tests only (never set by the game, not hashed): stands in for SpanFallKeepsWalk, so a test can mark a span whose fall would cut the walk.
        internal Func<Chunk, bool> DeckWalkCheck;

        /// <summary>The index in `ids` of the span nearest (ax, az) on the floor plan; on a tie the lower span id, whatever the list order.</summary>
        internal static int NearestSpan(List<Chunk> chunks, List<int> ids, float ax, float az)
        {
            int bi = -1; float bd = float.MaxValue;
            for (int i = 0; i < ids.Count; i++)
            {
                var c = chunks[ids[i]];
                float d = Dist2(c.CentreX, c.CentreZ, ax, az);
                if (bi < 0 || d < bd || (d == bd && ids[i] < ids[bi])) { bd = d; bi = i; }
            }
            return bi;
        }

        // Band 3 is the deck (Raid.InBand): a span whose centre lies in the band's x range and whose top reaches the deck.
        internal bool SpanInBand(Chunk c, int band)
        {
            var lv = Level;
            if (band != 3) return false;
            return c.CentreX >= lv.DeckX - 2 && c.CentreX < lv.AvB + 10 && c.MaxY + 1 >= RaidGen.DeckY;
        }

        /// <summary>Where wave 3 lands, with no random draw: the band's nav node nearest the mechs along the walkers' flow field (ties by the lower
        /// node), the near edge a wave comes in at (nearestShare). With no reachable band node, the first living mech.</summary>
        internal void DeckAnchor(out float ax, out float az)
        {
            int best = -1, band = BandOf(Row); float bd = float.MaxValue;
            for (int n = 0; n < Nav.Count; n++)
            {
                if (!Nav.Alive[n] || !InBand(band, n)) continue;
                float d = Nav.PathMetres(Flow, n);
                if (d < bd) { bd = d; best = n; }
            }
            if (best >= 0) { ax = Nav.NX[best]; az = Nav.NZ[best]; return; }
            var p = nearestPlayer(0, 0);
            ax = p != null ? p.X : 0; az = p != null ? p.Z : 0;
        }

        // A point on the span for the body: from its centre outward along its long axis, a whole-metre cell centre whose floor (the highest under the
        // footprint) is this span, with the body's full height clear, at least DeckMechClear from every living mech.
        bool DeckLanding(Chunk s, out float x, out float z, out float f)
        {
            x = z = f = 0;
            bool alongX = s.MaxX - s.MinX >= s.MaxZ - s.MinZ;
            float cx = (float)Math.Floor(s.CentreX) + 0.5f, cz = (float)Math.Floor(s.CentreZ) + 0.5f;
            int half = (alongX ? s.MaxX - s.MinX : s.MaxZ - s.MinZ) / 2;
            float clear2 = HlRoster.DeckMechClear * HlRoster.DeckMechClear;
            for (int k = 0; k <= half; k++)
                for (int side = 0; side < (k == 0 ? 1 : 2); side++)
                {
                    int off = side == 0 ? k : -k;
                    float px = alongX ? cx + off : cx, pz = alongX ? cz : cz + off;
                    float fl = FloorAt(px, pz, HlRoster.BossRadius, District.Grid.H);
                    if (!footprintOn(s, px, pz, (int)fl - 1)) continue;
                    if (Blocked(px, pz, fl, HlRoster.BossRadius, Move.BossHeight)) continue;
                    bool near = false;
                    foreach (var q in Mechs) if (!q.Dead && Dist2(q.X, q.Z, px, pz) < clear2) { near = true; break; }
                    if (near) continue;
                    x = px; z = pz; f = fl; return true;
                }
            return false;
        }

        // Review round 1, nit 10: every whole-metre cell under the body's footprint (cell centre within BossRadius) has this span at the floor's
        // layer, so the body overlaps no end cap or neighbouring span and rides down clear of standing voxels.
        bool footprintOn(Chunk s, float px, float pz, int y)
        {
            float r = HlRoster.BossRadius, r2 = r * r;
            int x0 = (int)Math.Floor(px - r), x1 = (int)Math.Floor(px + r), z0 = (int)Math.Floor(pz - r), z1 = (int)Math.Floor(pz + r);
            for (int ix = x0; ix <= x1; ix++)
                for (int iz = z0; iz <= z1; iz++)
                {
                    if (Dist2(ix + 0.5f, iz + 0.5f, px, pz) > r2) continue;
                    if (District.ChunkAtCell(ix, y, iz) != s) return false;
                }
            return true;
        }

        // True when a walk (the nav, as the walkers use it) leads from the insertion to the uplink terminal. With no node at either end: true (nothing to keep).
        internal bool WalkInsertionToUplink()
        {
            var ins = Level.Route[0];
            int a = Nav.NodeAt(ins[0], ins[1], ins[2]), t = Nav.NodeAt(ExtractX, ExtractY, ExtractZ);
            if (a < 0 || t < 0) return true;
            deckGoals.Clear(); deckGoals.Add(t);
            Nav.Flow(deckField, deckGoals);
            return Nav.PathMetres(deckField, a) < float.MaxValue;
        }

        /// <summary>GDD-D134: "A span is never picked if its fall would cut the walk from the insertion to the uplink." The span's voxels are lifted out
        /// of the grid and its rubble put where the collapse rules would land it (DeckDropDepth), the nav around it is rebaked and the walk tested,
        /// then the grid is put back as it was and rebaked again. The grid's view flags (Dirty) and the chunk map are never touched.</summary>
        internal bool SpanFallKeepsWalk(Chunk s)
        {
            var g = District.Grid;
            int land = DeckDropDepth(s);
            deckCells.Clear(); deckWas.Clear(); deckPut.Clear();
            foreach (int i in s.Cells) { deckCells.Add(i); deckWas.Add(g.Cells[i]); }
            foreach (int i in deckCells) g.Cells[i] = 0;
            foreach (int i in deckCells)
            {
                int x = i % g.W, z = (i / g.W) % g.D, y = i / (g.W * g.D) - land;
                if (!g.InBounds(x, y, z)) continue;
                int j = g.Index(x, y, z);
                if (g.Cells[j] != 0) continue;
                g.Cells[j] = Ink.Stone; deckPut.Add(j);
            }
            int x0 = s.MinX - 4, z0 = s.MinZ - 4, x1 = s.MaxX + 4, z1 = s.MaxZ + 4;
            Nav.Rebake(x0, z0, x1, z1);
            bool ok = WalkInsertionToUplink();
            foreach (int j in deckPut) g.Cells[j] = 0;
            for (int k = 0; k < deckCells.Count; k++) g.Cells[deckCells[k]] = deckWas[k];
            Nav.Rebake(x0, z0, x1, z1);
            return ok;
        }

        // How far the span would drop: District.TryLand's rule (the first whole metre where a voxel would sit on something solid; a span shears
        // through cap beams and pillars), with the span's own voxels taken as gone. Fallen cap and pillar rubble is not known here and counts as solid.
        internal int DeckDropDepth(Chunk s)
        {
            var g = District.Grid;
            for (int d = 0; d < g.H; d++)
                foreach (int i in s.Cells)
                {
                    int x = i % g.W, z = (i / g.W) % g.D, y = i / (g.W * g.D) - d - 1;
                    if (y < 0) return d;
                    int j = g.Index(x, y, z);
                    if (g.Cells[j] == 0) continue;
                    int o = District.ChunkOf[j];
                    if (o == s.Id) continue;
                    var oc = District.Chunks[o];
                    if (oc.Kind == ChunkKind.Cap || oc.Kind == ChunkKind.Pillar) continue;
                    return d;
                }
            return 0;
        }

        // The fallback (no span it may land on): the band's street, under and beside the deck (x in band 3's range, below the deck top), a node the body
        // fits with a route to a mech, outside the zone; the nearest to wave 3's anchor, ties by the lower node. None: the boss's usual pick.
        int pickDeckStreet()
        {
            var lv = Level;
            DeckAnchor(out float ax, out float az);
            int best = -1; float bd = float.MaxValue;
            for (int n = 0; n < Nav.Count; n++)
            {
                if (!Nav.Alive[n] || nearZone(n)) continue;
                int x = Nav.NX[n];
                if (x < lv.DeckX - 2 || x >= lv.AvB + 10 || Nav.NY[n] >= RaidGen.DeckY) continue;
                float d = Dist2(x, Nav.NZ[n], ax, az);
                if (d >= bd) continue;
                if (Blocked(x, Nav.NZ[n], Nav.NY[n], HlRoster.BossRadius, Move.BossHeight) || !BossRouteOk(n)) continue;
                bd = d; best = n;
            }
            return best >= 0 ? best : pickBossSpawn();
        }

        Chunk deckSpan(Enemy b) => b.Span >= 0 && b.Span < District.Chunks.Count ? District.Chunks[b.Span] : null;

        bool mechWithin(Enemy b, float r)
        {
            foreach (var q in Mechs) if (!q.Dead && Dist2(q.X, q.Z, b.X, b.Z) <= r * r) return true;
            return false;
        }

        // Holding the span and the tell (called first thing in bossAI while DeckStep is set). True: this tick is handled.
        bool deckAI(Enemy b, float dt)
        {
            var s = deckSpan(b);
            if (b.DeckStep == DeckHold)
            {
                if (s == null || s.State == ChunkState.Gone) { loseDeck(b); return true; }           // its span was shot out from under it: it just falls
                if (s.State != ChunkState.Standing) { startRide(b, s); return true; }                 // its span went from under it (a cap broke): it rides it down
                b.Vx = 0; b.Vz = 0;   // DeckT runs in RaidEnemies.updateBot, in real time
                var p = nearestPlayer(b.X, b.Z);
                if (p != null) b.Head = AngTo(b.Head, DetMath.Atan2(p.X - b.X, p.Z - b.Z), HlRoster.BossTurn, dt);
                Fall(b, dt);
                if (b.DeckT >= HlRoster.DeckSmashFirst && (b.DeckT >= HlRoster.DeckSmashBy || mechWithin(b, HlRoster.DeckSmashNear))) startDeckTell(b, s);
                return true;
            }
            if (b.DeckStep == DeckTell)
            {
                if (s == null || s.State == ChunkState.Gone) { loseDeck(b); return true; }
                if (s.State != ChunkState.Standing) { startRide(b, s); return true; }
                if (b.State != EState.Smash) { startDeckTell(b, s); return true; }   // a Perfect stagger or a Blackout knocked the tell down: it rears up again
                b.Vx = 0; b.Vz = 0; Fall(b, dt);
                var p = nearestPlayer(b.X, b.Z);
                if (p != null) b.Head = AngTo(b.Head, DetMath.Atan2(p.X - b.X, p.Z - b.Z), HlRoster.BossTurn, dt);   // the fists come down toward the nearest mech
                if ((b.T -= dt) <= 0) doDeckSmash(b, s);
                return true;
            }
            if (b.DeckStep == DeckRide) { deckRide(b); return true; }
            return false;
        }

        void startDeckTell(Enemy b, Chunk s)
        {
            b.DeckStep = DeckTell; b.State = EState.Smash; b.T = HlRoster.DeckSmashTell; b.Vx = 0; b.Vz = 0;
            b.Ax = s.CentreX; b.Ay = s.CentreY; b.Az = s.CentreZ;
            Emit(HlEv.DeckSmashTell, b.Id, s.Id, s.CentreX, s.CentreY, s.CentreZ, HlRoster.DeckSmashTell);
        }

        // The fists come down: the ground smash's blow (SmashDmg within SmashR of the impact, SmashAhead in front of it, as GDD-D119's) to the mechs
        // on the deck, and the span breaks loose. No shockwave and no chunk damage: the span itself is what goes.
        void doDeckSmash(Enemy b, Chunk s)
        {
            Forward(b.Head, out float fx, out float fz);
            float x = b.X + fx * HlRoster.SmashAhead, z = b.Z + fz * HlRoster.SmashAhead;
            int hit = 0;
            for (int i = 0; i < Mechs.Count; i++)
            {
                var q = Mechs[i];
                if (q.Dead || Math.Abs(q.Y - b.Y) > 6f || Dist2(q.X, q.Z, x, z) > HlRoster.SmashR * HlRoster.SmashR) continue;
                hitMech(q, HlRoster.SmashDmg * b.DmgMul, 1, q.X, q.Y, q.Z); hit++;
            }
            District.Drop(s);
            Emit(HlEv.DeckSmash, b.Id, s.Id, x, b.Y, z, hit);
            startRide(b, s);
        }

        void startRide(Enemy b, Chunk s)
        {
            bool falling = s != null && s.State == ChunkState.Falling;
            b.DeckStep = DeckRide; b.State = EState.Recover; b.T = falling ? 1f : 0f; b.Vx = 0; b.Vz = 0; b.Vy = 0;   // T > 0: it has dropped with the span
            b.Ay = b.Y + (falling ? s.Drop : 0f);   // its feet as if the span had not dropped yet: it rides at Ay - Drop
        }

        // Review round 1, item 4: the span was broken out (Gone without a fall) under the holding, rearing or creak-riding boss. No ride, no stomp,
        // no free core: it is a street boss from here and gravity (Fall, in Recover then Hunt) brings it down where it stands.
        void loseDeck(Enemy b)
        {
            b.DeckStep = 0; b.Span = -1; b.State = EState.Recover; b.T = HlRoster.BossRecover; b.Vx = 0; b.Vz = 0; b.Vy = 0;
        }

        // Riding (RaidEnemies.updateBot runs it before the stagger and Blackout returns): it stands on the creaking span, drops with it, and lands
        // when it lands. Collapse damage passes it by (RaidWorld.ApplyLandings).
        void deckRide(Enemy b)
        {
            var s = deckSpan(b);
            b.Vx = 0; b.Vz = 0; b.Vy = 0;
            if (s != null && s.State == ChunkState.Creaking) return;
            if (s != null && s.State == ChunkState.Falling) { b.T = 1f; b.Y = b.Ay - s.Drop; return; }
            if (b.T <= 0f) { loseDeck(b); return; }   // gone before it ever fell (broken out mid-creak): it just falls
            deckLand(b, s);
        }

        // On the rubble: the stomp (BossStompDmg within BossStompR), the core opens DeckCore, and it fights on the street.
        void deckLand(Enemy b, Chunk s)
        {
            float from = s != null ? b.Ay - s.Drop : b.Y;
            b.Y = FloorAt(b.X, b.Z, b.R, from); b.Vy = 0;
            int span = b.Span;
            b.DeckStep = DeckLanded; b.Span = -1;   // RaidBoss.bossAI: no charge or grab until 3 s after this landing (smash: SmashCd from its first landing)
            landingStomp(b);
            spawnWrecks(b, s);                     // kr0 2026-11-18: the fallen span burns (RaidBoss.updateWrecks)
            b.LeapCd = HlRoster.DeckLeapFirst;     // ... and it leaps at a mech as its 3 s guard ends (RaidBoss.startLeap)
            b.Weak = Math.Max(b.Weak, HlRoster.DeckCore);
            b.State = EState.Recover; b.T = HlRoster.BossRecover;
            Emit(HlEv.DeckLand, b.Id, span, b.X, b.Y, b.Z, HlRoster.DeckCore);
            Emit(HlEv.BossWeak, b.Id, 3, b.X, b.CentreY, b.Z, HlRoster.DeckCore);
        }
    }
}
