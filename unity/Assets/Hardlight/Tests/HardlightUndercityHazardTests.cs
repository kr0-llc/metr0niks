using System;
using System.Linq;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D206 slice C (Proposed): the Undercity's crew hazards U1 to U6 (undercity.json ext.hazards) in op 1's First Light Uplink (alert 1).
    // The relay hazards against the real posted guards: the guards are posted by a mech walking near (dev god and freeze, as HardlightRelayTests),
    // then the hazard is tripped and ticked by direct calls (DevTripHazard, updateConvoyHazards), so nothing moves between the ticks. One rule per test.
    public class HardlightUndercityHazardTests
    {
        const int Tell = 72;   // HazTell 1.2 s at 60 Hz
        const byte GodFreeze = DevOps.Set | DevOps.God | DevOps.Freeze;

        static Raid FirstLight(int players = 1) => new Raid(RaidSpec.Uplink(2), HlTune.Seed, players, false);   // alert 2: both post drones (GDD-D226 eases alert 1 to one) and no walker yet

        static void Run(Raid r, int ticks)
        {
            var inp = new PilotInput[r.Mechs.Count]; inp[0] = inp[0].WithDev(GodFreeze, 0, 0);
            for (int t = 0; t < ticks && r.State == RaidState.Playing; t++) r.Step(inp);
        }

        static int IndexOf(Raid r, string name) { for (int i = 0; i < r.Hazards.Count; i++) if (r.Hazards[i].Rec.Name == name) return i; Assert.Fail(name + " not armed"); return -1; }
        static Relay RelayAt(Raid r, float x, float z) => r.Relays.First(g => Math.Abs(g.X - x) < 3f && Math.Abs(g.Z - z) < 3f);

        // The relay's posted drone nearest its post k (RelayTune.PostOff out at index x 1.3 + k x pi).
        static Enemy PostedDrone(Raid r, Relay g, int k)
        {
            float a = g.Index * 1.3f + k * (float)Math.PI, px = g.X + DetMath.Cos(a) * RelayTune.PostOff, pz = g.Z + DetMath.Sin(a) * RelayTune.PostOff;
            return r.Enemies.Where(e => e.Alive && e.Relay && e.RelayOf == g.Index && e.Kind == EnemyKind.Drone && e.RespOf < 0)
                .OrderBy(e => (e.X - px) * (e.X - px) + (e.Z - pz) * (e.Z - pz)).First();
        }

        // Posts relay g's guards: mech 0 stood 40 m off it along the street (inside PostR 60, outside every hazard area), one frozen tick.
        static void Post(Raid r, Relay g, float x, float z)
        {
            r.DevTeleport(r.Mechs[0], x, z); Run(r, 1);
            Assert.IsTrue(g.Posted, "the guards took their posts");
            Assert.AreEqual(RelayTune.Drones, r.Enemies.Count(e => e.Alive && e.Relay && e.RelayOf == g.Index && e.RespOf < 0), "2 drones at alert 2, no walker");
        }

        static void Fire(Raid r, int i)
        {
            Assert.IsTrue(r.DevTripHazard(i, 0));
            for (int t = 0; t < Tell; t++) r.updateConvoyHazards();
            Assert.IsTrue(r.Events.Any(e => e.Type == HlEv.HazardFire && e.A == r.Hazards[i].Rec.Id), "fired after the tell");
        }

        [Test]
        public void TheLiberation_FirstLight_ArmsThemToo()   // kr0 2026-12-01: shootable hazards in the Undercity; a Liberation reads the "uplink" records (MissionOf)
        {
            var r = new Raid(RaidSpec.Liberation(1), HlTune.Seed, 1, false);
            Assert.AreEqual(6, r.Hazards.Count);
            foreach (var h in r.Hazards) Assert.AreEqual(HazardState.Armed, h.State, h.Rec.Name);
        }

        [Test]
        public void FirstLight_LoadsU1ToU6_InTheFilesOrder()
        {
            var r = new Raid(RaidSpec.Uplink(1), HlTune.Seed, 1, false);   // op 1's Uplink raid
            Assert.AreEqual(RaidKind.Uplink, r.Spec.Kind); Assert.AreEqual(1, r.LevelNo);
            CollectionAssert.AreEqual(new[] { "U1", "U2", "U3", "U4", "U5", "U6" }, r.Hazards.Select(h => h.Rec.Name).ToArray());
            CollectionAssert.AreEqual(new[] { HazardKind.Burst, HazardKind.Drop, HazardKind.Live, HazardKind.Burst, HazardKind.Drop, HazardKind.Live }, r.Hazards.Select(h => h.Rec.Kind).ToArray());
            foreach (var h in r.Hazards) Assert.AreEqual(HazardState.Armed, h.State, h.Rec.Name);
        }

        // The relays' drone posts hang on their index: the sim's order is the file's, slum-roof 0, overpass 1, megablocks 2.
        [Test]
        public void TheRelaysIndexAsTheFile_SlumRoofOverpassMegablocks()
        {
            var r = FirstLight();
            Assert.AreEqual(3, r.Relays.Count);
            Assert.AreEqual(0, RelayAt(r, 199, 398).Index); Assert.AreEqual(1, RelayAt(r, 330, 470).Index); Assert.AreEqual(2, RelayAt(r, 450, 300).Index);
        }

        // U4 (a State fuel bowser under the overpass): its burst kills the overpass relay's drone on the north post. The south post stands 19 m
        // off the disc, out of reach by design (a disc that took both posts would cover the relay's own spot).
        [Test]
        public void ATrippedU4_KillsTheOverpassRelaysNorthPostDrone()
        {
            var r = FirstLight(); var g = RelayAt(r, 330, 470);
            Post(r, g, 330f, 430f);
            var north = PostedDrone(r, g, 0); var south = PostedDrone(r, g, 1);
            float hp = south.Hp;
            r.Events.Clear(); Fire(r, IndexOf(r, "U4"));
            Assert.IsFalse(north.Alive, $"the north drone at {north.X:0.0},{north.Y:0.0},{north.Z:0.0} dies in the burst");
            Assert.IsTrue(south.Alive); Assert.AreEqual(hp, south.Hp, "the south post is out of the disc");
            Assert.IsTrue(r.Events.Any(e => e.Type == HlEv.HazardEnd && e.A == r.Hazards[IndexOf(r, "U4")].Rec.Id), "it ends at once");
            Assert.GreaterOrEqual(r.Hazards[IndexOf(r, "U4")].Kills, 1, "the kill counts on the hazard");
        }

        // U5 (a billboard on the megablock's west face): its drop crushes the megablocks relay's drone on the east post.
        [Test]
        public void ATrippedU5_CrushesTheMegablocksRelaysEastPostDrone()
        {
            var r = FirstLight(); var g = RelayAt(r, 450, 300);
            Post(r, g, 450f, 260f);
            var east = PostedDrone(r, g, 1);
            r.Events.Clear(); Fire(r, IndexOf(r, "U5"));
            Assert.IsFalse(east.Alive, $"the east drone at {east.X:0.0},{east.Y:0.0},{east.Z:0.0} is crushed");
        }

        // A First Light raid with the records and no trip hashes as the same raid would without them (nothing hashed until a trip).
        [Test]
        public void UntrippedRecords_HashAsNone()
        {
            var a = FirstLight(); var b = FirstLight();
            b.SetConvoyMap(null);
            Run(a, 30); Run(b, 30);
            Assert.AreEqual(b.StateHash(), a.StateHash());
        }
    }
}
