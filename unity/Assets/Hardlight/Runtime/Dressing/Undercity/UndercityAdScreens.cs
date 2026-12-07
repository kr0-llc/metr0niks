using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    /// <summary>The map's `ext.ads` sites as the screens the Undercity landmark draws (Undercity ads takeover, slice 2, sub-slice 7a). Pure placement, no scene: the same grid gives
    /// the same list. UndercityLandmark.PlanScreens is this list since 7b (the grid searches are gone).
    /// A wall site is one screen; a corner wrap is two (one a wing); a mast is a screen on a footing; a roof board is not placed on the Undercity yet; a sign is
    /// UndercityWayfinding's. The frames are the baked Neon Ads kit (NeonAdKit, 3b-1): each screen names its piece by mount (ASSET-117's frames are superseded where a kit piece fits).</summary>
    public static class UndercityAdScreens
    {
        /// How far a wall screen's face stands off the wall (the existing screens' Proud), and a mast's lean back (MastCant, the face looks up at the high camera).
        public const float Proud = UndercityLandmark.Proud;
        /// The bottom of a mast's lit quad over its footing (ASSET-117: the bottom bezel at 6 m, so an 8 m mech clears it).
        public const float MastBottom = 6f;
        /// 3b-1: a kit frame is a box 0.94 m deep behind its lit plane (NeonAdFrames.Depth of it is drawn), so a wall screen stands this much farther off the wall than before and the box
        /// shows its sides.
        public const float KitStand = 0.3f, NeonStand = 0.3f, BladeHalf = 0.3f;

        /// The A/B for the before and after captures (Editor only): an empty file Temp/hl-neon-off in the Unity project puts the old plain frames back (no kit piece, the old standoff).
        public static bool UseKit
        {
            get
            {
#if UNITY_EDITOR
                if (System.IO.File.Exists("Temp/hl-neon-off")) return false;
#endif
                return NeonAdKit.Available;   // no kit: one error in the log and the plain frames, never a throw
            }
        }

        /// The screens of the district's sites, in the file's order (a corner wrap's wing A then wing B). Empty off the Undercity.
        public static List<UndercityLandmark.Screen> Plan(District d, List<AdSite> sites)
        {
            var list = new List<UndercityLandmark.Screen>();
            if (d == null || d.Level == null || d.Level.Profile != Hardlight.Gen.ProfileId.Undercity || d.Grid == null || sites == null) return list;
            int look = 0; bool kit = UseKit; float stand = Proud * 0.5f + 0.05f + (kit ? KitStand : 0f);
            foreach (var s in sites)
            {
                if (s.Mount == AdMount.Sign || UndercityAdSites.IsRoof(s.Mount)) continue;
                float w = UndercityAdSites.W(s.Mount), h = UndercityAdSites.H(s.Mount);
                if (UndercityAdSites.IsWall(s.Mount))
                {
                    var n = new Vector3(UndercityAdSites.DX[s.Dir], 0f, UndercityAdSites.DZ[s.Dir]);
                                        var at = new Vector3(s.X, 0f, s.Z);
                    bool neon = s.Mount == AdMount.Neon;   // the shopfront band: flush on the wall (0.15 m), no frame, glow only
                    var pos = new Vector3(at.x, s.Y + h * 0.5f, at.z) + n * (neon ? NeonStand : stand + s.Dp * 0.1f);
                    var sc0 = Make(d, pos, n, w, h, look++, s, kit && !neon, WallCell(s, h));
                    if (neon) { sc0.Neon = true; sc0.Cant = 0f; }
                    list.Add(sc0);
                }
                else if (UndercityAdSites.IsBlade(s.Mount))
                {   // a blade: perpendicular to its facade, W() out over the pavement, a picture on each face (the second face shares the first's frame and look)
                    var n = new Vector3(UndercityAdSites.DX[s.Dir], 0f, UndercityAdSites.DZ[s.Dir]); var u = new Vector3(-n.z, 0f, n.x); bool nb = s.Mount == AdMount.BladeN;
                    var mid = new Vector3(s.X, s.Y + h * 0.5f, s.Z) + n * (w * 0.5f + 0.05f);
                    var cell = WallCell(s, h); int bl = look++;
                    for (int side = 1; side >= -1; side -= 2)
                    {
                        var sc1 = Make(d, mid + u * (BladeHalf * side), u * side, w, h, bl, s, kit && !nb, cell);
                        sc1.Cant = 0f; sc1.Blade = true; sc1.Neon = nb; if (side < 0) { sc1.Back = true; sc1.Shared = !nb; sc1.Piece = null; }
                        list.Add(sc1);
                    }
                }
                else if (UndercityAdSites.IsCorner(s.Mount))
                {
                    int sx = (s.Dir == 4 || s.Dir == 5) ? 1 : -1, sz = (s.Dir == 4 || s.Dir == 6) ? 1 : -1;
                    // wing A: normal along z, its board running back along x from the corner; wing B: normal along x, running back along z
                    var nA = new Vector3(0f, 0f, sz); var nB = new Vector3(sx, 0f, 0f);
                    var posA = new Vector3(s.X - sx * w * 0.5f, s.Y + h * 0.5f, s.Z) + nA * stand;
                    var posB = new Vector3(s.X, s.Y + h * 0.5f, s.Z - sz * w * 0.5f) + nB * stand;
                    if (kit)
                    {   // the baked corner piece is one rigid L (NeonAdFrames): both wings stand flat and meet at its vertex, one stand off each wall
                        posA.x += sx * stand; posB.z += sz * stand;
                        var a = Make(d, posA, nA, w, h, look++, s, kit, WingCell(s, w, h, true)); var bw = Make(d, posB, nB, w, h, look++, s, kit, WingCell(s, w, h, false));
                        a.Cant = 0f; bw.Cant = 0f; a.Corner = s.Dir; bw.Shared = true; bw.Piece = null;
                        list.Add(a); list.Add(bw);
                    }
                    else { list.Add(Make(d, posA, nA, w, h, look++, s, kit, WingCell(s, w, h, true))); list.Add(Make(d, posB, nB, w, h, look++, s, kit, WingCell(s, w, h, false))); }
                }
                else if (UndercityAdSites.IsMast(s.Mount))
                {
                    var n = new Vector3(UndercityAdSites.DX[s.Dir], 0f, UndercityAdSites.DZ[s.Dir]);
                    var pos = new Vector3(s.X + 0.5f, s.Y + MastBottom + s.Lift + h * 0.5f, s.Z + 0.5f);
                    var sc = new UndercityLandmark.Screen { Pos = pos, N = n, W = w, H = h, Chunk = 0, Mast = true, MastFoot = s.Y, Gi = s.Gi, Look = look++, Cant = UndercityLandmark.MastCant, Market = s.Street == "market", State = s.Fac == "state", Piece = kit ? NeonAdKit.IdFor(s.Mount) : null };
                    list.Add(sc);
                    {   // two-sided with or without the kit (Faces(mast) = 2): the same board back to back on the other side of the frame (no new frame, no new look)
                        var back = sc; back.Back = true; back.Shared = true; back.Piece = null; back.N = -n; back.Pos = pos - n * (BladeHalf * 2f + 0.02f); back.Cant = -sc.Cant;
                        list.Add(back);
                    }
                }
            }
            return list;
        }

        /// The solid cell a wall board hangs on (at the board's middle height), found from the site itself and never from the standoff or a cluster's depth: the cell just behind the wall's plane.
        public static Vector3Int WallCell(in AdSite s, float h)
        {
            int nx = UndercityAdSites.DX[s.Dir], nz = UndercityAdSites.DZ[s.Dir]; bool alongZ = nx != 0; int y = s.Y + (int)(h * 0.5f);
            return alongZ ? new Vector3Int(nx > 0 ? s.X - 1 : s.X, y, s.Z) : new Vector3Int(s.X, y, nz > 0 ? s.Z - 1 : s.Z);
        }

        /// The solid cell wing A (normal along z, running back along x from the corner) or wing B of a corner wrap hangs on.
        public static Vector3Int WingCell(in AdSite s, float w, float h, bool wingA)
        {
            int sx = (s.Dir == 4 || s.Dir == 5) ? 1 : -1, sz = (s.Dir == 4 || s.Dir == 6) ? 1 : -1, bx = sx > 0 ? s.X - 1 : s.X, bz = sz > 0 ? s.Z - 1 : s.Z, half = (int)(w * 0.5f), y = s.Y + (int)(h * 0.5f);
            return wingA ? new Vector3Int(bx - sx * half, y, bz) : new Vector3Int(bx, y, bz - sz * half);
        }

        static UndercityLandmark.Screen Make(District d, Vector3 pos, Vector3 n, float w, float h, int look, in AdSite s, bool kit, Vector3Int cell)
        {
            // the chunk the wall belongs to (a falling chunk hides the screen, as the existing ones)
            var g = d.Grid; int by = Mathf.Clamp(cell.y, 0, g.H - 1);
            int chunk = g.InBounds(cell.x, by, cell.z) && d.ChunkOf != null ? d.ChunkOf[g.Index(cell.x, by, cell.z)] : 0;
            return new UndercityLandmark.Screen { Pos = pos, N = n, W = w, H = h, Chunk = chunk, Look = look, Gi = s.Gi, Depth = s.Dp * 0.1f, Market = s.Street == "market", Cant = UndercityLandmark.WallCantFor(h), State = s.Fac == "state", Piece = kit ? NeonAdKit.IdFor(s.Mount) : null };
        }
    }
}
