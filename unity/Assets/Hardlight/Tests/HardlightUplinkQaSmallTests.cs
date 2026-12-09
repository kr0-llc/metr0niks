using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // QA 2026-12-06 (First Light F7, F9, F10; Undercity Uplink U1, U7, U8, U9): the small HUD and dev fixes. Views only; one rule per test; no scene.
    public class HardlightUplinkQaSmallTests
    {
        static readonly Vector2 Canvas = new Vector2(1920f, 1080f);

        [Test]
        public void ThreeSegments_AreCentredAndNarrowerThanFive()
        {
            float w3 = ObjectiveStrip.SegmentsWOf(3);
            Assert.AreEqual(3 * ObjectiveStrip.SegW + 2 * ObjectiveStrip.SegGap, w3, 1e-3f);
            Assert.AreEqual(-w3 * 0.5f, ObjectiveStrip.SegX(0, 3), 1e-3f, "the first of three starts half their width left of the centre");
            Assert.AreEqual(w3 * 0.5f, ObjectiveStrip.SegX(2, 3) + ObjectiveStrip.SegW, 1e-3f, "the last of three ends half their width right");
            Assert.AreEqual(ObjectiveStrip.SegX(1, 5), ObjectiveStrip.SegX(1), 1e-3f, "five stays the old layout");
            var o = new StripReadout { Kind = ReadoutKind.Segments, Count = 3, Cams = -1 };
            Assert.AreEqual(w3, ObjectiveStrip.ReadoutW(o), 1e-3f);
        }

        [Test]
        public void TheKillsLine_CarriesItsScrapSigned()
        {
            Assert.AreEqual("+39", ReportScreen.ScrapValue(39));
            Assert.AreEqual("0", ReportScreen.ScrapValue(0));
            var r = ReportScreen.Receipt(new ReportScreen.Snap { Total = new WaveStats { KillsWalker = 17, ScrapKills = 39 }, Carried = 39 }, 39, 0, 0);
            Assert.AreEqual("+39", r.Lines[0].Value, "Kills ×17 ... +39 reads as scrap, not a second count");
        }

        [Test]
        public void ARelayMarker_UnderTheCommsCard_DropsBelowIt()
        {
            var at = new Vector2(200f, Canvas.y - 120f);
            var moved = RelayFx.KeepOut(at, Canvas);
            Assert.Less(RelayFx.MarkerRect(moved).yMax, Canvas.y - HudKeepOut.TopLeftH + 1e-3f, "clear of the top-left column (Spooky J's line)");
            var open = new Vector2(Canvas.x * 0.5f, Canvas.y * 0.5f);
            Assert.AreEqual(open, RelayFx.KeepOut(open, Canvas), "a marker mid-screen stays where it is");
        }

        [Test]
        public void TheMap_OpensWideEnoughForTheUplink()
        {
            var r = new Raid(RaidSpec.Uplink(1), 77, 1);
            var m = r.Mechs[0];
            m.X = r.ExtractX; m.Z = r.ExtractZ;
            Assert.AreEqual(1f, NetsightBlend.OpenZoom(r, 0, 16f / 9f), 1e-4f, "at the Uplink: the usual frame");
            m.Z = r.ExtractZ - 180f;
            float z = NetsightBlend.OpenZoom(r, 0, 16f / 9f);
            Assert.Greater(z, 1f, "180 m short: out far enough to hold it");
            Assert.LessOrEqual(z, ChaseCamera.NetZoomMax);
            var lib = new Raid(RaidSpec.Liberation(1), 77, 1);
            Assert.AreEqual(1f, NetsightBlend.OpenZoom(lib, 0, 16f / 9f), 1e-4f, "no Uplink on the map: the usual frame");
        }

        // First Light QA 2026-12-09 (finding 3): the hunt's map opened at 230 m with cameras 100 to 140 m away on its edge; it opens holding them all.
        [Test]
        public void FirstLightHunt_TheMapOpensHoldingEveryStandingCamera()
        {
            var r = new Raid(RaidSpec.FirstLightMission(1), 77, 1); r.Dev.God = true; r.Step(null);
            Assume.That(r.FlPhase == FlPhase.Hunt && r.LibCameras.Count > 0, "a run with no training starts in the hunt");
            var m = r.Mechs[0]; var cs = r.LibCameras;
            int far = 0; float best = 0f;
            for (int i = 0; i < cs.Count; i++) { float d = Mathf.Abs(cs[i].X - m.X) + Mathf.Abs(cs[i].Z - m.Z); if (d > best) { best = d; far = i; } }
            m.X = cs[far].X - 260f; m.Z = cs[far].Z;   // the farthest camera well off a 230 m frame
            float z = NetsightBlend.OpenZoom(r, 0, 16f / 9f);
            Assert.Greater(z, 1f, "out far enough to hold the far camera");
            Assert.LessOrEqual(z, ChaseCamera.NetZoomMax);
            for (int i = 0; i < cs.Count; i++) { m.X = cs[i].X; m.Z = cs[i].Z; cs[i].Broken = true; }
            Assert.AreEqual(1f, NetsightBlend.OpenZoom(r, 0, 16f / 9f), 1e-4f, "every camera down: the usual frame");
        }

        [Test]
        public void AnOrbFlyingAtMe_NamesItsShooter_OneFlyingAwayDoesNot()
        {
            var r = new Raid(RaidSpec.Uplink(1), 77, 1);
            var m = r.Mechs[0];
            var ids = new int[3];
            r.Orbs.Clear(); r.Enemies.Clear();
            r.Orbs.Add(new Orb { X = m.X, Z = m.Z - 20f, Vz = 10f, From = 42 });
            Assert.AreEqual(1, HlHud.Shooters(r, m, ids)); Assert.AreEqual(42, ids[0]);
            r.Orbs.Clear();
            r.Orbs.Add(new Orb { X = m.X, Z = m.Z - 20f, Vz = -10f, From = 42 });
            Assert.AreEqual(0, HlHud.Shooters(r, m, ids), "flying away");
            r.Orbs.Clear();
            r.Orbs.Add(new Orb { X = m.X, Z = m.Z - 20f, Vz = 10f, From = 7, Red = true });
            Assert.AreEqual(0, HlHud.Shooters(r, m, ids), "a Juggernaut bolt is the boss's, not a drone's");
        }

        // GDD-D272 (HUD layout A): the F9 strip dim test went with the strip (HudCover.StripFaded is gone); F10 lives in HardlightObjectivesBoxTests.
    }
}
