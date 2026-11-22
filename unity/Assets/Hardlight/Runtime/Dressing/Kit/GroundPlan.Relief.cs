using System;
using System.Collections.Generic;
using Hardlight.Gen;

namespace Hardlight.Runtime.Dressing
{
    // GroundPlan's ground relief (slice F2, design/plans/2026-11-22-foundry-floor-f2.md s4): the wall trenches and loading docks are voxels
    // now (Gen's FoundryGround), so the plan reads FoundryLevel.Trenches and Docks instead of walking the grid, and the drawn trench is the
    // cut. A trench strip draws over the grated lengths and the end keeps only (an open length has no floor top: a strip there would
    // float); each open metre lists a TrenchOpen piece (DistrictView draws its bottom), each dock a Dock piece in its voxel box (TDD-D52).
    // The trench-end housings close both ends (never an open end), a pump stub beside the low end.
    public static partial class GroundPlan
    {
        public const float TrenchEndLen = 1.2f;   // the trench-end housing's length along the run (ASSET-094 trench-end, 1.2 x 0.95 x 2.4)

        static void Trenches(FoundryLevel f, GroundPlanResult res)
        {
            foreach (var t in f.Trenches)
            {
                bool ax = t.AlongX; float line = t.Line, a0 = t.A0, a1 = t.A1;
                res.Trenches.Add(new GroundTrench { AlongX = ax, Line = line, A0 = a0, A1 = a1, Hall = t.Hall, Open = t.Open });
                // the grated lengths: between the open spans, the end keeps under their housings left out as before
                float lo = a0 + TrenchEndLen;
                foreach (var o in t.Open)
                {
                    if (o[0] > lo) AddStraight(res, new GroundStrip { Kind = ax ? GroundStripKind.AlongX : GroundStripKind.AlongZ, Trench = true, Line = line, Lo = lo, Hi = o[0] }, TrenchHalf);
                    lo = o[1];
                }
                float hi = a1 - TrenchEndLen;
                if (hi > lo) AddStraight(res, new GroundStrip { Kind = ax ? GroundStripKind.AlongX : GroundStripKind.AlongZ, Trench = true, Line = line, Lo = lo, Hi = hi }, TrenchHalf);
                // the housings close both ends, their +x face (where the trench leaves) toward the run; a pump stub beside the low end
                if (ax)
                {
                    res.Pieces.Add(new GroundPiece { Kind = GroundPieceKind.TrenchEnd, Name = PieceName(GroundPieceKind.TrenchEnd), X = a0, Z = line - 1.2f, Quarter = 0 });
                    res.Pieces.Add(new GroundPiece { Kind = GroundPieceKind.TrenchEnd, Name = PieceName(GroundPieceKind.TrenchEnd), X = a1, Z = line + 1.2f, Quarter = 2 });
                    res.Pieces.Add(new GroundPiece { Kind = GroundPieceKind.PumpStub, Name = PieceName(GroundPieceKind.PumpStub), X = a0 + 0.2f, Z = line + TrenchHalf + 0.25f, Quarter = 0 });
                }
                else
                {
                    res.Pieces.Add(new GroundPiece { Kind = GroundPieceKind.TrenchEnd, Name = PieceName(GroundPieceKind.TrenchEnd), X = line + 1.2f, Z = a0, Quarter = 3 });
                    res.Pieces.Add(new GroundPiece { Kind = GroundPieceKind.TrenchEnd, Name = PieceName(GroundPieceKind.TrenchEnd), X = line - 1.2f, Z = a1, Quarter = 1 });
                    res.Pieces.Add(new GroundPiece { Kind = GroundPieceKind.PumpStub, Name = PieceName(GroundPieceKind.PumpStub), X = line + TrenchHalf + 0.25f, Z = a0 + 0.2f, Quarter = 0 });
                }
            }
        }

        // After Pieces' floor filter (the cut and the dock are not free floor, they are the pieces' own voxels): one TrenchOpen piece a
        // metre of every open span and one Dock piece a dock, each turned so its frame runs along the face and out of it (Quarter = face).
        static void ReliefPieces(FoundryLevel f, GroundPlanResult res)
        {
            foreach (var t in f.Trenches)
                foreach (var o in t.Open)
                    for (int a = o[0]; a < o[1]; a++)
                    {
                        float x, z;
                        switch (t.Face)
                        {
                            case KitPlan.North: x = a; z = t.Line - 1; break;
                            case KitPlan.South: x = a + 1; z = t.Line + 1; break;
                            case KitPlan.East: x = t.Line - 1; z = a + 1; break;
                            default: x = t.Line + 1; z = a; break;
                        }
                        res.Pieces.Add(new GroundPiece { Kind = GroundPieceKind.TrenchOpen, Name = PieceName(GroundPieceKind.TrenchOpen), X = x, Z = z, Quarter = t.Face });
                    }
            foreach (var d in f.Docks)
            {
                var r = d.Rect; float x, z;
                switch (d.Face)
                {
                    case KitPlan.North: x = r.X0; z = r.Z0; break;
                    case KitPlan.South: x = r.X1; z = r.Z1; break;
                    case KitPlan.East: x = r.X0; z = r.Z1; break;
                    default: x = r.X1; z = r.Z0; break;
                }
                res.Pieces.Add(new GroundPiece { Kind = GroundPieceKind.Dock, Name = PieceName(GroundPieceKind.Dock), X = x, Z = z, Quarter = d.Face });
            }
        }
    }
}
