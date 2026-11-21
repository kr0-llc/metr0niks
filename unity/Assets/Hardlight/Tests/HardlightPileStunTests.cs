using System;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D155: the pile-bunker's Perfect. A Perfect that meets no enemy is a Miss; a Perfect that connects stuns (staggers) 1.5 s and cancels
    // a charge; the spike reaches 1.8 lengths. One rule per test; the pile fires straight through Raid.firePile on a quiet raid, no scene.
    public class HardlightPileStunTests
    {
        static Raid Quiet(int level = 1, int players = 1)
        {
            var ls = new Loadout[players]; for (int i = 0; i < players; i++) ls[i] = Loadout.Starter();
            var r = new Raid(HlTune.Seed, players, false, HlTune.Seed, HlTune.MechSpeed, ls, level);
            r.Enemies.Clear(); r.Events.Clear();
            return r;
        }

        // An enemy of `kind` standing `d` metres straight ahead of mech `m` (centre to centre), on the mech's floor, its own clock stopped.
        static Enemy Ahead(Raid r, Mech m, EnemyKind kind, float d, float hp = 100000f)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            var e = r.SpawnAt(kind, false, m.X + fx * d, m.Z + fz * d);
            e.Dropping = false; e.X = m.X + fx * d; e.Z = m.Z + fz * d; e.Y = m.Y; e.Vy = 0; e.Cd = 999; e.Hp = e.MaxHp = hp;
            e.Head = (float)Math.Atan2(m.X - e.X, m.Z - e.Z);   // facing the mech
            r.Events.Clear();
            return e;
        }

        static HlEvent First(Raid r, HlEv t) { foreach (var e in r.Events) if (e.Type == t) return e; Assert.Fail("no " + t); return default; }

        // ---- 1. a Perfect into thin air is a Miss

        [Test]
        public void WhiffPerfect_IsAMiss_ForComboStatsStampAndRetract()
        {
            var r = Quiet(); var m = r.Mechs[0]; m.Combo = 3; float bw = m.Bw.Value;
            r.firePile(m, Grade.Perfect);
            var s = r.Stats.At(0, r.Wave);
            Assert.AreEqual(1, m.Combo, "combo drops to x1");
            Assert.AreEqual(1, s.Miss); Assert.AreEqual(0, s.Perfect);
            Assert.AreEqual(Grade.Miss, First(r, HlEv.Heavy).G, "the stamp says MISS");
            Assert.AreEqual(Grade.Miss, m.LastGrade);
            Assert.AreEqual(HlTune.PileRetract, m.Retract, 1e-5f, "the 1.5 s retract");
            Assert.AreEqual(bw, m.Bw.Value, 1e-5f, "no Bandwidth");
        }

        [Test]
        public void WhiffPerfect_IntoAWall_StillDealsThePerfectsStructDamage()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Assert.IsTrue(FaceAWall(r, m), "a wall within the lance's reach somewhere on the map");
            r.Events.Clear(); r.firePile(m, Grade.Perfect);
            Assert.AreEqual(Grade.Miss, First(r, HlEv.Heavy).G, "a wall is not a hit");
            Assert.AreEqual(HlTune.PileStructPerfect, First(r, HlEv.ChunkDamaged).V, 1e-4f, "but the lance still lands 150");
        }

        // Stands the mech 0.6 x reach from a standing chunk it faces at the lance's lower height. False when no spot on the map fits.
        static bool FaceAWall(Raid r, Mech m)
        {
            float h = 2.5f * r.Move.MechScale, reach = r.Move.PileReach, x0 = m.X, z0 = m.Z;
            for (int ring = 0; ring < 12; ring++)
                for (int a = 0; a < 24; a++)
                {
                    float yaw = a * (float)Math.PI / 12f; Raid.Forward(yaw, out float fx, out float fz);
                    float sx = x0 + (float)Math.Sin(ring * 2.1f) * ring * 8f, sz = z0 + (float)Math.Cos(ring * 2.1f) * ring * 8f;
                    float sy = r.FloorAt(sx, sz, HlTune.MechRadius, m.Y + 1.5f);
                    if (r.Blocked(sx, sz, sy, HlTune.MechRadius, HlTune.MechHeight)) continue;
                    if (!r.District.Ray(sx, sy + h, sz, fx, 0, fz, 60f, out int hx, out int hy, out int hz, out float wd)) continue;
                    var c = r.District.ChunkAtCell(hx, hy, hz);
                    if (c == null || c.Kind == ChunkKind.Ground || c.State != ChunkState.Standing || c.Hp <= HlTune.PileStructPerfect) continue;
                    float step = wd - reach * 0.6f;
                    float px = sx + fx * step, pz = sz + fz * step, py = r.FloorAt(px, pz, HlTune.MechRadius, sy + 1.5f);
                    if (Math.Abs(py - sy) > 0.5f || r.Blocked(px, pz, py, HlTune.MechRadius, HlTune.MechHeight)) continue;
                    if (!r.District.Ray(px, py + h, pz, fx, 0, fz, reach, out int qx, out int qy, out int qz, out _) || r.District.ChunkAtCell(qx, qy, qz) != c) continue;
                    m.X = px; m.Y = py; m.Z = pz; m.Aim = yaw;
                    return true;
                }
            return false;
        }

        [Test]
        public void Perfect_ThatSmashesARidingTick_StaysPerfect()
        {
            var r = Quiet(); var m = r.Mechs[0]; Raid.Forward(m.Aim, out float fx, out float fz);
            var t = r.SpawnAt(EnemyKind.Tick, false, m.X - fx * 3f, m.Z - fz * 3f); t.Dropping = false; t.Y = m.Y + 3f; t.Latch = m.Idx;   // riding the mech's back, out of the cone
            r.Events.Clear(); m.Combo = 2;
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(3, m.Combo, "combo +1");
            Assert.AreEqual(1, r.Stats.At(0, r.Wave).Perfect);
            Assert.AreEqual(Grade.Perfect, First(r, HlEv.Heavy).G);
        }

        [Test]
        public void Perfect_IntoABulwarksShield_StaysPerfect()
        {
            var r = Quiet(); var m = r.Mechs[0];
            var b = Ahead(r, m, EnemyKind.Bulwark, r.Move.PileReach); b.State = EState.Recover; b.T = 99999f; m.Combo = 2;
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(3, m.Combo); Assert.AreEqual(1, r.Stats.At(0, r.Wave).Perfect); Assert.AreEqual(Grade.Perfect, First(r, HlEv.Heavy).G);
        }

        // ---- 2. the pile Perfect stuns 1.5 s and cancels the charge

        [Test]
        public void PilePerfect_Stuns1_5s()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = Ahead(r, m, EnemyKind.Walker, r.Move.PileReach);
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(HlTune.PileStun, w.Stag, 1e-5f); Assert.AreEqual(1.5f, HlTune.PileStun);
            Assert.AreEqual(HlTune.PileStun, First(r, HlEv.Stagger).V, 1e-5f, "the Stagger event carries the stun length");
        }

        [Test]
        public void PilePerfect_CancelsAWalkersCharge()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = Ahead(r, m, EnemyKind.Walker, r.Move.PileReach);
            w.State = EState.Charge; w.T = 1f;
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(EState.Recover, w.State); Assert.Greater(w.Stag, 0f);
        }

        [Test]
        public void PilePerfect_CancelsALabPuppetWalkersCharge()   // TDD-D47
        {
            var r = Quiet(); var m = r.Mechs[0]; var idle = new PilotInput[1];
            var w = Ahead(r, m, EnemyKind.Walker, 20f); w.Cd = 0;
            Assert.IsTrue(r.Possess(w.Id));
            r.PuppetIn.Ax = m.X; r.PuppetIn.Ay = m.Y + r.Move.ChestY; r.PuppetIn.Az = m.Z; r.PuppetIn.Fire = true;
            for (int i = 0; i < 600 && w.State != EState.Charge; i++) r.Step(idle);
            Assert.AreEqual(EState.Charge, w.State, "the puppet charges");
            r.PuppetIn.Fire = false;
            m.Aim = (float)Math.Atan2(w.X - m.X, w.Z - m.Z); Raid.Forward(m.Aim, out float fx, out float fz);
            w.X = m.X + fx * r.Move.PileReach; w.Z = m.Z + fz * r.Move.PileReach; w.Y = m.Y;
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(EState.Recover, w.State); Assert.AreEqual(HlTune.PileStun, w.Stag, 1e-5f);
        }

        [Test]
        public void PilePerfect_OnTheJuggernaut_StaysOneSecond()
        {
            var r = Quiet(3); var m = r.Mechs[0];
            var b = Ahead(r, m, EnemyKind.Boss, r.Move.PileReach); b.Phase = 1; b.Aux = 999; b.Swarm = 999; b.BlockCd = 999; b.SmashCd = 999;   // no shield block, no smash
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(HlTune.StaggerTime, b.Stag, 1e-5f);
        }

        [Test]
        public void PilePerfect_Tandem_Adds1s()
        {
            var r = Quiet(1, 2); var a = r.Mechs[0]; var c = r.Mechs[1];
            c.X = a.X; c.Y = a.Y; c.Z = a.Z; c.Aim = a.Aim;
            var w = Ahead(r, a, EnemyKind.Walker, r.Move.PileReach);
            r.firePile(a, Grade.Perfect); Raid.Forward(a.Aim, out float fx, out float fz); w.X = a.X + fx * r.Move.PileReach; w.Z = a.Z + fz * r.Move.PileReach; w.Y = a.Y; w.KnockT = 0;   // back in front after the knock
            r.firePile(c, Grade.Perfect);
            Assert.AreEqual(HlTune.PileStun + r.Rules.TandemStagger, w.Stag, 1e-5f, "2.5 s");
        }

        // ---- 3. the reach

        [Test]
        public void PileReach_Is1_8Lengths_HitsJustInside_NotJustOutside()
        {
            Assert.AreEqual(1.8f * HlTune.LenK * HlTune.MechScale, HlTune.PileReach, 1e-4f);
            bool Hits(float gap)
            {
                var r = Quiet(); var m = r.Mechs[0];
                var w = Ahead(r, m, EnemyKind.Walker, 0f, 1000f);
                float d = r.Move.PileReach + w.R + r.Move.MechRadius + gap; Raid.Forward(m.Aim, out float fx, out float fz);
                w.X = m.X + fx * d; w.Z = m.Z + fz * d;
                r.firePile(m, Grade.Perfect);
                return w.Hp < 1000f;
            }
            Assert.IsTrue(Hits(-0.1f), "just inside"); Assert.IsFalse(Hits(0.1f), "just outside");
        }
    }
}
