using System;
using System.Collections.Generic;

namespace Hardlight.Gen
{
    // What ArenaGen draws: the RaidLevel the sim reads, plus the four buildings (footprint and roof height) for the Lab and its tests.
    public sealed class ArenaLevel
    {
        public RaidLevel Level;
        public readonly List<Rect2> Buildings = new List<Rect2>();
        public readonly List<int> Roofs = new List<int>();     // roof height in metres over the floor, one per building
    }

    // The Lab's Arena district (TDD-D46, Hardlight Lab redesign L1): a flat 160 m square floor inside the map edge (the sim's map edge is a
    // wall nothing breaks), four flat-roofed buildings 10 to 24 m tall a sniper can perch on (its own perch search finds them), one deck on
    // capped pillar pairs a boss can bring down, sixteen breakable props for cover, two spawn pockets, a three-point Route (insertion on the
    // west edge, the mech facing east into the arena; a turn by the north-west corner, so neither leg runs into a building, a pillar or a prop;
    // the end in the far north-east corner) and the Extract there. Mission null.
    // Integer maths and SplitMix draws only, like RaidGen: a seed is one arena. Only the Lab builds it (RaidSpec.FromWire refuses it).
    public static class ArenaGen
    {
        public const int L = 160, D = 160, H = 64;    // metres: x east, z north, y up
        public const int DeckTop = 16;                // the deck's top: 13 m clear under its cap beams, so the 16 m boss plows it
        public const int ExtractR = 12;
        public static readonly int[] Insert = { 10, 80 };
        public static readonly int[] End = { 144, 144 };
        public static readonly int[] Turn = { 20, 152 };   // the Route's middle point: the straight line from Insert to End ran into the 24 m building

        // The Sandbox's Open Arena (kr0 2026-12-02): a flat 300 m square floor, no buildings and no deck, for trying any mob in the open. Lab-only like the
        // Arena (RaidSpec.FromWire refuses it). District reads Open when it builds ProfileId.Arena, so the Sandbox sets it before a raid starts and
        // clears it after; OpenCover puts breakable cover out (scattered clear of the route). Same ProfileId, no District branch.
        public const int OpenSize = 300;
        public static bool Open;
        public static bool OpenCover = true;
        public static readonly int[] OpenInsert = { 10, 150 };
        public static readonly int[] OpenMid = { 150, 150 };
        public static readonly int[] OpenEnd = { 288, 150 };

        public static ArenaLevel Generate(int seed, int v = 1) => Generate(seed, v, Open, OpenCover);

        public static ArenaLevel Generate(int seed, int v, bool open, bool cover)
        {
            if (v < 1) throw new ArgumentException("voxels per metre must be 1 or more");
            var b = new B(seed, v, open, cover);
            if (open) b.BuildOpen(); else b.Build();
            b.G.MarkAllDirty();
            return b.A;
        }

        sealed class B
        {
            public readonly VoxelGrid G; public readonly ArenaLevel A = new ArenaLevel(); readonly RaidLevel Lv = new RaidLevel();
            readonly int v; readonly bool cover; Rng R;   // never readonly: Rng is a mutable struct

            public B(int seed, int v, bool open, bool cover)
            {
                this.v = v; this.cover = cover;
                int side = open ? OpenSize : L;
                R = new Rng(unchecked(seed * 31 + 11));
                G = new VoxelGrid(side * v, H * v + 1, (open ? OpenSize : D) * v, v);
                Lv.Seed = seed; Lv.VoxPerM = v; Lv.Grid = G; Lv.Profile = ProfileId.Arena;
                A.Level = Lv;
            }

            int Range(int lo, int hiIncl) => R.Range(lo, hiIncl + 1);

            void Box(int x, int y, int z, int w, int h, int d, byte c) =>
                G.FillBox(x * v, 1 + y * v, z * v, (x + w) * v, 1 + (y + h) * v, (z + d) * v, c);
            void Paint(int x, int z, int w, int d, byte c) => G.FillBox(x * v, 0, z * v, (x + w) * v, 1, (z + d) * v, c);
            void Outline(int x, int z, int w, int d, byte c) { Paint(x, z, w, 1, c); Paint(x, z + d - 1, w, 1, c); Paint(x, z, 1, d, c); Paint(x + w - 1, z, 1, d, c); }

