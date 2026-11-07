using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Garage;
using NUnit.Framework;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // Garage rework (BOARD.md "Hardlight garage rework and contracts in pause: plan"), the garage mech: one rule per test.
    public class HardlightGarageViewTests
    {
        GarageMech gm; GameObject root;

        [SetUp] public void Make() { root = new GameObject("garage"); gm = GarageMech.Create(root.transform); }
        [TearDown] public void Drop() { Object.DestroyImmediate(root); }

        static int Renderers(GarageMech g) => g.Mech.GetComponentsInChildren<Renderer>(true).Length;

        [Test]
        public void ShownLoadout_PutsTheSelectedPartInItsSlot_AndKeepsTheRest()
        {
            var fitted = Loadout.Starter(); fitted.Fitted[(int)Slot.Legs] = "strider";
            var l = GarageMech.Shown(fitted, Slot.ArmL, "plasma");
            Assert.AreEqual("plasma", l.Fitted[(int)Slot.ArmL]);
            Assert.AreEqual("strider", l.Fitted[(int)Slot.Legs]);
            Assert.AreEqual("pile", fitted.Fitted[(int)Slot.ArmL], "the fitted set is not changed");
        }

        [Test]
        public void APreview_ChangesTheGarageMech_AndSaysItIsAPreview()
        {
            gm.Show(Loadout.Starter(), Slot.ArmL, false);
            var starter = gm.Mech; int before = Renderers(gm);
            Assert.IsTrue(gm.Show(GarageMech.Shown(Loadout.Starter(), Slot.ArmL, "plasma"), Slot.ArmL, true));
            Assert.AreNotSame(starter, gm.Mech);
            Assert.Greater(Renderers(gm), before);
            Assert.IsTrue(gm.Previewing);
            Assert.IsFalse(starter.gameObject.activeSelf, "only one mech is on show");
        }

        [Test]
        public void FittingThePreviewedPart_KeepsTheSameMech_AndClearsPreviewing()
        {
            var l = GarageMech.Shown(Loadout.Starter(), Slot.ArmR, "shotgun");
            gm.Show(l, Slot.ArmR, true); var shown = gm.Mech; int builds = gm.Builds;
            Assert.IsFalse(gm.Show(l, Slot.ArmR, false));
            Assert.AreSame(shown, gm.Mech); Assert.AreEqual(builds, gm.Builds); Assert.IsFalse(gm.Previewing);
        }

        [Test]
        public void ClickingBackToAPartShownBefore_UsesTheCachedMech()
        {
            gm.Show(Loadout.Starter(), Slot.ArmR, false); var starter = gm.Mech;
            gm.Show(GarageMech.Shown(Loadout.Starter(), Slot.ArmR, "rail"), Slot.ArmR, true);
            int builds = gm.Builds;
            gm.Show(Loadout.Starter(), Slot.ArmR, false);
            Assert.AreSame(starter, gm.Mech); Assert.AreEqual(builds, gm.Builds);
            Debug.Log($"[GarageMech] last rebuild {gm.LastBuildMs:0.0} ms (cache budget {GarageMech.CacheAboveMs} ms)");
        }

        static IEnumerable<Loadout> Distinct(int skip, int n)
        {
            string[] r = { "minigun", "shotgun", "rail" }, l = { "pile", "plasma", "buster", "winch" }, g = { "jets", "strider", "treads" }, re = { "mk1", "mk2", "mk3", "fusion" };
            int k = 0;
            foreach (var a in r) foreach (var b in l) foreach (var c in g) foreach (var d in re)
                    {
                        if (k++ < skip) continue;
                        if (n-- <= 0) yield break;
                        var o = Loadout.Starter();
                        o.Fitted[(int)Slot.ArmR] = a; o.Fitted[(int)Slot.ArmL] = b; o.Fitted[(int)Slot.Legs] = c; o.Fitted[(int)Slot.Reactor] = d;
                        yield return o;
                    }
        }

        [Test]
        public void TwentyRebuilds_LeakNoMechsAndNoMaterials()
        {
            foreach (var l in Distinct(0, 20)) gm.Show(l, Slot.ArmR, true);
            int before = PrivateMaterials();                  // six cached mechs' worth (the shared ink materials are cached by colour, once)
            foreach (var l in Distinct(20, 20)) gm.Show(l, Slot.ArmR, true);
            Assert.LessOrEqual(gm.CachedCount, GarageMech.MaxCached);
            Assert.LessOrEqual(gm.Turntable.childCount, GarageMech.MaxCached);
            Assert.LessOrEqual(PrivateMaterials(), before, "an evicted mech takes its own materials with it");
        }

        static int PrivateMaterials()
        {
            int n = 0;
            foreach (var m in Resources.FindObjectsOfTypeAll<Material>()) if (GarageMech.IsPrivate(m)) n++;
            return n;
        }

        [Test]
        public void TheCameraNudge_PointsAtTheChosenSlotsSide()
        {
            Assert.Less(GarageMech.SlotPoint(Slot.ArmR).x, 0f, "the light gun is on the rig's left arm");
            Assert.Greater(GarageMech.SlotPoint(Slot.ArmL).x, 0f, "the heavy is on the rig's right arm");
            Assert.Less(GarageMech.SlotPoint(Slot.Legs).y, GarageMech.SlotPoint(Slot.Shoulder).y);
        }
    }
}
