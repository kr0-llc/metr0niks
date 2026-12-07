using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Workstream D, juicer part (GDD-D101, D97; GDD-D103: the uplink terminal and the growing zone): what the HUD, the district and the map show
    // about the extraction point and the still combo.
    // View state only; the rules are in HardlightExtractTests. One rule per test.
    public class HardlightExtractViewTests
    {
        // GDD-D265: these tests pin the charge and the Extract prompt; the quiet Uplink ending has its own class (HardlightUplinkEndTests).
        [SetUp] public void OldUplinkEnd() => Raid.QuietUplinkEnd = false;
        [TearDown] public void QuietUplinkEndBack() => Raid.QuietUplinkEnd = true;

        static PilotInput[] Idle(Raid r)
        {
            var f = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < f.Length; i++) { var m = r.Mechs[i]; Raid.Forward(m.Aim, out float fx, out float fz); f[i] = PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, 0); }
            return f;
        }

        // wave 4 just cleared (the sim's own path), god and freeze on
        static Raid AtApproach(int players = 1)
        {
            var r = new Raid(HlTune.Seed, players, true, HlTune.Seed, null, null, 1);
            r.Dev.God = true; r.Dev.Freeze = true;
            r.DevSpliceRelays(); r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            r.Step(Idle(r));
            Assert.AreEqual(ExtractPhase.Approach, r.Phase);
            return r;
        }

        // To the terminal (in its reach before the activation, in the zone after it).
        static void ToPoint(Raid r, int i, float dx = 0) { r.DevTeleport(r.Mechs[i], r.ExtractX + dx, r.ExtractZ); Assert.IsTrue(r.Phase == ExtractPhase.Approach ? r.InReach(r.Mechs[i]) : r.InZone(r.Mechs[i])); }
        static void Away(Raid r, int i) { var w = r.Level.Route[r.Level.Route.Length - 4]; r.DevTeleport(r.Mechs[i], w[0], w[2]); Assert.IsFalse(r.InZone(r.Mechs[i])); }
        static Raid Charging(int players, float charge) { var r = AtApproach(players); r.Phase = ExtractPhase.Charge; r.Charge = charge; return r; }

        // E held 2 s at the terminal, then `after` more ticks: the zone is growing (GDD-D103).
        static Raid Growing(int after)
        {
            var r = AtApproach(); ToPoint(r, 0);
            for (int t = 0; t < 120 && r.Phase == ExtractPhase.Approach; t++) { var f = Idle(r); f[0] = f[0].WithUse(true); r.Step(f); r.Events.Clear(); }
            Assert.AreEqual(ExtractPhase.Boss, r.Phase);
            for (int t = 0; t < after; t++) { r.Step(Idle(r)); r.Events.Clear(); }
            return r;
        }

        // GDD-D116 (main): until the landing tick the beat is the INCOMING countdown; these tests read the beat after it, so the boss has landed.
        static Raid Landed(Raid r) { r.BossLandAt = r.Tick; return r; }

        // GDD-D112: at 100% with the boss alive the card holds CHARGED · KILL THE JUGGERNAUT. The rule itself is
        // HardlightExtractTests.AtFull_WithTheBossAlive_ItHolds_UntilTheBossDies, which runs in the sim tier (no ExtractHud there).
        [Test]
        public void AtFull_WithTheBossAlive_TheCardStaysSilent()
        {
            var r = HardlightExtractTests.Activated();
            HardlightExtractTests.Run(r, 95 * HardlightExtractTests.Hz + HardlightExtractTests.Staged);
            Assert.IsTrue(r.ChargedHold);
            Assert.IsNull(ExtractHud.Strip(r, r.Mechs[0]), "the boss fight writes nothing, charged or not");
        }

        [Test]
        public void TheBossFight_HasNoStripWords_BeforeOrAfterTheLanding()   // kr0 2026-12-02: only the name banner and Spooky J's one line
        {
            var r = Growing(10);
            Assert.Greater(r.BossIncomingT, 0f, "the boss is still coming");
            Assert.IsNull(ExtractHud.Strip(r, r.Mechs[0]), "the card");
            Assert.IsNull(ObjectiveStrip.Line(r), "the strip's line");
            Landed(r);
            Assert.IsNull(ExtractHud.Strip(r, r.Mechs[0]), "landed: the card");
            Assert.IsNull(ObjectiveStrip.Line(r), "landed: the strip's line");
        }

        [Test]
        public void TheBossBeat_AndBanner_NameTheWarden_WhenTheBossIsTheWarden()
        {
            var r = Landed(Growing(10)); r.ClearEnemies();
            var w = new Enemy { Id = 901, Kind = EnemyKind.Boss, Boss = BossKind.Warden, W = new WardenState(), Hp = 100f, MaxHp = 100f };
            r.Enemies.Add(w);
            Assert.AreEqual(ExtractHud.DropWarden, ExtractHud.BossStrip(r), "release pass: the Warden's beat names the Warden");
            Assert.AreEqual(Hardlight.Runtime.Ui.PlayerWords.Warden, BossBanner.WordFor(r, w.Id));
            w.Boss = BossKind.Juggernaut; w.W = null;
            Assert.AreEqual(ExtractHud.DropBoss, ExtractHud.BossStrip(r), "the Juggernaut keeps its name");
            Assert.AreEqual(Hardlight.Runtime.Ui.PlayerWords.Juggernaut, BossBanner.WordFor(r, w.Id));
        }

        sealed class Rig : System.IDisposable
        {
            public HlHud Hud; public Camera Cam; public Raid Raid;
            public Rig(Raid r)
            {
                Raid = r; Hud = HlHud.Create(); Hud.TipDt = 0.016f;
                var go = new GameObject("extract test cam"); Cam = go.AddComponent<Camera>();
                var m = r.Mechs[0]; go.transform.position = new Vector3(m.X, m.Y + 12f, m.Z - 20f); go.transform.LookAt(new Vector3(m.X, m.Y, m.Z));
            }
            public void Tick() => Hud.Tick(Raid, 0, Cam, Vector3.zero, false);
            public void Dispose() { Object.DestroyImmediate(Hud.gameObject); Object.DestroyImmediate(Cam.gameObject); }
        }

        // ---- the strip

        [Test]
        public void TheStripKey_ChangesOnlyWhenTheWordsDo()
        {
            // The HUD builds the strip and sub strings only when ExtractHud.Key changes (no string per frame), so the same key must mean the same words.
            var r = Charging(2, 0.301f); ToPoint(r, 0); Away(r, 1);
            var m = r.Mechs[0]; long k = ExtractHud.Key(r, m); string s = ExtractHud.Strip(r, m), u = ExtractHud.Sub(r, m);
            r.Charge = 0.309f; Assert.AreEqual(k, ExtractHud.Key(r, m), "same percent"); Assert.AreEqual(s, ExtractHud.Strip(r, m)); Assert.AreEqual(u, ExtractHud.Sub(r, m));
            r.Charge = 0.31f; Assert.AreNotEqual(k, ExtractHud.Key(r, m), "the percent moved");
            ToPoint(r, 1, 4); Assert.AreNotEqual(ExtractHud.Key(r, r.Mechs[1]), k, "who is inside moved");
            var a = AtApproach(); Away(a, 0); var am = a.Mechs[0]; long ka = ExtractHud.Key(a, am); string sa = ExtractHud.Sub(a, am);
            a.DevTeleport(am, am.X + 0.01f, am.Z);
            if (ExtractHud.WholeMetres(a, am) == int.Parse(sa.Split(' ')[1])) { Assert.AreEqual(ka, ExtractHud.Key(a, am)); Assert.AreEqual(sa, ExtractHud.Sub(a, am)); }
            a.DevTeleport(am, a.ExtractX + 20f, a.ExtractZ); Assert.AreNotEqual(ka, ExtractHud.Key(a, am), "20 m from the point");
        }

        [Test]
        public void InTheWaves_TheStripSaysNothing()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            Assert.IsNull(ExtractHud.Strip(r, r.Mechs[0]));
        }

        // UI build S2, canon uplink-one-name-v1 (one name, Uplink: kr0 2026-11-16, LORE-D8): the four beats and the boss's, strip over sub line.
        [Test]
        public void InTheApproach_TheStripSaysGetToTheUplink_AndTheSubGivesTheDistance()
        {
            var r = AtApproach(); Away(r, 0);
            Assert.AreEqual("GET TO THE UPLINK", ExtractHud.Strip(r, r.Mechs[0]));
            Assert.AreEqual($"▲ {Mathf.FloorToInt(ExtractHud.Metres(r, r.Mechs[0]) + 0.5f)} M", ExtractHud.Sub(r, r.Mechs[0]));
        }

        [Test]
        public void AtTheTerminal_TheStripSaysHoldEHackIt_AndTheZoneOpens()
        {
            var r = AtApproach(); ToPoint(r, 0);
            Assert.AreEqual("HACK THE UPLINK", ExtractHud.Strip(r, r.Mechs[0]));
            Assert.AreEqual("THE ZONE OPENS", ExtractHud.Sub(r, r.Mechs[0]));
            r.DevTeleport(r.Mechs[0], r.ExtractX + 10f, r.ExtractZ);
            Assert.AreEqual("GET TO THE UPLINK", ExtractHud.Strip(r, r.Mechs[0]), "10 m from the terminal: still the way there");
            StringAssert.StartsWith("▲ ", ExtractHud.Sub(r, r.Mechs[0]));
        }

        [Test]
        public void WithTheBossUp_NothingIsWritten_AndTheZoneBarCarriesTheCharge()
        {
            var r = Landed(Growing(10)); r.Charge = 0.42f;
            Assert.IsNull(ExtractHud.Strip(r, r.Mechs[0]));
            Assert.IsNull(ExtractHud.Sub(r, r.Mechs[0]));
            Assert.IsNull(ObjectiveStrip.Line(r));
            Assert.IsTrue(ExtractHud.OnTop(r), "the zone bar docks under the boss bar");
            Assert.AreEqual(0.42f, ObjectiveStrip.Readout(r).Part, 1e-4f, "the strip's zone bar carries it");
            r.Charge = 1f;
            Assert.IsTrue(r.ChargedHold);
            Assert.IsNull(ExtractHud.Strip(r, r.Mechs[0]), "full, the boss alive: still no words");
            Assert.IsNull(ObjectiveStrip.Line(r));
            Assert.AreEqual(ExtractHud.ChargedText, NetsightView.ExtractLabel(r, r.Mechs[0]));
        }

        [Test]
        public void AtOneHundredPercent_TheStripSaysUplinkReady_ExtractEnter_WithTheRunOutFill()
        {
            var r = Charging(1, 1f); ToPoint(r, 0); r.Phase = ExtractPhase.Choose; r.Choosing = true; r.ChooseT = r.Rules.ChooseTime * 0.5f;
            Assert.AreEqual("UPLINK READY", ExtractHud.Strip(r, r.Mechs[0]));
            Assert.AreEqual("EXTRACT", ExtractHud.Sub(r, r.Mechs[0]), "GDD-D272: no key name (the key pill shows it)");
            Assert.AreEqual(0.5f, ExtractHud.ChooseFill(r), 1e-4f);
        }

        [Test]
        public void TheCardPrints_TheArrowAsADrawnMark_AndTheTriangleAsAGlyphTheFontsHave()
        {
            Assert.IsTrue(ExtractHud.HasAhead("▲ 340 M")); Assert.AreEqual("340 M", ExtractHud.Printable("▲ 340 M"));
            Assert.AreEqual("EXTRACT › ENTER", ExtractHud.Printable("EXTRACT ▸ ENTER")); Assert.IsFalse(ExtractHud.HasAhead("EXTRACT ▸ ENTER"));
        }

        [Test]
        public void InTheCharge_TheStripGivesThePercent_AndTheSubWhoIsIn()
        {
            var r = Charging(2, 0.645f); ToPoint(r, 0); ToPoint(r, 1, 4);
            Assert.AreEqual("HOLD THE ZONE · 64%", ExtractHud.Strip(r, r.Mechs[0]));
            Assert.AreEqual("2/2 IN ZONE", ExtractHud.Sub(r, r.Mechs[0]));
        }

        [Test]
        public void APartnerOutside_ReadsAsHalfSpeed()
        {
            var r = Charging(2, 0.3f); ToPoint(r, 0); Away(r, 1);
            Assert.AreEqual("HOLD THE ZONE · 30%", ExtractHud.Strip(r, r.Mechs[0]));
            Assert.AreEqual("PARTNER OUTSIDE · HALF SPEED", ExtractHud.Sub(r, r.Mechs[0]));
        }

        [Test]
        public void TheOneOutside_IsToldItIsThem()
        {
            var r = Charging(2, 0.3f); ToPoint(r, 0); Away(r, 1);
            Assert.AreEqual("YOU ARE OUTSIDE · HALF SPEED", ExtractHud.Sub(r, r.Mechs[1]));
        }

        [Test]
        public void NobodyInside_ReadsAsPaused()
        {
            var r = Charging(2, 0.5f); Away(r, 0); Away(r, 1);
            Assert.AreEqual("PAUSED · NOBODY IN THE ZONE", ExtractHud.Strip(r, r.Mechs[0]));
            Assert.IsNull(ExtractHud.Sub(r, r.Mechs[0]));
        }

        [Test]
        public void ThePercent_Shows100OnlyWhenFull()
        {
            Assert.AreEqual(99, ExtractHud.Percent(0.996f)); Assert.AreEqual(100, ExtractHud.Percent(1f)); Assert.AreEqual(0, ExtractHud.Percent(0f));
        }

        [Test]
        public void TheHud_DrawsTheBox_AndTheNetsightMapKeepsIt()   // GDD-D272 item 4: the Alert Level panel and the box stay up on the map
        {
            var r = AtApproach(); Away(r, 0);
            using (var rig = new Rig(r))
            {
                rig.Tick(); Assert.IsNotNull(rig.Hud.ObjectiveLine, "the OBJECTIVES box"); StringAssert.DoesNotContain(" M", rig.Hud.ObjectiveLine, "no metres in it"); Assert.IsNull(rig.Hud.StripText, "the old card stays down");
                r.Mechs[0].InMap = true; rig.Tick(); Assert.IsNotNull(rig.Hud.ObjectiveLine, "the box stays on the map");
                Assert.IsTrue(rig.Hud.AlertLevel.Root.gameObject.activeInHierarchy, "and the Alert Level panel");
                Assert.IsFalse(rig.Hud.ScrapRoot.gameObject.activeSelf, "the scrap plate hides");
            }
        }

        [Test]
        public void TheObjectives_SitTopRight_NotMidScreen()   // web playtest ea795159 / 1734aecc / 158ef637; GDD-D272: the box under the Alert Level
        {
            var r = AtApproach(); Away(r, 0);
            using (var rig = new Rig(r))
            {
                rig.Tick();
                Assert.IsNotNull(rig.Hud.ObjectiveLine);
                var box = rig.Hud.Objectives.Root;
                Assert.AreEqual(new Vector2(1f, 1f), box.anchorMin, "anchored top right");
                Assert.AreEqual(-ObjectivesBox.Top, box.anchoredPosition.y, 0.01f, "under the Alert Level panel");
            }
        }

        // ---- the hold ring and the arrow

        [Test]
        public void TheHoldRing_FollowsActivateT()
        {
            var r = AtApproach(); ToPoint(r, 0);
            var m = r.Mechs[0];
            Assert.AreEqual(0f, ExtractHud.HoldFill(m, r.Rules, 0f));
            m.ActivateT = r.Rules.ActivateHold * 0.5f; Assert.AreEqual(0.5f, ExtractHud.HoldFill(m, r.Rules, 0f), 1e-4f);
            m.ActivateT = r.Rules.ActivateHold; Assert.AreEqual(1f, ExtractHud.HoldFill(m, r.Rules, 0f), 1e-4f);
        }

        [Test]
        public void TheHud_ShowsTheHoldRing_OnlyInTheTerminalsReach()
        {
            var r = AtApproach(); Away(r, 0);
            using (var rig = new Rig(r))
            {
                rig.Tick(); Assert.IsFalse(rig.Hud.HoldRingShown);
                r.DevTeleport(r.Mechs[0], r.ExtractX + 2f * HlTune.TerminalReach + 1f, r.ExtractZ); rig.Tick(); Assert.IsFalse(rig.Hud.HoldRingShown, "past twice the reach");   // GDD-D207 (4): inside 2x the reach the dim ring shows (HardlightInteractFeelTests)
                ToPoint(r, 0); r.Mechs[0].ActivateT = r.Rules.ActivateHold * 0.25f; rig.Tick();
                Assert.IsTrue(rig.Hud.HoldRingShown); Assert.AreEqual(0.25f, rig.Hud.HoldRingFill, 0.01f);
            }
        }

        [Test]
        public void TheEdgeArrow_PointsAtTheTerminal_UntilIAmInItsReach()
        {
            var r = AtApproach(); Away(r, 0);
            Assert.IsTrue(ExtractHud.ArrowShown(r, r.Mechs[0]));
            r.DevTeleport(r.Mechs[0], r.ExtractX + 10f, r.ExtractZ); Assert.IsTrue(ExtractHud.ArrowShown(r, r.Mechs[0]), "10 m out: still pointing");
            ToPoint(r, 0); Assert.IsFalse(ExtractHud.ArrowShown(r, r.Mechs[0]));
        }

        // ---- the combo drain (GDD-D97)

        [Test]
        public void TheComboBar_DrainsFasterWhileStill()
        {
            var r = AtApproach(); var m = r.Mechs[0]; m.Combo = 3; m.ComboT = 4f;
            m.Still = false; float moving = ExtractHud.ComboFill(m, r.Rules, 0.5f);
            m.Still = true; float still = ExtractHud.ComboFill(m, r.Rules, 0.5f);
            Assert.Less(still, moving);
        }

        [Test]
        public void TheComboBar_TurnsOrangeAndSaysStill_WhileStill()
        {
            var r = AtApproach(); var m = r.Mechs[0]; m.Combo = 3; m.ComboT = 2f; m.Still = true;
            using (var rig = new Rig(r))
            {
                rig.Tick();
                Assert.IsTrue(rig.Hud.ComboStillShown); Assert.AreEqual(ExtractHud.DrainColour(true), rig.Hud.ComboDrainColour);
                m.Still = false; rig.Tick(); Assert.IsFalse(rig.Hud.ComboStillShown);
            }
        }

        // ---- the district and the map

        [Test]
        public void TheBeacon_IsOff_InTheWaves()
        {
            Assert.IsFalse(DistrictView.BeaconOn(new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1)));
        }

        [Test]
        public void TheBeacon_IsOn_AfterExtractOpen()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            r.Dev.God = true; r.Dev.Freeze = true; r.DevSpliceRelays(); r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            r.Step(Idle(r));
            bool opened = false; foreach (var e in r.Events) if (e.Type == HlEv.ExtractOpen) opened = true;
            Assert.IsTrue(opened); Assert.IsTrue(DistrictView.BeaconOn(r));
        }

        [Test]
        public void TheDistrict_RaisesTheBeacon_WhenThePointLights()
        {
            var r = AtApproach();
            var dv = new GameObject("district").AddComponent<DistrictView>();
            try { dv.TickExtract(r, null, 0f); Assert.IsTrue(dv.BeaconShown); }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void TheFloorRing_FillsWithTheCharge()
        {
            var r = Charging(1, 0.4f);
            Assert.AreEqual(0.4f, DistrictView.RingFill(r), 1e-5f);
            var dv = new GameObject("district").AddComponent<DistrictView>();
            try { dv.TickExtract(r, null, 0f); Assert.AreEqual(0.4f, dv.FillShown, 1f / DistrictView.FillSegments); }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }

        // ---- the zone wall (kr0 2026-11-11: "make the extraction bubble be more obvious")

        // GDD-D103: no zone while the terminal waits (the beacon only), then the wall, the ring and the edge grow with the sim's radius.
        [Test]
        public void NoZoneWall_WhileTheTerminalWaits()
        {
            var r = AtApproach(); Away(r, 0);
            if (DistrictView.FieldPreview(r, Vector2.Distance(new Vector2(r.Mechs[0].X, r.Mechs[0].Z), new Vector2(r.ExtractX, r.ExtractZ))) > 0f) r.DevTeleport(r.Mechs[0], r.ExtractX + r.ZoneFull + DistrictView.PreviewMargin + 5f, r.ExtractZ);
            var dv = new GameObject("district").AddComponent<DistrictView>(); dv.LocalIdx = 0;
            try
            {
                dv.TickExtract(r, null, 0f);
                Assert.IsTrue(dv.BeaconShown); Assert.IsFalse(dv.WallShown); Assert.IsFalse(dv.ZoneShown);
            }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }

        // kr0 2026-12-07 (GDD-D265 note, "when user is close to it can we see the field"): a faint ghost of the field at the full radius from
        // PreviewMargin metres outside the edge, full from the edge in; none once the zone is up (it grows as before) or before the point lights.
        [Test]
        public void TheFieldPreview_FadesInAsThePilotNears_TheLitUplink()
        {
            var r = AtApproach();
            Assert.AreEqual(0f, DistrictView.FieldPreview(r, r.ZoneFull + DistrictView.PreviewMargin + 1f));
            float mid = DistrictView.FieldPreview(r, r.ZoneFull + DistrictView.PreviewMargin * 0.5f);
            Assert.Greater(mid, 0f); Assert.Less(mid, 1f);
            Assert.AreEqual(1f, DistrictView.FieldPreview(r, r.ZoneFull - 1f));
            Assert.AreEqual(0f, DistrictView.FieldPreview(r, -1f), "no living local pilot");
            Assert.AreEqual(0f, DistrictView.FieldPreview(Growing(10), 0f), "the zone is up: the real field");
        }

        [Test]
        public void NearTheLitUplink_TheFieldGhostStandsAtTheFullRadius_WithNoFill()
        {
            var r = AtApproach(); ToPoint(r, 0, 4f);
            var dv = new GameObject("district").AddComponent<DistrictView>(); dv.LocalIdx = 0;
            try
            {
                dv.TickExtract(r, null, 0f);
                Assert.AreEqual(1f, dv.PreviewShown, 1e-4f);
                Assert.IsTrue(dv.WallShown); Assert.AreEqual(r.ZoneFull, dv.WallRadiusShown, 1e-3f);
                Assert.AreEqual(0f, dv.FillShown, "nothing charges");
                Assert.AreEqual(DistrictView.WallOutside * DistrictView.PreviewStrength, dv.WallStrengthShown, 1e-4f, "faint");
                Assert.AreEqual(0f, r.ZoneR, "the sim has no zone yet");
            }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void TheZoneWallAndEdge_GrowWithTheSimsRadius()
        {
            var r = Growing((int)(HlTune.ZoneGrowTime * 60 / 2));   // half the grow time
            var dv = new GameObject("district").AddComponent<DistrictView>(); dv.LocalIdx = 0;
            try
            {
                dv.TickExtract(r, null, 0f);
                Assert.AreEqual(HlTune.ZoneRadius * 0.5f, r.ZoneR, 1e-3f);
                Assert.IsTrue(dv.WallShown); Assert.AreEqual(r.ZoneR, dv.WallRadiusShown, 1e-3f);
                Assert.AreEqual(DistrictView.EdgeOuter * 0.5f, dv.EdgeRadiusShown, 1e-3f);
                for (int t = 0; t < (int)(HlTune.ZoneGrowTime * 60 / 2); t++) { r.Step(Idle(r)); r.Events.Clear(); }
                dv.TickExtract(r, null, 0f);
                Assert.AreEqual(HlTune.ZoneRadius, dv.WallRadiusShown, 1e-3f);
                Assert.AreEqual(DistrictView.EdgeOuter, dv.EdgeRadiusShown, 1e-3f);
            }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }

        // EX-7 / reviewer item 6: when the generator had to shrink the pad (Level.ExtractR 40), the sim's zone follows (ZoneFull) and the ring follows ZoneR, not the 45 constant.
        [Test]
        public void TheZoneWall_FollowsZoneR_WhenThePadWasShrunk()
        {
            var r = Growing(0); r.Level.ExtractR = 40;
            var dv = new GameObject("district").AddComponent<DistrictView>(); dv.LocalIdx = 0;
            try
            {
                for (int t = 0; t < (int)(HlTune.ZoneGrowTime * 60) + 1; t++) { r.Step(Idle(r)); r.Events.Clear(); }
                Assert.AreEqual(40f, r.ZoneR, 1e-3f);
                dv.TickExtract(r, null, 0f);
                Assert.AreEqual(r.ZoneR, dv.WallRadiusShown, 1e-3f, "the wall is the sim's radius");
            }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void TheZoneWall_StandsAtTheFullRadius_InTheCharge()
        {
            var r = Charging(1, 0.2f);
            var dv = new GameObject("district").AddComponent<DistrictView>(); dv.LocalIdx = 0;
            try { dv.TickExtract(r, null, 0f); Assert.AreEqual(HlTune.ZoneRadius, dv.WallRadiusShown, 1e-4f); }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }

        // ---- the uplink terminal (GDD-D103)

        [Test]
        public void TheTerminal_StandsOnThePoint_FromTheFirstWave()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            var dv = new GameObject("district").AddComponent<DistrictView>(); dv.LocalIdx = 0;
            try
            {
                dv.TickExtract(r, null, 0f);
                Assert.IsTrue(dv.TerminalShown); Assert.IsFalse(dv.BeaconShown);
                Assert.AreEqual(new Vector3(r.ExtractX, r.ExtractY, r.ExtractZ), dv.TerminalAt);
                Assert.AreEqual(DistrictView.TerminalScreenDim, dv.ScreenGlowShown, "dark until the point lights");
                Assert.AreEqual(0, dv.GetComponentsInChildren<Collider>().Length, "a view: no colliders");
            }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void TheTerminalsScreen_LightsAtTheApproach_AndRisesWithTheHold()
        {
            var r = AtApproach();
            Assert.AreEqual(DistrictView.TerminalScreenLit, DistrictView.ScreenGlow(r, 0f));
            Assert.Greater(DistrictView.ScreenGlow(r, 0.5f), DistrictView.ScreenGlow(r, 0f));
            Assert.AreEqual(DistrictView.TerminalScreenHeld, DistrictView.ScreenGlow(r, 1f));
            Assert.Greater(DistrictView.TerminalScreenLit, DistrictView.TerminalScreenDim);
        }

        [Test]
        public void TheFloorEdgeAndFill_SitInsideTheSimsRadius()
        {
            Assert.LessOrEqual(DistrictView.FillOuter, HlTune.ZoneRadius);
            Assert.That(DistrictView.EdgeInner, Is.InRange(HlTune.ZoneRadius - 0.5f, HlTune.ZoneRadius), "the edge line marks the radius itself");
            Assert.Less(DistrictView.FillOuter, DistrictView.EdgeInner, "the fill arc runs inside the edge line");
        }

        [Test]
        public void TheZoneWall_IsBrighter_WhileIAmOutsideDuringTheCharge()
        {
            var r = Charging(1, 0.3f); var m = r.Mechs[0];
            r.DevTeleport(m, r.ExtractX, r.ExtractZ); Assert.AreEqual(DistrictView.WallInside, DistrictView.WallStrength(r, m));
            r.DevTeleport(m, r.ExtractX + HlTune.ZoneRadius + 4, r.ExtractZ); Assert.AreEqual(DistrictView.WallOutside, DistrictView.WallStrength(r, m));
            Assert.Greater(DistrictView.WallOutside, DistrictView.WallInside);
        }

        [Test]
        public void TheZoneWall_PulsesSlowlyWhilePaused_AndHoldsStillWithReducedEffects()
        {
            var r = Charging(1, 0.3f); var m = r.Mechs[0];
            r.DevTeleport(m, r.ExtractX + HlTune.ZoneRadius + 4, r.ExtractZ);
            Assert.IsTrue(DistrictView.ChargePaused(r));
            Assert.LessOrEqual(DistrictView.PausedHz, 1f, "a slow breath, never a strobe");
            Assert.Greater(Mathf.Abs(DistrictView.WallPulse(r, 0f, false) - DistrictView.WallPulse(r, 0.7f, false)), 0.2f, "it pulses while paused");
            Assert.AreEqual(DistrictView.WallPulse(r, 0f, true), DistrictView.WallPulse(r, 0.7f, true), "reduced effects: still");
        }

        [Test]
        public void TheZoneField_UnderReducedEffects_DoesNotScroll_AndEmergesHalfAsBright()
        {
            Assert.AreEqual(0f, DistrictView.FieldDrift(true), "reduced effects: the scan and shimmer hold still");
            Assert.AreEqual(1f, DistrictView.FieldDrift(false));
            Assert.AreEqual(0.4f, DistrictView.FieldGrow(0.8f, true), 1e-5f, "reduced effects: _Grow is halved");
            Assert.AreEqual(0.8f, DistrictView.FieldGrow(0.8f, false), 1e-5f);
        }

        [Test]
        public void TheZoneFieldShader_KeepsTheEdgeSeamThinAndLow()
        {
            // the dome edge fix (review 2026-11-13 should-fix 1): a narrow cut band, a low alpha for it, a lower cap, the seam faded off the floor
            var src = System.IO.File.ReadAllText("Assets/Hardlight/Shaders/HlZoneField.shader");
            StringAssert.Contains("/ 0.5);", src, "the cut band is 0.5 m, not 1.6 m");
            StringAssert.Contains("cut * 0.12", src, "the cut adds at most 0.12 alpha");
            StringAssert.Contains("min(a, 0.4)", src, "the cap is 0.4, not 0.6");
            StringAssert.Contains("cut *= 1.0 - smoothstep(0.0, 0.08, h)", src, "the seam fades away from the floor");
        }

        [Test]
        public void TheFloorRing_IsEmptyBeforeTheCharge_AndFullAtThePrompt()
        {
            var r = AtApproach(); Assert.AreEqual(0f, DistrictView.RingFill(r));
            r.Phase = ExtractPhase.Choose; Assert.AreEqual(1f, DistrictView.RingFill(r));
        }

        [Test]
        public void TheBeacon_UsesCrewColoursNeverStateRed()
        {
            var r = AtApproach();
            Assert.IsFalse(Hardlight.Runtime.Feel.HlPalette.IsGovernmentRed(DistrictView.BeaconColour(r)));
            r.Phase = ExtractPhase.Choose; Assert.IsFalse(Hardlight.Runtime.Feel.HlPalette.IsGovernmentRed(DistrictView.BeaconColour(r)));
        }

        [Test]
        public void TheMapLabel_GivesTheDistance_ThenTheCharge()
        {
            var r = AtApproach(); Away(r, 0);
            StringAssert.StartsWith("UPLINK  ·  ", NetsightView.ExtractLabel(r, r.Mechs[0])); StringAssert.EndsWith(" m", NetsightView.ExtractLabel(r, r.Mechs[0]));
            r.Phase = ExtractPhase.Charge; r.Charge = 0.5f;
            Assert.AreEqual("HOLD THE ZONE  ·  50%", NetsightView.ExtractLabel(r, r.Mechs[0]));
        }

        [Test]
        public void TheReport_SaysWhatWasLeftOnTheFloor()
        {
            var tot = new WaveStats();
            StringAssert.EndsWith("\nLeft on the floor: 12", Hardlight.Runtime.Ui.ReportScreen.Highlights(tot, 0, false, 12));
            StringAssert.DoesNotContain("Left on the floor", Hardlight.Runtime.Ui.ReportScreen.Highlights(tot, 0, false, 0));
        }

        // ---- quiet beacons (game-feel 2026-11-17, recs 1, 3, 7): the Uplink column steps down once the zone is up

        static DistrictView Dv() { var dv = new GameObject("district").AddComponent<DistrictView>(); dv.LocalIdx = 0; return dv; }

        [Test]
        public void UplinkColumn_Stays260m_InTheApproach_GDD_D101()
        {
            var r = AtApproach(); var dv = Dv();
            try
            {
                dv.TickExtract(r, null, 0f); Assert.AreEqual(260f, dv.ColumnHeightShown, 1e-3f);
                dv.TickExtract(r, null, 30f); Assert.AreEqual(260f, dv.ColumnHeightShown, 1e-3f, "the whole approach");
            }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void UplinkColumn_StepsDownTo40m_InOneSecond_OnceTheZoneIsUp()
        {
            Assert.AreEqual(260f, DistrictView.ColumnHeight(0f, -1f, false), 1e-3f, "the first zone frame");
            float half = DistrictView.ColumnHeight(0.5f, -1f, false);
            Assert.Less(half, 150f, "ease-out: most of the drop in the first half"); Assert.Greater(half, 40f);
            Assert.AreEqual(40f, DistrictView.ColumnHeight(1f, -1f, false), 1e-3f);
            Assert.AreEqual(40f, DistrictView.ColumnHeight(9f, -1f, false), 1e-3f);
            var r = Charging(1, 0.3f); var dv = Dv();   // a late join: first seen with the zone up
            try { dv.TickExtract(r, null, 5f); Assert.AreEqual(40f, dv.ColumnHeightShown, 1e-3f, "a late join starts at 40 m"); }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void UplinkColumn_WidthIs3_2m_AndNeverWidens_WhileTheZoneIsUp()
        {
            Assert.AreEqual(3.2f, DistrictView.ColumnWidth(600f, true, false), 1e-4f);
            Assert.AreEqual(3.2f, DistrictView.ColumnWidth(5f, true, false), 1e-4f);
            Assert.Greater(DistrictView.ColumnWidth(600f, false, false), 3.2f, "the approach still widens with distance");
        }

        [Test]
        public void UplinkColumn_LadderStops_AndPulseHolds0_8_DuringTheCharge()
        {
            var r = Charging(1, 0.3f); ToPoint(r, 0); var dv = Dv();
            try
            {
                dv.TickExtract(r, null, 1f); Assert.AreEqual(0f, dv.ColumnDriftShown); Assert.AreEqual(0.8f, dv.ColumnPulseShown, 1e-4f);
                dv.TickExtract(r, null, 1.7f); Assert.AreEqual(0.8f, dv.ColumnPulseShown, 1e-4f, "no breath");
            }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void UplinkGhost_IsOff_WhileTheLocalPilotIsInTheZone()
        {
            var r = Charging(1, 0.3f); ToPoint(r, 0); var dv = Dv();
            try
            {
                dv.TickExtract(r, null, 0f); Assert.AreEqual(0f, dv.GhostFadeShown, "in the zone");
                Away(r, 0); dv.TickExtract(r, null, 0.1f); Assert.AreEqual(1f, dv.GhostFadeShown, "out of it: the ghost shows the way back");
            }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }

        // QA 2026-11-30 (shots 51, 52, 56): the mech vanished inside the column during the hack and the boss's first seconds
        [Test]
        public void TheColumn_ThinsAroundThePilotAtThePoint_AndIsWholeFarOut()
        {
            Assert.AreEqual(DistrictView.ThinMin, DistrictView.ColumnThin(0f), 1e-5f);
            Assert.AreEqual(1f, DistrictView.ColumnThin(DistrictView.ThinFar + 1f), 1e-5f);
            Assert.Less(DistrictView.ColumnThin(0f) * DistrictView.BeaconWidth, 1f, "under a metre: the 6.5 m mech shows beside it");
            Assert.Greater(DistrictView.ColumnThin(6f), DistrictView.ColumnThin(4f), "it widens as the pilot walks off");
            var r = Charging(1, 0.3f); ToPoint(r, 0); var dv = Dv();
            try
            {
                dv.TickExtract(r, null, 0f);
                float near = dv.ColumnWidthShown;
                Assert.Less(near, DistrictView.BeaconWidth * 0.5f, "a pilot on the point");
                Away(r, 0); dv.TickExtract(r, null, 0.1f);
                Assert.Greater(dv.ColumnWidthShown, near, "off it: the column widens again");
            }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void UplinkReady_FlaresTo260mInReadyColour_ThenBackTo40m()
        {
            var r = Charging(1, 0.9f); ToPoint(r, 0); var dv = Dv();
            try
            {
                dv.TickExtract(r, null, 0f); Assert.AreEqual(40f, dv.ColumnHeightShown, 1e-3f);
                r.Phase = ExtractPhase.Choose;
                dv.TickExtract(r, null, 1f); dv.TickExtract(r, null, 1.5f);
                Assert.AreEqual(260f, dv.ColumnHeightShown, 1e-3f, "the flare"); Assert.AreEqual(DistrictView.FlareWidth * DistrictView.ColumnThin(0f), dv.ColumnWidthShown, 1e-4f, "the flare, thinned while I stand at the point");
                Assert.AreEqual(DistrictView.ReadyColour, dv.ColumnColourShown); Assert.AreEqual(1f, dv.ColumnPulseShown);
                dv.TickExtract(r, null, 4f);
                Assert.AreEqual(40f, dv.ColumnHeightShown, 1e-3f, "back to 40 m"); Assert.AreEqual(DistrictView.ReadyColour, dv.ColumnColourShown, "in ReadyColour");
            }
            finally { Object.DestroyImmediate(dv.gameObject); }
            Assert.AreEqual(40f, DistrictView.ColumnHeight(5f, 0.5f, true), 1e-3f, "reduced effects: the colour change only");
        }

        [Test]
        public void ZoneFloor_IsEdgeFillAndDomeOnly()
        {
            var r = Charging(1, 0.3f); var dv = Dv();
            try
            {
                dv.TickExtract(r, null, 0f);
                Assert.IsTrue(dv.ZoneShown); Assert.IsTrue(dv.WallShown);
                Assert.IsNull(dv.transform.Find("extract ring"), "no dashed ring, thin line or hatch quad for the zone");
                Assert.IsNotNull(dv.transform.Find("extract edge")); Assert.IsNotNull(dv.transform.Find("extract fill"));
            }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void ReducedEffects_HoldTheLadderAndTheRingDash()
        {
            var src = System.IO.File.ReadAllText("Assets/Hardlight/Shaders/HlPodBeacon.shader");
            StringAssert.Contains("_Time.y * 0.45 * _Drift", src, "the ladder");
            StringAssert.Contains("_Time.y * 0.08 * _Drift", src, "the ring dash");
            var r = AtApproach(); var dv = Dv(); bool was = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            try
            {
                Hardlight.Runtime.Feel.FeelSettings.Reduced = true; dv.TickExtract(r, null, 0f); Assert.AreEqual(0f, dv.ColumnDriftShown, "F8: the approach ladder holds");
                Hardlight.Runtime.Feel.FeelSettings.Reduced = false; dv.TickExtract(r, null, 0.1f); Assert.AreEqual(1f, dv.ColumnDriftShown);
            }
            finally { Hardlight.Runtime.Feel.FeelSettings.Reduced = was; Object.DestroyImmediate(dv.gameObject); }
        }
    }
}
