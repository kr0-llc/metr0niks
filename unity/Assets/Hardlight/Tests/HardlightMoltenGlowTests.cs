using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // F3 molten glow (tech-artist 2026-11-24; HlMoltenGlow, Hardlight/Molten): shown only under `look smog` on the Foundry; with smog off nothing is built and
    // nothing draws. Pools stand only on a Pour hazard's own rect and only while it is armed. One mesh, one renderer, one material (one draw), halved on web.
    // View only: nothing here touches the sim.
    public class HardlightMoltenGlowTests
    {
        readonly List<GameObject> made = new List<GameObject>();
        [SetUp] public void On() { LookProfile.SetAll(true); LookProfile.Smog = false; }
        [TearDown] public void Off() { LookProfile.SetAll(true); LookProfile.Smog = false; foreach (var g in made) if (g != null) Object.DestroyImmediate(g); made.Clear(); }

        static ConvoyHazard Haz(HazardKind kind, int x0, int z0, int x1, int z1, HazardState st = HazardState.Armed)
            => new ConvoyHazard { State = st, Rec = new ConvoyHazardRec { Kind = kind, Rects = new[] { new HazardRect { X0 = x0, Z0 = z0, X1 = x1, Z1 = z1, Y = 2f } } } };

        static MoltenSites Sites(IList<ConvoyHazard> hz, bool web = false, int[] hook = null, IList<Mark> marks = null)
            => MoltenSites.Collect(marks, 4, hook, null, hz, (x, z, y) => 0f, null, web);

        [Test] public void Wanted_OnlyOnTheFoundry_UnderSmog_NeverOnLow()
        {
            Assert.IsTrue(MoltenRules.Wanted(true, true, false));
            Assert.IsFalse(MoltenRules.Wanted(true, false, false), "smog off: today's game");
            Assert.IsFalse(MoltenRules.Wanted(false, true, false), "not the Foundry");
            Assert.IsFalse(MoltenRules.Wanted(true, true, true), "quality low");
            Assert.IsFalse(HlDayNight.SmogFor(true, false), "smog off (the setup turns the default off)");
        }

        [Test] public void Pools_StandOnlyOnPourHazardRects_ScaledInsideThem()
        {
            var hz = new List<ConvoyHazard> { Haz(HazardKind.Pour, 10, 20, 30, 40), Haz(HazardKind.Drop, 50, 50, 60, 60), Haz(HazardKind.Pour, 100, 100, 112, 108) };
            var s = Sites(hz);
            Assert.AreEqual(2, s.Pools.Count, "the drop hazard has no pool");
            foreach (var p in s.Pools)
            {
                var r = hz[p.Hazard].Rec.Rects[0];
                Assert.AreEqual(HazardKind.Pour, hz[p.Hazard].Rec.Kind);
                Assert.That(p.Centre.x - p.Half.x, Is.GreaterThanOrEqualTo(r.X0)); Assert.That(p.Centre.x + p.Half.x, Is.LessThanOrEqualTo(r.X1));
                Assert.That(p.Centre.z - p.Half.y, Is.GreaterThanOrEqualTo(r.Z0)); Assert.That(p.Centre.z + p.Half.y, Is.LessThanOrEqualTo(r.Z1));
                Assert.That(p.Centre.y, Is.GreaterThan(r.Y).And.LessThan(r.Y + 0.5f), "lies on the hazard's floor");
            }
            Assert.AreEqual(0, Sites(null).Pools.Count, "no hazards, no pools");
        }

        [Test] public void Pools_AreCappedAndHalvedOnWeb()
        {
            var hz = new List<ConvoyHazard>(); for (int i = 0; i < 20; i++) hz.Add(Haz(HazardKind.Pour, i * 20, 0, i * 20 + 10, 10));
            Assert.AreEqual(MoltenRules.MaxPools, Sites(hz).Pools.Count);
            Assert.AreEqual(MoltenRules.MaxPoolsWeb, Sites(hz, true).Pools.Count);
            Assert.AreEqual(MoltenRules.MaxPools / 2, MoltenRules.MaxPoolsWeb); Assert.AreEqual(MoltenRules.MaxShafts / 2, MoltenRules.MaxShaftsWeb);
        }

        [Test] public void Pools_ShowOnlyWhileArmed() { Assert.IsTrue(MoltenRules.PoolShows(HazardState.Armed)); foreach (var s in new[] { HazardState.Tell, HazardState.Live, HazardState.Spent }) Assert.IsFalse(MoltenRules.PoolShows(s)); }

        [Test] public void VatMarks_BecomeMouths_AndShareShafts_AndTheCraneGetsAPour()
        {
            var marks = new List<Mark> { new Mark(MarkKind.Vat, 174, 14, 88), new Mark(MarkKind.Vat, 182, 14, 88), new Mark(MarkKind.Vat, 218, 14, 88), new Mark(MarkKind.Vat, 226, 14, 88), new Mark(MarkKind.Relay, 5, 0, 5) };
            var s = Sites(null, false, new[] { 230, 14, 66 }, marks);
            Assert.AreEqual(4, s.Faces.Count, "one mouth a vat, nothing for other marks");
            Assert.AreEqual(19.4f, s.Faces[0].Centre.y, 1e-3f, "over the vat rim: deck + 4 m + the lift");
            Assert.AreEqual(1, s.Pours.Count); Assert.Less(s.Pours[0].Bottom.y, s.Pours[0].Top.y);
            Assert.That(s.Shafts.Count, Is.InRange(3, MoltenRules.MaxShafts), "the crane and two vat pairs");
            Assert.AreEqual(0, s.Pools.Count, "scenery floor glow only under a hazard");
            Assert.That(Sites(null, true, new[] { 230, 14, 66 }, marks).Shafts.Count, Is.LessThanOrEqualTo(MoltenRules.MaxShaftsWeb));
            Assert.That(Sites(null, true, null, marks).Faces.Count, Is.LessThanOrEqualTo(MoltenRules.MaxFacesWeb));
        }

        [Test] public void TapHoles_StandOnTheFurnace_ThreeFaces()
        {
            var l = new List<HotFace>(); FoundryHeroes.TapFaces(l);
            Assert.AreEqual(3, l.Count);
            foreach (var f in l) { Assert.Greater(f.Half.x, 0f); Assert.AreEqual(0f, f.Normal.y, "upright on a wall"); }
        }

        [Test] public void Sync_SmogOff_BuildsNothing_SmogOn_BuildsOneMeshOneMaterial_PoolsFollowTheHazard()
        {
            var raid = new Raid(RaidSpec.Convoy(2), 4, 1, true, 4);
            var m = raid.Mechs[0]; int ix = Mathf.FloorToInt(m.X) + 20, iz = Mathf.FloorToInt(m.Z);
            raid.SetConvoyMap(new ConvoyMap { Doors = new ConvoyDoorRec[0], Hazards = new[] { new ConvoyHazardRec { Id = 1, Kind = HazardKind.Pour, TX = ix, TY = m.Y + 4f, TZ = iz, TW = 3f, TH = 3f, TD = 3f, Rects = new[] { new HazardRect { X0 = ix - 5, Z0 = iz - 5, X1 = ix + 5, Z1 = iz + 5, Y = m.Y } } } } });
            var go = new GameObject("molten test"); made.Add(go); var g = go.AddComponent<HlMoltenGlow>();
            g.Sync(raid, true, false, false, false, null);
            Assert.IsNull(g.Mesh, "smog off: no molten mesh"); Assert.IsFalse(g.Shown);
            g.Sync(raid, true, true, true, false, null); Assert.IsFalse(g.Shown, "quality low: none");
            g.Sync(raid, true, true, false, false, null);
            if (g.Material == null) Assert.Ignore("Hardlight/Molten is not in this player's shader refs");
            Assert.IsNotNull(g.Mesh); Assert.AreEqual(1, g.PoolQuads); Assert.AreEqual(1f, g.PoolCoverNow(0));
            Assert.AreEqual(g.Quads * 4, g.Mesh.vertexCount, "flat quads only");
            Assert.IsNotNull(g.Pass, "one pass, one DrawMesh, one material"); Assert.AreEqual(g.Quads * 6, g.Mesh.triangles.Length);
            raid.Hazards[0].State = HazardState.Live; g.Sync(raid, true, true, false, false, null);
            Assert.AreEqual(0f, g.PoolCoverNow(0), "the hazard burns: the scenery pool is gone, the hazard's own FX remain");
            g.Sync(raid, true, false, false, false, null); Assert.IsFalse(g.Shown, "smog off again hides it");
        }

        [Test] public void Bloom_AndDayGain_UnderSmog()
        {
            Assert.AreEqual(1.05f, HlLook.SmogDayBloomThreshold); Assert.AreEqual(0.95f, HlLook.SmogDayBloomIntensity);
            Assert.AreEqual(HlLook.KitBandDayGain, HlLook.KitGlowGain(0f, HlLook.KitAlwaysLit, true, false, false), "smog off: as it was");
            Assert.AreEqual(1f, HlLook.KitGlowGain(0f, HlLook.KitAlwaysLit, true, false, true), "smog: the amber band holds by day");
            Assert.AreEqual(HlLook.KitWinDayGain, HlLook.KitGlowGain(0f, HlLook.KitRollAlpha(3), true, false, true), "a scheduled window keeps its day gain");
            Assert.AreEqual(HlLook.KitGlowGain(1f, HlLook.KitAlwaysLit, true, false), HlLook.KitGlowGain(1f, HlLook.KitAlwaysLit, true, false, true), "night is the same");
        }
    }
}
