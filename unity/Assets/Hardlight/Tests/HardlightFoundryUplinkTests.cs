using System.Linq;
using Hardlight.Gen;
using Hardlight.Netplay;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D143: the Foundry Uplink is the Juggernaut plus 3 more snipers in the boss wave (MissionTune.UplinkSnipers, protocol 19).
    public sealed class HardlightFoundryUplinkTests
    {
        static OpStamp Op2Uplink() { var d = Ops.Get(2); return new OpStamp { OpId = 2, Step = 4, Kind = StepKind.Uplink, Alert = d.Alert }; }
        static Raid Make(RaidSpec spec) => new Raid(spec, 4242, 1, true, HlTune.Seed);
        static int Snipers(Raid r) => r.Queue.Count(q => q == 3);
        static int Bosses(Raid r) => r.Queue.Count(q => q == 6);

        [Test] public void TheOp2UplinkSpec_CarriesThreeSnipers()
        {
            Assert.AreEqual(3, OpFlow.FoundryUplinkSnipers);
            Assert.AreEqual(OpFlow.FoundryUplinkSnipers, OpFlow.SpecFor(Op2Uplink()).Tune.UplinkSnipers);
        }

        [Test] public void TheBossWaveQueue_HoldsTheTableSnipersPlusThree_AndOneBossSlot()
        {
            var plain = Make(OpFlow.SpecFor(Op2Uplink()).With(s => s.Tune = MissionTune.Default));
            var foundry = Make(OpFlow.SpecFor(Op2Uplink()));
            plain.DevJumpWave(plain.Rules.Waves.Length); foundry.DevJumpWave(foundry.Rules.Waves.Length);
            Assert.AreEqual(Snipers(plain) + 3, Snipers(foundry));
            Assert.AreEqual(1, Bosses(foundry)); Assert.AreEqual(Bosses(plain), Bosses(foundry));
        }

        [Test] public void AnEarlierWave_GetsNoExtraSnipers()
        {
            var plain = Make(OpFlow.SpecFor(Op2Uplink()).With(s => s.Tune = MissionTune.Default));
            var foundry = Make(OpFlow.SpecFor(Op2Uplink()));
            for (int n = 1; n < foundry.Rules.Waves.Length; n++) { plain.DevJumpWave(n); foundry.DevJumpWave(n); Assert.AreEqual(Snipers(plain), Snipers(foundry), "wave " + n); }
        }

        [Test] public void TheUndercityUplink_QueuesNoExtra_EvenWithTheTuneSet()
        {
            var a = Make(RaidSpec.Uplink(2)); var b = Make(RaidSpec.Uplink(2).With(s => s.Tune = MissionTune.Default.With(t => t.UplinkSnipers = 3)));
            a.DevJumpWave(a.Rules.Waves.Length); b.DevJumpWave(b.Rules.Waves.Length);
            Assert.AreEqual(Snipers(a) + 3, Snipers(b), "the tune is the switch: it applies to any Uplink raid that sets it");
            var c = Make(RaidSpec.Uplink(2)); c.DevJumpWave(c.Rules.Waves.Length);
            Assert.AreEqual(Snipers(a), Snipers(c), "default tune: the table's own count");
        }

        [Test] public void AZeroTune_HashesAsTheDefault_AtTick600()
        {
            var a = Make(RaidSpec.Uplink(2));
            var b = Make(RaidSpec.Uplink(2).With(s => s.Tune = MissionTune.Default.With(t => t.UplinkSnipers = 0)));
            for (int t = 0; t < 600; t++) { a.Step(null); b.Step(null); }
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }

        [Test] public void NinetySecondsOfTheBossWave_NeverHasTwoSniperShotsOnOneTick()
        {
            var r = Make(OpFlow.SpecFor(Op2Uplink()));
            foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e9f;
            r.DevJumpWave(r.Rules.Waves.Length);
            int shots = 0;
            for (int t = 0; t < 60 * 90; t++)
            {
                r.Events.Clear(); r.Step(null);
                int n = r.Events.Count(e => e.Type == HlEv.SniperShot); shots += n;
                Assert.LessOrEqual(n, 1, "tick " + t);
            }
            Assert.Greater(shots, 0, "the snipers do fire");
        }

        [Test] public void TheBossWaveSnipers_NeverShareAPerch_WhileFreeOnesRemain()
        {
            var r = Make(OpFlow.SpecFor(Op2Uplink()));
            foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e9f;
            r.DevJumpWave(r.Rules.Waves.Length);
            int most = 0;
            for (int t = 0; t < 60 * 60; t++)
            {
                r.Step(null);
                var chunks = r.Enemies.Where(e => e.Alive && e.Kind == EnemyKind.Sniper && e.Perch >= 0 && e.Y >= 6f && !e.Dropping).Select(e => e.Perch).ToList();
                most = System.Math.Max(most, chunks.Count);
                Assert.AreEqual(chunks.Count, chunks.Distinct().Count(), "two snipers on one roof at tick " + t + ": " + string.Join(",", r.Enemies.Where(q => q.Alive && q.Kind == EnemyKind.Sniper).Select(q => q.Perch + "@" + q.X + "," + q.Y + "," + q.Z + " st" + q.State)));
            }
            Assert.GreaterOrEqual(most, 2, "more than one sniper took a perch");
        }

        [Test] public void TheTuneRidesTheSetupWire()
        {
            var spec = OpFlow.SpecFor(Op2Uplink());
            var s = new RaidSetup { Seed = 9, DistrictSeed = 4, Level = 2, Players = 1, Plan = LevelPlan.For(9, 2), Loadouts = new[] { Loadout.Starter() }, Spec = spec };
            var back = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
            Assert.AreEqual(3, back.BuildSpec.Tune.UplinkSnipers);
            Assert.AreEqual(Make(s.BuildSpec).StateHash(), Make(back.BuildSpec).StateHash());
        }
    }
}
