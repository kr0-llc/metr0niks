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
        public void Arena_AutopilotWalksTheRouteToTheEnd()
        {
            // L3: the mech runs on HlAutopilot while kr0 drives an enemy; with no enemy about it walks the Route (via the turn) and must not hang on a wall
            var r = ArenaRaid(); var pilot = new HlAutopilot(0); var inp = new PilotInput[1];
            var end = r.Level.Route[r.Level.Route.Length - 1];
            float Left() => (float)System.Math.Sqrt((r.Mechs[0].X - end[0]) * (r.Mechs[0].X - end[0]) + (r.Mechs[0].Z - end[2]) * (r.Mechs[0].Z - end[2]));
            for (int i = 0; i < 60 * 90 && Left() > 12f; i++) { inp[0] = pilot.Next(r); r.Step(inp); }
            Assert.That(Left(), Is.LessThanOrEqualTo(12f), $"the mech stopped {Left():0} m short of the end at {r.Mechs[0].X:0},{r.Mechs[0].Z:0}");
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
        // ---- L2: spawn any unit, the Warden hook, combat start and stop, the frame refit

        static Enemy Landed(Raid r, Enemy e, int maxTicks = 60 * 8)
        {
            for (int i = 0; i < maxTicks && e.Dropping; i++) r.Step(Idle);
            return e;
        }

        [Test]
        public void Spawn_EveryKind_LandsInTheArena()
        {
            foreach (var u in LabSpawner.Units)
            {
                var r = ArenaRaid();
                var sp = new LabSpawner { Count = 1 };
                Assert.That(sp.Spawn(r, u, LabSpawner.Where.Ahead), Is.EqualTo(1), u.ToString());
                Enemy body = null;
                foreach (var e in r.Enemies) if (e.Kind != EnemyKind.Part && e.Host == 0) body = e;
                Assert.That(body, Is.Not.Null, u.ToString());
                Assert.That(body.Kind, Is.EqualTo(LabSpawner.KindOf(u)), u.ToString());
                Assert.That(body.Elite, Is.EqualTo(u == LabUnit.EliteWalker), u.ToString());
                Assert.That(body.W != null, Is.EqualTo(u == LabUnit.Warden), u + ": only the Warden carries Warden state");
                Landed(r, body);
                Assert.That(body.Dropping, Is.False, u + " landed");
                Assert.That(r.District.Grid.InBounds((int)body.X, 1, (int)body.Z), Is.True, u + " is inside the arena");
                if (u == LabUnit.Warden)
                {
                    foreach (var l in body.W.Legs) Assert.That(l, Is.Not.Null, "a leg");
                    foreach (var p in body.W.Plats) Assert.That(p, Is.Not.Null, "a platform");
                    foreach (var x in body.W.Riders) Assert.That(x, Is.Not.Null, "a rider");
                }
                Assert.That(sp.ByUnit[(int)u], Is.EqualTo(1)); Assert.That(sp.HasLast, Is.True);
            }
        }

        [Test]
        public void SpawnWardenAt_MatchesAWaveWarden()
        {
            // wave 5's Warden on the Undercity (the switch on), as HardlightWardenTests.Quick drops it
            var wave = new Raid(HlTune.Seed, 1, true, HlTune.Seed, HlTune.MechSpeed, null, 1, null, RulesProfile.WardenUplink);
            wave.Dev.God = true;
            wave.DevJumpWave(5);
            wave.Queue.RemoveRange(1, wave.Queue.Count - 1);
            Enemy a = null;
            for (int t = 0; t < 14 * 60 && (a == null || a.Dropping); t++) { wave.Step(Idle); a = null; foreach (var e in wave.Enemies) if (e.Alive && e.W != null) a = e; }
            Assert.That(a, Is.Not.Null, "the wave's Warden"); Assert.That(a.Dropping, Is.False);

            var lab = ArenaRaid();
            var m = lab.Mechs[0];
            var b = Landed(lab, lab.SpawnWardenAt(m.X + 60, m.Z + 40));
            Assert.That(b.Dropping, Is.False);
            Assert.That(b.Boss, Is.EqualTo(BossKind.Warden));
            Assert.That(b.R, Is.EqualTo(a.R)); Assert.That(b.H, Is.EqualTo(a.H)); Assert.That(b.MaxHp, Is.EqualTo(a.MaxHp));
            for (int l = 0; l < 4; l++) { Assert.That(b.W.Legs[l].MaxHp, Is.EqualTo(a.W.Legs[l].MaxHp)); Assert.That(b.W.Legs[l].R, Is.EqualTo(a.W.Legs[l].R)); }
            for (int p = 0; p < 2; p++) { Assert.That(b.W.Plats[p].MaxHp, Is.EqualTo(a.W.Plats[p].MaxHp)); Assert.That(b.W.Riders[p].Kind, Is.EqualTo(a.W.Riders[p].Kind)); }
            Assert.That(lab.ChargeBossId, Is.EqualTo(0), "a Lab Warden is never the charge's boss");
        }

        [Test]
        public void Stop_FreezesAndStartResumes()
        {
            var r = ArenaRaid();
            var e = Landed(r, Ahead(r, EnemyKind.Walker, false, 40));
            r.Dev.Freeze = true;                                  // F5 Stop
            float x = e.X, z = e.Z;
            for (int i = 0; i < 120; i++) r.Step(Idle);
            Assert.That(e.X, Is.EqualTo(x)); Assert.That(e.Z, Is.EqualTo(z));
            r.Dev.Freeze = false;                                 // F5 Start
            for (int i = 0; i < 120; i++) r.Step(Idle);
            Assert.That(System.Math.Abs(e.X - x) + System.Math.Abs(e.Z - z), Is.GreaterThan(0.5f), "the walker hunts again");
        }

        [Test]
        public void Frame_RefitKeepsArmourFraction()
        {
            var r = ArenaRaid(); var m = r.Mechs[0];
            m.Armor = m.MaxArmor * 0.5f; float before = m.MaxArmor;
            LabFrame.Refit(r, 0, Slot.Core, "slag");
            Assert.That(m.Loadout.Fitted[(int)Slot.Core], Is.EqualTo("slag"));
            Assert.That(m.MaxArmor, Is.GreaterThan(before), "slag plating adds armour");
            Assert.That(m.Armor / m.MaxArmor, Is.EqualTo(0.5f).Within(1e-4f));
            LabFrame.Refit(r, 0, Slot.ArmR, "rail");
            Assert.That(m.Stats.Gun, Is.EqualTo(GunKind.Rail));
            Assert.That(m.Loadout.Fitted[(int)Slot.Core], Is.EqualTo("slag"), "one slot at a time");
        }

        [Test]
        public void Frame_EverySlotOffersItsPartsAndTheStarterFirst()
        {
            for (int s = 0; s < Parts.SlotCount; s++)
            {
                var o = LabFrame.Options((Slot)s);
                Assert.That(o[0], Is.EqualTo(Parts.Starter[s]), ((Slot)s).ToString());
                foreach (var id in o) if (id != null) Assert.That(Parts.Get(id).Slot, Is.EqualTo((Slot)s));
                int n = 0; foreach (var p in Parts.All) if (p.Slot == (Slot)s) n++;
                Assert.That(o.Count, Is.EqualTo(n + (Parts.Starter[s] == null ? 1 : 0)));
            }
        }
    }
}
