using Metr0niks.Sim;
using NUnit.Framework;
using Metr0niks.Core;

namespace Metr0niks.Tests
{
    // One rule per test, in the spirit of tests/reference-sim/rules-check.js.
    public class SimTests
    {
        static void Run(Match m, int ticks, MechInput inp) { for (int i = 0; i < ticks; i++) { m.SetInput(0, inp); m.Step(); m.Events.Clear(); } }

        [Test]
        public void SameSeedAndInputsGiveTheSameMatch()
        {
            var a = new Match(7); var b = new Match(7);
            var inp = new MechInput { Keys = MechInput.W, L = true, Ax = 10, Ay = 10, Az = .6f };
            Run(a, 600, inp); Run(b, 600, inp);
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }

        [Test]
        public void ScriptedMatchKeepsItsStateHash()
        {
            // Characterization hash (TDD-D26): recorded before the shared-core move. Update only with a gameplay change that says so.
            var m = new Match(7);
            Run(m, 1800, new MechInput { Keys = MechInput.W, L = true, Ax = 10, Ay = 10, Az = .6f });
            Assert.AreEqual(-2873097419519389251L, m.StateHash());
        }

        [Test]
        public void HoldingTheTriggerOverheatsAndLocksTheGuns()
        {
            var m = new Match(3);
            // 11 shots/s x 3.2 heat against a 20/s drain: about 6.6 s of fire to reach 100
            Run(m, 500, new MechInput { L = true, Ax = 0, Ay = 0, Az = .6f });
            Assert.Greater(m.Players[0].Over, 0, "guns locked after sustained fire");
        }

        [Test]
        public void TimingRingGrades()
        {
            var m = new Match(1);
            Assert.AreEqual(Grade.Perfect, m.GradeRing(1f));
            Assert.AreEqual(Grade.Good, m.GradeRing(.8f));
            Assert.AreEqual(Grade.Miss, m.GradeRing(.3f));
        }

        [Test]
        public void PileBunkerNeedsAFullAtbBar()
        {
            var m = new Match(1);
            var p = m.Players[0];
            Run(m, 30, new MechInput { R = true, Ax = p.X + 3, Ay = p.Y, Az = .6f });
            Assert.Less(p.Ring, 0, "no ring before the bar fills");
            Run(m, 6 * 60, new MechInput { Ax = p.X + 3, Ay = p.Y, Az = .6f });
            Run(m, 2, new MechInput { R = true, Ax = p.X + 3, Ay = p.Y, Az = .6f });
            Assert.GreaterOrEqual(p.Ring, 0, "ring opens once the bar is full");
        }

        [Test]
        public void WavesStartAfterTheDropIn()
        {
            var m = new Match(5);
            Run(m, (int)(m.T.Intro * 60) + 120, new MechInput());
            Assert.AreEqual(MatchState.Play, m.State);
            Assert.AreEqual(1, m.Run.Wave);
            Assert.Greater(m.Bots.Count, 0);
        }

