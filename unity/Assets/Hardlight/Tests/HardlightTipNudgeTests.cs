using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D106 training nudges (kr0 2026-11-13): each nudge fires on its condition and not once the feature was used; once per device;
    // Show tips off shows nothing; never while hurt; one at a time; the wiggle; no per-frame allocation. One rule per test.
    public class HardlightTipNudgeTests
    {
        const float Dt = 0.05f;
        [SetUp] public void On() { TipNudges.ControlNudges = true; }
        [TearDown] public void Off() { TipNudges.ControlNudges = false; }

        [Test] public void ControlNudges_AreOffByDefault_OutsideFirstLight()
        {
            TipNudges.ControlNudges = false;
            var s = New(); Run(s, V(moving: false, enemy: true), 40f);
            Assert.IsNull(s.CurrentId, "no move, fire, heavy or jump-dash pill outside the training (desk 3fd17365)");
        }
        static HlEvent Ev(HlEv t, int a = 0, int b = 0) => new HlEvent { Type = t, A = a, B = b };
        static TipNudges New(Loadout l = null, bool enabled = true, ICollection<string> seen = null, System.Action<string> mark = null) =>
            new TipNudges(l ?? Loadout.Starter(), 0, enabled, seen, mark);
        static void Feed(TipNudges s, HlEv t, int a = 0, int b = 0) { var e = Ev(t, a, b); s.Feed(e); }

        // A playing pilot who walks (so the move nudge stays away) with nothing else going on unless asked.
        static NudgeView V(bool moving = true, bool enemy = false, bool trace = false, bool cast = false, bool map = false) =>
            new NudgeView { Playing = true, Moved = moving ? 0.2f : 0f, EnemyInView = enemy, TraceReady = trace, CanCast = cast, InMap = map };

        // Seconds of play; the card counts as drawn whenever a tip is up (as the HUD does).
        static void Run(TipNudges s, NudgeView v, float seconds)
        {
            for (float t = 0; t < seconds; t += Dt) { s.Observe(v, Dt); if (s.CurrentId.HasValue) s.ConfirmShown(); s.Tick(s.CurrentId.HasValue ? Dt : 0f); }
        }

        // ---- each nudge on its condition

        // ---- P2 HUD and onboarding (GF-7, DP-10)

        [Test] public void Quiet_HoldsEveryNudge()
        {
            var s = New(); var v = V(moving: false, trace: true); v.Quiet = true;
            Run(s, v, TipNudges.IdleMove + TipNudges.TraceAfter + 1f);
            Assert.IsNull(s.CurrentId);
        }

        [Test] public void Quiet_IsFirstLight_UntilWave1sBreather()
        {
            var r = new Raid(RaidSpec.FirstLightTraining(1), 77, 1); r.Step(new PilotInput[1]);
            Assert.IsTrue(TipNudges.QuietFor(r), "the beats");
            Assert.IsFalse(TipNudges.QuietFor(new Raid(RaidSpec.Liberation(1), 77, 1)), "a plain Liberation");
        }

        [Test] public void Bandwidth40_ShowsTheTabLine_OnceEvenAfterTheKrewSaidIt()
        {
            var s = New(); s.KrewSaid(TipId.Netsight);
            var v = V(); v.Bandwidth = TipNudges.NetsightAt;
            s.Observe(v, Dt);
            Assert.AreEqual(TipId.Netsight, s.CurrentId);
        }

        [Test] public void Bandwidth40_SaysNothing_OnceNetsightWasOpened()
        {
            var s = New(); s.Observe(V(map: true), Dt); s.Observe(V(), Dt);
            var v = V(); v.Bandwidth = 60f; Run(s, v, TipNudges.Gap + 0.5f);
            Assert.AreNotEqual(TipId.Netsight, s.CurrentId);
        }

        [Test] public void NoTip_AtDropIn()
        {
            var s = New(); Run(s, V(moving: false), 1f);
            Assert.IsNull(s.CurrentId, "no staged first-raid card any more");
        }

        [Test] public void Move_ComesAfterStandingStill()
        {
            var s = New(); Run(s, V(moving: false), TipNudges.IdleMove + 0.2f);
            Assert.AreEqual(TipId.Move, s.CurrentId); StringAssert.Contains("WASD", s.Current);
        }

        [Test] public void Move_NeverComes_OnceThePlayerHasWalked()
        {
            var s = New(); Run(s, V(), 2f); Run(s, V(moving: false), TipNudges.IdleMove + 2f);
            Assert.AreNotEqual(TipId.Move, s.CurrentId);
        }

        [Test] public void JumpDash_ComesAfterPlayWithoutEither()
        {
            var s = New(); Run(s, V(), TipNudges.JumpDashAfter + 0.2f);
            Assert.AreEqual(TipId.JumpDash, s.CurrentId); StringAssert.Contains("SPACE", s.Current); StringAssert.Contains("SHIFT", s.Current);
        }

        [Test] public void JumpDash_NeverComes_AfterAJetAndADash()
        {
            var s = New(); Feed(s, HlEv.Jet); Feed(s, HlEv.Dash); Run(s, V(), TipNudges.JumpDashAfter + 1f);
            Assert.IsNull(s.CurrentId);
        }

        [Test] public void JumpDash_NamesOnlyWhatIsLeft()
        {
            var s = New(); Feed(s, HlEv.Dash); Run(s, V(), TipNudges.JumpDashAfter + 0.2f);
            Assert.AreEqual(TipId.JumpDash, s.CurrentId); StringAssert.DoesNotContain("SHIFT", s.Current);
        }

        [Test] public void JumpDash_NeverComes_OnLegsThatCannotDash()
        {
            var l = Loadout.Starter(); PartDef treads = null;
            foreach (var p in Parts.All) if (p.Slot == Slot.Legs && p.NoDash) treads = p;
            Assume.That(treads, Is.Not.Null, "a no-dash leg part exists");
            l.Fitted[(int)Slot.Legs] = treads.Id;
            var s = New(l); Run(s, V(), TipNudges.JumpDashAfter + 1f);
            Assert.IsNull(s.CurrentId);
        }

        [Test] public void Fire_ComesWithAnEnemyInViewAndNoShot()
        {
            var s = New(); Run(s, V(enemy: true), TipNudges.FireAfter + 0.2f);
            Assert.AreEqual(TipId.Fire, s.CurrentId); StringAssert.Contains("LMB", s.Current);
        }

        [Test] public void Fire_NeverComes_AfterAShot()
        {
            var s = New(); Feed(s, HlEv.Shot); Run(s, V(enemy: true), TipNudges.FireAfter + 0.2f);
            Assert.AreNotEqual(TipId.Fire, s.CurrentId);
        }

        [Test] public void Heavy_ComesWithAnEnemyInViewAndNoHeavy()
        {
            var s = New(); Feed(s, HlEv.Shot); Run(s, V(enemy: true), TipNudges.HeavyAfter + 0.2f);
            Assert.AreEqual(TipId.Heavy, s.CurrentId); StringAssert.Contains("RMB", s.Current);
        }

        [Test] public void Heavy_NeverComes_AfterARing()
        {
            var s = New(); Feed(s, HlEv.Shot); Feed(s, HlEv.RingStart); Run(s, V(enemy: true), TipNudges.HeavyAfter + 1f);
            Assert.IsNull(s.CurrentId);
        }

        [Test] public void Trace_ComesWhenNoEnemyIsInView_AndTraceIsReady()
        {
            var s = New(); Run(s, V(trace: true), TipNudges.TraceAfter + 0.2f);
            Assert.AreEqual(TipId.Trace, s.CurrentId); StringAssert.Contains("Trace", s.Current);
            Assert.AreEqual(TipId.Trace, s.Wiggle, "the Trace chip wiggles");
        }

        [Test] public void Trace_NeverComes_WhileAnEnemyIsInView()
        {
            var s = New(); Feed(s, HlEv.Shot); Feed(s, HlEv.RingStart); Run(s, V(enemy: true, trace: true), TipNudges.TraceAfter + 1f);
            Assert.IsNull(s.CurrentId);
        }

        [Test] public void Trace_NeverComes_AfterATraceCast()
        {
            var s = New(); Feed(s, HlEv.PowerCast, 0, (int)Power.Trace); Run(s, V(trace: true), TipNudges.TraceAfter + 1f);
            Assert.IsNull(s.CurrentId);
        }

        [Test] public void Netsight_ComesWhenAPowerIsCastable_AndTheMapWasNeverOpened()
        {
            var s = New(); Run(s, V(cast: true), TipNudges.NetsightAfter + 0.2f);
            Assert.AreEqual(TipId.Netsight, s.CurrentId); StringAssert.Contains("TAB", s.Current);
            Assert.AreEqual(TipId.Netsight, s.Wiggle, "the Netsight hint wiggles");
        }

        [Test] public void Netsight_NeverComes_OnceTheMapWasOpened()
        {
            var s = New(); Run(s, V(map: true), 0.1f); Run(s, V(cast: true), TipNudges.NetsightAfter + 1f);
            Assert.IsNull(s.CurrentId);
        }

        [Test] public void NetsightCast_ComesInsideTheMap_WithACastablePowerAndNoCast()
        {
            var s = New(); Run(s, V(cast: true, map: true), TipNudges.NetsightCastAfter + 0.2f);
            Assert.AreEqual(TipId.NetsightCast, s.CurrentId); Assert.IsTrue(s.ShowsInMap); StringAssert.Contains("1 and 2", s.Current, "two open slots (UI build S3: the keys follow the slots)");
        }

        [Test] public void NetsightCast_NeverComes_AfterACast()
        {
            var s = New(); Feed(s, HlEv.PowerCast, 0, (int)Power.Blackout); Run(s, V(cast: true, map: true), TipNudges.NetsightCastAfter + 1f);
            Assert.IsNull(s.CurrentId);
        }

        [Test] public void NetsightCast_Goes_WhenTheMapCloses()
        {
            var s = New(); Run(s, V(cast: true, map: true), TipNudges.NetsightCastAfter + 0.2f);
            Run(s, V(), Dt); Assert.IsNull(s.CurrentId);
        }

        // ---- a spent move nudge never blocks the rest (review round 1): the pilot stands still, Move already seen

        static TipNudges Still() => New(seen: new[] { "move" });

        [Test] public void StandingStill_AfterTheMoveNudge_FireStillComes()
        {
            var s = Still(); Run(s, V(moving: false, enemy: true), TipNudges.FireAfter + 0.2f);
            Assert.AreEqual(TipId.Fire, s.CurrentId);
        }

        [Test] public void StandingStill_AfterTheMoveNudge_HeavyStillComes()
        {
            var s = Still(); Feed(s, HlEv.Shot); Run(s, V(moving: false, enemy: true), TipNudges.HeavyAfter + 0.2f);
            Assert.AreEqual(TipId.Heavy, s.CurrentId);
        }

        [Test] public void StandingStill_AfterTheMoveNudge_JumpDashStillComes()
        {
            var s = Still(); Run(s, V(moving: false), TipNudges.JumpDashAfter + 0.2f);
            Assert.AreEqual(TipId.JumpDash, s.CurrentId);
        }

        [Test] public void StandingStill_AfterTheMoveNudge_TraceStillComes()
        {
            var s = Still(); Run(s, V(moving: false, trace: true), TipNudges.TraceAfter + 0.2f);
            Assert.AreEqual(TipId.Trace, s.CurrentId);
        }

        [Test] public void StandingStill_AfterTheMoveNudge_NetsightStillComes()
        {
            var s = Still(); Run(s, V(moving: false, cast: true), TipNudges.NetsightAfter + 0.2f);
            Assert.AreEqual(TipId.Netsight, s.CurrentId);
        }

        // ---- shared rules

        [Test] public void UsingTheFeature_WhileItsNudgeIsUp_EndsIt()
        {
            var s = New(); Run(s, V(enemy: true), TipNudges.FireAfter + 0.2f); Assert.AreEqual(TipId.Fire, s.CurrentId);
            Feed(s, HlEv.Shot); Assert.IsNull(s.CurrentId);
        }

        [Test] public void ANudge_ShowsOncePerDevice()
        {
            var marked = new List<string>();
            var s = New(mark: marked.Add); Run(s, V(moving: false), TipNudges.IdleMove + 0.2f);
            CollectionAssert.Contains(marked, "move");
            var again = New(seen: marked); Run(again, V(moving: false), TipNudges.IdleMove + 2f);
            Assert.IsNull(again.CurrentId);
        }

        [Test] public void AUsedFeature_IsRememberedOnTheDevice()
        {
            var marked = new List<string>();
            var s = New(mark: marked.Add); Feed(s, HlEv.Shot);
            CollectionAssert.Contains(marked, "fire");
        }

        [Test] public void WithTipsOff_NothingShows_AndNothingIsMarked()
        {
            var marked = new List<string>();
            var s = New(enabled: false, mark: marked.Add);
            Feed(s, HlEv.Overheat); Feed(s, HlEv.Shot); Run(s, V(moving: false, cast: true, trace: true), 40f);
            Assert.IsNull(s.Current); Assert.IsEmpty(marked);
        }

        [Test] public void NoNudge_WhileThePilotIsTakingHits()
        {
            var s = New(); Run(s, V(moving: false), TipNudges.IdleMove - 0.5f);
            Feed(s, HlEv.MechHit); Run(s, V(moving: false), TipNudges.HurtQuiet - 0.2f);
            Assert.IsNull(s.CurrentId, "hurt: no new tip");
            Run(s, V(moving: false), 0.5f); Assert.AreEqual(TipId.Move, s.CurrentId);
        }

        [Test] public void OneTipAtATime_TheNextWaitsForTheGap()
        {
            var s = New(); Run(s, V(moving: false, enemy: true), TipNudges.IdleMove + 0.2f); Assert.AreEqual(TipId.Move, s.CurrentId);
            Feed(s, HlEv.Overheat); Assert.AreEqual(TipId.Move, s.CurrentId, "the moment waits");
            Run(s, V(moving: false, enemy: true), TipNudges.NudgeSeconds + 0.1f);
            Assert.IsNull(s.CurrentId, "a gap between two tips");
            Run(s, V(moving: false, enemy: true), TipNudges.Gap); Assert.AreEqual(TipId.Overheat, s.CurrentId);
        }

        [Test] public void ANudge_GoesAfterItsSeconds()
        {
            var s = New(); Run(s, V(moving: false), TipNudges.IdleMove + 0.1f); Assert.IsNotNull(s.CurrentId);
            Run(s, V(moving: false), TipNudges.NudgeSeconds + 0.1f); Assert.IsNull(s.CurrentId);
        }

        [Test] public void HHides_EveryTipForTheRaid()
        {
            var s = New(); s.Hide(); Run(s, V(moving: false), TipNudges.IdleMove + 1f); Feed(s, HlEv.Overheat);
            Assert.IsNull(s.CurrentId);
        }

        // ---- moment tips (kept)

        [Test] public void EachMomentTip_HasItsEvent()
        {
            var s = New(); Feed(s, HlEv.Overheat); StringAssert.Contains("Heat 100", s.Current);
            s = New(); Feed(s, HlEv.CrateDropped); StringAssert.Contains("crate", s.Current);
            s = New(); Feed(s, HlEv.EnemySpawn, 0, (int)EnemyKind.Boss); StringAssert.Contains("weak points", s.Current);
            s = New(); s.EliteSeen(); StringAssert.Contains("Elite", s.Current);
            s = New(); s.ZoneChargeStarted(); Assert.AreEqual(TipText.ZoneChargeTip, s.Current);
        }

        [Test] public void AnotherPilotsOverheat_IsNotMine()
        {
            var s = New(); Feed(s, HlEv.Overheat, 1); Assert.IsNull(s.CurrentId);
        }

        [Test] public void ResetSeen_LetsTheTipsShowAgain()
        {
            var s = New(seen: new[] { "overheat" }); Feed(s, HlEv.Overheat); Assert.IsNull(s.CurrentId);
            s.ResetSeen(); Feed(s, HlEv.CrateDropped); Feed(s, HlEv.CrateDropped); Assert.AreEqual(TipId.Crate, s.CurrentId);
            var n = New(seen: new[] { "crate" }); n.ResetSeen(); Feed(n, HlEv.CrateDropped); Assert.AreEqual(TipId.Crate, n.CurrentId);
        }

        // ---- the wiggle

        [Test] public void TheWiggle_ShakesAndPulses_ThenRests()
        {
            float maxA = 0f, maxS = 1f;
            for (float t = 0; t < TipWiggle.Shake; t += 0.01f) { maxA = System.Math.Max(maxA, System.Math.Abs(TipWiggle.Angle(t, false))); maxS = System.Math.Max(maxS, TipWiggle.Scale(t, false)); }
            Assert.Greater(maxA, 1f); Assert.LessOrEqual(maxA, TipWiggle.MaxAngle); Assert.Greater(maxS, 1.02f);
            Assert.AreEqual(0f, TipWiggle.Angle(TipWiggle.Shake + 0.3f, false)); Assert.AreEqual(1f, TipWiggle.Scale(TipWiggle.Shake + 0.3f, false));
        }

        [Test] public void ReducedEffects_TheWiggleDoesNotMove()
        {
            for (float t = 0; t < TipWiggle.Period * 2f; t += 0.01f) { Assert.AreEqual(0f, TipWiggle.Angle(t, true)); Assert.AreEqual(1f, TipWiggle.Scale(t, true)); }
        }

        // ---- cost

        [Test] public void TheNudges_AllocateNothingPerFrame()
        {
            var s = New(); var a = V(enemy: true, trace: true, cast: true); var b = V(moving: false, map: true, cast: true);
            Run(s, a, 1f); Run(s, b, 1f);
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 300; i++) { s.Observe(i % 2 == 0 ? a : b, Dt); s.Tick(Dt); var c = s.Current; var w = s.Wiggle; }
            Assert.AreEqual(before, System.GC.GetAllocatedBytesForCurrentThread());
        }

        // ---- the Krew card takes these moments over (UI follow-ups, 2026-11-21)

        [Test] public void TheOverheatTip_StaysQuiet_WhenTheKrewSaidIt()
        {
            var s = New(); s.KrewSaid(TipId.Overheat); Feed(s, HlEv.Overheat);
            Assert.IsNull(s.CurrentId);
        }

        [Test] public void TheNetsightNudge_StaysQuiet_WhenTheKrewSaidIt()
        {
            var s = New(); s.KrewSaid(TipId.Netsight); Run(s, V(cast: true), TipNudges.NetsightAfter + 1f);
            Assert.IsNull(s.CurrentId);
        }

        [Test] public void TheEliteTip_StopsLooking_WhenTheKrewSaidIt()
        {
            var s = New(); s.KrewSaid(TipId.Elite);
            Assert.IsFalse(s.NeedsElite); s.EliteSeen(); Assert.IsNull(s.CurrentId);
        }

        [Test] public void AKrewTakeover_IsNotMarkedSeen()
        {
            var marked = new List<string>(); var s = New(mark: marked.Add); s.KrewSaid(TipId.Overheat);
            CollectionAssert.DoesNotContain(marked, "overheat", "a raid whose lines have no words for it still tips");
        }

        [Test] public void TheBossTip_NamesNoBoss_AndHasNoApostrophe()
        {
            var t = New().TextOf(TipId.Boss);
            StringAssert.DoesNotContain("boss", t.ToLowerInvariant()); StringAssert.DoesNotContain("'", t);
        }

        // ---- GDD-D213 (5): First Light's beats teach moving, jets and dash, the gun and the heavy

        [Test] public void Training_QuietsTheMoveNudge()
        {
            var s = New(); var v = V(moving: false); v.Training = true;
            Run(s, v, TipNudges.IdleMove + 1f);
            Assert.IsNull(s.CurrentId);
        }

        [Test] public void Training_QuietsTheFireAndHeavyNudges()
        {
            var s = New(); var v = V(enemy: true); v.Training = true;
            Run(s, v, TipNudges.HeavyAfter + 1f);
            Assert.IsNull(s.CurrentId);
        }

        [Test] public void Training_QuietsTheJumpDashNudge()
        {
            var s = New(); var v = V(); v.Training = true;
            Run(s, v, TipNudges.JumpDashAfter + 1f);
            Assert.IsNull(s.CurrentId);
        }

        [Test] public void Training_EndsATaughtNudgeAlreadyUp()
        {
            var s = New(); Run(s, V(moving: false), TipNudges.IdleMove + 0.2f);
            Assert.AreEqual(TipId.Move, s.CurrentId, "self-test");
            var v = V(moving: false); v.Training = true; s.Observe(v, Dt);
            Assert.IsNull(s.CurrentId);
        }

        [Test] public void Training_LeavesTheOtherTipsAlone()
        {
            var s = New(); var v = V(trace: true); v.Training = true;
            Run(s, v, TipNudges.TraceAfter + 1f);
            Assert.AreEqual(TipId.Trace, s.CurrentId);
        }
    }
}
