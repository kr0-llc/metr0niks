using System;
using System.Collections.Generic;
using Hardlight.Gen;

namespace Hardlight.Sim
{
    public enum ChunkKind : byte { Ground, Block, Pillar, Cap, Span, Rubble }
    public enum ChunkState : byte { Standing, Creaking, Falling, Gone }

    // One breakable piece of the district: a 12 m street block, an 8 m upper block, a deck pillar, the cap beam on a
    // pillar pair, a deck span between two pairs, or rubble left by a landed piece.
    public sealed class Chunk
    {
        public int Id; public ChunkKind Kind; public ChunkState State;
        public float Hp, MaxHp, Timer;
        public readonly List<int> Cells = new List<int>();          // grid indices while standing
        public readonly List<int> Holds = new List<int>();          // Cap: its two pillars. Span: its end caps
        public readonly List<int> Links = new List<int>();          // touching chunks (built once; rubble adds its own)
        public int MinX = int.MaxValue, MinY = int.MaxValue, MinZ = int.MaxValue, MaxX = -1, MaxY = -1, MaxZ = -1;
        // a falling piece: its voxels (x, y, z, colour) at the moment it let go, and how far it has dropped
        public int[] PieceX, PieceY, PieceZ; public byte[] PieceC;
        public float Drop, DropV;
        public int LastBy = -1;                                      // the last mech that damaged it
        public int Shot;                                             // blocks already counted as shot out of it (Wrecking crew)
        public float CentreX => (MinX + MaxX + 1) * 0.5f;
        public float CentreY => (MinY + MaxY + 1) * 0.5f;
        public float CentreZ => (MinZ + MaxZ + 1) * 0.5f;
        public float Health => MaxHp > 0 ? Hp / MaxHp : 1f;
        // Damage stages for the views: 0 whole, 1 once a third is gone, 2 once two thirds are gone.
        public int Stage => Health <= 1f / 3f + 1e-5f ? 2 : Health <= 2f / 3f + 1e-5f ? 1 : 0;

        internal void Grow(int x, int y, int z)
        {
            if (x < MinX) MinX = x; if (y < MinY) MinY = y; if (z < MinZ) MinZ = z;
            if (x > MaxX) MaxX = x; if (y > MaxY) MaxY = y; if (z > MaxZ) MaxZ = z;
        }
    }

    // A landed piece, for the raid to hurt what was under it.
    public struct Landing { public int Chunk, Rubble; public int MinX, MinZ, MaxX, MaxZ, TopY, BottomY; public int By, Voxels; }

    // The Raid Lab district (seed 4) as a breakable world. Rules only: the grid, the chunks, the support graph,
    // creak, fall and landing. The raid and the views read it; the views remesh the grid columns it marks dirty.
    public sealed class District
    {
        public readonly RaidLevel Level;
        public readonly VoxelGrid Grid;
        public readonly ushort[] ChunkOf;                 // per grid cell; 0 empty, 1 the ground
        public readonly List<Chunk> Chunks = new List<Chunk>();
        public readonly List<Landing> Landings = new List<Landing>();   // filled by Step, read and cleared by the raid
        public readonly List<int[]> NavDirty = new List<int[]>();       // x0, z0, x1, z1 boxes the nav must rebake
        public readonly List<HlEvent> Events;
        public int Broken, Fallen, SpansFallen;
        public Action<Chunk> OnBreak, OnFall;                  // the raid's stats hooks
        public Action<int, int> OnBlocks;                      // (mech, blocks) a mech's damage shot out of a chunk (Wrecking crew)
        public int SpanCount { get { int n = 0; foreach (var c in Chunks) if (c.Kind == ChunkKind.Span) n++; return n; } }

        // Reinforced (M2 condition): chunks hold longer, pillars a little (one Perfect still nearly breaks one).
        public void Reinforce(float hp, float pillar)
        {
            foreach (var c in Chunks)
            {
                if (c.Kind == ChunkKind.Ground) continue;
                float k = c.Kind == ChunkKind.Pillar ? pillar : hp;
                c.Hp *= k; c.MaxHp *= k;
            }
        }
        public const int GroundId = 1;

        // profile: the Undercity (RaidGen, the default: every existing call) or the Foundry Belt (FoundryGen at the alert-2 mission
        // layout unless a raid passes its alert (Raid does: the Strike's site count follows it); the district's Level.Mission and Level.Profile say which).
        /// <param name="map">GDD-D256: an authored map to build in place of the profile's own (null: the profile's; "firstlight": First Light's walled slum on the Undercity profile).</param>
        public District(int seed, List<HlEvent> events, ProfileId profile = ProfileId.Undercity, int alert = 2, string map = null)
        {
            Events = events ?? new List<HlEvent>();
            string file = map ?? (profile == ProfileId.FoundryBelt ? FoundryMapName : profile == ProfileId.Undercity ? "undercity" : null);   // the authored map this district builds (null: the Arena)
            if (file != null && Gen.Maps.AuthoredMap.Has(file))
            {
                Level = profile == ProfileId.FoundryBelt ? FoundryFromFile(file, alert) : Gen.Maps.AuthoredMap.Build(Gen.Maps.AuthoredMap.LoadCached(file), UcKitShapes.Provider, seed);   // Undercity pass C (kr0 2026-11-23); GDD-D256: First Light's walled slum
                Level.MapName = file;
            }
            else Level = profile == ProfileId.Arena ? ArenaGen.Generate(seed).Level : profile == ProfileId.FoundryBelt ? FoundryGen.Generate(DistrictProfile.FoundrySeed, 1, DistrictProfile.Foundry, alert).Level : RaidGen.Generate(seed, 1);
            Grid = Level.Grid;
            ChunkOf = new ushort[Grid.Cells.Length];
            Chunks.Add(new Chunk { Id = 0, State = ChunkState.Gone });
            Chunks.Add(new Chunk { Id = GroundId, Kind = ChunkKind.Ground });
            Carve();
            Link();
            Settle();
            // the generator's own overhangs (awnings, signs, crowns) hold as built: anchor whatever floats at the start
            foreach (var c in Chunks)
                if (c.State == ChunkState.Creaking) { c.State = ChunkState.Standing; c.Links.Add(GroundId); Chunks[GroundId].Links.Add(c.Id); Anchored++; }
            Events.Clear();
            Settle();
            FillSupportChunks();
        }

