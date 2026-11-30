using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // GDD-D209 GF-10, juicer part: the Uplink raid's splice responses. The WaveStart horn moves to SpliceResponse, the cancel is silent, the sky
    // streaks fall onto the landing arc inside the 1.75 s and stay capped and pooled, Dz33 barks each splice, the relays click in their own keys,
    // and nothing in an Uplink raid waits on a wave that never clears. Views only; one rule per test.
    public class HardlightResponseFeelTests
    {
        static HlEvent Ev(HlEv t, int a = 0, int b = 0, float v = 0) => new HlEvent { Type = t, A = a, B = b, V = v };
        static HlEvent Resp(int roster, int relay, float delay = 1.75f) => Ev(HlEv.SpliceResponse, roster, relay, delay);

        // ---- the event-to-cue map

        [Test]
        public void TheDropsRoster_KeepsTheWaveStartHorn()
        {
            var c = FeelCues.For(Resp(1, -1, 0f)); var w = FeelCues.For(Ev(HlEv.WaveStart, 1));
            Assert.AreEqual(w.Sound, c.Sound); Assert.AreEqual(w.Volume, c.Volume, 1e-4f); Assert.AreEqual(w.Pitch, c.Pitch, 1e-4f);
        }

        [Test]
        public void ASplicesResponse_IsALowerHorn_ThatClimbsPerRoster()
        {
            float p2 = FeelCues.For(Resp(2, 0)).Pitch, p3 = FeelCues.For(Resp(3, 1)).Pitch, p4 = FeelCues.For(Resp(4, 2)).Pitch;
            Assert.AreEqual(Sfx.WaveHorn, FeelCues.For(Resp(2, 0)).Sound);
            Assert.Less(p2, 1f, "farther than the drop's horn"); Assert.Less(p2, p3); Assert.Less(p3, p4); Assert.Less(p4, 1f);
        }

        [Test]
        public void AResponse_NeverShakesFlashesOrHolds()
        {
            for (int a = 1; a <= 4; a++)
            {
                var c = FeelCues.For(Resp(a, a - 2));
                Assert.AreEqual(0f, c.Trauma); Assert.AreEqual(0f, c.Flash); Assert.AreEqual(0f, c.HitStop); Assert.AreEqual(0f, c.Punch);
            }
        }

        [Test]
        public void TheCancelAtTheActivation_IsSilent()
        {
            Assert.AreEqual(Sfx.None, FeelCues.For(Ev(HlEv.ResponseCancelled, 5, 1)).Sound);
        }

        // ---- the bark

        [Test]
        public void TheBarkBeat_ByRoster_AndTheOpeningSplice()
        {
            Assert.AreEqual(CommsBeat.None, ResponseFeel.Beat(1, false), "the drop's roster: no splice to blame");
            Assert.AreEqual(CommsBeat.ResponseFirst, ResponseFeel.Beat(2, false));
            Assert.AreEqual(CommsBeat.ResponseSecond, ResponseFeel.Beat(3, false));
            Assert.AreEqual(CommsBeat.ResponseSecond, ResponseFeel.Beat(4, false));
            Assert.AreEqual(CommsBeat.ResponseOpen, ResponseFeel.Beat(4, true));
            Assert.AreEqual(CommsBeat.ResponseOpen, ResponseFeel.Beat(3, true), "a map needing two relays opens on the second");
        }

        [Test]
        public void TheBark_ComesFromASplicesResponse_OncePerBeat()
        {
            var p = new CommsPicker { LocalIdx = 0 };
            Assert.AreEqual(CommsBeat.None, p.Note(Resp(1, -1, 0f)), "the drop's roster");
            Assert.AreEqual(CommsBeat.ResponseFirst, p.Note(Resp(2, 0)));
            Assert.AreEqual(CommsBeat.ResponseSecond, p.Note(Resp(3, 1)));
            Assert.AreEqual(CommsBeat.None, p.Note(Resp(4, 2)), "a later one's beat is said once");
        }

        [Test]
        public void TheResponseBeats_AreSideBeats_SaidByDz33()
        {
            foreach (var b in new[] { CommsBeat.ResponseFirst, CommsBeat.ResponseSecond, CommsBeat.ResponseOpen })
            {
                Assert.IsTrue(CommsQueue.Side(b), b + " waits its turn, never cuts the story beats' order");
                Assert.AreEqual(KrewSpeaker.Dz33, CommsLines.SpeakerFor(b));
            }
        }

        [Test]
        public void TheLinesFile_HasShortProposedWords_ForEveryResponseBeat()
        {
            var k = KrewLines.Load();
            foreach (var b in new[] { CommsBeat.ResponseFirst, CommsBeat.ResponseSecond, CommsBeat.ResponseOpen })
            {
                Assert.IsTrue(k.Has(b), b + " has words");
                for (int i = 0; i < k.VariantCount(b); i++) Assert.LessOrEqual(k.Variant(b, i).Split(' ').Length, 8, "a bark is at most 8 words: " + k.Variant(b, i));
            }
        }

        [Test]
        public void TheOpeningSplicesBark_QuietsTheUplinkOpenLine()
        {
            Assert.IsTrue(ResponseFeel.OpenSaid(CommsBeat.ResponseOpen, CommsBeat.None));
            Assert.IsTrue(ResponseFeel.OpenSaid(CommsBeat.Overheat, CommsBeat.ResponseOpen));
            Assert.IsFalse(ResponseFeel.OpenSaid(CommsBeat.ResponseSecond, CommsBeat.None));
        }

        [Test]
        public void AnUplinkRaidLockedAtTheDrop_SaysNoGetToUplink()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            for (int t = 0; t < 2; t++) r.Step(new PilotInput[r.Mechs.Count]);
            Assert.IsTrue(r.Responses && r.RelaysLocked && r.Phase == ExtractPhase.Approach, "the Uplink raid lights locked at the drop");
            var p = new CommsPicker { LocalIdx = 0, Raid = r };
            Assert.AreEqual(CommsBeat.None, p.Note(Ev(HlEv.ExtractOpen)));
            Assert.IsFalse(p.Said(CommsBeat.GetToUplink), "the beat is kept, not spent");
        }

        // ---- the streaks

        [Test]
        public void TheStreaks_AreCapped_AndHalvedUnderReducedEffects()
        {
            for (int a = 2; a <= 9; a++)
            {
                Assert.LessOrEqual(ResponseFeel.Streaks(a, 1.75f, false), ResponseFeel.MaxStreaks);
                Assert.GreaterOrEqual(ResponseFeel.Streaks(a, 1.75f, true), 1);
                Assert.LessOrEqual(ResponseFeel.Streaks(a, 1.75f, true), ResponseFeel.Streaks(a, 1.75f, false) / 2);
            }
            Assert.AreEqual(3, ResponseFeel.Streaks(2, 1.75f, false), "the first splice's: three");
            Assert.Less(ResponseFeel.Streaks(2, 1.75f, false), ResponseFeel.Streaks(4, 1.75f, false), "the third splice's is the biggest");
        }

        [Test]
        public void TheDropsRoster_DrawsNoStreaks()
        {
            Assert.AreEqual(0, ResponseFeel.Streaks(1, 0f, false), "it lands in sight at the drop");
            Assert.AreEqual(0, ResponseFeel.Streaks(2, 0f, false), "no delay: nothing to tell");
        }

        [Test]
        public void EveryStreak_LeavesTheSky_AndLandsAsTheFirstDropDoes()
        {
            const float d = 1.75f; int n = ResponseFeel.MaxStreaks;
            for (int i = 0; i < n; i++)
            {
                Assert.AreEqual(0f, ResponseFeel.Fall(0f, d, i, n));
                Assert.AreEqual(1f, ResponseFeel.Fall(d, d, i, n), 1e-4f, "streak " + i + " lands at the first drop");
                Assert.Less(ResponseFeel.Fall(d * 0.5f, d, i, n), 0.5f, "it falls faster as it comes down");
            }
        }

        [Test]
        public void TheVolleysAlpha_EasesInAndOutOnce_NeverBlinks()
        {
            const float d = 1.75f; int turns = 0; float prev = 0f, dir = 1f;
            for (float t = 0f; t <= d + 1f; t += 0.01f)
            {
                float a = ResponseFeel.Alpha(t, d);
                float s = Mathf.Sign(a - prev);
                if (a != prev && s != dir) { turns++; dir = s; }
                prev = a;
            }
            Assert.LessOrEqual(turns, 1, "up once, down once");
            Assert.AreEqual(0f, ResponseFeel.Alpha(d + ResponseFeel.FadeOut, d));
        }

        [Test]
        public void ACancelledVolley_FadesWithinFadeOut()
        {
            Assert.AreEqual(0f, ResponseFeel.CancelAlpha(1f, ResponseFeel.FadeOut));
            Assert.IsTrue(ResponseFeel.Done(0.5f, 1.75f, ResponseFeel.FadeOut));
            Assert.IsFalse(ResponseFeel.Done(0.5f, 1.75f, -1f));
        }

        [Test]
        public void TheStreakPool_IsSmall()
        {
            Assert.LessOrEqual(ResponseFeel.MaxVolleys * ResponseFeel.MaxStreaks, 12);
        }

        [Test]
        public void AVolleysStreaks_LandApart_InsideTheSpread()
        {
            int n = ResponseFeel.MaxStreaks; var seen = new List<Vector2>();
            for (int i = 0; i < n; i++)
            {
                var o = ResponseFeel.Offset(i, n, 7);
                Assert.LessOrEqual(o.magnitude, ResponseFeel.Spread + 1e-3f);
                foreach (var q in seen) Assert.Greater((o - q).magnitude, 2f, "no two streaks stack");
                seen.Add(o);
            }
        }

        // ---- the relay keys

        [Test]
        public void EachRelay_ClicksInItsOwnKey()
        {
            var keys = new HashSet<float>();
            for (int i = 0; i < 4; i++) Assert.IsTrue(keys.Add(RelayFeel.Key(i)), "relay " + i);
            Assert.AreEqual(1f, RelayFeel.Key(-1));
            Assert.AreEqual(1.15f, RelayFeel.SplicePitch(0), 1e-4f, "relay 0 keeps today's lock-in click");
        }

        [Test]
        public void TheHoldTick_ClimbsWithTheHold_AndStaysUnderTwiceTheBase()
        {
            for (int i = 0; i < 4; i++)
            {
                Assert.Less(RelayFeel.HoldPitch(i, 0f), RelayFeel.HoldPitch(i, 1f));
                Assert.Less(RelayFeel.HoldPitch(i, 1f), 2f);
            }
        }

        // ---- nothing waits on a wave that never clears

        [Test]
        public void TheLockAtTheDrop_OwesTheRelayPulse_AtAlertOneOnce()
        {
            var n = new RelayNudge();
            Assert.IsFalse(n.OnDropLock(2, 3), "alert 1 only");
            Assert.IsTrue(n.OnDropLock(1, 3)); Assert.IsTrue(n.PulseOwed);
            Assert.IsFalse(n.OnDropLock(1, 3), "once a raid");
            Assert.AreEqual(RelayBeat.None, n.OnWaveCleared(3, 1, 3, 3), "no second nudge");
        }

        [Test]
        public void TheVaultLines_NeverWaitForAWaveOne_InAnUplinkRaid()
        {
            Assert.IsTrue(VaultFeel.WaitForNudge(1, false), "Liberation's First Light still teaches in order");
            Assert.IsFalse(VaultFeel.WaitForNudge(1, true));
            Assert.IsFalse(VaultFeel.WaitForNudge(2, false));
        }

        [Test]
        public void TheVaultFallback_NamesNoWave_InAnUplinkRaid()
        {
            StringAssert.DoesNotContain("WAVE", VaultFeel.NudgeText(false));
            Assert.AreEqual(VaultFeel.NudgeText(), VaultFeel.NudgeText(true));
        }
    }
}
