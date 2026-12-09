using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D167 (RaidRelays, RaidHunters): Uplink relays on the Undercity. One rule per test; the sim is driven by hand (a mech stood at a relay, E
    // held, voxels cut or filled for the collapse cases). God and freeze come in through the scripted input's DevFlags, as a host's console does.
    public class HardlightRelayTests
    {
        const int Hz = FixedClock.Hz;
        static readonly int Need = (int)Math.Round(RelayTune.HoldTime * Hz);
        const byte GodFreeze = DevOps.Set | DevOps.God | DevOps.Freeze, God = DevOps.Set | DevOps.God;

        static Raid New(int alert = 1, int players = 1, int seed = HlTune.Seed, bool waves = true) => new Raid(seed, players, waves, seed, null, null, alert);

        static PilotInput[] In(Raid r, byte dev = GodFreeze, params int[] use)
        {
            var inp = new PilotInput[r.Mechs.Count];
            foreach (int i in use) inp[i] = inp[i].WithUse(true);
            inp[0] = inp[0].WithDev(dev, 0, 0);
            return inp;
        }

        static void Run(Raid r, int ticks, PilotInput[] inp) { for (int t = 0; t < ticks && r.State == RaidState.Playing; t++) r.Step(inp); }
        static void Run(Raid r, int ticks, byte dev = GodFreeze, params int[] use) => Run(r, ticks, In(r, dev, use));

        // Wave 4 cleared by hand: the Approach is open (the queue emptied before anything landed).
        static void ToApproach(Raid r, byte dev = GodFreeze)
        {
            r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies();
            Run(r, 2, dev);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase, "wave 4 is clear");
        }

        static void At(Raid r, int i, Relay g) { r.DevTeleport(r.Mechs[i], g.X, g.Z, g.Floor); }
        static void AtTerminal(Raid r, int i) => r.DevTeleport(r.Mechs[i], r.ExtractX, r.ExtractZ);

        static Relay Of(Raid r, RelayKind k) { foreach (var g in r.Relays) if (g.Kind == k) return g; return null; }

        // GDD-D197: the one authored map's relays stand at every alert and every seed; the district seed whose relays include a relay of kind k is
        // HlTune.Seed when the map holds one (the Undercity map has a Roof, an Under and Street relays).
        static int SeedWith(int alert, RelayKind k)
        {
            var lv = Hardlight.Gen.Maps.AuthoredMap.Build(Hardlight.Gen.Maps.AuthoredMap.LoadCached("undercity"), UcKitShapes.Provider, 1);
            foreach (var m in lv.Marks) if (m.Kind == MarkKind.Relay && RelaySites.KindOf(m) == k) return HlTune.Seed;
            Assert.Ignore($"the map has no {k} relay");
            return -1;
        }

        static int Guards(Raid r, Relay g) { int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Relay && e.RelayOf == g.Index && e.RespOf < 0) n++; return n; }
        static int Responses(Raid r, Relay g) { int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Relay && e.RelayOf == g.Index && e.RespOf >= 0) n++; return n; }

        // Cuts every voxel in a box (inclusive) and tells the nav.
        static void Cut(Raid r, int x0, int y0, int z0, int x1, int y1, int z1, byte c = 0)
        {
            var g = r.District.Grid;
            for (int y = Math.Max(0, y0); y <= y1; y++) for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) if (g.InBounds(x, y, z)) g.Set(x, y, z, c);
            r.District.NavDirty.Add(new[] { x0 - 2, z0 - 2, x1 + 2, z1 + 2 });
        }

        // Takes the floor out from under a spot (a 7 x 7 hole 4 m deep).
        static void Undermine(Raid r, float x, float floor, float z)
        {
            int cx = (int)Math.Floor(x), cz = (int)Math.Floor(z), fy = (int)floor;
            Cut(r, cx - 3, fy - 4, cz - 3, cx + 3, fy - 1, cz + 3);
        }

        // ---- the lock

        [Test]
        public void TheLock_CountsThePlacedRelays()
        {
            var a1 = New(1); var a3 = New(3); int n = Hardlight.Gen.Maps.AuthoredMap.LoadCached("undercity").Relays.Count;   // GDD-D197: the map's N relays, all needed, at every alert
            Assert.AreEqual(n, a1.RelaysPlaced); Assert.AreEqual(n, a1.RelaysRequired);
            Assert.AreEqual(n, a3.RelaysPlaced); Assert.AreEqual(n, a3.RelaysRequired, "alert 3: every relay too");
            Assert.IsTrue(a1.RelaysLocked);
        }

        // GDD-D198 (kr0 2026-11-23), GDD-D209: the relays show from the drop while the lock holds; not once all are spliced, never outside an Uplink
        [Test]
        public void TheRelays_ShowFromTheDrop_UntilTheLastSplice_OnlyInAnUplink()
        {
            var r = New(1);
            Assert.IsFalse(r.RelaysShown, "before the drop");
            Run(r, 2, GodFreeze);
            Assert.IsTrue(r.RelaysShown, "from the drop (wave 1's roster is landing)");
            r.DevJumpWave(2); Run(r, 2, GodFreeze);
            Assert.IsTrue(r.RelaysShown, "a dev jump keeps them");
            ToApproach(r);
            Assert.IsTrue(r.RelaysShown, "the approach");
            r.DevSpliceRelays();
            Assert.IsFalse(r.RelaysShown, "every relay spliced");
            var strike = new Raid(RaidSpec.Strike(2), 77, 1, true, 4); strike.Step(null);
            Assert.IsFalse(strike.RelaysShown, "no relays outside an Uplink");
        }

        // GDD-D199 against the real attack (exploit EX-2, review must-fix 2): the plate gantry's legs are shot out; they fall, the slab over the
        // under relay stays (a relay's spot stands on its own), the relay is not cut and still needs its splice; and the spot grounds nothing
        // else: a chunk linked to a relay's spot that is not a spot still breaks.
        [Test]
        public void ShootingOutTheGantryLegs_LeavesTheSlabOverTheRelay_AndTheRelayUncut()
        {
            var r = Foundry(); Run(r, 2, GodFreeze); var d = r.District;
            Relay under = null; foreach (var g in r.Relays) if (g.Kind == RelayKind.Under) under = g;
            Assert.IsNotNull(under, "the plate gantry's under relay");
            Chunk slab = null; int cx = (int)Math.Floor(under.X), cz = (int)Math.Floor(under.Z);
            for (int y = (int)under.Floor + 1; y < d.Grid.H && slab == null; y++) { var c = d.ChunkAtCell(cx, y, cz); if (c != null && c.Kind != ChunkKind.Ground) slab = c; }
            Assert.IsNotNull(slab, "a slab over the relay"); Assert.IsTrue(d.RelaySpots.Contains(slab.Id));
            int legs = 0;
            foreach (int n in slab.Links)
            {
                var o = d.Chunks[n];
                if (o.Kind == ChunkKind.Ground || d.RelaySpots.Contains(o.Id) || o.State != ChunkState.Standing) continue;
                d.Break(o); legs++;
                Assert.AreEqual(ChunkState.Gone, o.State, "a chunk beside a relay's spot still breaks (the spot grounds nothing else)");
            }
            Assert.Greater(legs, 0, "the gantry's legs and neighbours were shot out");
            Run(r, 6 * Hz, GodFreeze);
            Assert.AreEqual(ChunkState.Standing, slab.State, "the slab over the relay stands");
            Assert.IsFalse(under.Cut, "the under relay is not cut"); Assert.IsFalse(under.Spliced, "it still needs its splice");
            Assert.AreEqual(0, r.RelaysCut);
        }

        // Foundry M7b (GDD-D197) and kr0 2026-11-23 ("3 relays to activate for all uplink missions"): foundry.json lists 3 hand-placed relays
        // (smelter yard, the scrap-yard deck roof by the route, under the plate gantry), so the Foundry Uplink locks until all 3 are spliced.
        [Test]
        public void TheFoundryUplink_PlacesItsMapsThreeRelays_AndLocks()
        {
            var r = new Raid(RaidSpec.Uplink(2).With(s => s.Profile = ProfileId.FoundryBelt), 77, 1, true, 4242);
            Assert.AreEqual(3, r.RelaysPlaced); Assert.AreEqual(3, r.RelaysRequired); Assert.IsTrue(r.RelaysLocked);
        }

        [Test]
        public void TheLockedTerminal_RefusesTheHold_ThenOpens()
        {
            var r = New(1); ToApproach(r); AtTerminal(r, 0);
            Run(r, 3 * Hz, GodFreeze, 0);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase, "locked: the hold is refused");
            Assert.AreEqual(r.Tick, r.LockedPressTick, "the views see E at the locked terminal");
            r.DevSpliceRelays();
            Run(r, 3 * Hz, GodFreeze, 0);
            Assert.AreEqual(ExtractPhase.Boss, r.Phase, "spliced: the hold starts wave 5");
        }

        [Test]
        public void TheLock_OpensOnlyWhenEveryRelayIsSpliced()   // GDD-D197 (was alert 3's any 2 of 3)
        {
            var r = New(3);
            for (int i = 0; i < r.RelaysPlaced - 1; i++) { r.DevSpliceRelay(i); Assert.IsTrue(r.RelaysLocked, $"{i + 1} of {r.RelaysPlaced} spliced"); }
            r.DevSpliceRelay(r.RelaysPlaced - 1); Assert.IsFalse(r.RelaysLocked, "every relay spliced opens it");
        }

        // ---- the splice

        [Test]
        public void ASplice_TakesThreeSecondsOfE()
        {
            var r = New(1, 1, HlTune.Seed, false); var g = r.Relays[0]; At(r, 0, g);
            Run(r, Need - 1, GodFreeze, 0);
            Assert.IsFalse(g.Spliced); Assert.AreEqual(Need - 1, g.HoldTicks);
            Run(r, 1, GodFreeze, 0);
            Assert.IsTrue(g.Spliced); Assert.AreEqual(0, g.SplicedBy); Assert.AreEqual(r.Tick, r.LastSpliceTick);
        }

        [Test]
        public void ALetGo_KeepsTheProgress()
        {
            var r = New(1, 1, HlTune.Seed, false); var g = r.Relays[0]; At(r, 0, g);
            Run(r, Need / 2, GodFreeze, 0);
            Run(r, Hz, GodFreeze);
            Assert.AreEqual(Need / 2, g.HoldTicks, "kept, no drain");
            Assert.AreEqual(0.5f, g.Hold, 0.01f);
            Run(r, Need - Need / 2, GodFreeze, 0);
            Assert.IsTrue(g.Spliced);
        }

        [Test]
        public void TwoPilots_DoNotStack()
        {
            var r = New(1, 2, HlTune.Seed, false); var g = r.Relays[0]; At(r, 0, g); At(r, 1, g);
            Run(r, Hz, GodFreeze, 0, 1);
            Assert.AreEqual(Hz, g.HoldTicks);
        }

        [Test]
        public void ADownedPilot_CannotSplice()
        {
            var r = New(1, 2, HlTune.Seed, false); var g = r.Relays[0]; At(r, 1, g);
            r.Mechs[1].Dead = true;
            Run(r, Hz, GodFreeze, 1);
            Assert.AreEqual(0, g.HoldTicks);
        }

        [Test]
        public void ASpliceStaysWhenItsPilotGoesDown()
        {
            var r = New(1, 2, HlTune.Seed, false); var g = r.Relays[0]; At(r, 1, g);
            Run(r, Need, GodFreeze, 1);
            r.Mechs[1].Dead = true; Run(r, Hz, GodFreeze);
            Assert.IsTrue(g.Spliced);
        }

        [Test]
        public void SplicingRightAfterTheDrop_Counts()
        {
            var r = New(1); var g = r.Relays[0]; At(r, 0, g);
            Run(r, Need + 2, GodFreeze, 0);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase, "GDD-D209: the terminal is lit from the drop");
            Assert.IsTrue(g.Spliced); Assert.AreEqual(r.RelaysPlaced - 1, r.RelaysNeeded);
        }

        // ---- the reach rule (EX-6, AH-1)

        [Test]
        public void Reach_NotFromTheDeckTopOverAnUnderRelay()
        {
            var r = New(1, 1, SeedWith(1, RelayKind.Under), false); var g = Of(r, RelayKind.Under); Assert.IsNotNull(g);
            float top = r.FloorAt(g.X, g.Z, 1f, 200f);
            Assume.That(top - g.Floor, Is.GreaterThan(RelayTune.ReachDy), "something stands over it");
            r.DevTeleport(r.Mechs[0], g.X, g.Z, top);
            Assert.IsFalse(r.InRelayReach(r.Mechs[0], g));
            Run(r, Hz, GodFreeze, 0);
            Assert.AreEqual(0, g.HoldTicks);
        }

        [Test]
        public void Reach_NotFromAJetHopBelowARoofRelay()
        {
            var r = New(2, 1, SeedWith(2, RelayKind.Roof), false); var g = Of(r, RelayKind.Roof);
            var m = r.Mechs[0];
            r.DevTeleport(m, g.JetX, g.JetZ, g.Floor - RelayTune.ReachDy - 0.5f); m.Grounded = false;   // GDD-D207: just past the 4 m height reach
            Assert.IsFalse(r.InRelayReach(m, g), "feet 4.5 m under the roof");
            r.DevTeleport(m, g.X, g.Z, g.Floor);
            Assert.IsTrue(r.InRelayReach(m, g), "on the roof");
        }

        [Test]
        public void Reach_NotThroughAWall()
        {
            var r = New(1, 1, HlTune.Seed, false); var g = r.Relays[0]; var m = r.Mechs[0];
            r.DevTeleport(m, g.X + 3.5f, g.Z, g.Floor);
            Assume.That(r.InRelayReach(m, g), "open ground first");
            int cx = (int)Math.Floor(g.X), cz = (int)Math.Floor(g.Z), fy = (int)g.Floor;
            for (int y = fy; y <= fy + 8; y++) for (int z = cz - 2; z <= cz + 2; z++) r.District.Grid.Set(cx + 2, y, z, Ink.Slate);
            Assert.IsFalse(r.InRelayReach(m, g));
        }

        // GDD-D207 (3): with no aim on either, the nearest takes the hold; one E moves one target, and the one let go keeps its progress.
        [Test]
        public void TheNearestHoldTarget_Wins_OneEMovesOneTarget()
        {
            var r = New(1, 1, HlTune.Seed, false); var v = r.Vaults[0]; var g = r.Relays[0];
            var grid = r.District.Grid; int cx = (int)Math.Floor(v.X), cz = (int)Math.Floor(v.Z), cy = (int)v.Floor + 1;
            float ox = grid.Get(cx + 1, cy, cz) != 0 ? -1 : grid.Get(cx - 1, cy, cz) != 0 ? 1 : 0, oz = ox != 0 ? 0 : grid.Get(cx, cy, cz + 1) != 0 ? -1 : 1;   // out of the door's wall
            g.X = v.X + ox * 4f; g.Z = v.Z + oz * 4f; g.Floor = v.Floor;   // a relay 4 m out from a vault door (a re-seat that broke the rule)
            var m = r.Mechs[0]; r.DevTeleport(m, v.X + ox * 1.5f, v.Z + oz * 1.5f, v.Floor);
            var inp = In(r, GodFreeze, 0);
            float sx = v.X + ox * 1.5f - oz * 50f, sz = v.Z + oz * 1.5f + ox * 50f;   // aim 90 degrees off both: no aim pick
            inp[0] = PilotInput.Make(0, 0, sx, v.Floor + 4f, sz, 0).WithUse(true).WithDev(GodFreeze, 0, 0);
            r.Step(inp);
            Assert.AreEqual(Raid.HoldVault, r.HoldTarget(0, inp, out int idx)); Assert.AreEqual(v.Index, idx);
            Run(r, 30, inp);
            Assert.Greater(v.HoldTicks, 0); Assert.AreEqual(0, g.HoldTicks, "the relay waits");
            int kept = v.HoldTicks;
            r.DevTeleport(m, v.X + ox * 3.2f, v.Z + oz * 3.2f, v.Floor);
            sx = v.X + ox * 3.2f - oz * 50f; sz = v.Z + oz * 3.2f + ox * 50f;
            inp[0] = PilotInput.Make(0, 0, sx, v.Floor + 4f, sz, 0).WithUse(true).WithDev(GodFreeze, 0, 0);
            Run(r, 30, inp);
            Assert.Greater(g.HoldTicks, 0, "the relay is held");
            Assert.AreEqual(kept, v.HoldTicks, "the door keeps its progress (GDD-D207), not counting");
        }

        // ---- the guards and the site (EX-2, EX-4, AH-6)

        [Test]
        public void TheGuards_TakeTheirPosts_WhenAMechComesNear()
        {
            var r = New(3, 1, HlTune.Seed, false); var g = r.Relays[0];
            Run(r, 2); Assert.IsFalse(g.Posted); Assert.AreEqual(0, r.Garrisons.Count, "nothing until a mech nears");
            r.DevTeleport(r.Mechs[0], g.X + RelayTune.PostR - 5f, g.Z); Run(r, 1);
            Assert.IsTrue(g.Posted);
            Assert.AreEqual(RelayTune.Drones + 1, Guards(r, g), "2 drones and a walker from alert 3");
            foreach (var e in r.Enemies) if (e.Relay) { Assert.IsTrue(e.Trickle, "AH-6: not a wave unit"); Assert.IsFalse(Raid.isWaveUnit(e)); }
        }

        [Test]
        public void TheFirstResponse_LandsAboutFiveSecondsAfterTheAlert_EvenWhenTheGuardsDie()
        {
            var r = New(1, 1, HlTune.Seed, false); var g = r.Relays[0]; At(r, 0, g);
            Run(r, 1, GodFreeze, 0);
            Assert.IsTrue(g.SiteAlerted, "a splice starting wakes the site");
            foreach (var e in r.Enemies) if (e.Relay && e.RespOf < 0) { e.Alive = false; e.Hp = 0; }
            Run(r, (int)(RelayTune.FirstResponse * Hz) - 10, GodFreeze);
            Assert.AreEqual(0, g.Responses);
            Run(r, 20, GodFreeze);
            Assert.AreEqual(1, g.Responses, "about 5 s after the alert");
        }

        [Test]
        public void TheSite_StaysAwake_WhileAMechStandsWithin25m()
        {
            var r = New(1, 1, HlTune.Seed, false); var g = r.Relays[0]; At(r, 0, g);
            Run(r, 1, GodFreeze, 0);
            foreach (var e in r.Enemies) if (e.Relay) { e.Alive = false; e.Hp = 0; }
            r.DevTeleport(r.Mechs[0], g.X + 15f, g.Z);
            Run(r, 25 * Hz, GodFreeze);
            Assert.IsTrue(g.SiteAlerted, "awake past QuietAfter with a mech 15 m out");
            r.DevTeleport(r.Mechs[0], g.X + 80f, g.Z);
            Run(r, 22 * Hz, GodFreeze);
            Assert.IsFalse(g.SiteAlerted, "quiet once nobody is near");
        }

        [Test]
        public void ASite_CallsAtMostFourResponses_AcrossReAlerts()
        {
            var r = New(2, 1, HlTune.Seed, false); var g = r.Relays[0]; At(r, 0, g);   // GDD-D226 (2), (1): alert 1 posts 1 drone, sends 2 a mission and holds the trickle to the first splice; the alert-2 rule here
            Run(r, 1, GodFreeze, 0);
            r.DevTeleport(r.Mechs[0], g.X + 15f, g.Z);
            for (int round = 0; round < 2; round++)
            {
                for (int t = 0; t < 140 * Hz; t++)
                {
                    r.Step(In(r, GodFreeze));
                    foreach (var e in r.Enemies) if (e.Relay && e.RespOf >= 0 && !e.Dropping) { e.Alive = false; e.Hp = 0; }   // shot as they land: the cap never holds them
                }
                r.DevTeleport(r.Mechs[0], g.X + 90f, g.Z); Run(r, 25 * Hz, GodFreeze);   // quiet
                r.DevTeleport(r.Mechs[0], g.X, g.Z, g.Floor); Run(r, 1, GodFreeze, 0);  // a new alert
                r.DevTeleport(r.Mechs[0], g.X + 15f, g.Z);
            }
            Assert.AreEqual(RelayTune.ResponseRaid, g.Responses);
        }

        [Test]
        public void AResponseKill_PaysHalf_WithNoPerfectDouble()
        {
            int Kill(bool relay, Grade grade)
            {
                var r = New(1, 1, HlTune.Seed, false);
                var e = r.SpawnAt(EnemyKind.Drone, false, r.Mechs[0].X + 20f, r.Mechs[0].Z);
                e.Dropping = false; e.Trickle = true; e.Relay = relay; e.RelayOf = relay ? 0 : -1;
                r.hitEnemy(e, 100000f, 0, HitKind.Heavy, grade);
                int n = 0; foreach (var s in r.Scraps) if (s.Source == RaidStats.SrcKill) n += s.Worth;
                return n;
            }
            Assert.Greater(Kill(false, Grade.Perfect), Kill(false, Grade.Good), "a Perfect on a trickle drone pays more");
            Assert.AreEqual(Kill(true, Grade.Good), Kill(true, Grade.Perfect), "on a relay unit it does not");
        }

        [Test]
        public void ARelayKill_PaysNoBandwidth()   // kr0 2026-11-22: "3 none"
        {
            float Bw(bool relay)
            {
                var r = New(1, 1, HlTune.Seed, false); var m = r.Mechs[0];
                var e = r.SpawnAt(EnemyKind.Drone, false, m.X + 20f, m.Z);
                e.Dropping = false; e.Trickle = true; e.Relay = relay; e.RelayOf = relay ? 0 : -1;
                float before = m.Bw.Value;
                r.hitEnemy(e, 100000f, 0, HitKind.Light, Grade.None);
                return m.Bw.Value - before;
            }
            Assert.Greater(Bw(false), 0f, "a trickle drone pays Bandwidth");
            Assert.AreEqual(0f, Bw(true), "a relay unit pays none");
        }

        [Test]
        public void TheActivation_RecallsRelayUnits_WakesNoQuietSite_AndAddsNoCrackdown()
        {
            var r = New(1); ToApproach(r);
            foreach (var g in r.Relays) { r.DevTeleport(r.Mechs[0], g.X + 40f, g.Z); Run(r, 1); }   // posted, quiet
            r.DevSpliceRelays();
            AtTerminal(r, 0); Run(r, 2, GodFreeze);
            int pts = r.CrackdownPts; r.Events.Clear();
            int ticks = 0;
            while (r.Phase == ExtractPhase.Approach && ticks++ < 4 * Hz) r.Step(In(r, GodFreeze, 0));
            Assert.AreEqual(ExtractPhase.Boss, r.Phase);
            Run(r, 2, GodFreeze);
            foreach (var ev in r.Events) Assert.AreNotEqual(HlEv.SiteAlert, ev.Type, "EX-3: no false siren");
            foreach (var e in r.Enemies) Assert.IsFalse(e.Relay && e.Alive, "recalled");
            Assert.LessOrEqual(r.CrackdownPts - pts, HlTune.CrackPerSecond * HlTune.CrackLateMul * 4, "time only");
        }

        [Test]
        public void NoResponseDrops_AfterTheActivation()   // AH-5
        {
            var r = New(1); ToApproach(r);
            var g = r.Relays[0]; At(r, 0, g); Run(r, 1, GodFreeze, 0);   // awake, the first response 5 s out
            r.DevSpliceRelays();
            var gs = r.Garrisons[g.Site];
            AtTerminal(r, 0); r.Events.Clear();
            int ticks = 0;
            while (r.Phase == ExtractPhase.Approach && ticks++ < 4 * Hz)
            {
                if (r.Mechs[0].ActivateT >= r.Rules.ActivateHold - 1.5f * FixedClock.Dt) gs.RespT = 0.5f * FixedClock.Dt;   // a response due on the activation tick
                r.Step(In(r, GodFreeze, 0));
            }
            Assert.IsTrue(gs.RespT > 1f || !gs.Alerted, "pinned");
            int at = -1; for (int i = 0; i < r.Events.Count; i++) if (r.Events[i].Type == HlEv.Activated) at = i;
            Assert.GreaterOrEqual(at, 0);
            Run(r, 40 * Hz, GodFreeze);
            for (int i = at; i < r.Events.Count; i++) Assert.AreNotEqual(HlEv.ResponseDrop, r.Events[i].Type);
        }

        [Test]
        public void RelayGuards_AreNeverWaveUnits()   // AH-6 (GDD-D209: no wave waits on anything, but the guards still never count as the wave): alert 3, 2 drones and a walker each
        {
            var r = New(3);
            r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies();
            foreach (var g in r.Relays) { r.DevTeleport(r.Mechs[0], g.X + 45f, g.Z); Run(r, 1); }
            int guards = 0; foreach (var e in r.Enemies) if (e.Alive && e.Relay) { guards++; Assert.IsFalse(Raid.isWaveUnit(e), "guard " + e.Id); }
            Assert.AreEqual(3 * r.RelaysPlaced, guards);
        }

        [Test]
        public void ADevWaveJump_PostsTheGuardsAgain()   // AH-10
        {
            var r = New(2); var g = r.Relays[0];   // GDD-D226 (2), (1): alert 1 posts 1 drone, sends 2 a mission and holds the trickle to the first splice; the alert-2 rule here
            r.DevTeleport(r.Mechs[0], g.X + 40f, g.Z); Run(r, 1);
            Assert.AreEqual(2, Guards(r, g));
            r.DevJumpWave(4); Assert.AreEqual(0, Guards(r, g));
            Run(r, 1);
            Assert.AreEqual(2, Guards(r, g), "posted again: the mech is still near");
        }

        // ---- the approach trickle and the hunter cap (EX-1, EX-9, EX-11, GF-1)

        [Test]
        public void TheStream_StillLands_WithFourGuardsUp()   // GDD-D229: the Uplink director's stream took the approach trickle's place
        {
            var r = New(2); ToApproach(r, God);   // GDD-D226 (2): alert 1 posts 1 drone; the alert-2 rule here
            foreach (var g in r.Relays) { r.DevTeleport(r.Mechs[0], g.X + 45f, g.Z); Run(r, 1, God); }
            AtTerminal(r, 0);
            int t0 = r.Tick;
            while (r.Tick - t0 < (int)((DirTune.FirstLater + DirTune.AfterFail(2) + 1) * Hz)) r.Step(In(r, GodFreeze));
            int trickle = 0; foreach (var e in r.Enemies) if (e.Alive && e.Stream != 0) trickle++;
            Assert.GreaterOrEqual(trickle, 1);
        }

        [Test]
        public void TheHunterCap_IsFiveAPilotBeforeTheThirdSplice_SixOnTheWalk_NoneAfter()   // GDD-D209 (3): the walk starts at the third splice
        {
            var r = New(1);
            Assert.AreEqual(HunterTune.CapEarly, r.HunterCap);
            ToApproach(r); Assert.AreEqual(HunterTune.CapEarly, r.HunterCap, "the terminal is lit, no splice yet");
            r.DevSpliceRelays(); Assert.AreEqual(HunterTune.CapWalk, r.HunterCap, "every relay spliced");
            AtTerminal(r, 0);
            int ticks = 0; while (r.Phase == ExtractPhase.Approach && ticks++ < 4 * Hz) r.Step(In(r, GodFreeze, 0));
            Assert.AreEqual(int.MaxValue, r.HunterCap);
        }

        [Test]
        public void Hunters_CountPatrolsSquadsRelayUnitsAndTrickle_ButNotTheWaveOrAQuietGuard()
        {
            var r = New(1, 1, HlTune.Seed, false); var m = r.Mechs[0];
            Enemy Spawn() { var e = r.SpawnAt(EnemyKind.Drone, false, m.X + 30f, m.Z); e.Dropping = false; return e; }
            Spawn().Crack = true;                                                         // a patrol
            var sq = Spawn(); sq.Crack = true; sq.Vault = 0;                              // a vault squad drone
            var resp = Spawn(); resp.Relay = true; resp.Trickle = true; resp.RespOf = 0;  // a relay response
            var tr = Spawn(); tr.Trickle = true;                                          // the trickle
            var quiet = Spawn(); quiet.Relay = true; quiet.Trickle = true; quiet.Site = 0; // a guard on its post
            Spawn();                                                                      // a wave drone
            Assert.AreEqual(4, r.Hunters(m));
            quiet.Alerted = true;
            Assert.AreEqual(5, r.Hunters(m)); Assert.AreEqual(0, r.HunterRoom(m));
        }

        [Test]
        public void AFullPilot_GetsNoPatrol()
        {
            var r = New(1, 1, HlTune.Seed, false); var m = r.Mechs[0];
            for (int k = 0; k < HunterTune.CapEarly; k++) { var e = r.SpawnAt(EnemyKind.Drone, false, m.X + 30f + 3 * k, m.Z); e.Dropping = false; e.Trickle = true; }
            r.DevCrackdown(HlTune.CrackTierAt(5));
            r.Events.Clear();
            Run(r, 40 * Hz, God);
            foreach (var ev in r.Events) Assert.AreNotEqual(HlEv.CrackdownDrop, ev.Type);
        }

        [Test]
        public void ACoopSplit_PutsAtMostSixOnTheLonePilot_AndTheTrickleOnThePartner()
        {
            var r = New(1, 2); ToApproach(r, God); r.DevSpliceRelays();   // GDD-D209: the walk's cap of 6 holds from the third splice
            var lone = r.Mechs[0]; var w = r.Level.Route[r.Level.Route.Length - 5];
            r.DevTeleport(lone, w[0], w[2]); AtTerminal(r, 1);   // the lone pilot on the plaza, the partner at the terminal
            for (int k = 0; k < HunterTune.CapWalk; k++) { var e = r.SpawnAt(EnemyKind.Drone, false, lone.X + 20f + 2 * k, lone.Z); e.Dropping = false; e.Crack = true; e.Trickle = true; }
            Assert.AreEqual(0, r.HunterRoom(lone));
            Assert.AreSame(r.Mechs[1], r.trickleTarget(), "EX-11: the less pressed pilot");
            r.DevCrackdown(HlTune.CrackTierAt(5));
            int most = 0;
            for (int t = 0; t < 60 * Hz; t++)
            {
                r.Step(In(r, God));
                most = Math.Max(most, r.Hunters(lone));
            }
            Assert.LessOrEqual(most, HunterTune.CapWalk);
        }

        // ---- the relays build audit (exploit-hunter 2026-11-22, coordinator's calls)

        [Test]
        public void EX1_PostedGuardsNearAPilot_TakeItsRoomForLandings()
        {
            var r = New(2, 1, HlTune.Seed, false); var g = r.Relays[0]; var m = r.Mechs[0];   // GDD-D226 (2), (1): alert 1 posts 1 drone, sends 2 a mission and holds the trickle to the first splice; the alert-2 rule here
            r.DevTeleport(m, g.X + 40f, g.Z); Run(r, 1);   // posted, out of their sight
            int posted = r.PostedGuardsNear(m);
            Assert.GreaterOrEqual(posted, 2, "this relay's two drones (the other site may stand within 60 m too)");
            for (int k = 0; k < 3; k++) { var e = r.SpawnAt(EnemyKind.Drone, false, m.X + 3f * k, m.Z + 20f); e.Dropping = false; e.Crack = true; e.Trickle = true; }
            Assert.AreEqual(3, r.Hunters(m), "the guards on post are not hunting");
            Assert.AreEqual(HunterTune.CapEarly - 3 - posted, r.HunterRoom(m), "the cap less the hunters less the guards on post");
            Assert.LessOrEqual(r.HunterRoom(m), 0);
        }

        [Test]
        public void EX1_ASoloPilotOnTheWalkAtAlert3_NeverPassesSix_PlusTheGuardsNearIt()
        {
            var r = New(3); ToApproach(r, God); var m = r.Mechs[0]; var g = r.Relays[0];
            r.DevTeleport(m, g.X + 10f, g.Z);
            r.DevCrackdown(HlTune.CrackTierAt(5));
            int worst = int.MinValue;
            for (int t = 0; t < 90 * Hz; t++)
            {
                r.Step(In(r, God));
                int guards = 0; foreach (var e in r.Enemies) if (e.Alive && e.Relay && e.Site >= 0 && e.RespOf < 0 && (e.X - m.X) * (e.X - m.X) + (e.Z - m.Z) * (e.Z - m.Z) <= 60f * 60f) guards++;
                worst = Math.Max(worst, r.Hunters(m) - guards);
            }
            Assert.LessOrEqual(worst, HunterTune.CapWalk);
        }

        [Test]
        public void EX2_WhenAPilotGoesDown_TheSurvivorShedsTheExtraHuntersToSix()
        {
            var r = New(1, 2); ToApproach(r, GodFreeze);
            var a = r.Mechs[0]; var b = r.Mechs[1]; var w = r.Level.Route[r.Level.Route.Length - 5];
            r.DevTeleport(a, w[0], w[2]); AtTerminal(r, 1);
            foreach (var q in new[] { a, b })
                for (int k = 0; k < HunterTune.CapWalk; k++) { var e = r.SpawnAt(EnemyKind.Drone, false, q.X + 15f + 2f * k, q.Z); e.Dropping = false; e.Crack = true; e.Trickle = true; r.chargeHunter(e); }
            Assert.AreEqual(HunterTune.CapWalk, r.Hunters(a)); Assert.AreEqual(HunterTune.CapWalk, r.Hunters(b));
            b.Dead = true;
            Assert.AreEqual(2 * HunterTune.CapWalk, r.Hunters(a), "the downed pilot's hunters now count on the survivor");
            Run(r, 2 * Hz, GodFreeze);
            Assert.LessOrEqual(r.Hunters(a), HunterTune.CapWalk, "lifted off to the cap");
            Assert.AreEqual(HunterTune.CapWalk, r.Hunters(a), "its own stay");
        }

        [Test]
        public void EX3_AVaultSquadUnit_LandsOnlyWhereThePilotItWouldHuntHasRoom()
        {
            var r = New(1, 2, HlTune.Seed, false); var a = r.Mechs[0]; var b = r.Mechs[1]; var v = r.Vaults[0];
            r.DevTeleport(a, v.X, v.Z, v.Floor); r.DevTeleport(b, v.X + 45f, v.Z);
            for (int k = 0; k < HunterTune.CapEarly; k++) { var e = r.SpawnAt(EnemyKind.Drone, false, b.X + 2f * k, b.Z + 10f); e.Dropping = false; e.Crack = true; e.Trickle = true; }
            Assert.AreEqual(0, r.HunterRoom(b));
            int landed = 0;
            for (int k = 0; k < 40; k++)
                if (r.landSquad(v.Index, 0, false, 1))
                    foreach (var e in r.Enemies) if (e.Vault == v.Index && e.Alive) { Assert.AreSame(a, r.HuntedAt(e.X, e.Z), "never onto the full pilot"); }
            foreach (var e in r.Enemies) if (e.Vault == v.Index) landed++;
            Assert.AreEqual(0, r.HunterRoom(b) > 0 ? -1 : 0);
            Assert.Greater(landed, 0, "it lands near the pilot with room");
        }

        // ---- the fail-safe (EX-5, EX-7, AH-1 to AH-4)

        [Test]
        public void RubbleThreeMetresUp_WithinReach_ReSeatsIt()   // AH-1
        {
            var r = New(1, 1, HlTune.Seed, false); var g = r.Relays[0];
            g.HoldTicks = 60;
            int cx = (int)Math.Floor(g.X), cz = (int)Math.Floor(g.Z), fy = (int)g.Floor;
            // 10 m round it (kr0 2026-12-09: the slum-roof relay's roof is 17 x 14 m now, so 6 m left open roof a jet could still come from)
            for (int z = cz - 10; z <= cz + 10; z++)
                for (int x = cx - 10; x <= cx + 10; x++)
                    if (x != cx || z != cz) for (int y = fy; y < fy + 3; y++) r.District.Grid.Set(x, y, z, Ink.Slate);
            r.District.NavDirty.Add(new[] { cx - 12, cz - 12, cx + 12, cz + 12 });
            Run(r, 6 * Hz, GodFreeze);
            Assert.IsTrue(g.Spliced && g.Cut, "unspliceable and no fallback (GDD-D197): counted spliced");
        }

        [Test]
        public void ARoofWithoutItsFloor_ReSeatsAtOnce()   // AH-3
        {
            var r = New(2, 1, SeedWith(2, RelayKind.Roof), false); var g = Of(r, RelayKind.Roof);
            Run(r, 1, GodFreeze);
            Undermine(r, g.X, g.Floor, g.Z);
            Run(r, 2, GodFreeze);
            Assert.IsTrue(g.Cut, "the floor is gone: no 3 s wait, and no fallback (GDD-D197): counted spliced");
        }

        [Test]
        public void ARoofOutOfTheRaidsJet_IsUnreachable()   // AH-3: the raid's own jet numbers
        {
            var low = new HlMoveTune(); low.JetVy *= 0.5f;
            var spec = RaidSpec.Uplink(2); int seed = SeedWith(2, RelayKind.Roof);
            var r = new Raid(spec, seed, 1, false, seed, null, null, null, null, low); var g = Of(r, RelayKind.Roof);
            Run(r, 6 * Hz, GodFreeze);
            Assert.IsTrue(g.Cut, "a lower jet cannot reach it: no fallback (GDD-D197), counted spliced");
        }

        [Test]
        public void AFullyCutChain_CountsAsSpliced()
        {
            var r = New(1, 1, HlTune.Seed, false); var g = r.Relays[0];
            for (int k = 0; k * 3 + 2 < g.Fall.Length; k++) Undermine(r, g.Fall[3 * k] + 0.5f, g.Fall[3 * k + 1], g.Fall[3 * k + 2] + 0.5f);
            Undermine(r, g.X, g.Floor, g.Z);
            Run(r, 2, GodFreeze);
            Assert.IsTrue(g.Spliced); Assert.IsTrue(g.Cut); Assert.AreEqual(1, r.RelaysCut);
        }

        [Test]
        public void ACollapseElsewhere_MovesNoRelay()   // AH-2: the rebake reuses node ids
        {
            var r = New(1, 1, HlTune.Seed, false);
            var ins = r.Level.Route[1];
            Cut(r, ins[0] - 6, 0, ins[2] + 14, ins[0] + 6, 0, ins[2] + 26);
            Run(r, 7 * Hz, GodFreeze);
            foreach (var g in r.Relays) { Assert.AreEqual(0, g.Moves); Assert.AreEqual(-1, g.UnreachSince); Assert.IsFalse(g.Spliced); }
        }

        [Test]
        public void ACutTerminal_SplicesNothing()   // AH-4: the mechs seed the walk too
        {
            var r = New(1, 1, HlTune.Seed, false);
            Undermine(r, r.ExtractX, r.ExtractY + 1, r.ExtractZ);
            Run(r, 7 * Hz, GodFreeze);
            foreach (var g in r.Relays) { Assert.IsFalse(g.Spliced); Assert.AreEqual(0, g.Moves); }
        }

        [Test]
        public void WithNoMechAlive_TheFailSafeWaits()   // AH-4
        {
            var r = New(1, 1, HlTune.Seed, false); var g = r.Relays[0];
            r.Mechs[0].Dead = true;
            Undermine(r, g.X, g.Floor, g.Z);
            for (int t = 0; t < 7 * Hz; t++) r.Step(new PilotInput[1]);
            Assert.IsFalse(g.Spliced); Assert.AreEqual(0, g.Moves);
        }

        // ---- the walk

        [Test]
        public void TheTrail_StartsTheShortestWholeTour_WithTodaysCubeTotal()   // GF-4 (2026-11-23): was the nearest relay first
        {
            int Cubes(Raid x) { int n = 0; foreach (var s in x.Scraps) if (s.Source == RaidStats.SrcKill) n += s.Worth; return n; }
            var open = New(1); open.DevSpliceRelays(); ToApproach(open);
            var locked = New(1); ToApproach(locked);
            Assert.GreaterOrEqual(locked.TrailGoalRelay, 0, "the first leg goes to a relay");
            // the first stop of the shortest plan walk over every order, from the mech to the terminal (the sim's own rule, by brute force here)
            var m = locked.Mechs[0]; var rs = new List<Relay>(locked.Relays); float best = float.MaxValue; int first = -1;
            float D(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
            void Try(List<Relay> left, float x, float z, float len, int head)
            {
                if (left.Count == 0) { len += D(x, z, locked.ExtractX, locked.ExtractZ); if (len < best - 1e-3f) { best = len; first = head; } return; }
                for (int i = 0; i < left.Count; i++) { var g = left[i]; var rest = new List<Relay>(left); rest.RemoveAt(i); Try(rest, g.X, g.Z, len + D(x, z, g.X, g.Z), head < 0 ? g.Index : head); }
            }
            Try(rs, m.X, m.Z, 0f, -1);
            Assert.AreEqual(first, locked.TrailGoalRelay, "the shortest whole tour's first relay");
            Assert.Less(Cubes(locked), Cubes(open), "one leg of the total");
            locked.DevSpliceRelays();
            Assert.AreEqual(-1, locked.TrailGoalRelay, "the last leg goes to the terminal");
            Assert.AreEqual(Cubes(open), Cubes(locked), "the same cubes in all");
        }

        // ---- co-op and determinism

        [Test]
        public void ACoopPair_HashesAlike_AfterTheFailSafeGivesUpARelay()   // AH-8
        {
            Raid Make()
            {
                var r = New(2, 2, HlTune.Seed, false); var g = r.Relays[0];
                r.DevTeleport(r.Mechs[1], g.X + 45f, g.Z);
                Run(r, 1, GodFreeze);
                Undermine(r, g.X, g.Floor, g.Z);
                Run(r, 3 * Hz, GodFreeze);
                return r;
            }
            var a = Make(); var b = Make();
            Assert.IsTrue(a.Relays[0].Cut, "the fail-safe gave it up (no fallback since GDD-D197)");
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }

        [Test]
        public void AnUntouchedRaid_HashesAsTheSameRaidWithNoRelays_ATouchedOneDoesNot()   // review R6
        {
            var a = New(1, 1, HlTune.Seed, false); var b = New(1, 1, HlTune.Seed, false);
            b.Level.Marks.RemoveAll(m => m.Kind == MarkKind.Relay);   // b is the district before GDD-D167 (no relay at all)
            Assert.AreEqual(0, b.RelaysPlaced); Assert.AreEqual(Hardlight.Gen.Maps.AuthoredMap.LoadCached("undercity").Relays.Count, a.RelaysPlaced);
            Run(a, 10 * Hz); Run(b, 10 * Hz);
            Assert.AreEqual(0, a.Garrisons.Count, "no site until a mech nears");
            Assert.AreEqual(b.StateHash(), a.StateHash(), "relays nobody nears move no hash");
            a.DevSpliceRelay(1);
            Assert.AreNotEqual(b.StateHash(), a.StateHash(), "a touched relay does");
        }

        [Test]
        public void R3_AResponseDrone_NeverStaysOnAFullPartner()
        {
            var r = New(1, 2, HlTune.Seed, false); var a = r.Mechs[0]; var b = r.Mechs[1]; var g = r.Relays[0];
            At(r, 0, g); r.DevTeleport(b, g.X + 55f, g.Z);
            for (int k = 0; k < HunterTune.CapEarly; k++) { var e = r.SpawnAt(EnemyKind.Drone, false, b.X + 2f * k, b.Z + 8f); e.Dropping = false; e.Crack = true; e.Trickle = true; }
            Run(r, 1, GodFreeze, 0);   // the splice wakes the site; A at the relay has room, so the clock runs
            Assert.IsTrue(g.SiteAlerted);
            int responses = 0;
            for (int t = 0; t < 100 * Hz; t++)
            {
                r.Step(In(r, GodFreeze));
                foreach (var e in r.Enemies) if (e.Alive && e.Relay && e.RespOf >= 0) Assert.AreSame(a, r.HuntedAt(e.X, e.Z), "a living response hunts the pilot with room");
                responses = g.Responses;
            }
            Assert.Greater(responses, 0, "responses still came");
        }

        // ---- the autopilot (AH-7)

        // Review R7, GDD-D197: from the wave-4 clear the autopilot splices the map's 3 relays and activates (measured 2026-11-23 with 6: all 6
        // spliced at about 290 s, the terminal at about 510 s, 30,000 ticks and about 3 minutes of CPU a raid). The map is the same for every
        // seed, so one raid an alert; Explicit, because it runs for minutes (it ran 60 raids to their cap before D197: the batch runners hung).
        [Test, Explicit("about 3 minutes a raid: run by hand"), Category("Slow")]
        public void TheAutopilot_ActivatesWithin600s_AtEachAlert()
        {
            var late = new List<string>();
            foreach (int alert in new[] { 1, 2, 3 })
            {
                var r = New(alert, 1, HlTune.Seed); ToApproach(r, God);
                var ap = new HlAutopilot(0); int ticks = 0;
                while (r.Phase == ExtractPhase.Approach && r.State == RaidState.Playing && ticks++ < 600 * Hz) r.Step(new[] { ap.Next(r).WithDev(God, 0, 0) });
                if (r.Phase < ExtractPhase.Boss) late.Add($"alert {alert} (needs {r.RelaysNeeded})");
            }
            Assert.IsEmpty(late, "not activated within 600 s: " + string.Join(", ", late));
        }

        // The autopilot's first splice comes within 60 s of the wave-4 clear (the nearest relay first): the quick check the batch runs.
        [Test]
        public void TheAutopilot_SplicesItsFirstRelay_Within60s()
        {
            var r = New(2, 1, HlTune.Seed); ToApproach(r, God);
            var ap = new HlAutopilot(0); int ticks = 0;
            while (r.RelaysSpliced == 0 && r.Phase == ExtractPhase.Approach && ticks++ < 60 * Hz) r.Step(new[] { ap.Next(r).WithDev(God, 0, 0) });
            Assert.GreaterOrEqual(r.RelaysSpliced, 1, "a relay spliced within 60 s");
        }

        // Foundry M7b and kr0 2026-11-23 (3 relays every Uplink): from the wave-4 clear on foundry.json the autopilot's relay legs reach a relay
        // within 90 s (the quick check), and (Explicit, minutes) splice all 3, the scrap-yard deck roof by its jet (the furnace catwalk until 2026-11-24) and the one under the plate
        // gantry included, before the terminal opens. GF-2 per-leg log, 2026-11-24 (GF-4/5 on, the smelter relay moved to 144,335): roof 35 s, smelter
        // 56 s, gantry 22 s, terminal 63 s; open at 113 s, activated at 176 s (203 s before the move, 265 s before GF-4), 1,272 m walked.
        static Raid Foundry(int alert = 2) => new Raid(RaidSpec.Uplink(alert).With(s => s.Profile = ProfileId.FoundryBelt), 77, 1, true, 4242);

        // GDD-D199 (kr0 2026-11-23, "Make relay spots unbreakable"; exploit EX-1/EX-2): sustained fire on the chunk under each Foundry relay
        // (the roof relay's deck) and on every chunk over it (the plate gantry's slab) brings none of them down, and no
        // relay is cut: each still has to be spliced.
        [Test]
        public void TheFoundrysRelaySpots_SurviveSustainedFire_AndNoRelayIsCut()
        {
            var r = Foundry(); Run(r, 2, GodFreeze);
            var d = r.District; int hit = 0;
            foreach (var g in r.Relays)
            {
                int cx = (int)Math.Floor(g.X), cz = (int)Math.Floor(g.Z);
                for (int y = Math.Max(1, (int)g.Floor - 1); y < d.Grid.H; y++)
                {
                    var c = d.ChunkAtCell(cx, y, cz);
                    if (c == null || c.Kind == ChunkKind.Ground) continue;
                    for (int k = 0; k < 20; k++) { int i = c.Cells[0], W = d.Grid.W, D = d.Grid.D; d.Damage(i % W, i / (W * D), (i / W) % D, c.MaxHp + 1f, 0); }
                    d.Break(c); hit++;
                    Assert.AreEqual(ChunkState.Standing, c.State, $"relay {g.Index} ({g.Kind}): the chunk at y {y} stands");
                }
            }
            Assert.Greater(hit, 1, "the catwalk under the roof relay and the gantry slab over the under relay were hit");
            Run(r, 5 * Hz, GodFreeze);
            Assert.AreEqual(0, r.RelaysCut, "no relay cut (counted spliced)");
            foreach (var g in r.Relays) Assert.IsFalse(g.Spliced, $"relay {g.Index} still needs its splice");
        }

        [Test]
        public void TheAutopilot_SplicesAFoundryRelay_Within90s()
        {
            var r = Foundry(); ToApproach(r, God); Assert.IsTrue(r.RelaysLocked);
            // break plan F1/F2 (2026-11-23): the roof relay stays a Roof relay with a jet, and nothing is cut at the drop
            bool roof = false; foreach (var x in r.Relays) if (x.Kind == RelayKind.Roof && x.HasJet) roof = true;
            Assert.IsTrue(roof, "the roof relay (the scrap-yard deck since 2026-11-24) is a Roof relay with its jet cell");
            Assert.AreEqual(0, r.RelaysCut, "no relay cut (counted spliced) at the wave-4 clear");
            var ap = new HlAutopilot(0); int ticks = 0;
            while (r.RelaysSpliced == 0 && r.Phase == ExtractPhase.Approach && ticks++ < 90 * Hz) r.Step(new[] { ap.Next(r).WithDev(God, 0, 0) });
            Assert.GreaterOrEqual(r.RelaysSpliced, 1, $"a Foundry relay spliced within 90 s (after {ticks / Hz} s)");
        }

        [Test, Explicit("minutes: run by hand"), Category("Slow")]
        public void TheAutopilot_SplicesTheFoundrysThreeRelays_ThenActivates()
        {
            var r = Foundry(); ToApproach(r, God);
            var ap = new HlAutopilot(0); int ticks = 0, firstOpen = -1, spliced = 0, legStart = 0;
            var legs = new System.Text.StringBuilder(); float lx = r.Mechs[0].X, lz = r.Mechs[0].Z, walked = 0f, legWalk = 0f;
            while (r.Phase == ExtractPhase.Approach && r.State == RaidState.Playing && ticks++ < 600 * Hz)
            {
                r.Step(new[] { ap.Next(r).WithDev(God, 0, 0) });
                var p = r.Mechs[0]; float d = (float)Math.Sqrt((p.X - lx) * (p.X - lx) + (p.Z - lz) * (p.Z - lz)); walked += d; legWalk += d; lx = p.X; lz = p.Z;
                if (r.RelaysSpliced > spliced)   // GF-2: a leg ends at each splice
                {
                    spliced = r.RelaysSpliced; int k = r.LastSpliceRelay;
                    legs.Append($" leg {spliced} to relay {k} ({r.Relays[k].Kind}) {(ticks - legStart) / (float)Hz:0} s, {legWalk:0} m walked;");
                    legStart = ticks; legWalk = 0f;
                }
                if (firstOpen < 0 && !r.RelaysLocked) firstOpen = ticks;
            }
            legs.Append($" last leg to the terminal {(ticks - legStart) / (float)Hz:0} s, {legWalk:0} m walked; total {walked:0} m");
            TestContext.WriteLine($"FOUNDRY AUTOPILOT spliced {r.RelaysSpliced}/{r.RelaysPlaced} cut {r.RelaysCut} open at {firstOpen / Hz} s, phase {r.Phase} at {ticks / Hz} s;{legs}");
            Assert.AreEqual(3, r.RelaysPlaced);
            Assert.AreEqual(0, r.RelaysCut, "spliced, none cut (break plan F2)");
            Assert.AreEqual(0, r.RelaysNeeded, "every relay spliced");
            Assert.AreEqual(ExtractPhase.Boss, r.Phase, $"activated (after {ticks / Hz} s)");
        }

        // The whole tour at alert 2, the roof relay included (GDD-D197: the map's 3 relays across the map; with 6 it took about 510 s to the activation): Explicit, minutes long.
        [Test, Explicit("about 3 minutes: run by hand"), Category("Slow")]
        public void TheAutopilot_SplicesTheRelays_ThenActivates()
        {
            var r = New(2, 1, SeedWith(2, RelayKind.Roof)); ToApproach(r, God);
            var ap = new HlAutopilot(0);
            int ticks = 0;
            while (r.Phase == ExtractPhase.Approach && ticks++ < 600 * Hz)
            {
                var inp = ap.Next(r).WithDev(God, 0, 0);
                r.Step(new[] { inp });
            }
            Assert.AreEqual(0, r.RelaysNeeded, "spliced");
            Assert.AreEqual(ExtractPhase.Boss, r.Phase, $"activated (after {ticks / Hz} s)");
        }
    }
}