        public int Anchored;

        // Foundry map M2: op 2 is the one authored map Resources/Maps/foundry.json (baked from FoundryGen on DistrictProfile.FoundrySeed), built
        // through the shared AuthoredMap.Build; the raid seed moves nothing in it. The alert only sets how many Strike sites the op asks for.
        static RaidLevel FoundryFromFile(string file, int alert)
        {
            var lv = Gen.Maps.AuthoredMap.Build(Gen.Maps.AuthoredMap.LoadCached(file), new Gen.Maps.FoundryKitShapes(), DistrictProfile.FoundrySeed);
            lv.Mission.SitesWanted = DistrictProfile.Foundry.StrikeSitesAt(alert);
            return lv;
        }

        /// <summary>Every authored map the build ships, by name (Resources/Maps/&lt;name&gt;.json): the co-op handshake hashes them all (AuthoredMap.HashAll).</summary>
        public static readonly string[] MapNames = { "firstlight", "foundry", "undercity" };

        /// <summary>Which authored Foundry map the Foundry Belt profile builds: "foundry" (the shipped map) or "foundry2" (the Industrial Zone rebuild, design/plans/2026-12-01-foundry-overhaul.md).
        /// Only the FoundryLab scene switches it, before a raid is built; it is never hashed or sent, so co-op and every golden stay on "foundry". foundry2 is not in MapNames until it replaces op 2.</summary>
        public static string FoundryMapName = "foundry";

        /// <summary>The handshake's map hash: two peers whose map files differ in any byte refuse to play together.</summary>
        public static ulong MapsHash() => Gen.Maps.AuthoredMap.HashAll(MapNames);

        // Foundry Strike sites (slice 5): the chunk that holds each site's support up (Site.SupportChunk; -1 for a site whose column is empty).
        // The first block over the ground at the support's column; the Strike's charge brings it (and what rests on it) down.
        void FillSupportChunks()
        {
            var m = Level.Mission;
            if (m == null || m.Strike == null) return;
            for (int i = 0; i < m.Strike.Length; i++) m.Strike[i].SupportChunk = SupportChunkAt(m.Strike[i].Support[0], m.Strike[i].Support[2]);
        }

        /// <summary>The standing chunk over the ground in the column (x, z), or -1: what a charge planted there collapses.</summary>
        public int SupportChunkAt(int x, int z)
        {
            for (int y = 1; y < Grid.H; y++)
            {
                var c = ChunkAtCell(x, y, z);
                if (c != null && c.Kind != ChunkKind.Ground) return c.Id;
            }
            return -1;
        }

        // ---- building the chunks

        // Every deck (RaidLevel.Decks: the transit deck, the metroliner station, the queue canopy, the colonnade) is carved into pillars, cap
        // beams and spans; every prop of the uplink area's edge band (RaidLevel.Props) is one chunk, never stronger than the boss's plow
        // (HlTune.PropHpMax), so a charge breaks it; everything else is cut into street and upper blocks.
        public int[] PropChunk = new int[0];   // RaidLevel.Props index -> chunk id

