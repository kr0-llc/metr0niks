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

        [TestCase(1, 270f), TestCase(2, 486f), TestCase(3, 643f), TestCase(4, 734f), TestCase(5, 826f)]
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
            Assert.AreEqual(1, hits.Count); Assert.AreEqual(HlRoster.SmashDmg, hits[0].V, 1e-3f);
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
            Assert.Less(b.Y, y0 - 4f, "it came down with the span"); Assert.AreEqual(0, b.DeckStep); Assert.AreEqual(-1, b.Span);
        }

        [Test]
        public void ItLandsOnTheSpanTheTickTheSpanLands()
        {
            var r = Deck(); Land(r, out var b); int span = b.Span;
            RunTo(r, HlEv.DeckSmash, 15 * Hz, out _);
            int spanLanded = RunTo(r, HlEv.ChunkLanded, 5 * Hz, out _, span);
            Assert.AreEqual(0, b.DeckStep, "the same tick: ChunkLanded in District.Step, the boss's landing in its update");
            Assert.Greater(spanLanded, 0);
        }

        [Test]
        public void ItsCore_Opens2_5sAtTheLanding()
        {
            var r = Deck(); Land(r, out var b);
            RunTo(r, HlEv.DeckLand, 20 * Hz, out var ev);
            Assert.AreEqual(HlRoster.DeckCore, b.Weak, 1e-4f); Assert.IsTrue(b.CoreOpen); Assert.AreEqual(HlRoster.DeckCore, ev.V, 1e-4f);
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
            Assert.IsTrue(hits.Exists(e => e.B == 3 && Math.Abs(e.V - HlRoster.BossStompDmg) < 1e-3f), "the stomp (level 1: x1)");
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

        // ---- no deck: the street and an opening ground smash

        static Raid NoDeck(bool god = true) =>
            Deck(1, null, god, HlTune.Seed, r => { foreach (var c in r.District.Chunks) if (c != null && c.Kind == ChunkKind.Span && c.State == ChunkState.Standing && r.SpanInBand(c, 3)) r.District.Break(c); });

        [Test]
        public void NoDeck_ItLandsOnTheStreet()
        {
            var r = NoDeck(); Land(r, out var b);
            Assert.IsTrue(b.Deck3); Assert.AreEqual(-1, b.Span); Assert.AreEqual(0, b.DeckStep);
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
        public void ItsKill_Pays25Bandwidth()
        {
            var r = NoDeck(); Land(r, out _);
            var m = r.Mechs[0]; m.Bw.Value = 0;
            r.DevKillAll();
            Assert.AreEqual(HlRoster.DeckBw * m.Bw.Gain, m.Bw.Value, 1e-3f);
        }

        // ---- co-op: the span, the trigger and the timings come from the sim, so a replay through inputs drops the same span on the same tick

        // Waves 1 and 2 empty and wave 3 the boss alone, so idle frames reach the road smash in about 20 s.
        static readonly RulesProfile Quick = RulesProfile.WardenUplink.With(p =>
        {
            p.Waves[0] = new[] { 0, 0, 0 }; p.Waves[1] = new[] { 0, 0, 0 }; p.Waves[2] = new[] { 0, 0, 1 };
            p.Roster[0] = new[] { 0, 0, 0 }; p.Roster[1] = new[] { 0, 0, 0 }; p.Roster[2] = new[] { 0, 0, 0 };
        });

        static Raid Pair(InputLog log, out int smashTick, out int span)
        {
            var r = new Raid(HlTune.Seed, 2, true, HlTune.Seed, null, null, 1, null, Quick);
            smashTick = -1; span = -1;
            for (int t = 0; t < 40 * Hz && smashTick < 0; t++)
            {
                var f = BossStage.Frame(r); log.Record(f); r.Step(f);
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