            public void BuildOpen()
            {
                G.FillBox(0, 0, 0, G.W, 1, G.D, Ink.Street);
                for (int k = 20; k < OpenSize; k += 20) { Paint(k, 0, 1, OpenSize, Ink.Lane); Paint(0, k, OpenSize, 1, Ink.Lane); }
                Outline(OpenInsert[0] - 6, OpenInsert[1] - 10, 20, 20, Ink.PadPaint);
                if (cover)
                {
                    // a 40 m scatter, one low breakable per cell, kind and nudge by the seed; a 40 m corridor along the route stays clear
                    PropKind[] kinds = { PropKind.Barricade, PropKind.Van, PropKind.Kiosk, PropKind.Planter, PropKind.Patrol };
                    for (int gz = 30; gz < OpenSize - 20; gz += 40)
                        for (int gx = 50; gx < OpenSize - 40; gx += 40)
                        {
                            if (System.Math.Abs(gz - OpenMid[1]) < 24 || System.Math.Abs(gz + 10 - OpenMid[1]) < 24) { R.Range(0, 2); continue; }
                            var k = kinds[Range(0, kinds.Length - 1)];
                            switch (k)
                            {
                                case PropKind.Barricade: Prop(k, gx, gz, 8, 3, 2); break;
                                case PropKind.Van: Prop(k, gx, gz, 3, 3, 7); break;
                                case PropKind.Kiosk: Prop(k, gx, gz, 4, 4, 4); break;
                                case PropKind.Planter: Prop(k, gx, gz, 3, 2, 3); break;
                                default: Prop(k, gx, gz, 3, 2, 5); break;
                            }
                        }
                }
                Lv.Route = new[] { new[] { OpenInsert[0], 0, OpenInsert[1] }, new[] { OpenMid[0], 0, OpenMid[1] }, new[] { OpenEnd[0], 0, OpenEnd[1] } };
                Lv.Extract = new[] { OpenEnd[0], 0, OpenEnd[1] }; Lv.ExtractR = ExtractR;
                long rIn = (2L * ExtractR - 1) * (2 * ExtractR - 1), rOut = (2L * ExtractR + 1) * (2 * ExtractR + 1);
                for (int z = OpenEnd[1] - ExtractR; z <= OpenEnd[1] + ExtractR; z++)
                    for (int x = OpenEnd[0] - ExtractR; x <= OpenEnd[0] + ExtractR; x++)
                    {
                        long dx = 2 * x + 1 - 2 * OpenEnd[0], dz = 2 * z + 1 - 2 * OpenEnd[1], dd = dx * dx + dz * dz;
                        if (dd >= rIn && dd < rOut && x >= 0 && z >= 0 && x < OpenSize && z < OpenSize) Paint(x, z, 1, 1, Ink.PadPaint);
                    }
                Lv.Pockets.Add(new Pocket { X = 220, Y = 0, Z = 60, R = 10, Cells = 12 });
                Lv.Pockets.Add(new Pocket { X = 220, Y = 0, Z = 240, R = 10, Cells = 12 });
                foreach (var p in Lv.Pockets) Lv.Marks.Add(new Mark(MarkKind.Pocket, p.X, 0, p.Z));
                Lv.Marks.Add(new Mark(MarkKind.Insert, OpenInsert[0], 0, OpenInsert[1]));
                Lv.Marks.Add(new Mark(MarkKind.Uplink, OpenEnd[0], 0, OpenEnd[1]));
                Lv.Marks.Add(new Mark(MarkKind.Extract, OpenEnd[0], 0, OpenEnd[1]));
                Lv.AvA = 0; Lv.DeckX = 0; Lv.DeckW = 0; Lv.AvB = 0; Lv.PodX = 0;
                Lv.Streets = new[] { 0 }; Lv.InsertSt = 0; Lv.PlazaSt = 0; Lv.StairSt = 0; Lv.RampX = 0; Lv.RampZ = 0;
                Lv.StairTop = new[] { OpenInsert[0], 0, OpenInsert[1] }; Lv.StairFoot = Lv.StairTop;
            }

