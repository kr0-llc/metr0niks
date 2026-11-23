using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    public sealed partial class HlDressing
    {
        // ---- the skyline past the grid (pack_02, view only: no chunk, no collider; one merged mesh, one draw, no shadow)
        public const string SkylinePrefix = "uc-kit-bg-";
        static readonly string[] SkyPieces = { "BG_01", "BG_02", "BG_03", "BG_04", "BG_05", "BG_06", "BG_08" };
        public int SkylinePieces { get; private set; }
        /// The skyline stands this far under the street, so its feet sink in the haze past the grid edge (no tower floats on the pale floor).
        public const float SkylineSink = -12f;

        /// A dark ground past the grid edge, under the skyline (the pale haze floor showed under the towers): the street ink, 3 cm under the street so
        /// it never fights the grid floor, in the skyline's one mesh (no extra draw, no shadow). `SkylineGround = false` shows the old haze (A/B).
        public static bool SkylineGround = true;
        public const float SkylineReach = 330f, SkylineReachEast = 120f, SkylineGroundY = 0.97f;
        static readonly Color SkylineGroundInk = HlPalette.Hex("3d3f5e");   // RInk.Street, the street material's colour

        static void SkylineFloor(MeshB b, int L, int D)
        {
            float R = SkylineReach, E = SkylineReachEast, y = SkylineGroundY;
            // a ring of four quads around the grid rect (none over it, so no overlap with the street): west, east, then south and north between them
            b.Flat(new Vector3(-R * 0.5f, y, D * 0.5f), 0f, R, D + 2f * R, SkylineGroundInk);
            b.Flat(new Vector3(L + E * 0.5f, y, D * 0.5f), 0f, E, D + 2f * R, SkylineGroundInk);
            b.Flat(new Vector3(L * 0.5f, y, -R * 0.5f), 0f, L, R, SkylineGroundInk);
            b.Flat(new Vector3(L * 0.5f, y, D + R * 0.5f), 0f, L, R, SkylineGroundInk);
        }

        void BuildSkyline(District d)
        {
            SkylinePieces = 0;
            if (!builtUcBldg) return;
            int L = d.Grid.W, D = d.Grid.D;
            var b = new MeshB();
            void Put(string name, float x, float z, float yaw, float sc = 1f)
            {
                var m = UndercityKitView.MeshNamed(SkylinePrefix + name); if (m == null) return;
                var k = UndercityHousingView.Data(m); var M = Matrix4x4.TRS(new Vector3(x, SkylineSink, z), Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc);
                int v0 = b.V.Count;
                for (int i = 0; i < k.V.Length; i++) { b.V.Add(M.MultiplyPoint3x4(k.V[i])); b.N.Add(M.MultiplyVector(k.N[i]).normalized); b.C.Add(UndercityKitView.Colour(k.C[i])); b.U.Add(Vector2.zero); }
                foreach (int t in k.T) b.T.Add(v0 + t);
                SkylinePieces++;
            }
            // north and south: a row 60 to 110 m out and a taller row 160 to 220 m out; west: the same behind the insertion. The east (the
            // Uplink's side) stays open, so nothing rises over the beacon from the insertion. Deterministic: the order is the layout.
            int n = 0;
            for (float x = 20f; x < L - 120f; x += 74f, n++)
            {
                Put(SkyPieces[n % SkyPieces.Length], x, -70f - (n % 3) * 18f, 90f * (n % 4));
                Put(SkyPieces[(n + 3) % SkyPieces.Length], x + 30f, D + 70f + (n % 2) * 22f, 90f * ((n + 1) % 4));
            }
            for (float z = 30f; z < D; z += 80f, n++) Put(SkyPieces[(n + 5) % SkyPieces.Length], -80f - (n % 3) * 16f, z, 90f * (n % 4));
            Put("Mega_01", L * 0.3f, -230f, 0f); Put("Mega_02", L * 0.62f, D + 220f, 180f); Put("Mega_01", -240f, D * 0.5f, 90f); Put("Mega_02", L * 0.85f, -260f, 90f);
            if (SkylineGround && b.V.Count > 0) SkylineFloor(b, L, D);
            if (b.V.Count == 0) return;
            var root = new GameObject("kit skyline"); root.transform.SetParent(transform, false); regions[-7] = root;
            Emit(root, "skyline", b, litMat, false);
        }
    }
}