        void Carve()
        {
            var g = Grid; var lv = Level;
            int nd = lv.Decks.Count;
            var capId = new int[nd][]; var pilA = new int[nd][]; var pilB = new int[nd][];
            for (int d = 0; d < nd; d++)
            {
                int n = lv.Decks[d].Pairs.Count;
                capId[d] = new int[n]; pilA[d] = new int[n]; pilB[d] = new int[n];
                for (int i = 0; i < n; i++)
                {
                    capId[d][i] = New(ChunkKind.Cap, HlTune.CapHp);
                    pilA[d][i] = New(ChunkKind.Pillar, HlTune.PillarHp);
                    pilB[d][i] = New(ChunkKind.Pillar, HlTune.PillarHp);
                    var cap = Chunks[capId[d][i]]; cap.Holds.Add(pilA[d][i]); cap.Holds.Add(pilB[d][i]);
                }
            }
            var spanId = new int[lv.Spans.Count];
            for (int i = 0; i < spanId.Length; i++)
            {
                spanId[i] = New(ChunkKind.Span, HlTune.SpanHp);
                // span j of its deck lies between pair j - 1 and pair j
                int d = lv.Spans[i].Deck, j = i - lv.Decks[d].Span0;
                if (j - 1 >= 0) Chunks[spanId[i]].Holds.Add(capId[d][j - 1]);
                if (j < capId[d].Length) Chunks[spanId[i]].Holds.Add(capId[d][j]);
            }
            var propOf = new int[g.W * g.D];
            PropChunk = new int[lv.Props.Count];
            for (int k = 0; k < lv.Props.Count; k++)
            {
                var p = lv.Props[k]; PropChunk[k] = New(ChunkKind.Block, 0);
                for (int z = p.Z; z < p.Z + p.D; z++) for (int x = p.X; x < p.X + p.W; x++) if (x >= 0 && z >= 0 && x < g.W && z < g.D) propOf[z * g.W + x] = k + 1;
            }
            var blocks = new Dictionary<long, int>();
            for (int y = 0; y < g.H; y++)
                for (int z = 0; z < g.D; z++)
                    for (int x = 0; x < g.W; x++)
                    {
                        int i = g.Index(x, y, z);
                        if (g.Cells[i] == 0) continue;
                        int id = 0;
                        if (y == 0) { ChunkOf[i] = GroundId; continue; }
                        for (int d = 0; d < nd && id == 0; d++) id = DeckCell(lv, lv.Decks[d], x, y, z, spanId, capId[d], pilA[d], pilB[d]);
                        if (id == 0 && propOf[z * g.W + x] > 0)
                        {
                            int k = propOf[z * g.W + x] - 1; var p = lv.Props[k];
                            if (y >= 1 + p.Y && y < 1 + p.Y + p.H) id = PropChunk[k];
                        }
                        if (id == 0)
                        {
                            bool street = y <= HlTune.StreetBand;
                            int s = street ? HlTune.StreetChunk : HlTune.UpperChunk;
                            int by = street ? 0 : 1 + (y - HlTune.StreetBand - 1) / s;
                            long key = ((long)(x / s) * 1000 + by) * 1000 + z / s + (street ? 0 : 1L << 40);
                            if (lv.Interiors.Any && RaidInteriors.ShellCell(g, lv.Interiors, x, y, z)) key += 1L << 44;   // a hall's shell cells are chunks of their own, so no deck or leg shares a chunk with a wall
                            if (!blocks.TryGetValue(key, out id)) { id = New(ChunkKind.Block, 0); blocks[key] = id; }
                        }
                        ChunkOf[i] = (ushort)id;
                        var c = Chunks[id]; c.Cells.Add(i); c.Grow(x, y, z);
                    }
            var isProp = new HashSet<int>(PropChunk);
            foreach (var c in Chunks)
                if (c.Kind == ChunkKind.Block)
                    c.Hp = c.MaxHp = Math.Max(HlTune.BlockHpMin, Math.Min(isProp.Contains(c.Id) ? HlTune.PropHpMax : HlTune.BlockHpMax, c.Cells.Count * HlTune.BlockHpPerVoxel));
        }

        // The deck chunk a cell belongs to (0 none): a span above the slab's underside within the spans' along range, a cap beam the row
        // under it, a pillar below that from the deck's floor.
        static int DeckCell(RaidLevel lv, Deck dk, int x, int y, int z, int[] spanId, int[] capId, int[] pilA, int[] pilB)
        {
            int u = dk.AlongX ? x : z, w = dk.AlongX ? z : x;
            if (w < dk.A0 || w >= dk.A0 + dk.W) return 0;
            int baseRow = 1 + dk.Top - 2, capRow = baseRow - 1;
            if (y >= baseRow)
            {
                if (u < dk.L0 || u >= dk.L1) return 0;
                int s = dk.Span0;
                while (s < dk.Span0 + dk.SpanN - 1 && u >= lv.Spans[s].Z1) s++;
                return spanId[s];
            }
            if (y < 1 + dk.Floor) return 0;
            for (int p = 0; p < dk.Pairs.Count; p++)
            {
                int pz = dk.Pairs[p];
                if (y == capRow && u >= pz - 1 && u < pz + 3) return capId[p];
                if (y < capRow && u >= pz && u < pz + 2)
                {
                    if (w >= dk.A0 + 2 && w < dk.A0 + 4) return pilA[p];
                    if (w >= dk.A0 + dk.W - 4 && w < dk.A0 + dk.W - 2) return pilB[p];
                }
            }
            return 0;
        }

        int New(ChunkKind k, float hp)
        {
            var c = new Chunk { Id = Chunks.Count, Kind = k, Hp = hp, MaxHp = hp };
            Chunks.Add(c);
            if (Chunks.Count >= ushort.MaxValue) throw new InvalidOperationException("too many chunks");
            return c.Id;
        }

        // Touching chunks, once: every pair of face neighbours in different chunks.
        void Link()
        {
            var g = Grid; var seen = new HashSet<long>();
            for (int y = 0; y < g.H; y++)
                for (int z = 0; z < g.D; z++)
                    for (int x = 0; x < g.W; x++)
                    {
                        int a = ChunkOf[g.Index(x, y, z)];
                        if (a == 0) continue;
                        if (x + 1 < g.W) Pair(seen, a, ChunkOf[g.Index(x + 1, y, z)]);
                        if (y + 1 < g.H) Pair(seen, a, ChunkOf[g.Index(x, y + 1, z)]);
                        if (z + 1 < g.D) Pair(seen, a, ChunkOf[g.Index(x, y, z + 1)]);
                    }
        }

        void Pair(HashSet<long> seen, int a, int b)
        {
            if (b == 0 || a == b) return;
            int lo = Math.Min(a, b), hi = Math.Max(a, b);
            if (!seen.Add(((long)lo << 20) | (uint)hi)) return;
            Chunks[a].Links.Add(b); Chunks[b].Links.Add(a);
        }

        // ---- support: what still reaches the ground

