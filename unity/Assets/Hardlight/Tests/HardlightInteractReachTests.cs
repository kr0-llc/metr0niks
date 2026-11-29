using System;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D207 slice S5: interactables are easier to activate. One rule per test, both sides of every edge: a relay 7 m in plan and 4 m in height,
    // a vault door 10 m and 7 m, the terminal 7 m, each with a clear line from the mech's chest or head; the terminal and a vault keep their
    // progress; the hold goes to the one nearest the aim within 60 degrees, else the nearest. Each case stands on a cleared arena (a flat slab
    // with open air over it) so the edge is the rule's, not the map's.
    public class HardlightInteractReachTests
    {
        const int Hz = FixedClock.Hz;
        const byte GodFreeze = DevOps.Set | DevOps.God | DevOps.Freeze;

        static Raid Quiet(int players = 1)
        {
            var r = new Raid(HlTune.Seed, players, false, HlTune.Seed, null, null, 1);
            r.Dev.God = true; r.Dev.Freeze = true;
            r.ClearEnemies(); r.Events.Clear();
            return r;
        }

        // The Approach open: relays spliced (they have their own reach cases), wave 4 cleared by hand.
        static Raid AtApproach(int players = 1)
        {
            var r = new Raid(HlTune.Seed, players, true, HlTune.Seed, null, null, 1);
            r.DevSpliceRelays();
            r.Dev.God = true; r.Dev.Freeze = true;
            r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            r.Step(new PilotInput[r.Mechs.Count]);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase);
            return r;
        }

        // A flat arena: open air from the floor up 14 m, a solid slab under it, half metres round (x, z) in plan.
        static void Arena(Raid r, float x, float floor, float z, int half)
        {
            var g = r.District.Grid; int cx = (int)Math.Floor(x), cz = (int)Math.Floor(z), fy = (int)Math.Floor(floor);
            for (int dz = -half; dz <= half; dz++)
                for (int dx = -half; dx <= half; dx++)
                {
                    int px = cx + dx, pz = cz + dz;
                    if (fy - 1 >= 0 && g.InBounds(px, fy - 1, pz)) g.Set(px, fy - 1, pz, Ink.Slate);
                    for (int y = fy; y <= fy + 14; y++) if (g.InBounds(px, y, pz)) g.Set(px, y, pz, 0);
                }
        }

        // A wall across the plan line between two points: a slab of voxels, floor to floor + 10, at the middle.
        static void WallBetween(Raid r, float ax, float az, float bx, float bz, float floor)
        {
            var g = r.District.Grid; float mx = (ax + bx) * 0.5f, mz = (az + bz) * 0.5f;
            float dx = bx - ax, dz = bz - az, l = (float)Math.Sqrt(dx * dx + dz * dz); float nx = -dz / l, nz = dx / l;
            for (float s = -4f; s <= 4f; s += 0.5f)
                for (int y = (int)floor; y <= (int)floor + 10; y++)
                {
                    int px = (int)Math.Floor(mx + nx * s), pz = (int)Math.Floor(mz + nz * s);
                    for (int t = -1; t <= 1; t++) { int qx = (int)Math.Floor(mx + nx * s + dx / l * t * 0.5f), qz = (int)Math.Floor(mz + nz * s + dz / l * t * 0.5f); if (g.InBounds(qx, y, qz)) g.Set(qx, y, qz, Ink.Slate); }
                    if (g.InBounds(px, y, pz)) g.Set(px, y, pz, Ink.Slate);
                }
        }

        static PilotInput[] Use(Raid r, params int[] who)
        {
            var inp = new PilotInput[r.Mechs.Count];
            foreach (int i in who) inp[i] = inp[i].WithUse(true);
            inp[0] = inp[0].WithDev(GodFreeze, 0, 0);
            return inp;
        }

        static PilotInput AimUse(float ax, float ay, float az) => PilotInput.Make(0, 0, ax, ay, az, 0).WithUse(true).WithDev(GodFreeze, 0, 0);

        static void Run(Raid r, int ticks, PilotInput[] inp) { for (int t = 0; t < ticks && r.State == RaidState.Playing; t++) { r.Step(inp); r.Events.Clear(); } }

        static Relay ArenaRelay(Raid r) { var g = r.Relays[0]; Arena(r, g.X, g.Floor, g.Z, 10); return g; }

        // The way out of a door's wall (the door cell is open, the wall its solid neighbour at the floor).
        static void Outward(Raid r, Vault v, out float ox, out float oz)
        {
            int cx = (int)Math.Floor(v.X), cz = (int)Math.Floor(v.Z), cy = (int)v.Floor + 1;
            var g = r.District.Grid;
            if (g.Get(cx + 1, cy, cz) != 0) { ox = -1; oz = 0; return; }
            if (g.Get(cx - 1, cy, cz) != 0) { ox = 1; oz = 0; return; }
            if (g.Get(cx, cy, cz + 1) != 0) { ox = 0; oz = -1; return; }
            ox = 0; oz = 1;
        }

        // A street vault with the street in front of its door cleared: 12 m out, 4 m either side, the wall behind it kept.
        static Vault ArenaVault(Raid r, out float ox, out float oz)
        {
            Vault v = null; foreach (var w in r.Vaults) if (w.Street) { v = w; break; }
            Assert.IsNotNull(v);
            Outward(r, v, out ox, out oz);
            var g = r.District.Grid; int fy = (int)Math.Floor(v.Floor);
            for (int o = 0; o <= 12; o++)
                for (int s = -4; s <= 4; s++)
                {
                    int px = (int)Math.Floor(v.X + ox * o - oz * s), pz = (int)Math.Floor(v.Z + oz * o + ox * s);
                    if (g.InBounds(px, fy - 1, pz)) g.Set(px, fy - 1, pz, Ink.Slate);
                    for (int y = fy; y <= fy + 14; y++) if (g.InBounds(px, y, pz)) g.Set(px, y, pz, 0);
                }
            return v;
        }

        // ---- the relay: 7 m in plan, 4 m in height

        [Test]
        public void ARelay_Reaches7MetresInPlan()
        {
            var r = Quiet(); var g = ArenaRelay(r);
            Assert.AreEqual(7f, RelayTune.Reach);
            Assert.IsTrue(r.relayReach(g, g.X + 6.9f, g.Floor, g.Z), "6.9 m");
            Assert.IsFalse(r.relayReach(g, g.X + 7.1f, g.Floor, g.Z), "7.1 m");
        }

        [Test]
        public void ARelay_Reaches4MetresInHeight()
        {
            var r = Quiet(); var g = ArenaRelay(r);
            Assert.AreEqual(4f, RelayTune.ReachDy);
            Assert.IsTrue(r.relayReach(g, g.X + 3f, g.Floor + 3.9f, g.Z), "feet 3.9 m up");
            Assert.IsFalse(r.relayReach(g, g.X + 3f, g.Floor + 4.1f, g.Z), "feet 4.1 m up");
        }

        [Test]
        public void ASplice_Takes2Point5Seconds()
        {
            var r = Quiet(); var g = ArenaRelay(r);
            r.DevTeleport(r.Mechs[0], g.X + 5f, g.Z, g.Floor);
            int need = (int)Math.Round(2.5f * Hz);
            Run(r, need - 1, Use(r, 0));
            Assert.IsFalse(g.Spliced, "not before 2.5 s");
            Run(r, 1, Use(r, 0));
            Assert.IsTrue(g.Spliced);
        }

        // The line from the head counts when the chest's is blocked: a 1 m lip between a chest-high line and the box.
        [Test]
        public void ARelay_TakesTheLineFromTheHead_WhenTheChestIsBlocked()
        {
            var r = Quiet(); var g = ArenaRelay(r); var grid = r.District.Grid;
            float fx = g.X + 5f, feet = g.Floor - 2f;   // feet 2 m under the relay's floor: the chest line rises into the lip
            int lipX = (int)Math.Floor(g.X + 2.5f);
            for (int z = (int)g.Z - 3; z <= (int)g.Z + 3; z++) for (int y = (int)g.Floor; y <= (int)g.Floor + 1; y++) grid.Set(lipX, y, z, Ink.Slate);
            bool chest = r.Los(fx, feet + r.Move.ChestY, g.Z, g.X, g.BoxY, g.Z), head = r.Los(fx, feet + r.Move.EyeHeight, g.Z, g.X, g.BoxY, g.Z);
            Assume.That(!chest && head, "the lip blocks the chest's line only");
            Assert.IsTrue(r.relayReach(g, fx, feet, g.Z));
        }


        // ---- the vault door: 10 m in plan, 7 m in height, 2.5 s, kept

        [Test]
        public void AVaultDoor_Reaches10MetresInPlan()
        {
            var r = Quiet(); var v = ArenaVault(r, out float ox, out float oz);
            Assert.AreEqual(10f, VaultTune.Reach);
            Assert.IsTrue(r.vaultReach(v, v.X + ox * 9.9f, v.Floor, v.Z + oz * 9.9f), "9.9 m");
            Assert.IsFalse(r.vaultReach(v, v.X + ox * 10.1f, v.Floor, v.Z + oz * 10.1f), "10.1 m");
        }

        [Test]
        public void AVaultDoor_Reaches7MetresInHeight()
        {
            var r = Quiet(); var v = ArenaVault(r, out float ox, out float oz);
            Assert.AreEqual(7f, VaultTune.ReachDy);
            Assert.IsTrue(r.vaultReach(v, v.X + ox * 5f, v.Floor + 6.9f, v.Z + oz * 5f), "feet 6.9 m up");
            Assert.IsFalse(r.vaultReach(v, v.X + ox * 5f, v.Floor + 7.1f, v.Z + oz * 5f), "feet 7.1 m up");
        }

        [Test]
        public void ABreach_Takes2Point5Seconds()
        {
            var r = Quiet(); var v = ArenaVault(r, out float ox, out float oz);
            r.DevTeleport(r.Mechs[0], v.X + ox * 8f, v.Z + oz * 8f, v.Floor);
            int need = (int)Math.Round(2.5f * Hz);
            Run(r, need - 1, Use(r, 0));
            Assert.IsFalse(v.Cracked, "not before 2.5 s");
            Run(r, 1, Use(r, 0));
            Assert.IsTrue(v.Cracked);
        }

        [Test]
        public void NoVaultHold_ThroughAWall()
        {
            var r = Quiet(); var v = ArenaVault(r, out float ox, out float oz);
            float mx = v.X + ox * 8f, mz = v.Z + oz * 8f;
            Assume.That(r.vaultReach(v, mx, v.Floor, mz), "open street first");
            WallBetween(r, mx, mz, v.X, v.Z, v.Floor);
            Assert.IsFalse(r.vaultReach(v, mx, v.Floor, mz));
            r.DevTeleport(r.Mechs[0], mx, mz, v.Floor);
            Run(r, Hz, Use(r, 0));
            Assert.AreEqual(0, v.HoldTicks);
        }

        [Test]
        public void NoVaultHold_FromADeckAbove()
        {
            var r = Quiet(); var v = ArenaVault(r, out float ox, out float oz); var g = r.District.Grid;
            float mx = v.X + ox * 4f, mz = v.Z + oz * 4f, deck = v.Floor + 6f;
            int fy = (int)Math.Floor(deck) - 1;
            for (int o = 1; o <= 12; o++) for (int s = -4; s <= 4; s++) g.Set((int)Math.Floor(v.X + ox * o - oz * s), fy, (int)Math.Floor(v.Z + oz * o + ox * s), Ink.Slate);   // a deck 6 m over the street
            Assert.IsFalse(r.vaultReach(v, mx, deck, mz), "standing on the deck, inside 7 m of height");
        }

        // The vault's kept progress lasts until the doors seal (a breach squad landing does not clear it).
        [Test]
        public void AVaultsKeptProgress_LastsUntilTheDoorsSeal()
        {
            var r = AtApproach(); var v = ArenaVault(r, out float ox, out float oz);
            r.DevTeleport(r.Mechs[0], v.X + ox * 5f, v.Z + oz * 5f, v.Floor);
            Run(r, Hz, Use(r, 0));
            Run(r, Hz, Use(r));
            Assert.AreEqual(Hz, v.HoldTicks, "kept while the doors are open");
            r.DevJumpWave(5);   // the activation's phase: every door seals
            Run(r, 1, Use(r));
            Assert.IsTrue(r.VaultsSealed);
            Assert.AreEqual(0, v.HoldTicks, "sealed: gone");
        }

        // ---- the terminal: 7 m in plan, 2 s, kept, the line rule

        [Test]
        public void TheTerminal_Reaches7MetresInPlan()
        {
            var r = AtApproach(); Arena(r, r.ExtractX, r.ExtractY, r.ExtractZ, 10); var m = r.Mechs[0];
            m.X = r.ExtractX + 6.9f; m.Z = r.ExtractZ; m.Y = r.ExtractY; m.Grounded = true;
            Assert.IsTrue(r.InReach(m), "6.9 m");
            m.X = r.ExtractX + 7.1f;
            Assert.IsFalse(r.InReach(m), "7.1 m");
        }

        [Test]
        public void TheTerminalsProgress_IsKept_AndAPartnerFinishesIt()
        {
            var r = AtApproach(2); Arena(r, r.ExtractX, r.ExtractY, r.ExtractZ, 10);
            r.DevTeleport(r.Mechs[0], r.ExtractX + 2f, r.ExtractZ, r.ExtractY); r.DevTeleport(r.Mechs[1], r.ExtractX - 2f, r.ExtractZ, r.ExtractY);
            Run(r, Hz, Use(r, 0));
            Run(r, 10, Use(r));
            Assert.AreEqual(1f, r.TerminalHoldT, 1e-3f, "1 s kept");
            Run(r, Hz - 1, Use(r, 1));
            Assert.AreEqual(ExtractPhase.Approach, r.Phase);
            Run(r, 1, Use(r, 1));
            Assert.AreEqual(ExtractPhase.Boss, r.Phase, "1 s + 1 s by another pilot is the 2 s hack");
        }

        [Test]
        public void TwoPilots_DoNotStackOnTheTerminal()
        {
            var r = AtApproach(2); Arena(r, r.ExtractX, r.ExtractY, r.ExtractZ, 10);
            r.DevTeleport(r.Mechs[0], r.ExtractX + 2f, r.ExtractZ, r.ExtractY); r.DevTeleport(r.Mechs[1], r.ExtractX - 2f, r.ExtractZ, r.ExtractY);
            Run(r, 2 * Hz - 1, Use(r, 0, 1));
            Assert.AreEqual(ExtractPhase.Approach, r.Phase, "two holds take as long as one");
            Run(r, 1, Use(r, 0, 1));
            Assert.AreEqual(ExtractPhase.Boss, r.Phase);
        }

        [Test]
        public void NoTerminalHold_ThroughAWall()
        {
            var r = AtApproach(); Arena(r, r.ExtractX, r.ExtractY, r.ExtractZ, 10); var m = r.Mechs[0];
            m.X = r.ExtractX + 6f; m.Z = r.ExtractZ; m.Y = r.ExtractY; m.Grounded = true;
            Assume.That(r.InReach(m), "open ground first");
            WallBetween(r, m.X, m.Z, r.ExtractX, r.ExtractZ, r.ExtractY);
            Assert.IsFalse(r.InReach(m));
        }

        [Test]
        public void NoTerminalHold_FromADeckAbove()
        {
            var r = AtApproach(); Arena(r, r.ExtractX, r.ExtractY, r.ExtractZ, 10); var m = r.Mechs[0]; var g = r.District.Grid;
            float deck = r.ExtractY + 6f; int fy = (int)Math.Floor(deck) - 1;
            for (int dz = -8; dz <= 8; dz++) for (int dx = -8; dx <= 8; dx++) g.Set((int)Math.Floor(r.ExtractX) + dx, fy, (int)Math.Floor(r.ExtractZ) + dz, Ink.Slate);   // a deck 6 m over the terminal
            m.X = r.ExtractX + 3f; m.Z = r.ExtractZ; m.Y = deck; m.Grounded = true;
            Assert.LessOrEqual(m.Y - r.ExtractY, HlTune.TerminalReachUp, "inside the height band");
            Assert.IsFalse(r.InReach(m));
        }

        // ---- the pick: nearest the aim within 60 degrees, else the nearest

        // A relay 4 m one side of the pilot and the vault door 6 m the other: the aim names the one that takes the hold.
        static void TwoInReach(out Raid r, out Vault v, out Relay g, out float mx, out float mz)
        {
            r = Quiet(); v = ArenaVault(r, out float ox, out float oz); g = r.Relays[0];
            mx = v.X + ox * 6f; mz = v.Z + oz * 6f;
            g.X = v.X + ox * 10f; g.Z = v.Z + oz * 10f; g.Floor = v.Floor;
            r.DevTeleport(r.Mechs[0], mx, mz, v.Floor);
            Assume.That(r.vaultReach(v, mx, v.Floor, mz) && r.relayReach(g, mx, v.Floor, mz), "both in reach");
        }

        [Test]
        public void TheAim_PicksTheFartherOne_WithinSixtyDegrees()
        {
            TwoInReach(out var r, out var v, out var g, out float mx, out float mz);
            var inp = new[] { AimUse(v.X, v.DoorY, v.Z) };   // aimed at the door, 6 m off; the relay is 4 m off
            Run(r, 1, inp);
            Assert.AreEqual(Raid.HoldVault, r.HoldTarget(0, inp, out int idx)); Assert.AreEqual(v.Index, idx);
            Run(r, 10, inp);
            Assert.Greater(v.HoldTicks, 0); Assert.AreEqual(0, g.HoldTicks);
        }

        [Test]
        public void TheNearest_TakesTheHold_WhenTheAimIsOffBoth()
        {
            TwoInReach(out var r, out var v, out var g, out float mx, out float mz);
            float lx = g.X - mx, lz = g.Z - mz;   // aim 90 degrees off the line through both
            var inp = new[] { AimUse(mx - lz * 10f, v.Floor + 4f, mz + lx * 10f) };
            Run(r, 1, inp);
            Assert.AreEqual(Raid.HoldRelay, r.HoldTarget(0, inp, out int idx)); Assert.AreEqual(g.Index, idx);
        }

        [Test]
        public void ThePrompt_NamesTheSameOne_WithEUp()
        {
            TwoInReach(out var r, out var v, out var g, out float mx, out float mz);
            var inp = new[] { PilotInput.Make(0, 0, v.X, v.DoorY, v.Z, 0).WithDev(GodFreeze, 0, 0) };   // E up
            Run(r, 1, inp);
            Assert.AreEqual(Raid.HoldNone, r.HoldTarget(0, inp, out _), "no hold without E");
            Assert.AreEqual(Raid.HoldVault, r.HoldPick(0, out int idx), "the pick is there for the prompt"); Assert.AreEqual(v.Index, idx);
        }

        // ---- the line rule on the real maps (review S5 must-fix 2): no false negatives where a mech can stand

        // A mech body fits at (x, z) on a floor within a step of `floor`.
        static bool Stands(Raid r, float x, float z, float floor, float rise, out float f)
        {
            f = r.FloorAt(x, z, r.Move.MechRadius, floor + rise);
            return Math.Abs(f - floor) <= rise + 0.01f && !r.Blocked(x, z, f, r.Move.MechRadius, r.Move.MechHeight);
        }

        // Every Undercity vault, at 60 to 75 degrees off the door's normal, 8 to 9.5 m out (the old F9 case along the wall face): the hold reaches.
        [Test]
        public void TheRealVaults_ReachFromAnObliqueStand_8To9Point5MetresOut()
        {
            var r = Quiet(); int checkedN = 0;
            foreach (var v in r.Vaults)
            {
                Outward(r, v, out float ox, out float oz);
                foreach (float deg in new[] { 60f, 65f, 70f, 75f })
                    foreach (int side in new[] { -1, 1 })
                        foreach (float d in new[] { 8f, 9f, 9.5f })
                        {
                            double a = deg * Math.PI / 180;
                            float dx = (float)(Math.Cos(a) * ox - side * Math.Sin(a) * oz), dz = (float)(Math.Cos(a) * oz + side * Math.Sin(a) * ox);
                            float x = v.X + dx * d, z = v.Z + dz * d;
                            if (!Stands(r, x, z, v.Floor, 1f, out float f)) continue;
                            checkedN++;
                            Assert.IsTrue(r.vaultReach(v, x, f, z), $"vault {v.Index}: {deg} deg, side {side}, {d} m");
                        }
            }
            Assert.Greater(checkedN, 40, "enough stands were open to mean something");
        }

        // Every spot round every Undercity relay where a mech fits within its reach (a roof relay's edge included): the splice reaches.
        [Test]
        public void TheRealRelays_ReachFromEveryStandInReach_RoofEdgeIncluded()
        {
            var r = Quiet(); int checkedN = 0, roof = 0;
            foreach (var g in r.Relays)
                for (int k = 0; k < 16; k++)
                    foreach (float d in new[] { 2f, 4f, 6f, 6.9f })
                    {
                        double a = k * Math.PI / 8; float x = g.X + (float)Math.Cos(a) * d, z = g.Z + (float)Math.Sin(a) * d;
                        if (!Stands(r, x, z, g.Floor, 1f, out float f)) continue;
                        checkedN++; if (g.Kind == RelayKind.Roof) roof++;
                        Assert.IsTrue(r.relayReach(g, x, f, z), $"relay {g.Index} ({g.Kind}): {k * 22.5f} deg, {d} m, floor {f - g.Floor:0.0}");
                    }
            Assert.Greater(checkedN, 100); Assert.Greater(roof, 10, "the roof relay's stands, out to its edge");
        }

        // The terminal's own housing never blocks the ray to the console, on the Undercity and the Foundry, from every stand within 6.9 m.
        [TestCase(false)]
        [TestCase(true)]
        public void TheRealTerminal_HousingNeverBlocksTheLine(bool foundry)
        {
            var r = foundry ? new Raid(new RaidSpec { Profile = ProfileId.FoundryBelt, Alert = 2 }, 4242, 1, true, HlTune.Seed) : Quiet();
            int checkedN = 0;
            for (int k = 0; k < 16; k++)
                foreach (float d in new[] { 1.5f, 3f, 5f, 6.9f })
                {
                    double a = k * Math.PI / 8; float x = r.ExtractX + (float)Math.Cos(a) * d, z = r.ExtractZ + (float)Math.Sin(a) * d;
                    if (!Stands(r, x, z, r.ExtractY, 1f, out float f)) continue;
                    checkedN++;
                    Assert.IsTrue(r.HoldLine(x, f, z, r.ExtractX, r.ExtractY + HlTune.TerminalLineY, r.ExtractZ), $"{k * 22.5f} deg, {d} m");
                }
            Assert.Greater(checkedN, 40);
        }
    }
}
