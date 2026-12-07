using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // GDD-D167 (count amended by GDD-D197: every map lists exactly 3 relays and all 3 are needed), the relay feel (views only): the objective and lock words, the locked beacon's segments, E at the locked terminal, the KEPT
    // prompt and its notched ring, RELAY MOVED, First Light's nudge at wave 3 then the lock at wave 4, the Netsight relay layer, the caps.
    // One rule per test; the sim is driven the way HardlightRelayTests drives it (god and freeze through the scripted input's DevFlags).
    public class HardlightRelayFeelTests
    {
        const int Hz = FixedClock.Hz;
        const byte GodFreeze = DevOps.Set | DevOps.God | DevOps.Freeze;
        GameObject g;
        [SetUp] public void Up() { g = new GameObject("relay feel test"); }
        [TearDown] public void Down() { Object.DestroyImmediate(g); }

        static Raid New(int alert = 1, bool waves = true) => new Raid(HlTune.Seed, 1, waves, HlTune.Seed, null, null, alert);

        static void Run(Raid r, int ticks, bool use)
        {
            var inp = new PilotInput[r.Mechs.Count];
            if (use) inp[0] = inp[0].WithUse(true);
            inp[0] = inp[0].WithDev(GodFreeze, 0, 0);
            for (int t = 0; t < ticks && r.State == RaidState.Playing; t++) r.Step(inp);
        }

        static void ToApproach(Raid r)
        {
            r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies();
            Run(r, 2, false);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase, "wave 4 is clear");
        }

        NetsightScreen Map()
        {
            var map = NetsightScreen.Create(g.transform, HlUi.Letter, HlUi.Shout);
            var cam = new GameObject("cam").AddComponent<Camera>(); cam.transform.SetParent(g.transform, false);
            cam.transform.position = new Vector3(240, 900, 160); cam.transform.rotation = Quaternion.Euler(90, 0, 0);
            map.Begin(cam, "NETSIGHT");
            return map;
        }

        // ---- the objective and the lock

        [Test] public void TheObjective_SaysSpliceRelaysNOfN() { Assert.AreEqual("SPLICE RELAYS 0 OF 2", RelayFeel.Objective(0, 2)); }

        [Test] public void TheObjective_NeverCountsPastTheRequired() { Assert.AreEqual("SPLICE RELAYS 2 OF 2", RelayFeel.Objective(3, 2)); }

        [Test]
        public void TheObjective_ReadsTheRaidsRequiredCount_AtAlert3()
        {
            var r = New(3);
            int n = Hardlight.Gen.Maps.AuthoredMap.LoadCached("undercity").Relays.Count;   // GDD-D197: the map's N relays, all needed
            Assert.AreEqual(n, r.RelaysPlaced, "every map relay stands at alert 3");
            Assert.AreEqual("SPLICE RELAYS 0 OF " + n, RelayFeel.Objective(r.RelaysSpliced, r.RelaysRequired), "all of them");
        }

        [Test] public void TheLockCall_SaysLockedAndTheCount() { Assert.AreEqual("LOCKED · RELAYS 1 OF 2", RelayFeel.LockCall(1, 2)); }

        [Test] public void TheNextRelayLine_SaysTheMetres() { Assert.AreEqual("NEXT RELAY 85 M", RelayFeel.NextRelay(85)); }

        [Test]
        public void TheBeacon_ReadsLocked_FromWave1sClear_UntilTheRelaysAreSpliced()   // GDD-D198 (was from wave 4's clear)
        {
            var r = New(1);
            Assert.IsFalse(RelayFeel.BeaconLocked(r), "no beacon in wave 1's fight");
            r.DevJumpWave(2); r.Step(null);
            Assert.IsTrue(RelayFeel.BeaconLocked(r), "from wave 1's clear");
            ToApproach(r);
            Assert.IsTrue(RelayFeel.BeaconLocked(r));
            r.DevSpliceRelays();
            Assert.IsFalse(RelayFeel.BeaconLocked(r));
        }

        // ---- the Uplink strip while locked (HlHud, ExtractHud.Locked)

        [Test]
        public void TheUplinkStrip_ReadsTheRelayObjective_WhileLocked()
        {
            var r = New(1); ToApproach(r);
            Assert.AreEqual("SPLICE RELAYS 0 OF 3", ExtractHud.Strip(r, r.Mechs[0]));
            Assert.IsNull(ExtractHud.Sub(r, r.Mechs[0]));
        }

        [Test]
        public void TheTerminalArrow_IsHidden_WhileLocked()
        {
            var r = New(1); ToApproach(r);
            Assert.IsFalse(ExtractHud.ArrowShown(r, r.Mechs[0]));
            r.DevSpliceRelays();
            Assert.IsTrue(ExtractHud.ArrowShown(r, r.Mechs[0]), "open: the arrow points at the terminal again");
        }

        [Test]
        public void NoHoldRing_AtTheLockedTerminal()
        {
            var r = New(1); ToApproach(r);
            r.DevTeleport(r.Mechs[0], r.ExtractX, r.ExtractZ);
            Assert.IsTrue(r.InReach(r.Mechs[0]));
            Assert.IsFalse(ExtractHud.HoldShown(r, r.Mechs[0]));
            Assert.AreEqual("SPLICE RELAYS 0 OF 3", ExtractHud.Strip(r, r.Mechs[0]), "never HOLD E · HACK IT while it refuses");
        }

        [Test]
        public void TheKrew_NeverSaysHoldE_AtTheLockedTerminal()
        {
            var r = New(1); ToApproach(r);
            r.DevTeleport(r.Mechs[0], r.ExtractX, r.ExtractZ);
            var p = new CommsPicker { LocalIdx = 0 };
            Assert.AreNotEqual(CommsBeat.InReach, p.Watch(r, r.Mechs[0]));
            r.DevSpliceRelays();
            Assert.AreEqual(CommsBeat.InReach, p.Watch(r, r.Mechs[0]), "open: the line comes");
        }

        [Test]
        public void TheStripKey_MovesWithASplice()
        {
            var r = New(1); ToApproach(r);
            long k = ExtractHud.Key(r, r.Mechs[0]);
            r.DevSpliceRelay(0);
            Assert.AreNotEqual(k, ExtractHud.Key(r, r.Mechs[0]));
        }

        // ---- the locked beacon's segments

        [Test] public void TheLockedBeacon_HasOneSegmentPerRequiredRelay() { Assert.AreEqual(2, RelayFeel.Segments(2)); }

        [Test]
        public void TheLockedBeacon_LightsOneSegmentPerSplice()
        {
            Assert.AreEqual(0, RelayFeel.LitSegments(0, 2));
            Assert.AreEqual(1, RelayFeel.LitSegments(1, 2));
            Assert.AreEqual(2, RelayFeel.LitSegments(3, 2), "a third splice at alert 3 lights nothing more");
        }

        [Test] public void TheLockedBeacon_IsNeverCrewCyan() { Assert.Less(RelayFeel.LockedBeacon.b, RelayFeel.LockedBeacon.r, "grey with a red cast"); }

        // ---- E at the locked terminal

        [Test] public void ThePressCall_ShowsTheNextRelaysMetres() { Assert.AreEqual("LOCKED · RELAYS 0 OF 2 · NEXT 85 M", RelayFeel.PressCall(0, 2, 85)); }

        [Test]
        public void ALockedPress_IsNewOnlyAfterALetGo()
        {
            var p = new LockedPress();
            Assert.IsTrue(p.New(100, 0, 0), "the first press");
            Assert.IsFalse(p.New(101, 0, 0), "the same hold, carried on");
            Assert.IsFalse(p.New(101 + LockedPress.Gap, 0, 0), "a slow frame is not a let-go");
            Assert.IsTrue(p.New(102 + 3 * LockedPress.Gap, 0, 0), "pressed again after a let-go");
        }

        [Test]
        public void APartnersPress_PulsesNothingOnMyHud()
        {
            var p = new LockedPress();
            Assert.IsFalse(p.New(100, 1, 0));
        }

        [Test]
        public void EAtTheLockedTerminal_PulsesEveryRelayStillNeeded()
        {
            var r = New(1); ToApproach(r);
            r.DevTeleport(r.Mechs[0], r.ExtractX, r.ExtractZ);
            var p = new LockedPress(); p.Take(r.LockedPressTick);
            Run(r, 10, true);
            Assert.IsTrue(p.New(r.LockedPressTick, r.LockedPressBy, 0), "the view sees the press");
            Assert.AreEqual(3, RelayFeel.PulseCount(r), "GDD-D197: all 3 relays are needed");
            r.DevSpliceRelay(0);
            Assert.AreEqual(2, RelayFeel.PulseCount(r), "the spliced one stops pulsing");
        }

        [Test]
        public void TheNextRelay_IsTheSimsTrailGoal()
        {
            var r = New(1); ToApproach(r);
            var m = r.Mechs[0];
            Assert.GreaterOrEqual(r.TrailGoalRelay, 0);
            Assert.AreEqual(r.TrailGoalRelay, RelayFeel.NextRelay(r, m.X, m.Z));
        }

        // ---- the hold: KEPT and the notched ring

        [Test] public void ThePrompt_SaysHoldEToSplice() { Assert.AreEqual("HOLD E · SPLICE RELAY", RelayFeel.PromptKept("E", 0)); }

        [Test] public void ThePrompt_SaysTheKeptProgress() { Assert.AreEqual("HOLD E · SPLICE RELAY · 40% KEPT", RelayFeel.PromptKept("E", 40)); }

        [Test] public void ThePrompt_FollowsARemappedUseKey() { Assert.AreEqual("HOLD F · SPLICE RELAY", RelayFeel.Prompt("F")); }

        [Test]
        public void TheKeptRing_LightsANotchPerTwelfth()
        {
            Assert.AreEqual(0, RelayFeel.Notches(0f));
            Assert.AreEqual(4, RelayFeel.Notches(0.4f));
            Assert.AreEqual(RelayFeel.NotchCount, RelayFeel.Notches(1f));
        }

        [Test]
        public void ALetGo_LeavesTheKeptPercentForThePrompt()
        {
            var r = New(1, false); var rel = r.Relays[0];
            r.DevTeleport(r.Mechs[0], rel.X, rel.Z, rel.Floor);
            Assert.AreEqual(0, RelayFeel.PromptRelay(r, r.Mechs[0]), "in reach: the prompt shows");
            Run(r, Mathf.RoundToInt(RelayTune.HoldTime * Hz * 0.4f), true);
            Run(r, Hz, false);
            Assert.AreEqual(40, RelayFeel.Percent(rel.Hold), 1);
            Assert.AreEqual(-1, RelayFeel.Holding(r, 0), "let go");
        }

        [Test]
        public void ThePrompt_HidesOnceSpliced()
        {
            var r = New(1, false); var rel = r.Relays[0];
            r.DevTeleport(r.Mechs[0], rel.X, rel.Z, rel.Floor);
            r.DevSpliceRelay(0);
            Assert.AreEqual(-1, RelayFeel.PromptRelay(r, r.Mechs[0]));
        }

        // ---- the re-seat

        [Test] public void AReseat_SaysRelayMoved() { Assert.AreEqual("RELAY MOVED", RelayFeel.Moved); }

        [Test]
        public void TheGhost_FadesOverTwoSeconds_WithoutABlink()
        {
            Assert.AreEqual(1f, RelayFeel.GhostAlpha(0f), 1e-4f);
            Assert.Greater(RelayFeel.GhostAlpha(1f), 0f);
            Assert.AreEqual(0f, RelayFeel.GhostAlpha(RelayFeel.GhostLife));
            for (float t = 0.1f; t < RelayFeel.GhostLife; t += 0.1f) Assert.LessOrEqual(RelayFeel.GhostAlpha(t), RelayFeel.GhostAlpha(t - 0.1f) + 1e-5f, "only ever fades");
        }

        // ---- First Light: the nudge at wave 3, then the lock at wave 4

        [Test]
        public void TheNudge_ComesAtWave3sClear_AtAlert1()
        {
            var n = new RelayNudge();
            Assert.AreEqual(RelayBeat.None, n.OnWaveCleared(1, 1, 2, 2), "wave 1 is the vault's");
            Assert.AreEqual(RelayBeat.None, n.OnWaveCleared(2, 1, 2, 2));
            Assert.AreEqual(RelayBeat.Nudge, n.OnWaveCleared(3, 1, 2, 2));
        }

        [Test]
        public void TheNudge_ThenTheLockLine_AtWave4()
        {
            var n = new RelayNudge();
            n.OnWaveCleared(3, 1, 2, 2);
            Assert.AreEqual(RelayBeat.Locked, n.OnLit(2, 1));
        }

        [Test] public void TheNudge_NeverShowsAtAlert2() { Assert.AreEqual(RelayBeat.None, new RelayNudge().OnWaveCleared(3, 2, 2, 2)); }

        [Test] public void TheNudge_StaysQuiet_WhenTheRelaysAreAlreadySpliced() { Assert.AreEqual(RelayBeat.None, new RelayNudge().OnWaveCleared(3, 1, 2, 0)); }

        [Test]
        public void TheNudge_ShowsOnceARaid()
        {
            var n = new RelayNudge();
            n.OnWaveCleared(3, 1, 2, 2);
            Assert.AreEqual(RelayBeat.None, n.OnWaveCleared(3, 1, 2, 2));
        }

        [Test]
        public void TheNudgesPulse_WaitsForTheMap_ThenRunsOnce()
        {
            var n = new RelayNudge();
            n.OnWaveCleared(3, 1, 2, 2);
            Assert.IsFalse(n.PulseDue(false, 2));
            Assert.IsTrue(n.PulseDue(true, 2));
            Assert.IsFalse(n.PulseDue(true, 2));
        }

        [Test] public void AllSplicedBeforeWave4sClear_SaysUplinkOpen() { Assert.AreEqual(RelayBeat.Open, new RelayNudge().OnLit(2, 0)); }

        [Test] public void ADistrictWithNoRelays_HasNoRelayBeats() { Assert.AreEqual(RelayBeat.None, new RelayNudge().OnLit(0, 0)); }

        [Test] public void TheNetsightRelayTip_IsGone()   // kr0 report 082e1a91 (2026-12-07): Dz33's line carries it
        {
            Assert.IsNull(typeof(RelayFeel).GetMethod("Tip"), "no TAB · NETSIGHT tip under the relay beats");
            Assert.IsNull(typeof(RelayFx).GetProperty("TipShown"), "no tip card on the relay HUD");
        }

        [Test] public void ACallOut_ShowsOnlyWhenTheKrewSaidNothing()   // kr0 report 082e1a91: one message per fact
        {
            Assert.IsFalse(RelayFeel.CallWithKrew(true), "Dz33's line says LOCKED or UPLINK OPEN: no card");
            Assert.IsTrue(RelayFeel.CallWithKrew(false), "no Krew words: the card is the fallback");
        }

        [Test]
        public void TheRelayBeats_AreDz33s_AndHaveNoFallbackWords()
        {
            Assert.AreEqual(KrewSpeaker.Dz33, CommsLines.SpeakerFor(CommsBeat.RelaysNearby));
            Assert.IsNull(CommsLines.For(CommsBeat.UplinkOpen), "RelayFx toasts when the lines file is silent");
            Assert.IsTrue(CommsQueue.Side(CommsBeat.RelaysLocked), "a side beat: it never drops the Uplink's story beats");
        }

        // ---- caps

        [Test]
        public void TheSpliceBurst_StaysUnderItsCap_AndHalvesWithReducedEffects()
        {
            Assert.LessOrEqual(RelayFeel.SpliceParticles(false), RelayFeel.MaxBurst);
            Assert.LessOrEqual(RelayFeel.SpliceParticles(true), RelayFeel.SpliceParticles(false) / 2 + 1);
        }

        [Test] public void AGuardPostsPuff_IsSmall() { Assert.LessOrEqual(3 * RelayFeel.GuardParticles(false), RelayFeel.MaxBurst, "three posts at once stay under one splice's cap"); }

        [Test] public void TheSplicesShake_IsAHair() { Assert.LessOrEqual(RelayFeel.SpliceTrauma, 0.06f); }

        [Test]
        public void TheMastGlow_WakesWithin60m()
        {
            Assert.AreEqual(0f, RelayFeel.Glow(RelayFeel.GlowR));
            Assert.AreEqual(1f, RelayFeel.Glow(0f), 1e-4f);
            Assert.Greater(RelayFeel.Glow(30f), 0f);
        }

        [Test] public void TheHudPulse_IsSlowerThan1Hz() { Assert.Less(RelayFeel.PulseScale(0.5f, false), RelayFeel.PulseScale(1.0f, false), "one slow ring a 1.25 s, no strobe"); }

        // ---- Netsight

        [Test] public void TheSegments_AreWideAndTall_ToReadAtRange() { Assert.GreaterOrEqual(RelayFeel.SegmentWiden, 2f); Assert.GreaterOrEqual(RelayFeel.SegmentHeight, 8f); }

        [Test] public void TheGuardChip_SaysTwoDronesAtAlert1() { Assert.AreEqual("2 DRONES", NetsightRelays.GuardText(1)); }

        [Test] public void TheGuardChip_AddsTheWalkerFromAlert3() { Assert.AreEqual("2 DRONES + WALKER", NetsightRelays.GuardText(3)); }

        [Test]
        public void TheNetsightMap_PricesEveryRelayFromTheDrop()
        {
            var r = New(3);
            var map = Map();
            map.DrawMarkers(r, 0);
            for (int i = 0; i < r.RelaysPlaced; i++) if (map.Relays.ChipShown(i) != null) Assert.AreEqual("2 DRONES + WALKER", map.Relays.GuardShown(i), "relay " + i + ", guards not yet posted");
        }

        [Test]
        public void ASplicedRelay_DropsItsGuardChip()
        {
            var r = New(1);
            var map = Map();
            r.DevSpliceRelay(0);
            map.DrawMarkers(r, 0);
            Assert.IsNull(map.Relays.GuardShown(0));
        }

        [Test]
        public void TheRelayChips_DrawOverTheEnemyIcons()
        {
            var map = Map();
            Assert.IsTrue(map.Relays.ChipsOverEnemies);
        }

        [Test] public void TheCountCard_SaysRelaysNOfN() { Assert.AreEqual("RELAYS 1 OF 2", NetsightRelays.CountText(1, 2)); }

        [Test] public void AStreetChip_SaysRelayStreet() { Assert.AreEqual("RELAY · STREET", NetsightRelays.ChipText(Hardlight.Gen.RelayKind.Street, false)); }

        [Test] public void AStreetRelay_HasItsOwnGlyph_DistinctFromTheOtherKinds()
        {
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (Hardlight.Gen.RelayKind k in System.Enum.GetValues(typeof(Hardlight.Gen.RelayKind))) Assert.IsTrue(names.Add(NetsightRelays.GlyphName(k)), k + " shares a glyph");
            Assert.AreEqual("diamond", NetsightRelays.GlyphName(Hardlight.Gen.RelayKind.Street));
        }

        [Test] public void TheEdgeChevron_ReadsAFarRelayInWholeMetres() { Assert.AreEqual("RELAY 400 M", NetsightRelays.EdgeText(400)); }

        [Test] public void TheNextRelayLine_ReadsAFarRelay() { Assert.AreEqual("NEXT RELAY 297 M", RelayFeel.NextRelay(297)); }

        [Test] public void AChip_NamesTheKind() { Assert.AreEqual("RELAY · UNDER DECK", NetsightRelays.ChipText(Hardlight.Gen.RelayKind.Under, false)); }

        [Test]
        public void TheNetsightMap_ShowsEveryRelayFromTheDrop_AndItsLink()
        {
            var r = New(1);
            var map = Map();
            map.DrawMarkers(r, 0);
            Assert.AreEqual("RELAYS 0 OF 3", map.Relays.CountShown);
            Assert.AreEqual(r.RelaysPlaced, map.Relays.IconsShown);
            Assert.AreEqual(r.RelaysPlaced, map.Relays.LinksShown, "a link line to the terminal each");
            Assert.AreEqual(0, map.Relays.SolidLinks, "dashed while unspliced");
        }

        [Test]
        public void ASplice_TicksTheRelay_AndCountsIt()
        {
            var r = New(1);
            var map = Map();
            r.DevSpliceRelay(1);
            map.DrawMarkers(r, 0);
            Assert.AreEqual("RELAYS 1 OF 3", map.Relays.CountShown);
            Assert.AreEqual(NetsightRelays.SplicedWord, map.Relays.ChipShown(1));
            Assert.IsTrue(map.Relays.TickShown(1));
            Assert.AreEqual(1, map.Relays.SolidLinks);
        }

        [Test]
        public void TheLinkPulse_SwellsAndSettles()
        {
            Assert.AreEqual(1f, NetsightRelays.LinkSwell(-1f));
            Assert.Greater(NetsightRelays.LinkSwell(NetsightRelays.LinkPulse * 0.5f), 2f);
            Assert.AreEqual(1f, NetsightRelays.LinkSwell(NetsightRelays.LinkPulse));
        }

        [Test]
        public void TheLegend_HasARelayRow_WhenTheDistrictHasRelays()
        {
            var r = New(1);
            var map = Map();
            map.ToggleLegend();
            map.DrawMarkers(r, 0);
            Assert.AreEqual(NetsightRelays.LegendWords, map.LegendText(NetsightScreen.LegendRow.Relay));
        }

        [Test]
        public void TheNudgesMapPulse_RingsTheNearestRelay()
        {
            var r = New(1);
            var map = Map();
            map.Relays.Pulse(0, Time.unscaledTime);
            map.DrawMarkers(r, 0);
            Assert.IsTrue(map.Relays.Pulsing(0));
            Assert.IsFalse(map.Relays.Pulsing(1));
        }
    }
}
