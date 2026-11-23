using System.Linq;
using Hardlight.Gen;
using Hardlight.Netplay;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D143: an Uplink spec may carry the Juggernaut plus 3 more snipers in the boss wave and a refill (MissionTune.UplinkSnipers, protocol 19).
    // GDD-D187 (2026-11-23): the Foundry Uplink no longer sets them (its boss is the Warden: HardlightFoundryWardenTests); the tune is kept and
    // tested here on the Foundry Uplink with the Juggernaut and the old D143 numbers (D143()).
    public sealed class HardlightFoundryUplinkTests
    {
        static RaidSpec D143() => OpFlow.FoundryUplink(2).With(s => { s.Boss = BossKind.Juggernaut; s.Tune = MissionTune.Default.With(t => { t.UplinkSnipers = 3; t.UplinkSniperRefill = 20f; }); });
        static Raid Make(RaidSpec spec) => new Raid(spec, 4242, 1, true, HlTune.Seed);
        static int Snipers(Raid r) => r.Queue.Count(q => q == 3);
        static int Bosses(Raid r) => r.Queue.Count(q => q == 6);

        [Test] public void TheOp2UplinkSpec_NoLongerCarriesTheD143Snipers()
        {
            var t = OpFlow.SpecFor(new OpStamp { OpId = 2, Step = 4, Kind = StepKind.Uplink, Alert = 2 }).Tune;
            Assert.AreEqual(0, t.UplinkSnipers); Assert.AreEqual(0f, t.UplinkSniperRefill); Assert.IsTrue(t.IsDefault, "GDD-D187: the default tune");
        }

        [Test] public void TheBossWaveQueue_HoldsTheTableSnipersPlusThree_AndOneBossSlot()
        {
            var plain = Make(D143().With(s => s.Tune = MissionTune.Default));
            var foundry = Make(D143());
            plain.DevJumpWave(plain.Rules.Waves.Length); foundry.DevJumpWave(foundry.Rules.Waves.Length);
            Assert.AreEqual(Snipers(plain) + 3, Snipers(foundry));
            Assert.AreEqual(1, Bosses(foundry)); Assert.AreEqual(Bosses(plain), Bosses(foundry));
        }

        [Test] public void AnEarlierWave_GetsNoExtraSnipers()
        {
            var plain = Make(D143().With(s => s.Tune = MissionTune.Default));
            var foundry = Make(D143());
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
            var r = Make(D143());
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
            var r = Make(D143());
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

        // ---- GDD-D143, kr0 2026-11-20: "snipers keep coming until the boss dies. Start with 4."

        static int LiveSnipers(Raid r) => r.Enemies.Count(e => e.Alive && e.Kind == EnemyKind.Sniper);
        static bool BossAlive(Raid r) => r.Enemies.Any(e => e.Alive && e.Kind == EnemyKind.Boss);
        // The boss wave with a boss on the field: wave 5's boss and its snipers, run until the boss is down and the snipers are in.
        static Raid BossWave(RaidSpec spec)
        {
            var r = Make(spec);
            foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e9f;
            r.DevJumpWave(r.Rules.Waves.Length);
            for (int t = 0; t < 60 * 180 && !(BossAlive(r) && r.Queue.Count == 0); t++) r.Step(null);   // the boss is down and the wave's own snipers have dropped
            return r;
        }

        [Test] public void TheD143Spec_StartsWithFourSnipersAndRefillsEveryTwentySeconds()
        {
            var t = D143().Tune;
            Assert.AreEqual(3, t.UplinkSnipers, "the table's 1 plus 3 more: 4 in all at alert 2"); Assert.AreEqual(20f, t.UplinkSniperRefill); Assert.AreEqual(4, t.UplinkSniperCap);
            var plain = Make(D143().With(x => x.Tune = MissionTune.Default)); plain.DevJumpWave(plain.Rules.Waves.Length);
            var r = Make(D143()); r.DevJumpWave(r.Rules.Waves.Length);
            Assert.AreEqual(4, Snipers(r), "four snipers queued"); Assert.AreEqual(Snipers(plain) + 3, Snipers(r));
        }

        [Test] public void WhileTheBossLives_ADeadSniperIsReplacedAfterTheDelay_AndTheCapHolds()
        {
            var r = BossWave(D143());
            Assert.IsTrue(BossAlive(r), "the Juggernaut is down");
            for (int t = 0; t < 60 * 30; t++) { r.Step(null); Assert.LessOrEqual(LiveSnipers(r), 4, "never more than the cap, tick " + t); }
            int before = LiveSnipers(r);
            Assert.Greater(before, 0, "snipers are up");
            var victim = r.Enemies.First(e => e.Alive && e.Kind == EnemyKind.Sniper); victim.Hp = 0; victim.Alive = false; r.Enemies.Remove(victim);
            int n = LiveSnipers(r); Assert.AreEqual(before - 1, n);
            for (int t = 0; t < 60 * 18; t++) { r.Step(null); if (!BossAlive(r)) Assert.Inconclusive("the boss died early"); }
            Assert.LessOrEqual(LiveSnipers(r), n, "no replacement inside the 20 s delay");
            int spawned = 0; for (int t = 0; t < 60 * 6; t++) { r.Events.Clear(); r.Step(null); spawned += r.Events.Count(e => e.Type == HlEv.EnemySpawn); }
            Assert.Greater(spawned, 0, "the replacement drops in after the delay");
        }

        [Test] public void NoSniperIsAddedOnceTheBossIsDead()
        {
            var r = BossWave(D143());
            Assert.IsTrue(BossAlive(r));
            foreach (var e in r.Enemies.Where(q => q.Alive && q.Kind == EnemyKind.Boss).ToList()) { e.Hp = 0; e.Alive = false; r.Enemies.Remove(e); }
            foreach (var e in r.Enemies.Where(q => q.Alive && q.Kind == EnemyKind.Sniper).ToList()) { e.Hp = 0; e.Alive = false; r.Enemies.Remove(e); }
            Assert.AreEqual(0, LiveSnipers(r));
            int spawned = 0;
            for (int t = 0; t < 60 * 60; t++) { r.Events.Clear(); r.Step(null); spawned += r.Events.Count(e => e.Type == HlEv.EnemySpawn && r.Enemies.Any(q => q.Id == e.A && q.Kind == EnemyKind.Sniper)); }
            Assert.AreEqual(0, spawned, "a minute after the boss died: no sniper came");
        }

        [Test] public void TheRefillIsOffByDefault_AndForTheUndercityUplink()
        {
            Assert.AreEqual(0f, MissionTune.Default.UplinkSniperRefill);
            var a = Make(RaidSpec.Uplink(2)); var b = Make(RaidSpec.Uplink(2).With(s => s.Tune = MissionTune.Default.With(t => t.UplinkSniperCap = 4)));
            for (int t = 0; t < 600; t++) { a.Step(null); b.Step(null); }
            Assert.AreEqual(a.StateHash(), b.StateHash(), "the cap alone changes nothing");
            var r = BossWave(RaidSpec.Uplink(2).With(s => s.Tune = MissionTune.Default.With(t => t.UplinkSnipers = 3)));   // no refill set
            foreach (var e in r.Enemies.Where(q => q.Alive && q.Kind == EnemyKind.Sniper).ToList()) { e.Hp = 0; e.Alive = false; r.Enemies.Remove(e); }
            int spawned = 0; for (int t = 0; t < 60 * 40; t++) { r.Events.Clear(); r.Step(null); spawned += r.Events.Count(e => e.Type == HlEv.EnemySpawn && r.Enemies.Any(q => q.Id == e.A && q.Kind == EnemyKind.Sniper)); }
            Assert.AreEqual(0, spawned, "no refill without UplinkSniperRefill");
        }

        [Test] public void TheTuneRidesTheSetupWire()
        {
            var spec = D143();
            var s = new RaidSetup { Seed = 9, DistrictSeed = 4, Level = 2, Players = 1, Plan = LevelPlan.For(9, 2), Loadouts = new[] { Loadout.Starter() }, Spec = spec };
            var back = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
            Assert.AreEqual(3, back.BuildSpec.Tune.UplinkSnipers); Assert.AreEqual(20f, back.BuildSpec.Tune.UplinkSniperRefill);
            Assert.AreEqual(Make(s.BuildSpec).StateHash(), Make(back.BuildSpec).StateHash());
        }
    }
}
