using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // kr0's Review Desk calls 2026-12-07 (d33b4700, 082e1a91, daab881c) and QA U2: fewer messages, one per fact, nudges only when needed, the hold
    // prompt on the thing it works. Views only; one rule per test; no scene.
    public class HardlightMessageNoiseTests
    {
        static readonly Vector2 Canvas = new Vector2(1920f, 1080f);
        static HlEvent Ev(HlEv t, int a = 0, int b = 0, float v = 0f) => new HlEvent { Type = t, A = a, B = b, V = v };

        static CommsQueue Spoken()
        {
            var q = new CommsQueue { Lines = _ => "words" };
            q.Push(CommsBeat.InReach, false);
            for (int i = 0; i < 2000 && q.Current != CommsBeat.None; i++) q.Step(0.05f, false);
            Assume.That(q.Current, Is.EqualTo(CommsBeat.None), "the line ran out");
            return q;
        }

        // ---- daab881c: Dao's Elite line is gone from every mission

        [Test]
        public void TheLinesFile_HasNoDaoEliteLine()
        {
            Assert.IsFalse(KrewLines.Load().Has(CommsBeat.EliteInbound), "krew-comms.json carries no EliteInbound line");
        }

        [Test]
        public void NoEnemyLanding_IsEverTheEliteBeat()
        {
            var p = new CommsPicker { LocalIdx = 0 }.FreshDevice();
            foreach (EnemyKind k in System.Enum.GetValues(typeof(EnemyKind)))
                Assert.AreNotEqual(CommsBeat.EliteInbound, p.Note(Ev(HlEv.EnemySpawn, 7, (int)k, 1f)), k + " (an Elite)");
        }

        // ---- d33b4700: a gap between Krew transmissions

        [Test]
        public void AChatterBeat_WaitsOutTheGapAfterALine()
        {
            var q = Spoken();
            Assert.IsFalse(q.Push(CommsBeat.CrateOpened, false), "under SideGap seconds after the last line: dropped");
            q.Step(CommsQueue.SideGap, false);
            Assert.IsTrue(q.Push(CommsBeat.CrateOpened, false), "the gap is over");
            Assert.AreEqual(CommsBeat.CrateOpened, q.Current);
        }

        [Test]
        public void AChatterBeat_IsDropped_WhileTheCardSpeaks()
        {
            var q = new CommsQueue { Lines = _ => "words" };
            Assert.IsTrue(q.Push(CommsBeat.InReach, false));
            Assert.IsFalse(q.Push(CommsBeat.HazardLure, false));
            Assert.AreEqual(CommsBeat.None, q.Waiting, "no chatter queued behind a line");
        }

        [Test]
        public void AStoryOrOnboardingBeat_IsNeverHeldByTheGap()
        {
            var q = Spoken();
            Assert.IsTrue(q.Push(CommsBeat.RelaysLocked, false), "Dz33's relay line speaks at once");
            foreach (var b in new[] { CommsBeat.GetToUplink, CommsBeat.TicksInbound, CommsBeat.Overheat, CommsBeat.LowArmour, CommsBeat.FlScout, CommsBeat.LibWave1Hint, CommsBeat.TutMove })
                Assert.IsFalse(CommsQueue.GapHolds(b, true, 0f), b.ToString());
        }

        [Test]
        public void ANewRaid_OpensTheGap()
        {
            var q = Spoken(); q.Clear();
            Assert.IsTrue(q.Push(CommsBeat.CrateOpened, false), "a raid's first chatter line is not held by the last raid's");
        }

        // ---- d33b4700: chatter that teaches nothing is said once on the device

        [Test]
        public void AChatterLine_IsSaidOncePerDevice()
        {
            var seen = new HashSet<string>();
            var p1 = new CommsPicker { LocalIdx = 0, SeenOnDevice = seen.Contains, MarkOnDevice = id => seen.Add(id) };
            Assert.AreEqual(CommsBeat.CrateOpened, p1.Note(Ev(HlEv.CratePicked)));
            p1.Spoke(CommsBeat.CrateOpened);
            var p2 = new CommsPicker { LocalIdx = 0, SeenOnDevice = seen.Contains, MarkOnDevice = id => seen.Add(id) };
            Assert.AreEqual(CommsBeat.None, p2.Note(Ev(HlEv.CratePicked)), "the next raid on this device: the crate toast says it");
        }

        [Test]
        public void AChatterLine_TheCardNeverTook_IsNotRemembered()
        {
            var seen = new HashSet<string>();
            var p1 = new CommsPicker { LocalIdx = 0, SeenOnDevice = seen.Contains, MarkOnDevice = id => seen.Add(id) };
            Assert.AreEqual(CommsBeat.ResponseFirst, p1.Note(Ev(HlEv.SpliceResponse, 2, 0, 1.75f)));   // the gap held it: no Spoke
            var p2 = new CommsPicker { LocalIdx = 0, SeenOnDevice = seen.Contains, MarkOnDevice = id => seen.Add(id) };
            Assert.AreEqual(CommsBeat.ResponseFirst, p2.Note(Ev(HlEv.SpliceResponse, 2, 0, 1.75f)), "still owed on this device");
        }

        [Test]
        public void TheDeviceOnceLines_AreTheChatterThatTeachesOnce()
        {
            foreach (var b in new[] { CommsBeat.NetsightReady, CommsBeat.CrateOpened, CommsBeat.ResponseFirst, CommsBeat.ResponseSecond })
                Assert.IsTrue(CommsPicker.DeviceOnce(b), b.ToString());
            foreach (var b in new[] { CommsBeat.RelaysLocked, CommsBeat.RelaysNearby, CommsBeat.UplinkOpen, CommsBeat.ResponseOpen, CommsBeat.CrackdownMax })
                Assert.IsFalse(CommsPicker.DeviceOnce(b), b + " marks a real change");
        }

        // ---- d33b4700: First Light's SCOUT pill waits until the pilot seems stuck

        [Test]
        public void TheScoutPill_WaitsForAStall()
        {
            Assert.IsNull(ControlHint.ScoutPill(TipId.Netsight, 0f), "Dz33 and the strip say it first");
            Assert.IsNull(ControlHint.ScoutPill(TipId.Netsight, ControlHint.ScoutStall - 0.1f));
            Assert.AreEqual(TipId.Netsight, ControlHint.ScoutPill(TipId.Netsight, ControlHint.ScoutStall));
            Assert.IsNull(ControlHint.ScoutPill(null, 99f), "not in the SCOUT");
        }

        // ---- QA U2: the hold prompt on the terminal (and a relay's box), kept on screen

        [Test]
        public void TheHoldPrompt_SitsOnItsWorldPoint()
        {
            Assert.AreEqual(Vector2.zero, ExtractHud.PromptAt(new Vector3(0.5f, 0.5f, 10f), Canvas), "dead ahead: the centre");
            var at = ExtractHud.PromptAt(new Vector3(0.8f, 0.6f, 10f), Canvas);
            Assert.AreEqual(576f, at.x, 1e-2f); Assert.AreEqual(108f, at.y, 1e-2f);
        }

        [Test]
        public void TheHoldPrompt_IsClampedOnScreen()
        {
            Assert.AreEqual(Canvas.x * ExtractHud.PromptEdgeX, ExtractHud.PromptAt(new Vector3(2f, 0.5f, 10f), Canvas).x, 1e-2f, "off the right edge");
            Assert.AreEqual(Canvas.y * ExtractHud.PromptHigh, ExtractHud.PromptAt(new Vector3(0.5f, 3f, 10f), Canvas).y, 1e-2f, "under the objective strip");
            Assert.AreEqual(-Canvas.y * ExtractHud.PromptLow, ExtractHud.PromptAt(new Vector3(0.5f, -3f, 10f), Canvas).y, 1e-2f, "over the bars");
        }

        [Test]
        public void TheHoldPrompt_BehindTheCamera_FallsBackToTheCentre()
        {
            Assert.AreEqual(Vector2.zero, ExtractHud.PromptAt(new Vector3(0.7f, 0.7f, -3f), Canvas));
        }

        [Test]
        public void TheHoldPromptsWords_StayUnderTheObjectiveStrip()
        {
            float top = Canvas.y * 0.5f + Canvas.y * ExtractHud.PromptHigh + ExtractHud.PromptFoot.yMax;
            Assert.LessOrEqual(top, Canvas.y - HudKeepOut.StripDepth, "HOLD E over the ring at its highest clears the strip's band");
        }

        // ---- kr0 2026-12-07: HlHud's world markers never sit under the Krew card

        [Test]
        public void AWorldMarker_UnderTheKrewCard_DropsBelowIt()
        {
            var at = new Vector2(-700f, 300f);
            var moved = HudKeepOut.KeepCentred(at, Canvas, ExtractHud.PromptFoot);
            float top = Canvas.y * 0.5f + moved.y + ExtractHud.PromptFoot.yMax;
            Assert.LessOrEqual(top, Canvas.y - HudKeepOut.TopLeftH + 1e-3f, "clear of the top-left column (Dz33's card)");
            Assert.AreEqual(at.x, moved.x, 1e-3f, "it keeps its bearing across");
        }

        [Test]
        public void AWorldMarker_MidScreen_StaysPut()
        {
            Assert.AreEqual(Vector2.zero, HudKeepOut.KeepCentred(Vector2.zero, Canvas, ExtractHud.MarkerFoot));
            Assert.AreEqual(Vector2.zero, HudKeepOut.KeepCentred(Vector2.zero, Canvas, ExtractHud.PromptFoot));
        }
    }
}
