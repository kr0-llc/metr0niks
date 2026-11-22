using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // GDD-D166, the vault feel (views only): the Netsight count and legend, the hold prompt, First Light's nudge, the caps. One rule per test.
    public class HardlightVaultFeelTests
    {
        GameObject g;
        [SetUp] public void Up() { g = new GameObject("vault feel test"); }
        [TearDown] public void Down() { Object.DestroyImmediate(g); }

        static Raid Undercity() => new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);

        // Cracks vault v the sim's way: the mech on the door cell holds E past VaultTune.HoldTime (views never write a vault).
        static void Crack(Raid r, Vault v)
        {
            r.Dev.God = true; r.ClearEnemies(); r.Events.Clear();
            int cx = Mathf.FloorToInt(v.X), cz = Mathf.FloorToInt(v.Z), cy = (int)v.Floor + 1; var g = r.District.Grid;
            float ox = g.Get(cx + 1, cy, cz) != 0 ? -1 : g.Get(cx - 1, cy, cz) != 0 ? 1 : 0, oz = ox != 0 ? 0 : g.Get(cx, cy, cz + 1) != 0 ? -1 : 1;
            r.DevTeleport(r.Mechs[0], v.X + ox * 2.5f, v.Z + oz * 2.5f, v.Floor);   // 2.5 m out of the door, on the street
            var inp = new PilotInput[r.Mechs.Count]; inp[0] = inp[0].WithUse(true);
            for (int t = 0; t < 200 && !v.Cracked && r.State == RaidState.Playing; t++) { r.Step(inp); r.Events.Clear(); }
            Assert.IsTrue(v.Cracked, "the hold cracked it");
        }

        NetsightScreen Map(out Camera cam)
        {
            var map = NetsightScreen.Create(g.transform, HlUi.Letter, HlUi.Shout);
            cam = new GameObject("cam").AddComponent<Camera>(); cam.transform.SetParent(g.transform, false);
            cam.transform.position = new Vector3(240, 900, 160); cam.transform.rotation = Quaternion.Euler(90, 0, 0);
            map.Begin(cam, "NETSIGHT");
            return map;
        }

        [Test] public void TheCountCard_SaysTheVaultsLeft() { Assert.AreEqual("VAULTS LEFT 3", NetsightVaults.CountText(3)); }

        [Test]
        public void TheNetsightMap_CountsTheUndercitysVaults_AndACrackedOne()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, null, null, 1);
            Assert.AreEqual(4, r.Vaults.Count, "three street vaults and the podium vault");
            var map = Map(out _);
            map.DrawMarkers(r, 0);
            Assert.AreEqual(NetsightVaults.CountRich(4), map.Vaults.CountShown);
            Crack(r, r.Vaults[1]);
            map.DrawMarkers(r, 0);
            Assert.AreEqual(NetsightVaults.CountRich(3), map.Vaults.CountShown);
        }

        [Test]
        public void TheNetsightMap_DrawsAWatchLineForEveryCamera()
        {
            var r = Undercity();
            var map = Map(out _);
            map.DrawMarkers(r, 0);
            Assert.AreEqual(r.Cameras.Count, map.Vaults.LinesShown, "each camera's thin line to its door (the whole district is in the lens)");
            Assert.AreEqual(r.Vaults.Count, map.Vaults.BoxesShown);
        }

        [Test]
        public void TheLegend_HasAVaultRow_WhenTheDistrictHasVaults()
        {
            var r = Undercity();
            var map = Map(out _);
            map.ToggleLegend();
            map.DrawMarkers(r, 0);
            Assert.AreEqual(NetsightVaults.LegendWords, map.LegendText(NetsightScreen.LegendRow.Vault));
            StringAssert.StartsWith("VAULT", map.LegendText(NetsightScreen.LegendRow.Vault));
        }

        [Test]
        public void TheVaultLegendRow_StaysOutOfLegendFor_SoTheOldRowsAreUnchanged()
        {
            Assert.IsFalse(NetsightScreen.LegendFor(Undercity(), 0).HasFlag(NetsightScreen.LegendRow.Vault));
            Assert.AreEqual(NetsightScreen.LegendRow.Vault | NetsightScreen.LegendRow.Camera, NetsightVaults.LegendFor(Undercity()));
        }

        [Test] public void ThePrompt_SaysHoldEToCrackTheVault() { Assert.AreEqual("HOLD E · CRACK VAULT", VaultFeel.Prompt()); }

        [Test] public void ThePrompt_FollowsARemappedUseKey() { Assert.AreEqual("HOLD F · CRACK VAULT", VaultFeel.Prompt("F")); }

        [Test]
        public void ThePrompt_ShowsOnlyWithinTheSimsReach()
        {
            var r = Undercity(); var v = r.Vaults[1];
            Assert.IsTrue(VaultFeel.InReach(v, v.X + VaultTune.Reach - 0.1f, v.Floor, v.Z));
            Assert.IsFalse(VaultFeel.InReach(v, v.X + VaultTune.Reach + 0.1f, v.Floor, v.Z));
        }

        [Test] public void TheFallbackNudge_SaysAfterThisWave() { Assert.AreEqual("STATE VAULT NEARBY · CHECK NETSIGHT AFTER THIS WAVE", VaultFeel.NudgeText()); }

        [Test] public void TheNudgeCard_IsShort() { Assert.LessOrEqual(VaultFeel.NudgeLife, 1.7f); }

        static readonly int D = VaultNudge.DelayTicks;

        [Test]
        public void TheNudge_ShowsOnceAtAlert1_AfterWave1sClear()
        {
            var n = new VaultNudge();
            n.OnWaveCleared(1, 1, 4, 0, 100);
            Assert.IsFalse(n.Tick(100 + D / 2, 0), "not on the clear's own beat");
            Assert.IsTrue(n.Tick(100 + D, 0));
            Assert.IsFalse(n.Tick(100 + D + 60, 0), "once");
            n.OnWaveCleared(1, 1, 4, 0, 500);
            Assert.IsFalse(n.Tick(500 + 10 * D, 0), "never again this raid");
        }

        [Test]
        public void TheNudge_RunsOnSimTicks_SoAPauseHoldsIt()
        {
            var n = new VaultNudge();
            n.OnWaveCleared(1, 1, 4, 0, 100);
            for (int frame = 0; frame < 600; frame++) Assert.IsFalse(n.Tick(100 + D - 1, 0), "the tick stands still under a pause");
            Assert.IsTrue(n.Tick(100 + D, 0));
        }

        [Test]
        public void TheNudge_IsDroppedByARejoinFastForward()
        {
            var n = new VaultNudge();
            n.OnWaveCleared(1, 1, 4, 0, 100);
            n.Skip();
            Assert.IsFalse(n.Tick(100 + 10 * D, 0));
        }

        [Test]
        public void TheNudge_NeverShowsAtAlert2()
        {
            var n = new VaultNudge();
            n.OnWaveCleared(1, 2, 4, 0, 100);
            Assert.IsFalse(n.Tick(100 + 10 * D, 0));
        }

        [Test]
        public void TheNudge_WaitsForWave1sClear_NotAnotherWave()
        {
            var n = new VaultNudge();
            n.OnWaveCleared(2, 1, 4, 0, 100);
            Assert.IsFalse(n.Tick(100 + 10 * D, 0));
        }

        [Test]
        public void TheNudge_StaysQuiet_WhenAVaultIsAlreadyCracked()
        {
            var n = new VaultNudge();
            n.OnWaveCleared(1, 1, 4, 1, 100);
            Assert.IsFalse(n.Tick(100 + 10 * D, 1));
            var m = new VaultNudge();
            m.OnWaveCleared(1, 1, 4, 0, 100);
            Assert.IsFalse(m.Tick(100 + D, 1), "a vault cracked while it waits cancels it");
        }

        [Test] public void TheNudge_NeedsAVaultOnTheMap() { var n = new VaultNudge(); n.OnWaveCleared(1, 1, 0, 0, 100); Assert.IsFalse(n.Tick(100 + 10 * D, 0)); }

        [Test]
        public void TheNudgesPulse_WaitsForTheNextLullOrTheMap()
        {
            var n = new VaultNudge();
            n.OnWaveCleared(1, 1, 4, 0, 100); Assert.IsTrue(n.Tick(100 + D, 0));
            Assert.IsFalse(n.PulseDue(false, false), "not into wave 2");
            Assert.IsTrue(n.PulseDue(true, false), "the next lull");
            Assert.IsFalse(n.PulseDue(true, true), "once");
            var m = new VaultNudge();
            m.OnWaveCleared(1, 1, 4, 0, 100); m.Tick(100 + D, 0);
            Assert.IsTrue(m.PulseDue(false, true), "or the map opening");
        }

        [Test] public void TheNetsightPulse_LastsEightSeconds() { Assert.AreEqual(8f, NetsightVaults.PulseTime); Assert.Greater(NetsightVaults.PulseAlpha(7f), 0f); Assert.AreEqual(0f, NetsightVaults.PulseAlpha(8f)); }

        [Test]
        public void TheDoorGlow_IsDarkBeyondGlowR_AndLitInside()
        {
            Assert.AreEqual(0f, VaultFeel.Glow(VaultFeel.GlowR)); Assert.AreEqual(0f, VaultFeel.Glow(90f));
            Assert.Greater(VaultFeel.Glow(VaultFeel.GlowR - 1f), 0f); Assert.AreEqual(1f, VaultFeel.Glow(0f), 1e-4f);
        }

        [Test] public void ASealedDoor_DoesNotGlow() { Assert.AreEqual(0f, VaultFeel.DoorGlow(5f, true)); Assert.Greater(VaultFeel.DoorGlow(5f, false), 0f); }

        [Test] public void ASealedVault_ReadsSealedOnTheMap() { Assert.AreEqual("SEALED", NetsightVaults.WordFor(false, true)); Assert.AreEqual("CRACKED", NetsightVaults.WordFor(true, true)); Assert.AreEqual("VAULT", NetsightVaults.WordFor(false, false)); }

        [Test]
        public void ThePrompt_IsGone_OnceTheDoorsSeal()
        {
            var r = Undercity(); var v = r.Vaults[1]; var m = r.Mechs[0];
            r.DevTeleport(m, v.X + 1f, v.Z);
            Assert.AreEqual(1, VaultFeel.PromptVault(r, m), "in reach while the doors are open");
            r.Phase = ExtractPhase.Boss;
            Assert.IsTrue(r.VaultsSealed);
            Assert.AreEqual(-1, VaultFeel.PromptVault(r, m));
        }

        [Test] public void ThePromptSubLine_PricesTheStandingCameras() { Assert.AreEqual("SQUAD 4 · 2 CAMERAS", VaultFeel.SquadLine(2)); Assert.AreEqual("SQUAD 3 · 1 CAMERA", VaultFeel.SquadLine(1)); }

        [Test] public void ACameraDown_SaysTheSquadShrinks() { Assert.AreEqual("CAMERA DOWN · SQUAD -1", VaultFeel.CamDownText); Assert.LessOrEqual(VaultFeel.CamDownLife, 1f); }

        [Test] public void TheLegend_PricesACamera() { Assert.AreEqual("CAMERA: +1 WALKER", NetsightVaults.CameraLegendWords); }

        [Test] public void TheSquadCard_SitsAboveTheCrosshair_600Wide() { Assert.AreEqual(new Vector2(0, 200), VaultFeel.CallAt); Assert.AreEqual(600f, VaultFeel.CallW); }

        [Test] public void TheSealWarning_CountsTheVaultsLeft_AndIsSilentWithNone() { Assert.AreEqual("VAULTS SEAL AT ACTIVATION · 2 LEFT", VaultFeel.SealText(2)); Assert.IsNull(VaultFeel.SealText(0)); }

        [Test] public void TheConeThinsUpClose() { Assert.AreEqual(0.3f, VaultFeel.ConeNear(4f), 1e-4f); Assert.AreEqual(1f, VaultFeel.ConeNear(11f), 1e-4f); }

        [Test] public void TheLensEase_TakesFourTenthsEachWay() { Assert.AreEqual(1f, VaultFeel.Ease(0f, true, VaultFeel.EaseTime)); Assert.AreEqual(0f, VaultFeel.Ease(1f, false, VaultFeel.EaseTime)); Assert.AreEqual(3.5f, VaultFeel.EaseSide); Assert.AreEqual(1.5f, VaultFeel.EaseUp); }

        [Test] public void AWatchLine_GoesGreyOnceTheCameraOrItsVaultIsDone() { Assert.IsTrue(NetsightVaults.LineLive(false, false, false)); Assert.IsFalse(NetsightVaults.LineLive(true, false, false)); Assert.IsFalse(NetsightVaults.LineLive(false, true, false)); Assert.IsFalse(NetsightVaults.LineLive(false, false, true)); }

        [Test]
        public void AChevron_StaysClearOfThePowerCards()
        {
            var size = new Vector2(1920, 1080);
            var p = NetsightVaults.EdgePoint(new Vector2(960, -400), size);
            Assert.GreaterOrEqual(p.y, NetsightVaults.EdgeBottom - 1e-3f);
            Assert.IsTrue(NetsightVaults.Inside(new Vector2(960, 540), size));
            Assert.IsFalse(NetsightVaults.Inside(new Vector2(960, 100), size), "under the cards a vault gets a chevron");
        }

        [Test]
        public void TheMap_PointsAtAVaultOffTheFrame()
        {
            var r = Undercity();
            var map = Map(out var cam);
            cam.transform.position = new Vector3(-400, 120, -400); cam.transform.rotation = Quaternion.Euler(30, 180, 0);   // facing away from the district
            map.DrawMarkers(r, 0);
            Assert.AreEqual(r.Vaults.Count, map.Vaults.EdgesShown);
        }

        [Test] public void TheDoorGlow_ReachesSixtyMetres() { Assert.AreEqual(60f, VaultFeel.GlowR); }

        [Test] public void TheCountCard_InkWordsWithAnAmberNumber() { Assert.AreEqual("VAULTS LEFT <color=#d98200>3</color>", NetsightVaults.CountRich(3)); }

        [Test] public void ThePriceChip_RedsOnlyTheSquad() { Assert.AreEqual("<color=#ff2a3c>SQUAD 4</color> · 2 CAMERAS", VaultFeel.PriceChip(2)); Assert.AreEqual(30, VaultFeel.PriceFont); }

        [Test]
        public void ThePriceChip_ShowsFrom12m_WhileACameraStands()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, null, null, 1); var v = r.Vaults[1]; var m = r.Mechs[0];
            r.DevTeleport(m, v.X, v.Z + 30f, v.Floor);
            Assert.AreEqual(-1, VaultFeel.PriceVault(r, m), "not from 30 m");
            m.X = v.X; m.Z = v.Z + 11f; m.Y = v.Floor;
            Assert.AreEqual(1, VaultFeel.PriceVault(r, m), "from 12 m, outside the 4 m reach");
        }

        [Test] public void TheSquadCard_IsBone34() { Assert.AreEqual(34, VaultFeel.CallFont); Assert.AreEqual(0.3f, VaultFeel.UnderCardAlpha); }

        [Test] public void TheNetsightLoadLines_AreNotAmber() { Assert.IsFalse(Hardlight.Runtime.NetsightView.LoadColour.r > 0.9f && Hardlight.Runtime.NetsightView.LoadColour.b < 0.4f, "amber on this map means a vault or an Elite"); }

        [Test] public void TheSquadCallout_CountsTwoDronesAndAWalkerPerStandingCamera() { Assert.AreEqual(4, VaultFeel.SquadSize(2)); Assert.AreEqual(2, VaultFeel.SquadSize(0)); Assert.AreEqual("RESPONSE SQUAD INBOUND · 4", VaultFeel.SquadText(4)); }

        [Test] public void TheBreachBurst_StaysUnderItsCap_AndReducedEffectsHalveIt()
        {
            Assert.LessOrEqual(VaultFeel.BreachParticles(false), VaultFeel.MaxBurst);
            Assert.LessOrEqual(VaultFeel.BreachParticles(true) * 2, VaultFeel.BreachParticles(false) + 4);
        }

        [Test] public void TheBreachShake_FallsOffWithDistance() { Assert.AreEqual(1f, VaultFeel.Fall(5f)); Assert.AreEqual(0f, VaultFeel.Fall(VaultFeel.FarR)); Assert.LessOrEqual(VaultFeel.BreachTrauma, 0.5f); }

        [Test] public void ACallout_FadesInAndOut_NeverFlashes()
        {
            Assert.AreEqual(0f, VaultFeel.CallAlpha(0f, VaultFeel.CallLife)); Assert.AreEqual(0f, VaultFeel.CallAlpha(VaultFeel.CallLife, VaultFeel.CallLife));
            Assert.AreEqual(1f, VaultFeel.CallAlpha(1f, VaultFeel.CallLife));
        }
    }
}
