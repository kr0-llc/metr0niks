# Style loop run: codex

- **Brief:** Codex entry: the Ministry Core district and why the Krew goes there
- **Backend:** api; generator cold (given only the brief)
- **Limits:** pass at overall ≥ 90 with every rule ≥ 7; at most 4 refine rounds; stop if two rounds gain < 2
- **Result:** PASS at round 1: Overall 96.7 ≥ 90 and every rule ≥ 7.

## Score by round

| Round | Overall | Pass | Reason |
| --- | --- | --- | --- |
| 0 | 72.1 | no | Overall 72.1 < 90; below 7: SG-02 (6), SG-03 (2), SG-09 (0), SG-10 (4), SG-11 (3), SG-14 (5), SG-17 (1), SG-18 (4). |
| 1 | 96.7 | yes | Overall 96.7 ≥ 90 and every rule ≥ 7. |

## Round 0 (generator draft)

```text
**CODEX // DISTRICT FILE 01**
**MINISTRY CORE**
*Threat Level: Severe | Status: Officially Nonexistent*

---

Every city has a heart. Ours is a vault with a pulse.

Ministry Core sits at the center of the Sprawl: forty blocks of black glass, brutalist spires, and sealed archways. The Ministry of Civic Harmony built it to administer everything. Permits, debts, names, bodies, all filed and cross-referenced. Then the Blackout Quarter happened, the Ministry "restructured," and the district went quiet.

It's not empty. It's *listening.*

Automated Wardens still walk the plazas on forty-year-old patrol loops, bolted to chassis nobody's allowed to build anymore. Sentry grids wake when you cross a threshold and sleep when you stop breathing. The elevators run. Nobody knows who calls them.

**WHY THE KREW GOES THERE**

Because everything worth stealing is behind a Ministry door.

- **Legacy Chassis.** Pre-Blackout mech frames, sealed in the Armory Annex. They're lighter and meaner than anything the street foundries can print, and they still carry original Governor cores. Cracked, those cores are worth more than your whole crew's scrap haul.

- **The Ledger Vaults.** Every debt in the Sprawl is recorded here. Wipe a name and a family walks free. Edit one and a rival owes you everything. The Krew calls it *rewriting the weather.*

- **Ministry Writs.** Signed, stamped, and still binding. A single writ can open a checkpoint, a warehouse, or a corporate board member's front door.

- **Leverage.** Whatever the city's power brokers buried, it's buried in here. The Krew doesn't always know what it's looking for. It only knows who'd pay to keep it hidden.

**THE RULES**

1. Don't run. Wardens read panic as intent.
2. Don't trust the lights. If a corridor is lit, someone wants you in it.
3. Don't take the elevator.
4. If a terminal says your name, leave the room.

*"The Core doesn't kill you for trespassing. It kills you for being unfiled."*
— Vex, Krew scavenger, last seen entering Sublevel 9
```

**Overall 72.1/100.** Overall 72.1 < 90; below 7: SG-02 (6), SG-03 (2), SG-09 (0), SG-10 (4), SG-11 (3), SG-14 (5), SG-17 (1), SG-18 (4).

