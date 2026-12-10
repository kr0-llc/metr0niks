using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // A raid driven to the real activation: wave 4 cleared by hand, the mechs at the terminal, E held for the hold time. Scripted PilotInput only (no autopilot).
    public static class BossStage
    {
        public const int Hz = 60;

        public static PilotInput Idle(Mech m, bool use = false, float mx = 0, float mz = 0, byte buttons = 0)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            var p = PilotInput.Make(mx, mz, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, buttons);
            return use ? p.WithUse(true) : p;
        }

        public static PilotInput[] Frame(Raid r, bool use = false)
        {
            var f = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < f.Length; i++) f[i] = Idle(r.Mechs[i], use);
            return f;
        }

        /// <summary>Wave 4 is clear and the point lit (god on; freeze when asked, so landed enemies stand still).</summary>
        public static Raid AtApproach(int players = 1, int level = 1, int seed = HlTune.Seed, bool freeze = true, bool god = true)
        {
            var l = new Loadout[players]; for (int i = 0; i < players; i++) l[i] = Loadout.Starter();
            var r = new Raid(seed, players, true, seed, HlTune.MechSpeed, l, level);
            r.Dev.God = god; r.Dev.Freeze = freeze;
            r.DevSpliceRelays(); r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            r.Step(Frame(r));
            Assert.AreEqual(ExtractPhase.Approach, r.Phase, "wave 4 is clear");
            r.Events.Clear();
            return r;
        }

        /// <summary>Holds E at the terminal until the activation (mech i stands `dx + 2 i` metres east of it). The events of the activation tick are kept in `ev`.</summary>
        public static Raid Activate(Raid r, List<HlEvent> ev = null, float dx = 0f)
        {
            for (int i = 0; i < r.Mechs.Count; i++) r.DevTeleport(r.Mechs[i], r.ExtractX + dx + i * 2, r.ExtractZ);
            for (int t = 0; t < 4 * Hz && r.Phase == ExtractPhase.Approach; t++)
            {
                r.Step(Frame(r, use: true));
                ev?.AddRange(r.Events); r.Events.Clear();
            }
            Assert.AreEqual(ExtractPhase.Boss, r.Phase, "activated");
            return r;
        }

        public static Enemy Boss(Raid r) { foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Boss) return e; return null; }
    }

    // GDD-D116 (Proposed): the boss's arrival is staged. One rule per test.
    public class HardlightBossStagingTests
    {
        // GDD-D265: these tests pin the charge and the Extract prompt; the quiet Uplink ending has its own class (HardlightUplinkEndTests).
        [SetUp] public void OldUplinkEnd() => Raid.QuietUplinkEnd = false;
        [TearDown] public void QuietUplinkEndBack() => Raid.QuietUplinkEnd = true;

        // Re-recorded 2026-12-01 (Undercity S1, kr0 card 16:32Z): RaidGen.DeckY 14 to 16 (transit deck cap beams 13 m clear, hump 20 m, west ramp 44 m) moves every RaidGen grid with the transit deck from tick 0.
        const int Hz = BossStage.Hz;
        static int Delay => (int)Math.Round(HlTune.BossLandDelay * Hz);

        [Test]
        public void TheActivation_FiresBossIncoming_WithTheFixedSpotAndTheLandingTick()
        {
            var ev = new List<HlEvent>();
            var r = BossStage.Activate(BossStage.AtApproach(), ev);
            var inc = ev.Find(e => e.Type == HlEv.BossIncoming);
            Assert.AreEqual(HlEv.BossIncoming, inc.Type);
            Assert.AreEqual(r.Activator, inc.A);
            Assert.AreEqual(r.ActivatedAt + Delay, inc.B); Assert.AreEqual(r.BossLandAt, inc.B);
            Assert.AreEqual(HlTune.BossLandDelay, inc.V, 1e-4f);
            Assert.AreEqual(r.BossLandX, inc.X); Assert.AreEqual(r.BossLandY, inc.Y); Assert.AreEqual(r.BossLandZ, inc.Z);
            Assert.AreEqual(r.Nav.NX[r.BossLandNode], r.BossLandX); Assert.AreEqual(r.Nav.NZ[r.BossLandNode], r.BossLandZ);
            float d = (float)Math.Sqrt((r.BossLandX - r.ExtractX) * (r.BossLandX - r.ExtractX) + (r.BossLandZ - r.ExtractZ) * (r.BossLandZ - r.ExtractZ));
            Assert.That(d, Is.InRange(HlRoster.LandNodeClear, r.ZoneFull), "GDD-D105's rule: off the terminal, inside the zone");
        }

        [Test]
        public void NoBoss_IsInTheRaidBeforeItsDrop()
        {
            var r = BossStage.Activate(BossStage.AtApproach());
            for (int t = 0; t < Delay - 2 * Hz; t++) { r.Step(BossStage.Frame(r)); r.Events.Clear(); Assert.IsNull(BossStage.Boss(r), $"tick {t}"); }
        }

        [Test]
        public void TheBoss_LandsExactlyBossLandDelayAfterTheActivation_OnTheSpot()
        {
            var r = BossStage.Activate(BossStage.AtApproach());
            int landed = -1; Enemy b = null;
            for (int t = 0; t < Delay + 2 * Hz && landed < 0; t++)
            {
                r.Step(BossStage.Frame(r));
                b = BossStage.Boss(r);
                foreach (var e in r.Events) if (e.Type == HlEv.EnemyLanded && b != null && e.A == b.Id) landed = r.Tick;
                r.Events.Clear();
            }
            Assert.AreEqual(r.ActivatedAt + Delay, landed);
            Assert.AreEqual(r.BossLandX, b.X, 1e-4f); Assert.AreEqual(r.BossLandZ, b.Z, 1e-4f);
            Assert.IsTrue(r.BossLanded);
        }

        // Puts the mech `off` metres from the marked spot just before the landing and returns the damage it took at the landing.
        static float StompAt(float off)
        {
            var r = BossStage.Activate(BossStage.AtApproach(god: false));
            var m = r.Mechs[0];
            while (r.Tick < r.BossLandAt - 3) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            r.DevTeleport(m, r.BossLandX + off, r.BossLandZ);
            m.Armor = m.MaxArmor; float took = 0;
            for (int t = 0; t < 6; t++)
            {
                r.Step(BossStage.Frame(r));
                foreach (var e in r.Events) if (e.Type == HlEv.MechHit && e.A == 0) took += e.V;
                r.Events.Clear();
            }
            return took;
        }

        [Test]
        public void TheLanding_StompsAMechOnTheMarker()
        {
            Assert.AreEqual(HlRoster.BossStompDmg * LevelScale.Dmg(RulesProfile.Default, 1) * HlTune.Alert1UplinkDamage, StompAt(3f), 0.6f);   // GDD-D226 (4): an alert-1 Uplink's enemies hit for x0.75
        }

        [Test]
        public void TheLanding_SparesAMechTenMetresOff()
        {
            Assert.AreEqual(0f, StompAt(HlRoster.BossStompR + 1f));
        }

        [Test]
        public void TheCharge_StartsAtTheLanding_NotAtTheActivation()
        {
            var r = BossStage.Activate(BossStage.AtApproach());
            var ev = new List<(int, HlEvent)>();
            for (int t = 0; t < Delay + Hz; t++)
            {
                r.Step(BossStage.Frame(r));
                foreach (var e in r.Events) ev.Add((r.Tick, e));
                r.Events.Clear();
                if (r.Tick <= r.BossLandAt) { Assert.AreEqual(0f, r.Charge, $"no charge before the landing (tick {r.Tick})"); Assert.AreEqual(r.Tick == r.BossLandAt, r.Charging); }
            }
            var cs = ev.Find(x => x.Item2.Type == HlEv.ChargeStart);
            Assert.AreEqual(r.BossLandAt, cs.Item1); Assert.AreEqual(1, cs.Item2.B, "B 1: the landing");
            Assert.Greater(r.Charge, 0f, "it charges after the landing with the mech inside");
        }

        [Test]
        public void TheZone_StillGrowsFromTheActivation()
        {
            var r = BossStage.Activate(BossStage.AtApproach());
            for (int t = 0; t < 3 * Hz; t++) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            Assert.AreEqual(Math.Min(1f, 3f / HlTune.ZoneGrowTime), r.ZoneGrowth, 0.02f);
            Assert.Greater(r.ZoneR, 0f);
        }

        [Test]
        public void TheChargeStillHoldsAt100_UntilTheBossDies()
        {
            var r = BossStage.Activate(BossStage.AtApproach());
            while (!r.BossLanded) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            for (int t = 0; t < (int)((RulesProfile.Default.ChargeTime + 5) * Hz); t++) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            Assert.AreEqual(1f, r.Charge); Assert.IsTrue(r.ChargedHold); Assert.AreEqual(ExtractPhase.Boss, r.Phase);
        }

        [Test]
        public void TheFirstMinorGroup_LandsThreeSecondsAfterTheBoss()
        {
            var r = BossStage.Activate(BossStage.AtApproach());
            var b = (Enemy)null; int first = -1;
            for (int t = 0; t < Delay + 6 * Hz && first < 0; t++)
            {
                r.Step(BossStage.Frame(r));
                b = b ?? BossStage.Boss(r);
                foreach (var e in r.Events) if (e.Type == HlEv.EnemySpawn && (b == null || e.A != b.Id)) { first = r.Tick; break; }
                r.Events.Clear();
            }
            Assert.AreEqual(r.BossLandAt + (int)Math.Round(HlTune.Wave5First * Hz), first);
        }

        [Test]
        public void TwoCoopMachines_PickTheSameSpotAndTick()
        {
            var a = BossStage.Activate(BossStage.AtApproach(2)); var b = BossStage.Activate(BossStage.AtApproach(2));
            Assert.AreEqual(a.BossLandNode, b.BossLandNode); Assert.AreEqual(a.BossLandAt, b.BossLandAt);
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }

        [Test]
        public void ADevJumpToWave5_IsNotStaged()
        {
            var r = new Raid(HlTune.Seed, 1); r.Dev.God = true;
            r.DevJumpWave(5);
            Assert.AreEqual(-1, r.BossLandAt); Assert.IsTrue(r.BossLanded);
        }

        // ---- the autopilot's off-the-marker and out-of-the-smash move (HlAutopilot): one Next() call on a staged state, no run.
        [Test]
        public void TheAutopilot_StandingOnTheMarker_MovesAwayFromIt()
        {
            var r = BossStage.Activate(BossStage.AtApproach());
            Assert.Greater(r.BossIncomingT, 0f);
            var m = r.Mechs[0]; r.DevTeleport(m, r.BossLandX + 2f, r.BossLandZ);
            var inp = new HlAutopilot(0).Next(r);
            Assert.Greater(inp.MoveXf * (m.X - r.BossLandX) + inp.MoveZf * (m.Z - r.BossLandZ), 0.5f, "away from the marked spot");
        }

        [Test]
        public void TheAutopilot_InsideASmashRing_MovesAwayFromTheImpact()
        {
            var r = BossStage.AtApproach(); var m = r.Mechs[0];
            var b = r.SpawnAt(EnemyKind.Boss, false, m.X + 20f, m.Z); b.Dropping = false; b.Y = r.FloorAt(b.X, b.Z, b.R, m.Y + 1.5f);
            b.State = EState.Smash; b.T = 0.8f; b.Ax = m.X + 3f; b.Ay = b.Y; b.Az = m.Z;
            var inp = new HlAutopilot(0).Next(r);
            Assert.Less(inp.MoveXf, -0.5f, "away from an impact 3 m east");
        }

        // ChargeStart fires twice now: B 1 at the staged landing (the charge's start), B 0 at the boss's death. Views that count charge starts key on B.
        [Test]
        public void ChargeStart_FiresAtTheLandingWithB1_AndAtTheBossesDeathWithB0()
        {
            var r = BossStage.Activate(BossStage.AtApproach());
            var starts = new List<(int tick, int b)>();
            void Run(int ticks) { for (int t = 0; t < ticks; t++) { r.Step(BossStage.Frame(r)); foreach (var e in r.Events) if (e.Type == HlEv.ChargeStart) starts.Add((r.Tick, e.B)); r.Events.Clear(); } }
            Run(Delay + 2 * Hz);
            Assert.AreEqual(1, starts.Count); Assert.AreEqual((r.BossLandAt, 1), starts[0]);
            r.hitEnemy(BossStage.Boss(r), 1e7f, 0, HitKind.Light, Grade.None, true);
            Run(2);
            Assert.AreEqual(2, starts.Count); Assert.AreEqual(0, starts[1].b);
        }

        // One scripted run (no autopilot) from the activation: E held, then the mech stands in the zone with God on. Pins the wave-5 hash lines (landing, groups, smash, quakes).
        // Recorded 2026-11-16 in the Editor (-batchmode, Mono) with GDD-D116 to D120; re-recorded 2026-11-16 (plaza merge): the 480 m district, the uplink area and wave 5's rest and the charge trickle landing in the spawn pockets (GDD-D121).
        // Re-recorded 2026-11-17 in the Editor (-batchmode, Mono), cause: TDD-D36 DetMath replaces System.Math trig. No rule changed. Differs from the .NET value 14966816240702631825.
        // Re-recorded 2026-11-18 (Editor, -batchmode, Mono), cause: the Juggernaut dread kit (kr0 2026-11-18: leap, wider quake, Dread timers on the wave-5 boss).
        // Re-recorded 2026-11-18 (Editor, -batchmode, Mono), cause: GDD-D138 (faster walkers and drone fire in the wave-5 groups); the pre-D138 Sim kept the old pin.
        // Re-recorded 2026-11-19 (Editor, interactive, Mono), cause: the smarter mobs (GDD-D145..D147; the wave-5 boss hurls and calls drones, the groups fight as squads). Was 4336532004587929389.
        // re-recorded 2026-11-20 (Editor, interactive, Mono), cause: GDD-D147 Juggernaut chase 6.0 m/s and shoulder bash, GDD-D149 walker pack (new hashed fields), kr0: no backwards compatibility. Was 10870213766915523900
        const ulong ScriptedWave5 = 205102991006744464UL /* Re-recorded 2026-12-10 (sim tier, .NET 8; protocol 156), cause: kr0 2026-12-09 route roofs cleared (undercity.json clear prims over every roofstep deck); was 5992488047257613418 */ /* Re-recorded 2026-12-09 (sim tier, .NET 8; protocol 155), cause: kr0 round 2 of GDD-D284: the wide first roofs of Undercity roof routes 1 and 3 (undercity.json, the slum-roof relay at 199,12,398) and the firm, 2 m deep ledge vault; was 7746905934309338683 */ /* Re-recorded 2026-12-07 (sim tier, .NET 8; protocol 149), cause: GDD-D282 the Uplink zone 70 m (was 55) and its landing rings 90 to 125 m (was 75 to 110); was 9758541725307396730 */ /* Re-recorded 2026-12-03 (sim tier, .NET 8; protocol 138), cause: GDD-D267 Netsight redesign (time-based Bandwidth from 50, no brace, vision and map drain, NetOut and Trace fields hashed); was 7927088247605777050 */ /* Re-recorded 2026-12-03 (sim tier, .NET 8; protocol 137), cause: kr0 report 6948eb75, the Juggernaut swarm is 4 ticks and 5 alive at most and 3 called drones; was 2683469172229883177 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 118), cause: GDD-D236 contracts removed, contract fields left the state hash; was 4518558981102499024 */ /* Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 116), cause: GDD-D228, D229 the Uplink raid without waves (no roster at the drop, the Uplink director's stream, the boss stage at the hack, UplinkStage hashed); was 2678374792341708012 */;   // Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 114), cause: Undercity polish P1 step 2, the riot drone hover cap (RaidEnemies.hoverCap, HlTune.DroneHoverMax 12 m over the target's floor, drones fly off high roofs); was 4549642895704691548. Before: Re-recorded 2026-11-29 (sim tier, .NET 8; protocol 109), cause: GDD-D207 slice S5: a spliced relay hashes its kept HoldTicks (RelayHoldTicks 150, was 180 at the 3 s splice) and the hold rules changed; was 11408291410792751086. Before: Re-recorded 2026-11-24 (sim tier, .NET 8, not verified under Mono: feedback/synthetic/qa/2026-11-24-golden-runtime-split.md; landed at protocol 100), cause: Undercity combined set: undercity.json gains three walled lanes (S6b: x 140, x 40, x 120) and the sniper leap fix (RaidSniper, 1cd96ce5); was 14404709099435288091. Before: Re-recorded 2026-11-23 (simtest .NET 8, on main c9be609d, protocol 95), cause: S6's map rework (protocol 95: terraced slum, stacked composites, skybridge lifted, Deeper drop moved), the boss drop fit rule 6a914c40 (protocol 90) and 9d13049e (protocol 87), and the Foundry relay rules ba5f9878/5920c5ca/4217c909 where an Undercity raid meets them (relays from wave 1, relay spots); was 4830962038428333794. Before: Re-recorded 2026-11-23 (simtest .NET 8, protocol 84), cause: S2 Undercity kit voxel re-bake plus the hand-authored 768 x 512 Undercity and its 3 relays (GDD-D196, D197); was 16332578208244205269. Before: re-recorded 2026-11-23 (Editor, Mono), cause: GDD-D180 relay spacing (the relay marks stand elsewhere, the fixture splices them; protocol 46); was 9163903634888404778. Before: re-recorded 2026-11-23, cause: GDD-D179 (wave 5 one drone and one tick fewer, mobs at 70-90% health below Crackdown tier 3); was 3175163212298335397. Before: re-recorded 2026-11-22 (batch, Mono), cause: GDD-D167: the fixture splices the relays before the wave-4 jump, so HashRelays writes, on top of main's D171, D173 and D174; protocol 42; was 1097375966282265659. Before: re-recorded 2026-11-22 after merging main (batch, Mono), cause: main's GDD-D171 waves together with GDD-D174 (Proposed) walker throws (the pay rule alone keeps the hash); protocol 40; was 7082649341328701755 on this branch, 16816427070125319542 on main. Before that: cause GDD-D174 (Proposed) the wave-5 Juggernaut grabs and hurls walkers from the level-3 groups; the zone growth change (D173) alone keeps the old hash; protocol 39; was 16816427070125319542. Earlier: re-recorded 2026-11-21 (Editor, interactive, Mono), cause: GDD-D159 pile-bunker Perfect (whiff = Miss, PileStun 1.5 s, PileReach 1.8; protocol 29) on top of GDD-D153 weak points and GDD-D155 lulls; was 2472525950495601598
        [Test]
        public void AScriptedWave5_ThroughTheLandingTheFirstSmashAndTheNextGroup_KeepsItsStateHash()
        {
            var r = BossStage.Activate(BossStage.AtApproach(1, 3, freeze: false)); int smashes = 0, groups = 0, q0 = -1;
            for (int t = 0; t < 60 * Hz; t++)
            {
                r.Step(BossStage.Frame(r));
                foreach (var e in r.Events) if (e.Type == HlEv.Smash) smashes++;
                r.Events.Clear();
                if (q0 < 0 && r.BossLanded && r.Tick >= r.BossLandAt + 4 * Hz) q0 = r.Queue.Count;
            }
            Assert.GreaterOrEqual(smashes, 1, "a smash happened"); Assert.Less(r.Queue.Count, q0, "a refill group landed after the first");
            Assert.AreEqual(ScriptedWave5, r.StateHash(), "tick " + r.Tick);
        }
    }
}
