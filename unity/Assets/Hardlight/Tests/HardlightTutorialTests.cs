using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    /// <summary>GDD-D213: a scripted solo pilot that plays First Light's beats as a first-time player would, one verb at a time (the tests and the
    /// TutorialSolo golden). Pure: its input is a function of the raid's state, so two runs give the same inputs.</summary>
    public sealed class TutorialPilot
    {
        int verbAt = -1, ringAt = -1; bool released;
        public Grade Release = Grade.Perfect;   // the grade the heavy is let go for (Perfect, Good or Miss)
        public float RingAt = 8f;               // or the press this close to the walker (the ring takes a second to close while the pilot closes in)
        public float TellLeft = 0.1f;           // the press this late in the walker's ram tell: the ring closes as its charge reaches the mech

        public PilotInput Next(Raid r)
        {
            var p = r.Mechs[0];
            float ex = p.Y + r.Move.EyeHeight;
            switch (r.TutStage)
            {
                case TutStep.Move: return Walk(p, r.TutMoveX, r.TutMoveZ, r.TutMoveX, ex, r.TutMoveZ, 0);
                case TutStep.JetDash:
                {
                    // a jet, then a dash a second later (each a press), standing still
                    if (verbAt < 0) verbAt = r.Tick;
                    int k = r.Tick - verbAt;
                    byte b = !r.TutJetDone && k % 30 == 0 ? PilotInput.Jet : r.TutJetDone && !r.TutDashDone && p.Grounded && k % 30 == 15 ? PilotInput.Dash : (byte)0;
                    if (r.TutJetDone && r.TutDashDone && !r.TutAirDashDone)   // GDD-D279: then jets and a dash in the air
                        b = p.Grounded && k % 60 == 30 ? PilotInput.Jet : !p.Grounded && k % 60 == 40 ? PilotInput.Dash : (byte)0;
                    return PilotInput.Make(0f, 0f, p.X + 40f, ex, p.Z, b);
                }
                case TutStep.Shoot:
                {
                    var d = Nearest(r, 1, p);
                    if (d == null) return PilotInput.Make(0, 0, r.TutDroneX, ex, r.TutDroneZ, 0);
                    float dist = Plan(p.X, p.Z, d.X, d.Z);
                    return Walk(p, d.X, d.Z, d.X, d.Y, d.Z, PilotInput.Fire, dist > 22f);
                }
                case TutStep.Heavy:
                {
                    var w = Nearest(r, 2, p);
                    if (w == null || w.Dropping) return PilotInput.Make(0, 0, r.TutWalkerX, ex, r.TutWalkerZ, 0);
                    float dist = Plan(p.X, p.Z, w.X, w.Z);
                    byte b = 0;
                    if (p.Ring >= 0)
                    {
                        float target = Release == Grade.Perfect ? r.Rules.RingTarget : Release == Grade.Good ? r.Rules.RingTarget + (r.Rules.RingPerfect + r.Rules.RingGood) * 0.5f : r.Rules.RingTarget + r.Rules.RingGood * 2f;
                        b = p.Ring + 1f / 60f >= target - 0.5f / 60f ? (byte)0 : PilotInput.Heavy;   // let go on the tick the ring meets the grade's time
                    }
                    else if ((w.State == EState.Tell && w.T <= TellLeft || dist < RingAt) && r.Mechs[0].Atb >= r.Rules.AtbFill && p.Retract <= 0f && (p.Prev & PilotInput.Heavy) == 0) b = PilotInput.Heavy;   // the press as its charge starts: the ring closes as it arrives
                    return Walk(p, w.X, w.Z, w.X, w.Y + 2f, w.Z, b, dist > 3.5f);   // the training walker does not ram (review minor 1): walk up to it
                }
                case TutStep.Box:
                {
                    var i = Walk(p, r.TutBoxX, r.TutBoxZ, r.TutBoxX, r.TutBoxPointY, r.TutBoxZ, 0, Plan(p.X, p.Z, r.TutBoxX, r.TutBoxZ) > 3.5f);
                    return i.WithUse(Plan(p.X, p.Z, r.TutBoxX, r.TutBoxZ) < 6f);
                }
                default: return PilotInput.Make(0, 0, p.X + 40f, ex, p.Z, 0);
            }
        }

        static Enemy Nearest(Raid r, byte tut, Mech p)
        {
            Enemy best = null; float bd = float.MaxValue;
            foreach (var e in r.Enemies) if (e.Alive && e.Tut == tut) { float d = Plan(p.X, p.Z, e.X, e.Z); if (d < bd) { bd = d; best = e; } }
            return best;
        }

        static PilotInput Walk(Mech p, float gx, float gz, float ax, float ay, float az, byte b, bool go = true)
        {
            float dx = gx - p.X, dz = gz - p.Z, l = (float)Math.Sqrt(dx * dx + dz * dz);
            return PilotInput.Make(go && l > 0.5f ? dx / l : 0f, go && l > 0.5f ? dz / l : 0f, ax, ay, az, b);
        }

        static float Plan(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
    }

    // GDD-D213 (S6 First Light tutorial): First Light's beats before the waves, solo only. Each beat ends only on its own input and in order; HEAVY
    // passes only on a Good or Perfect heavy hit; the hint ladder steps at 15, 30 and 45 s; the junction box is no relay; while the beats run no
    // wave is called, the Crackdown clock stands still (noise counts), no patrol lands and the band-2 vault stays sealed; SKIP TRAINING clears the
    // units unpaid. Engine-free, one rule per test.
    public class HardlightTutorialTests
    {
        const int Hz = 60;

        static Raid Tut(int seed = 77, Loadout l = null)
        {
            var r = new Raid(RaidSpec.FirstLightTraining(1), seed, 1, true, HlTune.Seed, null, l != null ? new[] { l } : null);
            r.Dev.God = true;
            return r;
        }

        static List<HlEvent> Run(Raid r, float secs, Func<Raid, PilotInput> pilot = null)
        {
            var seen = new List<HlEvent>(); var inp = new PilotInput[1];
            int n = (int)Math.Round(secs * Hz);
            for (int t = 0; t < n && r.State == RaidState.Playing; t++)
            {
                inp[0] = pilot != null ? pilot(r) : default;
                r.Step(inp);
                seen.AddRange(r.Events); r.Events.Clear();
            }
            return seen;
        }

        static void Step(Raid r, PilotInput i) { r.Step(new[] { i }); r.Events.Clear(); }
        static PilotInput Press(Raid r, byte b) { var p = r.Mechs[0]; return PilotInput.Make(0, 0, p.X + 40, p.Y + 4, p.Z, b); }
        static Raid At(TutStep s, int seed = 77, Loadout l = null) { var r = Tut(seed, l); Step(r, default); r.DevTutorialBeat((int)s); r.Events.Clear(); return r; }
        static List<Enemy> Units(Raid r, byte tut) { var l = new List<Enemy>(); foreach (var e in r.Enemies) if (e.Alive && e.Tut == tut) l.Add(e); return l; }
        static Enemy Walker(Raid r) { foreach (var e in r.Enemies) if (e.Alive && e.Id == r.TutWalkerId) return e; return null; }
        static int Count(List<HlEvent> ev, HlEv t, int a = -1, int b = -1) { int n = 0; foreach (var e in ev) if (e.Type == t && (a < 0 || e.A == a) && (b < 0 || e.B == b)) n++; return n; }
        static void Land(Raid r) { for (int i = 0; i < 6 * Hz && (Units(r, 1).Exists(e => e.Dropping) || Units(r, 2).Exists(e => e.Dropping)); i++) Step(r, default); }

        // ---- who trains

        [Test] public void APlainLiberation_NeverTrains()
        {
            var r = new Raid(RaidSpec.Liberation(1), 77, 1); r.Dev.God = true;
            Run(r, 5f);
            Assert.IsFalse(r.TutOn); Assert.AreEqual(TutStep.Off, r.TutStage);
            foreach (var e in r.Enemies) Assert.AreEqual(0, e.Tut);
        }

        [Test] public void Coop_NeverTrains_EvenWithTheFlag()
        {
            var r = new Raid(RaidSpec.FirstLightTraining(1), 77, 2); r.Dev.God = true;
            Run(r, 2f);
            Assert.IsFalse(r.TutOn); Assert.AreEqual(TutStep.Off, r.TutStage);
        }

        [Test] public void TheFlag_StaysOffTheWire()
        {
            var w = RaidSpec.FirstLightTraining(1).WireBytes();
            var back = RaidSpec.FromWire(1, w[0], w[1], w[2], w[3]);
            Assert.IsFalse(back.Tutorial);
        }

        [Test] public void TheFirstTick_StartsMove()
        {
            var r = Tut(); var ev = Run(r, 1f / Hz);
            Assert.AreEqual(TutStep.Move, r.TutStage);
            Assert.AreEqual(1, Count(ev, HlEv.TutBeat, (int)TutStep.Move, 0));
        }

        [Test] public void TheUndercity_HasTheTrainingMarks()
        {
            var r = Tut();
            Assert.IsTrue(r.HasTutMarks);
            Assert.Less(Math.Abs(Math.Sqrt((r.TutMoveX - r.Mechs[0].X) * (r.TutMoveX - r.Mechs[0].X) + (r.TutMoveZ - r.Mechs[0].Z) * (r.TutMoveZ - r.Mechs[0].Z)) - 25f), 2f, "the move mark about 25 m out");
        }

        // ---- each beat ends only on its input, in order

        [Test] public void Move_EndsOnlyAtTheMark()
        {
            var r = Tut(); Run(r, 20f);
            Assert.AreEqual(TutStep.Move, r.TutStage, "standing still never passes");
            r.DevTeleport(r.Mechs[0], r.TutMoveX, r.TutMoveZ); Step(r, default);
            Assert.AreEqual(TutStep.JetDash, r.TutStage);
        }

        [Test] public void JetAndDash_NeedsBoth_ATickEach()
        {
            var r = At(TutStep.JetDash);
            var ev = new List<HlEvent>();
            r.Step(new[] { Press(r, PilotInput.Jet) }); ev.AddRange(r.Events); r.Events.Clear();
            Assert.IsTrue(r.TutJetDone); Assert.AreEqual(TutStep.JetDash, r.TutStage, "a jet alone does not pass");
            Assert.AreEqual(1, Count(ev, HlEv.TutTick, (int)TutStep.JetDash, 1));
            Run(r, 3f);   // land
            r.Step(new[] { Press(r, PilotInput.Dash) }); r.Events.Clear();
            Assert.IsTrue(r.TutDashDone); Assert.IsFalse(r.TutAirDashDone, "a ground dash is not the air dash");
            Assert.AreEqual(TutStep.JetDash, r.TutStage, "GDD-D279: the air dash is still owed");
            Run(r, 3f);
            r.Step(new[] { Press(r, PilotInput.Jet) }); r.Events.Clear();
            Run(r, 0.15f);
            Assume.That(r.Mechs[0].Grounded, Is.False, "self-test: airborne");
            r.Step(new[] { Press(r, PilotInput.Dash) }); ev.AddRange(r.Events); r.Events.Clear();
            Assert.IsTrue(r.TutAirDashDone); Assert.AreEqual(1, Count(ev, HlEv.TutTick, (int)TutStep.JetDash, 3));
            Assert.AreEqual(TutStep.Shoot, r.TutStage);
        }

        [Test] public void AJetDuringMove_DoesNotCountForJetAndDash()
        {
            var r = Tut(); Step(r, default);
            Step(r, Press(r, PilotInput.Jet)); Run(r, 3f);
            r.DevTeleport(r.Mechs[0], r.TutMoveX, r.TutMoveZ); Step(r, default);
            Assert.AreEqual(TutStep.JetDash, r.TutStage); Assert.IsFalse(r.TutJetDone);
        }

        [Test] public void LegsThatCannotDash_PassJetAndDashAtOnce()
        {
            var l = Loadout.Starter(); l.Fitted[(int)Parts.Get("treads").Slot] = "treads";
            var r = At(TutStep.JetDash, 77, l);
            Step(r, default);
            Assert.AreEqual(TutStep.Shoot, r.TutStage);
        }

        [Test] public void Shoot_DropsTwoDrones_AndEndsWhenBothAreDown()
        {
            var r = At(TutStep.Shoot); Land(r);
            var ds = Units(r, 1); Assert.AreEqual(2, ds.Count);
            r.DevKill(ds[0]); Step(r, default);
            Assert.AreEqual(TutStep.Shoot, r.TutStage); Assert.AreEqual(1, r.TutDronesDown);
            r.DevKill(ds[1]); Step(r, default);
            Assert.AreEqual(TutStep.Heavy, r.TutStage);
        }

        [Test] public void TheBeats_RunInOrder_UnderTheScriptedPilot()
        {
            var r = Tut(); var pilot = new TutorialPilot();
            var seen = new List<int>();
            var ev = Run(r, 240f, x => { if (seen.Count == 0 || seen[seen.Count - 1] != (int)x.TutStage) seen.Add((int)x.TutStage); return pilot.Next(x); });
            if (seen[seen.Count - 1] != (int)r.TutStage) seen.Add((int)r.TutStage);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5, 6 }, seen);
            Assert.AreEqual(1, Count(ev, HlEv.TutDone, 0));
        }

        // ---- HEAVY (GF-1, GF-2, EX-4)

        [Test] public void Heavy_TheWalkerHas80Armour_SoAPerfectKillsIt()
        {
            var r = At(TutStep.Heavy); Land(r);
            var w = Walker(r); Assert.AreEqual(TutTune.WalkerHp, w.MaxHp);
            r.hitEnemy(w, r.Move.PileDmg, 0, HitKind.Heavy, Grade.Perfect);
            Assert.IsFalse(w.Alive, "90 on 80");
        }

        [Test] public void Heavy_PassesOnAGoodHit()
        {
            var r = At(TutStep.Heavy); Land(r);
            var w = Walker(r); r.hitEnemy(w, r.Move.PileDmg, 0, HitKind.Heavy, Grade.Good);
            Assert.IsTrue(w.Alive, "a Good does 45 of 80"); Step(r, default); Assert.AreEqual(TutStep.Box, r.TutStage);
        }

        [Test] public void Heavy_NeverPassesOnAMiss()
        {
            var r = At(TutStep.Heavy); Land(r);
            r.hitEnemy(Walker(r), r.Move.PileDmg, 0, HitKind.Heavy, Grade.Miss); Step(r, default);
            Assert.AreEqual(TutStep.Heavy, r.TutStage); Assert.IsFalse(r.TutHeavyLanded);
        }

        [Test] public void Heavy_AGunKill_DoesNotPass_AndAnotherWalkerDrops()
        {
            var r = At(TutStep.Heavy); Land(r);
            var w = Walker(r); int was = w.Id;
            var ev = new List<HlEvent>();
            while (w.Alive) r.hitEnemy(w, 400f, 0, HitKind.Light, Grade.None);
            r.Step(new PilotInput[1]); ev.AddRange(r.Events); r.Events.Clear();
            Assert.AreEqual(TutStep.Heavy, r.TutStage);
            Assert.AreNotEqual(was, r.TutWalkerId); Assert.IsNotNull(Walker(r));
            Assert.AreEqual(1, Count(ev, HlEv.TutTick, (int)TutStep.Heavy, 2));
        }

        [Test] public void Heavy_AWalkerOverTheLeash_LiftsOffAndAnotherDrops()
        {
            var r = At(TutStep.Heavy); Land(r);
            int was = r.TutWalkerId;
            var w = Walker(r); var m = r.Mechs[0]; w.X = m.X + TutTune.WalkerLeash + 10f; w.Z = m.Z; Step(r, default);   // QA F2: the walker may drop near the pilot, so move it out instead
            Assert.AreNotEqual(was, r.TutWalkerId);
        }

        [Test] public void Heavy_LightGuns_DoAQuarter_UntilAGoodHeavyLands()
        {
            var r = At(TutStep.Heavy); Land(r);
            var w = Walker(r); w.Hp = w.MaxHp = 100000f;
            float before = r.hitEnemy(w, 400f, 0, HitKind.Light, Grade.None);
            r.hitEnemy(w, r.Move.PileDmg, 0, HitKind.Heavy, Grade.Good);
            w.Stag = 0f;   // GDD-D264: a Good heavy now stuns, and a stunned walker takes the stagger bonus; this test reads the tutorial's light multiplier alone
            float after = r.hitEnemy(w, 400f, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(after * TutTune.LightMul, before, 1f);
        }

        [Test] public void Heavy_TheBarStartsFull_AndRefillsInTwoSeconds()
        {
            var r = At(TutStep.Heavy);
            Assert.AreEqual(r.Rules.AtbFill, r.Mechs[0].Atb, 1e-3f, "full at the start");
            r.Mechs[0].Atb = 0f; Run(r, 2f);
            Assert.AreEqual(r.Rules.AtbFill, r.Mechs[0].Atb, 1e-3f, "full again in 2 s");
        }

        [Test] public void Heavy_AMiss_GetsTheCountAndAnotherTry()
        {
            var r = At(TutStep.Heavy); Land(r);
            var hold = Press(r, PilotInput.Heavy);   // held past the ring's close: a Miss
            var ev = Run(r, r.Rules.RingAutoMiss + 0.3f, _ => hold);
            Assert.AreEqual(1, r.TutMisses); Assert.AreEqual(1, Count(ev, HlEv.TutTick, (int)TutStep.Heavy, 0));
            Assert.AreEqual(TutStep.Heavy, r.TutStage);
        }

        [Test] public void Heavy_UnderTheScriptedPilot_APerfectReleasePasses()
        {
            var r = At(TutStep.Heavy); var pilot = new TutorialPilot { Release = Grade.Perfect };
            Run(r, 30f, x => x.TutStage == TutStep.Heavy ? pilot.Next(x) : default);
            Assert.IsTrue(r.TutHeavyLanded); Assert.AreEqual(TutStep.Box, r.TutStage);
        }

        [Test] public void Heavy_TheEase_WidensThePerfectWindowToGood()
        {
            var r = At(TutStep.Heavy);
            Assert.AreEqual(Grade.Good, r.tutGrade(Grade.Good));
            Run(r, TutTune.Hint3 + 0.1f);
            Assert.IsTrue(r.TutEased);
            Assert.AreEqual(Grade.Perfect, r.tutGrade(Grade.Good)); Assert.AreEqual(Grade.Miss, r.tutGrade(Grade.Miss));
        }

        // ---- the hint ladder (GF-3)

        [Test] public void TheHintLadder_StepsAt15_30_And45Seconds()
        {
            var r = Tut(); var ev = Run(r, 46f);
            Assert.AreEqual(TutStep.Move, r.TutStage);
            var at = new List<float>();
            foreach (var e in ev) if (e.Type == HlEv.TutBeat && e.B > 0) at.Add(e.V);
            Assert.AreEqual(3, at.Count);
            Assert.AreEqual(15f, at[0], 0.05f); Assert.AreEqual(30f, at[1], 0.05f); Assert.AreEqual(45f, at[2], 0.05f);
            Assert.IsTrue(r.TutEased);
        }

        [Test] public void TheEase_DoublesTheBoxsReach()
        {
            var r = At(TutStep.Box);
            Assert.AreEqual(TutTune.BoxReach, r.TutBoxReach, 1e-4f);
            Run(r, TutTune.Hint3 + 0.1f);
            Assert.AreEqual(TutTune.BoxReach * TutTune.EaseReach, r.TutBoxReach, 1e-4f);
        }

        // ---- HOLD E: the junction box (EX-2)

        [Test] public void TheBox_IsSplicedByA2Point5SecondHold()
        {
            var r = At(TutStep.Box);
            r.DevTeleport(r.Mechs[0], r.TutBoxX - 3f, r.TutBoxZ);
            var p = r.Mechs[0]; var hold = PilotInput.Make(0, 0, r.TutBoxX, r.TutBoxPointY, r.TutBoxZ, 0).WithUse(true);
            Assert.AreEqual(Raid.HoldBox, r.HoldPick(0, out _));
            var ev = Run(r, TutTune.BoxHold - 0.2f, _ => hold);
            Assert.AreEqual(TutStep.Box, r.TutStage);
            ev.AddRange(Run(r, 0.3f, _ => hold));
            Assert.IsTrue(r.TutBoxSpliced); Assert.AreEqual(TutStep.Done, r.TutStage);
            Assert.AreEqual(1, Count(ev, HlEv.TutDone, 0));
        }

        [Test] public void TheBox_KeepsItsProgress_OnALetGo()
        {
            var r = At(TutStep.Box);
            r.DevTeleport(r.Mechs[0], r.TutBoxX - 3f, r.TutBoxZ);
            var hold = PilotInput.Make(0, 0, r.TutBoxX, r.TutBoxPointY, r.TutBoxZ, 0).WithUse(true);
            Run(r, 1f, _ => hold); int kept = r.TutBoxTicks;
            Run(r, 1f);
            Assert.AreEqual(kept, r.TutBoxTicks); Assert.Greater(kept, 0);
        }

        [Test] public void TheBox_PostsNoGuard_RaisesNoAlert_AddsNoNoise_AndIsNoRelay()
        {
            var r = At(TutStep.Box);
            r.DevTeleport(r.Mechs[0], r.TutBoxX - 3f, r.TutBoxZ);
            int pts = r.CrackdownPts, garr = r.Garrisons.Count, enemies = r.Enemies.Count;
            var hold = PilotInput.Make(0, 0, r.TutBoxX, r.TutBoxPointY, r.TutBoxZ, 0).WithUse(true);
            var ev = Run(r, TutTune.BoxHold + 0.2f, _ => hold);
            Assert.IsTrue(r.TutBoxSpliced);
            Assert.AreEqual(0, r.RelaysPlaced); Assert.AreEqual(0, r.RelaysSpliced);
            Assert.AreEqual(garr, r.Garrisons.Count, "no guard site");
            Assert.AreEqual(enemies, r.Enemies.Count, "no response");
            Assert.AreEqual(0, Count(ev, HlEv.SiteAlert)); Assert.AreEqual(pts, r.CrackdownPts, "no noise");
        }

        [Test] public void TheBox_IsNoHoldTarget_BeforeItsBeat()
        {
            var r = At(TutStep.Heavy);
            r.DevTeleport(r.Mechs[0], r.TutBoxX - 3f, r.TutBoxZ);
            Assert.AreNotEqual(Raid.HoldBox, r.HoldPick(0, out _));
        }

        // ---- while the beats run (EX-3)

        [Test] public void WhileTheBeatsRun_NoWaveIsCalled_EvenInTheZone()
        {
            var r = Tut(); Step(r, default);
            r.DevTeleport(r.Mechs[0], r.LibX, r.LibZ, r.LibY);
            Run(r, LibTune.StartAfter + 5f);
            Assert.IsFalse(r.LibStarted); Assert.AreEqual(0, r.Wave);
        }

        [Test] public void AfterTheBeats_Wave1IsCalled20SecondsLater()
        {
            var r = Tut(); Run(r, 30f); r.SkipTutorial(); r.DevFlClearHunt();   // kr0 2026-12-02: the hunt comes between the beats and the waves
            Run(r, LibTune.StartAfter - 0.5f);
            Assert.IsFalse(r.LibStarted, "not before 20 s");
            Run(r, 1f);
            Assert.IsTrue(r.LibStarted);
        }

        [Test] public void AfterTheBeats_AZoneEntry_CallsWave1()
        {
            var r = Tut(); Run(r, 1f); r.SkipTutorial(); r.DevFlClearHunt();
            r.DevTeleport(r.Mechs[0], r.LibX, r.LibZ, r.LibY); Step(r, default);
            Assert.IsTrue(r.LibStarted);
        }

        [Test] public void WhileTheBeatsRun_TheCrackdownClockStandsStill()
        {
            var r = Tut(); Step(r, default); int pts = r.CrackdownPts;
            Run(r, 10f);
            Assert.AreEqual(pts, r.CrackdownPts);
        }

        [Test] public void WhileTheBeatsRun_NoiseStillCounts()
        {
            var r = At(TutStep.Shoot); Land(r); int pts = r.CrackdownPts;
            var pilot = new TutorialPilot();
            Run(r, 40f, x => x.TutDronesDown == 0 ? pilot.Next(x) : default);
            Assert.Greater(r.TutDronesDown, 0, "a drone went down");
            Assert.GreaterOrEqual(r.CrackdownPts, pts + HlTune.CrackKillDrone);
        }

        [Test] public void WhileTheBeatsRun_NoPatrolLands()
        {
            var r = Tut(); Step(r, default); r.DevCrackdown(HlTune.CrackMax / 2);
            Run(r, 40f);
            foreach (var e in r.Enemies) Assert.IsFalse(e.Crack, "a patrol landed");
        }

        [Test] public void WhileTheBeatsRun_TheBand2VaultStaysSealed()
        {
            var r = Tut(); Step(r, default);
            int band2 = -1; for (int i = 0; i < r.Vaults.Count; i++) if (r.Vaults[i].Band == LibTune.VaultBand) band2 = i;
            if (band2 < 0) Assert.Inconclusive("no band-2 vault on this map");
            Assert.IsTrue(r.VaultShut(band2));
            r.SkipTutorial();
            Assert.IsFalse(r.VaultShut(band2));
        }

        [Test] public void TrainingUnits_DealReducedDamage()
        {
            var r = At(TutStep.Shoot); Land(r);
            float normal = LevelScale.Dmg(r.Rules, r.LevelNo);
            foreach (var d in Units(r, 1)) Assert.AreEqual(normal * TutTune.DmgMul * TutTune.DroneDmgMul, d.DmgMul, 1e-4f);
        }

        [Test] public void Training_NeverTakesThePilotUnderTheArmourFloor()
        {
            // QA 2026-12-06 (F1): a fresh pilot left SHOOT at 9 armour; a hit during the beats stops at TutTune.ArmorFloor of max
            var r = At(TutStep.Shoot); Land(r); r.Dev.God = false;
            var m = r.Mechs[0];
            r.hitMech(m, m.MaxArmor * 5f, 0, m.X, m.Y, m.Z);
            Assert.IsFalse(m.Dead);
            Assert.AreEqual(m.MaxArmor * TutTune.ArmorFloor, m.Armor, 1e-3f);
            r.SkipTutorial();
            r.hitMech(m, m.MaxArmor * 5f, 0, m.X, m.Y, m.Z);
            Assert.IsTrue(m.Dead, "past the beats a hit counts in full");
        }

        [Test] public void Heavy_AFarPilot_GetsTheWalkerNearby()
        {
            // QA 2026-12-06 (F2): a pilot who kited the drones 78 m off waited ~35 s for the walker; past WalkerNear it drops WalkerDrop from the pilot
            var r = At(TutStep.Shoot);
            r.DevTeleport(r.Mechs[0], r.TutWalkerX - 70f, r.TutWalkerZ); Step(r, default);
            r.DevTutorialBeat((int)TutStep.Heavy); r.Events.Clear();
            var w = Walker(r); var m = r.Mechs[0];
            Assert.IsNotNull(w);
            float d = (float)Math.Sqrt((w.X - m.X) * (w.X - m.X) + (w.Z - m.Z) * (w.Z - m.Z));
            Assert.Less(d, TutTune.WalkerNear, "the walker drops near a far pilot, not at its far mark");
        }

        [Test] public void Heavy_TheCalmWalker_StandsInTheRing_NotOnTheMech()
        {
            // QA 2026-12-06 (F2): the training walker ended 4 m from the mech and hid it; it stops at TutTune.WalkerStand
            var r = At(TutStep.Heavy); Land(r);
            float min = float.MaxValue;
            for (int i = 0; i < 25 * Hz; i++)
            {
                Step(r, default);
                var w = Walker(r); var m = r.Mechs[0]; if (w == null) continue;
                min = Math.Min(min, (float)Math.Sqrt((w.X - m.X) * (w.X - m.X) + (w.Z - m.Z) * (w.Z - m.Z)));
            }
            Assert.Greater(min, TutTune.WalkerStand - 1f);
            Assert.Less(min, TutTune.RingR, "close enough that a heavy from where the pilot stands reaches it");
        }

        [Test] public void TrainingUnits_AreNoWaveUnits_AndNeverContest()
        {
            var r = At(TutStep.Heavy); Land(r);
            var w = Walker(r);
            Assert.IsFalse(Raid.isWaveUnit(w));
            r.DevTeleport(r.Mechs[0], r.LibX + 5f, r.LibZ, r.LibY); w.X = r.LibX; w.Z = r.LibZ; w.Y = r.LibY;
            Assert.IsFalse(r.LibContests(w));
        }

        [Test] public void TheCameras_ShowOnlyOnceTheNetsightLookIsOver()
        {
            var r = Tut(); Step(r, default);
            Assert.IsFalse(r.LibCamsShown);
            r.SkipTutorial(); Step(r, default);
            Assert.IsFalse(r.LibCamsShown, "kr0 2026-12-02: not in Scout either");
            RevealCams(r);
            Assert.IsTrue(r.LibCamsShown);
        }

        // ---- SKIP TRAINING

        [Test] public void Skip_LeavesNoUnits_AndPaysNothing()
        {
            var r = At(TutStep.Shoot); Land(r); int scrap = r.Mechs[0].Scrap;
            var ev = new List<HlEvent>();
            r.SkipTutorial(); ev.AddRange(r.Events); r.Events.Clear(); Run(r, 0.5f);
            Assert.AreEqual(0, Units(r, 1).Count + Units(r, 2).Count);
            Assert.AreEqual(scrap, r.Mechs[0].Scrap);
            Assert.IsTrue(r.TutFinished); Assert.IsTrue(r.TutSkipped);
            Assert.AreEqual(1, Count(ev, HlEv.TutDone, 1));
        }

        // ---- determinism

        [Test] public void TwoTrainingRuns_HashAlike()
        {
            ulong Play() { var r = new Raid(RaidSpec.FirstLightTraining(1), 77, 1); var pilot = new TutorialPilot(); Run(r, 90f, pilot.Next); return r.StateHash(); }
            Assert.AreEqual(Play(), Play());
        }

        [Test] public void TheTrainingFlag_MovesTheHash()
        {
            var a = new Raid(RaidSpec.Liberation(1), 77, 1); var b = new Raid(RaidSpec.FirstLightTraining(1), 77, 1);
            Assert.AreNotEqual(a.StateHash(), b.StateHash());
        }

        // ---- the review fix pass (review M1, M2, minors 1 to 4)

        static Loadout Fit(string id) { var l = Loadout.Starter(); l.Fitted[(int)Parts.Get(id).Slot] = id; return l; }

        [Test] public void Heavy_WalkersDownedBeforeThePass_PayNothing()
        {
            var r = At(TutStep.Heavy); r.BwFlat = true; Land(r);   // GDD-D267: no refill over time
            int kills = r.Mechs[0].Kills; float bw = r.Mechs[0].Bw.Value;
            for (int k = 0; k < 3; k++)
            {
                var w = Walker(r); Assert.IsNotNull(w, "walker " + k);
                while (w.Alive) r.hitEnemy(w, 400f, 0, HitKind.Light, Grade.None);
                Step(r, default); Land(r);
            }
            Assert.AreEqual(0, r.Scraps.Count, "no scrap cube dropped");
            Assert.AreEqual(kills, r.Mechs[0].Kills); Assert.AreEqual(bw, r.Mechs[0].Bw.Value, 1e-4f);
            Assert.AreEqual(TutStep.Heavy, r.TutStage, "still no softlock: another walker stands");
            Assert.IsNotNull(Walker(r));
        }

        [Test] public void Heavy_TheWalkerDownedByThePassingHit_Pays()
        {
            var r = At(TutStep.Heavy); Land(r);
            r.hitEnemy(Walker(r), r.Move.PileDmg, 0, HitKind.Heavy, Grade.Perfect);
            Assert.Greater(r.Scraps.Count, 0);
        }

        [Test] public void Heavy_ThePlasmaCutter_PassesOnABeamHit()
        {
            var r = At(TutStep.Heavy, 77, Fit("plasma")); Land(r);
            Assert.IsTrue(r.TutCutter);
            r.tutBeam = true; r.hitEnemy(Walker(r), 10f, 0, HitKind.Light, Grade.None, true); r.tutBeam = false;
            Step(r, default);
            Assert.AreEqual(TutStep.Box, r.TutStage);
        }

        [Test] public void Heavy_TheGun_DoesNotPassWithTheCutter()
        {
            var r = At(TutStep.Heavy, 77, Fit("plasma")); Land(r);
            r.hitEnemy(Walker(r), 10f, 0, HitKind.Light, Grade.None); Step(r, default);
            Assert.AreEqual(TutStep.Heavy, r.TutStage);
        }

        [Test] public void Heavy_IsSkipped_WithNoHeavyFitted()
        {
            var l = Loadout.Starter(); l.Fitted[(int)Slot.ArmL] = null;
            var r = At(TutStep.Heavy, 77, l);
            Assert.AreEqual(TutStep.Box, r.TutStage);
            Assert.AreEqual(0, Units(r, 2).Count, "no walker dropped");
        }

        [Test] public void Heavy_TheTrainingWalker_NeverRamsBeforeThePass()
        {
            var r = At(TutStep.Heavy); Land(r);
            var w = Walker(r); r.DevTeleport(r.Mechs[0], w.X - 10f, w.Z);
            var ev = Run(r, 20f);
            foreach (var e in ev) Assert.IsFalse((e.Type == HlEv.WalkerTell || e.Type == HlEv.WalkerSprint) && e.A == w.Id, "it told a ram or a sprint");
            Assert.AreEqual(EState.Hunt, w.State);
        }

        [Test] public void Box_TheWalkerLeftAfterThePass_LiftsOff()
        {
            var r = At(TutStep.Heavy); Land(r);
            r.hitEnemy(Walker(r), r.Move.PileDmg, 0, HitKind.Heavy, Grade.Good); Step(r, default);
            Assert.AreEqual(TutStep.Box, r.TutStage);
            Assert.AreEqual(0, Units(r, 2).Count);
        }

        [Test] public void Box_IsNeverSplicedFromInsideTheZone()
        {
            var r = At(TutStep.Box); Run(r, TutTune.Hint3 + 0.1f);   // the eased reach (14 m) would reach into the zone
            float dx = r.LibX - r.TutBoxX, dz = r.LibZ - r.TutBoxZ, l = (float)Math.Sqrt(dx * dx + dz * dz);
            float t = l - r.LibR + 1f;   // 1 m inside the ring, on the line to the box
            r.DevTeleport(r.Mechs[0], r.TutBoxX + dx / l * t, r.TutBoxZ + dz / l * t, r.LibY);
            // kr0 2026-12-02: First Light's zone now sits by the drop, so the box (a map mark) is no longer at its edge and the reach may not touch the ring: the rule still holds
            Assert.AreNotEqual(Raid.HoldBox, r.HoldPick(0, out _));
        }

        [Test] public void TheCameras_CannotBeBroken_BeforeTheyShow()
        {
            var r = Tut(); Step(r, default);
            r.DevLibCamBreak();
            Assert.AreEqual(0, r.LibCamsBroken);
            r.SkipTutorial(); Step(r, default); r.DevLibCamBreak(0);
            Assert.AreEqual(0, r.LibCamsBroken, "kr0 2026-12-02: nor in Scout, before Netsight has been looked at");
            RevealCams(r); r.DevLibCamBreak(0);
            Assert.AreEqual(1, r.LibCamsBroken);
        }

        // First Light, after the beats: Scout, Netsight open (the look), Netsight closed (the hunt).
        static void RevealCams(Raid r)
        {
            var m = r.Mechs[0]; var net = PilotInput.Make(0, 0, m.X + 40, m.Y + 4, m.Z, 0).WithVision(true);   // GDD-D267: vision, Trace, leave
            Step(r, net); Step(r, net.WithSlot(HlTune.PingSlot, m.X, m.Y, m.Z)); Step(r, net); Step(r, default); Step(r, default);
        }
    }
}
