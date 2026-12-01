using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // kr0 2026-12-01 (5116769f, a player on the 2026-11-28 web build: "the Juggernaut ran out of health and another one appeared"): an Uplink
    // raid's boss stage lands exactly one boss, and none lands after it dies. A guard while the report waits on a repro on main.
    public class HardlightBossOnceTests
    {
        const int Hz = BossStage.Hz;

        static int Bosses(Raid r) { int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Boss) n++; return n; }
        static int BossSpawns(List<HlEvent> ev) { int n = 0; foreach (var e in ev) if (e.Type == HlEv.EnemySpawn && e.B == (int)EnemyKind.Boss) n++; return n; }

        [Test]
        public void TheUplinkBossStage_LandsOneBoss_AndNoneAfterItDies()
        {
            var ev = new List<HlEvent>();
            var r = BossStage.Activate(BossStage.AtApproach(), ev);
            Enemy b = null;
            for (int t = 0; t < 30 * Hz && ((b = BossStage.Boss(r)) == null || b.Dropping); t++) { r.Step(BossStage.Frame(r)); ev.AddRange(r.Events); r.Events.Clear(); }
            Assert.IsNotNull(b, "the boss landed"); Assert.IsFalse(b.Dropping);
            Assert.AreEqual(1, Bosses(r), "one boss alive"); Assert.AreEqual(1, BossSpawns(ev), "one boss spawned");
            r.hitEnemy(b, 1e6f, 0, HitKind.Collapse, Grade.None);
            Assert.IsFalse(b.Alive, "the boss is down");
            ev.Clear();
            for (int t = 0; t < 60 * Hz; t++) { r.Step(BossStage.Frame(r)); ev.AddRange(r.Events); r.Events.Clear(); }
            Assert.AreEqual(0, Bosses(r), "no boss after the kill");
            Assert.AreEqual(0, BossSpawns(ev), "no second boss lands");
            CollectionAssert.DoesNotContain(r.Queue, (byte)6, "no boss queued");
            CollectionAssert.DoesNotContain(r.Held, (byte)6, "no boss held");
        }
    }
}
