# Monsters harder (GDD-D138) review, 2026-11-18

Verdict: pass-with-fixes. Read cold; no Editor run, no code edits.

Numbers match the plan and row D138 (walker walk 1.3 as backed off; drone 1.7 s / 12 m/s / grace 4 / burst from L3; walker cooldown 1.1, Elite x1.4 and x0.5 cooldown; tick 4.0 / 10; sniper 3.2 s from L3; Bulwark 1.4; waves 1-2). Tells unchanged (DroneWindUp 0.45, WalkerTell 0.5, SniperLockAt 0.5, bash tell). Warden/Juggernaut/RaidWarden rider cadence untouched (RaidWarden.cs:541 keeps SniperEvery).

Determinism: Enemy.Burst hashed only when set (Raid.cs:1017), no System.Random, no float trig added. Rng.Float still consumed on every shot, so the stream is stable.

Items
1. HIGH, HlBuild.cs:14 (Hardlight/Net): the sim and the state hash changed (new wave table, new fire cadence, Burst term) and Protocol is still 14. Crackdown (14) and dread (13) bumped for the same kind of change. Bump to 15 and add the cause to the comment, or a pre-D138 peer joins and desyncs.
2. MED, design/gdd.md:51-57: the Waves table still says wave 1 = 3 drones/0 walkers and wave 2 = 3 drones. D138 changes both (3+1, 4+1). It is Proposed, so update at acceptance or note it on BOARD; hardlight.md already has the line.
3. LOW, RaidEnemies.cs:210 vs row D138: row says the second orb comes "0.6 s after the first", but Cd = 0.6 then a fresh 0.45 s wind-up, so the second orb is about 1.05 s after the first (tell kept, which is fine). Fix the row wording or the gap constant.
4. LOW, RaidEnemies.cs:210: Burst stays 1 if the drone loses sight mid-burst (Cd is spent but Wind never restarts), so its next orb is a fast single and the one after is a double. Harmless; reset Burst when sight is lost, or accept.
5. LOW, tuning note "Read against the targets": L5 is spikier early (ace dies in wave 1 at 16 s on seed 6; kiter 25-30 s vs 51-117). Implementer flagged it with the next knob (cap wave-1 walker to levels 1-2). Game-feel gate should rule on it; I would not ship L5 unchecked.

Tests: not weakened. Re-pins (Level1Solo, Level3Pair, Level1SoloWithElite, ScriptedWave5) are justified in the comments and the implementer's note (old numbers reproduced old pins on main 1a6a3494). Edits to SimTests (walker held in Recover so the span crush is still tested; totals array), EnemyTests (wave-1 now asserts 3 drones + 1 walker; blast 10), ReviewTests (27.5 -> WalkerDmg*1.4), StrikeTests (reads the table with the same ceil rule), SniperLockTests (Breather held so the lock test is still 40 s of one sniper) keep their assertions. Two soft spots: ItemTests vent test doubled from 40 s to 80 s (needs justification that it is not hiding a vent trigger regression, HardlightItemTests.cs:621), and the Tandem scan moved seed 57 -> 92 (HardlightCoopReplayTests.cs:13); the note shows seed 57 was already broken by DetMath, so acceptable, but kr0 should know the scenario now ends at tick 16151.
