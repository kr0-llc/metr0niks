# Game feel: Hardlight M2, the loop (plan)

2026-11-02 · game-feel · `plan` mode · basis: on paper (no capture, play log or sweep for M2 yet)

## Verdict: concerns

The loop's shape is right and quick: title to raid in 2 clicks, death to the next drop in 3, a report under 6 s you can skip. That meets kr0's "start the game, see the garage, play". Three things will flatten it if they're built as written:

1. **The economy is spent too soon (GF-1).** One level-1 extract (about 166 scrap) buys any part, the Cold-fusion cell included. The first climb pays about 1,400 against 910 of sinks, so the shop is empty during level 4. The Player moment, where slag plating is "finally affordable", can't happen.
2. **Difficulty is lopsided (GF-2).** Levels double drones, which are now easy to dodge (N3), while healing stays flat at about 39% a wave and becomes random. On paper, level 1 is a walk and level 5 is a wall of orbs.
3. **The new weapons have no feel (GF-3, GF-4).** The shotgun and bunker-buster have no sounds or effects planned. The bunker-buster drops a pillar on any grade, so the timing hit stops mattering for demolition.

None of this blocks the plan; each is a number or a line in the plan. Rubric (plan as written): readable 1 · responsive 2 · satisfying 1 · on-theme 2 · fair 1.

## Answers to the brief

- **Title to raid:** 2 clicks, with first contact at 2.4 s (M1). Good. The first garage visit must not read as a locked shop (GF-11).
- **Garage tradeoffs:** most parts trade well. Slag plating gives 160 armour at 5.5 m/s; the composite frame gives 85 armour at 9.2 m/s. The bars show only up or down, not better or worse. Cold-fusion beats Mk2 outright (GF-5).
- **Reward cadence, levels 1 to 5:** too rich and too even. See the curve in GF-1. Add a PriceScale and an "affordable now" mark.
- **Pods:** they replace the guaranteed heal with about 39% on average, and 22% of waves bring no repair. There is no maximum distance and no sight rule (GF-2, GF-8).
- **Contract and condition:** a contract pays 15, a tenth of a raid. Reinforced loses its upside and breaks the one-Perfect pillar (GF-9).
- **Extract or Overtime:** the gamble is good, but the prompt hides that the climb is the stake. Pods in Overtime are not stated (GF-6).
- **Report:** fine (under 6 s, skippable, per wave). Add "affordable now" and "climb lost: level N to 1".
- **Death to level 1:** fair as a rule, but stale on one district with a maxed mech. Make the reset level a knob for kr0 (GF-7) and vary levels (GF-10).

## Findings

### High
- **GF-1 One level-1 extract buys anything; one climb empties the shop.** Level 1 pays about 151 in cubes plus 15 for the contract (`HlTune.cs:79,82`). Cumulative scrap: 166, 383, 657, 994, 1,400 against 910 of sinks. Try PriceScale 1.75 to 2. The target: a Common after extract 1, a Rare after 2 or 3, the Epic near level 4.
- **GF-2 Levels scale easy drones while heals go flat.**

  | Level 5 against level 1 | Factor |
  | --- | --- |
  | Enemy health to clear | 2.8x |
  | Wave-4 orbs per second | 2.0x (5.5 a second) |
  | Orb damage | 1.6x |
  | Mech damage, fully kitted | only 1.44x |

  Grow walkers and Elites faster than drones, cap drones per wave, and give more pods from level 3. Grade it by autopilot extract rate per level: about 90% at level 1, falling to 40 to 60% at level 5, with level 5 under 7 min.
- **GF-3 No feel for the shotgun or the bunker-buster.** The juicer's list (`BOARD.md:221`) leaves them out, and the mech keeps the minigun model (`:213`), so a 90-scrap cannon would sound like the old gun. Give each weapon its own row in the feedback map, and swap the barrel silhouette.

### Medium
- **GF-4 The bunker-buster's 200 structural in a 6 m blast beats a 150 pillar on a Miss,** and it can reach both pillars of a pair. Scale it by grade: 200, 100 and 50. The shotgun's 50 m outranges the drones' 40.6 m hold, at 60 dps against the minigun's 44. Cut it to about 30 m or widen the spread.
- **GF-5 The garage bars should show better or worse, not up or down.** The magnet moves only weight. Cold-fusion (power 120, heat -12) makes Mk2 a dead tile. Swap Mk2 for Mk3, or nerf Cold-fusion.
- **GF-6 The Choose prompt should show the stake and the wave.** For example: "Keep 152, level 4 to 5" against "Risk: about +75, lose 152 and drop to level 1", plus what Overtime brings (6 drones, 3 walkers). Overtime drops pods like any wave. Drop R for Extract, since M1 players learned R as Restart.
- **GF-7 (kr0) A death on level 4 means about 12 min of the same district again with a maxed mech.** Add a `DeathResetLevel` knob, default 1, so kr0 can playtest "level - 1". The death report should say "Climb lost: 4 to 1".
- **GF-8 Pods need a reachable spot.** Land them 25 to 55 m along the nav path, in sight, in the current band, with an edge arrow and countdown when off screen. Log the stolen share; target 15 to 35%.
- **GF-9 Reinforced:** pillars x1.15 only, and bring back double collapse scrap. Give Heat wave an upside. Raise contract pay to 30 to 40, or about 20% of a raid. Toast each contract step.
- **GF-10 Levels differ only in numbers.** Add a per-level twist from the climb seed (insertion band, wave-5 band, an Elite in wave 4), shown on the garage's next-level card.

### Low
- **GF-11 The first garage at 0 scrap:** focus Drop in and show one hint line. Add a criterion: launch to the first enemy in view in under 30 s and 2 clicks. Wear and repair (about 4 scrap) are near invisible; don't count them as a sink.

## What M2 must change before the build (for the architect)

1. Add PriceScale and an "affordable now" mark (GF-1). Rewrite the Player moment to fit the new prices.
2. Change the level curve by role, add pods by level and pods in Overtime, and grade by autopilot extract rate per level (GF-2, GF-6).
3. Add juicer rows for the shotgun and bunker-buster, with weapon silhouettes (GF-3). Make bunker-buster structural depend on grade (GF-4).
4. Show the stake in the Choose prompt and on the death report (GF-6, GF-7). Add a pod range and sight rule (GF-8).

## Not checked
The feel itself (no captures yet), the scrap pickup rate, drones going for pods, music, pause flow, and Siege treads on the climb route. Save and farming are exploit-hunter's; the M1 N2 gap is for M1 build mode.
