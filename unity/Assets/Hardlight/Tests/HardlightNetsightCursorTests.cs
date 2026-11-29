using NUnit.Framework;
using UnityEngine;
using Hardlight.Runtime;

namespace Hardlight.Tests
{
    // Netsight view input (kr0 web reports 6b2b2e6c, a305dfe9): north-up map, selector = raw pointer pixel mapped to the ground.
    public class HardlightNetsightCursorTests
    {
        static readonly Vector2 Scr = new Vector2(1600, 900);
        static readonly Vector3 Feet = new Vector3(100, 0, 120);

        [Test] public void OverviewIsNorthUp_YawZero_ForwardPointsPlusZ()
        {
            var f = NetsightBlend.OverviewRotation * Vector3.forward;
            Assert.AreEqual(0f, NetsightBlend.OverviewYaw);
            Assert.AreEqual(0f, f.x, 1e-5f); Assert.Greater(f.z, 0.4f); Assert.Less(f.y, 0f);
        }

        [Test] public void ScreenCentre_IsThePanTarget()
        {
            var p = NetsightBlend.CursorFromScreen(null, Feet, Vector2.zero, 1f, Scr * 0.5f, Scr);
            var q = NetsightBlend.CursorFromScreen(null, Feet, new Vector2(30, -20), 1f, Scr * 0.5f, Scr);
            Assert.AreEqual(p.x + 30, q.x, 1e-2f);
            Assert.AreEqual(p.z - 20, q.z, 1e-2f);
        }

        [Test] public void ScreenRight_IsEast_ScreenUp_IsNorth()
        {
            var c = NetsightBlend.CursorFromScreen(null, Feet, Vector2.zero, 1f, Scr * 0.5f, Scr);
            var r = NetsightBlend.CursorFromScreen(null, Feet, Vector2.zero, 1f, Scr * 0.5f + new Vector2(200, 0), Scr);
            var u = NetsightBlend.CursorFromScreen(null, Feet, Vector2.zero, 1f, Scr * 0.5f + new Vector2(0, 200), Scr);
            Assert.Greater(r.x, c.x + 1f); Assert.AreEqual(c.z, r.z, 1e-2f);
            Assert.Greater(u.z, c.z + 1f); Assert.AreEqual(c.x, u.x, 1e-2f);
        }

        [Test] public void Cursor_IsAPureFunctionOfThePixel_AndReachesFarFromTheMech()
        {
            var a = NetsightBlend.CursorFromScreen(null, Feet, Vector2.zero, 1f, new Vector2(100, 450), Scr);
            var b = NetsightBlend.CursorFromScreen(null, Feet, Vector2.zero, 1f, new Vector2(1500, 450), Scr);
            Assert.Greater(b.x - a.x, 80f, "across the screen the selector spans well past any mech tether");
            Assert.AreEqual(a, NetsightBlend.CursorFromScreen(null, Feet, Vector2.zero, 1f, new Vector2(100, 450), Scr), "no smoothing state");
        }

        [Test] public void ClampScreen_KeepsPixelOnScreen_AndPushesOnlyAtEdges()
        {
            var px = new Vector2(-50, 450);
            var push = HlInput.ClampScreen(ref px, Scr);
            Assert.AreEqual(0f, px.x); Assert.Less(push.x, 0f); Assert.AreEqual(0f, push.y);
            px = new Vector2(800, 450);
            Assert.AreEqual(Vector2.zero, HlInput.ClampScreen(ref px, Scr), "the middle of the screen never pans");
        }

        [Test] public void RawDelta_IsUnscaled_AndDropsNaN()
        {
            Assert.AreEqual(new Vector2(12, -7), HlInput.FilterDelta1To1(new Vector2(12, -7)));
            Assert.AreEqual(Vector2.zero, HlInput.FilterDelta1To1(new Vector2(float.NaN, 1)));
        }
    }
}
