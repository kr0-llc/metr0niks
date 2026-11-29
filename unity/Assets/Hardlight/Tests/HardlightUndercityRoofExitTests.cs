using System.Collections.Generic;
using System.Text;
using Hardlight.Gen;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // S6b (lead 2026-11-23): every roof a mech can stand on has a way off under the mech's own movement rules. The rules (Sim/Raid.cs MoveBody, HlTune): a mech walks
    // off any edge and falls under Gravity 30 with no fall damage (only a collapse landing hurts: LandMechDmg; the Landed event carries the speed, nothing more);
    // a jump jet gives JetVy 20 for JetTime 0.6 s at JetGravity 6. So a roof has a legal exit when a standing node of its walkable plateau has open air beside
    // it (no floor out past its edge, the body's column clear): the mech walks off. The nav graph for enemy walkers and the autopilot has no such edge: it only
    // steps down NavMaxDrop (6 m) and up NavMaxUp (2 m), no jet or drop edges, so an autopilot on a roof 7 m or more above the street cannot come down.
    public class HardlightUndercityRoofExitTests
    {
        [Test]
        public void EveryRoofPlateau_HasAnEdgeAMechCanWalkOffAndFall()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed); var nav = r.Nav; var g = r.District.Grid; int S = Nav.S;
            var seen = new bool[nav.Count]; var sb = new StringBuilder(); int plateaus = 0, trapped = 0;
            for (int n0 = 0; n0 < nav.Count; n0++)
            {
                if (seen[n0] || !nav.Alive[n0] || nav.NY[n0] <= 6) continue;
                var comp = new List<int>(); var st = new Stack<int>(); st.Push(n0); seen[n0] = true;
                while (st.Count > 0)
                {
                    int n = st.Pop(); comp.Add(n);
                    for (int k = 0; k < 8; k++) { int m = nav.Neighbour(n, k); if (m >= 0 && !seen[m] && nav.NY[m] > 6) { seen[m] = true; st.Push(m); } }
                }
                if (comp.Count < 4) continue;
                plateaus++; bool exit = false;
                foreach (int n in comp)
                {
                    int x = nav.NX[n], z = nav.NZ[n], y = nav.NY[n];
                    for (int d = 0; d < 4 && !exit; d++)
                    {
                        int dx = d == 0 ? 1 : d == 1 ? -1 : 0, dz = d == 2 ? 1 : d == 3 ? -1 : 0, ox = x + dx * (S + 1), oz = z + dz * (S + 1);
                        if (ox < 0 || oz < 0 || ox >= g.W || oz >= g.D) continue;
                        bool free = true;
                        for (int yy = y - 1; yy <= y + 8 && free; yy++) if (g.Get(ox, yy, oz) != 0) free = false;   // no floor where the foot lands (a fall), the body's column clear
                        if (free) exit = true;
                    }
                    if (exit) break;
                }
                if (!exit)   // a jump jet clears a rise of up to RelaySites.JetPeak less 3 m: a node of another plateau 1 to 12 m higher within 8 m is a way up and out (walk off from there)
                    foreach (int n in comp)
                    {
                        int cx = nav.NX[n] / S, cz = nav.NZ[n] / S;
                        for (int dz = -4; dz <= 4 && !exit; dz++)
                            for (int dxc = -4; dxc <= 4 && !exit; dxc++)
                            {
                                int ax = cx + dxc, az = cz + dz; if (ax < 0 || az < 0 || ax >= nav.NW || az >= nav.ND) continue;
                                foreach (int m in nav.Cols[az * nav.NW + ax]) { int rise = nav.NY[m] - nav.NY[n]; if (rise >= 1 && rise <= 12 && !comp.Contains(m)) { exit = true; break; } }
                            }
                        if (exit) break;
                    }
                if (!exit) { trapped++; sb.Append($"plateau of {comp.Count} nodes at ({nav.NX[n0]}, {nav.NY[n0]}, {nav.NZ[n0]}); "); }
            }
            Assert.Greater(plateaus, 20, "the map has roof plateaus");
            Assert.AreEqual(0, trapped, "roof plateaus with no edge to walk off: " + sb);
        }
    }
}