        readonly Queue<int> q = new Queue<int>();
        bool[] grounded = new bool[0];

        static bool Carries(Chunk c) => c.State == ChunkState.Standing;
        // Spans and cap beams only stand on their own rule; they do not hold, or get held by, plain neighbours.
        static bool Structural(Chunk c) => c.Kind == ChunkKind.Span || c.Kind == ChunkKind.Cap;

        // Finds every standing chunk that no longer reaches the ground and starts its creak. A cap beam stands while
        // either of its pillars stands; a span falls when either end's pillar pair is gone (game-feel review, item 3).
        int settleBy = -1;   // the mech whose break or fall is settling the district now (-1 nobody), credited with what starts to creak

        public void Settle()
        {
            if (grounded.Length < Chunks.Count) grounded = new bool[Chunks.Count + 64];
            Array.Clear(grounded, 0, grounded.Length);
            grounded[GroundId] = true; q.Clear(); q.Enqueue(GroundId);
            if (!charging && Immune.Count > 0)   // GDD-D164: outside a charge's chain an immune chunk stands as if on the ground, and so does what rests on it
                foreach (var c in Chunks)
                    if (Immune.Contains(c.Id) && Carries(c) && !grounded[c.Id]) { grounded[c.Id] = true; q.Enqueue(c.Id); }
            while (q.Count > 0)
            {
                var c = Chunks[q.Dequeue()];
                if (Shell.Count > 0 && c.Id != GroundId && Shell.Contains(c.Id)) continue;   // a hall's shell is grounded but grounds nothing else
                foreach (int n in c.Links)
                {
                    var o = Chunks[n];
                    if (grounded[n] || !Carries(o) || Structural(o)) continue;
                    grounded[n] = true; q.Enqueue(n);
                }
            }
            foreach (var c in Chunks)
                if (c.Kind == ChunkKind.Cap && Carries(c))
                    foreach (int p in c.Holds) if (grounded[p]) { grounded[c.Id] = true; break; }
            foreach (var c in Chunks)
                if (c.Kind == ChunkKind.Span && Carries(c))
                {
                    bool all = c.Holds.Count > 0;
                    foreach (int p in c.Holds) if (!grounded[p]) all = false;
                    grounded[c.Id] = all;
                }
            foreach (var c in Chunks)
            {
                if (c.Kind == ChunkKind.Ground || !Carries(c) || grounded[c.Id]) continue;
                if (Standing(c.Id)) continue;   // GDD-D199: a relay's spot stands on its own (it grounds nothing else); so does a hall's shell (Shell)
                if (!charging && Immune.Count > 0 && Immune.Contains(c.Id)) continue;   // GDD-D164: an immune chunk lets go only in a charge's chain (Charged comes only from Collapse, whose one sim caller is the Sabotage charge)
                c.State = ChunkState.Creaking; c.Timer = c.Kind == ChunkKind.Span ? Math.Max(HlTune.CreakTime, HlTune.SpanCreakTime) : HlTune.CreakTime;
                if (charging) Charged.Add(c.Id);
                c.LastBy = settleBy;   // GDD Kill credit: what a break brings down belongs to the mech that broke it (nobody's when an enemy did)
                Emit(HlEv.ChunkCreak, c);
            }
        }

        // ---- damage and breaking

        public Chunk ChunkAtCell(int x, int y, int z)
        {
            if (!Grid.InBounds(x, y, z)) return null;
            int id = ChunkOf[Grid.Index(x, y, z)];
            return id == 0 ? null : Chunks[id];
        }

        // Puts structural damage into the chunk that owns cell (x, y, z). Returns true if that broke it.
        public bool Damage(int x, int y, int z, float amount, int by)
        {
            var c = ChunkAtCell(x, y, z);
            if (c == null || c.Kind == ChunkKind.Ground || c.State != ChunkState.Standing || amount <= 0) return false;
            if (Standing(c.Id)) return false;   // GDD-D199: a relay's spot; a hall's shell (Shell)
            if (Immune.Count > 0 && Immune.Contains(c.Id)) return false;   // a Foundry support or the chimney (RaidHazards, GDD-D164): only a Sabotage charge brings it down
            int stage = c.Stage;
            c.Hp -= amount; c.LastBy = by;
            int shot = BlocksShot(c);
            if (shot > c.Shot) { int n = shot - c.Shot; c.Shot = shot; if (by >= 0) OnBlocks?.Invoke(by, n); }
            Emit(HlEv.ChunkDamaged, c, amount);
            if (c.Hp > 0) { if (c.Stage != stage) Events.Add(new HlEvent { Type = HlEv.ChunkStage, A = c.Id, B = c.Stage, X = c.CentreX, Y = c.CentreY, Z = c.CentreZ }); return false; }
            Break(c);
            return true;
        }

        // The blocks the damage so far has shot out of a chunk (sim.js removeVoxel counts each voxel a mech's shot removes, and a chunk breaks at
        // HlTune.BlocksAtBreak of its blocks lost): Hardlight damages a chunk's health, so its share of health lost stands for its share of blocks.
        public static int BlocksShot(Chunk c) => c.MaxHp <= 0 ? 0 : (int)(c.Cells.Count * HlTune.BlocksAtBreak * Math.Min(1f, Math.Max(0f, 1f - c.Hp / c.MaxHp)));

