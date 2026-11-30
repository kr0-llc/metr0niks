using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // P2 HUD and onboarding (polish round 2026-11-30; DP-14, GF-3, GF-8): one centre lane, one message at a time. One rule per test.
    public class HardlightToastLaneTests
    {
        sealed class Probe { public readonly List<string> Log = new List<string>(); public System.Action<bool> For(string n) => on => Log.Add((on ? "+" : "-") + n); }

        [Test] public void AFreeLane_ShowsAToastAtOnce()
        {
            var l = new ToastLane(); var p = new Probe();
            l.Push(LaneKind.Toast, p.For("a"), "a");
            CollectionAssert.AreEqual(new[] { "+a" }, p.Log); Assert.AreEqual(LaneKind.Toast, l.Current);
        }

        [Test] public void ASecondToast_WaitsForTheFirstToEnd()
        {
            var l = new ToastLane(); var p = new Probe();
            l.Push(LaneKind.Toast, p.For("a"), "a"); l.Push(LaneKind.Toast, p.For("b"), "b");
            CollectionAssert.AreEqual(new[] { "+a" }, p.Log);
            l.Tick(0.5f); l.Tick(ToastLane.ToastTime);
            CollectionAssert.AreEqual(new[] { "+a", "-a", "+b" }, p.Log);
        }

        [Test] public void AGrade_CutsInAtOnce_AndDropsTheToastItCut()
        {
            var l = new ToastLane(); var p = new Probe();
            l.Push(LaneKind.Toast, p.For("t"), "t"); l.Push(LaneKind.Grade, p.For("g"));
            CollectionAssert.AreEqual(new[] { "+t", "-t", "+g" }, p.Log);
            l.Tick(ToastLane.GradeTime + 0.01f);
            Assert.IsTrue(l.Free, "the cut toast does not come back");
        }

        [Test] public void AGrade_CutsACard_AndTheCardComesBackWhole()
        {
            var l = new ToastLane(); var p = new Probe();
            l.Push(LaneKind.Bestiary, p.For("card")); l.Push(LaneKind.Grade, p.For("g"));
            l.Tick(ToastLane.GradeTime + 0.01f);
            CollectionAssert.AreEqual(new[] { "+card", "-card", "+g", "-g", "+card" }, p.Log);
        }

        [Test] public void APrompt_HoldsTheQueue_ButNotAGrade()
        {
            var l = new ToastLane { Prompt = true }; var p = new Probe();
            l.Push(LaneKind.Bestiary, p.For("card")); l.Tick(1f);
            Assert.IsEmpty(p.Log, "HOLD E is up: the card waits");
            l.Push(LaneKind.Grade, p.For("g"));
            CollectionAssert.AreEqual(new[] { "+g" }, p.Log);
        }

        [Test] public void Training_HoldsTheCards_NotTheToasts()
        {
            var l = new ToastLane { Training = true }; var p = new Probe();
            l.Push(LaneKind.Bestiary, p.For("card")); l.Push(LaneKind.Toast, p.For("t"), "t");
            CollectionAssert.AreEqual(new[] { "+t" }, p.Log);
            l.Tick(ToastLane.ToastTime + 0.01f); Assert.AreEqual(1, l.Waiting, "the card waits for TutDone");
            l.Training = false; l.Tick(0.01f);
            Assert.AreEqual("+card", p.Log[p.Log.Count - 1]);
        }

        [Test] public void AToast_HeldTooLong_IsDropped()
        {
            var l = new ToastLane { Prompt = true }; var p = new Probe();
            l.Push(LaneKind.Toast, p.For("t"), "t"); l.Tick(ToastLane.ToastWait + 0.1f);
            l.Prompt = false; l.Tick(0.01f);
            Assert.IsEmpty(p.Log); Assert.IsTrue(l.Free);
        }

        [Test] public void TheSameWords_AreNotQueuedTwice()
        {
            var l = new ToastLane(); var p = new Probe();
            l.Push(LaneKind.Toast, p.For("a"), "a"); l.Push(LaneKind.Toast, p.For("a2"), "a");
            Assert.AreEqual(0, l.Waiting);
        }

        [Test] public void ACall_CutsACard_AndTheCardComesBackWhole()
        {
            var l = new ToastLane(); var p = new Probe();
            l.Push(LaneKind.Bestiary, p.For("card")); l.Push(LaneKind.Call, p.For("wave"), "Wave 2 incoming");
            CollectionAssert.AreEqual(new[] { "+card", "-card", "+wave" }, p.Log);
            l.Tick(ToastLane.ToastTime + 0.01f);
            Assert.AreEqual("+card", p.Log[p.Log.Count - 1], "the card after the call");
        }

        [Test] public void ACall_BehindAToast_IsNeverDropped_AndAPromptDoesNotHoldIt()
        {
            var l = new ToastLane { Prompt = true }; var p = new Probe();
            l.Push(LaneKind.Grade, p.For("g")); l.Push(LaneKind.Call, p.For("wave"), "Wave 2 held");
            l.Tick(0.5f); l.Tick(ToastLane.ToastWait);   // past the toast's wait, the grade gone
            Assert.AreEqual(LaneKind.Call, l.Current);
        }

        [Test] public void TheLane_KnowsWhatWaits()
        {
            var l = new ToastLane { Training = true }; var p = new Probe();
            l.Push(LaneKind.Bestiary, p.For("card"));
            Assert.IsTrue(l.Has(LaneKind.Bestiary)); l.Clear(); Assert.IsFalse(l.Has(LaneKind.Bestiary));
        }

        // ---- the HUD

        [Test] public void Hud_ARelaysHoldE_HoldsTheLane()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, null, null, 1);
            Relay g = null; foreach (var q in r.Relays) if (q.Kind == RelayKind.Street) { g = q; break; }
            Assert.IsNotNull(g);
            r.DevTeleport(r.Mechs[0], g.X + RelayTune.Reach * 0.5f, g.Z, g.Floor);
            Assume.That(r.HoldPick(0, out _), Is.EqualTo(Raid.HoldRelay));
            Assert.IsTrue(HlHud.PromptUp(r, r.Mechs[0]));
            var hud = HlHud.Create(); hud.TipDt = 0.016f; var cam = new GameObject("lane cam").AddComponent<Camera>();
            try
            {
                hud.Tick(r, 0, cam, Vector3.zero, false);
                Assert.IsTrue(hud.Lane.Prompt, "HOLD E · SPLICE RELAY holds the queue");
                var p = new Probe(); hud.Lane.Push(LaneKind.Bestiary, p.For("card")); hud.Tick(r, 0, cam, Vector3.zero, false);
                Assert.IsEmpty(p.Log, "the bestiary card waits for the splice");
            }
            finally { Object.DestroyImmediate(hud.gameObject); Object.DestroyImmediate(cam.gameObject); }
        }

        [Test] public void Hud_AWaveCall_CutsTheBestiaryCard()
        {
            var r = new Raid(RaidSpec.Liberation(1), 77, 1);
            var hud = HlHud.Create();
            try
            {
                var p = new Probe(); hud.Lane.Push(LaneKind.Bestiary, p.For("card"));
                hud.OnEvent(new HlEvent { Type = HlEv.LibIncoming, A = 2 }, false, r);
                Assert.AreEqual(LaneKind.Call, hud.Lane.Current); Assert.IsTrue(hud.ToastUp);
                StringAssert.StartsWith("Wave 2", hud.ToastText);
            }
            finally { Object.DestroyImmediate(hud.gameObject); }
        }

        [Test] public void Hud_PerfectAndAToast_NeverShareTheCentre()
        {
            var r = new Raid(RaidSpec.Liberation(1), 77, 1); r.Dev.God = true;
            var hud = HlHud.Create(); hud.TipDt = 0.016f;
            try
            {
                hud.OnEvent(new HlEvent { Type = HlEv.HeavyDenied }, false, r);
                Assert.IsTrue(hud.ToastUp);
                hud.OnEvent(new HlEvent { Type = HlEv.Heavy, A = 0, G = Grade.Perfect }, false, r);
                Assert.AreEqual("PERFECT!", hud.GradeText); Assert.IsFalse(hud.ToastUp, "the grade cut the toast");
                Assert.AreEqual(LaneKind.Grade, hud.Lane.Current);
            }
            finally { Object.DestroyImmediate(hud.gameObject); }
        }
    }
}
