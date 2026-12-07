using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // P2 HUD and onboarding (polish round 2026-11-30): the low-armour warning (DP-2), the sniper's paint off screen (DP-4), the strip's plate
    // (DP-13) and the stray marks (DP-17, DP-10). One rule per test.
    public class HardlightLowArmourTests
    {
        static Raid Lib() { var r = new Raid(RaidSpec.Liberation(1), 77, 1); r.Dev.Freeze = true; return r; }

        sealed class Rig : System.IDisposable
        {
            public HlHud Hud; public Camera Cam; readonly Raid raid;
            public Rig(Raid r)
            {
                raid = r; Hud = HlHud.Create(); Hud.TipDt = 0.016f;
                var go = new GameObject("low armour cam"); Cam = go.AddComponent<Camera>();
                var m = r.Mechs[0]; go.transform.position = new Vector3(m.X, m.Y + 30f, m.Z - 25f); go.transform.LookAt(new Vector3(m.X, m.Y, m.Z));
            }
            public void Tick(int n = 1) { for (int i = 0; i < n; i++) Hud.Tick(raid, 0, Cam, Vector3.zero, false); }
            public void Dispose() { Object.DestroyImmediate(Hud.gameObject); Object.DestroyImmediate(Cam.gameObject); }
        }

        // ---- the low-armour state (GDD Feel: below 35%)

        [Test] public void Low_IsUnderTheGddShare()
        {
            var r = Lib(); var m = r.Mechs[0];
            m.Armor = m.MaxArmor * 0.36f; Assert.IsFalse(LowArmour.Low(r, m));
            m.Armor = m.MaxArmor * 0.34f; Assert.IsTrue(LowArmour.Low(r, m));
        }

        [Test] public void TheHeartbeat_QuickensAsTheArmourDrops()
        {
            Assert.AreEqual(LowArmour.HzHigh, LowArmour.Hz(LowArmour.Share), 1e-4f);
            Assert.Greater(LowArmour.Hz(0.05f), LowArmour.Hz(0.3f));
        }

        [Test] public void ReducedEffects_HoldTheEdgeSteady()
        {
            float a = LowArmour.EdgeAlpha(2f, 0.2f, true), b = LowArmour.EdgeAlpha(2.37f, 0.2f, true);
            Assert.AreEqual(a, b, 1e-5f); Assert.AreEqual(LowArmour.EdgeCalm, a, 1e-5f);
        }

        [Test] public void TheEdge_CreepsIn_ThenPulses()
        {
            Assert.AreEqual(0f, LowArmour.EdgeAlpha(0f, 0.2f, false), 1e-5f);
            float lo = 1f, hi = 0f;
            for (float t = 1f; t < 3f; t += 0.02f) { float a = LowArmour.EdgeAlpha(t, 0.2f, false); lo = Mathf.Min(lo, a); hi = Mathf.Max(hi, a); }
            Assert.Greater(hi - lo, 0.2f, "it pulses");
        }

        [Test] public void Hud_LowArmour_TurnsTheBarRed_AndShowsTheEdge()
        {
            var r = Lib(); var m = r.Mechs[0];
            using (var rig = new Rig(r))
            {
                rig.Tick(); Assert.AreEqual(0f, rig.Hud.LowEdgeAlpha);
                m.Armor = m.MaxArmor * 0.2f; rig.Tick(60);
                Assert.Greater(rig.Hud.LowEdgeAlpha, 0f); Assert.AreEqual(LowArmour.BarColour, rig.Hud.ArmourColour);
                Assert.Greater(rig.Hud.Heartbeats, 0, "the heartbeat is counted (muted in tests)");
                m.Armor = m.MaxArmor; rig.Tick(); Assert.AreEqual(0f, rig.Hud.LowEdgeAlpha, "repaired: gone");
            }
        }

        [Test] public void TheKrew_SaysTheLowArmourLine_OnceARaid()
        {
            var r = Lib(); var m = r.Mechs[0]; var pick = new CommsPicker();
            m.Armor = m.MaxArmor * 0.2f;
            Assert.AreEqual(CommsBeat.LowArmour, pick.Watch(r, m));
            Assert.AreEqual(CommsBeat.None, pick.Watch(r, m));
        }

        [Test] public void TheLowArmourBark_IsADraft_AtMost8Words_FromSpookyJ()
        {
            var k = KrewLines.Load();
            Assert.IsTrue(k.Has(CommsBeat.LowArmour)); Assert.AreEqual(KrewSpeaker.SpookyJ, k.Speaker(CommsBeat.LowArmour));
            for (int i = 0; i < k.VariantCount(CommsBeat.LowArmour); i++) Assert.LessOrEqual(k.Variant(CommsBeat.LowArmour, i).Split(' ').Length, 8);
        }

        // ---- the sniper's paint off screen (DP-4)

        static Enemy Sniper(Raid r, Vector3 aim, float wind)
        {
            var e = r.SpawnAt(EnemyKind.Sniper, false, r.Mechs[0].X + 60f, r.Mechs[0].Z - 40f);
            e.Dropping = false; e.Wind = wind; e.Ax = aim.x; e.Ay = aim.y; e.Az = aim.z;
            return e;
        }

        [Test] public void APaint_OnMyChest_IsMine_AndAPaintElsewhereIsNot()
        {
            var r = Lib(); var m = r.Mechs[0]; var chest = new Vector3(m.X, m.Y + HlTune.ChestY, m.Z);
            Assert.IsTrue(SniperLaser.Paints(Sniper(r, chest, 1.2f), chest));
            Assert.IsFalse(SniperLaser.Paints(Sniper(r, chest + Vector3.right * 20f, 1.2f), chest));
            Assert.IsFalse(SniperLaser.Paints(Sniper(r, chest, 0f), chest), "not winding");
        }

        [Test] public void TheEdgeBeam_ThickensAtTheLock()
        {
            Assert.Greater(SniperLaser.EdgeWidth(HlRoster.SniperLockAt * 0.5f), SniperLaser.EdgeWidth(HlRoster.SniperWind));
        }

        [Test] public void Hud_ASniperPaintingFromOffScreen_GetsAnEdgeArrow()
        {
            var r = Lib(); var m = r.Mechs[0]; var chest = new Vector3(m.X, m.Y + HlTune.ChestY, m.Z);
            using (var rig = new Rig(r))
            {
                var e = Sniper(r, chest, 1.2f);
                e.X = m.X; e.Z = m.Z - 200f;   // behind the camera
                rig.Tick();
                Assert.AreEqual(1, rig.Hud.PaintMarksShown);
                e.Wind = 0f; rig.Tick();
                Assert.AreEqual(0, rig.Hud.PaintMarksShown, "the shot is gone");
            }
        }

        // ---- the strip's plate (DP-13) and the stray marks (DP-17, DP-10)

        [Test] public void ThePlate_IsAsWideAsTheLineOrTheReadout()
        {
            Assert.AreEqual(300f + 2f * ObjectiveStrip.PlatePadX, ObjectiveStrip.PlateW(300f, 200f), 1e-3f);
            Assert.AreEqual(ObjectiveStrip.MaxW + 2f * ObjectiveStrip.PlatePadX, ObjectiveStrip.PlateW(900f, 0f), 1e-3f);
        }

        [Test] public void TheStripBox_IsTheplateInViewportUnits()
        {
            var b = ObjectiveStrip.StripBox(new Rect(960f - 100f, 980f, 200f, 80f), new Vector2(1920f, 1080f));
            Assert.AreEqual(860f / 1920f, b.x, 1e-5f); Assert.AreEqual(1060f / 1080f, b.w, 1e-5f);
        }

        [Test] public void Hud_NoStripPlate_AndTheShadersStripBoxStaysZero()   // GDD-D272: the OBJECTIVES box replaced the strip and its plate
        {
            var r = Lib();
            using (var rig = new Rig(r))
            {
                rig.Tick();
                Assert.IsNotNull(rig.Hud.ObjectiveLine, "the box says the step"); Assert.IsFalse(rig.Hud.StripPlateShown);
                Assert.AreEqual(Vector4.zero, Shader.GetGlobalVector(ObjectiveStrip.StripBoxId), "no strip: P3's holograms dim nothing");
            }
        }

        [Test] public void TheCombo_FadesBack_AfterItsHold()
        {
            Assert.AreEqual(1f, HlHud.ComboFade(1f)); Assert.AreEqual(HlHud.ComboRest, HlHud.ComboFade(HlHud.ComboHold + 1f), 1e-5f);
        }

        [Test] public void Tab_Pulses_UntilNetsightIsOpenedOnce()
        {
            Assert.IsTrue(HlHud.TabPulses(true, false, true));
            Assert.IsFalse(HlHud.TabPulses(true, true, true), "opened this raid");
            Assert.IsFalse(HlHud.TabPulses(false, false, true), "nothing to cast");
        }
    }
}