        public void Break(Chunk c)
        {
            if (Standing(c.Id)) return;   // GDD-D199: nothing breaks a relay's spot; nothing breaks a hall's shell (Shell)
            if (Immune.Count > 0 && Immune.Contains(c.Id)) return;   // GDD-D164: nothing breaks a support or the stack but its charge (the boss's slam calls this directly)
            c.Hp = 0; c.State = ChunkState.Gone; Broken++;
            OnBreak?.Invoke(c);
            Emit(HlEv.ChunkBroken, c);
            Clear(c);
            settleBy = c.LastBy; Settle(); settleBy = -1;
        }

        void Clear(Chunk c)
        {
            foreach (int i in c.Cells)
            {
                Grid.Cells[i] = 0; ChunkOf[i] = 0;
                int x = i % Grid.W, z = (i / Grid.W) % Grid.D;
                MarkDirty(x, z);
            }
            c.Cells.Clear();
            NavDirty.Add(new[] { c.MinX - 4, c.MinZ - 4, c.MaxX + 4, c.MaxZ + 4 });
        }

        void MarkDirty(int x, int z)
        {
            var g = Grid; int C = VoxelGrid.Chunk;
            g.Dirty[g.ChunkOf(x, z)] = true;
            if (x % C == 0 && x > 0) g.Dirty[g.ChunkOf(x - 1, z)] = true;
            if (x % C == C - 1 && x < g.W - 1) g.Dirty[g.ChunkOf(x + 1, z)] = true;
            if (z % C == 0 && z > 0) g.Dirty[g.ChunkOf(x, z - 1)] = true;
            if (z % C == C - 1 && z < g.D - 1) g.Dirty[g.ChunkOf(x, z + 1)] = true;
        }

        // ---- creak, fall, land

        public readonly List<int> Falling = new List<int>();
        // Rubble ids of fallen cap beams and pillars: a falling span shears through them like it does the standing pair (2026-11-16: the station span landed on its own cap's rubble 4 m up and the stopped train stayed).
        readonly HashSet<int> structRubble = new HashSet<int>();

        public void Step(float dt)
        {
            if (toppleGroup != null) stepTopple(dt);
            bool held = ToppleStep == 0 || ToppleStep == 1;
            for (int k = 0; k < Chunks.Count; k++)
            {
                var c = Chunks[k];
                if (c.State != ChunkState.Creaking) continue;
                if (held && inTopple.Contains(k)) continue;   // the chimney's group creaks and swings on its own clock (stepTopple)
                if ((c.Timer -= dt) > 0) continue;
                LetGo(c);
            }
            for (int k = Falling.Count - 1; k >= 0; k--)
            {
                var c = Chunks[Falling[k]];
                c.DropV += HlTune.FallGravity * dt;
                c.Drop += c.DropV * dt;
                if (TryLand(c)) Falling.RemoveAt(k);
            }
        }

        void LetGo(Chunk c)
        {
            int n = c.Cells.Count;
            c.PieceX = new int[n]; c.PieceY = new int[n]; c.PieceZ = new int[n]; c.PieceC = new byte[n];
            for (int k = 0; k < n; k++)
            {
                int i = c.Cells[k];
                c.PieceX[k] = i % Grid.W; c.PieceZ[k] = (i / Grid.W) % Grid.D; c.PieceY[k] = i / (Grid.W * Grid.D);
                c.PieceC[k] = Grid.Cells[i];
            }
            c.State = ChunkState.Falling; c.Drop = 0; c.DropV = 0; Fallen++;
            if (c.Kind == ChunkKind.Span) SpansFallen++;
            OnFall?.Invoke(c);
            Emit(HlEv.ChunkFall, c);
            Clear(c);
            Falling.Add(c.Id);
            charging = Charged.Contains(c.Id); settleBy = c.LastBy; Settle(); settleBy = -1; charging = false;
        }

        // A piece lands on the first whole metre where any of its voxels would sit on something solid.
        bool TryLand(Chunk c)
        {
            int d = (int)Math.Floor(c.Drop), land = -1;
            for (int s = 0; s <= d && land < 0; s++)
                for (int k = 0; k < c.PieceX.Length; k++)
                {
                    int y = c.PieceY[k] - s - 1;
                    if (y < 0) { land = s; break; }
                    if (Grid.Get(c.PieceX[k], y, c.PieceZ[k]) == 0) continue;
                    // a span shears off the pair still standing at its other end and drops past it
                    if (c.Kind == ChunkKind.Span) { var o = Chunks[ChunkOf[Grid.Index(c.PieceX[k], y, c.PieceZ[k])]]; if (o.Kind == ChunkKind.Cap || o.Kind == ChunkKind.Pillar || structRubble.Contains(o.Id)) continue; }
                    land = s; break;
                }
            if (land < 0) return false;
            c.Drop = land; c.State = ChunkState.Gone;
            var r = Chunks[New(ChunkKind.Rubble, 0)];
            if (c.Kind == ChunkKind.Cap || c.Kind == ChunkKind.Pillar) structRubble.Add(r.Id);
            for (int k = 0; k < c.PieceX.Length; k++)
            {
                int x = c.PieceX[k], y = c.PieceY[k] - land, z = c.PieceZ[k];
                if (!Grid.InBounds(x, y, z) || Grid.Get(x, y, z) != 0) continue;
                int i = Grid.Index(x, y, z);
                Grid.Cells[i] = c.PieceC[k] == 0 ? Ink.Stone : c.PieceC[k];
                ChunkOf[i] = (ushort)r.Id; r.Cells.Add(i); r.Grow(x, y, z); MarkDirty(x, z);
            }
            r.Hp = r.MaxHp = Math.Max(HlTune.BlockHpMin, Math.Min(HlTune.BlockHpMax, r.Cells.Count * HlTune.BlockHpPerVoxel));
            if (r.Cells.Count == 0) r.State = ChunkState.Gone;
            else
            {
                var seen = new HashSet<int>();
                foreach (int i in r.Cells)
                {
                    int x = i % Grid.W, z = (i / Grid.W) % Grid.D, y = i / (Grid.W * Grid.D);
                    LinkCell(r, seen, x + 1, y, z); LinkCell(r, seen, x - 1, y, z); LinkCell(r, seen, x, y - 1, z);
                    LinkCell(r, seen, x, y + 1, z); LinkCell(r, seen, x, y, z + 1); LinkCell(r, seen, x, y, z - 1);
                }
            }
            NavDirty.Add(new[] { r.MinX - 4, r.MinZ - 4, r.MaxX + 4, r.MaxZ + 4 });
            Landings.Add(new Landing { Chunk = c.Id, Rubble = r.Id, MinX = r.MinX, MinZ = r.MinZ, MaxX = r.MaxX, MaxZ = r.MaxZ, TopY = r.MaxY + 1, BottomY = r.MinY, By = c.LastBy, Voxels = c.PieceX.Length });
            Emit(HlEv.ChunkLanded, c, land);
            if (r.State == ChunkState.Standing) { settleBy = c.LastBy; Settle(); settleBy = -1; }
            return true;
        }

