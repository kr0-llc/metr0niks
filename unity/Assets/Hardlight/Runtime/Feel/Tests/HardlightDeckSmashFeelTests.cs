using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Juggernaut's road smash on the overpass (GDD-D134, plan J views; juicer): the cue table, the warning sound, the footprint's timing and
    // pulse, when the warning runs and when it ends. Views only; one rule per test.
    public class HardlightDeckSmashFeelTests
    {
        static HlEvent Ev(HlEv t, int a = 0, int b = 0, float v = 0) => new HlEvent { Type = t, A = a, B = b, V = v };
        bool reducedBefore; GameObject host;
        [SetUp] public void Before() { reducedBefore = FeelSettings.Reduced; FeelSettings.Reduced = false; host = new GameObject("deck feel"); }
        [TearDown] public void After() { FeelSettings.Reduced = reducedBefore; Object.DestroyImmediate(host); }

        // A raid with a standing span and a stand-in Juggernaut rearing up on it (DeckTell, Smash): the view reads both, the test moves them.
        static Raid OnASpan(out Chunk span, out Enemy boss)
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
            r.ClearEnemies();
            span = null;
            foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Span && c.State == ChunkState.Standing) { span = c; break; }
            if (span == null) Assert.Ignore("the seed's district has no standing span");
            boss = new Enemy { Id = 31, Kind = EnemyKind.Boss, State = EState.Smash, DeckStep = Raid.DeckTell, Span = span.Id, X = span.CentreX, Y = span.MaxY + 1f, Z = span.CentreZ };
            r.Enemies.Add(boss);
            return r;
        }

        DeckSmashFx Fx() { var fx = host.AddComponent<DeckSmashFx>(); fx.Init(null, null); return fx; }
        static HlEvent Tell(Chunk s, Enemy b) => new HlEvent { Type = HlEv.DeckSmashTell, A = b.Id, B = s.Id, X = s.CentreX, Y = s.CentreY, Z = s.CentreZ, V = HlRoster.DeckSmashTell };

        // ---- the cue table

        [Test]
        public void TheDeckEvents_HaveSounds_InsideTheCaps()
        {
            foreach (var t in new[] { HlEv.DeckSmashTell, HlEv.DeckSmash, HlEv.DeckLand })
            {
                var c = FeelCues.For(Ev(t));
                Assert.AreNotEqual(Sfx.None, c.Sound, t.ToString());
                Assert.LessOrEqual(c.Volume, 1f); Assert.LessOrEqual(c.Trauma, 0.5f); Assert.LessOrEqual(Mathf.Abs(c.Punch), 6f);
                Assert.AreEqual(0f, c.HitStop, t + ": only the pilot the blow hit is held");
                Assert.IsTrue(c.World);
            }
        }

        [Test]
        public void TheWarning_IsAsLoudAsTheBlow_AndTheBlowCutsIt()
        {
            var tell = FeelCues.For(Ev(HlEv.DeckSmashTell)); var blow = FeelCues.For(Ev(HlEv.DeckSmash));
            Assert.AreEqual(Sfx.DeckWarn, tell.Sound);
            Assert.GreaterOrEqual(tell.Volume, 0.9f * blow.Volume);
            Assert.AreEqual(Sfx.DeckWarn, blow.Stop);
            Assert.Less(blow.Trauma + SmashFeel.HitTrauma, 0.5001f, "blow + the pilot hit stays under the cap");
        }

        [Test]
        public void TheWarningSound_LastsTheRearUp()
        {
            Assert.AreEqual(HlRoster.DeckSmashTell, HlSynth.BuildLazy(Sfx.DeckWarn).length, 0.05f);
        }

        // ---- the footprint's timing

        [Test]
        public void TheFootprint_WarnsForTheRearUpAndTheCreak_AtLeast2Point8s()
        {
            Assert.GreaterOrEqual(DeckFeel.Total, 2.8f - 1e-4f);
        }

        [Test]
        public void TheWarningProgress_RunsFromTheTellThroughTheCreak()
        {
            Assert.AreEqual(0f, DeckFeel.Progress(false, 0f, 0f), 1e-5f);
            float atSmash = HlRoster.DeckSmashTell / DeckFeel.Total;
            Assert.AreEqual(atSmash, DeckFeel.Progress(false, HlRoster.DeckSmashTell, 0f), 1e-5f);
            Assert.AreEqual(atSmash, DeckFeel.Progress(true, 0f, 0f), 1e-5f, "the creak picks up where the tell ends");
            Assert.AreEqual(1f, DeckFeel.Progress(true, 0f, 1f), 1e-5f);
        }

        [Test]
        public void TheFootprint_QuickensButNeverStrobes_AndAlwaysReads()
        {
            for (float p = 0f; p <= 1f; p += 0.05f)
            {
                Assert.LessOrEqual(DeckFeel.PulseHz(p, false), 3.5f + 1e-4f);
                Assert.AreEqual(0f, DeckFeel.PulseHz(p, true));
                for (float ph = 0f; ph < 7f; ph += 0.3f) Assert.GreaterOrEqual(DeckFeel.LineAlpha(ph, p, false), 0.55f);
            }
            Assert.Greater(DeckFeel.PulseHz(1f, false), DeckFeel.PulseHz(0f, false));
        }

        [Test]
        public void TheFootprint_IsGovernmentRed()
        {
            Assert.IsTrue(HlPalette.IsGovernmentRed(DeckFeel.Red));
            Assert.GreaterOrEqual(ThrowFeel.HueGapToPink(DeckFeel.Red), ThrowFeel.MinHueGap);
        }

        // ---- when it runs

        [Test]
        public void TheWarning_Runs_WhileTheBossRearsUpOrTheSpanCreaks()
        {
            var b = new Enemy { State = EState.Smash, DeckStep = Raid.DeckTell };
            Assert.IsTrue(DeckFeel.Warning(new Chunk { State = ChunkState.Standing }, b));
            Assert.IsTrue(DeckFeel.Warning(new Chunk { State = ChunkState.Creaking }, null));
            Assert.IsFalse(DeckFeel.Warning(new Chunk { State = ChunkState.Falling }, b), "it is falling: the footprint is spent");
            b.State = EState.Recover;
            Assert.IsFalse(DeckFeel.Warning(new Chunk { State = ChunkState.Standing }, b), "knocked out of the rear-up");
            Assert.IsFalse(DeckFeel.Warning(null, b));
        }

        [Test]
        public void TheTell_ShowsTheFootprint_OnTheDeckAndTheStreet()
        {
            var r = OnASpan(out var s, out var b); var fx = Fx();
            fx.OnSim(Tell(s, b), r);
            Assert.IsTrue(fx.Active); Assert.AreEqual(s.Id, fx.Span);
            fx.Tick(0.5f, r);
            Assert.IsTrue(fx.Showing);
            Assert.Greater(fx.Progress, 0f);
        }

        [Test]
        public void AStaggerInTheTell_EndsTheFootprint()
        {
            var r = OnASpan(out var s, out var b); var fx = Fx();
            fx.OnSim(Tell(s, b), r); fx.Tick(0.2f, r);
            b.State = EState.Recover;
            fx.Tick(0.1f, r);
            Assert.IsFalse(fx.Active); Assert.IsFalse(fx.Showing);
        }

        [Test]
        public void TheFootprint_HoldsThroughTheCreak_AndGoesWithTheFall()
        {
            var r = OnASpan(out var s, out var b); var fx = Fx();
            fx.OnSim(Tell(s, b), r); fx.Tick(HlRoster.DeckSmashTell, r);
            fx.OnSim(new HlEvent { Type = HlEv.DeckSmash, A = b.Id, B = s.Id, X = s.CentreX, Y = s.MaxY + 1f, Z = s.CentreZ }, r);
            s.State = ChunkState.Creaking; s.Timer = HlTune.SpanCreakTime * 0.5f; b.State = EState.Recover;   // the sim's creak, the boss riding it
            fx.Tick(0.1f, r);
            Assert.IsTrue(fx.Showing, "the creak keeps it");
            Assert.Greater(fx.Progress, HlRoster.DeckSmashTell / DeckFeel.Total);
            int before = fx.Curtains;
            fx.OnSim(new HlEvent { Type = HlEv.ChunkFall, A = s.Id, B = (int)ChunkKind.Span }, r);
            Assert.IsFalse(fx.Active); Assert.Greater(fx.Curtains, before, "a dust curtain goes down with it");
        }

        [Test]
        public void TheLanding_IsCounted_WithNoFeelAttached()
        {
            var r = OnASpan(out var s, out var b); var fx = Fx();
            fx.OnSim(new HlEvent { Type = HlEv.DeckLand, A = b.Id, B = s.Id, X = s.CentreX, Z = s.CentreZ, V = HlRoster.DeckCore }, r);
            Assert.AreEqual(1, fx.Landings);
        }
    }
}
