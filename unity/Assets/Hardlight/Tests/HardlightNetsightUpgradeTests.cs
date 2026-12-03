using Hardlight.Netplay;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.RaidFixtures;

namespace Hardlight.Tests
{
    // Netsight ability levels and per-pilot meters (GDD-D79): one rule per test.
    public class HardlightNetsightUpgradeTests
    {
        static Loadout Levelled(int blackout = 1, int ping = 1, int decoy = 1) { var l = Loadout.Starter(); l.NetMk[1] = (byte)blackout; l.NetMk[3] = (byte)ping; l.NetMk[4] = (byte)decoy; return l; }
        static Raid Pair(Loadout a = null, Loadout b = null) => Flat(new Raid(HlTune.Seed, 2, false, HlTune.Seed, HlTune.MechSpeed, new[] { a ?? Loadout.Starter(), b ?? Loadout.Starter() }));
        static Raid Solo(Loadout a = null) => Flat(new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { a ?? Loadout.Starter() }));
        // GDD-D267: these tests count exact costs and gains from an empty meter, so the time-based refill and drain are off
        static Raid Flat(Raid r) { r.BwFlat = true; foreach (var m in r.Mechs) m.Bw.Value = 0f; return r; }

        // Pilot `who` opens the map, presses `slot` (1 to 3, or PingSlot) at the point, and lets go.
        static void Press(Raid r, int slot, float x, float y, float z, int who = 0, bool open = true)
        {
            var inputs = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < inputs.Length; i++) inputs[i] = Idle(r.Mechs[i]);
            inputs[who] = Idle(r.Mechs[who]).WithVision(open).WithSlot(slot, x, y, z);
            r.Step(inputs);
            for (int i = 0; i < inputs.Length; i++) inputs[i] = Idle(r.Mechs[i]);
            r.Step(inputs);
        }

        static int Count(Raid r, HlEv type) { int n = 0; foreach (var e in r.Events) if (e.Type == type) n++; return n; }

        static Enemy Drone(int id, float x, float y, float z) =>
            new Enemy { Id = id, Kind = EnemyKind.Drone, X = x, Y = y, Z = z, Hp = 1, MaxHp = 1, R = HlTune.DroneRadius, H = 2, Cd = 0 };

        // ---- casting at the caster's level

        [Test] public void Cast_Blackout_SpendsTheLevelledCost()
        {
            var r = Solo(Levelled(blackout: 2)); var m = r.Mechs[0]; m.Bw.Value = 100;
            Press(r, 1, m.X + 10, m.Y, m.Z);
            Assert.AreEqual(100f - 34f, m.Bw.Value, 1e-4f); Assert.AreEqual(1, r.Blackouts.Count);
        }
        [Test] public void Cast_Ping_SpendsTheLevelledCost()
        {
            var r = Solo(Levelled(ping: 3)); var m = r.Mechs[0]; m.Bw.Value = 100;
            Press(r, HlTune.PingSlot, 0, 0, 0, 0, false);
            Assert.AreEqual(100f - 14f, m.Bw.Value, 1e-4f);
        }
        [Test] public void Cast_PowerCastEventCarriesTheLevelledCost()
        {
            var r = Solo(Levelled(decoy: 2)); var m = r.Mechs[0]; m.Bw.Value = 100; r.Events.Clear();
            var inputs = new[] { Idle(m).WithVision(true).WithSlot(2, m.X + 10, m.Y, m.Z) }; r.Step(inputs);
            float v = -1; foreach (var e in r.Events) if (e.Type == HlEv.PowerCast) v = e.V;
            Assert.AreEqual(21f, v, 1e-4f);
        }
        [Test] public void Key2_CastsHandSlot2() { var r = Solo(); var m = r.Mechs[0]; m.Bw.Value = 100; Press(r, 2, m.X + 10, m.Y, m.Z); Assert.AreEqual(1, r.Decoys.Count); Assert.AreEqual(100f - 25f, m.Bw.Value, 1e-4f); }
        [Test] public void Key3_DoesNothing() { var r = Solo(); var m = r.Mechs[0]; m.Bw.Value = 100; Press(r, 3, m.X + 10, m.Y, m.Z); Assert.AreEqual(100f, m.Bw.Value, 1e-4f); Assert.AreEqual(0, r.Blackouts.Count + r.Decoys.Count + r.Pods.Count); }
        [Test] public void KeyR_CastsPing_EvenWithTheMapClosed()
        {
            var r = Solo(); var m = r.Mechs[0]; m.Bw.Value = 100; r.Events.Clear();
            r.Step(new[] { Idle(m).WithSlot(HlTune.PingSlot, m.X, m.Y, m.Z) });
            Assert.AreEqual(1, Count(r, HlEv.PingStart)); Assert.AreEqual(80f, m.Bw.Value, 1e-4f);
        }
        [Test] public void ShortOfBandwidth_AnAbilityIsDenied()
        {
            var r = Solo(); var m = r.Mechs[0]; m.Bw.Value = 39; r.Events.Clear();
            r.Step(new[] { Idle(m).WithVision(true).WithSlot(1, m.X + 10, m.Y, m.Z) });
            int n = 0; foreach (var e in r.Events) if (e.Type == HlEv.PowerDenied && e.B == (int)Power.Blackout && e.V == 0) n++;
            Assert.AreEqual(1, n); Assert.AreEqual(39f, m.Bw.Value, 1e-4f);
        }
        [Test] public void ShortOfBandwidth_PingIsDenied()
        {
            var r = Solo(); var m = r.Mechs[0]; m.Bw.Value = 19; r.Events.Clear();
            r.Step(new[] { Idle(m).WithSlot(HlTune.PingSlot, m.X, m.Y, m.Z) });
            int n = 0; foreach (var e in r.Events) if (e.Type == HlEv.PowerDenied && e.B == (int)Power.Trace && e.V == 0) n++;
            Assert.AreEqual(1, n); Assert.AreEqual(19f, m.Bw.Value, 1e-4f);
        }
        [Test] public void ALevelLetsAShorterMeterCast()
        {
            var r = Solo(Levelled(blackout: 3)); var m = r.Mechs[0]; m.Bw.Value = 28; r.Events.Clear();
            r.Step(new[] { Idle(m).WithVision(true).WithSlot(1, m.X + 10, m.Y, m.Z) });
            Assert.AreEqual(1, r.Blackouts.Count); Assert.AreEqual(0f, m.Bw.Value, 1e-4f);
        }

        // ---- the hash

        [Test] public void Hash_ALevelMovesTheRaidHash() { Assert.AreNotEqual(Solo().StateHash(), Solo(Levelled(blackout: 2)).StateHash()); }
        [Test] public void Hash_DefaultLoadoutHashIsTheOldOne() { var l = Loadout.Starter(); l.Hand = new byte[] { 1, 4, 0 }; Assert.AreEqual(Loadout.Starter().Hash(), l.Hash()); }
        [Test] public void Hash_PerMechMeterDiffers() { var a = Pair(); var b = Pair(); b.Mechs[1].Bw.Value = 10; Assert.AreNotEqual(a.StateHash(), b.StateHash()); }

        // ---- per-pilot meters

        [Test] public void Coop_APerfect_PaysOnlyTheEarner() { var r = Pair(); r.perfectPays(r.Mechs[1], true, true); Assert.AreEqual(HlTune.BwPerfect, r.Mechs[1].Bw.Value, 1e-4f); Assert.AreEqual(0f, r.Mechs[0].Bw.Value); }
        [Test] public void Coop_AKill_PaysOnlyTheCreditedPilot()
        {
            var r = Pair(); var d = Drone(1, 30, 9, 140); r.Enemies.Add(d);
            r.hitEnemy(d, 4, 1, HitKind.Light, Grade.None);
            Assert.AreEqual(HlTune.BwDrone, r.Mechs[1].Bw.Value, 1e-4f); Assert.AreEqual(0f, r.Mechs[0].Bw.Value);
        }
        [Test] public void Coop_AChunkBreak_PaysOnlyTheBreaker()
        {
            var r = Pair(); Chunk p = null; foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Pillar && c.State == ChunkState.Standing) { p = c; break; }
            int i = p.Cells[0], W = r.District.Grid.W, D = r.District.Grid.D;
            r.District.Damage(i % W, i / (W * D), (i / W) % D, p.Hp + 1, 1);
            Assert.AreEqual(HlTune.BwChunk, r.Mechs[1].Bw.Value, 1e-4f); Assert.AreEqual(0f, r.Mechs[0].Bw.Value);
        }
        [Test] public void Coop_ACast_SpendsOnlyTheCastersMeter_AtTheCastersLevel()
        {
            var r = Pair(null, Levelled(blackout: 2)); r.Mechs[0].Bw.Value = 100; r.Mechs[1].Bw.Value = 100;
            var m = r.Mechs[1]; Press(r, 1, m.X + 10, m.Y, m.Z, 1);
            Assert.AreEqual(66f, m.Bw.Value, 1e-4f); Assert.AreEqual(100f, r.Mechs[0].Bw.Value, 1e-4f);
        }
        [Test] public void Coop_APartnersShortMeterDoesNotBlockMine()
        {
            var r = Pair(); r.Mechs[0].Bw.Value = 100; r.Mechs[1].Bw.Value = 0; var m = r.Mechs[0];
            Press(r, 1, m.X + 10, m.Y, m.Z, 0); Assert.AreEqual(1, r.Blackouts.Count);
        }

        // ---- over the net

        [Test] public void NetMsg_CarriesEachPilotsHandAndLevels()
        {
            var l = Levelled(3, 2, 2); l.NetMk[5] = 3; l.Hand = new byte[] { 4, 1, 0 };
            var back = new R(new W(MsgKind.PilotSet).Loadout(l).Done());
            Assert.AreEqual(MsgKind.PilotSet, back.Kind);
            var got = back.Loadout();
            CollectionAssert.AreEqual(new byte[] { 4, 1, 0 }, got.Hand);
            Assert.AreEqual(3, got.NetMkOf(1)); Assert.AreEqual(2, got.NetMkOf(3)); Assert.AreEqual(2, got.NetMkOf(4)); Assert.AreEqual(3, got.NetMkOf(5));
        }

        // ---- Supply

        [Test] public void Supply_LandsAtLeastFourMetresFromEveryLivingMech_EvenWhenTheCursorIsOnAMech()
        {
            var r = Pair(); r.Mechs[0].Bw.Value = 100;
            var m = r.Mechs[0]; r.DevCast(m, Power.Supply, m.X, m.Y, m.Z);
            Assert.AreEqual(1, r.Pods.Count);
            var pod = r.Pods[0];
            foreach (var q in r.Mechs) { float dx = pod.X - q.X, dz = pod.Z - q.Z; Assert.GreaterOrEqual(dx * dx + dz * dz, HlTune.SupplyMechClear * HlTune.SupplyMechClear - 1e-3f); }
        }
        [Test] public void NodeClear_IsFalseUnderAMech_AndTrueFarAway()
        {
            var r = Solo(); var m = r.Mechs[0]; int near = r.Nav.NodeAt(m.X, m.Y, m.Z);
            if (near >= 0) Assert.IsFalse(r.nodeClearOfMechs(near));
            int far = -1; for (int n = 0; n < r.Nav.Count; n++) if (r.Nav.Alive[n] && (r.Nav.NX[n] - m.X) * (r.Nav.NX[n] - m.X) + (r.Nav.NZ[n] - m.Z) * (r.Nav.NZ[n] - m.Z) > 900f) { far = n; break; }
            Assert.GreaterOrEqual(far, 0); Assert.IsTrue(r.nodeClearOfMechs(far));
        }
        [Test] public void Supply_WithNoClearNode_SpendsNothing()
        {
            var r = Solo(); var m = r.Mechs[0]; m.Bw.Value = 100;
            for (int n = 0; n < r.Nav.Count; n++) r.Nav.Alive[n] = false;
            r.DevCast(m, Power.Supply, m.X, m.Y, m.Z);
            Assert.AreEqual(100f, m.Bw.Value, 1e-4f); Assert.AreEqual(0, r.Pods.Count);
        }
        [Test] public void NormalPod_StillLandsClearOfEveryMech()
        {
            var r = Pair(); int n = r.podNode(); Assert.GreaterOrEqual(n, 0); Assert.IsTrue(r.nodeClearOfMechs(n));
        }
        [Test] public void Supply_LeavesTheMainRngAndTheNextNormalPodRollUnchanged()
        {
            var a = Solo(); var b = Solo(); b.Mechs[0].Bw.Value = 100;
            ulong before = b.Rng.S;
            b.DevCast(b.Mechs[0], Power.Supply, b.Mechs[0].X + 30, b.Mechs[0].Y, b.Mechs[0].Z);
            Assert.AreEqual(before, b.Rng.S, "the Supply roll uses its own stream");
            a.dropPod(); b.dropPod();
            Assert.AreEqual(1, a.Pods.Count, "the normal pod dropped"); Assert.AreEqual(2, b.Pods.Count);
            Assert.AreEqual(a.Pods[a.Pods.Count - 1].Type, b.Pods[b.Pods.Count - 1].Type); Assert.AreEqual(a.Rng.S, b.Rng.S);
        }
    }
}