        void LinkCell(Chunk r, HashSet<int> seen, int x, int y, int z)
        {
            if (!Grid.InBounds(x, y, z)) return;
            int o = ChunkOf[Grid.Index(x, y, z)];
            if (o == 0 || o == r.Id || !seen.Add(o)) return;
            r.Links.Add(o); Chunks[o].Links.Add(r.Id);
        }

        void Emit(HlEv t, Chunk c, float v = 0) =>
            Events.Add(new HlEvent { Type = t, A = c.Id, B = (int)c.Kind, X = c.CentreX, Y = c.CentreY, Z = c.CentreZ, V = v });

        // ---- queries

        public bool Solid(int x, int y, int z) => Grid.Get(x, y, z) != 0;

        // First solid cell along a ray in metres (the grid is 1 m). True if one is hit within maxDist.
        public bool Ray(float ox, float oy, float oz, float dx, float dy, float dz, float maxDist, out int hx, out int hy, out int hz, out float dist)
        {
            dist = 0;
            if (!Grid.Raycast(ox, oy, oz, dx, dy, dz, maxDist, out hx, out hy, out hz)) return false;
            float l = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            // distance to the hit cell's entry: the slab test on the cell box
            // no arrays: it runs per shot, per drone per tick and per frame for the crosshair (reviewer G1)
            float tmin = 0;
            Slab(ox, dx / l, hx, ref tmin); Slab(oy, dy / l, hy, ref tmin); Slab(oz, dz / l, hz, ref tmin);
            dist = tmin;
            return true;
        }

        static void Slab(float o, float d, int h, ref float tmin)
        {
            if (Math.Abs(d) < 1e-6f) return;
            float t0 = (h - o) / d, t1 = (h + 1 - o) / d;
            tmin = Math.Max(tmin, Math.Min(t0, t1));
        }

        /// <summary>Chunks that let go because of a Strike charge, with everything their fall brought down after them: the raid hurts a mech they land on for ChargeMechDmg instead of LandMechDmg.</summary>
        public readonly HashSet<int> Charged = new HashSet<int>();
        bool charging;

        /// <summary>The Strike's charge (slice 5): every standing block, pillar or cap in the list lets go at once as the usual creak and fall, taking whatever rests on it with it (a collapse: it lands, crushes and leaves rubble), and the support rules settle once for all of them. By is the planter, who is credited. Only a Sabotage charge (sabotage true, RaidStrike.blow) lets an Immune chunk go (GDD-D164). Returns how many were set creaking.</summary>
        public int Collapse(List<Chunk> list, int by, bool sabotage = false)
        {
            int n = 0;
            charging = true;
            foreach (var c in list)
            {
                if (c == null || c.State != ChunkState.Standing || c.Kind == ChunkKind.Ground || c.Kind == ChunkKind.Rubble || (!sabotage && Immune.Contains(c.Id)) || Standing(c.Id)) continue;
                c.State = ChunkState.Creaking; c.Timer = HlTune.CreakTime; c.LastBy = by; Charged.Add(c.Id);
                Emit(HlEv.ChunkCreak, c); n++;
            }
            if (n > 0) { settleBy = by; Settle(); settleBy = -1; }
            charging = false;
            return n;
        }

        // GDD-D134: the Juggernaut's road smash breaks a standing span loose. It creaks as a span whose end went (SpanCreakTime), then falls as one
        // piece and lands by the usual rules (Step, LetGo, TryLand); its end caps and its neighbours stand. Nobody's credit (LastBy -1), so no
        // stats count it. False when c is not a standing span.
        public bool Drop(Chunk c)
        {
            if (c == null || c.Kind != ChunkKind.Span || c.State != ChunkState.Standing || (Shell.Count > 0 && Shell.Contains(c.Id))) return false;
            c.State = ChunkState.Creaking; c.Timer = Math.Max(HlTune.CreakTime, HlTune.SpanCreakTime); c.LastBy = -1;
            Emit(HlEv.ChunkCreak, c);
            return true;
        }

