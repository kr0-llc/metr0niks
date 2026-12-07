using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The wall table the ad compose reads (tools/maps/undercity_ad_walls.json): for each arterial street and each side, the face cells a board could hang on (floor in front, whether the low band
    // 3 to 8 m over it is solid face with no door, and the top of the unbroken wall from 8 m over the floor), the end wall at x 515, the outer corners near the 8 X junctions and the
    // footings a pole could stand on. Run by hand when the map's voxels change: `npm run simtest -- --class HardlightUndercityAdWallScan --explicit`, the file lands in unity/ (move it to tools/maps/).
    [Explicit("writes ad_walls.json for tools/maps/undercity_compose.py")]
    public class HardlightUndercityAdWallScan
    {
        [Test] public void Scan()
        {
            var d = new District(4, new List<HlEvent>()); var g = d.Grid; var sb = new StringBuilder("{\"walls\":[\n"); bool first = true;
            void Row(string street, int dir, int plane, List<int[]> segs)
            {
                if (segs.Count == 0) return;
                if (!first) sb.Append(",\n"); first = false;
                sb.Append($"{{\"st\":\"{street}\",\"d\":{dir},\"p\":{plane},\"s\":[");
                for (int i = 0; i < segs.Count; i++) sb.Append((i > 0 ? "," : "") + $"[{segs[i][0]},{segs[i][1]},{segs[i][2]},{segs[i][3]},{segs[i][4]}]");
                sb.Append("]}");
            }
            List<int[]> Scan(int dir, int plane, int c0, int c1, bool alongZ)
            {
                var segs = new List<int[]>(); int[] cur = null;
                for (int c = c0; c < c1; c++)
                {
                    var s = new AdSite { Mount = AdMount.WallV, X = alongZ ? plane : c, Z = alongZ ? c : plane, Dir = dir, Y = 0 };
                    int f = UndercityAdSites.FloorOf(g, s);
                    bool low = Rows(g, dir, plane, c, f + 3, f + 8);
                    int t = f + 8; while (t < g.H - 1 && Rows(g, dir, plane, c, t, t + 1)) t++;
                    bool tall = Rows(g, dir, plane, c, f + 8, f + 9);
                    int top = tall ? t : 0;
                    if (!low && top - (f + 8) < 6) { cur = null; continue; }
                    if (cur != null && cur[1] == c - 1 && cur[2] == f && cur[3] == (low ? 1 : 0) && cur[4] == top) cur[1] = c;
                    else { cur = new[] { c, c, f, low ? 1 : 0, top }; segs.Add(cur); }
                }
                return segs;
            }
            foreach (var st in UndercityAdSites.Streets)
                for (int di = 0; di < 4; di++)
                {
                    int nx = UndercityAdSites.DX[di], nz = UndercityAdSites.DZ[di];
                    if (st.AlongX ? nz == 0 : nx == 0) continue;
                    for (int off = -45; off <= 45; off++) Row(st.Id, di, st.Axis + off, Scan(di, st.Axis + off, 2, st.A1 - 2, !st.AlongX));
                }
            // the end wall the z streets run into, and the plaza walls
            for (int di = 0; di < 4; di++) for (int p = 120; p <= 200; p++) Row("market", di, p, Scan(di, p, 150, 260, di < 2 ? true : false));
            for (int p = 505; p <= 520; p++) Row("end", 1, p, Scan(1, p, 120, 460, true));
            sb.Append("\n],\n\"corners\":[\n"); first = true;
            foreach (int jx in new[] { 450, 347 })
                foreach (int jz in new[] { 97, 205, 311, 418 })
                    for (int x = jx - 50; x <= jx + 50; x++)
                        for (int z = jz - 40; z <= jz + 40; z++)
                            for (int dir = 4; dir <= 7; dir++)
                                foreach (var mount in new[] { AdMount.CornerW, AdMount.CornerV })
                                {
                                    var probe = new AdSite { Mount = mount, X = x, Z = z, Dir = dir };
                                    int fl = UndercityAdSites.FloorOf(g, probe);
                                    for (int over = 8; over <= 12; over += 2)
                                    {
                                        var s = new AdSite { Mount = mount, X = x, Z = z, Dir = dir, Y = fl + over };
                                        if (UndercityAdSites.Geometry(g, s) != null) continue;
                                        if (!first) sb.Append(",\n"); first = false;
                                        sb.Append($"{{\"j\":\"{jx}-{jz}\",\"m\":\"{UndercityAdSites.NameOf(mount)}\",\"x\":{x},\"z\":{z},\"d\":{dir},\"y\":{fl + over}}}"); break;
                                    }
                                }
            sb.Append("\n],\n\"masts\":[\n"); first = true;
            foreach (var st in UndercityAdSites.Streets)
                for (int c = 4; c < st.A1 - 4; c++)
                    foreach (int side in new[] { -1, 1 })
                    {
                        int across = st.LaneHalf + 5 + (side > 0 ? 0 : -1);   // the footing cell whose middle is 5 to 5.5 m outside the lane
                        int a = st.Axis + side * across - (side > 0 ? 0 : 0);
                        int x = st.AlongX ? c : a, z = st.AlongX ? a : c;
                        foreach (int dir in st.AlongX ? new[] { 0, 1 } : new[] { 2, 3 })
                        {
                            var s = new AdSite { Mount = AdMount.MastV, X = x, Y = 1, Z = z, Dir = dir, Lift = 22 };
                            if (UndercityAdSites.Geometry(g, s) != null) continue;
                            UndercityAdSites.Centre(s, out float cx, out float cz);
                            float out_ = UndercityAdSites.Across(st, cx, cz) - st.LaneHalf; if (out_ < UndercityAdSites.MastOutLo || out_ > UndercityAdSites.MastOutHi) continue;
                            if (!first) sb.Append(",\n"); first = false;
                            sb.Append($"{{\"st\":\"{st.Id}\",\"x\":{x},\"z\":{z},\"d\":{dir}}}");
                        }
                    }
            sb.Append("\n],\n\"rings\":[\n"); first = true; var lv = d.Level;
            void Ring(float x, float z, float r) { if (!first) sb.Append(",\n"); first = false; sb.Append($"[{x:0.##},{z:0.##},{r:0.##}]"); }
            foreach (var m in lv.Marks)
            {
                if (m.Kind == MarkKind.Liberation) Ring(m.X + 0.5f, m.Z + 0.5f, m.Holds != null && m.Holds.Length > 0 && m.Holds[0] > 0 ? m.Holds[0] : 25f);
                else if (m.Kind == MarkKind.Relay) Ring(m.X + 0.5f, m.Z + 0.5f, UndercityAdSites.RelayRing);
                else if (m.Kind == MarkKind.Vault) Ring(m.X + 0.5f, m.Z + 0.5f, UndercityAdSites.VaultRing);
            }
            Ring(lv.Extract[0], lv.Extract[2], lv.ExtractR);
            sb.Append($"\n],\n\"avenue\":[{lv.AvA},{lv.AvB}]}}\n");
            File.WriteAllText("/tmp/uc-neon-walls.json", sb.ToString());
        }

        static bool Rows(Hardlight.Gen.VoxelGrid g, int dir, int plane, int c, int y0, int y1)
        {
            int nx = UndercityAdSites.DX[dir], nz = UndercityAdSites.DZ[dir]; bool alongZ = nx != 0; int behind = (nx > 0 || nz > 0) ? plane - 1 : plane;
            for (int y = y0; y < y1; y++)
            {
                int x = alongZ ? behind : c, z = alongZ ? c : behind;
                if (g.Get(x, y, z) == 0 || g.Get(x + nx, y, z + nz) != 0 || g.Get(x + 2 * nx, y, z + 2 * nz) != 0) return false;
            }
            return true;
        }
    }
}
