using PInk = Hardlight.InkKit.Ink;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Workstream A (fix pass), the HUD and the orb: one rule per test. Views only; nothing here writes a rule.
    public class HardlightHudTests
    {
        static Loadout With(params string[] ids)
        {
            var l = Loadout.Starter();
            foreach (var id in ids) l.Fitted[(int)Parts.Get(id).Slot] = id;
            return l;
        }

        static Raid RaidWith(Loadout l) => new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { l }, 1, null);

        sealed class Rig : System.IDisposable
        {
            public HlHud Hud; public Camera Cam; public Raid Raid;
            public Rig(Loadout l)
            {
                Raid = RaidWith(l);
                Hud = HlHud.Create();
                var go = new GameObject("hud test cam"); Cam = go.AddComponent<Camera>();
                var m = Raid.Mechs[0]; go.transform.position = new Vector3(m.X, m.Y + 12f, m.Z - 20f); go.transform.LookAt(new Vector3(m.X, m.Y, m.Z));
            }
            public void Tick() => Hud.Tick(Raid, 0, Cam, Vector3.zero, false);
            public Transform Piece(string name) { var t = Hud.transform.Find("Combat/" + name) ?? Hud.transform.Find("Combat/CastList/" + name); Assert.IsNotNull(t, name); return t; }   // GDD-D250: the cast rows sit under one group
            public void Dispose() { Object.DestroyImmediate(Hud.gameObject); Object.DestroyImmediate(Cam.gameObject); }
        }

        // UI build S2: the raid HUD's footer line is gone (the keys live in the pause's CONTROLS panel), so the rule moved to ControlsLine itself.
        [Test]
        public void TheControlsLine_NamesTheFittedGun_AndDropsTheDashOnSiegeTreads()
        {
            var line = ControlsLine.For(With("shotgun", "treads"));
            StringAssert.Contains("LMB SHOTGUN", line);
            StringAssert.DoesNotContain("MINIGUN", line);
            StringAssert.DoesNotContain("SHIFT DASH", line);
            StringAssert.DoesNotContain("SPACE JETS", line);
        }

        [Test]
        public void TheControlsLine_OfTheStarter_KeepsTheDashAndJets()
        {
            var line = ControlsLine.For(Loadout.Starter());
            StringAssert.Contains("LMB MINIGUN", line);
            StringAssert.Contains("SHIFT DASH", line);
            StringAssert.Contains("SPACE JETS", line);
        }

        [Test]
        public void ARefusedShift_OnSiegeTreads_FlashesOncePerPress()
        {
            using (var rig = new Rig(With("treads")))
            {
                var l = rig.Raid.Mechs[0].Loadout;
                Assert.IsTrue(rig.Hud.KeyRefused(l, true, false), "the press flashes");
                Assert.AreEqual("NO DASH · SIEGE TREADS", rig.Hud.ToastText);
                Assert.IsFalse(rig.Hud.KeyRefused(l, false, false), "a held key is not a new press");
                Assert.IsFalse(rig.Hud.KeyRefused(Loadout.Starter(), true, false), "legs that dash refuse nothing");
            }
        }

        [Test]
        public void TheNetsightMapOpen_HidesTheStreetHud_AndTheBossBar()
        {
            using (var rig = new Rig(Loadout.Starter()))
            {
                var m = rig.Raid.Mechs[0];
                rig.Raid.Spawn(6);
                bool boss = false; foreach (var e in rig.Raid.Enemies) if (e.Kind == EnemyKind.Boss) boss = true;
                if (!boss) Assert.Ignore("no boss spawn point on this district");
                m.InMap = false; rig.Tick();
                Assert.IsTrue(rig.Hud.StreetShown);
                foreach (var n in new[] { "P1", "Scrap", "PingChip", "NetHint", "Boss" }) Assert.IsTrue(rig.Piece(n).gameObject.activeSelf, n + " shows on the street");
                m.InMap = true; rig.Tick();
                Assert.IsFalse(rig.Hud.StreetShown);
                foreach (var n in new[] { "P1", "Scrap", "PingChip", "NetHint", "Boss", "Arrows" }) Assert.IsFalse(rig.Piece(n).gameObject.activeSelf, n + " hides under the map");
            }
        }

        // G review 9: the Perfect heavy that chained into a Tandem reaches the HUD with its grade line off (TANDEM is its grade); a plain one prints.
        [Test]
        public void AChainedPerfect_PrintsNoGradeLine_APlainOneDoes()
        {
            using (var rig = new Rig(Loadout.Starter()))
            {
                rig.Tick();
                rig.Hud.OnEvent(new HlEvent { Type = HlEv.Heavy, A = 0, G = Grade.Good });
                var heavy = new HlEvent { Type = HlEv.Heavy, A = 0, G = Grade.Perfect };
                rig.Hud.OnEvent(heavy, true);
                Assert.AreEqual("GOOD", rig.Hud.GradeText, "the chained Perfect left the line as it was");
                rig.Hud.OnEvent(heavy);
                Assert.AreEqual("PERFECT!", rig.Hud.GradeText);
            }
        }

        // kr0 2026-11-11 "jerkiness": the street HUD follows the map on screen, not the sim's InMap a tick (or an input delay) later
        [Test]
        public void TheStreetHud_FollowsTheMapOnScreen_NotTheSimsInMap()
        {
            using (var rig = new Rig(Loadout.Starter()))
            {
                var m = rig.Raid.Mechs[0];
                m.InMap = false; rig.Hud.MapView = true; rig.Tick();
                Assert.IsFalse(rig.Hud.StreetShown, "the map is up: the street HUD hides the same frame");
                m.InMap = true; rig.Hud.MapView = false; rig.Tick();
                Assert.IsTrue(rig.Hud.StreetShown, "the map is down: the street HUD is back the same frame");
            }
        }

        [Test]
        public void ASniperLockOnMyMech_ShowsAnEdgeMark_AndALockElsewhereDoesNot()
        {
            using (var rig = new Rig(Loadout.Starter()))
            {
                var m = rig.Raid.Mechs[0]; rig.Tick();
                var far = new HlEvent { Type = HlEv.SniperLock, A = 9, X = m.X, Y = m.Y + 30, Z = m.Z + 60, X2 = m.X + 200, Y2 = m.Y, Z2 = m.Z + 200 };
                rig.Hud.OnEvent(far); rig.Tick();
                Assert.IsFalse(rig.Hud.LockMarkShown, "a lock on someone else's point");
                var mine = far; mine.X2 = m.X; mine.Y2 = m.Y + HlTune.ChestY; mine.Z2 = m.Z;
                rig.Hud.OnEvent(mine); rig.Tick();
                Assert.IsTrue(rig.Hud.LockMarkShown);
            }
        }

        [Test]
        public void TheStreetPodTags_FollowTheSameRule_SoTheMapHasTheOnlyLabelPerPod()
        {
            var r = RaidWith(Loadout.Starter()); var m = r.Mechs[0];
            m.InMap = false; Assert.IsTrue(HlHud.StreetVisible(m));
            m.InMap = true; Assert.IsFalse(HlHud.StreetVisible(m));
        }

        [Test]
        public void TheOrb_IsGovernmentRed_AtOnePointThreeTimesTheLamp_NeverPink()
        {
            Assert.AreEqual(1.3f, ActorViews.OrbHdr, 1e-6f);
            var e = ActorViews.OrbEmission;
            Assert.IsTrue(HlPalette.IsGovernmentRed(e), "emission " + e);
            Assert.IsTrue(HlPalette.IsGovernmentRed(HlPalette.GovGlow));
            Assert.That(e.b, Is.LessThan(e.r * 0.3f), "pink would carry blue near half its red");
            Assert.That(e.r, Is.EqualTo(HlPalette.GovGlow.r * 1.3f).Within(1e-5f));
            Assert.That(ActorViews.OrbCore.r + ActorViews.OrbCore.g + ActorViews.OrbCore.b, Is.LessThan(1f), "a dark core");
        }

        [Test]
        public void TheOrbMaterial_CarriesTheRedCoreAndEmission()
        {
            if (Shader.Find("Hardlight/Kit/InkLit") == null) Assert.Ignore("the ink shader is not loadable here");
            var mat = ActorViews.OrbMaterial(false);   // the old glow under `look orbred off`; the State-red orb is HardlightOrbHueTests'
            AssertColour(ActorViews.OrbCore, mat.GetColor("_BaseColor"));
            AssertColour(ActorViews.OrbEmission, mat.GetColor("_EmissionColor"));
        }

        static void AssertColour(Color want, Color got)
        {
            Assert.That(got.r, Is.EqualTo(want.r).Within(1e-4f)); Assert.That(got.g, Is.EqualTo(want.g).Within(1e-4f));
            Assert.That(got.b, Is.EqualTo(want.b).Within(1e-4f)); Assert.That(got.a, Is.EqualTo(want.a).Within(1e-4f));
        }

        // U3 (web triage 2026-11-22): heat on the reticle, a left arc in the crosshair group. Views only.
        [Test]
        public void ReticleHeat_FillsWithHeat_AndWarnsNearTheLock()
        {
            using (var rig = new Rig(Loadout.Starter()))
            {
                var m = rig.Raid.Mechs[0];
                m.Heat = 40f; rig.Tick();
                Assert.IsTrue(rig.Hud.HeatRingShown);
                Assert.AreEqual(0.4f, rig.Hud.HeatRingFill, 0.01f, "the arc fills with heat");
                var cool = rig.Hud.HeatRingColour; Assert.AreEqual(PInk.Cyan.r, cool.r, 0.01f); Assert.AreEqual(PInk.Cyan.b, cool.b, 0.01f, "crew cyan while cool");
                m.Heat = 90f; rig.Tick();
                Assert.AreEqual(0.9f, rig.Hud.HeatRingFill, 0.01f);
                var hot = rig.Hud.HeatRingColour;
                Assert.Greater(hot.r, cool.r + 0.3f, "warming toward the bar's orange from 60%"); Assert.Less(hot.b, cool.b - 0.3f);
                Assert.IsTrue(ReticleHeat.Warn(0.6f, false)); Assert.IsFalse(ReticleHeat.Warn(0.59f, false));
                Assert.AreEqual(HudText.HeatColour(1f, false).r, ReticleHeat.Colour(1f, false).r, 0.01f, "full heat is the heat bar's warning orange");
            }
        }

        [Test]
        public void ReticleHeat_InTheLockout_ShowsFullOrange_AndBlinksOnlyWithEffectsOn()
        {
            bool was = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            try
            {
                using (var rig = new Rig(Loadout.Starter()))
                {
                    var m = rig.Raid.Mechs[0]; m.Heat = 0f; m.Over = 2f;
                    Hardlight.Runtime.Feel.FeelSettings.Reduced = false; rig.Tick();
                    Assert.AreEqual(1f, rig.Hud.HeatRingFill, 0.01f, "the lockout reads as a full ring, though heat is 0");
                    Assert.AreEqual(PInk.Orange.r, rig.Hud.HeatRingColour.r, 0.01f); Assert.AreEqual(PInk.Orange.b, rig.Hud.HeatRingColour.b, 0.01f);
                    float lo = 9f, hi = 0f;
                    for (float t = 0f; t < 1f; t += 0.02f) { float a = ReticleHeat.Alpha(true, t, false); lo = Mathf.Min(lo, a); hi = Mathf.Max(hi, a); }
                    Assert.Less(lo, 0.6f); Assert.Greater(hi, 0.95f, "it blinks");
                    Assert.LessOrEqual(ReticleHeat.BlinkHz, 3f, "never a strobe");
                    Hardlight.Runtime.Feel.FeelSettings.Reduced = true; rig.Tick();
                    for (float t = 0f; t < 1f; t += 0.02f) Assert.AreEqual(1f, ReticleHeat.Alpha(true, t, true), "reduced effects: solid");
                    Assert.AreEqual(1f, rig.Hud.HeatRingColour.a, 0.001f);
                    Assert.AreEqual(1f, ReticleHeat.Alpha(false, 0.1f, false), "not locked: solid");
                }
            }
            finally { Hardlight.Runtime.Feel.FeelSettings.Reduced = was; }
        }

        // kr0 desk 70732977: standing at First Light's junction box shows an obvious HOLD E, with a fill ring that follows the hold.
        [Test]
        public void TheJunctionBox_ShowsABigHoldE_InReach_AndNotAway()
        {
            var r = new Raid(RaidSpec.FirstLightTraining(1), 77, 1, true, HlTune.Seed, null, null); r.Dev.God = true;
            r.Step(new[] { default(PilotInput) }); r.DevTutorialBeat((int)TutStep.Box);
            var hud = HlHud.Create(); var go = new GameObject("use prompt cam"); var cam = go.AddComponent<Camera>();
            try
            {
                var m = r.Mechs[0];
                r.DevTeleport(m, r.TutBoxX - 3f, r.TutBoxZ);
                go.transform.position = new Vector3(m.X, m.Y + 12f, m.Z - 20f); go.transform.LookAt(new Vector3(r.TutBoxX, r.TutBoxY, r.TutBoxZ));
                Assert.IsTrue(HlHud.UsePromptOn(r, r.Mechs[0]), "in reach of the box: the prompt is called for");
                hud.Tick(r, 0, cam, Vector3.zero, false);
                StringAssert.StartsWith("HOLD", hud.UsePromptShown, "big words, with the bound Use key");
                r.DevTeleport(r.Mechs[0], r.TutBoxX - 60f, r.TutBoxZ);
                Assert.IsFalse(HlHud.UsePromptOn(r, r.Mechs[0]), "out of reach: no prompt");
                hud.Tick(r, 0, cam, Vector3.zero, false);
                Assert.IsNull(hud.UsePromptShown);
            }
            finally { Object.DestroyImmediate(hud.gameObject); Object.DestroyImmediate(go); }
        }
    }
}
