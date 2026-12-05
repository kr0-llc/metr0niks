using Hardlight.Runtime;
using NUnit.Framework;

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
    }
}