        // ---- the Foundry hazards (RaidHazards configures them; nothing here runs on a district without them)

        /// <summary>Chunks that take no damage and that only a Sabotage charge brings down (GDD-D164): every Foundry mission's supports and the chimney's topple group.</summary>
        public readonly HashSet<int> Immune = new HashSet<int>();
        /// <summary>GDD-D199: the relays' spots (each relay's floor chunk and the chunks over its 3 x 3 m spot). Never damaged, broken, dropped
        /// or charged, and each counts as standing on its own; unlike Immune it grounds nothing else (review 2026-11-23 must-fix 1: the
        /// catwalk wall, the gantry legs and the buildings round a relay still break and fall).</summary>
        public readonly HashSet<int> RelaySpots = new HashSet<int>();
        /// <summary>The shell of a roofed hall (RaidInteriors, GDD-D204 Proposed): every chunk holding a wall, roof, portal lintel or full-height column voxel. Same rules as RelaySpots (never damaged, broken, dropped or charged, each stands on
        /// its own and grounds nothing else, so a deck resting on a wall still falls when its legs go). Empty on every map without an interior record.</summary>
        public readonly HashSet<int> Shell = new HashSet<int>();
        /// <summary>True for a chunk nothing can break, drop, charge or let fall: a relay's spot or a hall's shell.</summary>
        public bool Standing(int id) => (RelaySpots.Count > 0 && RelaySpots.Contains(id)) || (Shell.Count > 0 && Shell.Contains(id));

        // The chimney's topple (slice 8, plan (b)). The group is every chunk holding a cell of the stack's footprint, computed once (EX-9); only a trigger chunk
        // (the support, or a ground chunk of the stack) leaving Standing starts it, once a district; the group is Immune, so only site 2's charge does (GDD-D164). The group then leaves the creak loop: it creaks
        // ToppleCreak, swings ToppleSwing and, on the swing's last tick, lays down along the fall rect: the stack's own cells clear (another
        // building's cells in a mixed chunk stay and settle), one rubble chunk fills the empty cells of the fall rect up to toppleRows, and one
        // Landing (the base chunk's id, its credit and its Charged mark) crushes what is under it as any collapse does.
        int[] toppleGroup, toppleTrig;
        readonly HashSet<int> inTopple = new HashSet<int>();
        Rect2 toppleStack, toppleFall; int toppleRows; float toppleCreak, toppleSwing;
        /// <summary>-1 standing, 0 creaking, 1 swinging, 2 laid down.</summary>
        public int ToppleStep { get; private set; } = -1;
        /// <summary>Seconds left of the creak or the swing.</summary>
        public float ToppleT { get; private set; }
        int toppleBase = -1, toppleBy = -1;
        public bool HasTopple => toppleGroup != null;
        public Rect2 ToppleStack => toppleStack;
        public Rect2 ToppleFall => toppleFall;
        public int ToppleRows => toppleRows;
        public IReadOnlyList<int> ToppleTriggers => toppleTrig;
        public IReadOnlyList<int> ToppleGroup => toppleGroup;

        /// <summary>Sets the chimney up (RaidHazards init): the group is every chunk with a cell in the stack's footprint; the triggers are the
        /// support chunk and the group's own ground-level chunks (MinY 1): a smelter-only base block never starts it (EX-1). False when the footprint holds nothing.</summary>
        public bool SetTopple(Rect2 stack, Rect2 fall, int support, int rows, float creak, float swing)
        {
            var grp = new List<int>(); var trig = new List<int>();
            for (int z = stack.Z0; z < stack.Z1; z++)
                for (int x = stack.X0; x < stack.X1; x++)
                    for (int y = 1; y < Grid.H; y++)
                    {
                        if (!Grid.InBounds(x, y, z)) continue;
                        int id = ChunkOf[Grid.Index(x, y, z)];
                        if (id > GroundId && !grp.Contains(id)) grp.Add(id);
                    }
            if (grp.Count == 0) return false;
            grp.Sort();
            if (support > GroundId && Chunks[support].State == ChunkState.Standing) trig.Add(support);
            foreach (int id in grp)
            {
                var c = Chunks[id];
                if (c.State == ChunkState.Standing && c.MinY == 1 && !trig.Contains(id)) trig.Add(id);
            }
            toppleGroup = grp.ToArray(); toppleTrig = trig.ToArray(); inTopple.Clear(); foreach (int id in grp) inTopple.Add(id);
            toppleStack = stack; toppleFall = fall; toppleRows = rows; toppleCreak = creak; toppleSwing = swing;
            return true;
        }

        /// <summary>True for a chunk of the chimney's group.</summary>
        public bool InTopple(int chunk) => inTopple.Contains(chunk);

        void stepTopple(float dt)
        {
            if (ToppleStep >= 2) return;
            if (ToppleStep < 0)
            {
                int t = -1;
                foreach (int id in toppleTrig) if (Chunks[id].State != ChunkState.Standing) { t = id; break; }
                if (t < 0) return;
                ToppleStep = 0; ToppleT = toppleCreak; toppleBase = t; toppleBy = Chunks[t].LastBy;
                EmitTopple(0, toppleCreak);
                return;
            }
            ToppleT -= dt;
            if (ToppleT > 1e-4f) return;
            if (ToppleStep == 0) { ToppleStep = 1; ToppleT = toppleSwing; EmitTopple(1, toppleSwing); return; }
            ToppleStep = 2; ToppleT = 0;
            LayDown();
            EmitTopple(2, 0f);
        }

