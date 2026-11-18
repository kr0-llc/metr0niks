using Hardlight.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Release pass 2026-11-18 (playtester finding 3): a falling district piece between the chase camera and the pilot's mech hides
    // (DistrictView.SetLens, Render). The occlusion test itself: one rule.
    public class HardlightDistrictLensTests
    {
        static readonly Vector3 Cam = new Vector3(0, 8, -19), Mech = new Vector3(0, 2, 0);

        [Test]
        public void APieceOnTheLensLine_IsNearIt_AndOneAsideOrBehindTheMechIsNot()
        {
            Vector3 mid = Vector3.Lerp(Cam, Mech, 0.5f);
            Assert.IsTrue(DistrictView.SegmentNearBox(Cam, Mech, mid - Vector3.one * 2f, mid + Vector3.one * 2f, DistrictView.LensRadius), "a block across the line");
            Vector3 side = mid + Vector3.right * 4f;   // its near face 4 m off the line, past the 1.5 m pad
            Assert.IsFalse(DistrictView.SegmentNearBox(Cam, Mech, side, side + Vector3.one * 2f, DistrictView.LensRadius), "a block 4 m aside stays");
            Vector3 near = mid + Vector3.right * 1f;   // its near face 1 m off the line: within the pad
            Assert.IsTrue(DistrictView.SegmentNearBox(Cam, Mech, near, near + Vector3.one * 2f, DistrictView.LensRadius), "within the 1.5 m pad");
            Vector3 behind = Mech + new Vector3(-1f, -1f, 6f);
            Assert.IsFalse(DistrictView.SegmentNearBox(Cam, Mech, behind, behind + Vector3.one * 2f, DistrictView.LensRadius), "beyond the mech it stays");
        }
    }
}
