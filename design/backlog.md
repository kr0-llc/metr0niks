# Metr0niks design backlog

Updated Nov 15, 2026 · @kr0

Content that was designed (most of it accepted by kr0) but is not in the game yet. When Hardlight became the game on 2026-11-15, the [GDD](gdd.md) was rewritten to describe only what plays today; these designs moved here so nothing is lost. The full rules text for each is in the last general-rules GDD, [archive/gdd-2026-11-15.md](../archive/gdd-2026-11-15.md), under the section named in each row. Building one moves it back into the GDD (and its numbers are re-checked against the build). Ideas kr0 has not adopted stay in [proposals](proposals.md).

Note: the archived GDD is written in design units; the build scales lengths by about 4 to 6 and speeds by 1.82 (see the [Hardlight spec](prototypes/hardlight.md), Scale and units).

## Bosses and enemies

| Item | Designed rule, in short | Archive section |
| --- | --- | --- |
| The Warden | Level 5's finale: a four-legged command walker carrying three rooftop snipers on platforms (half damage while any rider is up), a barrage every 8 s, tick packs and a stomp below half health, four breakable legs that bring it down as a collapse. 1,000 health, 60 cubes. Until built, the Juggernaut holds level 5. **In progress (2026-11-17):** being built as the Uplink boss behind a switch, adapted to game metres ([GDD-D133](../decisions/gdd-decisions.md), Proposed; plan on `BOARD.md`) | Enemies and AI (The Warden) |
| Rooftop sniper boss | One sniper hopping between the perches you have left standing; wave 3 boss on levels 3 and 4 | Enemies and AI (Bosses) |
| Sniper pair | Two snipers, two thirds health each, never within 8 m of each other, firing in turn | Enemies and AI (Bosses) |
| Wave-3 boss slot | A boss in wave 3 from level 3 (drawn per level), instead of the Elite. **In progress (2026-11-17):** the Juggernaut on the overpass in wave 3 at every level, with the Warden switch ([GDD-D134](../decisions/gdd-decisions.md), Proposed) | Raid rules (Waves) |
| Wrecker | Keeps its distance and plants charges on the pillars nearest a mech; the blast can start a collapse. Answered by Breach charges | Enemies and AI (Wrecker) |
| Tick drone blast on death | A shot-down tick explodes where it is (10 damage within 1.5 m, to mechs and enemies) and chains when knocked into other enemies. The build's ticks latch and detonate instead | Enemies and AI (Tick drone) |

## Parts

| Part | Designed rule, in short | Archive section |
| --- | --- | --- |
| Arc caster (Arm-R) | A chain-lightning bolt that jumps to 2 more enemies; built for tick packs | Parts list |
| Redline vent (Shoulder) | Q: 5 s when heat can pass 100 up to 130 at the cost of armour; usable during a lockout | Combat (Heat, Redline) |
| Seismic hammer (Arm-L) | ATB ground slam round the mech; a Perfect topples stacks and shakes snipers off perches | Parts list |
| Breach charges (Shoulder) | Throw up to 2 sticky charges, detonate together; bring pillars down | Parts list |
| Overdrive core (Core) | Below 35% armour: power +30 and faster heat drain | Parts list |
| Grav-skids (Legs) | Hover drive with two dash charges and wider slides | Parts list |

## Pods, call-ins and Netsight

| Item | Designed rule, in short | Archive section |
| --- | --- | --- |
| Scrap cache pod | 8 cubes burst out; an enemy that takes it carries the cache | Garage and drop pods |
| Strike beacon pod | Four shells in a line toward the cursor; aimed at mechs if an enemy takes it | Garage and drop pods |
| Call-in supplies | Buy up to 2 pods in the garage, call them in with 1 or 2 during a raid | Economy (Call-ins) |
| Netsight Mk III effects | Mk III also strengthens each ability: Blackout 30 m, Decoy 12 s, Supply lands faster, Trace 12 s. The build's upgrades only cut cost | Netsight (Upgrades) |
| Elite pod drop | An Elite drops a Field repair or Overclock pod where it dies | Enemies and AI (Elite) |

## Contracts and sector conditions

| Item | Designed rule, in short |
| --- | --- |
| Contracts | Crush (3 kills with one collapse), Eviction (knock the sniper off its perch twice), Clean sweep (take every pod, at least 5), Untouchable (clear wave 3 losing under 20% armour), Close shave (extract under 15% armour), Blitz (waves 1 and 2 within 75 s), Repo man (kill 2 enemies that took a pod). A visible "failed" state on the pause screen |
| Sector conditions | Brittle city, Loose pillars, Cold front, Night, Pod rain, Sniper's nest |

All under Raid rules (Contracts, Sector conditions) in the archive.

## City and world

| Item | Designed rule, in short | Archive section |
| --- | --- | --- |
| Hazard props | Water tower, container stacks, gantry crane, slag vat, billboard: supports that fall as collapses with their own effects (slag pools burn and heat) | Destruction and environment |
| Generator marks | Turrets, cameras, patrols and vaults are marked by the district generator but nothing uses them yet | (build only) |
| Demolition raid | Bring down a marked State tower before 4 minutes run out; double collapse scrap. Folded into Strike (2026-11-16: the charge brings the structure down); can return as its own raid type | Campaign spec (design/plans) |
| Hold raid | Defend a liberated uplink node through four waves of counterattack (endgame) | Campaign spec (design/plans) |

## Players and interface

| Item | Designed rule, in short |
| --- | --- |
| Three and four pilots | Colours are designed (pilot 3 all pink, pilot 4 all cyan); the room holds 2 today |
| Saving to disk | The climb is carried by the resume code; a local save file written on every extract, death and purchase is designed |
| Match stats in full | About 15 stats per pilot per wave and a per-wave chart in the raid report (kills by source, damage taken by source, pods stolen, Bandwidth spent, and so on) |
| Music | The Warden's own theme, rising a step each time a leg breaks |
| Settings | Reduced effects (built: F8 in the raid), remappable keys (the key map, saved bindings and arrow keys are built; a Keys row in Settings and prompts that name the bound key are not) |
