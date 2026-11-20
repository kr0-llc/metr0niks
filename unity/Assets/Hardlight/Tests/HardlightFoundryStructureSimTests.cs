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
            // the held end's hall chunks: those holding the bridge's end cells, and those face to face with them
            int zEnd = b.HeldSouth ? b.Rect.Z0 : b.Rect.Z1 - 1, zHall = b.HeldSouth ? b.Rect.Z0 - 1 : b.Rect.Z1;
            var held = new HashSet<int>();
            for (int y = b.Bottom + 1; y <= b.Top; y++)
                for (int x = b.Rect.X0; x < b.Rect.X1; x++) { held.Add(d.ChunkOf[g.Index(x, y, zHall)]); held.Add(d.ChunkOf[g.Index(x, y, zEnd)]); }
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
    }
}
