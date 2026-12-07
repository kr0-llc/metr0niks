using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The uplink juice (kr0's 2026-11-13 play): HOLD E with a fill, a rising tone, a lock-in and a let-go drop; the crew comms; the 3D zone
    // field. View state only (the rules are in HardlightExtractTests); one rule per test.
    public class HardlightUplinkJuiceTests
    {
        static PilotInput[] Idle(Raid r)
        {
            var f = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < f.Length; i++) { var m = r.Mechs[i]; Raid.Forward(m.Aim, out float fx, out float fz); f[i] = PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, 0); }
            return f;
        }

        static Raid AtApproach(int players = 1)
        {
            var r = new Raid(HlTune.Seed, players, true, HlTune.Seed, null, null, 1);
            r.Dev.God = true; r.Dev.Freeze = true;
            r.DevSpliceRelays(); r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            r.Step(Idle(r));
            Assert.AreEqual(ExtractPhase.Approach, r.Phase);
            return r;
        }

        static void ToTerminal(Raid r, int i) { r.DevTeleport(r.Mechs[i], r.ExtractX, r.ExtractZ); Assert.IsTrue(r.InReach(r.Mechs[i])); }

        // E held at the terminal until it activates, then `after` more ticks
        static Raid Activated(int after)
        {
            var r = AtApproach(); ToTerminal(r, 0);
            for (int t = 0; t < 120 && r.Phase == ExtractPhase.Approach; t++) { var f = Idle(r); f[0] = f[0].WithUse(true); r.Step(f); r.Events.Clear(); }
            Assert.AreEqual(ExtractPhase.Boss, r.Phase);
            for (int t = 0; t < after; t++) { r.Step(Idle(r)); r.Events.Clear(); }
            return r;
        }

        static HlEvent Ev(HlEv t, int a = 0, int b = 0, float v = 0f) => new HlEvent { Type = t, A = a, B = b, V = v };

        // ---- HOLD E

        [Test]
        public void ThePrompt_SaysHackingTitle_NeverPress()
        {
            Assert.AreEqual("HACK THE UPLINK", ExtractHud.HoldText);
            Assert.AreEqual("HOLD E", ExtractHud.HoldLabel(false));
            foreach (var s in new[] { ExtractHud.HoldText, ExtractHud.HoldLabel(false), ExtractHud.HoldLabel(true) })
                StringAssert.DoesNotContain("PRESS", s.ToUpperInvariant());
        }

        [Test]
        public void TheHud_ShowsHoldE_OverTheRing_InTheTerminalsReach()
        {
            var r = AtApproach(); ToTerminal(r, 0);
            var hud = HlHud.Create(); hud.TipDt = 0.016f; var cam = new GameObject("cam").AddComponent<Camera>();
            try { hud.Tick(r, 0, cam, Vector3.zero, false); Assert.AreEqual("HOLD E", hud.HoldLabelText); }
            finally { Object.DestroyImmediate(hud.gameObject); Object.DestroyImmediate(cam.gameObject); }
        }

        [Test]
        public void TheHoldTone_ClimbsWithTheFill()
        {
            Assert.AreEqual(UplinkFeel.ToneLo, UplinkFeel.TonePitch(0f), 1e-5f);
            Assert.Greater(UplinkFeel.TonePitch(0.5f), UplinkFeel.TonePitch(0.25f));
            Assert.AreEqual(UplinkFeel.ToneHi, UplinkFeel.TonePitch(1f), 1e-5f);
        }

        [Test]
        public void TheHoldTone_RunsOnlyWhileMyHoldCounts()
        {
            var r = AtApproach(); ToTerminal(r, 0); var m = r.Mechs[0];
            Assert.IsFalse(UplinkFeel.ToneOn(r, m), "in reach, not holding");
            m.ActivateT = 0.4f; Assert.IsTrue(UplinkFeel.ToneOn(r, m));
            r.Phase = ExtractPhase.Boss; Assert.IsFalse(UplinkFeel.ToneOn(r, m), "after the activation");
        }

        [Test]
        public void TheLockIn_FiresOncePerActivation()
        {
            var v = new UplinkVoice();
            Assert.AreEqual(UplinkBeat.Lock, v.Note(Ev(HlEv.Activated, 1), 0), "a partner's activation locks it in for me too");
            Assert.AreEqual(UplinkBeat.None, v.Note(Ev(HlEv.Activated, 0), 0), "never twice");
            v.Note(Ev(HlEv.ExtractOpen), 0);
            Assert.AreEqual(UplinkBeat.Lock, v.Note(Ev(HlEv.Activated, 0), 0), "a new point lit: a new lock-in");
        }

        [Test]
        public void ALetGo_DropsMyFill_NotAPartners()
        {
            var v = new UplinkVoice();
            Assert.AreEqual(UplinkBeat.None, v.Note(Ev(HlEv.ActivateHold, 0, 1, 0.5f), 0), "still holding");
            Assert.AreEqual(UplinkBeat.None, v.Note(Ev(HlEv.ActivateHold, 1, 0, 0.5f), 0), "a partner let go");
            Assert.AreEqual(UplinkBeat.Drop, v.Note(Ev(HlEv.ActivateHold, 0, 0, 0.6f), 0));
            Assert.AreEqual(0.6f, v.DropFrom, 1e-5f);
        }

        [Test]
        public void TheDroppedFill_DrainsToEmpty_InDropTime()
        {
            Assert.AreEqual(0.6f, UplinkFeel.DropFill(0.6f, 0f), 1e-5f);
            Assert.Less(UplinkFeel.DropFill(0.6f, UplinkFeel.DropTime * 0.5f), 0.6f);
            Assert.AreEqual(0f, UplinkFeel.DropFill(0.6f, UplinkFeel.DropTime));
            Assert.LessOrEqual(UplinkFeel.DropTime, 0.25f, "a quick drop, not a slow fade");
        }

        [Test]
        public void TheHud_DrainsTheRing_OnALetGo()
        {
            var r = AtApproach(); ToTerminal(r, 0);
            var hud = HlHud.Create(); hud.TipDt = 0.016f; var cam = new GameObject("cam").AddComponent<Camera>();
            try
            {
                hud.Tick(r, 0, cam, Vector3.zero, false);
                hud.OnEvent(Ev(HlEv.ActivateHold, 0, 0, 0.7f));
                hud.Tick(r, 0, cam, Vector3.zero, false);
                Assert.IsTrue(hud.HoldDropping); Assert.Greater(hud.HoldRingFill, 0f, "the fill drains from where it was");
            }
            finally { Object.DestroyImmediate(hud.gameObject); Object.DestroyImmediate(cam.gameObject); }
        }

        // ---- comms

        [Test]
        public void Comms_PickOneBeatPerEvent()
        {
            var p = new CommsPicker();
            Assert.AreEqual(CommsBeat.GetToUplink, p.Note(Ev(HlEv.ExtractOpen)));
            Assert.AreEqual(CommsBeat.Activated, p.Note(Ev(HlEv.Activated)));
            Assert.AreEqual(CommsBeat.Grown, p.Note(Ev(HlEv.ZoneGrown)));
            Assert.AreEqual(CommsBeat.ChargeDone, p.Note(Ev(HlEv.ChargeDone)));
            Assert.AreEqual(CommsBeat.None, p.Note(Ev(HlEv.WaveStart)));
        }

        [Test]
        public void Comms_SayEachBeatOncePerRaid()
        {
            var p = new CommsPicker();
            p.Note(Ev(HlEv.ExtractOpen));
            Assert.AreEqual(CommsBeat.None, p.Note(Ev(HlEv.ExtractOpen)));
            p.Clear();
            Assert.AreEqual(CommsBeat.GetToUplink, p.Note(Ev(HlEv.ExtractOpen)), "a new raid");
        }

        [Test]
        public void Comms_SpeakTheFirstTimeIStandInReach_NamingNoKey()   // GDD-D272: the comms line names no key (the hold prompt does)
        {
            var r = AtApproach(); var p = new CommsPicker();
            Assert.AreEqual(CommsBeat.None, p.Watch(r, r.Mechs[0]), "out of reach");
            ToTerminal(r, 0);
            Assert.AreEqual(CommsBeat.InReach, p.Watch(r, r.Mechs[0]));
            Assert.AreEqual(CommsBeat.None, p.Watch(r, r.Mechs[0]), "once");
            Assert.AreEqual("Patch us in.", CommsLines.For(CommsBeat.InReach));
        }

        [Test]
        public void Comms_ShowOneLineAtATime_AndDropAStaleOne()
        {
            var q = new CommsQueue();
            q.Push(CommsBeat.GetToUplink, false); q.Push(CommsBeat.InReach, false); q.Push(CommsBeat.Activated, false);
            Assert.AreEqual(CommsBeat.GetToUplink, q.Current);
            Assert.AreEqual(CommsBeat.Activated, q.Waiting, "the later beat replaces the waiting one");
            q.Step(CommsQueue.MinShow + 0.01f, false);
            Assert.AreEqual(CommsBeat.Activated, q.Current);
            Assert.AreEqual(CommsBeat.None, q.Waiting);
        }

        [Test]
        public void Comms_LinesAreBarks_InOnePlace()
        {
            foreach (var b in new[] { CommsBeat.GetToUplink, CommsBeat.InReach, CommsBeat.Activated, CommsBeat.Grown, CommsBeat.ChargeDone })   // the fallback's five
            {
                var s = CommsLines.For(b);
                Assert.IsNotNull(s, b.ToString());
                Assert.LessOrEqual(s.Split(' ').Length, 8, "a bark is at most 8 words (lore/style.md): " + s);
            }
            Assert.AreEqual("Get to the Upl1nk...", CommsLines.For(CommsBeat.GetToUplink));
        }

        [Test]
        public void Comms_PinkTheGlitchedDigit_Only()
        {
            var s = CommsLines.Styled("Upl1nk at 10 m", 14);
            StringAssert.Contains("Upl<color=#ff4f9a>1</color>nk", s);
            StringAssert.Contains(" 10 m", s, "a plain number stays plain");
        }

        [Test]
        public void TheHud_TypesTheComms_WhenThePointLights()
        {
            var r = AtApproach();
            var hud = HlHud.Create(); hud.TipDt = 0.016f; var cam = new GameObject("cam").AddComponent<Camera>();
            try
            {
                hud.Comms.Lines = KrewLines.Fallback();   // today's words: this test is about the pink 1 (the Krew's lines: HardlightKrewCommsTests)
                hud.Tick(r, 0, cam, Vector3.zero, false);
                hud.OnEvent(Ev(HlEv.ExtractOpen));
                for (int i = 0; i < 90; i++) hud.Tick(r, 0, cam, Vector3.zero, false);
                Assert.IsTrue(hud.Comms.Visible); Assert.AreEqual(CommsBeat.GetToUplink, hud.Comms.Showing);
                StringAssert.Contains("Upl<color=#ff4f9a>1</color>nk", hud.Comms.TextShown);
            }
            finally { Object.DestroyImmediate(hud.gameObject); Object.DestroyImmediate(cam.gameObject); }
        }

        // UI build S2 (canon uplink-one-name-v1): the strip and the comms say the same beat in the same name, Uplink; the leet styling's 1 is pink.
        [Test]
        public void TheStripAndTheComms_SayTheSameBeat_InOneName()
        {
            var r = AtApproach();
            var hud = HlHud.Create(); hud.TipDt = 0.016f; var cam = new GameObject("cam").AddComponent<Camera>();
            try
            {
                hud.Tick(r, 0, cam, Vector3.zero, false);
                // GDD-D211 (S4): the objective strip says the beat in one line, no metres (the beacon and its arrow say where)
                Assert.AreEqual("HACK THE UPLINK", hud.ObjectiveLine);
                Assert.IsNull(hud.SubText, "no ▲ n M sub line");
                StringAssert.Contains("Get to the Upl", CommsLines.GetToUplink, "the comms line is the same beat");
                ToTerminal(r, 0); hud.Tick(r, 0, cam, Vector3.zero, false);
                Assert.AreEqual("HACK THE UPLINK", hud.ObjectiveLine);
                StringAssert.DoesNotContain("NODE", hud.ObjectiveLine.ToUpperInvariant());
            }
            finally { Object.DestroyImmediate(hud.gameObject); Object.DestroyImmediate(cam.gameObject); }
        }

        // ---- the 3D field

        [Test]
        public void TheField_IsADome_ScaledByTheSimsRadius()
        {
            var s = DistrictView.FieldScale(12f);
            Assert.AreEqual(12f, s.x, 1e-5f); Assert.AreEqual(12f, s.z, 1e-5f); Assert.AreEqual(12f * DistrictView.DomeRise, s.y, 1e-5f);
            Assert.Greater(HlTune.ZoneRadius * DistrictView.DomeRise, 2f * 6.5f, "the crown stands well over a mech");
        }

        [Test]
        public void TheField_FollowsZoneR_AndIsAbsentBeforeTheActivation()
        {
            var r = AtApproach();
            var dv = new GameObject("district").AddComponent<DistrictView>(); dv.LocalIdx = 0;
            try
            {
                dv.TickExtract(r, null, 0f);
                Assert.IsFalse(dv.WallShown); Assert.AreEqual(0f, dv.WallRadiusShown);
                var g = Activated(60);
                dv.TickExtract(g, null, 0f);
                Assert.IsTrue(dv.WallShown); Assert.AreEqual(g.ZoneR, dv.WallRadiusShown, 1e-3f);
                Assert.Greater(g.ZoneR, 0f); Assert.Less(g.ZoneR, HlTune.ZoneRadius);
            }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void TheField_GlowsWhileItEmerges_ThenSettles()
        {
            var r = Activated(0);
            Assert.AreEqual(1f, DistrictView.FieldGlow(r), 0.02f);
            for (int t = 0; t < Mathf.CeilToInt(HlTune.ZoneGrowTime * FixedClock.Hz) + 1; t++) { r.Step(Idle(r)); r.Events.Clear(); }
            Assert.AreEqual(0f, DistrictView.FieldGlow(r), 1e-4f);
        }

        [Test]
        public void TheField_IsOneMeshAndOneMaterial()
        {
            var r = Activated(30);
            var dv = new GameObject("district").AddComponent<DistrictView>(); dv.LocalIdx = 0;
            try
            {
                dv.TickExtract(r, null, 0f);
                Assert.IsNotNull(dv.FieldMesh); Assert.IsNotNull(dv.FieldMaterial);
                Assert.AreEqual("Hardlight/ZoneField", dv.FieldMaterial.shader.name);
                Assert.IsNull(dv.transform.Find("extract field").GetComponent<Renderer>(), "drawn by ZoneFieldPass, never by a second renderer");
            }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void TheZoneTick_AllocatesNothing()
        {
            var r = Activated(30);
            var dv = new GameObject("district").AddComponent<DistrictView>(); dv.LocalIdx = 0;
            var voice = new UplinkVoice(); var pick = new CommsPicker(); var e = Ev(HlEv.ActivateHold, 0, 1, 0.5f);
            try
            {
                for (int i = 0; i < 3; i++) dv.TickExtract(r, null, i * 0.1f);   // build and warm up
                long before = System.GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 60; i++) { dv.TickExtract(r, null, 1f + i * 0.016f); voice.Note(e, 0); pick.Note(e); pick.Watch(r, r.Mechs[0]); }
                Assert.AreEqual(0L, System.GC.GetAllocatedBytesForCurrentThread() - before);
            }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }
    }
}
