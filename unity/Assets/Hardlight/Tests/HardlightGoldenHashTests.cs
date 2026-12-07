using Hardlight.Sim;
using NUnit.Framework;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // Characterization hashes (TDD-D26): scripted runs recorded before the shared-core move. A refactor that changes
    // a rule or the order of an operation changes the hash. Update a constant only with a gameplay change that says so.
    public class HardlightGoldenHashTests
    {
        // Re-recorded 2026-12-01: S1 deck +2 m on top of b4b04992e (RaidGen.DeckY 14 to 16, protocol 127) moves every RaidGen grid with the transit deck; values below are main's b4b04992e values plus S1.
        // Re-recorded 2026-11-02 because the mech went from 0.8 to 0.65 of the M1 frame (HlTune.MechScale, kr0: 6.5 m): radius, height, eye and chest
        // height, pile reach and muzzle offsets all derive from it, so every scripted run moves. Nothing else changed in this record.
        // Re-recorded again the same day for the Netsight Bandwidth rework (GDD-D72): drone kill 2, walker kill 5, chunk 2 instead of a flat 4 / 3.
        // Level1Solo re-recorded 2026-11-03 (GDD-D71): the wave table now holds the roster and one drone fewer from wave 2, so the 30 s run (wave 2 lands at about 13 s) meets a rooftop sniper
        // and a tick pack; the Editor value, since Mono and a console build differ in System.Math. Level3Pair stops inside wave 1, which is unchanged.
        // Both re-recorded 2026-11-03 (QA fix round 1, then the roster fixes: tick fuse, sniper leaps, Bulwark pacing): the raid now hashes TailT (seconds the wave tail has dragged on) and a marked sniper hops and comes down sooner, so stragglers close in.
        // Both re-recorded 2026-11-03 for kr0's "make the hardlight level less dense and physically bigger. we need more room for the mech, enemy, runners to run":
        // the district is 400 x 336 m with 20 m streets (was 192 x 192, 12 m), so every raid hashes new geometry, nav and spawn bands; the spawn,
        // pod, straggler and sniper distances scaled (HlTune, HlRoster) and the boss recall drops it in near a mech. No other rule changed.
        // Level3Pair re-recorded 2026-11-03 (QA run 3 fixes): the boss flow field, nearer spawn bands (HlTune.Spawn*) and the nearest-quarter drop pick change where wave enemies land.
        // Both re-recorded 2026-11-05 in the Editor (Unity 6000.6.5f1), the first Unity run of GDD-D74 to D79: the Blackout shutoff state, the Structural mark's hash term removed,
        // and each mech's own Bandwidth meter (GDD-D79) replace the shared meter in the raid hash. No other rule changed.
        // Level1SoloWithElite recorded 2026-11-06 in the Editor with Nav.FitElite (TDD-D28 part 2): the first golden that covers an Elite. An Elite drops in at tick 0 on band 1
        // (Spawn(2)), picks its node with pickEliteSpawn (more random draws when a pick does not fit), follows FlowElite, and is recalled with pickEliteNear; the other goldens never meet an Elite.
        // All three re-recorded 2026-11-08 in the Editor for the garage rework's commit 3a (2bb631f): a chunk that starts to creak because its support
        // broke now takes the breaker's LastBy (hashed per chunk), the raid hashes ContractGoal, the pay is the GDD's 15 x scale, and LevelPlan.For draws
        // the contract from the feasible list (Level3Pair's plan for seed 5 changed). No other rule changed.
        // Level3Pair re-recorded 2026-11-11 in the Editor (workstream A): PodHeal 0.5 to 0.4 and the sniper shot spacing (SpacedCd) move the pair run. Level1Solo and the Elite run did not move.
        // All three re-recorded 2026-11-11 in the Editor (workstream D): GDD-D97 hashes each mech's Still flag and its 3 s position ring from tick 0,
        // and Raid.Step now runs updateExtract (idle before wave 4's clear). The 30 s runs never reach the extraction point; no other rule moved them.
        // All three re-recorded 2026-11-11 as Editor values (the Editor in -batchmode, Mono; kr0's play of D: the extraction zone 12 m to 16 m): RaidGen paints the larger ring and moves
        // its posts, so every district grid and its hash move. The 30 s runs never reach the point; the airborne InZone rule does not touch them.
        // All three re-recorded 2026-11-12 in the Editor (-batchmode, Mono) for GDD-D102: the raid hash drops the Overtime flag and each mech's Vote,
        // and a Perfect on a wall chunk no longer pays +15 Bandwidth (the per-mech Bw term). The trickle change does not reach these 30 s runs.
        // All three re-recorded 2026-11-12 in the Editor for GDD-D103: RaidGen reserves 64 m for the 30 m zone and paints only the terminal's 5 m pad
        // (no ring, no posts), so every district grid and its hash move. The 30 s runs never reach the terminal.
        // All three re-recorded 2026-11-17 in the Editor (-batchmode, Mono), cause: TDD-D36 DetMath replaces System.Math trig. No rule changed.
        // Level1Solo equals the .NET value; Level3Pair and the Elite run differ from .NET (14494675069587176805, 2980571773084814213), so another runtime-dependent float path remains.
        // All three re-recorded 2026-11-18 in the Editor (-batchmode, Mono), cause: GDD-D138 monsters harder (drone fire 1.7 s and orbs 12 m/s, opening grace 4 s, walker 1.6 x SpeedK and cooldown 1.1, waves 1-2 fuller, Elite x1.4). Checked: with the pre-D138 numbers every old pin passed, so only D138 moved them. Final values with the walker walk backed off to 1.3 (1.6 tried).
        // Level1SoloWithElite re-recorded 2026-11-19 in the Editor (interactive, Mono) for GDD-D142 (the Riot Captain's kit: gun, spear, lock, spin, surge; kr0: no backwards compatibility).
        // With RulesProfile.EliteKit off the run hashed the GDD-D138 value 1281454133453509143 until the smarter mobs (now 8839178670838997334, see the note below) (HardlightEliteKitTests.TheSwitchOff_HashesAsBeforeTheKit). Level1Solo, Level3Pair and DeckJuggernaut meet no Elite and did not move.
        // All four (Level1Solo, Level3Pair, Level1SoloWithElite, DeckJuggernaut) re-recorded 2026-11-19 in the Editor (interactive, Mono) for the smarter mobs (GDD-D145..D147: drone squad and camping, walker sprint and stomp, Juggernaut hurl and drone call; kr0: no backwards compatibility). With RulesProfile.EliteKit off the Elite run now hashes 8839178670838997334.
        // Level1SoloWithElite re-recorded 2026-11-20 (Editor, interactive, Mono), cause: GDD-D147 Juggernaut chase 6.0 m/s and shoulder bash, GDD-D149 walker pack (new hashed fields), kr0: no backwards compatibility; was 814749585292068763
        public const ulong Level1SoloWithElite = 3183139569587738293UL /* Re-recorded 2026-12-07 (sim tier, .NET 8; protocol 145), cause: kr0 report a7cfcb5d, Elite size 1.3 to 1.4 (HlTune.EliteSize: radius and height); was 4885086876989454506 */ /* Re-recorded 2026-12-03 (sim tier, .NET 8; protocol 138), cause: GDD-D267 Netsight redesign (time-based Bandwidth from 50, no brace, vision and map drain, NetOut and Trace fields hashed); was 2036623006368712018 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 123), cause: GDD-D247 hazard trips and GDD-D248 drone orb falloff (Orb.Flown hashed); was 12337661714618027528 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 118), cause: the Undercity's crew hazards U1 to U6 (GDD-D206 slice C) armed and hashed in every Undercity raid; was 14352715832569420 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 117), cause: GDD-D236, contracts removed (no contract fields hashed, no contract pay); was 9628849000924064630 */ /* Re-recorded 2026-11-30 (sim tier, .NET 8; protocol 116), cause: the review fixes (FirstA1 back to 15 s); was 14292520686629775200 */ /* Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 116), cause: GDD-D228, D229 the Uplink raid without waves (no roster at the drop, the Uplink director's stream, the boss stage at the hack, UplinkStage hashed); was 11520126499076879192 */   /* Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 115), cause: GDD-D226 the op 1 Uplink ease (alert 1: trickle gate, 1 relay drone, response caps, send-home, enemy damage x0.75); was 13340203102441374959. Before: Re-recorded 2026-11-29 (sim tier, .NET 8, not verified under Mono; protocol 110), cause: GDD-D209 S2, the Uplink raid without counted waves (the terminal lit at the drop with its trail, wave 1 as the drop's response, Crackdown's full table from the drop); was 4517402196624683644. Before: Re-recorded 2026-11-24 (sim tier, .NET 8, not verified under Mono: feedback/synthetic/qa/2026-11-24-golden-runtime-split.md; landed at protocol 100), cause: Undercity combined set: undercity.json gains three walled lanes (S6b: x 140, x 40, x 120) and the sniper leap fix (RaidSniper, 1cd96ce5); was 16885025743905689710. Before: Re-recorded 2026-11-23 (simtest .NET 8, on main c9be609d, protocol 95), cause: S6's map rework (protocol 95: terraced slum, stacked composites, skybridge lifted, Deeper drop moved), the boss drop fit rule 6a914c40 (protocol 90) and 9d13049e (protocol 87), and the Foundry relay rules ba5f9878/5920c5ca/4217c909 where an Undercity raid meets them (relays from wave 1, relay spots); was 3976650821487501525. Before: Re-recorded 2026-11-23 (simtest .NET 8, protocol 84), cause: S2 Undercity kit voxel re-bake plus the hand-authored 768 x 512 Undercity and its 3 relays (GDD-D196, D197); was 10457180261040880758. Before: Undercity pass B (2026-11-23): Undercity on its own stream, new massing (UndercityGen), the wave-1 street filter and the walkable-height lurk rule; was 7069420172635703226. Before: GDD-D179 (2026-11-23): mobs land at 70-90% health below Crackdown tier 3, wave 5 one drone and one tick fewer; was 4968982714743631511 */;   // re-recorded 2026-11-21 (batchmode, Mono), cause: GDD-D157 (1) CampBox 9 m and the walker CampSprintGap; was 13385469266263717322. Before: re-recorded 2026-11-21 (exploit-audit round b96fa5d9: PkHp, PkHunt, GDD-D147/D149); was 13990408292540651242 (GDD-D145..D147); was 17054728974465742296 (GDD-D142)
        // Re-recorded 2026-11-11 (workstream E): Bandwidth gains x1.5 move the per-mech Bw term. No other rule moved.
        // Both re-recorded 2026-11-13 in the Editor for GDD-D107: an Overclock pod taken in the 30 s now speeds the gun x1.5 (not the ATB x2),
        // adds x1.25 damage and x1.5 heat. The Elite run takes no Overclock and did not move; the approach change does not reach these runs.
        // Level3Pair re-recorded 2026-11-16 in the Editor (-batchmode, Mono) for GDD-D118 (Proposed): the rooftop sniper's hit radius 2.6 to 1.8 m and its lock 0.35 to 0.5 s
        // change a shot the pair meets in its 30 s. Level1Solo and the Elite run did not move; GDD-D116, D117, D119, D120 and D128 do not reach these 30 s runs (no wave 5, no boss).
        // Level1Solo and Level3Pair re-recorded 2026-11-20 (Editor, interactive, Mono), cause: GDD-D147 Juggernaut chase 6.0 m/s and shoulder bash, GDD-D149 walker pack (new hashed fields), kr0: no backwards compatibility; were 3482972391848807814, 2680502782615831002
        // // all five re-recorded 2026-11-22 (Editor, Mono), cause: GDD-D171 kill-count waves, fewer wave mobs, Crackdown tiers 300 then every 750 and the mob spacing margin (the spacing moves the Convoy and deck runs too); were 9613618218845476547, 11213819128851692394, 8148704684757404187, 1470412682859219553, 5335220937109454907
        public const ulong Level1Solo = 15905330351001669765UL /* Re-recorded 2026-12-03 (sim tier, .NET 8; protocol 138), cause: GDD-D267 Netsight redesign (time-based Bandwidth from 50, no brace, vision and map drain, NetOut and Trace fields hashed); was 2955451669101598190 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 123), cause: GDD-D247 hazard trips and GDD-D248 drone orb falloff (Orb.Flown hashed); was 12007749317911027099 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 118), cause: the Undercity's crew hazards U1 to U6 (GDD-D206 slice C) armed and hashed in every Undercity raid; was 7059871288843101382 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 117), cause: GDD-D236, contracts removed (no contract fields hashed, no contract pay); was 12714009586710729536 */ /* Re-recorded 2026-11-30 (sim tier, .NET 8; protocol 116), cause: the review fixes (FirstA1 back to 15 s); was 7942125283156631317 */ /* Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 116), cause: GDD-D228, D229 the Uplink raid without waves (no roster at the drop, the Uplink director's stream, the boss stage at the hack, UplinkStage hashed); was 3568409791118503493 */   /* Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 115), cause: GDD-D226 the op 1 Uplink ease (alert 1: trickle gate, 1 relay drone, response caps, send-home, enemy damage x0.75); was 6753955093719136467. Before: Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 114), cause: Undercity polish P1 step 2, the riot drone hover cap (RaidEnemies.hoverCap, HlTune.DroneHoverMax 12 m over the target's floor, drones fly off high roofs); was 12794666860377900668. Before: Re-recorded 2026-11-29 (sim tier, .NET 8, not verified under Mono; protocol 110), cause: GDD-D209 S2, the Uplink raid without counted waves (the terminal lit at the drop with its trail, wave 1 as the drop's response, Crackdown's full table from the drop); was 17741736486881985302. Before: Re-recorded 2026-11-24 (sim tier, .NET 8, not verified under Mono: feedback/synthetic/qa/2026-11-24-golden-runtime-split.md; landed at protocol 100), cause: Undercity combined set: undercity.json gains three walled lanes (S6b: x 140, x 40, x 120) and the sniper leap fix (RaidSniper, 1cd96ce5); was 10965199011932460580. Before: Re-recorded 2026-11-23 (simtest .NET 8, on main c9be609d, protocol 95), cause: S6's map rework (protocol 95: terraced slum, stacked composites, skybridge lifted, Deeper drop moved), the boss drop fit rule 6a914c40 (protocol 90) and 9d13049e (protocol 87), and the Foundry relay rules ba5f9878/5920c5ca/4217c909 where an Undercity raid meets them (relays from wave 1, relay spots); was 16110652318236025898. Before: Re-recorded 2026-11-23 (simtest .NET 8, protocol 84), cause: S2 Undercity kit voxel re-bake plus the hand-authored 768 x 512 Undercity and its 3 relays (GDD-D196, D197); was 943262689018392596. Before: Undercity pass B (2026-11-23): Undercity on its own stream, new massing (UndercityGen), the wave-1 street filter and the walkable-height lurk rule; was 10532219337885804231. Before: GDD-D179 (2026-11-23): mobs land at 70-90% health below Crackdown tier 3, wave 5 one drone and one tick fewer; was 3481030646784320526 */, Level3Pair = 13263822016147231322UL /* Re-recorded 2026-12-03 (sim tier, .NET 8; protocol 138), cause: GDD-D267 Netsight redesign (time-based Bandwidth from 50, no brace, vision and map drain, NetOut and Trace fields hashed); was 15797573579954393333 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 123), cause: GDD-D247 hazard trips and GDD-D248 drone orb falloff (Orb.Flown hashed); was 7970505152146049490 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 118), cause: the Undercity's crew hazards U1 to U6 (GDD-D206 slice C) armed and hashed in every Undercity raid; was 6826431434127094336 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 117), cause: GDD-D236, contracts removed (no contract fields hashed, no contract pay); was 2178022048262336727 */ /* Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 116), cause: GDD-D228, D229 the Uplink raid without waves (no roster at the drop, the Uplink director's stream, the boss stage at the hack, UplinkStage hashed); was 10054175757730445266 */   /* Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 114), cause: Undercity polish P1 step 2, the riot drone hover cap (RaidEnemies.hoverCap, HlTune.DroneHoverMax 12 m over the target's floor, drones fly off high roofs); was 8714935637649969681. Before: Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 111), cause: GDD-D215, no conditions and no twists for now: LevelPlan.For(5, 3) now carries Condition.None and Twist.None (the contract is unchanged), so the plan bytes in the hash and the condition's effect move; was 9590417888807440517. Before: Re-recorded 2026-11-29 (sim tier, .NET 8, not verified under Mono; protocol 110), cause: GDD-D209 S2, the Uplink raid without counted waves (the terminal lit at the drop with its trail, wave 1 as the drop's response, Crackdown's full table from the drop); was 2860370765388695279. Before: Re-recorded 2026-11-24 (simtest .NET 8, protocol 99), cause: Undercity combined set, protocol 99: undercity.json gains three walled lanes (S6b: x 140, x 40, x 120) and the sniper leap fix (RaidSniper, 1cd96ce5); was 8692117456962052493. Before: Re-recorded 2026-11-23 (simtest .NET 8, on main c9be609d, protocol 95), cause: S6's map rework (protocol 95: terraced slum, stacked composites, skybridge lifted, Deeper drop moved), the boss drop fit rule 6a914c40 (protocol 90) and 9d13049e (protocol 87), and the Foundry relay rules ba5f9878/5920c5ca/4217c909 where an Undercity raid meets them (relays from wave 1, relay spots); was 6239614628024383708. Before: Round 2/S2 re-record 2026-11-23 (simtest .NET 8, protocol 84), cause: S2 Undercity kit voxel re-bake plus the hand-authored 768 x 512 Undercity and its 3 relays (GDD-D196, D197); was 3913043291496424396 */ /* Level3Pair: Undercity pass B (2026-11-23): Undercity on its own stream, new massing (UndercityGen), the wave-1 street filter and the walkable-height lurk rule; was 4170030110566094548 */   /* GDD-D179 (2026-11-23): mobs land at 70-90% health below Crackdown tier 3, wave 5 one drone and one tick fewer; was 1532597532374057140 */;   // both re-recorded 2026-11-21 (batchmode, Mono), cause: GDD-D157 (1) CampBox 9 m and the walker CampSprintGap (main passes the old values); were 14203931574435625680 and 17443237743129639770. Before: both re-recorded 2026-11-21 for the exploit-audit round b96fa5d9 (batchmode, Mono; was 11113772017906017320 and 16822636909462510538). Level3Pair re-recorded 2026-11-19 (Editor, interactive, Mono): snipers take distinct perches, protocol 24; was 16522569864807829493. The other three runs did not move.
    // 2026-11-19 GDD-D145..D147 (were 9794719789494572145, 3512378407067517190);   // re-recorded 2026-11-18 (GDD-D138, see above); Level3Pair again for the wave-1 walker held to levels 1 and 2, then Level3Pair and the Elite run for the orb speed back to 10 (Level1Solo did not move)

        static ulong Play(Raid r, int ticks)
        {
            var pilots = new HlAutopilot[r.Mechs.Count];
            for (int i = 0; i < pilots.Length; i++) pilots[i] = new HlAutopilot(i);
            var inp = new PilotInput[pilots.Length];
            for (int t = 0; t < ticks; t++)
            {
                for (int i = 0; i < pilots.Length; i++) inp[i] = pilots[i].Next(r);
                r.Step(inp); r.Events.Clear();
            }
            return r.StateHash();
        }

        static Loadout Fit(params string[] ids)
        {
            var l = Loadout.Starter();
            foreach (var id in ids) l.Fitted[(int)Parts.Get(id).Slot] = id;
            return l;
        }

        [Test]
        public void Level1SoloRunKeepsItsStateHash()
        {
            Assert.AreEqual(Level1Solo, Play(new Raid(77, 1), 1800));
        }

        [Test]
        public void Level3PairWithLoadoutsKeepsItsStateHash()
        {
            var plan = LevelPlan.For(5, 3);
            var r = new Raid(5, 2, true, HlTune.Seed, HlTune.MechSpeed, new[] { Fit("shotgun", "buster"), Fit("treads", "slag") }, 3, plan);
            Assert.AreEqual(Level3Pair, Play(r, 1800));
        }

        [Test]
        public void Level1SoloWithAnEliteKeepsItsStateHash()
        {
            var r = new Raid(77, 1); r.Wave = 1; r.Spawn(2);
            Assert.AreEqual(Level1SoloWithElite, Play(r, 1800));
        }

        // GDD-D134 with GDD-D133's switch: a scripted pair (idle frames, no autopilot) on HardlightDeckJuggernautTests.Quick (waves 1 and 2 empty,
        // wave 3 the boss alone) through the deck Juggernaut's landing, the road smash, the ride and the street landing: 40 s.
        // Recorded by the verifier on Unity 6000.6.5f1 (Editor, Mono), 2026-11-18; re-recorded 2026-11-18 (Editor, -batchmode, Mono), cause: TDD-D36 DetMath replaces System.Math trig. No rule changed.
        // Re-recorded 2026-11-18 (Editor, -batchmode, Mono), cause: the Juggernaut dread kit (leap, wider quake, the burning wreck on the fallen span).
        // Re-recorded 2026-11-19 (Editor, interactive, Mono), cause: GDD-D147 (the Juggernaut's hurl, drone call and shorter windows) and the drone squad. Was 3597592639499430179.
        // re-recorded 2026-11-20 (Editor, interactive, Mono), cause: GDD-D147 Juggernaut chase 6.0 m/s and shoulder bash, GDD-D149 walker pack (new hashed fields), kr0: no backwards compatibility; was 13615304128177560264
        // Moved 2026-11-21, cause: GDD-D157 (1) CampBox 9 m (was 14): the pair camps in BossStage, so the drone, walker and Juggernaut waits change. Was 15139856708183160491.
        // Confirmed on Unity EditMode (batchmode, Mono) 2026-11-21.
        const ulong DeckJuggernaut = 12434124956000822997UL /* Re-recorded 2026-12-03 (sim tier, .NET 8; protocol 138), cause: GDD-D267 Netsight redesign (time-based Bandwidth from 50, no brace, vision and map drain, NetOut and Trace fields hashed); was 8178650789783862058 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 123), cause: GDD-D247 hazard trips and GDD-D248 drone orb falloff (Orb.Flown hashed); was 1673263454625865800 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 118), cause: the Undercity's crew hazards U1 to U6 (GDD-D206 slice C) armed and hashed in every Undercity raid; was 4888551023031481301 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 117), cause: GDD-D236, contracts removed (no contract fields hashed, no contract pay); was 591778417134100747 */ /* Re-recorded 2026-11-30 (sim tier, .NET 8; protocol 116), cause: the review fixes (FirstA1 back to 15 s); was 5993203843992667238 */ /* Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 116), cause: GDD-D228, D229 the Uplink raid without waves (no roster at the drop, the Uplink director's stream, the boss stage at the hack, UplinkStage hashed); was 10692126191950554344 */;   // Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 115), cause: GDD-D226 the op 1 Uplink ease (alert 1: trickle gate, 1 relay drone, response caps, send-home, enemy damage x0.75); was 8134703521013737589. Before: Re-recorded 2026-11-29 (sim tier, .NET 8, not verified under Mono; protocol 110), cause: GDD-D209 S2, the Uplink raid without counted waves (the terminal lit at the drop with its trail, wave 1 as the drop's response, Crackdown's full table from the drop); was 3553086757804639251; the run's first frame now carries the host's dev jump to wave 3 (HardlightDeckJuggernautTests.QuickFrame), since no wave clears bring it. Before: Re-recorded 2026-11-24 (sim tier, .NET 8, not verified under Mono: feedback/synthetic/qa/2026-11-24-golden-runtime-split.md; landed at protocol 100), cause: Undercity combined set: undercity.json gains three walled lanes (S6b: x 140, x 40, x 120) and the sniper leap fix (RaidSniper, 1cd96ce5); was 15542485179282082385. Before: Re-recorded 2026-11-23 (simtest .NET 8, on main c9be609d, protocol 95), cause: S6's map rework (protocol 95: terraced slum, stacked composites, skybridge lifted, Deeper drop moved), the boss drop fit rule 6a914c40 (protocol 90) and 9d13049e (protocol 87), and the Foundry relay rules ba5f9878/5920c5ca/4217c909 where an Undercity raid meets them (relays from wave 1, relay spots); was 11721399263592627114. Before: Re-recorded 2026-11-23 (simtest .NET 8, protocol 84), cause: S2 Undercity kit voxel re-bake plus the hand-authored 768 x 512 Undercity and its 3 relays (GDD-D196, D197); was 5787219529047859698. Before: Undercity pass B (2026-11-23): Undercity on its own stream, new massing (UndercityGen), the wave-1 street filter and the walkable-height lurk rule; was 15992428209828052360

        // The first Foundry golden: a Convoy pair (two autopilots, 30 s) on district seed 4242, the Foundry Belt with its structure (housing,
        // fillers, roof cover, the conveyor bridge), so a change to the Foundry grid, its chunks, nav or the Convoy rules shows here.
        // Recorded 2026-11-20 in the Editor (interactive, Mono), cause: Foundry kit slice 4a, the structure pass (kr0 on the Review Desk:
        // q-foundry-kit-housing, q-foundry-kit-roofs; no backwards compatibility), protocol 27.
        // Re-recorded 2026-11-20 (Editor batch, Mono), cause: the main merge 82838cdc (GDD-D152 no stand-up at a Convoy checkpoint, wave 4 held
        // groups and isWaveUnit, the walker pack fixes; that merge alone moved it to 2606482545644912863) and the Foundry kit slice 4a review round 2 (integer sight lines, housing off the sight lines and sliding to 12 m lots, H6 on the free part of a slot, H2 party walls, H3 to the map edge, tanks and gates 5 m, fillers 6 m off tenements, the spur fence, flues 24 m off perches); protocol 29. Was 3797487255622516903.
        // Re-recorded 2026-11-20 (Editor batch, Mono), cause: the main merge ab5d6677 (21437cc2 weak points and Crackdown Heat, 3daffc23 HlTune and
        // RaidPack, and main's earlier Sim changes) and Foundry kit slice 4a review round 3 (the cooling towers' south-west fence corner left open;
        // H6 roof cover plant only); protocol 30. Was 7720338533805960673.
        // Re-recorded 2026-11-21 (Editor batch, Mono, verifier), cause: the main merge of d73b6d24 (GDD-D156 a Convoy team wipe loses with no
        // resumes, D157 CampBox 9 m and the walker camp gap, D159 the pile bunker Perfect); no Foundry grid change; protocol 31. Was 4950323577481171842.
        // Re-recorded 2026-11-22 (Editor batch, Mono, implementer), cause: slice F2, the Foundry ground pass (wall trench cuts 1 m deep and
        // 1 m loading docks are voxels, Nav stands over a cut): seed 4242's grid, chunks and nav change; protocol 46. The other pins did not move.
        // Was 17607563775371302650. Earlier notes once inline here: re-recorded 2026-11-22 for the Convoy race, Slice A (GDD-D161), and for
        // GDD-D179 (2026-11-23: mobs land at 70-90% health below Crackdown tier 3, wave 5 one drone and one tick fewer), was 7094014502230376162;
        // the value 14639194604276031226 was the F2 record on top of both.
        // Re-recorded 2026-11-23 (Editor batch, Mono, implementer), cause: the F2 fix pass: docks keep to their wall's 12 m street chunk
        // (EX-1) and the shed and smelter take wall trenches again, so seed 4242's Foundry grid, chunks and nav change; protocol 46 (main at 45).
        // Was 14639194604276031226.
        // Re-recorded 2026-11-23 (Editor, Mono, implementer), cause: Convoy fun round 1 (GDD-D176 Proposed): the default MissionTune changed (duo truck x1.15, RaceCap 300,
        // stop add 115, dock add 150, marker add 60 duo, dock unload 80, contest 0.5) and the race hash gained the clamper's carry clock, the Away and Left masks and the fork split;
        // protocol 44; no other golden moved. Was 7094014502230376162 (the Convoy race, Slice A, GDD-D161).
        // Re-recorded 2026-11-23 (Editor, Mono, implementer), cause: 1b: Foundry Convoy level (GDD-D183), protocol 45 (no fork, checkpoint 2 and its garrison, the moved dock and ConvoyLevel voxels, the 1b clock). Was 3180273275273002120 (round 1). Level1Solo, Level1SoloWithElite, Level3Pair and DeckJuggernaut did not move.
        // Re-recorded 2026-11-23 (Editor, Mono, implementer) after merging main, cause: main's GDD-D179 (mobs at 70-90% health below Crackdown tier 3, a smaller wave 5; 17607563775371302650 on main) on top of Convoy fun rounds 1 and 1b; protocol 46. Was 4921760114151803777 on this branch.
        // Re-recorded 2026-11-23 (Editor, Mono, implementer), cause: GDD-D182: no bail-out (the pickup state left the race hash, the bail fields left MissionTune). Was 3259786944200775057.
        // Re-recorded 2026-11-23 (Editor, Mono, verifier) after merging main, cause: Convoy fun rounds 1, 1b, D182 on top of main's slice F2 ground pass (12396788138363969818 on main); protocol 50. Was 9296571128824675391 on this branch.
        // Re-recorded 2026-11-23 (Editor, Mono, verifier) after merging main again, cause: main's GDD-D189/D190 (no Bulwarks; Overclock) and GDD-D185 mission modifiers on top of the Convoy rounds; protocol 52. Was 16761079299944215050.
        // Re-recorded 2026-11-23 (Editor, Mono, implementer), cause: truck footprint (web feedback 308a8877: mechs and ground enemies pushed out of the truck's box, the hunted truck ranged to its side, the depot's E from the box, the clamp's hit centre 3 m up); protocol 54. Was 1573597487421769459.
        const ulong FoundryConvoyPair = 16593724895259406851UL /* Re-recorded 2026-12-03 (sim tier, .NET 8; protocol 138), cause: GDD-D267 Netsight redesign (time-based Bandwidth from 50, no brace, vision and map drain, NetOut and Trace fields hashed); was 6645741323815877715 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 117), cause: GDD-D236, contracts removed; was 18327634988556051399 */;   // re-recorded 2026-11-24 (sim tier, .NET 8, not verified under Mono: feedback/synthetic/qa/2026-11-24-golden-runtime-split.md; was 17404496104895944635), cause: the Foundry relay moves, afc8561e protocol 98 (the smelter-yard relay moves to 144,0,335: relay marks and their guard sites change on the Foundry Uplink; the grid does not) and e43c967e protocol 99 (the roof relay moves to a new Deck at 96,8,92, relay scrap-yard-deck 100,9,96; the catwalk pad removed). Before that: re-recorded 2026-11-23 (simtest .NET 8, on main c9be609d), cause: Convoy round 2: truck runners, lane snaps, clamp reach, H8 floor, spawn fit, resume reset, truck-end slide; protocol 93, plus the Foundry commits ba5f9878 (map: city-planner edits, hazards on the runners' paths, site 0's guard in hearing), 5920c5ca (protocol 88: relays on the HUD from wave 1, unbreakable relay spots, the gantry step) and 4217c909 (protocol 91: relay spots in District.RelaySpots, collapse restored near relays); was 13304653816893851094. Before: re-recorded 2026-11-23 (simtest .NET 8), cause: Round 2: runners, lane snaps, clamp reach, H8 floor, spawn fit; protocol 81 (recorded at protocol 84); was 3534142686261024894

        [Test]
        public void FoundryConvoyPairKeepsItsStateHash()
        {
            var r = new Raid(RaidSpec.Convoy(), 77, 2, true, 4242);
            ulong h = Play(r, 1800);
            if (FoundryConvoyPair == 0UL) Assert.Inconclusive("record in the Editor: FoundryConvoyPair = " + h + "UL");
            Assert.AreEqual(FoundryConvoyPair, h);
        }

        // GDD-D208 (S1 Liberation, 2026-11-29): a Liberation on the Undercity, autopiloted for 60 s, solo at alert 1 and a pair with loadouts at alert 3. Recorded on the sim
        // tier (.NET 8, not verified under Mono: feedback/synthetic/qa/2026-11-24-golden-runtime-split.md) at protocol 109. The plain Uplink goldens above did not move.
        const ulong LiberationSolo = 17546636313573137519UL /* Re-recorded 2026-12-03 (sim tier, .NET 8; protocol 138), cause: GDD-D267 Netsight redesign (time-based Bandwidth from 50, no brace, vision and map drain, NetOut and Trace fields hashed); was 4873501058776734749 */ /* Re-recorded 2026-12-02 (sim tier, .NET 8; protocol 129), cause: kr0 report 4f15e796, a Liberation's repair pods land 30 to 55 m from the zone centre (was 15 to 40); was 116924016231451197 */  /* Re-recorded 2026-12-02 (sim tier, .NET 8; protocol 128), cause: kr0's Liberation cameras, a broken State camera lands a Crackdown patrol; was 7360772996760036654 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 121), cause: GDD-D242 First Light waves 1 and 2 (Liberation rows, wave 1 at 12 s, 5 s breathers, wave 3 opens with its ticks); was 17319336456795428913 */  /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 118), cause: the Undercity's crew hazards U1 to U6 (GDD-D206 slice C) armed and hashed in every Undercity raid; was 1373676334940750036 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 117), cause: GDD-D236, contracts removed; was 16471415585027844126 */, LiberationPair = 11799296557790341153UL /* Re-recorded 2026-12-03 (sim tier, .NET 8; protocol 138), cause: GDD-D267 Netsight redesign (time-based Bandwidth from 50, no brace, vision and map drain, NetOut and Trace fields hashed); was 17648591972871459826 */ /* Re-recorded 2026-12-02 (sim tier, .NET 8; protocol 129), cause: kr0 report 4f15e796, a Liberation's repair pods land 30 to 55 m from the zone centre (was 15 to 40); was 3848326104885087605 */  /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 123), cause: GDD-D247 hazard trips and GDD-D248 drone orb falloff (Orb.Flown hashed); was 7394481103494674620 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 121), cause: GDD-D242 First Light waves 1 and 2 (Liberation rows, wave 1 at 12 s, 5 s breathers, wave 3 opens with its ticks); was 11448611167671140331 */  /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 118), cause: the Undercity's crew hazards U1 to U6 (GDD-D206 slice C) armed and hashed in every Undercity raid; was 11282880492746208922 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 117), cause: GDD-D236, contracts removed; was 11660496670973687362 */;   // Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 115), cause: GDD-D227 Liberation pacing (SegmentTime 20, ring 55 to 80 m); was 1510855553903358301, 7533087176553001609

        [Test]
        public void LiberationSoloKeepsItsStateHash()
        {
            ulong h = Play(new Raid(RaidSpec.Liberation(1), 77, 1), 3600);
            if (LiberationSolo == 0UL) Assert.Inconclusive("record: LiberationSolo = " + h + "UL");
            Assert.AreEqual(LiberationSolo, h);
        }

        [Test]
        public void LiberationPairKeepsItsStateHash()
        {
            var r = new Raid(RaidSpec.Liberation(3), 5, 2, true, HlTune.Seed, HlTune.MechSpeed, new[] { Fit("shotgun", "buster"), Fit("treads", "slag") });
            ulong h = Play(r, 3600);
            if (LiberationPair == 0UL) Assert.Inconclusive("record: LiberationPair = " + h + "UL");
            Assert.AreEqual(LiberationPair, h);
        }

        // GDD-D214 (S7 Liberation cameras, 2026-11-30): the solo Liberation above with one State camera broken mid-wave (dev break at 30 s, in wave 1),
        // autopiloted for 60 s. Recorded on the sim tier (.NET 8) at protocol 111 (landing as 112; the protocol is not hashed).
        const ulong LiberationCameras = 15692895437883197430UL /* Re-recorded 2026-12-03 (sim tier, .NET 8; protocol 138), cause: GDD-D267 Netsight redesign (time-based Bandwidth from 50, no brace, vision and map drain, NetOut and Trace fields hashed); was 5913848237723184521 */ /* Re-recorded 2026-12-02 (sim tier, .NET 8; protocol 129), cause: kr0 report 4f15e796, a Liberation's repair pods land 30 to 55 m from the zone centre (was 15 to 40); was 13688958469904208853 */  /* Re-recorded 2026-12-02 (sim tier, .NET 8; protocol 128), cause: kr0's Liberation cameras, a broken State camera lands a Crackdown patrol; was 13874485160318519981 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 121), cause: GDD-D242 First Light waves 1 and 2 (Liberation rows, wave 1 at 12 s, 5 s breathers, wave 3 opens with its ticks); was 11455933254907724816 */  /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 118), cause: the Undercity's crew hazards U1 to U6 (GDD-D206 slice C) armed and hashed in every Undercity raid; was 13838008734152569477 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 117), cause: GDD-D236, contracts removed; was 4003580730925814263 */;   // Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 115), cause: GDD-D227 Liberation pacing (SegmentTime 20, ring 55 to 80 m); was 16796405018157374956

        [Test]
        public void LiberationCamerasKeepsItsStateHash()
        {
            var r = new Raid(RaidSpec.Liberation(1), 77, 1);
            var pilot = new HlAutopilot(0); var inp = new PilotInput[1];
            for (int t = 0; t < 3600; t++)
            {
                if (t == 1800) { Assert.Greater(r.Wave, 0, "mid-wave"); Assert.AreEqual(0, r.LibNext); r.DevLibCamBreak(1); }
                inp[0] = pilot.Next(r); r.Step(inp); r.Events.Clear();
            }
            Assert.GreaterOrEqual(r.LibCamsBroken, 1);
            ulong h = r.StateHash();
            if (LiberationCameras == 0UL) Assert.Inconclusive("record: LiberationCameras = " + h + "UL");
            Assert.AreEqual(LiberationCameras, h);
        }

        // GDD-D213 (S6 First Light tutorial, 2026-11-30): First Light as the tutorial, solo, its five beats played by the scripted pilot (HardlightTutorialTests'
        // TutorialPilot: walk to the mark, a jet and a dash, the two drones shot, a Perfect pile on the walker as it walks in, the box held), then idle
        // to 120 s (wave 1 called 20 s after the box; 12 s since GDD-D242). Recorded on the sim tier (.NET 8) at protocol 113 (re-recorded after the review fix pass: the walker does not ram before the pass, the box moved out of the zone).
        const ulong TutorialSolo = 2804330729201539544UL /* Re-recorded 2026-12-07 (sim tier, .NET 8; protocol 146), cause: GDD-D280, JET AND DASH also wants an air dash (the TutorialPilot air dashes); was 5458474416016428291 */ /* Re-recorded 2026-12-07 (sim tier, .NET 8; protocol 144), cause: QA 2026-12-07 Q8, First Light patrol walker posts keep 60 m from pilots (FlTune.WalkerPilotClear); was 9370959539987280064 */ /* Re-recorded 2026-12-07 (sim tier, .NET 8; protocol 138 kept: training is solo only), cause: QA F2, the HEAVY training walker drops near a far pilot and stands 6 m off the mech; was 3035524580400061321 */ /* Re-recorded 2026-12-03 (sim tier, .NET 8; protocol 138), cause: GDD-D267 Netsight redesign (time-based Bandwidth from 50, no brace, vision and map drain, NetOut and Trace fields hashed); was 5905793206857493510 */ /* Re-recorded 2026-12-02 (sim tier, .NET 8; protocol 136), cause: kr0's Netsight look, First Light's Scout waits for Netsight (60 s fallback), cameras hidden until the hunt; was 14545000683704044854 */ /* Re-recorded 2026-12-02 (sim tier, .NET 8; protocol 133), cause: kr0 reports 6a714ddf and cc345912, First Light hunt gains patrol walkers, pods, snipers and a band-2 vault by camera 0 (the map gets a vault); was 5929662466536956761 */  /* Re-recorded 2026-12-02 (sim tier, .NET 8; protocol 132), cause: GDD-D256, First Light builds its own walled slum map (firstlight.json, 306 x 234); was 2885654779353610391 */  /* Re-recorded 2026-12-02 (sim tier, .NET 8; protocol 130), cause: kr0's First Light mission (hunt of six cameras and four patrol drones before the waves, the zone moved to the drop side); was 1161165051663062954 */  /* Re-recorded 2026-12-02 (sim tier, .NET 8; protocol 129), cause: kr0 report 4f15e796, a Liberation's repair pods land 30 to 55 m from the zone centre (was 15 to 40); was 7805260589277616042 */  /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 125), cause: kr0 desk mark on GDD-D251, only the First Light mission is three waves with its mobs at 75 percent health and the Elite at full strength (RaidSpec.FirstLight, hashed); was 2040555253688817700 */  /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 124), cause: kr0 report 879b0221, Liberation mobs at 75 percent health and waves 3 to 5 at 75 percent of their mobs (HlTune.LibHpMul, LibCount); was 13821362209531352255 */  /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 123), cause: GDD-D247 hazard trips and GDD-D248 drone orb falloff (Orb.Flown hashed); was 3720782577163820779 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 121), cause: GDD-D242 First Light waves 1 and 2 (Liberation rows, wave 1 at 12 s, 5 s breathers, wave 3 opens with its ticks); was 3426629483614882928 */  /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 118), cause: the Undercity's crew hazards U1 to U6 (GDD-D206 slice C) armed and hashed in every Undercity raid; was 10675003096286933349 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 117), cause: GDD-D236, contracts removed; was 16069444428874599779 */;   // Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 115), cause: GDD-D227 Liberation pacing (SegmentTime 20, ring 55 to 80 m); was 17958120264563002265

        [Test]
        public void TutorialSoloKeepsItsStateHash()
        {
            var r = new Raid(RaidSpec.FirstLightTraining(1), 77, 1);
            var pilot = new TutorialPilot(); var inp = new PilotInput[1];
            for (int t = 0; t < 7200 && r.State == RaidState.Playing; t++) { inp[0] = pilot.Next(r); r.Step(inp); r.Events.Clear(); }
            Assert.IsTrue(r.TutFinished, "the beats ended");
            Assert.IsFalse(r.TutSkipped);
            ulong h = r.StateHash();
            if (TutorialSolo == 0UL) Assert.Inconclusive("record: TutorialSolo = " + h + "UL");
            Assert.AreEqual(TutorialSolo, h);
        }

        [Test]
        public void DeckJuggernautPairKeepsItsStateHash()
        {
            var r = new Raid(HlTune.Seed, 2, true, HlTune.Seed, null, null, 1, null, HardlightDeckJuggernautTests.Quick);
            bool smashed = false;
            for (int t = 0; t < 40 * BossStage.Hz; t++)
            {
                r.Step(HardlightDeckJuggernautTests.QuickFrame(r));   // GDD-D209: the first frame's dev jump to wave 3 (no wave clears now)
                foreach (var e in r.Events) if (e.Type == HlEv.DeckSmash) smashed = true;
                r.Events.Clear();
            }
            Assert.IsTrue(smashed, "the run covers the road smash");
            ulong h = r.StateHash();
            if (DeckJuggernaut == 0UL) Assert.Inconclusive("record on Unity: DeckJuggernaut = " + h + "UL");
            Assert.AreEqual(DeckJuggernaut, h);
        }
    }
}
