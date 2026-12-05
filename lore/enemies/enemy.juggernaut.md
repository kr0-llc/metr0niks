---
id: enemy.juggernaut
type: enemy
name: Juggernaut
aliases: [the Juggernaut]
status: canon
summary: "A State boss walker far bigger than Krew mechs: two equal heavy arms, a weak point on the skull on its back, a shield block that can ricochet bullets; lands in the extraction zone."
relations:
  - { rel: serves, id: faction.government }
  - { rel: related_to, id: enemy.police-walker }
rules: [GDD-D71, GDD-D268, design/gdd.md#enemies-and-ai]
source: "kr0, 2026-12-05, GDD-D268 (no bigger arm, keep the skull, the weak point on it); kr0, 2026-11-13, Review Desk fact marks (sub-20261113030445-581: block shield, numbers, landing spot, factories); kr0, 2026-11-12, Review Desk lore-enemy-juggernaut (change: boss, scale, weak points, block mode, gait); lore-writer, 2026-11-11, 2026-11-11-workstream-i (round 2 pick lore_entry.juggernaut.9 by the critic; size, slam fist and chest core from the plan's workstream I; the name is the GDD's)"
updated: 2026-12-05
---

## Facts

- One of the Bosses (kr0, 2026-11-12). A boss walker of the State: 450 health, armored like a walker, 1.8 m/s (GDD Enemies and AI).
- Much bigger than the Krew's mechs; One-Punch-Man energy (kr0, 2026-11-12). The earlier 16 m figure comes from the master plan (workstream I), not from canon or any art spec; no number is fixed here.
- Its weak point shows on the skull on its upper back (kr0, 2026-12-05, GDD-D268; was the chest, kr0 2026-11-12). The red light in its chest, in the State's red lights on dark gunmetal (LORE-D1), stays as a look.
- Two equal heavy arms with claws; no bigger super-arm (kr0, 2026-12-05, GDD-D268; was one huge super-arm, kr0 2026-11-12). In block mode its arms make a shield and block bullets (the shield, kr0, 2026-11-13). It enters block mode every so often; the starting numbers are in GDD-D105 (accepted 2026-11-13).
- In block mode it can use a special ability that gives the block a ricochet: bullets bounce back and do damage minus a reduction (kr0, 2026-11-12). The reduction is tunable (kr0, 2026-11-13); the starting value is in GDD-D105 (accepted 2026-11-13).
- Gait inspired by gorilla movement, heavy forearms, like One Punch Man (kr0, 2026-11-12). It still fights with slam fists.
- Gait: a gorilla lope on its legs and knuckles (kr0, 2026-11-13, decision card; the tucked small left arm went with the super-arm, GDD-D268). Look: the cyborg human underneath, a round bald deadpan head (kr0, 2026-11-13, Review Desk mark on ASSET-045 and ASSET-046).
- Wave boss: it lands like a walker (GDD Boss placement) when the crew activates the uplink node (`place.extraction-point`, GDD-D101). It never lands on top of the node: it drops inside the extraction zone, a little away from the pilots (kr0, 2026-11-13); the spot is in GDD-D105 (accepted 2026-11-13).
- Plowing through buildings (the charge in the GDD) is postponed: destruction is not built (kr0, 2026-11-12).
- The State builds Juggernauts in its factories (kr0, 2026-11-13).

## Open questions

- Block frequency, ricochet damage reduction, and how long block mode lasts: kr0 asked for reasonable starting numbers to sweep later (2026-11-13); they are rules, so they live in GDD-D105 (accepted 2026-11-13), not here.
- How the chest weak points and the block interact in the rules; GDD-D105 (accepted 2026-11-13) suggests the shield covers the chest core while blocking and the core opens for a moment when the block drops.
- Its sheet: concept, turnaround and animation key poses are canon (ASSET-045, 046, 047, kr0 2026-11-13); the animatable 3D model is still to come (board item H2, not lore).
- Which factories build it, and what it is called inside security.