            public void Build()
            {
                G.FillBox(0, 0, 0, G.W, 1, G.D, Ink.Street);
                for (int k = 20; k < L; k += 20) { Paint(k, 0, 1, D, Ink.Lane); Paint(0, k, L, 1, Ink.Lane); }   // a 20 m floor grid to judge range by
                Outline(Insert[0] - 6, Insert[1] - 10, 20, 20, Ink.PadPaint);

                // ---- four buildings on the 12 m chunk grid (whole chunks), roofs from low to high so a sniper has a range of perches
                int[][] at = { new[] { 48, 12 }, new[] { 48, 120 }, new[] { 96, 24 }, new[] { 96, 108 } };
                int[][] hRange = { new[] { 10, 13 }, new[] { 14, 17 }, new[] { 18, 21 }, new[] { 21, 24 } };
                byte[] wall = { Ink.Stone, Ink.Slate, Ink.Cream, Ink.Indigo };
                for (int i = 0; i < at.Length; i++)
                {
                    int x = at[i][0], z = at[i][1], h = Range(hRange[i][0], hRange[i][1]);
                    Box(x, 0, z, 24, h, 24, wall[i]);
                    Box(x, 6, z, 24, 1, 24, Ink.WinWarm);                // a lit band: the views read a storey by it
                    A.Buildings.Add(new Rect2(x, z, x + 24, z + 24)); A.Roofs.Add(h);
                    Lv.Marks.Add(new Mark(MarkKind.SniperSpot, x + 12, h, z + 12));
                }

                // ---- the deck along x, across z 72..88, on three capped pillar pairs
                AddDeck(true, 72, 16, 58, 96, DeckTop, 0, new List<int> { 60, 76, 92 }, Ink.Deck);

                // ---- sixteen breakables: barricade lines by the insertion, vans and patrol cars mid-floor, kiosks and planters out wide
                Prop(PropKind.Barricade, 30, 60, 2, 3, 8); Prop(PropKind.Barricade, 30, 96, 2, 3, 8);
                Prop(PropKind.Barricade, 40, 40, 8, 3, 2); Prop(PropKind.Barricade, 40, 118, 8, 3, 2);
                Prop(PropKind.Van, 80, 40, 3, 3, 7); Prop(PropKind.Van, 80, 112, 3, 3, 7); Prop(PropKind.Van, 128, 70, 3, 3, 7);
                Prop(PropKind.Kiosk, 132, 98, 4, 4, 4); Prop(PropKind.Kiosk, 84, 56, 4, 4, 4); Prop(PropKind.Kiosk, 84, 96, 4, 4, 4);
                Prop(PropKind.Planter, 22, 40, 3, 2, 3); Prop(PropKind.Planter, 22, 120, 3, 2, 3);
                Prop(PropKind.Planter, 140, 38, 3, 2, 3); Prop(PropKind.Planter, 140, 122, 3, 2, 3);
                Prop(PropKind.Patrol, 110, 80, 3, 2, 5); Prop(PropKind.Patrol, 60, 100, 3, 2, 5);

                // ---- what the sim reads
                Lv.Route = new[] { new[] { Insert[0], 0, Insert[1] }, new[] { Turn[0], 0, Turn[1] }, new[] { End[0], 0, End[1] } };
                Lv.Extract = new[] { End[0], 0, End[1] }; Lv.ExtractR = ExtractR;
                long rIn = (2L * ExtractR - 1) * (2 * ExtractR - 1), rOut = (2L * ExtractR + 1) * (2 * ExtractR + 1);
                for (int z = End[1] - ExtractR; z <= End[1] + ExtractR; z++)
                    for (int x = End[0] - ExtractR; x <= End[0] + ExtractR; x++)
                    {
                        long dx = 2 * x + 1 - 2 * End[0], dz = 2 * z + 1 - 2 * End[1], dd = dx * dx + dz * dz;
                        if (dd >= rIn && dd < rOut && x >= 0 && z >= 0 && x < L && z < D) Paint(x, z, 1, 1, Ink.PadPaint);
                    }
                Lv.Pockets.Add(new Pocket { X = 136, Y = 0, Z = 56, R = 10, Cells = 12 });
                Lv.Pockets.Add(new Pocket { X = 90, Y = 0, Z = 148, R = 10, Cells = 12 });
                foreach (var p in Lv.Pockets) Lv.Marks.Add(new Mark(MarkKind.Pocket, p.X, 0, p.Z));
                Lv.Marks.Add(new Mark(MarkKind.Insert, Insert[0], 0, Insert[1]));
                Lv.Marks.Add(new Mark(MarkKind.Uplink, End[0], 0, End[1]));
                Lv.Marks.Add(new Mark(MarkKind.Extract, End[0], 0, End[1]));
                // the Undercity's band edges and streets mean nothing here: every band test reads as the last band (the whole floor)
                Lv.AvA = 0; Lv.DeckX = 0; Lv.DeckW = 0; Lv.AvB = 0; Lv.PodX = 0;
                Lv.Streets = new[] { 0 }; Lv.InsertSt = 0; Lv.PlazaSt = 0; Lv.StairSt = 0; Lv.RampX = 0; Lv.RampZ = 0;
                Lv.StairTop = new[] { Insert[0], 0, Insert[1] }; Lv.StairFoot = Lv.StairTop;
            }

