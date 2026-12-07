using System;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    /// <summary>The baked Neon Ads frame kit (Undercity ads slice 3b-1): a dozen steel frames and poles of the Neon Ads pack, one vertex-coloured mesh each, with the rect of the lit quad and
    /// the glow strip. Generated into the git-ignored Resources/NeonAds/NeonAdKit.asset by Hardlight > Build > Bake Neon Ad Kit (NeonAdKitBake, needs `npm run packs:link`).
    /// Piece space: x right across the face, y up, z out of the face; the origin is the middle of the lit quad, on the quad's plane. No pack texture or material rides along.
    /// Views only: the sim, the node tiers and every rules test never touch it.</summary>
    public sealed class NeonAdKit : ScriptableObject
    {
        public const string Vertical = "screen_v", Wide = "screen_w", Ultra = "screen_u", Square = "screen_s", CornerV = "corner_v", CornerW = "corner_w", CornerS = "corner_s", Post = "pole1";
        public const int Expected = 12;
        public const string Resource = "NeonAds/NeonAdKit";
        /// The one message of every fail-clear place (build preflight, mount assert, kit tests).
        public const string MissingMessage = "Neon ad kit missing: run npm run packs:link, then Hardlight > Build > Bake Neon Ad Kit";

        [Serializable]
        public class Piece
        {
            public string id; public Mesh mesh;
            /// The lit quad's rect (piece units, on the plane z = quadZ = 0) and the glow strip's rect and plane height.
            public Rect quad; public float quadZ; public Rect strip; public float stripZ;
            /// The frame's bounds size, how many separate lit quads the pack piece has (a corner: its wings), and whether the quad's thin axis is z.
            public Vector3 size; public int wings; public Vector2 vertexSign; public Bounds bounds;
        }

        public Piece[] pieces = new Piece[0];

        static NeonAdKit loaded;

        public Piece Get(string id)
        {
            if (pieces != null) foreach (var p in pieces) if (p != null && p.id == id) return p;
            return null;
        }

        /// The kit when it is in the project (Resources), else null. No assert: the sim-free tests and the build preflight ask this.
        public static NeonAdKit TryLoad() => loaded != null ? loaded : loaded = Resources.Load<NeonAdKit>(Resource);

        /// The kit or a failure with MissingMessage: the mount asserts it (no null fallback), in the Editor and in builds.
        public static NeonAdKit Require()
        {
            var k = TryLoad();
            if (k == null || k.pieces == null || k.pieces.Length < Expected) throw new InvalidOperationException(MissingMessage);
            foreach (var p in k.pieces) if (p == null || p.mesh == null) throw new InvalidOperationException(MissingMessage);
            return k;
        }

        /// The kit piece id of a mount (UndercityAdSites.W/H are the site's size; the shape is the mount's).
        public static string IdFor(AdMount m)
        {
            switch (m)
            {
                case AdMount.WallV: case AdMount.MastV: return Vertical;
                case AdMount.WallW: return Wide;
                case AdMount.WallU: return Ultra;
                case AdMount.WallS: case AdMount.MastS: return Square;
                case AdMount.CornerV: return Vertical;   // a corner wrap's wings are two canted screens (Basis), so each wing takes a flat frame of its shape; the three
                case AdMount.CornerW: return Wide;       // rigid corner pieces are baked for the cluster rows of 3b-2 and checked by the kit tests
                default: return Square;
            }
        }
    }
}
