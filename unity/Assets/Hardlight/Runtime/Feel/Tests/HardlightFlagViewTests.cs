using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The crew Flag's view rules (FlagView / FlagPins; GDD-D91, not Ping): one pin per Serial, fades by how a flag ended, the edge arrow
    // stays on screen, the chirp is silent while fast-forwarding and quieter for the partner.
    public class HardlightFlagViewTests
    {
        static Flag F(int serial, int slot = 0) => new Flag { Serial = serial, Slot = slot, Kind = FlagKind.Here, PlacedTick = 0 };
        static PilotInput Here(float x, float z) => PilotInput.Make(0, 0, x, 0, z, 0).WithFlag((byte)FlagKind.Here, 0);

        [Test]
        public void Pins_OnePerSerial_AcrossPlacedAndSync()
        {
            var pins = new FlagPins(); var a = F(7);
            pins.Placed(a, 0f);
            pins.Sync(new List<Flag> { a }, 0.1f);
            pins.Placed(a, 0.2f);                                     // the frame copy of my echo keeps the Serial: no second marker
            Assert.AreEqual(1, pins.Count);
            pins.Sync(new List<Flag> { a, F(8) }, 0.3f);
            Assert.AreEqual(2, pins.Count, "a new Serial is a new pin");
        }

        [Test]
        public void Pins_GoneFlagFadesThenIsRemoved()
        {
            var pins = new FlagPins(); var a = F(3);
            pins.Sync(new List<Flag> { a }, 0f);
            pins.Ended(a, FlagEnd.Expired, 1f);
            pins.Sync(new List<Flag>(), 1f + FlagPins.FadeFor(FlagEnd.Expired) * 0.5f);
            Assert.AreEqual(1, pins.Count, "still fading");
            Assert.That(FlagPins.Alpha(pins.Pins[0], 1.15f, FlagBoard.Life), Is.LessThan(1f));
            pins.Sync(new List<Flag>(), 1f + FlagPins.FadeFor(FlagEnd.Expired) + 0.01f);
            Assert.AreEqual(0, pins.Count, "removed once the fade ends");
        }

        [Test]
        public void Pins_FlagGoneWithoutEnded_StillGoes()
        {
            var pins = new FlagPins();
            pins.Sync(new List<Flag> { F(1) }, 0f);
            pins.Sync(new List<Flag>(), 0.01f);                         // the board was cleared (a restart): no Ended came
            Assert.IsTrue(pins.Pins[0].Ending);
            pins.Sync(new List<Flag>(), 1f);
            Assert.AreEqual(0, pins.Count);
        }

        [Test]
        public void Pins_HiddenFlagThatComesBack_Revives()
        {
            var pins = new FlagPins(); var a = F(4);
            pins.Sync(new List<Flag> { a }, 0f);
            pins.Ended(a, FlagEnd.Removed, 0.5f);                       // an echo hid it
            pins.Sync(new List<Flag> { a }, 0.55f);                     // the echo was lost: the flag is back
            Assert.AreEqual(1, pins.Count); Assert.IsFalse(pins.Pins[0].Ending);
        }

        [Test]
        public void Pins_BurstOnlyOnAFreshPlace()
        {
            var pins = new FlagPins();
            var fresh = pins.Placed(F(1), 0f);
            pins.Sync(new List<Flag> { F(2) }, 0f);                     // found by Sync (a fast-forward): no burst
            Assert.That(FlagPins.Burst(fresh, 0.05f, false, out _), Is.GreaterThan(0f));
            Assert.AreEqual(0f, FlagPins.Burst(pins.Find(2), 0.05f, false, out _));
            Assert.AreEqual(0f, FlagPins.Burst(fresh, 0.05f, true, out _), "reduced effects: no burst");
        }

        [Test]
        public void EdgeArrow_OffScreenFlagIsClampedInsideTheScreen()
        {
            float w = 1920, h = 1080, m = FlagPins.EdgeMargin;
            var far = new[] { new Vector3(-5000, 540, 10), new Vector3(9000, 300, 10), new Vector3(960, 7000, 10), new Vector3(400, 200, -10), new Vector3(960, 540, -10) };
            foreach (var sp in far)
            {
                Assert.IsTrue(FlagPins.Edge(sp, w, h, out var pos, out _), "off screen or behind: an arrow");
                Assert.That(pos.x, Is.InRange(m - 0.5f, w - m + 0.5f), sp.ToString());
                Assert.That(pos.y, Is.InRange(m - 0.5f, h - m + 0.5f), sp.ToString());
            }
        }

        [Test]
        public void EdgeArrow_PointsTheWayToTurn()
        {
            FlagPins.Edge(new Vector3(-5000, 540, 10), 1920, 1080, out _, out float left);
            FlagPins.Edge(new Vector3(-5000, 540, -10), 1920, 1080, out _, out float behind);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(left, 180f)), Is.LessThan(1f), "a flag off to the left points left");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(behind, 0f)), Is.LessThan(1f), "behind on the left: turn right (mirrored)");
        }

        [Test]
        public void TopClamp_APinNearTheTopStaysOnScreen()
        {
            Assert.IsFalse(FlagPins.TopClamp(500f, 1080f, out _), "room for the stem, diamond and words");
            Assert.IsTrue(FlagPins.TopClamp(1060f, 1080f, out float y));
            Assert.That(y, Is.LessThanOrEqualTo(1080f - FlagPins.EdgeMargin));
        }

        [Test]
        public void EdgeArrow_NoneOnScreen()
        {
            Assert.IsFalse(FlagPins.Edge(new Vector3(900, 500, 30), 1920, 1080, out var pos, out _));
            Assert.AreEqual(new Vector2(900, 500), pos);
        }

        [Test]
        public void Chirp_NoneWhenTheBoardIsSilent()
        {
            var r = new Raid(77, 1, false); var board = new FlagBoard(); var pins = new FlagPins();
            int chirps = 0;
            board.Placed += f => { if (pins.Chirp(f, board.Silent, 0, Time.realtimeSinceStartup + chirps, out _, out _)) chirps++; };
            board.Silent = true; board.Feed(1000, new[] { Here(10, 10) }, r); board.Silent = false;
            Assert.AreEqual(1, board.Count, "the board still places it");
            Assert.AreEqual(0, chirps, "fast-forwarding: no chirp");
            board.Feed(1100, new[] { Here(60, 60) }, r);
            Assert.AreEqual(1, chirps, "a live press chirps");
        }

        [Test]
        public void Chirp_PartnerQuieterAndLower()
        {
            Assert.That(FlagPins.ChirpVolume(false, 1, 0), Is.LessThan(FlagPins.ChirpVolume(false, 0, 0)));
            Assert.AreEqual(0f, FlagPins.ChirpVolume(true, 0, 0));
            var pins = new FlagPins();
            pins.Chirp(F(1, 1), false, 0, 0f, out _, out float pitch);
            Assert.That(pitch, Is.LessThan(1f));
        }

        [Test]
        public void Chirp_AtMostOneIn120Ms()
        {
            var pins = new FlagPins();
            Assert.IsTrue(pins.Chirp(F(1), false, 0, 0f, out _, out _));
            Assert.IsFalse(pins.Chirp(F(2), false, 0, 0.05f, out _, out _), "a second flag 50 ms later: one chirp");
            Assert.IsTrue(pins.Chirp(F(3), false, 0, 0.2f, out _, out _));
        }

        [Test]
        public void Chirp_ClipIsShortAndNotPingCast()
        {
            var c = HlSynth.FlagChirp(); var ping = HlSynth.Build(Sfx.PingCast);
            Assert.That(c.length, Is.LessThan(0.25f), "a short call");
            Assert.That(c.length, Is.LessThan(ping.length * 0.6f), "much shorter than Ping's ring");
            Object.DestroyImmediate(c); Object.DestroyImmediate(ping);
        }
    }
}
