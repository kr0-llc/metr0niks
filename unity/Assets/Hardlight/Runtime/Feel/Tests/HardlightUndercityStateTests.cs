using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // S8 of the Undercity look swarm: the State's dressing (UndercityState). Dressing only: it reads the grid and never writes it, takes its
    // picks from the position (not the sim's streams), puts every piece on solid ground, keeps pink and cyan off the State kit, and draws
    // its cameras in a colour that is never the vault cameras' red. One rule per test.
    public class HardlightUndercityStateTests
    {
        const int Seed = 4;
        static District district; static StPlan plan;
        static District D => district ??= new District(Seed, new List<HlEvent>());
        static StPlan P => plan ??= UndercityState.Plan(D);

        [SetUp] public void Up() { LookProfile.SetAll(true); UndercityState.Enabled = true; }

        static bool Pinkish(Color c) { Color.RGBToHSV(c, out float h, out float s, out float v); return s > 0.25f && v > 0.3f && ((h > 0.80f && h < 0.97f) || (h > 0.45f && h < 0.55f)); }

        [Test] public void Plan_ReadsTheGrid_NeverWritesIt()
        {
            ulong before = D.Grid.Hash(); var p = UndercityState.Plan(D);
            Assert.AreEqual(before, D.Grid.Hash(), "the plan changed the voxels");
            Assert.IsNotNull(p);
        }

        [Test] public void Plan_IsDeterministic_ByPositionAlone()
        {
            var a = UndercityState.Plan(D); var b = UndercityState.Plan(D);
            Assert.AreEqual(a.Pieces.Count, b.Pieces.Count); Assert.AreEqual(a.Cams.Count, b.Cams.Count); Assert.AreEqual(a.Clad.Count, b.Clad.Count);
            for (int i = 0; i < a.Pieces.Count; i++) { Assert.AreEqual(a.Pieces[i].Pos, b.Pieces[i].Pos); Assert.AreEqual(a.Pieces[i].Kind, b.Pieces[i].Kind); }
        }

        [Test] public void Cameras_AreAboutThirty_AtCrossingsTheOverpassAndRoofs()
        {
            Assert.That(P.Cams.Count, Is.InRange(24, 36), "camera masts");
            Assert.That(P.Crossings, Is.GreaterThanOrEqualTo(6), "crossings");
            Assert.That(P.Overpass, Is.GreaterThanOrEqualTo(4), "overpass");
            Assert.That(P.Roofs, Is.GreaterThanOrEqualTo(6), "megablock roofs");
        }

        [Test] public void Podium_HasLegsOnTheWestWall_AndAtLeastOneFortressMass()
        {
            Assert.That(P.Legs, Is.GreaterThanOrEqualTo(8), "plinth legs");
            Assert.That(P.Fortresses, Is.GreaterThanOrEqualTo(1), "fortress masses");
        }

        [Test] public void MegablockRoofs_HaveDocks_AndFacesHaveScreens()
        {
            Assert.That(P.Docks, Is.GreaterThanOrEqualTo(4), "drone docks");
            Assert.That(P.Screens, Is.GreaterThanOrEqualTo(4), "State screens");
        }

        [Test] public void TheVaultAnnex_IsSkinned_InState()
        {
            Assert.That(P.Annexes, Is.GreaterThanOrEqualTo(1), "annex");
            Assert.That(P.Clad.Count, Is.GreaterThan(0));
            foreach (var q in P.Clad) Assert.That(q.Tone, Is.InRange(0, 3));
        }

        [Test] public void EveryPiece_StandsOnSolid_NothingFloats()
        {
            var g = D.Grid;
            foreach (var pc in P.Pieces)
            {
                int x = Mathf.FloorToInt(pc.Pos.x), z = Mathf.FloorToInt(pc.Pos.z);
                if (pc.Kind == StKind.Screen || pc.Kind == StKind.Banner) continue;   // hang on a wall, not a floor
                if (pc.Kind == StKind.Leg) x = Mathf.FloorToInt(pc.Pos.x) - 1;
                int top = UndercityState.Top(g, x, z, Mathf.FloorToInt(pc.Pos.y) - 1);   // the highest solid at or under its foot
                Assert.That(Mathf.Abs(top + 1f - pc.Pos.y), Is.LessThan(0.1f), $"{pc.Kind} at {pc.Pos}: floor top {top + 1}");
            }
        }

        [Test] public void EveryFortressMass_StandsOnFourLegs_OnSolidSlab()
        {
            var g = D.Grid; int n = 0;
            foreach (var pc in P.Pieces)
            {
                if (pc.Kind != StKind.Fortress) continue; n++;
                // legs at (+-12.5, +-10) in the piece frame (local x to world z, local z to world -x for yaw 270), scaled
                for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2)
                {
                    float fx = pc.Pos.x - sz * 10f * pc.Scale * pc.ScaleZ, fz = pc.Pos.z + sx * 12.5f * pc.Scale;
                    int top = UndercityState.Top(g, Mathf.FloorToInt(fx), Mathf.FloorToInt(fz), g.H - 1);
                    Assert.That(Mathf.Abs(top + 1f - pc.Pos.y), Is.LessThan(0.35f), $"leg foot at ({fx:0.0}, {fz:0.0})");
                }
                int hx = Mathf.CeilToInt(15f * pc.Scale * pc.ScaleZ), hz = Mathf.CeilToInt(17.4f * pc.Scale);
                for (int x = (int)pc.Pos.x - hx; x <= (int)pc.Pos.x + hx; x += 2) for (int z = (int)pc.Pos.z - hz; z <= (int)pc.Pos.z + hz; z += 2)
                    Assert.That(Mathf.Abs(UndercityState.Top(g, x, z, g.H - 1) + 1f - pc.Pos.y), Is.LessThan(0.35f), $"mass overhangs lower ground at ({x}, {z})");
            }
            Assert.That(n, Is.GreaterThanOrEqualTo(3), "a run of fortress masses along the west edge");
            Assert.That(P.Banners, Is.InRange(1, 4), "a few big banners, not many small ones");
        }

        [Test] public void Screens_StandOnWholeWall_WithStreetInFront()
        {
            var g = D.Grid;
            foreach (var pc in P.Pieces)
            {
                if (pc.Kind != StKind.Screen) continue;
                var f = Quaternion.Euler(0, pc.Yaw, 0) * Vector3.forward;
                int cy = Mathf.FloorToInt(pc.Pos.y + 8f);
                Assert.That(g.Get(Mathf.FloorToInt(pc.Pos.x - f.x * 0.5f), cy, Mathf.FloorToInt(pc.Pos.z - f.z * 0.5f)), Is.Not.EqualTo(0), "wall behind " + pc.Pos);
                Assert.That(g.Get(Mathf.FloorToInt(pc.Pos.x + f.x * 1.5f), cy, Mathf.FloorToInt(pc.Pos.z + f.z * 1.5f)), Is.EqualTo(0), "air in front of " + pc.Pos);
            }
        }

        [Test] public void NothingStandsInAFourteenMetreLane()
        {
            // a street mast's foot is in the 3 m margin of its junction: a building corner within 2.5 m diagonally, the corner cells themselves
            var g = D.Grid;
            foreach (var pc in P.Pieces)
            {
                if (pc.Kind != StKind.Mast) continue;
                if (pc.Pos.y > 1.5f) continue;                            // deck and roof masts are not street masts
                int x = Mathf.FloorToInt(pc.Pos.x), z = Mathf.FloorToInt(pc.Pos.z); bool corner = false;
                for (int dx = -4; dx <= 4; dx++) for (int dz = -4; dz <= 4; dz++) if (g.Get(x + dx, 3, z + dz) != 0) corner = true;
                Assert.IsTrue(corner, "street mast away from a wall at " + pc.Pos);
            }
        }

        [Test] public void ThePalette_HasNoPinkOrCyan()
        {
            foreach (var h in new[] { UndercityState.Gunmetal, UndercityState.GunmetalLift, UndercityState.GunmetalDeep, UndercityState.Concrete, UndercityState.State, UndercityState.Lens })
                Assert.IsFalse(Pinkish(HlPalette.Hex(h)), h);
        }

        [Test] public void ThePodiumBuildingRoles_HaveNoPinkOrCyan()
        {
            int n = 0;
            for (byte i = 1; i < Hardlight.Gen.Ink.Rgb.Length; i++)
            {
                var hex = UndercityState.PodiumRole(i); if (hex == null) continue; n++;
                Assert.IsFalse(Pinkish(HlPalette.Hex(hex)), i + " " + hex);
            }
            Assert.That(n, Is.GreaterThanOrEqualTo(8));
        }

        [Test] public void TheKitMeshes_CarryNoPinkOrCyan()
        {
            var refs = UcStateRefs.Instance;
            if (refs == null || refs.entries.Length == 0) Assert.Ignore("no UcStateRefs yet (Hardlight > Build > Rebuild State Refs)");
            foreach (var e in refs.entries)
            {
                Assert.IsNotNull(e.mesh, e.name);
                foreach (var c in e.mesh.colors) Assert.IsFalse(Pinkish(c.gamma), e.name + " " + c.gamma);
            }
        }

        [Test] public void TheCameraHead_SweepsSlowly_AndNeverChangesColour()
        {
            var c = P.Cams[0];
            float y0 = UndercityStateView.SweepYaw(c, 0f), y1 = UndercityStateView.SweepYaw(c, 0.5f);
            Assert.That(Mathf.Abs(y1 - y0), Is.LessThan(c.Sweep * 2f * Mathf.PI * 0.5f / c.Period + 0.01f), "slow");
            Assert.That(c.Sweep, Is.LessThanOrEqualTo(45f));
            var cone = UndercityStateView.ConeMesh();
            foreach (var col in cone.colors) { Assert.That(col.r, Is.GreaterThan(0.9f)); Assert.That(col.g, Is.GreaterThan(0.9f)); Assert.That(col.b, Is.GreaterThan(0.8f), "a pale warm white, never red"); }
        }

        [Test] public void ScreenWords_AreStateBoardWords_TheFontCovers()
        {
            var font = UndercityPlan.Font;
            foreach (var w in UndercityState.StateWords)
            {
                bool inTable = false; foreach (var sw in SignWords.All) if (sw.Faction == SignFaction.State && sw.En.StartsWith(w.Split(' ')[0])) inTable = true;
                Assert.IsTrue(inTable, w);
                if (font != null && font.Count > 0) Assert.IsTrue(font.Covers(w), w);
            }
        }
    }
}
