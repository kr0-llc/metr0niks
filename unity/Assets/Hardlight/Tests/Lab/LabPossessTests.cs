using System.Collections.Generic;
using Hardlight.Lab;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.LabTests
{
    // Possess (TDD-D47, Lab redesign L3): the puppet hook in the sim and the Lab's pick, controls and strip. One rule per test.
    public class LabPossessTests
    {
        static readonly PilotInput[] Idle = new PilotInput[1];

        // An arena raid with one enemy of `kind` landed 30 m in front of the mech (the mech faces +x at the insertion).
        static Raid WithOne(EnemyKind kind, out Enemy e, bool elite = false, float ahead = 30f, float side = 0f)
        {
            var r = new LabSession().Build(HlTune.Seed);
            var m = r.Mechs[0];
            e = r.SpawnAt(kind, elite, m.X + ahead, m.Z + side);
            for (int i = 0; i < 300 && e.Dropping; i++) r.Step(Idle);
            Assert.That(e.Dropping, Is.False, kind + " never landed");
            return r;
        }

        static void AimAtMech(Raid r)
        {
            var m = r.Mechs[0];
            r.PuppetIn.Ax = m.X; r.PuppetIn.Ay = m.Y + r.Move.ChestY; r.PuppetIn.Az = m.Z;
        }

        static bool Saw(Raid r, HlEv type, int id, int from = 0)
        {
            for (int i = from; i < r.Events.Count; i++) if (r.Events[i].Type == type && r.Events[i].A == id) return true;
            return false;
        }

        static readonly EnemyKind[] Driven = { EnemyKind.Drone, EnemyKind.Walker, EnemyKind.Sniper, EnemyKind.Tick, EnemyKind.Bulwark, EnemyKind.Boss };

        [Test]
        public void Puppet_IdleStandsStill([ValueSource(nameof(Driven))] EnemyKind kind)
        {
            var r = WithOne(kind, out var e);
            Assert.That(r.Possess(e.Id), Is.True);
            AimAtMech(r);
            float x = e.X, z = e.Z; int from = r.Events.Count;
            for (int i = 0; i < 180; i++) r.Step(Idle);
            Assert.That(Dist(e.X, e.Z, x, z), Is.LessThan(0.5f), "no AI step: it holds where it is");
            Assert.That(Saw(r, HlEv.WalkerTell, e.Id, from) || Saw(r, HlEv.DroneTell, e.Id, from) || Saw(r, HlEv.SniperTell, e.Id, from)
                || Saw(r, HlEv.BulwarkTell, e.Id, from) || Saw(r, HlEv.TickLatched, e.Id, from) || Saw(r, HlEv.SmashTell, e.Id, from), Is.False, "no attack of its own");
        }

        static float Dist(float ax, float az, float bx, float bz) => (float)System.Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        [TestCase(EnemyKind.Walker, HlTune.WalkerSpeed)]
        [TestCase(EnemyKind.Bulwark, HlRoster.BulwarkSpeed)]
        [TestCase(EnemyKind.Boss, HlRoster.BossSpeed)]
        [TestCase(EnemyKind.Tick, HlRoster.TickSpeed)]
        [TestCase(EnemyKind.Drone, HlTune.DroneSpeed)]
        public void Puppet_MovesAtItsKindsSpeed(EnemyKind kind, float speed)
        {
            var r = WithOne(kind, out var e, false, 30f, -10f);
            r.Possess(e.Id);
            r.PuppetIn.Mz = -1f; r.PuppetIn.Ax = e.X; r.PuppetIn.Ay = e.CentreY; r.PuppetIn.Az = e.Z - 40f;   // south, away from the deck and the mech
            for (int i = 0; i < 60; i++) r.Step(Idle);                    // up to speed (the drone eases in)
            float z0 = e.Z;
            for (int i = 0; i < 30; i++) r.Step(Idle);
            float v = (z0 - e.Z) / (30 * FixedClock.Dt);
            Assert.That(v, Is.EqualTo(speed).Within(speed * 0.08f), kind + " m/s");
        }

        [Test]
        public void Puppet_FireIsTheDronesOrb()
        {
            var r = WithOne(EnemyKind.Drone, out var e);
            r.Possess(e.Id); AimAtMech(r); r.PuppetIn.Fire = true;
            int from = r.Events.Count; Orb orb = default; bool shot = false;
            for (int i = 0; i < 400 && !shot; i++) { r.Step(Idle); foreach (var o in r.Orbs) if (o.From == e.Id) { orb = o; shot = true; } }
            Assert.That(Saw(r, HlEv.DroneTell, e.Id, from), Is.True, "the wind-up tell first");
            Assert.That(shot, Is.True, "an orb");
            Assert.That(orb.Dmg, Is.EqualTo(r.Move.DroneShotDmg * e.DmgMul), "the drone's own damage");
            Assert.That(Saw(r, HlEv.EnemyShot, e.Id, from), Is.True);
        }

        [Test]
        public void Puppet_FireIsTheWalkersCharge([Values(false, true)] bool elite)
        {
            var r = WithOne(EnemyKind.Walker, out var e, elite, 20f);
            r.Possess(e.Id); AimAtMech(r); r.PuppetIn.Fire = true;
            int from = r.Events.Count;
            for (int i = 0; i < 600 && !Saw(r, HlEv.WalkerCharge, e.Id, from); i++) r.Step(Idle);
            Assert.That(Saw(r, HlEv.WalkerTell, e.Id, from), Is.True, "the tell");
            Assert.That(Saw(r, HlEv.WalkerCharge, e.Id, from), Is.True, "then the ram");
            Assert.That(e.Cx, Is.LessThan(-0.9f), "along the aim (the mech is west of it: -x)");
        }

        [Test]
        public void Puppet_FireIsTheSnipersShot()
        {
            var r = WithOne(EnemyKind.Sniper, out var e, false, 40f);
            r.Possess(e.Id); AimAtMech(r); r.PuppetIn.Fire = true;
            int from = r.Events.Count; HlEvent shot = default; bool fired = false;
            for (int i = 0; i < 600 && !fired; i++)
            {
                r.Step(Idle);
                for (int k = from; k < r.Events.Count; k++) if (r.Events[k].Type == HlEv.SniperShot && r.Events[k].A == e.Id) { shot = r.Events[k]; fired = true; }
            }
            Assert.That(Saw(r, HlEv.SniperTell, e.Id, from), Is.True, "the laser tell");
            Assert.That(Saw(r, HlEv.SniperLock, e.Id, from), Is.True, "the lock");
            Assert.That(fired, Is.True, "the shot");
            Assert.That(shot.V, Is.EqualTo(HlRoster.SniperDmg * e.DmgMul), "the sniper's own damage");
            Assert.That(shot.B, Is.EqualTo(1), "aimed at the standing mech, it hits");
        }

        [Test]
        public void Puppet_AltIsTheSnipersLeap()
        {
            var r = WithOne(EnemyKind.Sniper, out var e, false, 40f);
            r.Possess(e.Id);
            r.PuppetIn.Ax = e.X; r.PuppetIn.Ay = 0f; r.PuppetIn.Az = e.Z - 20f; r.PuppetIn.Alt = true;
            int from = r.Events.Count;
            for (int i = 0; i < 180 && !Saw(r, HlEv.SniperLand, e.Id, from); i++) r.Step(Idle);
            Assert.That(Saw(r, HlEv.SniperCrouch, e.Id, from), Is.True);
            Assert.That(Dist(e.X, e.Z, r.PuppetIn.Ax, r.PuppetIn.Az), Is.LessThan(1f), "it lands where the pilot aimed");
        }

        [Test]
        public void Puppet_FireIsTheTicksLatch()
        {
            var r = WithOne(EnemyKind.Tick, out var e, false, 14f);
            r.Possess(e.Id); r.PuppetIn.Fire = true; r.PuppetIn.Mx = -1f; AimAtMech(r);
            for (int i = 0; i < 240 && e.Latch < 0; i++) r.Step(Idle);
            Assert.That(e.Latch, Is.EqualTo(0), "it runs in and latches onto the mech");
        }

        [Test]
        public void Puppet_FireIsTheBulwarksBash()
        {
            var r = WithOne(EnemyKind.Bulwark, out var e, false, 12f);
            r.Possess(e.Id); AimAtMech(r); r.PuppetIn.Fire = true;
            int from = r.Events.Count;
            for (int i = 0; i < 240 && !Saw(r, HlEv.BulwarkBash, e.Id, from); i++) r.Step(Idle);
            Assert.That(Saw(r, HlEv.BulwarkTell, e.Id, from), Is.True);
            Assert.That(Saw(r, HlEv.BulwarkBash, e.Id, from), Is.True);
        }

        [Test]
        public void Puppet_FireIsTheJuggernautsCharge()
        {
            var r = WithOne(EnemyKind.Boss, out var e, false, 30f);
            r.Possess(e.Id); AimAtMech(r); r.PuppetIn.Fire = true;
            int from = r.Events.Count;
            for (int i = 0; i < 300 && !Saw(r, HlEv.WalkerCharge, e.Id, from); i++) r.Step(Idle);
            Assert.That(Saw(r, HlEv.BossTell, e.Id, from), Is.True);
            Assert.That(Saw(r, HlEv.WalkerCharge, e.Id, from), Is.True);
        }

        [Test]
        public void Puppet_AltIsTheJuggernautsSmash()
        {
            var r = WithOne(EnemyKind.Boss, out var e, false, 30f);
            for (int i = 0; i < 600 && e.SmashCd > 0; i++) { r.Possess(e.Id); r.Step(Idle); }   // its first smash waits SmashFirst
            r.Possess(e.Id); AimAtMech(r); r.PuppetIn.Alt = true;
            int from = r.Events.Count; bool hit = false;
            for (int i = 0; i < 180 && !hit; i++) { r.Step(Idle); hit = Saw(r, HlEv.Smash, e.Id, from); }
            Assert.That(Saw(r, HlEv.SmashTell, e.Id, from), Is.True, "the rear-up tell");
            Assert.That(hit, Is.True, "the blow");
            Assert.That(e.Ax, Is.LessThan(e.X), "the impact is toward the aim");
        }

        [Test]
        public void Puppet_StillStaggersAndBlacksOut()
        {
            var r = WithOne(EnemyKind.Walker, out var e);
            r.Possess(e.Id); r.PuppetIn.Mz = -1f;
            e.Stag = 0.5f; float z = e.Z;
            for (int i = 0; i < 20; i++) r.Step(Idle);
            Assert.That(e.Z, Is.EqualTo(z).Within(0.01f), "staggered: the pilot cannot move it");
            for (int i = 0; i < 30; i++) r.Step(Idle);
            Assert.That(e.Z, Is.LessThan(z - 0.5f), "the stagger over, it walks again");
            e.Off = 1f; z = e.Z;
            for (int i = 0; i < 30; i++) r.Step(Idle);
            Assert.That(e.Z, Is.EqualTo(z).Within(0.01f), "shut off: the pilot cannot move it");
        }

        [Test]
        public void Release_MidSmash_ReturnsToTheAiWithoutAStuckState()
        {
            var r = WithOne(EnemyKind.Boss, out var e, false, 30f);
            for (int i = 0; i < 600 && e.SmashCd > 0; i++) { r.Possess(e.Id); r.Step(Idle); }
            r.Possess(e.Id); AimAtMech(r); r.PuppetIn.Alt = true;
            for (int i = 0; i < 60 && e.State != EState.Smash; i++) r.Step(Idle);
            Assert.That(e.State, Is.EqualTo(EState.Smash), "it is mid-smash");
            r.Release();
            for (int i = 0; i < 300 && e.State == EState.Smash; i++) r.Step(Idle);
            Assert.That(e.State, Is.Not.EqualTo(EState.Smash), "bossAI runs the smash out and leaves it");
            float x = e.X, z = e.Z; for (int i = 0; i < 180; i++) r.Step(Idle);
            Assert.That(Dist(e.X, e.Z, x, z) > 0.5f || e.State != EState.Hunt, Is.True, "back on its own AI, not frozen");
        }

        [Test]
        public void Release_HandsBackToTheAi()
        {
            var r = WithOne(EnemyKind.Walker, out var e, false, 30f);
            r.Possess(e.Id);
            for (int i = 0; i < 60; i++) r.Step(Idle);
            float d0 = Dist(e.X, e.Z, r.Mechs[0].X, r.Mechs[0].Z);
            r.Release();
            Assert.That(r.Puppet, Is.EqualTo(0));
            int from = r.Events.Count;
            for (int i = 0; i < 240 && !Saw(r, HlEv.WalkerTell, e.Id, from); i++) r.Step(Idle);
            Assert.That(Dist(e.X, e.Z, r.Mechs[0].X, r.Mechs[0].Z) < d0 - 2f || Saw(r, HlEv.WalkerTell, e.Id, from), Is.True, "its AI hunts the mech again");
        }

        [Test]
        public void Warden_CannotBePossessedYet()
        {
            var r = new LabSession().Build(HlTune.Seed);
            var w = r.SpawnWardenAt(r.Mechs[0].X + 60f, r.Mechs[0].Z);
            Assert.That(Raid.CanPossess(w), Is.False);
            Assert.That(r.Possess(w.Id), Is.False);
            Assert.That(r.Puppet, Is.EqualTo(0));
        }

        [Test]
        public void NoPuppet_RaidHashesAsBefore()
        {
            // PuppetIn alone (no Possess) is never read or hashed: a raid with junk in it runs exactly like one without
            Raid A() { var r = new LabSession().Build(HlTune.Seed); var m = r.Mechs[0]; r.SpawnAt(EnemyKind.Walker, false, m.X + 30, m.Z); r.SpawnAt(EnemyKind.Drone, false, m.X + 40, m.Z + 10); return r; }
            var a = A(); var b = A();
            b.PuppetIn = new PuppetInput { Mx = 1, Mz = 1, Ax = 5, Ay = 5, Az = 5, Fire = true, Alt = true };
            for (int i = 0; i < 300; i++) { a.Step(Idle); b.Step(Idle); }
            Assert.That(b.Puppet, Is.EqualTo(0));
            Assert.That(b.StateHash(), Is.EqualTo(a.StateHash()));
        }

        // ---- the Lab side: the pick, the controls, the strip

        [Test]
        public void Pick_TakesTheAimedEnemyElseTheNearestInFront()
        {
            var r = new LabSession().Build(HlTune.Seed); var m = r.Mechs[0];
            float yaw = (float)System.Math.PI / 2f;   // facing +x
            var far = r.SpawnAt(EnemyKind.Walker, false, m.X + 60, m.Z);
            var near = r.SpawnAt(EnemyKind.Drone, false, m.X + 30, m.Z + 5);
            var behind = r.SpawnAt(EnemyKind.Walker, false, m.X - 5, m.Z);
            Assert.That(LabPossess.Pick(r, far.Id, m.X, m.Z, yaw), Is.SameAs(far), "the crosshair wins");
            Assert.That(LabPossess.Pick(r, 0, m.X, m.Z, yaw), Is.SameAs(near), "else the nearest in front");
            Assert.That(LabPossess.Pick(r, 0, m.X, m.Z, -yaw), Is.SameAs(behind), "turned round, the one behind");
        }

        [Test]
        public void Controls_EveryKindListsItsAttackAndTheWayBack()
        {
            var r = new LabSession().Build(HlTune.Seed); var m = r.Mechs[0];
            foreach (var k in Driven)
            {
                var e = r.SpawnAt(k, false, m.X + 30, m.Z);
                var c = LabPossess.Controls(e, KeyMap.Default);
                Assert.That(c.Exists(s => s.StartsWith("LMB")), Is.True, k + ": its attack");
                Assert.That(c[c.Count - 1], Is.EqualTo("P back to your mech"));
            }
        }

        [Test]
        public void Strip_PossessingShowsThePuppetsControlsOnly()
        {
            var map = KeyMap.Default;
            var arena = LabKeys.StripText(new LabState { Mode = LabMode.Arena, CombatOn = true, Playing = true }, map);
            Assert.That(arena, Does.Contain("P possess"));
            var puppet = new List<string> { "WASD walk", "LMB charge", "P back to your mech" };
            var on = LabKeys.StripText(new LabState { Mode = LabMode.Arena, CombatOn = true, Playing = true, Puppet = puppet }, map);
            Assert.That(on, Does.Contain("LMB charge").And.Contain("P back").And.Not.Contain("F9 autopilot").And.Not.Contain("RMB heavy").And.Not.Contain("P possess"));
            var clash = KeyMap.Default; clash.Set(Act.Ping, UnityEngine.InputSystem.Key.P);
            Assert.That(LabKeys.StripText(new LabState { Mode = LabMode.Arena, Playing = true }, clash), Does.Contain("also Ping"));
        }
    }
}
