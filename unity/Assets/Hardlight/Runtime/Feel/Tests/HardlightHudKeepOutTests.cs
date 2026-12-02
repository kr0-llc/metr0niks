using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Mission;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // P3 look (Undercity polish round, deep playtest DP-15: markers under the Crackdown panel, labels stacked): the HUD's panels as keep-out rects
    // (HudKeepOut), pod edge arrows and labels pushed out of them, labels spread off each other, and the strip box default for the shaders.
    public class HardlightHudKeepOutTests
    {
        static readonly Vector2 Canvas = new Vector2(1920f, 1080f);
        [SetUp] public void Up() => LookProfile.SetAll(true);
        [TearDown] public void Down() => LookProfile.SetAll(true);

        static List<Rect> Panels() { var l = new List<Rect>(); HudKeepOut.Rects(Canvas, l); return l; }

        [Test]
        public void HudKeep_OnByDefault_OffInLookOld()
        {
            Assert.IsTrue(LookProfile.HudKeep);
            LookProfile.SetAll(false); Assert.IsFalse(LookProfile.HudKeep);
        }

        [Test]
        public void Panels_AreTheColumnTheStripTheCrackdownColumnThePodChipTheVitalsTheCastStripAndTheRadar()
        {
            var p = Panels();
            Assert.AreEqual(7, p.Count);
            Assert.IsTrue(p[0].Contains(new Vector2(200f, 1000f)), "the top-left column (partner card, effects, comms)");
            Assert.IsTrue(p[0].Contains(new Vector2(600f, 1080f - 470f)), "down to the comms card");
            Assert.IsTrue(p[1].Contains(new Vector2(960f, 1040f)), "the objective strip");
            Assert.IsTrue(p[2].Contains(new Vector2(1800f, 1000f)), "the Crackdown plate");
            Assert.IsTrue(p[3].Contains(new Vector2(960f, 30f)), "the pod chip, bottom centre (GDD-D253)");
            Assert.IsTrue(p[4].Contains(new Vector2(200f, 200f)), "the vitals, bottom left (GDD-D253)");
            Assert.IsTrue(p[5].Contains(new Vector2(600f, 85f)), "the cast strip under them");
            Assert.IsTrue(p[6].Contains(new Vector2(1760f, 170f)), "the minimap radar, bottom right");
            foreach (var r in p) Assert.IsFalse(r.Contains(new Vector2(960f, 540f)), "never the middle of the frame");
        }

        [Test]
        public void ALabelUnderTheCrackdownPanel_DropsBelowIt()
        {
            var p = Panels(); var crack = p[2];
            var box = new Rect(1700f, 1010f, 160f, 34f);
            var moved = HudKeepOut.Push(box, Canvas, p);
            foreach (var r in p) Assert.IsFalse(moved.Overlaps(r), "clear of " + r);
            Assert.LessOrEqual(moved.yMax, crack.yMin);
            var low = HudKeepOut.Push(new Rect(1500f, 20f, 300f, 34f), Canvas, p);
            Assert.GreaterOrEqual(low.yMin, p[3].yMax, "the pod chip sends it up");
        }

        [Test]
        public void CameraMarker_OnTheTopRightEdge_KeepsItsBoxOutOfTheAlertAndScrapPlates()   // QA 2026-11-30 (shots 16, 17)
        {
            var raw = new Vector2(1860f, 1040f);   // the clamped edge point, top right
            var pos = PodWatch.KeepOutBox(raw, 1920f, 1080f, LiberationLook.CamBoxHalfW, LiberationLook.CamBoxHalfH);
            var box = new Rect(pos.x - LiberationLook.CamBoxHalfW, pos.y - LiberationLook.CamBoxHalfH, LiberationLook.CamBoxHalfW * 2f, LiberationLook.CamBoxHalfH * 2f);
            foreach (var r in Panels()) Assert.IsFalse(box.Overlaps(r), "marker box " + box + " on " + r);
            Assert.AreEqual(raw.x, pos.x, 1e-3f, "it slides down the edge, not along it");
        }

        [Test]
        public void PodsLostLine_SitsUnderTheComboColumn()   // QA 2026-11-30 (shots 25, 58): "1 POD LOST" printed over COMBO X4
        {
            float comboFoot = HlHud.ComboY - 162f - 15f;   // the STILL line is the combo's lowest row (px from the canvas top, negative down)
            Assert.Less(HlPodHud.LostY + 22f, comboFoot, "the 44 pt line's top is below the combo's foot");
            Assert.Greater(HlPodHud.LostY - 22f, -1080f + 240f, "and still above the pod chip at the bottom");
        }

        [Test]
        public void PodArrow_InTheTopRightCorner_LeavesEveryPanel()
        {
            Assert.IsTrue(PodWatch.EdgeArrow(new Vector3(3000f, 2000f, 10f), 1920f, 1080f, 40f, out var edge, out _));
            var pos = PodWatch.KeepOut(edge, 1920f, 1080f);   // the pod HUD's push (the sniper's arrow, through EdgeArrow alone, keeps its bearing)
            foreach (var r in Panels()) Assert.IsFalse(r.Contains(pos), "arrow at " + pos + " in " + r);
            LookProfile.Set("hudkeep", false);
            var kept = PodWatch.KeepOut(new Vector2(1800f, 1000f), 1920f, 1080f);
            Assert.Less(kept.y, 1000f, "KeepOut itself always moves it; the switch gates the call");
        }

        [Test]
        public void PodLabel_OnThePanelOrOnAnotherLabel_MovesClear()
        {
            var at = HlPodHud.KeepLabel(new Vector2(960f, 1050f), 200f, Canvas);
            var box = new Rect(at.x - 100f, at.y - HlPodHud.LabelH * 0.5f, 200f, HlPodHud.LabelH);
            foreach (var r in Panels()) Assert.IsFalse(box.Overlaps(r));
            var placed = new List<Rect> { new Rect(900f, 500f, 200f, 34f) };
            var spread = HudKeepOut.Spread(new Rect(950f, 510f, 200f, 34f), placed);
            Assert.IsFalse(spread.Overlaps(placed[0]), "stacked labels spread");
        }

        [Test]
        public void VaultMarker_OutsideALiberation_IsAlwaysAllowed()
        {
            Assert.IsTrue(VaultFx.MarkerAllowed(null, 0, true));
            Assert.IsTrue(VaultFx.MarkerAllowed(new Hardlight.Sim.Raid(Hardlight.Sim.HlTune.Seed, 1, waves: false), 0, true), "a plain raid: every vault may be marked");
        }
    }
}
