using Hardlight.Runtime;
using NUnit.Framework;
using Hardlight.Sim;

namespace Hardlight.Tests
{
    // kr0 2026-12-05: in Netsight vision the mouse looks around; a key 1 to 3 arms a power and only then is the mouse a placement cursor.
    // A left click (PlaceArmed) or the same key again casts it, the right button (CancelArmed) drops it, and either gives the look back.
    public class HardlightVisionPlaceTests
    {
        [Test] public void VisionOpens_LookingNotPlacing()
        {
            var inp = new HlInput(); inp.OpenVision();
            Assert.IsTrue(inp.VisionOn); Assert.IsFalse(inp.Placing, "vision opens with the mouse looking");
        }

        [Test] public void SlotKey_Arms_SameKeyCasts()
        {
            var inp = new HlInput(); inp.OpenVision();
            inp.PressSlot(2);
            Assert.IsTrue(inp.Placing); Assert.AreEqual(2, inp.Armed); Assert.AreEqual(0, inp.PendingSlot, "arming casts nothing");
            inp.PressSlot(2);
            Assert.AreEqual(2, inp.PendingSlot, "the same key again casts"); Assert.IsFalse(inp.Placing, "and the mouse looks again");
        }

        [Test] public void Click_Casts_RightButton_Cancels_OtherKey_Switches()
        {
            var inp = new HlInput(); inp.OpenVision();
            inp.PressSlot(1); inp.PressSlot(3);
            Assert.AreEqual(3, inp.Armed, "another key switches the armed power"); Assert.AreEqual(0, inp.PendingSlot);
            inp.CancelArmed();
            Assert.IsFalse(inp.Placing); Assert.AreEqual(0, inp.PendingSlot, "a cancel casts nothing");
            inp.PressSlot(1); inp.PlaceArmed();
            Assert.AreEqual(1, inp.PendingSlot, "a click casts the armed power"); Assert.IsFalse(inp.Placing);
        }

        [Test] public void NoVision_NoArming_AndClosingDropsIt()
        {
            var inp = new HlInput();
            inp.PressSlot(1); Assert.IsFalse(inp.Placing, "slot keys do nothing outside vision");
            inp.OpenVision(); inp.PressSlot(1); inp.CloseNetsight();
            Assert.AreEqual(0, inp.Armed, "closing vision drops the armed power");
            inp.OpenVision(); Assert.IsFalse(inp.Placing);
        }

        // kr0 report aad459ca: 1, 2 or R outside vision turn it on so the pilot can cast at once.
        [Test] public void QuickSlot_OutsideVision_OpensVisionAndArms_SameKeyCasts()
        {
            var inp = new HlInput();
            inp.QuickSlot(2);
            Assert.IsTrue(inp.VisionOn, "a slot key turns vision on"); Assert.AreEqual(2, inp.Armed); Assert.AreEqual(0, inp.PendingSlot);
            inp.QuickSlot(2);
            Assert.AreEqual(2, inp.PendingSlot, "the same key again casts"); Assert.IsTrue(inp.VisionOn, "vision stays on after the cast");
        }

        [Test] public void QuickSlot_NotWithTheMap_NorWhilePowersHidden()
        {
            var inp = new HlInput(); inp.OpenNetsight();
            inp.QuickSlot(1); Assert.IsFalse(inp.VisionOn, "the map stays the map"); Assert.AreEqual(0, inp.Armed);
            var inp2 = new HlInput();
            inp2.QuickSlot(1, powersHidden: true); Assert.IsFalse(inp2.VisionOn, "First Light's scout keeps the powers hidden"); Assert.AreEqual(0, inp2.Armed);
        }

        [Test] public void QuickTrace_CastsAndOpensVision_ButNotOverTheMap()
        {
            var inp = new HlInput();
            inp.QuickTrace();
            Assert.AreEqual(HlTune.PingSlot, inp.PendingSlot, "R casts Trace"); Assert.IsTrue(inp.VisionOn, "and turns vision on"); Assert.IsFalse(inp.Placing);
            var map = new HlInput(); map.OpenNetsight(); map.QuickTrace();
            Assert.AreEqual(HlTune.PingSlot, map.PendingSlot, "Trace casts from the map too"); Assert.IsFalse(map.VisionOn);
        }

        // kr0 report 775ea897: a hand power that went off closes vision; a denied cast, a partner's cast and Trace leave it open.
        [Test] public void HandCast_ClosesVision_TraceAndDenialDoNot()
        {
            var inp = new HlInput(); inp.OpenVision(); inp.PressSlot(1);
            Assert.IsFalse(inp.CloseVisionOnCast(new HlEvent { Type = HlEv.PowerDenied, A = 0, B = (int)Power.Blackout }, 0), "a denied cast keeps vision");
            Assert.IsFalse(inp.CloseVisionOnCast(new HlEvent { Type = HlEv.PowerCast, A = 1, B = (int)Power.Decoy }, 0), "a partner's cast keeps it");
            Assert.IsFalse(inp.CloseVisionOnCast(new HlEvent { Type = HlEv.PowerCast, A = 0, B = (int)Power.Trace }, 0), "Trace keeps it");
            Assert.IsTrue(inp.VisionOn);
            Assert.IsTrue(inp.CloseVisionOnCast(new HlEvent { Type = HlEv.PowerCast, A = 0, B = (int)Power.Blackout }, 0), "the pilot's own Blackout closes it");
            Assert.IsFalse(inp.VisionOn); Assert.AreEqual(0, inp.Armed);
        }
    }
}
