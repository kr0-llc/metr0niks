using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D134 (Accepted 2026-11-18), with GDD-D133's switch (RulesProfile.WardenUplink): the Juggernaut lands on the overpass deck on wave 3 and
    // smashes the road. One rule per test. Scripted PilotInput only (idle frames from BossStage), no autopilot; dev calls set the stage.
    public class HardlightDeckJuggernautTests
    {
        const int Hz = BossStage.Hz;
        static readonly RulesProfile Switch = RulesProfile.WardenUplink;

        static void Step(Raid r) => r.Step(BossStage.Frame(r));

        static Enemy Boss(Raid r) => BossStage.Boss(r);

        // The switch on, wave 3 begun by hand: its first drop (the boss) is in, the rest of the queue is gone. God on unless asked.
        static Raid Deck(int level = 1, Loadout[] loadouts = null, bool god = true, int seed = HlTune.Seed, Action<Raid> before = null)
        {
            var r = new Raid(seed, loadouts?.Length ?? 1, true, seed, HlTune.MechSpeed, loadouts ?? new[] { Loadout.Starter() }, level, null, Switch);
            r.Dev.God = god;
            before?.Invoke(r);
            r.DevJumpWave(3); r.Events.Clear();
            for (int i = 0; i < 2 * Hz && Boss(r) == null; i++) Step(r);
            Assert.IsNotNull(Boss(r), "wave 3's first drop is the boss");
            r.Queue.Clear();
            return r;
        }

        // Steps until the boss touches down; returns the landing tick.
        static int Land(Raid r, out Enemy b)
        {
            b = Boss(r);
            for (int i = 0; i < 10 * Hz && b.Dropping; i++) Step(r);
            Assert.IsFalse(b.Dropping, "it landed");
            r.Events.Clear();
            return r.Tick;
        }

        // Steps until an event of type t (for chunk events, of chunk `a` when a >= 0) and returns its tick, or -1.
        static int RunTo(Raid r, HlEv t, int max, out HlEvent ev, int a = -1, Action each = null)
        {
            for (int i = 0; i < max; i++)
            {
                Step(r); each?.Invoke();
                foreach (var e in r.Events) if (e.Type == t && (a < 0 || e.A == a)) { ev = e; r.Events.Clear(); return r.Tick; }
                r.Events.Clear();
            }
            ev = default; return -1;
        }

        static float MinMechDist(Raid r, float x, float z)
        {
            float d = float.MaxValue;
            foreach (var q in r.Mechs) if (!q.Dead) d = Math.Min(d, (float)Math.Sqrt((q.X - x) * (q.X - x) + (q.Z - z) * (q.Z - z)));
            return d;
        }

        // A point on the deck `dist` metres from the boss along the deck (the long axis of its span), inside the map.
        static void AlongDeck(Raid r, Enemy b, float dist, out float x, out float z)
        {
            var s = r.District.Chunks[b.Span];
            bool alongX = s.MaxX - s.MinX >= s.MaxZ - s.MinZ;
            float sign = (alongX ? b.X > r.District.Grid.W / 2f : b.Z > r.District.Grid.D / 2f) ? -1f : 1f;
            x = alongX ? b.X + sign * dist : b.X; z = alongX ? b.Z : b.Z + sign * dist;
        }

        // ---- the switch (GDD-D133)

        [Test]
        public void SwitchOff_Wave3HoldsTheElite_AndTheJuggernautStaysAtTheUplink()
        {
            var d = RulesProfile.Default;
            Assert.IsFalse(WaveTable.WardenSwitch(d));
            for (int lv = 1; lv <= d.MaxLevel; lv++) { Assert.IsFalse(WaveTable.HasBoss(d, 3, lv), "level " + lv); Assert.AreEqual(BossKind.Juggernaut, WaveTable.BossKindOf(d, 5, lv)); }
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, HlTune.MechSpeed, null, 1);
            r.DevJumpWave(3);
            CollectionAssert.Contains(r.Queue, (byte)2, "the Elite"); CollectionAssert.DoesNotContain(r.Queue, (byte)6, "no boss");
        }

        [Test]
        public void ARowWithoutTheKindColumn_IsAJuggernaut()
        {
            var p = RulesProfile.Default.With(x => x.Bosses = new[] { new[] { 3, 2 } });
            Assert.IsTrue(WaveTable.BossOf(p, 3, 2, out var k)); Assert.AreEqual(BossKind.Juggernaut, k);
            Assert.IsFalse(WaveTable.WardenSwitch(p), "a two-column row never turns the switch on");
            Assert.IsFalse(WaveTable.DeckJuggernaut(p, 3, 2));
        }

        [Test]
        public void ThePreset_PutsTheWardenAtTheUplink()
        {
            for (int lv = 1; lv <= Switch.MaxLevel; lv++) Assert.AreEqual(BossKind.Warden, WaveTable.BossKindOf(Switch, 5, lv));
            Assert.IsTrue(WaveTable.WardenSwitch(Switch));
            Assert.IsFalse(WaveTable.WardenSwitch(RulesProfile.Default), "the preset is a copy: Default is untouched");
        }

        [Test]
        public void ThePreset_Wave3HoldsTheJuggernautFirst_AndNoElite()
        {
            for (int lv = 1; lv <= Switch.MaxLevel; lv++) Assert.IsTrue(WaveTable.DeckJuggernaut(Switch, 3, lv), "level " + lv);
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, HlTune.MechSpeed, null, 1, null, Switch);
            r.DevJumpWave(3);
            Assert.AreEqual(6, r.Queue[0], "the boss drops first"); CollectionAssert.DoesNotContain(r.Queue, (byte)2, "in place of the Elite");
        }

        [Test]
        public void TheWave3Juggernaut_CarriesTheCrate()
        {
            var needy = Loadout.Starter(); needy.CratePool = SalvageRules.Pool(CampaignSave.NewCampaign(7));
            var r = Deck(1, new[] { needy });
            Assert.AreEqual(Boss(r).Id, r.CarrierId);
        }

        // ---- the landing

        [Test]
        public void ItLands_OnAStandingBand3Span_WithBothEndCapsUp()
        {
            var r = Deck(); Land(r, out var b);
            Assert.IsTrue(b.Deck3); Assert.AreEqual(Raid.DeckHold, b.DeckStep);
            var s = r.District.Chunks[b.Span];
            Assert.AreEqual(ChunkKind.Span, s.Kind); Assert.AreEqual(ChunkState.Standing, s.State); Assert.IsTrue(r.SpanInBand(s, 3));
            Assert.AreEqual(2, s.Holds.Count); foreach (int h in s.Holds) Assert.AreEqual(ChunkState.Standing, r.District.Chunks[h].State);
            Assert.AreSame(s, r.District.ChunkAtCell((int)Math.Floor(b.X), (int)b.Y - 1, (int)Math.Floor(b.Z)), "it stands on that span");
        }

        [Test]
        public void ItLands_AtLeast12mFromEveryMech()
        {
            var r = Deck(); Land(r, out var b);
            Assert.GreaterOrEqual(MinMechDist(r, b.X, b.Z), HlRoster.DeckMechClear);
        }

        [Test]
        public void ThePick_IsFixed_AndDrawsNothingFromTheRaidRng()
        {
            var r = Deck(); var b = Boss(r);
            ulong rng = r.Rng.S;
            var again = r.pickDeckSpan(out float x, out float z, out _);
            Assert.AreEqual(rng, r.Rng.S, "no random draw");
            Assert.AreEqual(b.Span, again.Id); Assert.AreEqual(b.X, x); Assert.AreEqual(b.Z, z);
        }

        [Test]
        public void ThePick_TiesGoToTheLowerSpanId()
        {
            var chunks = new List<Chunk> { new Chunk { Id = 0 }, new Chunk { Id = 1 }, new Chunk { Id = 2 }, new Chunk { Id = 3 } };
            void Box(Chunk c, int x) { c.MinX = x; c.MaxX = x + 9; c.MinZ = 0; c.MaxZ = 9; c.MinY = 0; c.MaxY = 1; }
            Box(chunks[1], 100); Box(chunks[2], -120); Box(chunks[3], 100);   // centres x 105, -115, 105 (z 5)
            // the anchor at x -5: spans 1 and 3 are 110 m off and so is span 2: a three-way tie, listed out of id order
            var ids = new List<int> { 3, 2, 1 };
            Assert.AreEqual(1, ids[Raid.NearestSpan(chunks, ids, -5f, 5f)], "the lowest id");
            Assert.AreEqual(3, ids[Raid.NearestSpan(chunks, new List<int> { 3, 2 }, 105f, 5f)], "no tie: the nearest");
        }

        [Test]
        public void ASpanWhoseFallWouldCutTheWalk_IsSkipped_ForTheNextNearest()
        {
            var first = Boss(Deck());
            Assume.That(first.Span, Is.GreaterThanOrEqualTo(0), "this seed lands on a span");
            int cut = first.Span;
            bool walk = false; var tried = new List<int>();
            var r = Deck(1, null, true, HlTune.Seed, x => { walk = x.WalkInsertionToUplink(); x.DeckWalkCheck = c => { tried.Add(c.Id); return c.Id != cut; }; });
            Assert.IsTrue(walk, "precondition: a walk from the insertion to the uplink exists");
            var b = Boss(r);
            Assert.AreEqual(cut, tried[0], "the nearest was tested first");
            Assert.AreNotEqual(cut, b.Span, "and skipped");
            if (b.Span >= 0) Assert.AreEqual(tried[tried.Count - 1], b.Span, "the next span that keeps the walk");
        }

        // Undercity S1 (2026-12-01): a span over a relay spot (GDD-D199) or an immune support cannot be shot or smashed down, so it is never the boss's perch.
        [Test]
        public void ASpanThatIsARelaySpotOrImmune_IsNeverThePerch()
        {
            var first = Boss(Deck());
            Assume.That(first.Span, Is.GreaterThanOrEqualTo(0), "this seed lands on a span");
            int pinned = first.Span;
            var rr = Deck(1, null, true, HlTune.Seed, x => x.District.RelaySpots.Add(pinned));
            Assert.AreNotEqual(pinned, Boss(rr).Span, "a relay-spot span is skipped");
            var ri = Deck(1, null, true, HlTune.Seed, x => x.District.Immune.Add(pinned));
            Assert.AreNotEqual(pinned, Boss(ri).Span, "an immune span is skipped");
        }

        [Test]
        public void TheWalkCheck_PutsTheGridBackExactly()
        {
            var r = Deck(); var b = Boss(r);
            Assume.That(b.Span, Is.GreaterThanOrEqualTo(0));
            var g = r.District.Grid; var before = (byte[])g.Cells.Clone();
            r.SpanFallKeepsWalk(r.District.Chunks[b.Span]);
            CollectionAssert.AreEqual(before, g.Cells);
        }

        [TestCase(1, 450f), TestCase(2, 810f), TestCase(3, 1071f), TestCase(4, 1224f), TestCase(5, 1377f)]   // BossHp 1500 since kr0 2026-11-18 (were 270 to 826)
        public void ItsHealth_IsTheUplinkJuggernautsTimesPoint6(int level, float hp)
        {
            var b = Boss(Deck(level));
            Assert.AreEqual(hp, b.MaxHp, 0.5f); Assert.AreEqual(b.MaxHp, b.Hp);
        }

        // ---- the road smash's trigger

        [Test]
        public void NoSmash_SoonerThan3sAfterItLands_EvenWithAMechClose()
        {
            var r = Deck(); int land = Land(r, out var b);
            AlongDeck(r, b, 20f, out float x, out float z); r.DevTeleport(r.Mechs[0], x, z);
            int t = RunTo(r, HlEv.DeckSmashTell, 12 * Hz, out var ev);
            Assert.AreEqual(land + HlRoster.DeckSmashFirst * Hz, t, 2);
            Assert.AreEqual(b.Id, ev.A); Assert.AreEqual(b.Span, ev.B); Assert.AreEqual(HlRoster.DeckSmashTell, ev.V, 1e-4f);
        }

        [Test]
        public void ItFires_10sAfterItLands_WhenNoMechComesWithin50m()
        {
            var r = Deck(); int land = Land(r, out var b);
            Assert.Greater(MinMechDist(r, b.X, b.Z), HlRoster.DeckSmashNear, "precondition: the crew is far");
            int t = RunTo(r, HlEv.DeckSmashTell, 15 * Hz, out _);
            Assert.AreEqual(land + HlRoster.DeckSmashBy * Hz, t, 2);
        }

        [Test]
        public void ItFires_WhenAMechComesWithin50m_After3s()
        {
            var r = Deck(); int land = Land(r, out var b);
            Assert.Greater(MinMechDist(r, b.X, b.Z), HlRoster.DeckSmashNear, "every mech starts beyond 50 m");
            for (int i = 0; i < 4 * Hz; i++) Step(r);
            Assert.Greater(MinMechDist(r, b.X, b.Z), HlRoster.DeckSmashNear, "no mech came within 50 m by itself");
            r.Events.Clear();
            AlongDeck(r, b, 45f, out float x, out float z); r.DevTeleport(r.Mechs[0], x, z);
            int t = RunTo(r, HlEv.DeckSmashTell, 2 * Hz, out _);
            Assert.AreEqual(land + 4 * Hz + 1, t, 1);
        }

        [Test]
        public void AMechAt55m_DoesNotFireItBefore10s()
        {
            var r = Deck(); int land = Land(r, out var b);
            AlongDeck(r, b, 55f, out float x, out float z); r.DevTeleport(r.Mechs[0], x, z);
            int t = RunTo(r, HlEv.DeckSmashTell, 15 * Hz, out _, -1, () => { var m = r.Mechs[0]; m.X = x; m.Z = z; });
            Assert.AreEqual(land + HlRoster.DeckSmashBy * Hz, t, 2);
        }

        // ---- the smash, the creak and the fall

        [Test]
        public void TheTell_Lasts1_6s_ThenTheBlowLands()
        {
            var r = Deck(); Land(r, out _);
            int tell = RunTo(r, HlEv.DeckSmashTell, 12 * Hz, out _);
            int smash = RunTo(r, HlEv.DeckSmash, 3 * Hz, out _);
            Assert.AreEqual(HlRoster.DeckSmashTell * Hz, smash - tell, 1);
        }

        [Test]
        public void TheSpan_Creaks1_2s_ThenFallsAsOnePiece()
        {
            var r = Deck(); Land(r, out var b); int span = b.Span;
            RunTo(r, HlEv.DeckSmashTell, 12 * Hz, out _);
            int smash = RunTo(r, HlEv.DeckSmash, 3 * Hz, out _);
            Assert.AreEqual(ChunkState.Creaking, r.District.Chunks[span].State);
            int fall = RunTo(r, HlEv.ChunkFall, 3 * Hz, out var ev, span);
            Assert.AreEqual(HlTune.SpanCreakTime * Hz, fall - smash, 1);
            Assert.AreEqual((int)ChunkKind.Span, ev.B);
        }

        [Test]
        public void TheSpan_FallsAsOnePiece_EveryVoxelInOneFall()
        {
            var r = Deck(); Land(r, out var b); var s = r.District.Chunks[b.Span];
            int cells = s.Cells.Count, spansBefore = r.District.SpansFallen;
            Assert.Greater(cells, 0);
            int falls = 0, lands = 0;
            for (int i = 0; i < 25 * Hz && s.State != ChunkState.Gone; i++)
            {
                Step(r);
                foreach (var e in r.Events) { if (e.Type == HlEv.ChunkFall && e.A == s.Id) falls++; if (e.Type == HlEv.ChunkLanded && e.A == s.Id) lands++; }
                r.Events.Clear();
            }
            Assert.AreEqual(1, falls); Assert.AreEqual(1, lands);
            Assert.AreEqual(cells, s.PieceX.Length, "the falling piece carries every voxel the span had");
            Assert.AreEqual(spansBefore + 1, r.District.SpansFallen, "one span fell, no piece of another");
        }

        [Test]
        public void TheNeighbours_KeepStandingOnTheirCaps()
        {
            var r = Deck(); Land(r, out var b); var s = r.District.Chunks[b.Span];
            RunTo(r, HlEv.DeckLand, 20 * Hz, out _);
            Assert.AreEqual(ChunkState.Gone, s.State);
            int neighbours = 0;
            foreach (int cap in s.Holds)
            {
                Assert.AreEqual(ChunkState.Standing, r.District.Chunks[cap].State, "end cap " + cap);
                foreach (var c in r.District.Chunks)
                    if (c != null && c != s && c.Kind == ChunkKind.Span && c.Holds.Contains(cap)) { neighbours++; Assert.AreEqual(ChunkState.Standing, c.State, "span " + c.Id); }
            }
            Assert.Greater(neighbours, 0);
        }

        [Test]
        public void TheBlow_Deals24WithinFiveMetresOfTheImpact_ToAMechOnTheDeck()
        {
            var r = Deck(1, null, god: false); Land(r, out var b);
            AlongDeck(r, b, HlRoster.SmashAhead, out float x, out float z);   // where the fists come down: SmashAhead in front of it (it turns to the mech)
            for (int i = 0; i < 3 * Hz; i++) Step(r);   // the mech steps in only now: it was 12 m clear at the landing
            r.DevTeleport(r.Mechs[0], x, z, b.Y); r.Events.Clear();
            RunTo(r, HlEv.DeckSmashTell, 2 * Hz, out _);
            var hits = new List<HlEvent>();
            RunTo(r, HlEv.DeckSmash, 3 * Hz, out _, -1, () => { foreach (var e in r.Events) if (e.Type == HlEv.MechHit && e.B == 1) hits.Add(e); });
            Assert.AreEqual(1, hits.Count); Assert.AreEqual(HlRoster.SmashDmg * HlTune.Alert1UplinkDamage, hits[0].V, 1e-3f);   // GDD-D226 (4): an alert-1 Uplink's enemies hit for x0.75
        }

        // The blow's reading (GDD-D119's ground smash, kept by the review): 5 m round the impact, SmashAhead (8 m) in front of the boss toward the
        // nearest mech. A mech held `dist` metres from the boss along the deck; `street`: on the street under that point instead. Returns the blow's hits.
        static int BlowHits(float dist, bool street = false)
        {
            var r = Deck(1, null, god: false); Land(r, out var b);
            AlongDeck(r, b, dist, out float x, out float z);
            for (int i = 0; i < 3 * Hz; i++) Step(r);
            var m = r.Mechs[0];
            float y = street ? r.FloorAt(x, z, HlTune.MechRadius, 3f) : b.Y;
            if (street) Assert.Less(y, b.Y - 6f, "precondition: the street under the deck");
            r.DevTeleport(m, x, z, y); r.Events.Clear();
            Action hold = () => { m.X = x; m.Z = z; m.Y = y; m.Vx = m.Vz = m.Vy = 0; m.Grounded = true; };
            Assert.Greater(RunTo(r, HlEv.DeckSmashTell, 8 * Hz, out _, -1, hold), 0, "the tell came");
            int hits = 0;
            Assert.Greater(RunTo(r, HlEv.DeckSmash, 3 * Hz, out _, -1, () => { foreach (var e in r.Events) if (e.Type == HlEv.MechHit && e.B == 1) hits++; hold(); }), 0);
            return hits;
        }

        [Test]
        public void TheBlow_HitsAMech4_5mFromTheImpact()
        {
            Assert.AreEqual(1, BlowHits(HlRoster.SmashAhead + 4.5f));
        }

        [Test]
        public void TheBlow_MissesAMech6mFromTheImpact()
        {
            Assert.AreEqual(0, BlowHits(HlRoster.SmashAhead + 6f));
        }

        [Test]
        public void TheBlow_MissesAMechOnTheStreetUnderTheImpact()
        {
            Assert.AreEqual(0, BlowHits(HlRoster.SmashAhead, street: true), "more than 6 m below the deck");
        }

        // ---- the ride and the landing

        [Test]
        public void ItRidesTheSpanDown_Unhurt()
        {
            var r = Deck(); Land(r, out var b);
            RunTo(r, HlEv.DeckSmash, 15 * Hz, out _);
            float hp = b.Hp, y0 = b.Y;
            int landed = RunTo(r, HlEv.DeckLand, 5 * Hz, out var ev);
            Assert.Greater(landed, 0); Assert.IsTrue(b.Alive); Assert.AreEqual(hp, b.Hp, "no collapse or fall damage");
            Assert.Less(b.Y, y0 - 4f, "it came down with the span"); Assert.AreEqual(Raid.DeckLanded, b.DeckStep, "its 3 s guard"); Assert.AreEqual(-1, b.Span);
        }

        [Test]
        public void ItLandsOnTheSpanTheTickTheSpanLands()
        {
            var r = Deck(); Land(r, out var b); int span = b.Span;
            RunTo(r, HlEv.DeckSmash, 15 * Hz, out _);
            int spanLanded = RunTo(r, HlEv.ChunkLanded, 5 * Hz, out _, span);
            Assert.AreEqual(Raid.DeckLanded, b.DeckStep, "the same tick: ChunkLanded in District.Step, the boss's landing in its update");
            Assert.Greater(spanLanded, 0);
        }

        [Test]
        public void ItsCore_Opens2_5sAtTheLanding()
        {
            var r = Deck(); Land(r, out var b);
            RunTo(r, HlEv.DeckLand, 20 * Hz, out var ev);
            Assert.AreEqual(HlRoster.DeckCore, b.Weak, 1e-4f); Assert.IsTrue(b.CoreOpen); Assert.AreEqual(HlRoster.DeckCore, ev.V, 1e-4f);
        }

        // Verifier decision 2026-11-18: the 3 s opening guard also covers the ridden-down boss, so D134's 2.5 s open core is a free punish window.
        [Test]
        public void AfterTheRide_NoSmashChargeOrGrab_For3sAfterItsLanding()
        {
            var r = Deck(); Land(r, out var b);
            Assert.Greater(RunTo(r, HlEv.DeckLand, 20 * Hz, out _), 0, "it rode the span down");
            var m = r.Mechs[0];
            float dz = b.Z > r.District.Grid.D / 2f ? -15f : 15f;   // inside the smash's 8 to 22 m and the charge's tell range
            var acts = new List<HlEv>();
            for (int i = 0; i < HlRoster.DeckStreetSmashFirst * Hz - 2; i++)
            {
                m.X = b.X; m.Z = b.Z + dz; m.Y = r.FloorAt(m.X, m.Z, HlTune.MechRadius, b.Y + 1f); m.Vx = m.Vz = m.Vy = 0; m.Grounded = true;
                Step(r);
                foreach (var e in r.Events)
                    if (e.A == b.Id && (e.Type == HlEv.SmashTell || e.Type == HlEv.WalkerCharge || e.Type == HlEv.BossGrab || (e.Type == HlEv.BossTell && e.B == 1))) acts.Add(e.Type);
                r.Events.Clear();
            }
            CollectionAssert.IsEmpty(acts, "the core-open punish window stays free");
        }

        // A mech on the street under the boss's span (stepped in after the landing, so the span was still picked): the hits it takes at the landing.
        static List<HlEvent> UnderTheSpan(out Raid raid)
        {
            var r = Deck(1, null, god: false); Land(r, out var b); raid = r;
            float x = b.X + 3f, z = b.Z;
            var m = r.Mechs[0]; r.DevTeleport(m, x, z, r.FloorAt(x, z, HlTune.MechRadius, 3f));
            Assert.Less(m.Y, b.Y - 6f, "on the street under the deck");
            var hits = new List<HlEvent>();
            RunTo(r, HlEv.DeckLand, 20 * Hz, out _, -1, () => { foreach (var e in r.Events) if (e.Type == HlEv.MechHit) hits.Add(e); });
            return hits;
        }

        [Test]
        public void AMechUnderTheSpan_Takes30()
        {
            var hits = UnderTheSpan(out _);
            Assert.IsTrue(hits.Exists(e => e.B == 2 && Math.Abs(e.V - HlTune.LandMechDmg) < 1e-3f), "the collapse");
        }

        [Test]
        public void TheLanding_IsThe18Stomp_Within9m()
        {
            var hits = UnderTheSpan(out _);
            Assert.IsTrue(hits.Exists(e => e.B == 3 && Math.Abs(e.V - HlRoster.BossStompDmg * HlTune.Alert1UplinkDamage) < 1e-3f), "the stomp (level 1: x1)");   // GDD-D226 (4): an alert-1 Uplink's enemies hit for x0.75
        }

        [Test]
        public void Wave3EnemiesUnderIt_AreCrushed()
        {
            var r = Deck(); Land(r, out var b); int span = b.Span;
            RunTo(r, HlEv.ChunkFall, 15 * Hz, out _, span);
            float x = b.X - 4f, z = b.Z;
            var w = r.SpawnAt(EnemyKind.Walker, false, x, z);
            w.Dropping = false; w.Y = r.FloorAt(x, z, w.R, 3f); w.Vy = 0;
            var hits = new List<HlEvent>();
            RunTo(r, HlEv.DeckLand, 5 * Hz, out _, -1, () => { foreach (var e in r.Events) if (e.Type == HlEv.EnemyHit && e.A == w.Id) hits.Add(e); });
            Assert.IsFalse(w.Alive);
            Assert.IsTrue(hits.Exists(e => Math.Abs(e.V - HlTune.LandEnemyDmg) < 1e-3f), "400");
        }

        // ---- the span shot out from under it (review round 1, item 4): no ride, no stomp, no free core; gravity brings it down

        static void ShotOut(bool inTell)
        {
            var r = Deck(1, null, god: false); Land(r, out var b); var s = r.District.Chunks[b.Span];
            if (inTell) Assert.Greater(RunTo(r, HlEv.DeckSmashTell, 12 * Hz, out _), 0);
            else for (int i = 0; i < Hz; i++) Step(r);
            float y0 = b.Y; r.Events.Clear();
            r.District.Break(s);
            Step(r);
            Assert.AreEqual(0, b.DeckStep); Assert.AreEqual(-1, b.Span);
            Assert.Greater(b.Y, y0 - 1f, "no teleport to the street: it starts to fall");
            bool land = false, weak = false, stomp = false;
            for (int i = 0; i < 6 * Hz; i++)
            {
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.DeckLand) land = true;
                    if (e.Type == HlEv.BossWeak && e.A == b.Id) weak = true;
                    if (e.Type == HlEv.MechHit && e.B == 3) stomp = true;
                }
                r.Events.Clear(); Step(r);
            }
            Assert.IsFalse(land, "no deck landing"); Assert.IsFalse(weak, "no free core"); Assert.IsFalse(stomp, "no stomp");
            Assert.AreEqual(0f, b.Weak, 1e-4f);
            Assert.Less(b.Y, y0 - 4f, "it fell to the street");
        }

        [Test]
        public void ASpanShotOutInTheHold_ItJustFalls() => ShotOut(false);

        [Test]
        public void ASpanShotOutInTheTell_ItJustFalls() => ShotOut(true);

        // ---- a stagger or a Blackout only delays the smash

        [Test]
        public void AStaggerInTheTell_DelaysTheSmash_ItRearsUpAgain()
        {
            var r = Deck(); Land(r, out var b);
            RunTo(r, HlEv.DeckSmashTell, 12 * Hz, out _);
            for (int i = 0; i < 30; i++) Step(r);
            r.Events.Clear();
            int hit = r.Tick; r.hitEnemy(b, 20f, 0, HitKind.Heavy, Grade.Perfect);
            Assert.AreNotEqual(EState.Smash, b.State);
            int again = RunTo(r, HlEv.DeckSmashTell, 3 * Hz, out _);
            int smash = RunTo(r, HlEv.DeckSmash, 3 * Hz, out _);
            Assert.Greater(again, hit + (HlTune.StaggerTime * Hz) - 2, "it waits out the stagger");
            Assert.AreEqual(HlRoster.DeckSmashTell * Hz, smash - again, 1, "then a full tell");
        }

        [Test]
        public void ABlackoutInTheTell_DelaysTheSmash_ItRearsUpAgain()
        {
            var r = Deck(); Land(r, out var b);
            int tell = RunTo(r, HlEv.DeckSmashTell, 12 * Hz, out _);
            var m = r.Mechs[0]; m.Bw.Value = HlTune.BandwidthMax;
            r.DevCast(m, Power.Blackout, b.X, b.Y, b.Z);
            int off = RunTo(r, HlEv.EnemyOff, 2, out _, b.Id);
            Assert.Greater(off, 0, "it is shut off");
            int again = RunTo(r, HlEv.DeckSmashTell, 10 * Hz, out _);
            int smash = RunTo(r, HlEv.DeckSmash, 3 * Hz, out _);
            Assert.Greater(smash, tell + HlRoster.DeckSmashTell * Hz + 2, "later than the first tell would have landed");
            Assert.AreEqual(HlRoster.DeckSmashTell * Hz, smash - again, 1);
        }

        [Test]
        public void TheTenSecondCap_CountsRealTimeThroughAStagger()
        {
            var r = Deck(); int land = Land(r, out var b);
            Assert.Greater(MinMechDist(r, b.X, b.Z), HlRoster.DeckSmashNear, "precondition: the crew is far");
            for (int i = 0; i < 9 * Hz + 30; i++) Step(r);
            r.Events.Clear();
            int hit = r.Tick; r.hitEnemy(b, 20f, 0, HitKind.Heavy, Grade.Perfect);   // staggered across the 10 s mark
            float stag = b.Stag;
            Assert.Greater(stag, 0.5f, "staggered across the 10 s mark");
            int t = RunTo(r, HlEv.DeckSmashTell, 5 * Hz, out _);
            Assert.AreEqual(hit + (int)Math.Ceiling(stag * Hz), t, 3, "the smash fires as it recovers, not 10 s of its own clock later");
            Assert.GreaterOrEqual(b.DeckT, HlRoster.DeckSmashBy);
        }

        // ---- the walk from the insertion to the uplink

        [Test]
        public void TheDrop_KeepsTheWalkFromTheInsertionToTheUplink([Range(1, 20)] int seed)
        {
            bool before = false;
            var r = Deck(1, null, true, seed, x => before = x.WalkInsertionToUplink());
            var b = Boss(r);
            if (b.Span < 0) Assert.Pass("seed " + seed + ": no span to land on (the fallback)");
            var s = r.District.Chunks[b.Span];
            Assert.IsTrue(r.District.Drop(s));
            for (int i = 0; i < 6 * Hz && s.State != ChunkState.Gone; i++) Step(r);
            Step(r);   // the landing's nav rebake runs in the next tick's RefreshFlow
            Assert.AreEqual(ChunkState.Gone, s.State);
            Assert.IsTrue(!before || r.WalkInsertionToUplink(), "seed " + seed + ": the walk was cut");
        }

        // Review round 1, nit 12: the walk test above passes on a fallback seed, so this one counts the seeds that really picked a span.
        // Measured by the verifier on Unity 2026-11-18: 20 of 20 seeds pick a span, so the floor is 20 (was 10).
        [Test]
        public void TheSpanPick_FindsASpan_OnEverySeed1To20()
        {
            int picked = 0; var none = new List<int>();
            for (int seed = 1; seed <= 20; seed++)
            {
                var b = Boss(Deck(1, null, true, seed));
                if (b.Span >= 0) picked++; else none.Add(seed);
            }
            Assert.GreaterOrEqual(picked, 20, "seeds with no span: " + string.Join(",", none));
        }

        // ---- no deck: the street and an opening ground smash

        static Raid NoDeck(bool god = true) =>
            Deck(1, null, god, HlTune.Seed, r => { foreach (var c in r.District.Chunks) if (c != null && c.Kind == ChunkKind.Span && c.State == ChunkState.Standing && r.SpanInBand(c, 3)) r.District.Break(c); });

        [Test]
        public void NoDeck_ItLandsOnTheStreet()
        {
            var r = NoDeck(); Land(r, out var b);
            Assert.IsTrue(b.Deck3); Assert.AreEqual(-1, b.Span); Assert.AreEqual(Raid.DeckOpen, b.DeckStep, "its opening smash still to come");
            Assert.Less(b.Y, RaidGen.DeckY, "on the street");
        }

        [Test]
        public void NoDeck_ItOpensWithAGroundSmash_NoSoonerThan3s()
        {
            var r = NoDeck(); int land = Land(r, out var b);
            Assert.AreEqual(HlRoster.DeckStreetSmashFirst, b.SmashCd, 1e-4f);
            float dz = b.Z > r.District.Grid.D / 2f ? -15f : 15f;
            var m = r.Mechs[0];
            r.DevTeleport(m, b.X, b.Z + dz, r.FloorAt(b.X, b.Z + dz, HlTune.MechRadius, b.Y + 1f));
            bool charged = false;
            // the mech is held 15 m from it (it walks at the mech), inside the smash's 8 to 22 m
            int t = RunTo(r, HlEv.SmashTell, 6 * Hz, out _, -1, () =>
            {
                foreach (var e in r.Events) if (e.Type == HlEv.WalkerCharge || (e.Type == HlEv.BossTell && e.B == 1)) charged = true;
                m.X = b.X; m.Z = b.Z + dz; m.Y = r.FloorAt(m.X, m.Z, HlTune.MechRadius, b.Y + 1f); m.Vx = m.Vz = m.Vy = 0; m.Grounded = true;
            });
            Assert.AreEqual(land + HlRoster.DeckStreetSmashFirst * Hz, t, 2);
            Assert.IsFalse(charged, "the smash opens");
            Assert.AreEqual(0, b.DeckStep, "the opening is spent: from here the D119 pillar rule applies");
        }

        // Verifier run 2026-11-18: under the deck a capped pillar is always in reach, so D119's "no pillar in reach" never let the opening smash
        // start. The fallback's opening smash ignores the pillar; it only waits for a mech in the smash's 8 to 22 m, for DeckStreetOpenWindow.
        [Test]
        public void NoDeck_TheOpeningLapses_WhenNoMechComesIntoItsRange()
        {
            var r = NoDeck(); int land = Land(r, out var b);
            var m = r.Mechs[0];
            float dz = b.Z > r.District.Grid.D / 2f ? -30f : 30f;   // beyond SmashHi 22 m
            bool smash = false;
            for (int i = 0; i < (int)((HlRoster.DeckStreetSmashFirst + HlRoster.DeckStreetOpenWindow) * Hz) + 2 * Hz; i++)
            {
                m.X = b.X; m.Z = b.Z + dz; m.Y = r.FloorAt(m.X, m.Z, HlTune.MechRadius, b.Y + 1f); m.Vx = m.Vz = m.Vy = 0; m.Grounded = true;
                Step(r);
                foreach (var e in r.Events) if (e.Type == HlEv.SmashTell) smash = true;
                r.Events.Clear();
            }
            Assert.IsFalse(smash, "no mech in range: no smash");
            Assert.AreEqual(0, b.DeckStep, "the opening lapsed: it fights as the Juggernaut does");
        }

        // ---- the wave-3 ease

        [Test]
        public void ItsSecondPhase_StartsAtHalfHealth()
        {
            var r = NoDeck(); Land(r, out var b);
            b.Hp = b.MaxHp * 0.55f; Step(r); Assert.AreEqual(1, b.Phase);
            b.Hp = b.MaxHp * 0.49f; Step(r); Assert.AreEqual(2, b.Phase);
        }

        [Test]
        public void AtAThirdHealth_NoEnrage_AndNoTickSwarm()
        {
            var r = NoDeck(); Land(r, out var b);
            b.Hp = b.MaxHp * 0.3f;
            bool swarm = false;
            for (int i = 0; i < 20 * Hz; i++)
            {
                Step(r);
                foreach (var e in r.Events) if (e.Type == HlEv.BossCall || (e.Type == HlEv.BossTell && e.B == 3) || (e.Type == HlEv.BossPhase && e.B == 3)) swarm = true;
                r.Events.Clear();
            }
            Assert.IsFalse(swarm); Assert.LessOrEqual(b.Phase, 2);
        }

        [Test]
        public void ItsKill_PaysTheUplinkJuggernautsScrapTimesPoint6()
        {
            var r = NoDeck(); Land(r, out var b);
            foreach (var e in r.Enemies) if (e != b) e.Alive = false;   // only the boss draws from the stream in the kill
            var m = r.Mechs[0];
            r.Rng.S = 0x1234567890ABCDEFUL;
            var rng = r.Rng;   // a copy: the same draw the kill makes
            int rolled = HlRoster.BossScrapMin + rng.Range(0, HlRoster.BossScrapMax - HlRoster.BossScrapMin + 1);
            float uplink = HlRoster.BossScrapMul * HlRoster.BossEase(1);
            int want = ScrapPayout.Cubes(r.Rules, new ScrapPayout.Kill { Rolled = rolled, EliteMul = uplink * HlRoster.DeckEase, Level = 1, Combo = m.Combo, ScrapStorm = r.Has(Condition.ScrapStorm) });
            int full = ScrapPayout.Cubes(r.Rules, new ScrapPayout.Kill { Rolled = rolled, EliteMul = uplink, Level = 1, Combo = m.Combo, ScrapStorm = r.Has(Condition.ScrapStorm) });
            r.Events.Clear(); r.DevKillAll();
            var ev = r.Events.Find(e => e.Type == HlEv.EnemyKilled && e.A == b.Id);
            Assert.AreEqual(HlEv.EnemyKilled, ev.Type, "the boss died");
            Assert.AreEqual(want, (int)Math.Round(ev.V), "x0.6 of the uplink Juggernaut's " + full);
            Assert.Less(want, full);
        }

        [Test]
        public void ItsKill_Pays25Bandwidth()
        {
            var r = NoDeck(); Land(r, out _);
            var m = r.Mechs[0]; m.Bw.Value = 0;
            r.DevKillAll();
            Assert.AreEqual(HlRoster.DeckBw * m.Bw.Gain, m.Bw.Value, 1e-3f);
        }

        // ---- co-op: the span, the trigger and the timings come from the sim, so a replay through inputs drops the same span on the same tick

        // Waves 1 and 2 empty and wave 3 the boss alone, so idle frames reach the road smash in about 20 s.
        internal static readonly RulesProfile Quick = RulesProfile.WardenUplink.With(p =>
        {
            p.Waves[0] = new[] { 0, 0, 0 }; p.Waves[1] = new[] { 0, 0, 0 }; p.Waves[2] = new[] { 0, 0, 1 };
            p.Roster[0] = new[] { 0, 0, 0 }; p.Roster[1] = new[] { 0, 0, 0 }; p.Roster[2] = new[] { 0, 0, 0 };
        });

        // GDD-D209: an Uplink raid's rosters before the boss come at the splices, so the first frame carries the host's dev jump to wave 3 (as the
        // console sends it, so a log replays it): the deck Juggernaut drops at once. Idle frames after that.
        internal static PilotInput[] QuickFrame(Raid r)
        {
            var f = BossStage.Frame(r);
            if (r.Tick == 0) f[0] = f[0].WithDev(DevOps.Set, DevOps.Wave, 3);
            return f;
        }

        static Raid Pair(InputLog log, out int smashTick, out int span)
        {
            var r = new Raid(HlTune.Seed, 2, true, HlTune.Seed, null, null, 1, null, Quick);
            smashTick = -1; span = -1;
            for (int t = 0; t < 40 * Hz && smashTick < 0; t++)
            {
                var f = QuickFrame(r); log.Record(f); r.Step(f);
                foreach (var e in r.Events) if (e.Type == HlEv.DeckSmash) { smashTick = r.Tick; span = e.B; }
                r.Events.Clear();
            }
            return r;
        }

        [Test]
        public void TwoMachines_DropTheSameSpanOnTheSameTick()
        {
            var log = new InputLog(HlTune.Seed, 2, null, 1, null, null, Quick);
            var host = Pair(log, out int tick, out int span);
            Assert.Greater(tick, 0, "the road smash came");
            var guest = log.Replay();
            int gSpan = -1;
            foreach (var e in guest.Events) if (e.Type == HlEv.DeckSmash) gSpan = e.B;
            Assert.AreEqual(span, gSpan, "the same span");
            Assert.AreEqual(host.Tick, guest.Tick); Assert.AreEqual(host.StateHash(), guest.StateHash(), "the same state on the same tick");
            var s = guest.District.Chunks[span];
            Assert.AreEqual(ChunkState.Creaking, s.State); Assert.AreEqual(HlTune.SpanCreakTime, s.Timer, 1e-6f, "its creak began on the last tick, as on the host");
        }
    }
}
