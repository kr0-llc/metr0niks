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

        NetsightScreen Map(out Camera cam)
        {
            var map = NetsightScreen.Create(g.transform, HlUi.Letter, HlUi.Shout);
            cam = new GameObject("cam").AddComponent<Camera>(); cam.transform.SetParent(g.transform, false);
            cam.transform.position = new Vector3(240, 900, 160); cam.transform.rotation = Quaternion.Euler(90, 0, 0);
            map.Begin(cam, "NETSIGHT");
            return map;
        }

        [Test] public void TheCountCard_SaysVaultsCrackedOfTotal() { Assert.AreEqual("VAULTS 1 OF 4", NetsightVaults.CountText(1, 4)); }

        [Test]
        public void TheNetsightMap_CountsTheUndercitysVaults_AndACrackedOne()
        {
            var r = Undercity();
            Assert.AreEqual(4, r.Vaults.Count, "three street vaults and the podium vault");
            var map = Map(out _);
            map.DrawMarkers(r, 0);
            Assert.AreEqual("VAULTS 0 OF 4", map.Vaults.CountShown);
            r.Vaults[1].Cracked = true;
            map.DrawMarkers(r, 0);
            Assert.AreEqual("VAULTS 1 OF 4", map.Vaults.CountShown);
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
            Assert.AreEqual(NetsightScreen.LegendRow.Vault, NetsightVaults.LegendFor(Undercity()));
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

        [Test] public void TheFallbackNudge_NamesNetsightAndItsKey() { Assert.AreEqual("STATE VAULT NEARBY · OPEN NETSIGHT (TAB)", VaultFeel.NudgeText()); }

        [Test]
        public void TheNudge_ShowsOnceAtAlert1_AfterWave1sClear()
        {
            var n = new VaultNudge();
            n.OnWaveCleared(1, 1, 4, 0);
            Assert.IsFalse(n.Tick(VaultNudge.Delay * 0.5f, 0), "not on the clear's own beat");
            Assert.IsTrue(n.Tick(VaultNudge.Delay, 0));
            Assert.IsFalse(n.Tick(1f, 0), "once");
            n.OnWaveCleared(1, 1, 4, 0);
            Assert.IsFalse(n.Tick(10f, 0), "never again this raid");
        }

        [Test]
        public void TheNudge_NeverShowsAtAlert2()
        {
            var n = new VaultNudge();
            n.OnWaveCleared(1, 2, 4, 0);
            Assert.IsFalse(n.Tick(10f, 0));
        }

        [Test]
        public void TheNudge_WaitsForWave1sClear_NotAnotherWave()
        {
            var n = new VaultNudge();
            n.OnWaveCleared(2, 1, 4, 0);
            Assert.IsFalse(n.Tick(10f, 0));
        }

        [Test]
        public void TheNudge_StaysQuiet_WhenAVaultIsAlreadyCracked()
        {
            var n = new VaultNudge();
            n.OnWaveCleared(1, 1, 4, 1);
            Assert.IsFalse(n.Tick(10f, 1));
            var m = new VaultNudge();
            m.OnWaveCleared(1, 1, 4, 0);
            Assert.IsFalse(m.Tick(VaultNudge.Delay, 1), "a vault cracked while it waits cancels it");
        }

        [Test] public void TheNudge_NeedsAVaultOnTheMap() { var n = new VaultNudge(); n.OnWaveCleared(1, 1, 0, 0); Assert.IsFalse(n.Tick(10f, 0)); }

        [Test] public void TheNetsightPulse_LastsEightSeconds() { Assert.AreEqual(8f, NetsightVaults.PulseTime); Assert.Greater(NetsightVaults.PulseAlpha(7f), 0f); Assert.AreEqual(0f, NetsightVaults.PulseAlpha(8f)); }

        [Test]
        public void TheDoorGlow_IsDarkBeyond40m_AndLitInside()
        {
            Assert.AreEqual(0f, VaultFeel.Glow(40f)); Assert.AreEqual(0f, VaultFeel.Glow(90f));
            Assert.Greater(VaultFeel.Glow(39f), 0f); Assert.AreEqual(1f, VaultFeel.Glow(0f), 1e-4f);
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