        [Test]
        public void BreakingAPillarDropsItsSpan()
        {
            var m = new Match(2);
            var w = m.World;
            int px = MapGen.PillarsX[2];
            int before = 0; for (int x = 0; x < w.W; x++) if (w.Get(x, MapGen.DeckY0 + 2, MapGen.DeckZ) != 0) before++;
            // knock out the pillar's whole lower chunk
            var mi = typeof(Match).GetMethod("HitVoxel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            for (int z = 0; z < 4; z++) for (int y = 23; y < 25; y++) for (int x = px; x < px + 2; x++) mi.Invoke(m, new object[] { x + .5f, y + .5f, z + .5f, 1000f });
            Run(m, 5, new MechInput());
            Assert.Greater(w.Clusters.Count + CountRubble(w), 0, "a loose span starts to fall");
            Run(m, 240, new MechInput());
            int after = 0; for (int x = 0; x < w.W; x++) if (w.Get(x, MapGen.DeckY0 + 2, MapGen.DeckZ) != 0) after++;
            Assert.Less(after, before, "the deck over the broken pillar came down");
        }

        // ----- Scuttler packs and the Bulwark (GDD-D40, D48) -----
        static readonly System.Reflection.BindingFlags NonPublic = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        static object Call(Match m, string name, params object[] args) => typeof(Match).GetMethod(name, NonPublic).Invoke(m, args);
        static Match Quiet(int seed) => new Match(seed, 1, new Tune { Intro = 9999 });   // stays in the drop-in, so no wave spawns

        static Enemy Put(Match m, EnemyKind kind, float x, float y, float head = 0)
        {
            var b = kind == EnemyKind.Bot ? (Enemy)Call(m, "NewBot") : (Enemy)Call(m, "NewUnit", kind, x, y, false);
            b.X = x; b.Y = y; b.Z = 0; b.Dropping = false; b.Head = head; b.Aim = head;
            m.Bots.Add(b);
            return b;
        }

        static float Hit(Match m, Enemy e, Src src, float b, float x, float y) => (float)Call(m, "HitEnemy", e, b, src, x, y, 1f);

        static readonly Src Minigun = new Src { By = 0, Kind = HitKind.Light, Pow = 1, Resist = .5f };
        static readonly Src PerfectPile = new Src { By = 0, Kind = HitKind.Heavy, Grade = Grade.Perfect, Pow = 1, Pile = true };

        [Test]
        public void APerfectKillsAFullHealthScuttler()
        {
            var m = Quiet(5); var p = m.Players[0];
            var s = Put(m, EnemyKind.Scuttler, p.X + 6, p.Y);
            Hit(m, s, Minigun, 4, s.X, s.Y);
            Assert.AreEqual(s.MaxHp - 4, s.Hp, "an ordinary hit only dents it");
            var t = Put(m, EnemyKind.Scuttler, p.X + 6, p.Y + 4);
            Assert.AreEqual(t.MaxHp, t.Hp);
            Hit(m, t, new Src { By = 0, Kind = HitKind.Light, Grade = Grade.Perfect, Pow = 1 }, 4, t.X, t.Y);
            Assert.IsTrue(t.Blown, "and it blew up as it died");
            Assert.LessOrEqual(t.Hp, 0, "a Perfect kills a full-health Scuttler");
        }

        [Test]
        public void AScuttlerFlashesThenBlastsMechAndBotsAndCreditsNobody()
        {
            var m = Quiet(5); var p = m.Players[0];
            var s = Put(m, EnemyKind.Scuttler, p.X + 1f, p.Y); s.State = EState.Engage;
            var bot = Put(m, EnemyKind.Bot, p.X + 2f, p.Y); bot.Hp = 5; bot.Stag = 5;   // staggered: holds still, 1 m from the Scuttler
            Run(m, 1, new MechInput());
            Assert.AreEqual(EState.Flash, s.State, "within 1.2 m it starts to flash");
            Run(m, 21, new MechInput());
            Assert.AreEqual(p.MaxHp, p.Hp, "still flashing at 0.37 s: no damage yet");
            Run(m, 5, new MechInput());
            Assert.AreEqual(p.MaxHp - 10, p.Hp, "by 0.45 s the blast has hit the mech within 1.5 m for 10");
            Assert.LessOrEqual(bot.Hp, 0, "and the bot within 1.5 m");
            Assert.AreEqual(0, p.MkN, "a blast credits nobody");
            Assert.AreEqual(1, m.Run.Kills, "only the bot's death is a kill; the Scuttler's self-destruct is none");
            Assert.IsFalse(m.Bots.Contains(s), "the Scuttler is gone");
        }

        [Test]
        public void AKnockedScuttlerBlowsOnContactWithAnotherEnemy()
        {
            var m = Quiet(5); var p = m.Players[0];
            var s = Put(m, EnemyKind.Scuttler, p.X + 6f, p.Y);
            var bot = Put(m, EnemyKind.Bot, p.X + 7.2f, p.Y);
            Call(m, "KnockBot", s, 1f, 0f, 3f, false);
            Assert.IsTrue(s.Blown, "it blew up on the way");
            Assert.LessOrEqual(s.Hp, 0);
            Assert.Less(s.X, bot.X - .5f, "where it touched, not past it");
            Assert.AreEqual(bot.MaxHp - 10, bot.Hp, "the other enemy took the 10");
        }

        [Test]
        public void TheShieldBlocksAMinigunHitInsideSixtyDegreesAndNotFromBehind()
        {
            var m = Quiet(5); var p = m.Players[0];
            var b = Put(m, EnemyKind.Bulwark, p.X + 6f, p.Y, 0f);   // facing +x
            Assert.AreEqual(0, Hit(m, b, Minigun, 4, b.X + .8f, b.Y), "front: blocked");
            Assert.AreEqual(b.MaxHp, b.Hp);
            Assert.AreEqual(0, Hit(m, b, Minigun, 4, b.X + .7f, b.Y + .6f), "40 degrees off the front: still blocked");
            Assert.AreEqual(2, Hit(m, b, Minigun, 4, b.X - .8f, b.Y), "behind: lands, halved by its armor");
            Assert.AreEqual(b.MaxHp - 2, b.Hp);
        }

        [Test]
        public void APerfectIntoTheShieldBreaksItForFiveSecondsAndTheHitLands()
        {
            var m = Quiet(5); var p = m.Players[0];
            var b = Put(m, EnemyKind.Bulwark, p.X + 6f, p.Y, 0f);
            float d = Hit(m, b, PerfectPile, 45, b.X + .8f, b.Y);
            Assert.Greater(d, 0, "the Perfect's damage goes through");
            Assert.AreEqual(m.Tick + 300, b.ShieldEnd, "broken for 5 s");
            Assert.Greater(b.Stag, 0, "and it staggers");
            Assert.Greater(Hit(m, b, Minigun, 4, b.X + .8f, b.Y), 0, "an ordinary front hit lands while the shield is down");
        }

        [Test]
        public void TheBulwarkBashesFifteenAndShovesTwoMetresThenWaitsTwoSeconds()
        {
            var m = Quiet(5); var p = m.Players[0];
            var b = Put(m, EnemyKind.Bulwark, p.X - 2.5f, p.Y, 0f); b.State = EState.Engage;   // facing the mech, 2.5 m off
            float x0 = p.X;
            Run(m, 1, new MechInput());
            Assert.AreEqual(p.MaxHp - 15, p.Hp, "the bash does 15");
            Assert.Greater(p.X - x0, 1.5f, "and shoves the mech about 2 m away");
            // keep the mech 2 m in front of it, in range, for the whole wait
            void Hold(int n) { for (int i = 0; i < n; i++) { p.X = b.X + 2f; p.Y = b.Y; p.Vx = p.Vy = 0; m.SetInput(0, new MechInput()); m.Step(); m.Events.Clear(); } }
            Hold(115);   // 1.92 s after the bash
            Assert.AreEqual(p.MaxHp - 15, p.Hp, "no second bash inside 2 s, with the mech in range");
            Hold(12);    // 2.12 s
            Assert.AreEqual(p.MaxHp - 30, p.Hp, "the second bash lands once the 2 s are up");
        }

        [Test]
        public void TheShieldNeverBlocksACollapseOrANonBlastHazard()
        {
            var m = Quiet(5); var p = m.Players[0];
            var b = Put(m, EnemyKind.Bulwark, p.X + 6f, p.Y, 0f);
            Assert.Greater(Hit(m, b, new Src { By = -1, Kind = HitKind.Collapse }, 10, b.X + .8f, b.Y), 0, "collapse");
            Assert.Greater(Hit(m, b, new Src { By = -1, Kind = HitKind.Hazard }, 10, b.X + .8f, b.Y), 0, "hazard that is not a blast");
        }

        [Test]
        public void TheShieldBlocksABlastFromTheFrontOnly()
        {
            var m = Quiet(5); var p = m.Players[0];
            var b = Put(m, EnemyKind.Bulwark, p.X + 6f, p.Y, 0f);
            var blast = new Src { By = -1, Kind = HitKind.Hazard, Blast = true };
            Assert.AreEqual(0, Hit(m, b, blast, 10, b.X + .8f, b.Y), "front: blocked");
            Assert.Greater(Hit(m, b, blast, 10, b.X - .8f, b.Y), 0, "behind: lands");
        }

        [Test]
        public void AHitSeventyFiveDegreesOffTheFrontIsNotBlocked()
        {
            var m = Quiet(5); var p = m.Players[0];
            var b = Put(m, EnemyKind.Bulwark, p.X + 6f, p.Y, 0f);
            float a = 75f * (System.MathF.PI / 180f), x = b.X + System.MathF.Cos(a) * .8f, y = b.Y + System.MathF.Sin(a) * .8f;
            Assert.Greater(Hit(m, b, Minigun, 4, x, y), 0, "outside the 60 degree arc");
        }

        [Test]
        public void AMortarShellBlastIsBlockedFromTheFrontAndLandsFromBehind()
        {
            var m = Quiet(5); var p = m.Players[0];
            var b = Put(m, EnemyKind.Bulwark, p.X + 6f, p.Y, 0f);
            var src = new Src { By = 0, Kind = HitKind.Shoulder, Pow = 1 };
            Call(m, "MortarBlast", new Shot { X = b.X + .8f, Y = b.Y, Z = .3f, Base = 30, Dmg = 30, Src = src, Kind = ShotKind.Mortar });
            Assert.AreEqual(b.MaxHp, b.Hp, "a shell bursting in front is blocked");
            Call(m, "MortarBlast", new Shot { X = b.X - .8f, Y = b.Y, Z = .3f, Base = 30, Dmg = 30, Src = src, Kind = ShotKind.Mortar });
            Assert.Less(b.Hp, b.MaxHp, "a shell bursting behind lands");
        }

        [Test]
        public void ABrokenShieldComesBackAfterFiveSeconds()
        {
            var m = Quiet(5); var p = m.Players[0];
            var b = Put(m, EnemyKind.Bulwark, p.X + 6f, p.Y, 0f);
            Assert.AreEqual(90, Hit(m, b, PerfectPile, 45, b.X + .8f, b.Y), "the Perfect lands in full: 45 x 2");
            m.Tick = b.ShieldEnd - 1;
            Assert.Greater(Hit(m, b, Minigun, 4, b.X + .8f, b.Y), 0, "still down one tick before it ends");
            m.Tick = b.ShieldEnd;
            Assert.AreEqual(0, Hit(m, b, Minigun, 4, b.X + .8f, b.Y), "back up");
        }

        [Test]
        public void AScuttlerShotDownBlowsUpWhereItStandsAndCreditsNobodyForTheBlast()
        {
            var m = Quiet(5); var p = m.Players[0];
            var s = Put(m, EnemyKind.Scuttler, p.X + 6f, p.Y); s.Hp = 1;
            var bot = Put(m, EnemyKind.Bot, p.X + 7f, p.Y);
            Hit(m, s, Minigun, 4, s.X, s.Y);
            Assert.IsTrue(s.Blown);
            Assert.AreEqual(bot.MaxHp - 10, bot.Hp, "the blast hit the bot beside it");
            Assert.AreEqual(-1, bot.Cr, "and credited nobody");
            Assert.AreEqual(1, m.Run.Kills, "the shot Scuttler is one kill");
        }

        [Test]
        public void ScuttlersIgnorePodsButBotsGoForThem()
        {
            var m = Quiet(5); var p = m.Players[0];
            var s = Put(m, EnemyKind.Scuttler, p.X + 8f, p.Y);
            var bot = Put(m, EnemyKind.Bot, p.X + 8f, p.Y + 3f);
            m.Pods.Add(new Pod { Type = PodType.Repair, X = p.X + 8.5f, Y = p.Y + 1.5f, Landed = true, Field = new float[1] });
            Assert.IsNull(Call(m, "PodFor", s), "a Scuttler never seeks a pod");
            Assert.IsNotNull(Call(m, "PodFor", bot));
        }

        [Test]
        public void DamageRoundsHalfUpLikeJs()
        {
            var m = Quiet(5); var p = m.Players[0];
            var b = Put(m, EnemyKind.Bulwark, p.X + 6f, p.Y, 0f);
            Assert.AreEqual(3, Hit(m, b, new Src { By = 0, Kind = HitKind.Light, Pow = 1, Resist = .5f }, 5, b.X - .8f, b.Y), "5 x 0.5 = 2.5 rounds to 3");
        }

        [Test]
        public void WaveFourQueuesOneBulwarkAndAPack()
        {
            var m = Quiet(5);
            Call(m, "BeginWave", 4);
            var q = new System.Collections.Generic.List<EnemyKind>(m.Run.Queue);
            Assert.AreEqual(1, q.FindAll(k => k == EnemyKind.Bulwark).Count, "one Bulwark");
            Assert.AreEqual(1, q.FindAll(k => k == EnemyKind.Pack).Count, "one pack");
            Assert.AreEqual(1, q.FindAll(k => k == EnemyKind.Loader).Count, "the other loader stays");
            Assert.AreEqual(4, q.FindAll(k => k == EnemyKind.Bot).Count, "two bots became the pack");
            Assert.Less(q.IndexOf(EnemyKind.Bulwark), q.IndexOf(EnemyKind.Bot), "drop order: loaders and Bulwark, then bots");
            Assert.AreEqual(EnemyKind.Pack, q[q.Count - 1], "the pack drops last");
        }

        [Test]
        public void ZoneEnemiesKeepTheSameSeedSameStateHash()
        {
            long Play(out bool scuttler, out bool bulwark)
            {
                var m = new Match(5); m.State = MatchState.Play; Call(m, "BeginWave", 4);
                scuttler = bulwark = false;
                var inp = new MechInput { Keys = MechInput.W, L = true, Ax = 20, Ay = 20, Az = .6f };
                for (int i = 0; i < 1500; i++)
                {
                    m.SetInput(0, inp); m.Step(); m.Events.Clear();
                    foreach (var b in m.Bots) { if (b.Kind == EnemyKind.Scuttler) scuttler = true; if (b.Kind == EnemyKind.Bulwark) bulwark = true; }
                }
                return m.StateHash();
            }
            long a = Play(out bool s1, out bool b1), c = Play(out bool s2, out bool b2);
            Assert.IsTrue(s1 && b1 && s2 && b2, "a Scuttler and a Bulwark both took part");
            Assert.AreEqual(a, c);
        }

        static int CountRubble(World w) { int n = 0; foreach (var v in w.Vox) if (v == (byte)Mat.Rubble) n++; return n; }
    }
}
