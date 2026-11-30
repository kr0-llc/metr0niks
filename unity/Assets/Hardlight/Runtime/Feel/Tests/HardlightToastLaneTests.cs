using System.Collections.Generic;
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

        // ---- the HUD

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
