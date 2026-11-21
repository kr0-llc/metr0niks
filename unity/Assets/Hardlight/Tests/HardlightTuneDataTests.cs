using System;
using Hardlight.Netplay;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // TDD-D28 completion: MechScale and the four ranges (GunRange, DroneSight, DroneRange, WalkerEngage) are HlMoveTune data, hashed only when
    // the tune is not the default, carried by InputLog and the net Setup message. One rule per test.
    public class HardlightTuneDataTests
    {
        static readonly string[] Fields = { "MechSpeed", "MechScale", "GunRange", "DroneSight", "DroneRange", "WalkerEngage" };

        static HlMoveTune With(Action<HlMoveTune> edit) => HlMoveTune.Default.With(edit);

        static ulong Play(Raid r, int ticks, InputLog log = null)
        {
            var pilot = new HlAutopilot(0); var inp = new PilotInput[1];
            for (int t = 0; t < ticks; t++) { inp[0] = pilot.Next(r); log?.Record(inp); r.Step(inp); r.Events.Clear(); }
            return r.StateHash();
        }

        [Test]
        public void Defaults_EqualTheHlTuneConstants()
        {
            var t = new HlMoveTune();
            Assert.AreEqual(HlTune.MechScale, t.MechScale); Assert.AreEqual(HlTune.GunRange, t.GunRange);
            Assert.AreEqual(HlTune.DroneSight, t.DroneSight); Assert.AreEqual(HlTune.DroneRange, t.DroneRange); Assert.AreEqual(HlTune.WalkerEngage, t.WalkerEngage);
        }

        [Test]
        public void DerivedValues_EqualTheConstantsAtTheDefaultScale_ToTheBit()
        {
            var t = new HlMoveTune();
            Assert.AreEqual(HlTune.MechRadius, t.MechRadius); Assert.AreEqual(HlTune.MechHeight, t.MechHeight); Assert.AreEqual(HlTune.ChestY, t.ChestY);
            Assert.AreEqual(HlTune.EyeHeight, t.EyeHeight); Assert.AreEqual(HlTune.Len, t.Len); Assert.AreEqual(HlTune.OrbHitR, t.OrbHitR);
            Assert.AreEqual(HlTune.OrbHitHalfH, t.OrbHitHalfH); Assert.AreEqual(HlRoster.BossHeight, t.BossHeight);
            Assert.AreEqual(HlTune.PlasmaRange, t.PlasmaRange); Assert.AreEqual(HlTune.RailRange, t.RailRange); Assert.AreEqual(HlTune.WinchRange, t.WinchRange);
            Assert.AreEqual(HlTune.WinchRangePerfect, t.WinchRangePerfect); Assert.AreEqual(HlTune.MortarMin, t.MortarMin); Assert.AreEqual(HlTune.MortarMax, t.MortarMax);
            Assert.AreEqual(HlTune.MortarSplash, t.MortarSplash); Assert.AreEqual(HlTune.VentRadius, t.VentRadius);
        }

        [Test]
        public void DerivedValues_FollowMechScale()
        {
            var t = With(m => m.MechScale = 0.5f);
            Assert.AreEqual(1.2f, t.MechRadius, 1e-5f); Assert.AreEqual(5f, t.MechHeight, 1e-5f); Assert.AreEqual(2.5f, t.ChestY, 1e-5f);
            Assert.AreEqual(3.5f, t.EyeHeight, 1e-5f); Assert.AreEqual(HlTune.LenK * 0.5f, t.Len, 1e-5f);
            Assert.AreEqual(12.5f, t.BossHeight, 1e-4f, "the boss is 2.5 mech heights");
            Assert.AreEqual(8f * t.Len, t.WinchRange, 1e-4f, "item reach follows Len");
        }

        [Test]
        public void ARaidWithAnEquivalentDefaultTune_HashesLikeOneWithNone()
        {
            Assert.IsTrue(new HlMoveTune().IsDefault);
            Assert.AreEqual(Play(new Raid(77, 1), 300), Play(new Raid(77, 1, true, HlTune.Seed, null, null, 1, null, null, new HlMoveTune()), 300));
        }

        [Test]
        public void EachChangedField_ChangesTheRaidHash()
        {
            ulong def = new Raid(77, 1).StateHash();
            foreach (var f in Fields)
            {
                var t = With(m => m.TrySet(f, m.ToArray()[Array.IndexOf(Names(), f)] * 0.8f));
                Assert.IsFalse(t.IsDefault, f);
                Assert.AreNotEqual(def, new Raid(77, 1, true, HlTune.Seed, null, null, 1, null, null, t).StateHash(), f);
            }
        }

        static string[] Names()
        {
            var l = new System.Collections.Generic.List<string>();
            foreach (var f in typeof(HlMoveTune).GetFields()) if (f.FieldType == typeof(float)) l.Add(f.Name);
            l.Sort(StringComparer.Ordinal); return l.ToArray();
        }

        [Test]
        public void IsDefault_FalseAfterAnEdit_TrueAfterReturning()
        {
            var t = With(m => m.MechScale = 0.8f); Assert.IsFalse(t.IsDefault);
            t.MechScale = HlTune.MechScale; Assert.IsTrue(t.IsDefault);
        }

        [Test]
        public void AChangedMechScale_SizesTheMechAndTheBossInTheRaid()
        {
            var r = new Raid(77, 1, true, HlTune.Seed, null, null, 1, null, null, With(m => m.MechScale = 0.5f));
            Assert.AreEqual(5f, r.Move.MechHeight, 1e-5f); Assert.AreEqual(12.5f, r.Nav.BossHeight, 1e-4f, "the nav's boss fit follows the tune");
            var m0 = r.Mechs[0]; Assert.AreEqual(m0.Y + 3.5f, m0.AimY, 1e-4f, "the aim starts at the tune's eye height");
        }

        [Test]
        public void ASmallerMechScale_ShrinksTheBodyThatTheWorldBlocks()
        {
            var big = new Raid(77, 1, false); var small = new Raid(77, 1, false, HlTune.Seed, null, null, 1, null, null, With(m => m.MechScale = 0.4f));
            float x = big.Mechs[0].X, z = big.Mechs[0].Z;
            Assert.AreEqual(big.FloorAt(x, z, big.Move.MechRadius, 40), big.Mechs[0].Y, 0.5f);
            Assert.Less(small.Move.MechRadius, big.Move.MechRadius);
            Assert.Less(small.Move.MechHeight, big.Move.MechHeight);
        }

        [Test]
        public void MechScaleOne_PinsTheFootprintSteps()
        {
            // the footprint is k = round(radius - 0.5) cells: 0.65 is 3x3 (k 1), 1.0 is 5x5 (k 2), 0.4 is 1x1 (k 0)
            Assert.AreEqual(1, (int)Math.Round(new HlMoveTune().MechRadius - 0.5f));
            Assert.AreEqual(2, (int)Math.Round(With(m => m.MechScale = 1f).MechRadius - 0.5f));
            Assert.AreEqual(0, (int)Math.Round(With(m => m.MechScale = 0.4f).MechRadius - 0.5f));
        }

        [Test]
        public void SameSeedTuneAndInputs_GiveTheSameHashTwice_AndViaInputLogReplay()
        {
            var tune = With(m => { m.MechScale = 0.5f; m.GunRange = 120f; m.DroneSight = 40f; });
            var log = new InputLog(77, 1, null, 1, null, tune);
            ulong played = Play(new Raid(77, 1, true, HlTune.Seed, null, null, 1, null, null, tune.With(_ => { })), 400, log);
            Assert.AreEqual(played, Play(new Raid(77, 1, true, HlTune.Seed, null, null, 1, null, null, tune.With(_ => { })), 400), "twice");
            Assert.AreEqual(played, log.Replay().StateHash(), "replay");
            Assert.AreNotEqual(Play(new Raid(77, 1), 400), played, "the tune changed the run");
        }

        [Test]
        public void InputLog_FlagsAChangedTune_AndNotADefaultOne()
        {
            Assert.AreEqual(0, new InputLog(1, 1).Flags);
            Assert.AreEqual(0, new InputLog(1, 1, null, 1, null, new HlMoveTune()).Flags);
            Assert.AreEqual(1, new InputLog(1, 1, null, 1, null, With(m => m.GunRange = 99f)).Flags);
        }

        [Test]
        public void NetSetup_RoundTripsATune_AndAnAbsentTuneIsFlagZero()
        {
            var tune = With(m => { m.MechScale = 0.55f; m.WalkerEngage = 9f; m.PileDmg = 50f; });
            var s = new RaidSetup { Seed = 5, DistrictSeed = HlTune.Seed, Level = 2, Players = 1, Plan = LevelPlan.For(5, 2), Loadouts = new[] { Loadout.Starter() }, Move = tune };
            var s2 = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
            CollectionAssert.AreEqual(tune.ToArray(), s2.Move.ToArray());
            Assert.AreEqual(s.Build().StateHash(), s2.Build().StateHash(), "both machines build the same raid");
            Assert.AreEqual(1, s2.NewLog().Flags);
            s.Move = null;
            Assert.IsNull(new R(new W(MsgKind.Start).Setup(s).Done()).Setup().Move);
        }

        [Test]
        public void NetSetup_RefusesATuneFromAnotherBuild()
        {
            var s = new RaidSetup { Seed = 5, DistrictSeed = HlTune.Seed, Level = 1, Players = 1, Loadouts = new[] { Loadout.Starter() }, Move = With(m => m.GunRange = 99f) };
            var bytes = new W(MsgKind.Start).Setup(s).Done();
            // kind(1) + 4 ints(16) + flag(1), then the 4-byte field-name hash, then the count byte
            var wrongCount = (byte[])bytes.Clone(); wrongCount[22]--;
            StringAssert.Contains("fields", Assert.Throws<System.IO.InvalidDataException>(() => new R(wrongCount).Setup()).Message);
            var wrongNames = (byte[])bytes.Clone(); wrongNames[18] ^= 1;
            StringAssert.Contains("names", Assert.Throws<System.IO.InvalidDataException>(() => new R(wrongNames).Setup()).Message);
        }

        [Test]
        public void AMechSpeedOnlyTune_IsNotTheDefault_AndSurvivesSetupAndTheLog()
        {
            var tune = With(m => m.MechSpeed = 12f);
            Assert.IsFalse(tune.IsDefault);
            var s = new RaidSetup { Seed = 5, DistrictSeed = HlTune.Seed, Level = 1, Players = 1, Loadouts = new[] { Loadout.Starter() }, Move = tune };
            var s2 = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
            Assert.AreEqual(12f, s2.Move.MechSpeed); Assert.AreEqual(12f, s2.Build().MechSpeed);
            Assert.AreEqual(1, new InputLog(5, 1, null, 1, null, tune).Flags);
            var log = new InputLog(77, 1, null, 1, null, tune);
            ulong played = Play(new Raid(77, 1, true, HlTune.Seed, null, null, 1, null, null, tune.With(_ => { })), 300, log);
            Assert.AreEqual(played, log.Replay().StateHash());
            Assert.AreNotEqual(Play(new Raid(77, 1), 300), played);
        }

        [Test]
        public void ProtocolIsEight()
        {
            Assert.AreEqual(29, HlBuild.Protocol);   // 29: GDD-D154 campaign Crackdown (PilotSet meter, Setup start and hold); 3: the tune in Setup; 4: the co-op dev bytes in each input; 5: the crate pool in the loadout; 6: the crew Flag in each input; 7: the Ext byte (Use, GDD-D101); 8: Setup flag bit 2 (GDD-D133); 9: DetMath sim math, fingerprint in the payload (TDD-D36); 10: the Warden fight under the switch, W1; 11: Setup flag bits 1 and 3, the MissionTune and the raid spec (TDD-D37, D41)
        }

        [Test]
        public void TheViewsMechScale_FollowsTheTunesMechHeight()
        {
            Assert.AreEqual(ActorViews.MechScale, ActorViews.ScaleFor(new HlMoveTune()), 1e-6f);
            Assert.AreEqual(HlTune.MechHeight / ActorViews.BreakerHeight, ActorViews.MechScale, 1e-5f);
            Assert.AreEqual(5f / ActorViews.BreakerHeight, ActorViews.ScaleFor(With(m => m.MechScale = 0.5f)), 1e-5f);
        }
    }
}
