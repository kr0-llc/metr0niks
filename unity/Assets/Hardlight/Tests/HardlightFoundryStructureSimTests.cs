using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The Foundry structure in the sim (Foundry kit slice 4a; design/city-planning.md section 13): the conveyor bridge is walkable and
    // falls by today's rules. District seed 4242 has a bridge (FoundryStructureTests pins the grid). One rule per test; scripted frames.
    public class HardlightFoundryStructureSimTests
    {
        const int Seed = 4242;
        static readonly HlMoveTune Move = new HlMoveTune();

        static List<int> Cells(District d, ConveyorBridge b)
        {
            var g = d.Grid; var o = new List<int>();
            for (int y = b.Bottom + 1; y <= b.Top; y++)
                for (int z = b.Rect.Z0; z < b.Rect.Z1; z++)
                    for (int x = b.Rect.X0; x < b.Rect.X1; x++) o.Add(g.Index(x, y, z));
            return o;
        }

        // A mech on the bridge's south hall roof, steered north along the bridge (a jet when the far end's sawtooth stops it), reaches the
        // north hall's roof.
        [Test]
        public void AMechSteeredRoofToBridgeToRoof_Arrives()
        {
            var r = new Raid(RaidSpec.Convoy(), 77, 1, false, Seed);
            r.Step(null);
            var f = r.District.Level.Foundry; var b = f.Bridge;
            Assert.IsTrue(b.Built, "seed 4242 has a conveyor bridge");
            Rect2 s = f.Halls[b.South], n = f.Halls[b.North];
            var m = r.Mechs[0]; m.Armor = m.MaxArmor = 1e6f;
            float cx = (b.Rect.X0 + b.Rect.X1) * 0.5f;
            m.X = cx; m.Z = s.Z1 - 6f; m.Y = r.FloorAt(m.X, m.Z, Move.MechRadius, 60); m.Vx = m.Vz = m.Vy = 0; m.Grounded = true;
            Assert.GreaterOrEqual(m.Y, b.Top, "it starts on the south hall's roof");
            bool crossed = false; float lastZ = m.Z; int still = 0;
            for (int t = 0; t < 20 * 60 && m.Z < n.Z0 + 6; t++)
            {
                var inp = new PilotInput { MoveZ = 256, MoveX = (short)Math.Max(-256, Math.Min(256, (cx - m.X) * 256)) };
                if (still >= 3 && t % 2 == 0) inp.Buttons = PilotInput.Jet;   // stopped at a step: a jet (a press every other tick)
                r.Step(new[] { inp });
                r.Events.Clear();
                if (m.Z > b.Rect.Z0 + 2 && m.Z < b.Rect.Z1 - 2 && m.Y >= b.Top - 0.1f) crossed = true;
                still = m.Z - lastZ < 0.01f ? still + 1 : 0; lastZ = m.Z;
            }
            Assert.IsTrue(crossed, "it walked the bridge deck");
            Assert.GreaterOrEqual(m.Z, n.Z0 + 6, "it reached the north hall");
            Assert.GreaterOrEqual(m.Y, r.FloorAt(m.X, m.Z, Move.MechRadius, 60) - 0.1f, "on its roof");
            Assert.Greater(m.Y, b.Bottom, "up on the roof, not in the canyon");
        }

        // Shooting out the hall chunks the bridge hangs from (its held end) drops the whole bridge: plain blocks with no other hold creak and fall.
        [Test]
        public void ShootingOutTheHallChunkAtTheHeldEnd_DropsTheBridge()
        {
            var d = new District(Seed, new List<HlEvent>(), ProfileId.FoundryBelt);
            var b = d.Level.Foundry.Bridge; var g = d.Grid;
            Assert.IsTrue(b.Built);
            var cells = Cells(d, b); var mine = new HashSet<int>();
            foreach (int i in cells) { Assert.AreNotEqual(0, g.Cells[i], "the bridge stands"); mine.Add(d.ChunkOf[i]); }
            foreach (int c in mine) Assert.IsFalse(d.Chunks[c].Links.Contains(District.GroundId), "no anchor: the bridge stands on its hall alone");
            // the held end's hall chunks only: those holding the hall's face row behind the bridge's end (one may also hold the bridge's first
            // cells when the face is not on the 8 m chunk lattice); the bridge's own chunks further out are left to fall
            int zHall = b.HeldSouth ? b.Rect.Z0 - 1 : b.Rect.Z1;
            var held = new HashSet<int>();
            for (int y = b.Bottom + 1; y <= b.Top; y++)
                for (int x = b.Rect.X0; x < b.Rect.X1; x++) held.Add(d.ChunkOf[g.Index(x, y, zHall)]);
            held.Remove(0);
            foreach (int c in held) { var ch = d.Chunks[c]; d.Damage((int)ch.CentreX, ch.MinY, ch.MinZ, 1e9f, 0); if (ch.State == ChunkState.Standing) d.Break(ch); }
            for (int t = 0; t < 12 * 60; t++) d.Step(1f / 60f);
            foreach (int i in cells) if (g.Cells[i] != 0) Assert.Fail($"a bridge cell still stands at {i % g.W},{i / (g.W * g.D)},{(i / g.W) % g.D}");
            Assert.Greater(d.Fallen, 0, "the bridge fell (creak, fall, land)");
        }

        // Only the held end holds it: the hall at the joint end shot out under the bridge's level leaves the bridge standing.
        [Test]
        public void TheHallAtTheJointEndGoing_LeavesTheBridgeStanding()
        {
            var d = new District(Seed, new List<HlEvent>(), ProfileId.FoundryBelt);
            var b = d.Level.Foundry.Bridge; var g = d.Grid;
            int zHall = b.HeldSouth ? b.Rect.Z1 + b.Joint : b.Rect.Z0 - b.Joint - 1;
            var other = new HashSet<int>();
            for (int y = b.Bottom + 1; y <= b.Top; y++) for (int x = b.Rect.X0; x < b.Rect.X1; x++) other.Add(d.ChunkOf[g.Index(x, y, zHall)]);
            other.Remove(0);
            Assert.Greater(other.Count, 0, "the joint end faces a hall");
            foreach (int c in other) { var ch = d.Chunks[c]; if (ch.State == ChunkState.Standing) d.Break(ch); }
            for (int t = 0; t < 12 * 60; t++) d.Step(1f / 60f);
            foreach (int i in Cells(d, b)) if (g.Cells[i] == 0) Assert.Fail($"a bridge cell went at {i % g.W},{i / (g.W * g.D)},{(i / g.W) % g.D}");
        }

        // Gen cannot see Sim: the profile's copy of District's upper chunk cell must stay equal to it, or the joint end lands in the far hall's
        // chunk cell and the bridge would hang from both halls.
        [Test]
        public void TheBridgeChunkIsTheUpperChunk()
        {
            Assert.AreEqual(HlTune.UpperChunk, DistrictProfile.Foundry.BridgeChunk);
        }

        // H6MinH mirrors the Sim jet reach from the street (exploit audit EX-2): a shorter H6 would be one jet from the street onto hall roofs.
        [Test]
        public void H6MinH_IsAboveTheStreetJetReach()
        {
            float up = HlTune.JetVy * HlTune.JetTime - 0.5f * HlTune.JetGravity * HlTune.JetTime * HlTune.JetTime;   // the held jet
            float v = HlTune.JetVy - HlTune.JetGravity * HlTune.JetTime;
            float apex = up + v * v / (2f * HlTune.Gravity);                                                         // then the coast to the top
            float reach = apex + HlTune.StepUp;
            Assert.AreEqual(16.41f, reach, 0.01f, "the audit's street jet reach");
            Assert.Greater(DistrictProfile.Foundry.H6MinH, reach);
        }

        // The first seed of 1 to 60 whose bridge has the widest joint (BridgeJointMax).
        static int WidestJointSeed()
        {
            for (int s = 1; s <= 60; s++)
            {
                var f = FoundryGen.Generate(s);
                if (f.Bridge.Built && f.Bridge.Joint == f.Profile.BridgeJointMax) return s;
            }
            Assert.Inconclusive("no seed of 1 to 60 has a 3 m joint");
            return 0;
        }

        // Section 13: a mech crosses the 1-3 m joint on foot, no jet. On the widest-joint seed, a mech walks over the joint from the higher
        // side to the lower one (the bridge top is flush with the lower roof; the other side may stand up to RoofClimb higher, which needs a
        // jet the other way: that is the climb, not the joint) and never drops into the canyon.
        [Test]
        public void AMechWalksAcrossAThreeMetreJoint_WithoutTheJet()
        {
            int seed = WidestJointSeed();
            var r = new Raid(RaidSpec.Convoy(), 77, 1, false, seed);
            r.Step(null);
            var f = r.District.Level.Foundry; var b = f.Bridge;
            Rect2 s = f.Halls[b.South], n = f.Halls[b.North];
            float cx = (b.Rect.X0 + b.Rect.X1) * 0.5f;
            // the joint: [j0, j1) in z; the bridge's side and the far hall's side of it
            int j0 = b.HeldSouth ? b.Rect.Z1 : s.Z1, j1 = b.HeldSouth ? n.Z0 : b.Rect.Z0;
            float deckZ = b.HeldSouth ? j0 - 3f : j1 + 3f, farZ = b.HeldSouth ? j1 + 3f : j0 - 3f;
            float deckY = r.FloorAt(cx, deckZ, Move.MechRadius, 60), farY = r.FloorAt(cx, farZ, Move.MechRadius, 60);
            bool fromDeck = farY <= deckY + HlTune.StepUp;
            float z0 = fromDeck ? deckZ : farZ, z1 = fromDeck ? farZ : deckZ; int dir = z1 > z0 ? 1 : -1;
            var m = r.Mechs[0]; m.Armor = m.MaxArmor = 1e6f;
            m.X = cx; m.Z = z0; m.Y = r.FloorAt(m.X, m.Z, Move.MechRadius, 60); m.Vx = m.Vz = m.Vy = 0; m.Grounded = true;
            float lowest = m.Y;
            for (int t = 0; t < 10 * 60 && (z1 - m.Z) * dir > 0; t++)
            {
                r.Step(new[] { new PilotInput { MoveZ = (short)(256 * dir), MoveX = (short)Math.Max(-256, Math.Min(256, (cx - m.X) * 256)) } });
                r.Events.Clear();
                lowest = Math.Min(lowest, m.Y);
            }
            string at = $"seed {seed}: joint {b.Joint} m at z {j0}-{j1}, deck {deckY:0.0}, far roof {farY:0.0}, from the {(fromDeck ? "deck" : "far roof")}";
            Assert.GreaterOrEqual((m.Z - z1) * dir, 0f, $"{at}: it got across");
            Assert.Greater(lowest, b.Bottom, $"{at}: it never dropped into the joint");
        }

        // The first seed of 1 to 60 whose bridge has a landing lip (fix round W, s13 K7).
        // The raid below is built at this alert (Raid.LevelNo = Spec.Alert), and the seed is picked at the same alert, so the rule runs.
        const int LipAlert = 2;
        static int LipSeed()
        {
            for (int s = 1; s <= 60; s++)
            {
                var f = FoundryGen.Generate(s, 1, DistrictProfile.Foundry, LipAlert);
                if (f.Bridge.Built && f.Bridge.Lip.W > 0) return s;
            }
            Assert.Inconclusive("no seed of 1 to 60 has a landing lip");
            return 0;
        }

        static List<int> LipCells(District d, ConveyorBridge b)
        {
            var g = d.Grid; var o = new List<int>();
            for (int y = b.Bottom + 1; y <= b.Top; y++)
                for (int z = b.Lip.Z0; z < b.Lip.Z1; z++)
                    for (int x = b.Lip.X0; x < b.Lip.X1; x++) o.Add(g.Index(x, y, z));
            return o;
        }

        // s13 K7 (fix round W): a mech walks from the bridge deck over the lip's 1-3 m joint onto the lip, on foot, no jet, and never drops.
        [Test, Ignore("retired: the Foundry plays only the authored foundry.json (kr0 2026-11-23, no generated maps); generator tests on the old profile")]
        public void AMechWalksFromTheDeckOverTheLipJoint_WithoutTheJet()
        {
            int seed = LipSeed();
            var r = new Raid(RaidSpec.Convoy(LipAlert), 77, 1, false, seed);
            r.Step(null);
            var b = r.District.Level.Foundry.Bridge;
            Assert.Greater(b.Lip.W, 0, $"seed {seed}: the raid's alert ({LipAlert}) draws the lip the seed was picked for");
            float cx = (b.Rect.X0 + b.Rect.X1) * 0.5f;
            float z0 = b.HeldSouth ? b.Rect.Z1 - 3f : b.Rect.Z0 + 3f, z1 = (b.Lip.Z0 + b.Lip.Z1) * 0.5f; int dir = z1 > z0 ? 1 : -1;   // to the lip's middle (a 2 m lip: the far wall stops the mech's radius past it)
            var m = r.Mechs[0]; m.Armor = m.MaxArmor = 1e6f;
            m.X = cx; m.Z = z0; m.Y = r.FloorAt(m.X, m.Z, Move.MechRadius, 60); m.Vx = m.Vz = m.Vy = 0; m.Grounded = true;
            Assert.GreaterOrEqual(m.Y, b.Top - 0.1f, "it starts on the deck");
            float lowest = m.Y;
            for (int t = 0; t < 10 * 60 && (z1 - m.Z) * dir > 0; t++)
            {
                r.Step(new[] { new PilotInput { MoveZ = (short)(256 * dir), MoveX = (short)Math.Max(-256, Math.Min(256, (cx - m.X) * 256)) } });
                r.Events.Clear();
                lowest = Math.Min(lowest, m.Y);
            }
            string at = $"seed {seed}: joint {b.Joint} m, lip {b.Lip}, bridge {b.Rect}";
            Assert.GreaterOrEqual((m.Z - z1) * dir, -0.3f, $"{at}: it got onto the lip (its centre at the lip's middle)");
            Assert.IsTrue(m.Z > b.Lip.Z0 && m.Z < b.Lip.Z1, $"{at}: its centre over the lip, past the joint");
            Assert.Greater(lowest, b.Top - 1.5f, $"{at}: it never dropped into the joint");
        }

        // s13 K7 (fix round W): the lip is the far hall's: shooting out the far hall's chunks behind it drops the lip and leaves the bridge.
        [Test, Ignore("retired: the Foundry plays only the authored foundry.json (kr0 2026-11-23, no generated maps); generator tests on the old profile")]
        public void ShootingOutTheFarHall_DropsTheLip_AndLeavesTheBridge()
        {
            int seed = LipSeed();
            var d = new District(seed, new List<HlEvent>(), ProfileId.FoundryBelt, LipAlert);
            var b = d.Level.Foundry.Bridge; var g = d.Grid;
            Assert.Greater(b.Lip.W, 0, $"seed {seed} has a lip");
            int zWall = b.HeldSouth ? b.Lip.Z1 : b.Lip.Z0 - 1;   // the far hall's face row behind the lip
            var far = new HashSet<int>();
            foreach (int i in LipCells(d, b)) Assert.AreNotEqual(0, g.Cells[i], "the lip stands");
            for (int y = b.Bottom + 1; y <= b.Top; y++) for (int x = b.Lip.X0; x < b.Lip.X1; x++) far.Add(d.ChunkOf[g.Index(x, y, zWall)]);
            far.Remove(0);
            foreach (int c in far) { var ch = d.Chunks[c]; if (ch.State == ChunkState.Standing) d.Break(ch); }
            for (int t = 0; t < 12 * 60; t++) d.Step(1f / 60f);
            foreach (int i in LipCells(d, b)) if (g.Cells[i] != 0) Assert.Fail($"a lip cell still stands at {i % g.W},{i / (g.W * g.D)},{(i / g.W) % g.D}");
            foreach (int i in Cells(d, b)) if (g.Cells[i] == 0) Assert.Fail($"a bridge cell went at {i % g.W},{i / (g.W * g.D)},{(i / g.W) % g.D}");
        }

        // Walker nav at the bridge (review should-fix 10, for exploit-hunter): the nav graph (2 m columns, 5 m footprint) from a node on the deck
        // to the held hall's roof and to the far hall's roof. Logged per bridge seed; asserted: no walker crosses a joint of NavStep m or more
        // (a nav column falls in it and has no floor), so a mech on the far roof is not reached across the joint. Walkers cannot reach canyon hall roofs at all; roof camping is the Sim pack rules' job.
        [Test]
        public void WalkerNavAtTheBridge_DoesNotCrossAJointOfTwoMetresOrMore()
        {
            var log = new System.Text.StringBuilder(); int checkedJoints = 0;
            foreach (int seed in new[] { Seed, WidestJointSeed() })
            {
                var d = new District(seed, new List<HlEvent>(), ProfileId.FoundryBelt);
                var f = d.Level.Foundry; var b = f.Bridge; if (!b.Built) continue;
                Rect2 s = f.Halls[b.South], n = f.Halls[b.North];
                var nav = new Nav(d.Grid);
                float cx = (b.Rect.X0 + b.Rect.X1) * 0.5f;
                int start = nav.NodeAt(cx, b.Top + 1, (b.Rect.Z0 + b.Rect.Z1) * 0.5f);
                var seen = new HashSet<int> { start }; var q = new Queue<int>(); q.Enqueue(start);
                while (q.Count > 0) { int c = q.Dequeue(); for (int k = 0; k < 8; k++) { int nb = nav.Neighbour(c, k); if (nb >= 0 && seen.Add(nb)) q.Enqueue(nb); } }
                bool Reached(Rect2 hall, float z) { int id = nav.NodeAt(cx, 80, z); return id >= 0 && seen.Contains(id) && nav.NY[id] > b.Bottom; }
                bool heldSide = Reached(b.HeldSouth ? s : n, b.HeldSouth ? s.Z1 - 6 : n.Z0 + 6), farSide = Reached(b.HeldSouth ? n : s, b.HeldSouth ? n.Z0 + 6 : s.Z1 - 6);
                log.AppendLine($"seed {seed}: joint {b.Joint} m, deck node {(start >= 0 ? "yes" : "none")}, held hall roof {(heldSide ? "reached" : "not reached")}, far hall roof {(farSide ? "reached" : "not reached")}");
                if (start >= 0 && b.Joint >= HlTune.NavStep) { checkedJoints++; Assert.IsFalse(farSide, $"seed {seed}: a walker crossed a {b.Joint} m joint"); }
            }
            Console.WriteLine("walker nav at the bridge:\n" + log);
        }

        // Exploit audit EX-8: the fallen bridge does not cut the row canyon. Every canyon cell between the two halls the mech walk reached
        // before the fall it still reaches after, but for the rubble's own strip (the bridge's x plus a mech's footing each side).
        [Test]
        public void AfterTheBridgeFalls_TheCanyonUnderItIsStillWalked()
        {
            var d = new District(Seed, new List<HlEvent>(), ProfileId.FoundryBelt);
            var f = d.Level.Foundry; var b = f.Bridge; var g = d.Grid; var p = f.Profile;
            Rect2 s = f.Halls[b.South], n = f.Halls[b.North];
            var canyon = new Rect2(Math.Max(s.X0, n.X0), s.Z1, Math.Min(s.X1, n.X1), n.Z0);
            var before = (bool[])FoundryGen.Walk(g, d.Level.Route[0], p.WalkClear, p.WalkFoot, p.MaxDrop).Clone();
            int zHall = b.HeldSouth ? b.Rect.Z0 - 1 : b.Rect.Z1; var held = new HashSet<int>();
            for (int y = b.Bottom + 1; y <= b.Top; y++) for (int x = b.Rect.X0; x < b.Rect.X1; x++) held.Add(d.ChunkOf[g.Index(x, y, zHall)]);
            held.Remove(0);
            foreach (int c in held) { var ch = d.Chunks[c]; if (ch.State == ChunkState.Standing) d.Break(ch); }
            for (int t = 0; t < 12 * 60; t++) d.Step(1f / 60f);
            var after = FoundryGen.Walk(g, d.Level.Route[0], p.WalkClear, p.WalkFoot, p.MaxDrop);
            int was = 0;
            for (int z = canyon.Z0; z < canyon.Z1; z++)
                for (int x = canyon.X0; x < canyon.X1; x++)
                {
                    if (x >= b.Rect.X0 - p.WalkFoot - 1 && x < b.Rect.X1 + p.WalkFoot + 1) continue;
                    int i = g.Index(x, 1, z);
                    if (!before[i]) continue;
                    was++;
                    Assert.IsTrue(after[i], $"canyon cell {x},{z} walked before the bridge fell, not after");
                }
            Assert.Greater(was, 0, "the canyon was walked before");
        }
    }
}