        void EmitTopple(int step, float v) =>
            Events.Add(new HlEvent { Type = HlEv.ChimneyTopple, A = toppleBase, B = step, X = toppleStack.X0 + toppleStack.W * 0.5f, Y = 1, Z = toppleStack.Z0 + toppleStack.D * 0.5f,
                X2 = toppleFall.X1, Y2 = 1, Z2 = toppleStack.Z0 + toppleStack.D * 0.5f, V = v });

        void LayDown()
        {
            var g = Grid; var s = toppleStack;
            foreach (int id in toppleGroup)
            {
                var c = Chunks[id];
                if (c.State != ChunkState.Standing && c.State != ChunkState.Creaking) continue;   // already broken, falling or fallen
                int keep = 0;
                for (int k = 0; k < c.Cells.Count; k++)
                {
                    int i = c.Cells[k], x = i % g.W, z = (i / g.W) % g.D;
                    if (x >= s.X0 && x < s.X1 && z >= s.Z0 && z < s.Z1) { g.Cells[i] = 0; ChunkOf[i] = 0; MarkDirty(x, z); }
                    else c.Cells[keep++] = i;
                }
                NavDirty.Add(new[] { c.MinX - 4, c.MinZ - 4, c.MaxX + 4, c.MaxZ + 4 });
                if (keep == 0)
                {
                    Emit(HlEv.ChunkFall, c);
                    c.Cells.Clear(); c.State = ChunkState.Gone; c.Hp = 0; c.Timer = 0; Fallen++;
                    OnFall?.Invoke(c);
                    continue;
                }
                c.Cells.RemoveRange(keep, c.Cells.Count - keep);
                c.MinX = c.MinY = c.MinZ = int.MaxValue; c.MaxX = c.MaxY = c.MaxZ = -1;
                foreach (int i in c.Cells) c.Grow(i % g.W, i / (g.W * g.D), (i / g.W) % g.D);
                c.State = ChunkState.Standing; c.Timer = 0;   // what is left of a mixed chunk settles by the usual rules below
            }
            var f = toppleFall;
            var r = Chunks[New(ChunkKind.Rubble, 0)];
            for (int y = 1; y <= toppleRows; y++)
                for (int z = f.Z0; z < f.Z1; z++)
                    for (int x = f.X0; x < f.X1; x++)
                    {
                        if (!g.InBounds(x, y, z) || g.Get(x, y, z) != 0) continue;   // walls under it stand
                        int i = g.Index(x, y, z);
                        g.Cells[i] = Ink.Rust; ChunkOf[i] = (ushort)r.Id; r.Cells.Add(i); r.Grow(x, y, z); MarkDirty(x, z);
                    }
            r.Hp = r.MaxHp = Math.Max(HlTune.BlockHpMin, Math.Min(HlTune.BlockHpMax, r.Cells.Count * HlTune.BlockHpPerVoxel));
            if (r.Cells.Count == 0) { r.State = ChunkState.Gone; return; }
            var seen = new HashSet<int>();
            foreach (int i in r.Cells)
            {
                int x = i % g.W, z = (i / g.W) % g.D, y = i / (g.W * g.D);
                LinkCell(r, seen, x + 1, y, z); LinkCell(r, seen, x - 1, y, z); LinkCell(r, seen, x, y - 1, z);
                LinkCell(r, seen, x, y + 1, z); LinkCell(r, seen, x, y, z + 1); LinkCell(r, seen, x, y, z - 1);
            }
            NavDirty.Add(new[] { r.MinX - 4, r.MinZ - 4, r.MaxX + 4, r.MaxZ + 4 });
            Landings.Add(new Landing { Chunk = toppleBase, Rubble = r.Id, MinX = r.MinX, MinZ = r.MinZ, MaxX = r.MaxX, MaxZ = r.MaxZ, TopY = r.MaxY + 1, BottomY = r.MinY, By = toppleBy, Voxels = r.Cells.Count });
            charging = Charged.Contains(toppleBase); settleBy = toppleBy; Settle(); settleBy = -1; charging = false;
        }

        public ulong Hash()
        {
            ulong h = 1469598103934665603UL;
            foreach (var c in Chunks)
            {
                h = (h ^ (ulong)c.State) * 1099511628211UL;
                h = (h ^ (ulong)BitConverter.SingleToInt32Bits(c.Hp)) * 1099511628211UL;
                h = (h ^ (ulong)BitConverter.SingleToInt32Bits(c.Drop)) * 1099511628211UL;
                h = (h ^ (ulong)BitConverter.SingleToInt32Bits(c.DropV)) * 1099511628211UL;
                h = (h ^ (ulong)BitConverter.SingleToInt32Bits(c.Timer)) * 1099511628211UL;
                h = (h ^ (ulong)(uint)(c.LastBy + 1)) * 1099511628211UL;
            }
            if (ToppleStep >= 0)   // the chimney's topple, once begun (an untouched district hashes as before)
            {
                h = (h ^ 0x70991EUL) * 1099511628211UL;
                h = (h ^ (ulong)(uint)ToppleStep) * 1099511628211UL;
                h = (h ^ (ulong)BitConverter.SingleToInt32Bits(ToppleT)) * 1099511628211UL;
                h = (h ^ (ulong)(uint)toppleBase) * 1099511628211UL;
                h = (h ^ (ulong)(uint)(toppleBy + 1)) * 1099511628211UL;
            }
            return h;
        }
    }
}
