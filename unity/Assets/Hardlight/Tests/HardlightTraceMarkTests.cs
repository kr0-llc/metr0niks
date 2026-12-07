using Hardlight.Runtime.Feel;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // kr0 report e6da3e19: Trace's yellow blob became a lock-on (corner brackets and a diamond tag) that snaps on, closes in and blinks out.
    public class HardlightTraceMarkTests
    {
        [Test] public void Side_FramesTheBody_WithinBounds()
        {
            Assert.AreEqual(TraceMark.MinSide, TraceMark.Side(0.2f, 0.5f), 1e-4f, "a small drone still gets a readable frame");
            Assert.Greater(TraceMark.Side(2f, 6f), 6f, "the frame is wider than the body");
            Assert.AreEqual(TraceMark.MaxSide, TraceMark.Side(10f, 30f), 1e-4f, "a boss's frame is capped");
        }

        [Test] public void Scale_SnapsIn_ThenClosesAsTheRevealRunsDown()
        {
            Assert.AreEqual(TraceMark.SnapFrom, TraceMark.Scale(0f, 1f, false), 1e-4f, "starts wide");
            Assert.AreEqual(1f, TraceMark.Scale(TraceMark.SnapTime, 1f, false), 1e-4f, "lands on the body");
            Assert.Less(TraceMark.Scale(5f, 0.1f, false), TraceMark.Scale(5f, 0.9f, false), "closes in as it runs out");
            Assert.AreEqual(1f, TraceMark.Scale(0f, 1f, true), 1e-4f, "reduced effects: no snap");
        }

        [Test] public void Blinks_OnlyAtTheEnd_AndNeverWhenReduced()
        {
            for (float t = 0; t < 1f; t += 0.05f) Assert.IsTrue(TraceMark.Shown(5f, t, false), "steady while time is left");
            bool off = false; for (float t = 0; t < 1f; t += 0.02f) off |= !TraceMark.Shown(1f, t, false);
            Assert.IsTrue(off, "blinks in the last seconds");
            for (float t = 0; t < 1f; t += 0.02f) Assert.IsTrue(TraceMark.Shown(1f, t, true), "reduced effects hold it steady");
        }
    }
}
