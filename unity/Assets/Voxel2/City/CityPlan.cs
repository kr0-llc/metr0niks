using System.Collections.Generic;

namespace Voxel2
{
    public enum CityPiece { Road, Sidewalk, Building, Block, Full, Billboard, Prop }

    public struct CityPlacement
    {
        public CityPiece Piece;
        public int Variant;
        public float X, Z, Yaw;   // piece bounds centre on the ground plane; yaw in degrees
    }

    // Pure layout of the small street: a 3-lane road along X through the origin, sidewalks both sides,
    // towers and blocks on the south side, billboards and props along the kerbs. No UnityEngine.
    public static class CityPlan
    {
        public const int RoadColumns = 20, RoadRows = 3;
        public const float Chunk = 2f, SouthKerb = -3f, NorthKerb = 3f;

        public static List<CityPlacement> Build()
        {
            var l = new List<CityPlacement>();
            float x0 = -(RoadColumns - 1) * 0.5f * Chunk;
            for (int c = 0; c < RoadColumns; c++)
                for (int r = 0; r < RoadRows; r++)
                    l.Add(new CityPlacement { Piece = CityPiece.Road, Variant = (c * 3 + r) % 5, X = x0 + c * Chunk, Z = (r - 1) * Chunk });
            for (int c = 0; c < RoadColumns / 2; c++)   // 4 m tiles
            {
                float x = x0 + 1f + c * 4f;
                l.Add(new CityPlacement { Piece = CityPiece.Sidewalk, Variant = c % 2, X = x, Z = SouthKerb - 2f });
                l.Add(new CityPlacement { Piece = CityPiece.Sidewalk, Variant = (c + 1) % 2, X = x, Z = NorthKerb + 2f });
            }
            for (int i = 0; i < 4; i++) l.Add(new CityPlacement { Piece = CityPiece.Block, Variant = i, X = -14f + i * 8f, Z = -8.5f });
            for (int i = 0; i < 3; i++) l.Add(new CityPlacement { Piece = CityPiece.Building, Variant = i, X = -12f + i * 10f, Z = -11f });
            l.Add(new CityPlacement { Piece = CityPiece.Full, Variant = 3, X = 26f, Z = -9f });
            for (int i = 0; i < 4; i++) l.Add(new CityPlacement { Piece = CityPiece.Billboard, Variant = i, X = -15f + i * 10f, Z = SouthKerb - 1f, Yaw = 0f });
            for (int i = 0; i < 6; i++) l.Add(new CityPlacement { Piece = CityPiece.Prop, Variant = i, X = -16f + i * 6.4f, Z = NorthKerb + 1.5f, Yaw = 180f });
            return l;
        }
    }
}
