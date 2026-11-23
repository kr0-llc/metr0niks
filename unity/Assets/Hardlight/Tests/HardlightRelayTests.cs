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

        // A district seed whose relays at this alert include a relay of kind k (Gen only, cached).
        static readonly Dictionary<(int, RelayKind), int> seedOf = new Dictionary<(int, RelayKind), int>();
        static int SeedWith(int alert, RelayKind k)
        {
            if (seedOf.TryGetValue((alert, k), out int s)) return s;
            for (int seed = 1; seed <= 60; seed++)
                foreach (var m in RelaySites.At(RaidGen.Generate(seed), alert))
                    if (RelaySites.KindOf(m) == k) { seedOf[(alert, k)] = seed; return seed; }
            Assert.Fail($"no seed with a {k} relay at alert {alert}");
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

        // GDD-D180 (3): alert 3's relays stand twice the guards' post radius apart, so splicing one never wakes or posts another's guards.
        [Test]
        public void Alert3Spacing_IsTwiceThePostRadius()
        {
            Assert.GreaterOrEqual(RelaySites.Apart3, 2 * RelayTune.PostR);
            Assert.GreaterOrEqual(RelaySites.Apart3Relaxed, RelayTune.PostR + 40f, "relaxed it still clears one post radius with room to spare");
        }

        [Test]
        public void TheLock_CountsThePlacedRelays()
        {
            var a1 = New(1); var a3 = New(3);
            Assert.AreEqual(2, a1.RelaysPlaced); Assert.AreEqual(2, a1.RelaysRequired);
            Assert.AreEqual(3, a3.RelaysPlaced); Assert.AreEqual(2, a3.RelaysRequired, "alert 3: any 2 of 3");
            Assert.IsTrue(a1.RelaysLocked);
        }

        [Test]
        public void TheFoundryUplink_HasNoRelays_AndAnOpenTerminal()
        {
            var r = new Raid(RaidSpec.Uplink(2).With(s => s.Profile = ProfileId.FoundryBelt), 77, 1, true, 4242);
            Assert.AreEqual(0, r.RelaysPlaced); Assert.IsFalse(r.RelaysLocked);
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
        public void Alert3_OpensAfterAnyTwoOfThree()
        {
            var r = New(3);
            r.DevSpliceRelay(2); Assert.IsTrue(r.RelaysLocked);
            r.DevSpliceRelay(0); Assert.IsFalse(r.RelaysLocked, "two of three open it");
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
        public void SplicingAtWave1_Counts()
        {
            var r = New(1); var g = r.Relays[0]; At(r, 0, g);
            Run(r, Need + 2, GodFreeze, 0);
            Assert.AreEqual(1, r.Wave); Assert.AreEqual(ExtractPhase.Waves, r.Phase);
            Assert.IsTrue(g.Spliced); Assert.AreEqual(1, r.RelaysNeeded);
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
            r.DevTeleport(m, g.JetX, g.JetZ, g.Floor - 4f); m.Grounded = false;
            Assert.IsFalse(r.InRelayReach(m, g), "feet 4 m under the roof");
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

        [Test]
        public void TheNearestHoldTarget_Wins_OneEMovesOneTarget()
        {
            var r = New(1, 1, HlTune.Seed, false); var v = r.Vaults[0]; var g = r.Relays[0];
            var grid = r.District.Grid; int cx = (int)Math.Floor(v.X), cz = (int)Math.Floor(v.Z), cy = (int)v.Floor + 1;
            float ox = grid.Get(cx + 1, cy, cz) != 0 ? -1 : grid.Get(cx - 1, cy, cz) != 0 ? 1 : 0, oz = ox != 0 ? 0 : grid.Get(cx, cy, cz + 1) != 0 ? -1 : 1;   // out of the door's wall
            g.X = v.X + ox * 4f; g.Z = v.Z + oz * 4f; g.Floor = v.Floor;   // a relay 4 m out from a vault door (a re-seat that broke the rule)
            var m = r.Mechs[0]; r.DevTeleport(m, v.X + ox * 1.5f, v.Z + oz * 1.5f, v.Floor);
            var inp = In(r, GodFreeze, 0);
            r.Step(inp);
            Assert.AreEqual(Raid.HoldVault, r.HoldTarget(0, inp, out int idx)); Assert.AreEqual(v.Index, idx);
            Run(r, 30, inp);
            Assert.Greater(v.HoldTicks, 0); Assert.AreEqual(0, g.HoldTicks, "the relay waits");
            r.DevTeleport(m, v.X + ox * 3.2f, v.Z + oz * 3.2f, v.Floor);
            Run(r, 30, inp);
            Assert.Greater(g.HoldTicks, 0); Assert.AreEqual(0, v.HoldTicks, "the door restarts, the relay is held");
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
            var r = New(1, 1, HlTune.Seed, false); var g = r.Relays[0]; At(r, 0, g);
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
        public void RelayGuards_NeverHoldAWaveOpen()   // AH-6: wave 4 clears with all 9 guards up at alert 3
        {
            var r = New(3);
            r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies();
            var hold = r.SpawnAt(EnemyKind.Walker, false, r.Mechs[0].X + 30f, r.Mechs[0].Z);   // one wave unit holds wave 4 open while the guards post
            foreach (var g in r.Relays) { r.DevTeleport(r.Mechs[0], g.X + 45f, g.Z); Run(r, 1); }
            Assert.AreEqual(ExtractPhase.Waves, r.Phase);
            hold.Alive = false; hold.Hp = 0;
            int guards = 0; foreach (var e in r.Enemies) if (e.Alive && e.Relay) guards++;
            Assert.AreEqual(9, guards);
            Run(r, 2);
            Assert.AreEqual(ExtractPhase.Approach, r.Phase);
        }

        [Test]
        public void ADevWaveJump_PostsTheGuardsAgain()   // AH-10
        {
            var r = New(1); var g = r.Relays[0];
            r.DevTeleport(r.Mechs[0], g.X + 40f, g.Z); Run(r, 1);
            Assert.AreEqual(2, Guards(r, g));
            r.DevJumpWave(4); Assert.AreEqual(0, Guards(r, g));
            Run(r, 1);
            Assert.AreEqual(2, Guards(r, g), "posted again: the mech is still near");
        }

        // ---- the approach trickle and the hunter cap (EX-1, EX-9, EX-11, GF-1)

        [Test]
        public void TheApproachTrickle_StillDrops_WithFourGuardsUp()
        {
            var r = New(1); ToApproach(r, God);
            foreach (var g in r.Relays) { r.DevTeleport(r.Mechs[0], g.X + 45f, g.Z); Run(r, 1, God); }
            AtTerminal(r, 0);
            int t0 = r.PhaseTick;
            while (r.Tick - t0 < (int)((r.Rules.ApproachGrace + r.Rules.ApproachEvery + 1) * Hz)) r.Step(In(r, GodFreeze));
            int trickle = 0; foreach (var e in r.Enemies) if (e.Alive && e.Trickle && !e.Relay && !e.Crack) trickle++;
            Assert.GreaterOrEqual(trickle, 1);
        }

        [Test]
        public void TheHunterCap_IsFiveAPilotBeforeWave4_SixOnTheWalk_NoneAfter()
        {
            var r = New(1);
            Assert.AreEqual(HunterTune.CapEarly, r.HunterCap);
            ToApproach(r); Assert.AreEqual(HunterTune.CapWalk, r.HunterCap);
            r.DevSpliceRelays(); AtTerminal(r, 0);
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
            r.DevCrackdown(HlTune.CrackTiers[HlTune.CrackTiers.Length - 1]);
            r.Events.Clear();
            Run(r, 40 * Hz, God);
            foreach (var ev in r.Events) Assert.AreNotEqual(HlEv.CrackdownDrop, ev.Type);
        }

        [Test]
        public void ACoopSplit_PutsAtMostSixOnTheLonePilot_AndTheTrickleOnThePartner()
        {
            var r = New(1, 2); ToApproach(r, God);
            var lone = r.Mechs[0]; var w = r.Level.Route[r.Level.Route.Length - 5];
            r.DevTeleport(lone, w[0], w[2]); AtTerminal(r, 1);   // the lone pilot on the plaza, the partner at the terminal
            for (int k = 0; k < HunterTune.CapWalk; k++) { var e = r.SpawnAt(EnemyKind.Drone, false, lone.X + 20f + 2 * k, lone.Z); e.Dropping = false; e.Crack = true; e.Trickle = true; }
            Assert.AreEqual(0, r.HunterRoom(lone));
            Assert.AreSame(r.Mechs[1], r.trickleTarget(), "EX-11: the less pressed pilot");
            r.DevCrackdown(HlTune.CrackTiers[HlTune.CrackTiers.Length - 1]);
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
            var r = New(1, 1, HlTune.Seed, false); var g = r.Relays[0]; var m = r.Mechs[0];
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
            r.DevCrackdown(HlTune.CrackTiers[HlTune.CrackTiers.Length - 1]);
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
            for (int z = cz - 6; z <= cz + 6; z++)
                for (int x = cx - 6; x <= cx + 6; x++)
                    if (x != cx || z != cz) for (int y = fy; y < fy + 3; y++) r.District.Grid.Set(x, y, z, Ink.Slate);
            r.District.NavDirty.Add(new[] { cx - 8, cz - 8, cx + 8, cz + 8 });
            Run(r, 6 * Hz, GodFreeze);
            Assert.AreEqual(1, g.Moves, "unspliceable: moved");
            Assert.AreEqual(RelayKind.Street, g.Kind); Assert.AreEqual(60, g.HoldTicks, "progress kept");
        }

        [Test]
        public void AStreetRelayHome_BuriedInRubble_ReSeatsAndStillShowsRelayMoved()   // GDD-D180: a Street home re-seats on a Street fallback cell
        {
            var r = New(1, 1, SeedWith(1, RelayKind.Street), false); var g = Of(r, RelayKind.Street);
            Assert.IsNotNull(g); Assert.AreEqual(RelayKind.Street, g.HomeKind);
            g.HoldTicks = 60; float ox = g.X, oz = g.Z;
            int cx = (int)Math.Floor(g.X), cz = (int)Math.Floor(g.Z), fy = (int)g.Floor;
            for (int z = cz - 6; z <= cz + 6; z++)
                for (int x = cx - 6; x <= cx + 6; x++)
                    if (x != cx || z != cz) for (int y = fy; y < fy + 3; y++) r.District.Grid.Set(x, y, z, Ink.Slate);
            r.District.NavDirty.Add(new[] { cx - 8, cz - 8, cx + 8, cz + 8 });
            Run(r, 6 * Hz, GodFreeze);
            Assert.AreEqual(1, g.Moves, "moved");
            Assert.AreEqual(RelayKind.Street, g.Kind); Assert.AreEqual(RelayKind.Street, g.HomeKind);
            Assert.GreaterOrEqual(g.MovedTick, 0, "RELAY MOVED is event driven: it fires from a Street home");
            Assert.AreEqual(ox, g.OldX, "the ghost shows where it stood"); Assert.AreEqual(oz, g.OldZ);
            Assert.AreEqual(60, g.HoldTicks, "progress kept");
        }

        [Test]
        public void ABuriedUnderRelay_ReSeats_WithItsSiteAndGuards()
        {
            var r = New(1, 1, SeedWith(1, RelayKind.Under), false); var g = Of(r, RelayKind.Under);
            r.DevTeleport(r.Mechs[0], g.X + 45f, g.Z); Run(r, 1, GodFreeze);
            Assert.AreEqual(2, Guards(r, g));
            int cx = (int)Math.Floor(g.X), cz = (int)Math.Floor(g.Z), fy = (int)g.Floor;
            Cut(r, cx - 4, fy, cz - 4, cx + 4, fy + 6, cz + 4, Ink.Slate);
            Run(r, 6 * Hz, GodFreeze);
            Assert.AreEqual(1, g.Moves);
            Assert.AreEqual(2, Guards(r, g), "moved, never added");
            var site = r.Garrisons[g.Site]; Assert.AreEqual(g.X, site.X); Assert.AreEqual(g.Z, site.Z);
            foreach (var e in r.Enemies) if (e.Relay && e.RelayOf == g.Index) Assert.Less(Math.Sqrt((e.X - g.X) * (e.X - g.X) + (e.Z - g.Z) * (e.Z - g.Z)), RelayTune.PostOff + 1.5f);
            Assert.AreEqual(r.Tick - g.MovedTick < 6 * Hz, true);
        }

        [Test]
        public void ARoofWithoutItsFloor_ReSeatsAtOnce()   // AH-3
        {
            var r = New(2, 1, SeedWith(2, RelayKind.Roof), false); var g = Of(r, RelayKind.Roof);
            Run(r, 1, GodFreeze);
            Undermine(r, g.X, g.Floor, g.Z);
            Run(r, 2, GodFreeze);
            Assert.AreEqual(1, g.Moves, "the floor is gone: no 3 s wait");
            Assert.AreEqual(RelayKind.Street, g.Kind);
        }

        [Test]
        public void ARoofOutOfTheRaidsJet_IsUnreachable()   // AH-3: the raid's own jet numbers
        {
            var low = new HlMoveTune(); low.JetVy *= 0.5f;
            var spec = RaidSpec.Uplink(2); int seed = SeedWith(2, RelayKind.Roof);
            var r = new Raid(spec, seed, 1, false, seed, null, null, null, null, low); var g = Of(r, RelayKind.Roof);
            Run(r, 6 * Hz, GodFreeze);
            Assert.AreEqual(1, g.Moves, "a lower jet cannot reach it: moved to the street");
        }

        [Test]
        public void ABrokenFallback_IsSkippedAlongTheChain()
        {
            var r = New(1, 1, SeedWith(1, RelayKind.Under), false); var g = Of(r, RelayKind.Under);
            Undermine(r, g.Fall[0] + 0.5f, g.Fall[1], g.Fall[2] + 0.5f);
            Undermine(r, g.X, g.Floor, g.Z);
            Run(r, 2, GodFreeze);
            Assert.AreEqual(1, g.Moves); Assert.AreEqual(2, g.Chain, "fallback 0 broke: fallback 1");
            Assert.AreEqual(g.Fall[3] + 0.5f, g.X);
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
        public void TheTrail_GoesToTheNearestRelay_WithTodaysCubeTotal()
        {
            int Cubes(Raid x) { int n = 0; foreach (var s in x.Scraps) if (s.Source == RaidStats.SrcKill) n += s.Worth; return n; }
            var open = New(1); open.DevSpliceRelays(); ToApproach(open);
            var locked = New(1); ToApproach(locked);
            Assert.GreaterOrEqual(locked.TrailGoalRelay, 0, "the first leg goes to a relay");
            var m = locked.Mechs[0]; Relay near = null; float nd = float.MaxValue;
            foreach (var g in locked.Relays) { float d = (g.X - m.X) * (g.X - m.X) + (g.Z - m.Z) * (g.Z - m.Z); if (d < nd) { nd = d; near = g; } }
            Assert.AreEqual(near.Index, locked.TrailGoalRelay);
            Assert.Less(Cubes(locked), Cubes(open), "one leg of the total");
            locked.DevSpliceRelays();
            Assert.AreEqual(-1, locked.TrailGoalRelay, "the last leg goes to the terminal");
            Assert.AreEqual(Cubes(open), Cubes(locked), "the same cubes in all");
        }

        // ---- co-op and determinism

        [Test]
        public void ACoopPair_HashesAlike_AfterAReSeatWithNoSplice()   // AH-8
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
            Assert.AreEqual(1, a.Relays[0].Moves);
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }

        [Test]
        public void AnUntouchedRaid_HashesAsTheSameRaidWithNoRelays_ATouchedOneDoesNot()   // review R6
        {
            var a = New(1, 1, HlTune.Seed, false); var b = New(1, 1, HlTune.Seed, false);
            b.Level.Marks.RemoveAll(m => m.Kind == MarkKind.Relay);   // b is the district before GDD-D167 (no relay at all)
            Assert.AreEqual(0, b.RelaysPlaced); Assert.AreEqual(2, a.RelaysPlaced);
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

        // Review R7: from the wave-4 clear the autopilot splices what it needs and activates within 300 s (GDD-D180: the relays stand across the map, so a longer walk), 20 seeds at each alert.
        [Test, Category("Slow"), Timeout(3600000)]
        public void TheAutopilot_ActivatesWithin300s_Over20SeedsAtEachAlert()
        {
            var late = new List<string>();
            foreach (int alert in new[] { 1, 2, 3 })
                for (int seed = 1; seed <= 20; seed++)
                {
                    var r = New(alert, 1, seed); ToApproach(r, God);
                    var ap = new HlAutopilot(0); int ticks = 0;
                    while (r.Phase == ExtractPhase.Approach && r.State == RaidState.Playing && ticks++ < 300 * Hz) r.Step(new[] { ap.Next(r).WithDev(God, 0, 0) });
                    if (r.Phase < ExtractPhase.Boss) late.Add($"{seed}@{alert} (needs {r.RelaysNeeded})");
                }
            Assert.IsEmpty(late, "not activated within 300 s: " + string.Join(", ", late));
        }

        [Test]
        public void TheAutopilot_SplicesTheRelays_ThenActivates()
        {
            var r = New(2, 1, SeedWith(2, RelayKind.Roof)); ToApproach(r, God);
            var ap = new HlAutopilot(0);
            int ticks = 0;
            while (r.Phase == ExtractPhase.Approach && ticks++ < 240 * Hz)
            {
                var inp = ap.Next(r).WithDev(God, 0, 0);
                r.Step(new[] { inp });
            }
            Assert.AreEqual(0, r.RelaysNeeded, "spliced");
            Assert.AreEqual(ExtractPhase.Boss, r.Phase, $"activated (after {ticks / Hz} s)");
        }
    }
}
