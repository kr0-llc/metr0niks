using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Lab;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.LabTests
{
    // The Lab's Arena as the sim meets it (TDD-D46, Lab redesign L1): a raid runs on it, a sniper perches on a roof, the deck falls,
    // and the wire never carries it. ArenaGen's own shape checks are in Gen/Tests/ArenaGenTests.cs.
    public class LabArenaTests
    {
        static readonly PilotInput[] Idle = new PilotInput[1];

        static Raid ArenaRaid() => new LabSession().Build(HlTune.Seed);

        static Enemy Ahead(Raid r, EnemyKind kind, bool elite, float ahead, float side = 0f)
        {
            var m = r.Mechs[0];
            return r.SpawnAt(kind, elite, m.X + ahead, m.Z + side);   // the mech faces +x at the insertion
        }

        [Test]
        public void Arena_LabSessionOpensInTheArenaWithNoWavesAndGodOn()
        {
            var r = ArenaRaid();
            Assert.That(r.Spec.Profile, Is.EqualTo(ProfileId.Arena));
            Assert.That(r.Level.Profile, Is.EqualTo(ProfileId.Arena));
            Assert.That(r.WavesOn, Is.False);
            Assert.That(r.Dev.God, Is.True);
            for (int i = 0; i < 60 * 10; i++) r.Step(Idle);
            Assert.That(r.Enemies.Count, Is.EqualTo(0), "no wave ever drops in the arena");
        }

        [Test]
        public void Arena_RaidRuns600Ticks()
        {
            var r = ArenaRaid();
            var ins = r.Level.Route[0];
            int n = r.Nav.NodeAt(ins[0] + 6, r.Mechs[0].Y, ins[2]);
            Assert.That(n, Is.GreaterThanOrEqualTo(0)); Assert.That(r.Nav.Alive[n], Is.True, "the nav is alive at the insertion");
            Ahead(r, EnemyKind.Drone, false, 40, -10); Ahead(r, EnemyKind.Walker, false, 40, 0); Ahead(r, EnemyKind.Walker, true, 45, 10);
            Ahead(r, EnemyKind.Sniper, false, 50, -20); Ahead(r, EnemyKind.Tick, false, 30, 20); Ahead(r, EnemyKind.Bulwark, false, 40, 30);
            Ahead(r, EnemyKind.Boss, false, 70, -40);
            var kinds = new HashSet<EnemyKind>(); foreach (var e in r.Enemies) kinds.Add(e.Kind);
            Assert.That(kinds.Count, Is.EqualTo(6));
            for (int i = 0; i < 600; i++) r.Step(Idle);
            Assert.That(r.State, Is.EqualTo(RaidState.Playing));
            Assert.That(r.Mechs[0].Dead, Is.False);
            foreach (var e in r.Enemies) { Assert.That(float.IsNaN(e.X) || float.IsNaN(e.Z), Is.False, e.Kind.ToString()); }
        }

        [Test]
        public void Arena_SniperFindsARoof()
        {
            var r = ArenaRaid();
            var a = ArenaGen.Generate(HlTune.Seed);
            var s = Ahead(r, EnemyKind.Sniper, false, 40);
            bool OnRoof() => s.Perch >= 0 && r.District.Chunks[s.Perch].Kind == ChunkKind.Block && r.District.Chunks[s.Perch].MaxY + 1 >= 10;
            for (int i = 0; i < 60 * 30 && !OnRoof(); i++) r.Step(Idle);   // it lands on the floor (Perch: the ground chunk), then hops up
            Assert.That(s.Alive, Is.True);
            Assert.That(s.Perch, Is.GreaterThanOrEqualTo(0), "the sniper never perched");
            var c = r.District.Chunks[s.Perch];
            Assert.That(c.Kind, Is.EqualTo(ChunkKind.Block));
            Assert.That(c.MaxY + 1, Is.GreaterThanOrEqualTo(10), "a roof, not a prop");
            bool onBuilding = false;
            foreach (var b in a.Buildings) if (b.Contains((int)c.CentreX, (int)c.CentreZ)) onBuilding = true;
            Assert.That(onBuilding, Is.True, "the perch is one of the four buildings");
        }

        [Test]
        public void Arena_DeckFallsUnderABoss()
        {
            var d = new District(HlTune.Seed, null, ProfileId.Arena);
            int spans = d.SpanCount;
            Assert.That(spans, Is.EqualTo(4));
            foreach (var c in new List<Chunk>(d.Chunks)) if (c.Kind == ChunkKind.Pillar && c.State == ChunkState.Standing) d.Break(c);
            for (int i = 0; i < 60 * 10; i++) d.Step(FixedClock.Dt);
            Assert.That(d.SpansFallen, Is.GreaterThan(0), "with its pillars gone the deck comes down");
        }

        [Test]
        public void Arena_PropsAreBreakableChunks()
        {
            var d = new District(HlTune.Seed, null, ProfileId.Arena);
            Assert.That(d.PropChunk.Length, Is.EqualTo(d.Level.Props.Count));
            foreach (int id in d.PropChunk) Assert.That(d.Chunks[id].MaxHp, Is.InRange(1f, HlTune.PropHpMax), "a prop never outlasts one plow");
        }

        [Test]
        public void RaidSpec_ParseRefusesArena()
        {
            Assert.That(RaidSpec.FromWire(1, 0, (byte)ProfileId.Arena, 0, 0), Is.Null, "an arena never comes from the wire or a resume code");
            Assert.That(RaidSpec.FromWire(1, 0, (byte)ProfileId.Undercity, 0, 0), Is.Not.Null);
        }
    }
}
