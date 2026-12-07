using System;
using System.Collections.Generic;
using System.Linq;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D206 slice A (Proposed): crew-fired hazards in every raid kind. The loader keeps a map record by its missions; an Uplink or a Sabotage
    // loads, ticks and hashes them as the Convoy does; game-feel's GF-5 and GF-7 and the exploit-hunter's EX-3, EX-5 and EX-6. One rule per test.
    public class HardlightCrewHazardTests
    {
        const int Tell = 72;   // 1.2 s at 60 Hz

        // ---- the loader

        [TestCase("convoy", "convoy", true)]
        [TestCase("convoy,uplink", "uplink", true)]
        [TestCase("convoy, sabotage", "sabotage", true)]
        [TestCase("uplink", "convoy", false)]
        [TestCase("convoysabotage", "sabotage", false)]
        [TestCase(null, "convoy", true)]
        [TestCase(null, "uplink", false)]
        public void AMissionsList_ArmsTheKindsItNames(string missions, string want, bool arms)
        {
            Assert.AreEqual(arms, Raid.Arms(missions, want));
        }

        [Test]
        public void EachRaidKind_ReadsItsOwnMissionsWord()
        {
            Assert.AreEqual(("convoy", "sabotage", "uplink"), (Raid.MissionOf(RaidKind.Convoy), Raid.MissionOf(RaidKind.Strike), Raid.MissionOf(RaidKind.Uplink)));
        }

        // foundry.json with H3 armed in the Uplink too, H5 in the Uplink only and H7 in the Sabotage too.
        static T WithMissions<T>(Func<T> body)
        {
            var keep = AuthoredMap.Source;
            AuthoredMap.Source = n =>
            {
                var s = keep(n);
                if (n != "foundry" || s == null) return s;
                return s.Replace("\"clears\": [164,0,130,8,40,8], \"missions\": \"convoy\"", "\"clears\": [164,0,130,8,40,8], \"missions\": \"convoy,uplink\"")
                        .Replace("\"rects\": [168,304,190,316], \"missions\": \"convoy\"", "\"rects\": [168,304,190,316], \"missions\": \"uplink\"")
                        .Replace("\"rects\": [196,78,212,92], \"missions\": \"convoy\"", "\"rects\": [196,78,212,92], \"missions\": \"convoy, sabotage\"");
            };
            try { return body(); } finally { AuthoredMap.Source = keep; }
        }

        static string[] Names(Raid r) => r.Hazards.Select(h => h.Rec.Name).ToArray();
        static RaidSpec FoundryUplink => RaidSpec.Uplink(2).With(s => { s.Profile = ProfileId.FoundryBelt; s.Rule = RaidRule.FurnaceDraft; });

        [Test]
        public void TheLoader_KeepsTheRecordsAnUplinkArms()
        {
            var r = WithMissions(() => new Raid(FoundryUplink, 77, 1, false, 4242));
            CollectionAssert.AreEqual(new[] { "H3", "H5" }, Names(r));
            CollectionAssert.AreEqual(new[] { 4, 5 }, r.Hazards.Select(h => h.Rec.Id).ToArray(), "ids are the file's order");
            Assert.AreEqual(0, r.Doors.Count, "doors are the Convoy's only");
        }

        [Test]
        public void TheLoader_KeepsTheRecordsASabotageArms()
        {
            var r = WithMissions(() => new Raid(RaidSpec.Strike(), 77, 1, true, 4242));
            CollectionAssert.AreEqual(new[] { "H7" }, Names(r));
        }

        [Test]
        public void TheLoader_KeepsTheRecordsAConvoyArms()
        {
            var r = WithMissions(() => new Raid(RaidSpec.Convoy(), 77, 1, true, 4242));
            CollectionAssert.AreEqual(new[] { "H1", "H2a", "H2b", "H3", "H4", "H6", "H7", "H8" }, Names(r), "H5 is the Uplink's only here");
        }

        [Test]
        public void OnTodaysFoundryMap_TheConvoyKeepsItsNineInOrder_AndNoOtherKindArmsAny()
        {
            CollectionAssert.AreEqual(new[] { "H1", "H2a", "H2b", "H3", "H5", "H4", "H6", "H7", "H8" }, Names(new Raid(RaidSpec.Convoy(), 77, 1, true, 4242)));
            Assert.AreEqual(0, new Raid(FoundryUplink, 77, 1, false, 4242).Hazards.Count);
            Assert.AreEqual(0, new Raid(RaidSpec.Strike(), 77, 1, true, 4242).Hazards.Count);
            Assert.AreEqual(6, new Raid(77, 1).Hazards.Count, "the Undercity arms U1 to U6 (slice C)");
        }

        // ---- an Uplink's hazard

        // A quiet Uplink (no waves) with one drop whose trigger stands 10 m ahead of mech 0 at its gun's height, its rect 30 m off.
        static Raid UplinkWith(int players = 1, Action<MissionTune> tune = null)
        {
            var spec = RaidSpec.Uplink(1).With(s => { if (tune != null) s.Tune = s.Tune.With(tune); });
            var r = new Raid(spec, HlTune.Seed, players, false);
            foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f;
            var m0 = r.Mechs[0];
            Raid.Forward(m0.Aim, out float fx, out float fz);
            float cx = m0.X + fx * 10f, cz = m0.Z + fz * 10f, ax = m0.X - fx * 30f, az = m0.Z - fz * 30f, fy = r.FloorAt(ax, az, 0.5f, 40f);
            int ix = (int)Math.Floor(ax), iz = (int)Math.Floor(az);
            var rec = new ConvoyHazardRec
            {
                Id = 9, Name = "U2", Kind = HazardKind.Drop,
                TX = cx - 1.5f, TY = m0.Y + HlTune.EyeHeight - 2.5f, TZ = cz - 1.5f, TW = 3f, TH = 4f, TD = 3f,
                Rects = new[] { new HazardRect { X0 = ix - 4, Z0 = iz - 4, X1 = ix + 4, Z1 = iz + 4, Y = fy } },
            };
            r.SetConvoyMap(new ConvoyMap { Hazards = new[] { rec } });
            r.Events.Clear();
            return r;
        }

        static void Idle(Raid r, int n, List<HlEvent> seen = null)
        {
            for (int t = 0; t < n; t++)
            {
                var inp = new PilotInput[r.Mechs.Count];
                for (int i = 0; i < inp.Length; i++) inp[i] = RaidFixtures.Idle(r.Mechs[i]);
                r.Step(inp); seen?.AddRange(r.Events); r.Events.Clear();
            }
        }

        [Test]
        public void AnUplinkPilotsFire_TripsIt_TheTellRuns_ThenItFiresOnce()
        {
            var r = UplinkWith(); var m = r.Mechs[0]; var c = r.Hazards[0].Rec;
            var seen = new List<HlEvent>();
            for (int t = 0; t < 120 && r.Hazards[0].State == HazardState.Armed; t++) { m.Heat = 0; r.Step(new[] { PilotInput.Make(0, 0, c.CX, c.CY, c.CZ, PilotInput.Fire) }); seen.AddRange(r.Events); r.Events.Clear(); }
            Assert.AreEqual(HazardState.Tell, r.Hazards[0].State, "a held minigun trips it in an Uplink");
            int tripped = seen.FindIndex(e => e.Type == HlEv.HazardTripped);
            Assert.GreaterOrEqual(tripped, 0); Assert.AreEqual(Tell, seen[tripped].Y2, "the 1.2 s tell");
            Idle(r, Tell - 2, seen); Assert.IsFalse(seen.Any(e => e.Type == HlEv.HazardFire), "nothing before the tell ends (the trip tick is its first)");
            Idle(r, 600, seen);
            Assert.AreEqual(1, seen.Count(e => e.Type == HlEv.HazardFire), "it fires once");
            Assert.AreEqual(HazardState.Spent, r.Hazards[0].State);
        }

        [Test]
        public void EnemyFire_NeverTripsAnUplinkHazard()
        {
            var r = UplinkWith(); var c = r.Hazards[0].Rec;
            for (int t = 0; t < 120; t++)
            {
                r.Events.Clear(); r.Step(null);
                r.Emit(HlEv.EnemyShot, 1, 0, c.CX, c.CY, c.CZ);
                r.Emit(HlEv.Shot, -1, 0, c.CX - 10, c.CY, c.CZ, 0, Grade.None, c.CX + 10, c.CY, c.CZ);
                r.updateConvoyHazards();
            }
            Assert.AreEqual(HazardState.Armed, r.Hazards[0].State); Assert.AreEqual(0f, r.Hazards[0].Hit);
        }

        // A pilot's minigun round through the trigger, this tick (the event a shot emits), then the hazards read it.
        static void Rounds(Raid r, int by, int n, float weapon = 0)
        {
            var c = r.Hazards[0].Rec; var m = r.Mechs[by];
            r.Events.Clear(); r.Step(null); r.Events.Clear();   // a fresh tick: the hazards read this tick's events
            for (int i = 0; i < n; i++) r.Emit(HlEv.Shot, by, 0, m.X, m.Y + 4f, m.Z, weapon, Grade.None, c.CX + (c.CX - m.X), c.CY + (c.CY - m.Y - 4f), c.CZ + (c.CZ - m.Z));
            r.updateConvoyHazards();
        }

        [Test]
        public void TripHits_OlderThanTheWindow_FallOut()   // GF-5
        {
            var r = UplinkWith();
            Rounds(r, 0, 2);   // 2 of 3 (kr0 2026-12-07, 09508d2a)
            Idle(r, 180);      // 3 s, the window
            Rounds(r, 0, 2);
            Assert.AreEqual(HazardState.Armed, r.Hazards[0].State, "2 then 2 a window apart never trips");
            Assert.AreEqual(2f, r.Hazards[0].Hit);
        }

        [Test]
        public void TripHits_InsideTheWindow_AddUp()   // GF-5
        {
            var r = UplinkWith();
            Rounds(r, 0, 2); Idle(r, 120); Rounds(r, 0, 1);
            Assert.AreEqual(HazardState.Tell, r.Hazards[0].State, "2 then 1 two seconds apart trips (the 3 s window, kr0 09508d2a)");
        }

        [Test]
        public void TheTripsCredit_IsThePilotWithTheMostTriggerDamage()   // EX-5
        {
            var r = UplinkWith(players: 2);
            Rounds(r, 0, 2);   // 2 from pilot 0
            Rounds(r, 1, 1);   // pilot 1 crosses 3 with 1
            Assert.AreEqual(HazardState.Tell, r.Hazards[0].State);
            Assert.AreEqual(0, r.Hazards[0].By, "the bigger share, not the last round");
        }

        [Test]
        public void ATiedTrip_GoesToTheLowerPilot()   // EX-5
        {
            var r = UplinkWith(players: 2);
            Rounds(r, 1, 1, 1); Rounds(r, 0, 1, 1);   // a shotgun shot each (2 and 2: a tie over 3)
            Assert.AreEqual(0, r.Hazards[0].By);
        }

        [Test]
        public void AHazardsDrop_DoesNotShoveAPilotHoldingE()   // EX-3
        {
            var r = UplinkWith(players: 2); var a = r.Hazards[0].Rec.Rects[0];
            for (int i = 0; i < 2; i++) { var m = r.Mechs[i]; m.X = a.X0 + 2f + 3f * i; m.Z = a.Z0 + 4f; m.Y = a.Y; m.Vx = m.Vz = 0; }
            r.hazInputs(new[] { new PilotInput { Ext = PilotInput.Use }, default(PilotInput) });
            r.DevTripHazard(0); for (int t = 0; t < Tell; t++) r.updateConvoyHazards();
            Assert.AreEqual(0f, r.Mechs[0].ShoveT, "holding E: hurt, not shoved");
            Assert.Greater(r.Mechs[1].ShoveT, 0f, "a pilot not holding E is shoved");
            Assert.Less(r.Mechs[0].Armor, r.Mechs[0].MaxArmor, "the blow still lands");
        }

        [Test]
        public void ACrewPoursKill_GoesToTheTripper_NotTheLastHitter()   // GF-7
        {
            var r = UplinkWith(players: 2); var rec = r.Hazards[0].Rec; rec.Kind = HazardKind.Pour; rec.Life = 4f; var a = rec.Rects[0];
            var w = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Walker, X = a.X0 + 4f, Y = a.Y, Z = a.Z0 + 4f, Hp = 30f, MaxHp = 30f, R = 2.6f, H = 7, Cd = 99, LastBy = 1 };
            r.Enemies.Add(w); r.Dev.Freeze = true;
            r.DevTripHazard(0, 0);
            var seen = new List<HlEvent>(); Idle(r, Tell + 5 * 60, seen);
            Assert.IsFalse(w.Alive); Assert.AreEqual(0, w.LastBy, "the tripper's kill");
            Assert.AreEqual(1f, seen.Single(e => e.Type == HlEv.HazardEnd).V, "the pool's kill counts on HazardEnd");
        }

        [Test]
        public void ARaidWithRecordsAndNoTrip_HashesAsTheSameRaidWithout()
        {
            var a = UplinkWith(); var b = new Raid(RaidSpec.Uplink(1), HlTune.Seed, 1, false);
            foreach (var m in b.Mechs) m.Armor = m.MaxArmor = 1e6f;
            Idle(a, 300); Idle(b, 300);
            Assert.AreEqual(b.StateHash(), a.StateHash());
            a.DevTripHazard(0); Idle(a, 1); Idle(b, 1);
            Assert.AreNotEqual(b.StateHash(), a.StateHash(), "once tripped, the hazards are hashed");
        }

        // ---- a Sabotage's hazard (HardlightHazardTests' Strike fixture: seed 4, the sites laid out on the first tick, the guards kept)

        static Raid Sabotage()
        {
            var r = new Raid(RaidSpec.Strike(2), 77, 1, true, 4);
            foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f;
            r.Step(null); r.Events.Clear();
            return r;
        }

        static List<Enemy> Guards(Raid r, int site) => r.Enemies.Where(e => e.Alive && e.Site == r.Strikes[site].G.Id && e.Kind != EnemyKind.Drone).ToList();

        // Site 0's ground guards gathered within 2 m of the first one, on its floor, with `hp` each; a burst (or a live square) under them.
        static (Raid r, List<Enemy> g) GuardsUnder(HazardKind kind, float hp)
        {
            var r = Sabotage(); var g = Guards(r, 0);
            Assume.That(g.Count, Is.GreaterThan(0), "site 0 has ground guards");
            float x = g[0].X, z = g[0].Z, y = g[0].Y;
            for (int i = 0; i < g.Count; i++) { g[i].X = x + (i % 3) - 1f; g[i].Z = z + (i / 3) - 1f; g[i].Y = y; g[i].Hp = g[i].GuardHp = hp; }
            int ix = (int)Math.Floor(x), iz = (int)Math.Floor(z);
            var rec = new ConvoyHazardRec { Id = 12, Name = "H12", Kind = kind, TX = x - 1.5f, TY = y + 20f, TZ = z - 1.5f, TW = 3f, TH = 3f, TD = 3f,
                DX = x, DY = y + Raid.BurstUp, DZ = z, DR = 10f,
                Rects = new[] { new HazardRect { X0 = ix - 4, Z0 = iz - 4, X1 = ix + 4, Z1 = iz + 4, Y = y } } };
            r.SetConvoyMap(new ConvoyMap { Hazards = new[] { rec } });
            return (r, g);
        }

        [Test]
        public void ASabotageGuardHurtByAHazard_AlertsItsSite_SoNoQuietBonus()
        {
            var (r, g) = GuardsUnder(HazardKind.Burst, 100000f);
            Assert.AreEqual(0, r.Strikes[0].G.Alerts, "quiet before");
            r.DevTripHazard(0); var seen = new List<HlEvent>(); Idle(r, Tell + 1, seen);
            Assert.Less(g[0].Hp, 100000f, "the burst hit the guard");
            Assert.IsTrue(seen.Any(e => e.Type == HlEv.SiteAlert && e.A == r.Strikes[0].G.Id && e.B == 2), "cause 2, a hit");
            Assert.Greater(r.Strikes[0].G.Alerts, 0, "the quiet bonus needs no alert ever raised at the site");
        }

        [Test]
        public void ABurstKillingEveryGuardInOneTick_StillAlertsTheSite()   // EX-6: the objective (and its hazards) run before the garrisons in Step
        {
            var (r, g) = GuardsUnder(HazardKind.Burst, 1f);
            r.DevTripHazard(0); var seen = new List<HlEvent>(); Idle(r, Tell + 1, seen);
            Assert.IsTrue(g.All(e => !e.Alive), "every gathered guard died in the blast");
            Assert.Greater(r.Strikes[0].G.Alerts, 0);
        }

        [Test]
        public void ALiveFloorKill_StillAlertsTheSite()   // EX-6
        {
            var (r, g) = GuardsUnder(HazardKind.Live, 1f); r.Dev.Freeze = true;
            r.DevTripHazard(0); Idle(r, Tell + 30);
            Assert.IsFalse(g[0].Alive);
            Assert.Greater(r.Strikes[0].G.Alerts, 0);
        }

        [Test]
        public void AHazardBesideASupport_NeverBreaksIt()   // D164: supports fall only to a charge
        {
            var r = Sabotage(); var s = r.Strikes[0];
            int id = s.Chunks[0]; Assume.That(id, Is.GreaterThan(District.GroundId), "site 0's first leg is a chunk");
            var ch = r.District.Chunks.First(c => c.Id == id); float hp = ch.Hp;
            float x = s.LegX(0), z = s.LegZ(0), y = r.FloorAt(x + 4f, z, 0.5f, 40f);
            int ix = (int)Math.Floor(x), iz = (int)Math.Floor(z);
            var burst = new ConvoyHazardRec { Id = 1, Name = "H90", Kind = HazardKind.Burst, TX = x, TY = y + 30f, TZ = z, TW = 3f, TH = 3f, TD = 3f, DX = x, DY = y + Raid.BurstUp, DZ = z, DR = 20f };
            var drop = new ConvoyHazardRec { Id = 2, Name = "H91", Kind = HazardKind.Drop, TX = x, TY = y + 30f, TZ = z, TW = 3f, TH = 3f, TD = 3f,
                Rects = new[] { new HazardRect { X0 = ix - 6, Z0 = iz - 6, X1 = ix + 6, Z1 = iz + 6, Y = y } } };
            r.SetConvoyMap(new ConvoyMap { Hazards = new[] { burst, drop } });
            r.DevTripHazard(0); r.DevTripHazard(1); Idle(r, Tell + 120);
            Assert.AreEqual(hp, ch.Hp, "no blow on the support");
            Assert.AreEqual(StrikeSite.Open, s.State);
        }
    }
}