            // A breakable on the floor, nudged up to 2 m by the seed (one chunk each: District caps it under the boss's plow).
            void Prop(PropKind k, int x, int z, int w, int h, int d)
            {
                x += Range(-2, 2); z += Range(-2, 2);
                byte c = k == PropKind.Barricade ? Ink.Ochre : k == PropKind.Van ? Ink.Rust : k == PropKind.Patrol ? Ink.Indigo : k == PropKind.Kiosk ? Ink.AwnTeal : Ink.Garden;
                Box(x, 0, z, w, h, d, c);
                Lv.Props.Add(new Prop { Kind = k, X = x, Y = 0, Z = z, W = w, H = h, D = d });
            }

            // RaidGen's AddDeck (same shape, so District.Carve cuts it the same way): slab, cap beams, pillars, the spans and a Pillar mark
            // per pillar holding the spans either side.
            void ABox(bool alongX, int u, int y, int w, int du, int h, int dw, byte c) { if (alongX) Box(u, y, w, du, h, dw, c); else Box(w, y, u, dw, h, du, c); }
            void AddDeck(bool alongX, int a0, int w, int l0, int l1, int top, int floor, List<int> pairs, byte slab)
            {
                var dk = new Deck { AlongX = alongX, A0 = a0, W = w, L0 = l0, L1 = l1, Top = top, Floor = floor, Span0 = Lv.Spans.Count, SpanN = pairs.Count + 1 };
                dk.Pairs.AddRange(pairs);
                ABox(alongX, l0, top - 2, a0, l1 - l0, 2, w, slab);
                foreach (int p in pairs)
                {
                    ABox(alongX, p - 1, top - 3, a0, 4, 1, w, Ink.Pillar);
                    ABox(alongX, p, floor, a0 + 2, 2, top - 3 - floor, 2, Ink.Pillar);
                    ABox(alongX, p, floor, a0 + w - 4, 2, top - 3 - floor, 2, Ink.Pillar);
                }
                int deck = Lv.Decks.Count;
                for (int i = 0; i <= pairs.Count; i++)
                    Lv.Spans.Add(new Span { X = a0, W = w, Y = top, Z0 = i == 0 ? l0 : pairs[i - 1] + 1, Z1 = i == pairs.Count ? l1 : pairs[i] + 1, Deck = deck });
                for (int i = 0; i < pairs.Count; i++)
                    foreach (int a in new[] { a0 + 3, a0 + w - 3 })
                        Lv.Marks.Add(new Mark(MarkKind.Pillar, alongX ? pairs[i] + 1 : a, floor, alongX ? a : pairs[i] + 1, new[] { dk.Span0 + i, dk.Span0 + i + 1 }));
                Lv.Decks.Add(dk);
            }
        }
    }
}
