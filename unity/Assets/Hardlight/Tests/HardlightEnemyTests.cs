using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The roster beyond the riot drone and the police walker (GDD-D66, GDD-D71): rooftop sniper, tick drone, Bulwark and the wave-3
    // boss. One rule per test; the raid is driven by hand (an enemy placed where the rule is under test, a mech stood where it can see
    // it), no scene. The wave table's own rules are in Core (RosterTests); here the table is read through a real raid.
    public class HardlightEnemyTests
    {
        static Raid Quiet(params string[] parts) => QuietLevel(1, parts);
        static Raid QuietLevel(int level, params string[] parts)
        {
            var l = Loadout.Starter(); foreach (var id in parts) l.Fitted[(int)Parts.Get(id).Slot] = id;
            return new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { l }, level);
        }

        static PilotInput At(float x, float y, float z, byte b = 0, float mx = 0, float mz = 0) => PilotInput.Make(mx, mz, x, y, z, b);
        static PilotInput Stand(Mech m, byte b = 0) { Raid.Forward(m.Aim, out float fx, out float fz); return At(m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, b); }
        static void Run(Raid r, int ticks, byte b = 0) { for (int i = 0; i < ticks; i++) r.Step(new[] { Stand(r.Mechs[0], b) }); }
        static int Count(Raid r, HlEv t) { int n = 0; foreach (var e in r.Events) if (e.Type == t) n++; return n; }
        static HlEvent First(Raid r, HlEv t) { foreach (var e in r.Events) if (e.Type == t) return e; Assert.Fail("no " + t); return default; }
        static bool Has(Raid r, HlEv t) { foreach (var e in r.Events) if (e.Type == t) return true; return false; }

        // A roster enemy standing (no drop-in) at x, z on the floor there.
        static Enemy Put(Raid r, EnemyKind kind, float x, float z, float hp = 0)
        {
            var e = r.SpawnAt(kind, false, x, z);
            e.Dropping = false; e.Y = r.FloorAt(x, z, e.R, r.Mechs[0].Y + 1.5f); e.Vy = 0; e.Cd = 999; e.Head = 0;   // on the floor at the mechs' level
            if (hp > 0) { e.Hp = e.MaxHp = hp; }
            r.Events.Clear();
            return e;
        }

        // Faces the enemy at a point and returns that heading.
        static void Face(Enemy e, float x, float z) => e.Head = (float)Math.Atan2(x - e.X, z - e.Z);

        // A mech on open ground with some room: the insertion plaza.
        static Mech Plaza(Raid r) => r.Mechs[0];

        // ================================================================== rooftop sniper

        static void Land(Raid r, Enemy e) { for (int i = 0; i < 600 && e.Dropping; i++) r.Step(null); }

        [Test]
        public void Sniper_Lands_OnATopOfAChunk_WithALineOfSightToAMech()
        {
            var r = Quiet(); var m = Plaza(r);
            r.Spawn(3);
            var s = r.Enemies[0];
            Assert.AreEqual(EnemyKind.Sniper, s.Kind);
            Land(r, s);
            Assert.IsFalse(s.Dropping);
            Assert.GreaterOrEqual(s.Perch, 0, "it found a roof, not the street");
            var c = r.District.Chunks[s.Perch];
            Assert.IsTrue(c.Kind == ChunkKind.Block || c.Kind == ChunkKind.Span);
            Assert.AreEqual(c.MaxY + 1, s.Y, 0.01f, "it stands on the chunk's top");
            Assert.IsTrue(r.Los(s.X, s.Y + s.H * 0.8f, s.Z, m.X, m.Y + HlTune.ChestY, m.Z), "it sees the mech from there");
            float d = (float)Math.Sqrt((s.X - m.X) * (s.X - m.X) + (s.Z - m.Z) * (s.Z - m.Z));
            Assert.That(d, Is.InRange(HlRoster.SniperRangeLo, HlRoster.SniperRangeHi));
        }

        // A landed sniper with the mech in view, its cooldown spent, nothing else moving.
        static Enemy Perched(Raid r)
        {
            r.Spawn(3); var s = r.Enemies[0]; Land(r, s);
            s.Cd = 0; s.JumpIn = 999; s.Retry = 0; r.Events.Clear();
            return s;
        }

        [Test]
        public void Sniper_TellsWithALaser_ThenLocks_ThenFiresOneShotAtTheLockedPoint()
        {
            var r = Quiet(); var m = Plaza(r); var s = Perched(r);
            float armor = m.Armor, lockedAt = -1, firedAt = -1, tellAt = -1; bool hit = false;
            for (int i = 0; i < 360 && firedAt < 0; i++)
            {
                r.Step(new[] { Stand(m) });
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.SniperTell && e.B == 0 && tellAt < 0) tellAt = r.Clock;
                    if (e.Type == HlEv.SniperLock && lockedAt < 0) lockedAt = r.Clock;
                    if (e.Type == HlEv.SniperShot) { firedAt = r.Clock; hit = e.B == 1; }
                }
                r.Events.Clear();
            }
            Assert.Greater(tellAt, -1f, "the laser came on"); Assert.Greater(lockedAt, tellAt, "then it locked"); Assert.Greater(firedAt, lockedAt, "then it fired");
            Assert.AreEqual(HlRoster.SniperWind - HlRoster.SniperLockAt, lockedAt - tellAt, 0.05f, "locks the last 0.35 s");
            Assert.AreEqual(HlRoster.SniperWind, firedAt - tellAt, 0.05f, "a long wind-up");
            Assert.IsTrue(hit, "a mech that stood still is hit");
            Assert.AreEqual(armor - HlRoster.SniperDmg * s.DmgMul, m.Armor, 0.01f);
        }

        [Test]
        public void Sniper_ShotMissesAMechThatMovedOffTheLockedPoint()
        {
            var r = Quiet(); var m = Plaza(r); var s = Perched(r);
            float armor = m.Armor; bool shot = false;
            for (int i = 0; i < 360 && !shot; i++)
            {
                r.Step(new[] { Stand(m) });
                if (Has(r, HlEv.SniperLock)) { m.X += 6f; if (r.Blocked(m.X, m.Z, m.Y, HlTune.MechRadius, HlTune.MechHeight)) m.X -= 12f; }   // a dash's worth, once locked
                foreach (var e in r.Events) if (e.Type == HlEv.SniperShot) { shot = true; Assert.AreEqual(0, e.B, "it hit the air where the mech was"); }
                r.Events.Clear();
            }
            Assert.IsTrue(shot); Assert.AreEqual(armor, m.Armor, 0.01f);
        }

        [Test]
        public void Sniper_HopsToAnotherPerch_WhenAMechComesClose()
        {
            var r = Quiet(); var m = Plaza(r); var s = Perched(r);
            int was = s.Perch; float x0 = s.X;
            // walk the mech to within SniperNearHop of the sniper (the sim reads distance on the ground plane)
            m.X = s.X - 8f; m.Z = s.Z; m.Y = r.FloorAt(m.X, m.Z, HlTune.MechRadius, 40);
            bool hopped = false;
            for (int i = 0; i < 120 && !hopped; i++) { r.Step(new[] { Stand(m) }); hopped = Has(r, HlEv.SniperHop); }
            Assert.IsTrue(hopped, "a mech inside SniperNearHop sends it hopping");
            Assert.AreEqual(EState.Jump, s.State);
            Run(r, (int)((HlRoster.SniperCrouch + HlRoster.SniperHopTime * 4) * 60) + 5);
            Assert.AreEqual(EState.Hunt, s.State); Assert.AreNotEqual(was, s.Perch, "on a different chunk");
        }

        [Test]
        public void Sniper_FallsWhenItsPerchBreaks_TakesDamageAndAStun_ThenLooksForANewOne()
        {
            HlTune.CrackdownOn = false;   // GDD-D179's low-Crackdown health would change this run's kills; the rule here is the sniper's fall
            try
            {
                var r = Quiet(); var m = Plaza(r); var s = Perched(r);
                var perch = r.District.Chunks[s.Perch]; float hp = s.Hp, y0 = s.Y;
                r.District.Break(perch);
                foreach (var c in r.District.Chunks)   // the sniper is big now: a neighbouring roof within a short drop under its feet would catch it, so that goes too
                    if (c.State == ChunkState.Standing && c.MaxY + 1 >= y0 - HlRoster.SniperFallMin && s.X > c.MinX - HlRoster.SniperRadius && s.X < c.MaxX + 1 + HlRoster.SniperRadius && s.Z > c.MinZ - HlRoster.SniperRadius && s.Z < c.MaxZ + 1 + HlRoster.SniperRadius) r.District.Break(c);
                bool fell = false;
                var trace = new System.Text.StringBuilder();
                for (int i = 0; i < 240 && !fell; i++) { r.Step(new[] { Stand(m) }); fell = Has(r, HlEv.SniperFell); foreach (var e in r.Events) if (e.A == s.Id || e.Type == HlEv.ChunkFall || e.Type == HlEv.ChunkBroken) trace.Append(i + ":" + e.Type + " "); if (i % 20 == 0) trace.Append("[y" + s.Y.ToString("0.0") + " " + s.State + "] "); r.Events.Clear(); }
                Assert.IsTrue(fell, "it hit the street: state " + s.State + " y " + s.Y + " from " + y0 + " perch " + s.Perch + " fallFrom " + s.FallFrom + " stag " + s.Stag + " hp " + s.Hp + "/" + hp + " " + trace);
                Assert.Less(s.Y, y0 - HlRoster.SniperFallMin);
                Assert.That(s.Hp, Is.LessThanOrEqualTo(hp - HlRoster.SniperFallDmg + 0.5f), "the fall hurt");
                Assert.Greater(s.Stag, 0f, "and stunned it"); Assert.AreEqual(-1, s.Perch);
                s.Retry = 0; s.JumpIn = 0;
                bool hop = false;
                for (int i = 0; i < 400 && !hop; i++) { r.Step(new[] { Stand(m) }); hop = Has(r, HlEv.SniperHop); }
                Assert.IsTrue(hop, "once it can move it jumps back up to a roof");
            }
            finally { HlTune.CrackdownOn = true; }
        }

        [Test]
        public void Sniper_BlackoutShutsItOff_ItStaysOnItsPerchAndNeverTells()
        {
            var r = Quiet(); var m = Plaza(r); var s = Perched(r);
            r.Blackouts.Add(new Blackout { Id = 1, X = s.X, Z = s.Z, T = 20f, Hit = new System.Collections.Generic.List<int>() });
            s.JumpIn = 999; s.T = -999;
            float x0 = s.X, y0 = s.Y, z0 = s.Z;
            int tells = 0; for (int i = 0; i < 300; i++) { r.Step(new[] { Stand(m) }); tells += Count(r, HlEv.SniperTell); r.Events.Clear(); s.T = -999; }
            Assert.Greater(s.Off, 0f, "it is shut off");
            Assert.AreEqual(0, tells);
            Assert.AreEqual(x0, s.X, 1e-3f); Assert.AreEqual(y0, s.Y, 1e-3f); Assert.AreEqual(z0, s.Z, 1e-3f);
        }

        [Test]
        public void Sniper_PingRevealsAndMarksIt_ItTakesMoreFromEveryHit()
        {
            var r = Quiet(); var s = Perched(r);
            float plain = r.hitEnemy(s, 10, 0, HitKind.Light, Grade.None);
            s.Ping = 5f;
            float pinged = r.hitEnemy(s, 10, 0, HitKind.Light, Grade.None);
            Assert.Greater(pinged, plain);
        }

        [Test]
        public void Sniper_NeverTakesAPod()
        {
            var r = Quiet(); var s = Put(r, EnemyKind.Sniper, 40f, 140f);
            var pod = new Pod { Id = 1, Type = PodType.Repair, X = s.X, Y = s.Y, Z = s.Z, Landed = true };
            r.Pods.Add(pod); s.Hp = 10; Run(r, 3);
            Assert.AreEqual(1, r.Pods.Count);
        }

        // ================================================================== tick drone

        static Enemy Tick(Raid r, float x, float z) => Put(r, EnemyKind.Tick, x, z);

        [Test]
        public void Tick_RunsAtAMechAndLatchesOn()
        {
            var r = Quiet(); var m = Plaza(r);
            Raid.Forward(m.Aim, out float fx, out float fz);
            var t = Tick(r, m.X + fx * 14f, m.Z + fz * 14f); t.Cd = 0;
            bool latched = false;
            for (int i = 0; i < 180 && !latched; i++) { r.Step(new[] { Stand(m) }); latched = t.Latch == 0; }
            Assert.IsTrue(latched, "it closed 14 m and latched"); Assert.AreEqual(1, Count(r, HlEv.TickLatched));
        }

        [Test]
        public void Tick_LatchedTicks_AddHeatEverySecond_UntilShakenOff()
        {
            Mech A(int ticks)
            {
                var r = Quiet(); var m = Plaza(r); m.Heat = 50f;
                for (int k = 0; k < ticks; k++) { var t = Tick(r, m.X, m.Z); t.Latch = 0; t.Id += k; }
                Run(r, 60);
                return m;
            }
            float plain = A(0).Heat, withTwo = A(2).Heat;
            Assert.AreEqual(2 * HlRoster.TickHeat, withTwo - plain, 0.6f, "each latched tick adds TickHeat a second");
        }

        [Test]
        public void Tick_ADashFlingsEveryRidingTickOffAndStunsIt()
        {
            var r = Quiet(); var m = Plaza(r);
            var a = Tick(r, m.X, m.Z); var b = Tick(r, m.X, m.Z); a.Latch = 0; b.Latch = 0;
            r.Step(new[] { Stand(m, PilotInput.Dash) });
            Assert.AreEqual(-1, a.Latch); Assert.AreEqual(-1, b.Latch);
            Assert.Greater(a.Stag, 0f); Assert.AreEqual(2, Count(r, HlEv.TickShaken));
            foreach (var e in r.Events) if (e.Type == HlEv.TickShaken) Assert.AreEqual(0f, e.V);
        }

        [Test]
        public void Tick_AHeavyHitSmashesEveryRidingTick_AnyGrade()
        {
            var r = Quiet(); var m = Plaza(r);
            var a = Tick(r, m.X, m.Z); var b = Tick(r, m.X, m.Z); a.Latch = 0; b.Latch = 0;
            r.firePile(m, Grade.Miss);
            Assert.IsFalse(a.Alive); Assert.IsFalse(b.Alive);
            foreach (var e in r.Events) if (e.Type == HlEv.TickShaken) Assert.AreEqual(1f, e.V);
        }

        [Test]
        public void Tick_ImpactHitsHurtThreeTimesOver_CryoVentAndMortarSplashKillIt()
        {
            var r = QuietLevel(1, "vent"); var m = Plaza(r);
            var t = Tick(r, m.X + 6f, m.Z); var d = r.SpawnAt(EnemyKind.Drone, false, m.X + 6f, m.Z + 3f); d.Dropping = false; d.Hp = d.MaxHp = 1000; d.Y = t.Y + HlTune.DroneHover; d.Cd = 999;
            r.Events.Clear();
            r.Step(new[] { Stand(m, PilotInput.Ability) });
            Assert.IsFalse(t.Alive, "the vent's 8 damage counts three times: dead at 18 health");
            Assert.AreEqual(1000 - Math.Round(HlTune.VentDmg * m.Stats.DmgMul), d.Hp, 0.01f, "a drone only takes the 8");
            var t2 = Tick(r, m.X + 20f, m.Z);
            r.hitEnemy(t2, HlTune.MortarEdge, 0, HitKind.Impact, Grade.None);
            Assert.IsFalse(t2.Alive, "even the edge of a mortar splash (15) kills it");
        }

        [Test]
        public void Tick_PackLandsTogether_AllWithinAFewMetresAndFewTenthsOfASecond()
        {
            var rules = RulesProfile.Default.With(p => p.Roster[0] = new[] { 0, 4, 0 });
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, rules);
            var times = new List<float>();
            for (int i = 0; i < 600 && times.Count < 4; i++)
            {
                r.Step(new[] { Stand(r.Mechs[0]) });
                foreach (var e in r.Events) if (e.Type == HlEv.EnemySpawn && e.B == (int)EnemyKind.Tick) times.Add(r.Clock);
                r.Events.Clear();
            }
            Assert.AreEqual(4, times.Count);
            Assert.Less(times[3] - times[0], 0.5f, "a tenth of a second apart, not a wave stagger");
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var e in r.Enemies) if (e.Kind == EnemyKind.Tick) { minX = Math.Min(minX, e.X); maxX = Math.Max(maxX, e.X); minZ = Math.Min(minZ, e.Z); maxZ = Math.Max(maxZ, e.Z); }
            Assert.Less(Math.Max(maxX - minX, maxZ - minZ), 3 * HlRoster.TickPackSpread + 1f, "one pack");
        }

        [Test]
        public void Tick_NeverTakesAPod()
        {
            var r = Quiet(); var t = Tick(r, 40f, 140f); t.Hp = 1;
            r.Pods.Add(new Pod { Id = 1, Type = PodType.Repair, X = t.X, Y = t.Y, Z = t.Z, Landed = true });
            Run(r, 3);
            Assert.AreEqual(1, r.Pods.Count);
        }

        // ================================================================== Bulwark

        // A Bulwark with the mech 12 m ahead of it (its shield faces the mech) and its clock stopped.
        static Enemy Wall(Raid r, out Mech m)
        {
            m = Plaza(r);
            var b = Put(r, EnemyKind.Bulwark, m.X + 14f, m.Z); b.State = EState.Recover; b.T = 99999f;
            Face(b, m.X, m.Z);
            return b;
        }

        [Test]
        public void Shield_BlocksMinigunAndRail_FromTheFront()
        {
            var r = Quiet(); var b = Wall(r, out _); float hp = b.Hp;
            Assert.AreEqual(0f, r.hitEnemy(b, 4, 0, HitKind.Light, Grade.None));
            Assert.AreEqual(0f, r.hitEnemy(b, HlTune.RailDmg, 0, HitKind.Light, Grade.None, true), "the rail's slug is blocked too");
            Assert.AreEqual(hp, b.Hp); Assert.AreEqual(2, Count(r, HlEv.ShieldBlock));
        }

        [Test]
        public void Shield_DoesNotBlock_FromBehind()
        {
            var r = Quiet(); var b = Wall(r, out _); b.Head += (float)Math.PI;     // turned its back
            float d = r.hitEnemy(b, 8, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(Math.Round(8 * HlTune.WalkerMinigun * HlRoster.BulwarkBackMul), d, "it takes the armoured half, and the back is the weak side");
        }

        [Test]
        public void Shield_BlocksAGoodHeavyFromTheFront_ButAPerfectOneBreaksItAndGoesThrough()
        {
            var r = Quiet(); var b = Wall(r, out _); float hp = b.Hp;
            Assert.AreEqual(0f, r.hitEnemy(b, HlTune.PileDmg, 0, HitKind.Heavy, Grade.Good), "Good is blocked");
            Assert.AreEqual(0f, b.Shield);
            float d = r.hitEnemy(b, HlTune.PileDmg, 0, HitKind.Heavy, Grade.Perfect);
            Assert.Greater(d, 0f, "the Perfect's damage goes through"); Assert.AreEqual(HlRoster.ShieldBreak, b.Shield, 0.001f);
            Assert.Greater(b.Stag, 0f, "and staggers it");
            Assert.Greater(r.hitEnemy(b, 8, 0, HitKind.Light, Grade.None), 0f, "while it is down the minigun gets through");
        }

        [Test]
        public void Shield_APerfectHeavyFromTheSideBreaksItToo()
        {
            var r = Quiet(); var b = Wall(r, out var m); b.Head += (float)Math.PI / 2f;   // the mech is now 90 degrees off its front
            Assert.IsFalse(Raid.InFront(b, m.X, m.Z));
            r.hitEnemy(b, HlTune.PileDmg, 0, HitKind.Heavy, Grade.Perfect);
            Assert.AreEqual(HlRoster.ShieldBreak, b.Shield, 0.001f);
        }

        [Test]
        public void Shield_ACollapseOnTheBulwarkBreaksIt()
        {
            var r = Quiet(); var b = Wall(r, out _);
            r.hitEnemy(b, HlTune.LandEnemyDmg, -1, HitKind.Collapse, Grade.None);
            Assert.AreEqual(HlRoster.ShieldBreak, b.Shield, 0.001f);
        }

        [Test]
        public void Shield_ComesBackAfterFiveSeconds()
        {
            var r = Quiet(); var b = Wall(r, out var m); b.State = EState.Hunt; b.Cd = 999;
            r.hitEnemy(b, HlTune.PileDmg, 0, HitKind.Heavy, Grade.Perfect); b.Stag = 0;
            Run(r, (int)(HlRoster.ShieldBreak * 60) - 10); Assert.Greater(b.Shield, 0f);
            Run(r, 20); Assert.AreEqual(0f, b.Shield); Assert.IsTrue(Has(r, HlEv.ShieldUp) || b.Shield == 0f);
        }

        [Test]
        public void Shield_ReadsABlastFromWhereItLands_NotFromTheMech()
        {
            var r = Quiet("mortar"); var m = Plaza(r);
            var b = Put(r, EnemyKind.Bulwark, m.X + 30f, m.Z); b.State = EState.Recover; b.T = 99999f; Face(b, m.X, m.Z);   // facing the mech
            float hp = b.Hp;
            r.Shells.Add(new Shell { X = b.X - 2f, Y = b.Y, Z = b.Z, T = 0.001f, By = 0, Idx = 0 });           // lands on its front, the mech's side
            r.Step(new[] { Stand(m) });
            Assert.AreEqual(hp, b.Hp, "blocked");
            r.Shells.Add(new Shell { X = b.X + 2f, Y = b.Y, Z = b.Z, T = 0.001f, By = 0, Idx = 0 });           // lands behind it
            r.Step(new[] { Stand(m) });
            Assert.Less(b.Hp, hp, "a blast behind it goes through");
        }

        [Test]
        public void Bulwark_IsSlowToTurn()
        {
            var r = Quiet(); var m = Plaza(r);
            var b = Put(r, EnemyKind.Bulwark, m.X + 30f, m.Z); b.Cd = 999;
            b.Head = (float)Math.Atan2(m.X - b.X, m.Z - b.Z) + (float)Math.PI;   // facing straight away from the mech
            float h0 = b.Head;
            Run(r, 60);
            float turned = Math.Abs((float)Math.Atan2(Math.Sin(b.Head - h0), Math.Cos(b.Head - h0)));
            Assert.AreEqual(HlRoster.BulwarkTurn, turned, 0.15f, "about a radian in a second");
        }

        [Test]
        public void Bulwark_TellsThenBashes_HurtsAndShovesAMechInFront()
        {
            var r = Quiet(); var m = Plaza(r);
            Raid.Forward(m.Aim, out float fx, out float fz);
            var b = Put(r, EnemyKind.Bulwark, m.X + fx * 5.8f, m.Z + fz * 5.8f); b.Cd = 0; Face(b, m.X, m.Z);
            float armor = m.Armor; bool tell = false, bash = false;
            for (int i = 0; i < 90 && !bash; i++)
            {
                r.Step(new[] { Stand(m) });
                if (Has(r, HlEv.BulwarkTell)) tell = true;
                if (Has(r, HlEv.BulwarkBash)) { bash = true; Assert.IsTrue(tell, "the tell comes first"); Assert.AreEqual(1, First(r, HlEv.BulwarkBash).B); }
                r.Events.Clear();
            }
            Assert.IsTrue(bash);
            Assert.AreEqual(armor - HlRoster.BashDmg * b.DmgMul, m.Armor, 0.01f); Assert.Greater(m.ShoveT, 0f);
        }

        [Test]
        public void Bulwark_BashKnocksAPillar()
        {
            var r = Quiet(); r.Mechs[0].Dead = true;
            Chunk pillar = null; foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Pillar) { pillar = c; break; }
            var b = Put(r, EnemyKind.Bulwark, pillar.CentreX - 5f, pillar.CentreZ); b.Head = (float)Math.PI / 2f;
            b.State = EState.Tell; b.T = 0.01f; b.Cx = 1; b.Cz = 0; float hp = pillar.Hp;
            Run(r, 5);
            Assert.AreEqual(hp - HlRoster.BashStruct, pillar.Hp, 0.01f);
        }

        // ================================================================== the boss

        [Test]
        public void Boss_Has1500Hp_AndTakesMostDamageThroughItsWeakPoints()
        {
            Assert.AreEqual(1500f, HlRoster.BossHp);   // kr0 2026-11-18: "much more terrifying" (was 900)
            var r = QuietLevel(3); var b = BossAt(r, out _); b.Hp = b.MaxHp = 10000f; b.Weak = 0;
            float closed = r.hitEnemy(b, 100f, 0, HitKind.Impact, Grade.None);
            b.Weak = 3f;
            float open = r.hitEnemy(b, 100f, 0, HitKind.Impact, Grade.None);
            Assert.AreEqual(60f, closed, 0.5f, "outside a window: x0.6");
            Assert.AreEqual(200f, open, 0.5f, "inside a window: x2");
        }

        [Test]
        public void AMarkedEnemyFarFromEveryMech_IsDroppedInAgain_AfterTheStragglerDelay()
        {
            var r = QuietLevel(3); var m = r.Mechs[0];
            var far = Put(r, EnemyKind.Walker, m.X + 60f, m.Z); far.Marked = true;
            var near = Put(r, EnemyKind.Walker, m.X + 20f, m.Z); near.Marked = true;
            var unmarked = Put(r, EnemyKind.Walker, m.X + 60f, m.Z + 5f);
            float t = 0, dt = 1f / FixedClock.Hz;
            while (t < HlTune.StragAfter - 0.5f) { Assert.IsFalse(r.stragglerRecall(far, dt)); Assert.IsFalse(r.stragglerRecall(near, dt)); Assert.IsFalse(r.stragglerRecall(unmarked, dt)); t += dt; }
            Assert.IsFalse(far.Dropping, "not yet");
            while (t < HlTune.StragAfter + 1f && !far.Dropping) { r.stragglerRecall(far, dt); t += dt; }
            Assert.IsTrue(far.Dropping, "dropped in again");
            Assert.IsTrue(Has(r, HlEv.EnemySpawn));
            Assert.IsFalse(near.Dropping); Assert.IsFalse(unmarked.Dropping);
        }

        [Test]
        public void Boss_IsDroppedInAgain_WhenMarkedAndParkedFarAway()
        {
            var r = QuietLevel(3); var b = BossAt(r, out var m, 70f); b.Marked = true;
            bool dropped = false;
            for (float t = 0; t < HlTune.StragAfter + 2f && !dropped; t += 1f / FixedClock.Hz) dropped = r.stragglerRecall(b, 1f / FixedClock.Hz);
            Assert.IsTrue(dropped);
        }

        [Test]
        public void Boss_IsTwoAndAHalfMechHeights_AndFitsAStreet()
        {
            Assert.AreEqual(2.5f, HlRoster.BossHeight / HlTune.MechHeight, 0.01f);
            Assert.LessOrEqual(2 * HlRoster.BossRadius, 12f, "inside the 12 m street");
        }

        static Enemy BossAt(Raid r, out Mech m, float dist = 30f)
        {
            m = Plaza(r); Raid.Forward(m.Aim, out float fx, out float fz);
            var b = Put(r, EnemyKind.Boss, m.X + fx * dist, m.Z + fz * dist); b.Phase = 1; b.Aux = 999; b.Swarm = 999; b.BlockCd = 999; b.SmashCd = 999;   // no shield block (GDD-D105) and no ground smash (GDD-D119) unless a test asks
            return b;
        }

        [Test]
        public void Boss_PhasesFollowItsHealth_OneEventEach()
        {
            var r = QuietLevel(3); var b = BossAt(r, out var m);
            Run(r, 2); Assert.AreEqual(1, b.Phase);
            b.Hp = b.MaxHp * 0.6f; Run(r, 2);
            Assert.AreEqual(2, b.Phase); Assert.AreEqual(2, First(r, HlEv.BossPhase).B);
            r.Events.Clear(); b.Hp = b.MaxHp * 0.3f; Run(r, 2);
            Assert.AreEqual(3, b.Phase); Assert.AreEqual(1, Count(r, HlEv.BossPhase));
            r.Events.Clear(); Run(r, 5); Assert.AreEqual(0, Count(r, HlEv.BossPhase), "no repeats");
        }

        [Test]
        public void Boss_Phase1_ChargesAfterATell_AndRamsAMech()
        {
            var r = QuietLevel(3); var b = BossAt(r, out var m, 14f); b.Cd = 0;
            float armor = m.Armor; bool tell = false, charge = false;
            for (int i = 0; i < 240; i++)
            {
                r.Step(new[] { Stand(m) });
                if (Has(r, HlEv.BossTell)) tell = true;
                if (Has(r, HlEv.WalkerCharge)) { charge = true; Assert.IsTrue(tell); }
                r.Events.Clear();
                if (m.Armor < armor) break;
            }
            Assert.IsTrue(charge); Assert.Less(m.Armor, armor, "the ram hurt");
        }

        [Test]
        public void Boss_Phase2_SlamTearsOutAPillarPairAndTheSpanFalls_AndItsWeakPointsOpen()
        {
            var r = QuietLevel(3); var m = Plaza(r);
            Chunk cap = null; foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Cap) { cap = c; break; }
            var pil = r.District.Chunks[cap.Holds[0]];
            m.X = pil.CentreX - 14f; m.Z = pil.CentreZ; m.Y = r.FloorAt(m.X, m.Z, HlTune.MechRadius, 40);
            var b = Put(r, EnemyKind.Boss, pil.CentreX - 22f, pil.CentreZ); b.Phase = 2; b.Aux = 0; b.Swarm = 999; b.BlockCd = 999; b.Hp = b.MaxHp * 0.6f;
            bool tell = false, slam = false, creaked = false, fell = false;
            for (int i = 0; i < 360 && !slam; i++)
            {
                r.Step(new[] { Stand(m) });
                foreach (var e in r.Events) { if (e.Type == HlEv.BossTell && e.B == 2) tell = true; if (e.Type == HlEv.BossSlam) { slam = true; Assert.AreEqual(2, e.B, "the pillar and its partner"); } if (e.Type == HlEv.ChunkCreak && e.B == (int)ChunkKind.Cap) creaked = true; }
                r.Events.Clear();
            }
            Assert.IsTrue(tell && slam);
            foreach (int pid in cap.Holds) Assert.AreEqual(ChunkState.Gone, r.District.Chunks[pid].State);
            Assert.Greater(b.Weak, 0f, "its weak points are open");
            for (int i = 0; i < 240; i++) { r.Step(new[] { Stand(m) }); foreach (var e in r.Events) { if (e.Type == HlEv.ChunkCreak && e.B == (int)ChunkKind.Cap) creaked = true; if (e.Type == HlEv.ChunkFall && e.B == (int)ChunkKind.Span) fell = true; } r.Events.Clear(); }
            Assert.IsTrue(creaked, "the cap beam lost its support"); Assert.IsTrue(fell, "and the span it held came down");
        }

        [Test]
        public void Boss_WeakPointsOpen_HitsCountDoubleAndIgnoreArmour()
        {
            var r = QuietLevel(3); var b = BossAt(r, out _);
            float closed = r.hitEnemy(b, 8, 0, HitKind.Light, Grade.None);
            b.Weak = 3f;
            float open = r.hitEnemy(b, 8, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(Math.Round(8 * HlTune.WalkerMinigun * HlRoster.BossOutsideMul), closed); Assert.AreEqual(8 * HlRoster.BossWeakMul, open);
        }

        [Test]
        public void Boss_Phase3_CallsATickSwarm_AndTheSwarmDiesWithIt()
        {
            var r = QuietLevel(3); var b = BossAt(r, out var m, 20f); b.Hp = b.MaxHp * 0.3f; b.Phase = 2; b.Cd = 999; b.Swarm = 0;
            bool called = false;
            for (int i = 0; i < 180 && !called; i++) { r.Step(new[] { Stand(m) }); called = Has(r, HlEv.BossCall); r.Events.Clear(); }
            Assert.IsTrue(called); Assert.AreEqual(3, b.Phase);
            int ticks = 0; foreach (var e in r.Enemies) if (e.Kind == EnemyKind.Tick && e.Owner == b.Id) ticks++;
            Assert.AreEqual(HlRoster.BossSwarmSize, ticks);
            r.hitEnemy(b, 99999f, 0, HitKind.Heavy, Grade.Perfect);
            foreach (var e in r.Enemies) if (e.Kind == EnemyKind.Tick) Assert.IsFalse(e.Alive, "its swarm goes down with it");
        }

        [Test]
        public void Boss_Dead_DropsASalvageCrate_AndBonusBandwidth()
        {
            var r = QuietLevel(3); var b = BossAt(r, out _); r.CarrierId = b.Id; r.Mechs[0].Loadout.CratePool = SalvageRules.Pool(CampaignSave.NewCampaign(7)); float bw = r.Mechs[0].Bw.Value;
            r.hitEnemy(b, 99999f, 0, HitKind.Heavy, Grade.Perfect);
            Assert.AreEqual(1, r.Crates.Count); Assert.AreEqual(1, Count(r, HlEv.CrateDropped)); Assert.AreEqual(1, Count(r, HlEv.BossDown));
            Assert.GreaterOrEqual(r.Mechs[0].Bw.Value - bw, HlTune.BwBoss - 0.01f);
        }

        [Test]
        public void Boss_IsNotKnockedBack()
        {
            var r = QuietLevel(3); var b = BossAt(r, out var m, 7f); Face(b, m.X, m.Z);
            float x0 = b.X; r.firePile(m, Grade.Perfect); Run(r, 30);
            Assert.AreEqual(0f, b.KnockT); Assert.Less(Math.Abs(b.X - x0), 1f);
        }

        // ================================================================== the wave table, through a real raid

        static List<byte> QueueOf(int level, int wave)
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, level);
            r.Wave = wave - 1; r.Breather = 0.001f; r.Step(null);
            Assert.AreEqual(wave, r.Wave);
            return new List<byte>(r.Queue);
        }

        [Test]
        public void Wave3_HoldsAnEliteAtEveryLevel_AndNoBoss()
        {
            // GDD-D108: the Juggernaut is the extraction event, met at wave 5 only; the wave-3 slot is an Elite on every level.
            for (int level = 1; level <= 5; level++)
            {
                var q = QueueOf(level, 3);
                Assert.IsTrue(q.Contains(2) && !q.Contains(6), $"level {level} keeps the Elite in wave 3");
            }
        }

        [Test]
        public void Wave5_HoldsTheJuggernautAtEveryLevel_InTheElitesSlot()
        {
            for (int level = 1; level <= 5; level++)
            {
                var q = QueueOf(level, 5);
                Assert.IsTrue(q.Contains(6) && !q.Contains(2), $"level {level}: the boss takes wave 5's Elite slot");
                Assert.AreEqual(6, q[0], "and it drops first");
            }
        }

        [Test]
        public void Roster_IsIntroducedInOrder_TicksThenBulwarkThenSniper()
        {   // GDD-D171 (kr0 2026-11-22): wave 2 opens with ticks and has no sniper; the rooftop sniper is first met at the Uplink (wave 5) at level 1
            int sniper = FirstWave(3), tick = FirstWave(4), bulwark = 99;
            Assert.AreEqual(99, FirstWave(5), "GDD-D190: no wave queues a Bulwark while they are off");
            RaidFixtures.WithBulwarks(() => bulwark = FirstWave(5));   // the order rule with the switch on
            Assert.AreEqual(2, tick, "ticks from wave 2 at level 1"); Assert.Less(tick, bulwark); Assert.LessOrEqual(bulwark, sniper);
            Assert.AreEqual(5, sniper, "the sniper at the Uplink");
            Assert.GreaterOrEqual(bulwark, 4, "Bulwarks from wave 4");
        }

        static int FirstWave(byte code)
        {
            for (int w = 1; w <= 5; w++) if (QueueOf(1, w).Contains(code)) return w;
            return 99;
        }

        [Test]
        public void LevelOne_WaveOne_HoldsRiotDronesAndOneWalker_NoRoster()
        {   // GDD-D138: a walker joins wave 1 (was drones only); still no sniper, tick, Bulwark or Elite. GDD-D171: two drones (was three)
            int drones = 0, walkers = 0;
            foreach (var k in QueueOf(1, 1)) { if (k == 0) drones++; else if (k == 1) walkers++; else Assert.Fail("only drones and walkers in wave 1, got kind " + k); }
            Assert.AreEqual(2, drones); Assert.AreEqual(1, walkers);
        }

        // ================================================================== the autopilot against the roster

        [Test]
        public void Autopilot_AtLevelThree_FightsTheWaveFiveBoss_AndTheLogShowsAllThreePhases()
        {
            var log = new System.Text.StringBuilder(); bool all = false;
            // GDD-D147: the hurl, the drone call and the shorter windows make the boss harder; the autopilot (no ace) took it to phase 3 on 8 of
            // seeds 1 to 20 on main and 2 of 20 with D147 (.NET harness, reviewer round 2). This test is the coverage of the three phases, so the
            // pilot is god (the difficulty is measured in tuning-runs/2026-11-19-smarter-mobs.md, not here).
            for (int seed = 1; seed <= 6 && !all; seed++)
            {
                var r = new Raid(seed, 1, true, HlTune.Seed, null, null, 3, LevelPlan.For(seed, 3));
                r.Dev.God = true;
                r.DevJumpWave(5);   // GDD-D108: the boss is wave 5's: jump straight to its drop on the terminal
                var ap = new HlAutopilot(0); var inp = new PilotInput[1];
                bool p1 = false, p2 = false, p3 = false, down = false; float p3At = 0; log.Clear();
                for (int t = 0; t < 60 * 600 && r.State == RaidState.Playing && !down && !(p3 && r.Clock > p3At + 15f); t++)   // stop 15 s into phase 3: the Editor runs this slowly
                {
                    inp[0] = ap.Next(r); r.Step(inp);
                    foreach (var e in r.Events)
                    {
                        if (e.Type == HlEv.BossPhase) { log.Append($"[boss phase {e.B} at {r.Clock:0} s, {e.V:P0} health] "); if (e.B == 1) p1 = true; else if (e.B == 2) p2 = true; else { p3 = true; p3At = r.Clock; } }
                        if (e.Type == HlEv.BossSlam) log.Append($"[slam: {e.B} pillars at {r.Clock:0} s] ");
                        if (e.Type == HlEv.BossCall) log.Append($"[calls {e.B} ticks at {r.Clock:0} s] ");
                        if (e.Type == HlEv.BossDown) { down = true; log.Append($"[boss down at {r.Clock:0} s in phase {e.V:0}] "); }
                    }
                    r.Events.Clear();
                }
                all = p1 && p2 && p3;
#if UNITY_2017_1_OR_NEWER
                if (all) UnityEngine.Debug.Log($"[autopilot level 3, seed {seed}] {log}");
#else
                if (all) System.Console.WriteLine($"[autopilot level 3, seed {seed}] {log}");
#endif
            }
            Assert.IsTrue(all, "some seed of six reaches the boss and takes it through all three phases; last log: " + log);
        }
    
        // ================================================================== kr0's first play: ticks, the sniper's leaps, a relentless Bulwark

        static Enemy Rider(Raid r, Mech m, int idShift = 0) { var t = Tick(r, m.X, m.Z); t.Latch = 0; t.T = 0; t.Id += idShift; return t; }

        [Test]
        public void Tick_LatchedForTheFuse_Detonates_HurtsTheMech_AndLeavesNoScrap()
        {
            var r = Quiet(); var m = Plaza(r); var t = Rider(r, m); r.Scraps.Clear();
            float armor = m.Armor; int kills = m.Kills;
            Run(r, (int)(HlRoster.TickFuse * 60) - 6);
            Assert.IsTrue(t.Alive, "not before the fuse is out"); Assert.AreEqual(0, Count(r, HlEv.TickBoom));
            Run(r, 12);
            Assert.IsFalse(t.Alive); Assert.AreEqual(1, Count(r, HlEv.TickBoom));
            Assert.AreEqual(armor - HlRoster.TickBlastDmg * t.DmgMul, m.Armor, 0.01f, "the blast: 10 (GDD-D138, was 6)");
            Assert.AreEqual(0, r.Scraps.Count, "no scrap"); Assert.AreEqual(kills, m.Kills, "and no kill credit");
            Assert.AreEqual(0, Count(r, HlEv.EnemyKilled));
        }

        [Test]
        public void Tick_BeepsInTheLastSecondOrSoBeforeItGoesOff_NotBefore()
        {
            var r = Quiet(); var m = Plaza(r); Rider(r, m);
            Run(r, (int)((HlRoster.TickFuse - HlRoster.TickBeepFrom) * 60) - 3);
            Assert.AreEqual(0, Count(r, HlEv.TickBeep), "quiet while the fuse is long");
            Run(r, (int)(HlRoster.TickBeepFrom * 60) - 3);
            int beeps = Count(r, HlEv.TickBeep);
            Assert.That(beeps, Is.InRange(3, 5), "three or four beeps");
            foreach (var e in r.Events) if (e.Type == HlEv.TickBeep) Assert.LessOrEqual(e.V, HlRoster.TickBeepFrom + 0.02f);
        }

        [Test]
        public void Tick_AJumpJetBurstShakesRidingTicksOff()
        {
            var r = Quiet(); var m = Plaza(r); var a = Rider(r, m);
            r.Step(new[] { Stand(m, PilotInput.Jet) });
            Assert.AreEqual(-1, a.Latch); Assert.AreEqual(1, Count(r, HlEv.TickShaken)); Assert.AreEqual(0f, First(r, HlEv.TickShaken).V);
            Assert.Greater(a.Stag, 0f);
        }

        [Test]
        public void Tick_APlasmaBeamStartingSmashesRidingTicks_AndTheWinchDoesToo()
        {
            var r = Quiet("plasma"); var m = Plaza(r); var a = Rider(r, m);
            r.Step(new[] { Stand(m, PilotInput.Heavy) });
            Assert.IsFalse(a.Alive, "lighting the beam smashed it");
            var r2 = Quiet("winch"); var m2 = Plaza(r2); var b = Rider(r2, m2);
            r2.firePile(m2, Grade.Good);
            Assert.IsFalse(b.Alive, "so does the winch's heavy");
        }

        [Test]
        public void Tick_TheCryoVentThrowsRidingTicksOff()
        {
            var r = Quiet("vent"); var m = Plaza(r); var a = Rider(r, m);
            r.Step(new[] { Stand(m, PilotInput.Ability) });
            Assert.AreEqual(-1, a.Latch); Assert.AreEqual(1, Count(r, HlEv.TickShaken));
        }

        [Test]
        public void Tick_APlasmaBeamAimedAtYourOwnBodyKillsRidingTicks()
        {
            var r = Quiet("plasma"); var m = Plaza(r);
            r.Step(new[] { Stand(m, PilotInput.Heavy) });                      // the beam is on, aimed down the street
            var a = Rider(r, m); r.Events.Clear();
            for (int i = 0; i < 6 && a.Alive; i++) r.Step(new[] { At(m.X + 1f, m.Y + HlTune.EyeHeight, m.Z, PilotInput.Heavy) });   // turned on itself
            Assert.IsFalse(a.Alive); Assert.AreEqual(2f, First(r, HlEv.TickShaken).V, "shot point-blank");
        }

        [Test]
        public void Tick_ARailSlugAimedAtYourOwnBodyKillsRidingTicks_AndOneAimedAwayDoesNot()
        {
            var r = Quiet("rail"); var m = Plaza(r); var a = Rider(r, m);
            r.Step(new[] { Stand(m, PilotInput.Fire) });
            Assert.IsTrue(a.Alive, "a slug down the street leaves it");
            Run(r, 90);
            r.Step(new[] { At(m.X + 1f, m.Y + HlTune.EyeHeight, m.Z, PilotInput.Fire) });
            Assert.IsFalse(a.Alive, "a slug at your own feet clears it");
        }

        [Test]
        public void Sniper_IsAboutOnePointFourTimesBigger()
        {
            Assert.AreEqual(1.3f * 1.4f, HlRoster.SniperRadius, 0.02f); Assert.AreEqual(3.6f * 1.4f, HlRoster.SniperHeight, 0.02f);
            var r = Quiet(); Plaza(r); r.Spawn(3); var s = r.Enemies[0];
            Assert.AreEqual(HlRoster.SniperRadius, s.R, 0.001f); Assert.AreEqual(HlRoster.SniperHeight, s.H, 0.001f);
        }

        // Drives a perched sniper through a hop and returns the events in order.
        static List<HlEv> HopOf(Raid r, Mech m, Enemy s, out int airTicks, out bool shotInAir)
        {
            m.X = s.X - 8f; m.Z = s.Z; m.Y = r.FloorAt(m.X, m.Z, HlTune.MechRadius, 40);
            var seq = new List<HlEv>(); airTicks = 0; shotInAir = false; bool started = false;
            for (int i = 0; i < 600; i++)
            {
                r.Step(new[] { Stand(m) });
                foreach (var e in r.Events) if (e.Type == HlEv.SniperCrouch || e.Type == HlEv.SniperHop || e.Type == HlEv.SniperLand) { seq.Add(e.Type); started = true; }
                bool air = s.State == EState.Jump && s.Crouch <= 0f && started;
                if (air) { airTicks++; if (s.Wind > 0 || Has(r, HlEv.SniperTell) || Has(r, HlEv.SniperShot)) shotInAir = true; }
                r.Events.Clear();
                if (started && s.State != EState.Jump) break;
            }
            return seq;
        }

        [Test]
        public void Sniper_Relocates_ByACrouchThenAQuickLeapThenALanding_NotAGlide()
        {
            var r = Quiet(); var m = Plaza(r); var s = Perched(r);
            var seq = HopOf(r, m, s, out int air, out bool shot);
            Assert.AreEqual(HlEv.SniperCrouch, seq[0], "the crouch is the tell");
            Assert.AreEqual(HlEv.SniperHop, seq[1]); Assert.AreEqual(HlEv.SniperLand, seq[seq.Count - 1]);
            int legs = 0; foreach (var e in seq) if (e == HlEv.SniperHop) legs++;
            Assert.AreEqual(legs * HlRoster.SniperHopTime * 60f, air, 4f * legs, "about 0.8 s in the air per leap");
            Assert.IsFalse(shot, "it never shoots airborne");
            Assert.AreEqual(EState.Hunt, s.State);
        }

        [Test]
        public void Sniper_ALeapIsABallisticArc_UpAndOverAndDown()
        {
            var r = Quiet(); var m = Plaza(r); var s = Perched(r);
            m.X = s.X - 8f; m.Z = s.Z; m.Y = r.FloorAt(m.X, m.Z, HlTune.MechRadius, 40);
            float peak = s.Y, mid = float.NaN, midExpect = float.NaN; bool left = false;   // a long hop is several legs in the 1.8x district: the arc is checked on the first one
            for (int i = 0; i < 400; i++)
            {
                r.Step(new[] { Stand(m) });
                if (s.State == EState.Jump && s.Crouch <= 0f && s.T > 0) { left = true; peak = Math.Max(peak, s.Y); if (float.IsNaN(mid) && s.T <= HlRoster.SniperHopTime * 0.5f) { mid = s.Y; midExpect = (s.Ay + s.Aux) * 0.5f + HlRoster.SniperHopArc; } }
                if (left && s.State != EState.Jump) break;
            }
            Assert.IsTrue(left);
            Assert.Greater(peak, Math.Max(s.Ay, s.Aux) + 1f, "it rises above both roofs");
            Assert.AreEqual(midExpect, mid, 0.6f, "the apex is the arc above the straight line");
        }

        [Test]
        public void Sniper_AFarPerchIsReachedByMoreThanOneLeap_EachNoLongerThanTheLeapMax()
        {
            // 2026-11-23 (hand-made map, frozen at c9be609d): the farthest perch the old fixture took has no roof to stand on between (the rule then makes the one long
            // leap, planLeg's last line); the fixture now takes the farthest perch that has a chain of roofs, found by trying the candidates far to near. The rule is unchanged.
            var r0 = Quiet(); Plaza(r0); var s0 = Perched(r0); var cands = new List<(float d, int id)>();
            foreach (var c in r0.District.Chunks)
            {
                if (c.State != ChunkState.Standing || (c.Kind != ChunkKind.Block && c.Kind != ChunkKind.Span) || c.MaxY + 1 < 6 || c.MaxY + 1 - s0.Y > HlRoster.SniperLeapRise) continue;
                float d = (c.CentreX - s0.X) * (c.CentreX - s0.X) + (c.CentreZ - s0.Z) * (c.CentreZ - s0.Z);
                float lim = 2f * HlRoster.SniperLeapMax - 2f; if (d < lim * lim && Math.Sqrt(d) > HlRoster.SniperLeapMax + 5f) cands.Add((d, c.Id));
            }
            Assert.IsNotEmpty(cands, "a perch out of one leap's reach");
            cands.Sort((x, y) => y.d.CompareTo(x.d));
            string last = "";
            for (int ci = 0; ci < cands.Count && ci < 60; ci++)
            {
                var r = Quiet(); var m = Plaza(r); var s = Perched(r); var far = r.District.Chunks[cands[ci].id];
                s.State = EState.Jump; s.Crouch = 0.01f; s.FinX = far.CentreX; s.FinZ = far.CentreZ; s.FinY = far.MaxY + 1; s.Perch = far.Id;
                int legs = 0; bool ok = true;
                for (int i = 0; i < 1200 && s.State == EState.Jump; i++)
                {
                    r.Step(new[] { Stand(m) });
                    foreach (var e in r.Events) if (e.Type == HlEv.SniperHop)
                    {
                        legs++;
                        float len = (float)Math.Sqrt((e.X2 - e.X) * (e.X2 - e.X) + (e.Z2 - e.Z) * (e.Z2 - e.Z));
                        if (len > HlRoster.SniperLeapMax + 0.5f) { ok = false; last = "leg " + legs + " from " + e.X + "," + e.Y + "," + e.Z + " to " + e.X2 + "," + e.Y2 + "," + e.Z2 + " final " + s.FinX + "," + s.FinY + "," + s.FinZ; }
                    }
                    r.Events.Clear();
                }
                if (ok && legs >= 2) return;   // a far perch reached by several leaps, none over the leap max
            }
            Assert.Fail("no far perch on the map is reached by several leaps each within the leap max (last long leg: " + last + ")");
        }

        [Test]
        public void Sniper_NeverPlansALeapOverTheMax_AndOnlyHopsToAPerchWithARoofChain()
        {
            // The gap reds A found on the frozen hand-made Undercity: a far perch with no roof between was reached by ONE leap of 50.9 m (planLeg's old last line).
            // Every far roof is tried as the final perch: when the chain says it is not reachable the sniper makes no leg over the max (it stays), when it is the
            // sniper arrives; and the one-leap-too-long case never shows.
            var r0 = Quiet(); Plaza(r0); var s0 = Perched(r0); int reach = 0, cut = 0, tried = 0;
            foreach (var c in r0.District.Chunks)
            {
                if (tried >= 16) break;   // enough far roofs (each builds a raid)
                if (c.State != ChunkState.Standing || (c.Kind != ChunkKind.Block && c.Kind != ChunkKind.Span) || c.MaxY + 1 < 6 || c.MaxY + 1 - s0.Y > HlRoster.SniperLeapRise) continue;
                float dd = (float)Math.Sqrt((c.CentreX - s0.X) * (c.CentreX - s0.X) + (c.CentreZ - s0.Z) * (c.CentreZ - s0.Z));
                if (dd < HlRoster.SniperLeapMax + 5f || dd > 2f * HlRoster.SniperLeapMax) continue;
                tried++;
                var r = Quiet(); var m = Plaza(r); var s = Perched(r); var far = r.District.Chunks[c.Id];
                bool chain = r.ChainReaches(s.X, s.Y, s.Z, far.CentreX, far.MaxY + 1, far.CentreZ);
                s.State = EState.Jump; s.Crouch = 0.01f; s.FinX = far.CentreX; s.FinZ = far.CentreZ; s.FinY = far.MaxY + 1; s.Perch = far.Id;
                for (int i = 0; i < 1500 && s.State == EState.Jump; i++)
                {
                    r.Step(new[] { Stand(m) });
                    foreach (var e in r.Events) if (e.Type == HlEv.SniperHop)
                        Assert.LessOrEqual(Math.Sqrt((e.X2 - e.X) * (e.X2 - e.X) + (e.Z2 - e.Z) * (e.Z2 - e.Z)), HlRoster.SniperLeapMax + 0.5f, "a leg over the leap max toward chunk " + c.Id);
                    r.Events.Clear();
                }
                if (chain) { reach++; Assert.AreEqual(far.CentreX, s.X, 6f, "a chained perch is reached"); } else cut++;
            }
            TestContext.WriteLine("chained " + reach + ", cut " + cut);
        }

        [Test]
        public void Sniper_NeverPlansALeapOverTheMax_AndOnlyHopsToAPerchWithARoofChain()
        {
            // The gap found on the frozen hand-made Undercity: a far perch with no roof between was reached by ONE leap of 50.9 m (planLeg's old last line).
            // Far roofs are tried as the final perch: no leg is ever over the leap max (a cut chain leaves the sniper where it is), and a chained perch is reached.
            var r0 = Quiet(); Plaza(r0); var s0 = Perched(r0); int reach = 0, cut = 0, tried = 0;
            foreach (var c in r0.District.Chunks)
            {
                if (tried >= 16) break;   // enough far roofs (each builds a raid)
                if (c.State != ChunkState.Standing || (c.Kind != ChunkKind.Block && c.Kind != ChunkKind.Span) || c.MaxY + 1 < 6 || c.MaxY + 1 - s0.Y > HlRoster.SniperLeapRise) continue;
                float dd = (float)Math.Sqrt((c.CentreX - s0.X) * (c.CentreX - s0.X) + (c.CentreZ - s0.Z) * (c.CentreZ - s0.Z));
                if (dd < HlRoster.SniperLeapMax + 5f || dd > 2f * HlRoster.SniperLeapMax) continue;
                tried++;
                var r = Quiet(); var m = Plaza(r); var s = Perched(r); var far = r.District.Chunks[c.Id];
                bool chain = r.ChainReaches(s.X, s.Y, s.Z, far.CentreX, far.MaxY + 1, far.CentreZ);
                s.State = EState.Jump; s.Crouch = 0.01f; s.FinX = far.CentreX; s.FinZ = far.CentreZ; s.FinY = far.MaxY + 1; s.Perch = far.Id;
                for (int i = 0; i < 1500 && s.State == EState.Jump; i++)
                {
                    r.Step(new[] { Stand(m) });
                    foreach (var e in r.Events) if (e.Type == HlEv.SniperHop)
                        Assert.LessOrEqual(Math.Sqrt((e.X2 - e.X) * (e.X2 - e.X) + (e.Z2 - e.Z) * (e.Z2 - e.Z)), HlRoster.SniperLeapMax + 0.5f, "a leg over the leap max toward chunk " + c.Id);
                    r.Events.Clear();
                }
                if (chain) { reach++; Assert.AreEqual(far.CentreX, s.X, 6f, "a chained perch is reached"); } else cut++;
            }
            TestContext.WriteLine("chained " + reach + ", cut " + cut);
            Assert.Greater(tried, 0, "far roofs to try");
        }

        [Test]
        public void Sniper_TwoRoofsFartherApartThanTheLeapMax_WithNothingBetween_AreNotChained()
        {
            var r = Quiet(); Plaza(r); var s = Perched(r);
            Assert.IsFalse(r.ChainReaches(s.X, s.Y, s.Z, s.X + 200f, s.Y, s.Z), "a spot 200 m off with no roof near it");
            Assert.IsTrue(r.ChainReaches(s.X, s.Y, s.Z, s.X + 10f, s.Y, s.Z), "one short leap");
        }

        [Test]
        public void Sniper_IsHittableWhileInTheAir()
        {
            var r = Quiet(); var m = Plaza(r); var s = Perched(r);
            m.X = s.X - 8f; m.Z = s.Z; m.Y = r.FloorAt(m.X, m.Z, HlTune.MechRadius, 40);
            for (int i = 0; i < 200 && !(s.State == EState.Jump && s.Crouch <= 0f && s.T > 0.3f); i++) r.Step(new[] { Stand(m) });
            Assert.AreEqual(EState.Jump, s.State); float hp = s.Hp;
            Assert.Greater(r.hitEnemy(s, 10f, 0, HitKind.Heavy, Grade.Good), 0f); Assert.Less(s.Hp, hp);
        }

        [Test]
        public void Bulwark_TurnsAtHalfTheFirstCut_AndSlowerStillMidCharge()
        {
            Assert.LessOrEqual(HlRoster.BulwarkTurn, 0.35f + 1e-4f);
            Assert.Less(HlRoster.BulwarkTellTurn, HlRoster.BulwarkTurn);
            var r = Quiet(); var m = Plaza(r);
            var b = Put(r, EnemyKind.Bulwark, m.X + 30f, m.Z); b.Cd = 999;
            b.State = EState.Tell; b.T = 99f; b.Cx = 0; b.Cz = -1; b.Head = 0;   // winding up a bash at something behind it
            Run(r, 60);
            float turned = Math.Abs((float)Math.Atan2(Math.Sin(b.Head), Math.Cos(b.Head)));
            Assert.AreEqual(HlRoster.BulwarkTellTurn, turned, 0.04f, "the wind-up barely turns");
        }

        [Test]
        public void Bulwark_KeepsWalkingAtAMechWhileItRecovers_AndWhileItStillTurns()
        {
            var r = Quiet(); var m = Plaza(r);
            var b = Put(r, EnemyKind.Bulwark, m.X + 30f, m.Z); b.Cd = 999; Face(b, m.X, m.Z);
            b.State = EState.Recover; b.T = 99f; float x0 = b.X;
            Run(r, 60);
            Assert.Less(b.X, x0 - 0.5f, "it kept coming through the recovery");
            var r2 = Quiet(); var m2 = Plaza(r2);
            var c = Put(r2, EnemyKind.Bulwark, m2.X + 30f, m2.Z); c.Cd = 999; c.Head = (float)Math.Atan2(m2.X - c.X, m2.Z - c.Z) + 1.2f;   // 70 degrees off
            float x1 = c.X, z1 = c.Z; Run(r2, 30);
            Assert.Greater(Math.Abs(c.X - x1) + Math.Abs(c.Z - z1), 0.05f, "it moves on while it turns round");
        }

        [Test]
        public void Bulwark_BashesAgainSoonerThanBefore()
        {
            Assert.LessOrEqual(HlRoster.BashCooldown, 1f); Assert.LessOrEqual(HlRoster.BashRecover, 0.5f + 1e-4f);
        }

        [Test]
        public void Bulwark_TheBackIsTheWeakSide_HitsFromBehindDoOneAndAHalfTimes()
        {
            var r = Quiet(); var m = Plaza(r);
            var b = Put(r, EnemyKind.Bulwark, m.X + 14f, m.Z); b.Shield = 1000f; b.State = EState.Hunt;      // shield down so only the angle differs
            Face(b, m.X, m.Z);
            float front = r.hitEnemy(b, 20f, 0, HitKind.Light, Grade.None, true); b.Hp = b.MaxHp;
            b.Head += (float)Math.PI;                                                                          // back to the mech
            float back = r.hitEnemy(b, 20f, 0, HitKind.Light, Grade.None, true);
            Assert.AreEqual(Math.Round(20f * HlRoster.BulwarkBackMul), back, 0.01f);
            Assert.Greater(back, front);
            Face(b, m.X, m.Z); b.Head += 1.2f;                                                                 // side on, about 70 degrees
            b.Hp = b.MaxHp; float side = r.hitEnemy(b, 20f, 0, HitKind.Light, Grade.None, true);
            Assert.AreEqual(front, side, 0.01f, "the side is not the weak side");
        }
    }
}
