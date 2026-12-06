using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    /// <summary>The map's `ext.ads` sites as the screens the Undercity landmark draws (Undercity ads takeover, slice 2, sub-slice 7a). Pure placement, no scene: the same grid gives
    /// the same list. 7b swaps UndercityLandmark.PlanScreens onto this (the grid searches PlanStreetWalls, FaceFrom and RouteMasts go); until then nothing draws from it.
    /// A wall site is one screen; a corner wrap is two (one a wing); a mast is a screen on a footing; a roof board is not placed on the Undercity yet; a sign is
    /// UndercityWayfinding's. The screen frames are ASSET-117's, so a kept mesh swaps in per mount without a map edit.</summary>
    public static class UndercityAdScreens
    {
        /// How far a wall screen's face stands off the wall (the existing screens' Proud), and a mast's lean back (MastCant, the face looks up at the high camera).
        public const float Proud = UndercityLandmark.Proud;
        /// The bottom of a mast's lit quad over its footing (ASSET-117: the bottom bezel at 6 m, so an 8 m mech clears it).
        public const float MastBottom = 6f;

        /// The screens of the district's sites, in the file's order (a corner wrap's wing A then wing B). Empty off the Undercity.
        public static List<UndercityLandmark.Screen> Plan(District d, List<AdSite> sites)
        {
            var list = new List<UndercityLandmark.Screen>();
            if (d == null || d.Level == null || d.Level.Profile != Hardlight.Gen.ProfileId.Undercity || d.Grid == null || sites == null) return list;
            int look = 0;
            foreach (var s in sites)
            {
                if (s.Mount == AdMount.Sign || UndercityAdSites.IsRoof(s.Mount)) continue;
                float w = UndercityAdSites.W(s.Mount), h = UndercityAdSites.H(s.Mount);
                if (UndercityAdSites.IsWall(s.Mount))
                {
                    var n = new Vector3(UndercityAdSites.DX[s.Dir], 0f, UndercityAdSites.DZ[s.Dir]);
                    bool alongZ = UndercityAdSites.DX[s.Dir] != 0;
                    var at = alongZ ? new Vector3(s.X, 0f, s.Z) : new Vector3(s.X, 0f, s.Z);
                    var pos = new Vector3(at.x, s.Y + h * 0.5f, at.z) + n * (Proud * 0.5f + 0.05f);
                    list.Add(Make(d, pos, n, w, h, look++, s));
                }
                else if (UndercityAdSites.IsCorner(s.Mount))
                {
                    int sx = (s.Dir == 4 || s.Dir == 5) ? 1 : -1, sz = (s.Dir == 4 || s.Dir == 6) ? 1 : -1;
                    // wing A: normal along z, its board running back along x from the corner; wing B: normal along x, running back along z
                    var nA = new Vector3(0f, 0f, sz); var nB = new Vector3(sx, 0f, 0f);
                    var posA = new Vector3(s.X - sx * w * 0.5f, s.Y + h * 0.5f, s.Z) + nA * (Proud * 0.5f + 0.05f);
                    var posB = new Vector3(s.X, s.Y + h * 0.5f, s.Z - sz * w * 0.5f) + nB * (Proud * 0.5f + 0.05f);
                    list.Add(Make(d, posA, nA, w, h, look++, s)); list.Add(Make(d, posB, nB, w, h, look++, s));
                }
                else if (UndercityAdSites.IsMast(s.Mount))
                {
                    var n = new Vector3(UndercityAdSites.DX[s.Dir], 0f, UndercityAdSites.DZ[s.Dir]);
                    var pos = new Vector3(s.X + 0.5f, s.Y + MastBottom + h * 0.5f, s.Z + 0.5f);
                    var sc = new UndercityLandmark.Screen { Pos = pos, N = n, W = w, H = h, Chunk = 0, Mast = true, MastFoot = s.Y, Look = look++, Cant = UndercityLandmark.MastCant, Market = s.Street == "market" };
                    list.Add(sc);
                }
            }
            return list;
        }

        static UndercityLandmark.Screen Make(District d, Vector3 pos, Vector3 n, float w, float h, int look, in AdSite s)
        {
            // the chunk the wall belongs to: the cell behind the face at the board's middle (a falling chunk hides the screen, as the existing ones)
            var g = d.Grid; int bx = Mathf.FloorToInt(pos.x - n.x * (Proud * 0.5f + 0.55f)), bz = Mathf.FloorToInt(pos.z - n.z * (Proud * 0.5f + 0.55f)), by = Mathf.Clamp(Mathf.FloorToInt(pos.y), 0, g.H - 1);
            int chunk = g.InBounds(bx, by, bz) && d.ChunkOf != null ? d.ChunkOf[g.Index(bx, by, bz)] : 0;
            return new UndercityLandmark.Screen { Pos = pos, N = n, W = w, H = h, Chunk = chunk, Look = look, Market = s.Street == "market", Cant = UndercityLandmark.WallCantFor(h) };
        }
    }
}
