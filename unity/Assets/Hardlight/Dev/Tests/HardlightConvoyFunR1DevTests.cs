using System;
using Hardlight.Dev;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests.Dev
{
    // Convoy fun round 1 (audit F6): `check` and `log state` know the Convoy race. One rule per test.
    public sealed class HardlightConvoyFunR1DevTests
    {
        static Raid Make(int players = 1) { var r = new Raid(RaidSpec.Convoy(2), 4, players, true, 4); foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f; return r; }
        static Raid Stage(int stop, int players = 1) { var r = Make(players); r.DevConvoyTo(stop); r.Enemies.Clear(); r.Events.Clear(); return r; }
        static int[] Ctl(Raid r, int stop, int k = 0) => r.Level.Mission.Stops[stop].Controls[k];
        static void Put(Raid r, int i, float x, float z) { var m = r.Mechs[i]; m.X = x; m.Z = z; m.Y = r.FloorAt(x, z, 3f, 40f); m.Vx = m.Vz = 0; }
        static void Follow(Raid d) { foreach (var m in d.Mechs) { if (m.Dead) continue; m.X = d.Truck.X - 4f * d.Truck.Dx; m.Z = d.Truck.Z - 4f * d.Truck.Dz; m.Y = d.FloorAt(m.X, m.Z, 3f, d.Truck.Y + 4f); } }
        static PilotInput Idle(Mech m, byte b = 0) { Raid.Forward(m.Aim, out float fx, out float fz); return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, b); }
        static void Run(Raid r, float seconds, bool use = false, Action<Raid> each = null)
        {
            int n = (int)Math.Round(seconds * 60);
            for (int t = 0; t < n && r.State == RaidState.Playing; t++)
            {
                var inp = new PilotInput[r.Mechs.Count];
                for (int i = 0; i < inp.Length; i++) { r.Mechs[i].Heat = 0; inp[i] = Idle(r.Mechs[i]).WithUse(use); }
                r.Step(inp); each?.Invoke(r); r.Events.Clear();
            }
        }
        static Raid ClearFork()
        {
            var r = Stage(4); var c = Ctl(r, 4); Put(r, 0, c[0], c[2]);
            for (int k = 0; k < 40 * 60 && r.CurStop == 4; k++) Run(r, 1f / 60f, each: d => d.Enemies.Clear());   // GDD-D178: checkpoint 2's held ring
            Assert.IsTrue(r.BailLit); r.Enemies.Clear();
            return r;
        }

        [Test] public void Check_ABailAndADeliveryExit_RaiseNoSequenceFail()
        {
            var r = ClearFork(); var dc = new DevChecks(); dc.Check(r);
            Put(r, 0, r.BailX, r.BailZ); Run(r, 2.5f, use: true);
            Assert.AreEqual(RaidState.Extracted, r.State);
            Assert.IsFalse(dc.Check(r).Contains("FAIL sequence"), dc.Check(r));
            var q = Stage(9); q.Truck.Armor = 1e6f; q.DevRace(10000f); var dq = new DevChecks(); dq.Check(q);
            q.DockFill = 0.999f; q.LastLoadOn = true;
            Run(q, 1f, each: d => { Follow(d); d.Enemies.Clear(); d.Truck.Armor = 1e6f; });
            Assert.IsTrue(q.Delivered);
            Put(q, 0, q.ExitX, q.ExitZ); Run(q, 3f, use: true, each: d => d.Enemies.Clear());
            Assert.AreEqual(RaidState.Extracted, q.State);
            Assert.IsFalse(dq.Check(q).Contains("FAIL sequence"), dq.Check(q));
        }

        [Test] public void Check_SixtySecondsShootingAClampIsNoSoftlock()
        {
            var r = Stage(1); r.Enemies.Clear(); r.Garrisons.Clear(); r.DevRace(10000f);
            r.ClampOn = true; r.ClampMax = r.ClampHp = 1e5f;
            var dc = new DevChecks(); string last = dc.Check(r);
            var m = r.Mechs[0]; Put(r, 0, r.Truck.X - 10f, r.Truck.Z);
            for (int t = 0; t < 65 * 60; t++)
            {
                m.Heat = 0;
                var aim = Idle(m, PilotInput.Fire);
                aim.AimX = (int)Math.Round(r.Truck.X * 16f); aim.AimY = (int)Math.Round((r.Truck.Y + 2f) * 16f); aim.AimZ = (int)Math.Round(r.Truck.Z * 16f);
                r.Step(new[] { aim }); r.Events.Clear(); r.Enemies.Clear(); r.Calm = 1e6f;
                if (t % 60 == 0) last = dc.Check(r);
            }
            Assert.Less(r.ClampHp, 1e5f, "the clamp is being shot");
            Assert.IsFalse(last.Contains("softlock"), last);
        }

        [Test] public void LogState_CarriesTheRace()
        {
            var r = Stage(1); r.DevRace(123f);
            var j = DevChecks.RaceJson(r);
            StringAssert.Contains("\"race\":{", j); StringAssert.Contains("\"clock\":123", j); StringAssert.Contains("\"dockGate\":", j); StringAssert.DoesNotContain("\"fork\"", j); StringAssert.Contains("\"bail\":", j); StringAssert.Contains("\"clamp\":", j);
            Assert.AreEqual("", DevChecks.RaceJson(new Raid(RaidSpec.Uplink(1), 4, 1, true, 4)));
        }
    }
}
