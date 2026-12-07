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

        static List<Rect> Panels() { var l = new List<Rect>(); HudKeepOut.Rects(Canvas, l, -1f, false); return l; }   // the box at its tallest, no boss bar

        [Test]
        public void HudKeep_OnByDefault_OffInLookOld()
        {
            Assert.IsTrue(LookProfile.HudKeep);
            LookProfile.SetAll(false); Assert.IsFalse(LookProfile.HudKeep);
        }

        [Test]
        public void Panels_AreTheColumnsTheCallsBandThePodChipTheBottomLeftBlockTheTilesAndTheRadar()   // GDD-D272 item 12
        {
            var p = Panels();
            Assert.AreEqual(7, p.Count);
            Assert.AreEqual(new Rect(0f, 1080f - 238f, 690f, 238f), p[0], "the top-left column: scrap plate and comms, 690 x 238");
            Assert.IsTrue(p[0].Contains(new Vector2(200f, 1000f)), "the scrap plate"); Assert.IsTrue(p[0].Contains(new Vector2(600f, 1080f - 220f)), "down to the comms card");
            Assert.IsTrue(p[1].Contains(new Vector2(960f, 1040f)), "the calls band"); Assert.AreEqual(100f, p[1].height, 0.01f); Assert.AreEqual(580f, p[1].width, 0.01f);
            Assert.IsTrue(p[2].Contains(new Vector2(1800f, 1000f)), "the Alert Level panel"); Assert.IsTrue(p[2].Contains(new Vector2(1700f, 1080f - 480f)), "down to the box at its tallest");
            Assert.AreEqual(450f, p[2].width, 0.01f, "400 + 40 + Gap"); Assert.AreEqual(500f, p[2].height, 0.01f, "capped at 490 + Gap");
            Assert.IsTrue(p[3].Contains(new Vector2(960f, 30f)), "the pod chip, bottom centre (GDD-D253)");
            Assert.IsTrue(p[4].Contains(new Vector2(200f, 200f)), "the vitals, bottom left (GDD-D253)"); Assert.IsTrue(p[4].Contains(new Vector2(200f, 400f)), "and the effect chips over them");
            Assert.IsTrue(p[5].Contains(new Vector2(450f, 85f)), "the power tiles under them");
            Assert.IsTrue(p[6].Contains(new Vector2(1760f, 170f)), "the minimap radar, bottom right");
            foreach (var r in p) Assert.IsFalse(r.Contains(new Vector2(960f, 540f)), "never the middle of the frame");
            var boss = new List<Rect>(); HudKeepOut.Rects(Canvas, boss, 260f, true);
            Assert.AreEqual(240f, boss[1].height, 0.01f, "the calls band reaches under the docked boss bar");
            Assert.AreEqual(270f, boss[2].height, 0.01f, "the column hugs a short box (260 + Gap)");
        }

        [Test]
        public void ARelayMarker_InTheColumn_IsPushedOutOfIt()   // GDD-D272 item 12: a relay marker at (1700, 250 down) leaves the column
        {
            var moved = HudKeepOut.Push(RelayFx.MarkerRect(new Vector2(1700f, 1080f - 250f)), Canvas, Panels());
            Assert.LessOrEqual(moved.yMax, Panels()[2].yMin + 1e-3f, "under the column's foot");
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
            // review M5: the line rides the live combo (under the box's foot); with a usual box (three rows, foot about 380) it sits under the combo
            float box = 380f, comboFoot = HlHud.ComboYFor(box) - 162f - 15f;   // the STILL line is the combo's lowest row (px from the canvas top, negative down)
            Assert.Less(HlPodHud.LostYFor(box) + 22f, comboFoot, "the 44 pt line's top is below the combo's foot");
            foreach (var canvas in new[] { new Vector2(1920f, 1080f), new Vector2(2520f, 1080f), new Vector2(1920f, 1200f) })
                for (float b = ObjectivesBox.Top; b <= ObjectivesBox.MaxBottom; b += 10f)
                {
                    float y = HlPodHud.LostYFor(b);   // px from the top, negative down; right-aligned 44 px in, about 600 wide
                    var line = new Rect(canvas.x - 44f - 600f, canvas.y + y - 22f, 600f, 44f);
                    Assert.IsFalse(line.Overlaps(MinimapRadar.RectIn(canvas)), canvas + " box foot " + b + ": the line is clear of the radar");
                    Assert.Greater(y - 22f, -1080f + 240f, "and still above the pod chip at the bottom");
                }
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
