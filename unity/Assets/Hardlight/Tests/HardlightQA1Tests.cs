using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // QA-1 (feedback/synthetic/qa/2026-11-03-playtester-run2.md): a wave stalled for 7 minutes with no damage; snipers hopped and never engaged.
    public class HardlightQA1Tests
    {
        [Test]
        public void ASniperThatHasLeapedTwiceWithoutAShot_StopsHopping_AndFiresFromWhereItStands()
        {
            var r = new Raid(HlTune.Seed, 1, waves: false); r.Spawn(3); var s = r.Enemies[0];
            for (int i = 0; i < 600 && s.Dropping; i++) r.Step(null);
            s.Cd = 0; s.JumpIn = 0; s.Retry = 0; s.Hops = HlRoster.SniperMaxHops; r.Events.Clear();
            bool crouched = false, shot = false;
            for (int i = 0; i < 60 * 8 && !shot; i++)
            {
                r.Step(null);
                foreach (var e in r.Events) { if (e.Type == HlEv.SniperCrouch) crouched = true; if (e.Type == HlEv.SniperShot) shot = true; }
                r.Events.Clear();
            }
            Assert.IsFalse(crouched, "committed: no more leaps until it has shot");
            Assert.IsTrue(shot, "it fired");
            Assert.AreEqual(0, s.Hops, "a shot clears the count");
        }

        [Test]
        public void ALoneMarkedBulwark_CracksItsOwnShield_EveryFewSeconds()
        {
            var r = new Raid(HlTune.Seed, 1, waves: false); var m = r.Mechs[0]; var b = r.SpawnAt(EnemyKind.Bulwark, false, m.X + 14f, m.Z); b.Dropping = false; b.Y = r.FloorAt(b.X, b.Z, b.R, m.Y + 1.5f); b.Vy = 0; b.Cd = 999;
            b.Marked = true; bool cracked = false;
            for (int i = 0; i < 60 * (int)(HlRoster.BulwarkCrackEvery + 2) && !cracked; i++) { r.Step(null); foreach (var e in r.Events) if (e.Type == HlEv.ShieldBreak) cracked = true; r.Events.Clear(); }
            Assert.IsTrue(cracked);
        }

        [Test, Timeout(300000)]
        public void TheAutopilotOnSeed5Level1_NeverGoesQuietForMoreThan30Seconds_WithEnemiesAlive()
        {
            var r = new Raid(5, 1); var ap = new HlAutopilot(0); var inp = new PilotInput[1];
            int last = 0, worst = 0;
            for (int t = 0; t < 60 * 600 && r.State == RaidState.Playing; t++)
            {
                inp[0] = ap.Next(r); r.Step(inp);
                foreach (var e in r.Events) if (e.Type == HlEv.EnemyHit || e.Type == HlEv.MechHit) last = r.Tick;
                if (r.Enemies.Count == 0 || r.Choosing) last = r.Tick;
                worst = System.Math.Max(worst, r.Tick - last);
                r.Events.Clear();
            }
            Assert.Less(worst / 60f, 30f, "a wave stalled with enemies alive");
        }

        // Smarter mobs round 3: a Marked walker on a 16 m deck 20 m from a mech, with no sight of it, is not "near" (StragNearDy), so the stall
        // rule drops it in again within StragStall + 1 s (it walked the viaduct over the mech for half a minute before).
        [Test]
        public void AMarkedWalkerOnADeck20mFromAMech_WithNoSight_IsDroppedInAgain_WithinStragStall()
        {
            var r = new Raid(HlTune.Seed, 1, waves: false); var m = r.Mechs[0];
            float wx = 0, wz = 0, mx = 0, mz = 0; bool found = false;
            for (float z = 20; z < 380 && !found; z += 2)
                for (float x = 20; x < 380 && !found; x += 2)
                {
                    float deck = r.FloorAt(x, z, HlTune.MechRadius, 40);
                    if (deck < 14 || deck > 20) continue;
                    foreach (float sx in new[] { -20f, 20f })
                    {
                        float gx = x + sx, ground = r.FloorAt(gx, z, HlTune.MechRadius, 40);
                        if (ground > 3 || r.Los(x, deck + 3, z, gx, ground + HlTune.EyeHeight, z)) continue;
                        wx = x; wz = z; mx = gx; mz = z; found = true; break;
                    }
                }
            Assert.IsTrue(found, "a 16 m deck beside a street");
            r.DevTeleport(m, mx, mz);
            var w = r.SpawnAt(EnemyKind.Walker, false, wx, wz); w.Dropping = false; w.Vy = 0; w.Y = r.FloorAt(wx, wz, w.R, 40); w.Marked = true; w.State = EState.Hunt;
            Assert.That(w.Y - m.Y, Is.GreaterThanOrEqualTo(HlTune.StragNearDy), "high over it");
            Assert.That(System.Math.Sqrt((w.X - m.X) * (w.X - m.X) + (w.Z - m.Z) * (w.Z - m.Z)), Is.LessThan(HlTune.StragNear), "near on the map");
            float t = 0, dt = 1f / FixedClock.Hz; bool dropped = false;
            while (t < HlTune.StragStall + 1f && !dropped) { dropped = r.stragglerRecall(w, dt); t += dt; }
            Assert.IsTrue(dropped, "dropped in again");
            Assert.That(t, Is.GreaterThanOrEqualTo(HlTune.StragStall - dt), "after the stall time, not before");
        }

        [Test]
        public void TheStragglerNumbers() { Assert.AreEqual(18f, HlTune.StragStall); Assert.AreEqual(10f, HlTune.StragNearDy); Assert.AreEqual(35f, HlTune.StragNear); }
    }
}