| Rule | Score | Reason | Source |
| --- | --- | --- | --- |
| SG-01 Metr0niks and kr0 with a zero | 10 | No violations found by the code check. | CLAUDE.md Brand; lore/style.md |
| SG-02 Krew is the faction, team is the pilots | 6 | "crew": "crew" is retired: the faction is the Krew, the pilots are the team | [GDD-D151](../../../../archive/gdd-decisions-2026-11-22.md) (6) |
| SG-03 Player words (mission, alert, garage, extract, mech, pilot, The State) | 2 | "chassis": say frame; "Chassis": say frame | [GDD-D151](../../../../archive/gdd-decisions-2026-11-22.md); GDD Glossary; [LORE-D7](../../../../decisions/lore-decisions.md) |
| SG-04 Uplink, UPLINK TAKEN, KREW-HELD; Upl1nk only in comms | 10 | No violations found by the code check. | [LORE-D8](../../../../decisions/lore-decisions.md); [GDD-D151](../../../../archive/gdd-decisions-2026-11-22.md) (5) |
| SG-05 Name the Juggernaut, never "boss" | 10 | No violations found by the code check. | GDD Interface (Boss); terminology audit |
| SG-06 The four districts; Night Bazaar is a stop | 10 | No violations found by the code check. | [GDD-D172](../../../../decisions/gdd-decisions.md); [LORE-D13](../../../../decisions/lore-decisions.md) |
| SG-07 No real brands, people or cities | 10 | No violations found by the code check. | lore/style.md; art bible Never |
| SG-08 Banned words, gore | 10 | No violations found by the code check. | lore/style.md Banned; GDD Art direction Never |
| SG-09 Length by kind | 0 | 328 words; a codex is at most 150 (178 over). | lore/style.md Lengths |
| SG-10 Voice: plain, clipped, show through things | 4 | The voice is theatrical and not dry or plain: slogan lines, an ominous rules list, and a fantasy-horror tone ('It's listening') where the guide wants specific, thing-led codex prose. A few concrete details (elevators that run, patrol loops) do work. [quote: "Every city has a heart. Ours is a vault with a pulse."] | lore/style.md Voice |
| SG-11 The cast speaks in its lane | 3 | It invents a named character, Vex, with no lore entry. None of Dao, Dz33 or Spooky J appears, though Dao's missions and cargo would be the natural voice for why the Krew goes there. [quote: "— Vex, Krew scavenger, last seen entering Sublevel 9"] | GDD World and story; GDD Audio |
| SG-12 Colour ownership (Krew pink/cyan, State red on gunmetal, sodium = lamps) | 10 | Code: No violations found by the code check. | GDD Art direction; art bible Palette; [LORE-D1](../../../../decisions/lore-decisions.md) |
| SG-14 Shape language and 8 m scale | 5 | It never describes the State's issued, symmetric, hard-angled units, and it calls the Wardens 'automated' with no look. It also implies Krew-style mechs are printed by foundries, which cuts against hand-made, bolt-on, loved machines. [quote: "lighter and meaner than anything the street foundries can print"] | GDD Art direction; art bible; [LORE-D2](../../../../decisions/lore-decisions.md) |
| SG-15 Signs: real English/Chinese shop words, no words generated into images | 10 | Code: No violations found by the code check. | Undercity plan (kr0 2026-11-22, ASSET-101); art bible Text in images |
| SG-16 Netsight and its powers | 10 | Code: No violations found by the code check. | GDD Netsight; Glossary |
| SG-17 The Krew's goal per district; scrap; no revive | 1 | The Krew's Ministry Core goal is to destroy the broadcast antennae and broadcast liberation. The draft gives looting, debt-wiping, writs and blackmail instead, and says cores are worth more than scrap, which contradicts scrap as the Krew's only wealth. The district is also 'black glass' and not brutalist. [quote: "Because everything worth stealing is behind a Ministry door."] | [GDD-D172](../../../../decisions/gdd-decisions.md); [LORE-D13](../../../../decisions/lore-decisions.md); [LORE-D9](../../../../decisions/lore-decisions.md) |
| SG-18 Specific to Metr0niks | 4 | Code: Game nouns found: ministry core, blackout, krew, scrap. Model: It touches Krew, scrap and the district name, but no Uplink, Juggernaut, Netsight, cast member or State. 'Sprawl', 'Governor cores', 'Ledger Vaults' and a corporate-secrets heist would fit any generic cyberpunk game unchanged. The code's 'blackout' hit is just the invented Blackout Quarter. [quote: "Every debt in the Sprawl is recorded here."] | assignment brief |

## Round 1 (refined draft)

```text
**CODEX: MINISTRY CORE**

Third district on the Krew's campaign, after the Foundry Belt. It is brutalist: poured concrete slabs, slit windows, stairwells that end in walls.

The State's broadcast antennae stand on every roof. They push procedure into every screen in the city: ration notices, curfew tones, a voice saying all is in order.

State units hold the plazas. They are identical and symmetric, gunmetal with hazard bands, rows of small red eyes, red lasers.

The Krew goes for the antennae. Tear them down and the Krew's own signal broadcasts liberation in their place.

Dz33 runs Netsight in the pilot's ear and marks heat signatures. Dao pays in scrap for every slab brought down. Hack the Uplink and the Juggernaut lands. Spooky J watches the heat and the zone.

Hold the zone. Extract with the scrap.
```

**Overall 96.7/100.** Overall 96.7 ≥ 90 and every rule ≥ 7.

| Rule | Score | Reason | Source |
| --- | --- | --- | --- |
| SG-01 Metr0niks and kr0 with a zero | 10 | No violations found by the code check. | CLAUDE.md Brand; lore/style.md |
| SG-02 Krew is the faction, team is the pilots | 10 | No violations found by the code check. | [GDD-D151](../../../../archive/gdd-decisions-2026-11-22.md) (6) |
| SG-03 Player words (mission, alert, garage, extract, mech, pilot, The State) | 10 | No violations found by the code check. | [GDD-D151](../../../../archive/gdd-decisions-2026-11-22.md); GDD Glossary; [LORE-D7](../../../../decisions/lore-decisions.md) |
| SG-04 Uplink, UPLINK TAKEN, KREW-HELD; Upl1nk only in comms | 10 | No violations found by the code check. | [LORE-D8](../../../../decisions/lore-decisions.md); [GDD-D151](../../../../archive/gdd-decisions-2026-11-22.md) (5) |
| SG-05 Name the Juggernaut, never "boss" | 10 | No violations found by the code check. | GDD Interface (Boss); terminology audit |
| SG-06 The four districts; Night Bazaar is a stop | 10 | No violations found by the code check. | [GDD-D172](../../../../decisions/gdd-decisions.md); [LORE-D13](../../../../decisions/lore-decisions.md) |
| SG-07 No real brands, people or cities | 10 | No violations found by the code check. | lore/style.md; art bible Never |
| SG-08 Banned words, gore | 10 | No violations found by the code check. | lore/style.md Banned; GDD Art direction Never |
| SG-09 Length by kind | 10 | 136 words, within the codex cap of 150. | lore/style.md Lengths |
| SG-10 Voice: plain, clipped, show through things | 7 | The opening is dry and concrete (slit windows, stairwells that end in walls, curfew tones, a voice saying all is in order). The cast paragraph reads as a feature list, and the closing imperatives sound like a mission brief rather than a codex entry. [quote: "Hold the zone. Extract with the scrap."] | lore/style.md Voice |
| SG-11 The cast speaks in its lane | 9 | Dz33 runs Netsight and heat marking, Dao handles the scrap pay, and Spooky J watches the heat and the zone. All three stay in their lanes, and no new characters appear. The Juggernaut line is not attributed to anyone, which is fine. | GDD World and story; GDD Audio |
| SG-12 Colour ownership (Krew pink/cyan, State red on gunmetal, sodium = lamps) | 10 | Code: No violations found by the code check. Model: State units are gunmetal with hazard bands, small red eyes and red lasers, which is correct. No pink or cyan is put on the State, and no red on the Krew. | GDD Art direction; art bible Palette; [LORE-D1](../../../../decisions/lore-decisions.md) |
| SG-14 Shape language and 8 m scale | 9 | State units are described as identical, symmetric, with hazard bands, matching the shape language. Krew mechs are not described, which is acceptable for a district entry. | GDD Art direction; art bible; [LORE-D2](../../../../decisions/lore-decisions.md) |
| SG-15 Signs: real English/Chinese shop words, no words generated into images | 10 | Code: No violations found by the code check. | Undercity plan (kr0 2026-11-22, ASSET-101); art bible Text in images |
| SG-16 Netsight and its powers | 9 | Code: No violations found by the code check. Model: Netsight is run by Dz33 and shows heat signatures, which is consistent. It does not misname any power or call Trace a power. The entry omits the cyan overview map, but the rule does not require it. | GDD Netsight; Glossary |
| SG-17 The Krew's goal per district; scrap; no revive | 9 | It matches the Ministry Core goal: brutalist, destroy the broadcast antennae, broadcast liberation, third after the Foundry Belt. Scrap is treated as the only pay. Pivoting from the antennae to "every slab brought down" is slightly loose. [quote: "Dao pays in scrap for every slab brought down."] | [GDD-D172](../../../../decisions/gdd-decisions.md); [LORE-D13](../../../../decisions/lore-decisions.md); [LORE-D9](../../../../decisions/lore-decisions.md) |
| SG-18 Specific to Metr0niks | 9 | Code: Game nouns found: ministry core, krew, foundry belt, the state, dz33, netsight, dao, scrap, uplink, juggernaut, spooky j. Model: It uses many game nouns correctly (Krew, State, Uplink, Juggernaut, Netsight, scrap, cast names), and the antenna and liberation-broadcast premise is specific to this game. The closing two lines are generic extraction-game boilerplate. [quote: "Hold the zone. Extract with the scrap."] | assignment brief |
