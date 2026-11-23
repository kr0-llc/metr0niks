# Style loop run: comms

- **Brief:** Dz33 on the radio the moment the pilot starts hacking the Undercity Uplink and the State's answer is about to land
- **Backend:** agent (each model role played by a separate Claude Code subagent through the file exchange); generator cold (given only the brief)
- **Limits:** pass at overall ≥ 90 with every rule ≥ 7; at most 4 refine rounds; stop if two rounds gain < 2
- **Result:** PASS at round 2: Overall 97.3 ≥ 90 and every rule ≥ 7.

## Score by round

| Round | Overall | Pass | Reason |
| --- | --- | --- | --- |
| 0 | 91.4 | no | Overall 91.4; below 7: SG-09 (4), SG-10 (6), SG-18 (6). |
| 1 | 96.8 | no | Overall 96.8; below 7: SG-16 (6). |
| 2 | 97.3 | yes | Overall 97.3 ≥ 90 and every rule ≥ 7. |

## Round 0 (generator draft)

```text
Dz33: "Uplink's cracking open, pilot, keep those fingers moving. The State just felt the door rattle, and its answer's already on the way down. Hold the line, we're live in three, two..."
```

**Overall 91.4/100.** Overall 91.4; below 7: SG-09 (4), SG-10 (6), SG-18 (6).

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
| SG-09 Length by kind | 4 | 32 words; a comms is at most 25 (7 over). | lore/style.md Lengths |
| SG-10 Voice: plain, clipped, show through things | 6 | Mostly short and clipped, but it leans on metaphor and exposition ('felt the door rattle', 'answer's already on the way down') instead of showing the world through a thing, and the countdown trails off theatrically; it reads a bit cartoonish rather than tired. [quote: "The State just felt the door rattle, and its answer's already on the way down."] | lore/style.md Voice |
| SG-11 The cast speaks in its lane | 8 | Dz33 is the hacker in the pilot's ear during the hack, which is his lane, and no new characters appear. Announcing the Juggernaut's arrival edges toward Spooky J's lane, but it is only hinted as 'its answer'. [quote: "its answer's already on the way down"] | GDD World and story; GDD Audio |
| SG-12 Colour ownership (Krew pink/cyan, State red on gunmetal, sodium = lamps) | 10 | Code: No violations found by the code check. | GDD Art direction; art bible Palette; [LORE-D1](../../../../decisions/lore-decisions.md) |
| SG-16 Netsight and its powers | 10 | Code: No violations found by the code check. | GDD Netsight; Glossary |
| SG-17 The Krew's goal per district; scrap; no revive | 7 | Fits the Undercity goal of taking the first Uplink, and 'we're live' hints at the Krew signal broadcasting, but it never says the signal or what the take achieves, and it does not tie to the State's response beyond a vague 'answer'. [quote: "we're live in three, two..."] | [GDD-D172](../../../../decisions/gdd-decisions.md); [LORE-D13](../../../../decisions/lore-decisions.md); [LORE-D9](../../../../decisions/lore-decisions.md) |
| SG-18 Specific to Metr0niks | 6 | Code: Game nouns found: dz33, uplink, the state. Model: Uses Dz33, Uplink and the State correctly, but 'cracking open', 'door rattle' and 'hold the line' could drop into any generic cyberpunk hack scene; no scrap, Krew, Juggernaut or Undercity texture. [quote: "Hold the line, we're live in three, two..."] | assignment brief |

## Round 1 (refined draft)

```text
Dz33: Undercity Uplink's half open, pilot. Krew signal's crawling through. Netsight shows the State's red eyes dropping in. Juggernaut's coming. Keep typing.
```

**Overall 96.8/100.** Overall 96.8; below 7: SG-16 (6).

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
| SG-09 Length by kind | 10 | 22 words, within the comms cap of 25. | lore/style.md Lengths |
| SG-10 Voice: plain, clipped, show through things | 9 | Short, clipped, tired Krew radio with a concrete image (crawling signal, red eyes) and no exposition. 'Keep typing' lands well. | lore/style.md Voice |
| SG-11 The cast speaks in its lane | 8 | Dz33 is the hacker running Netsight and the terminal, so the hack progress, Netsight and 'keep typing' fit. The Juggernaut landing warning leans toward Spooky J's lane, but Dz33 reading it off Netsight is plausible. [quote: "Juggernaut's coming."] | GDD World and story; GDD Audio |
| SG-12 Colour ownership (Krew pink/cyan, State red on gunmetal, sodium = lamps) | 10 | Code: No violations found by the code check. Model: The State is shown with red eyes and no colour is misassigned. Nothing gives red to the Krew or pink or cyan to the State. | GDD Art direction; art bible Palette; [LORE-D1](../../../../decisions/lore-decisions.md) |
| SG-16 Netsight and its powers | 6 | Code: "Netsight shows the State's red": Netsight is cyan, the Krew's colour Model: Netsight is a cyan holographic map that shows enemies as heat signatures. The line says it shows the State's 'red eyes', which mixes the State's red into Netsight's own display and does not describe heat signatures. [quote: "Netsight shows the State's red eyes dropping in."] | GDD Netsight; Glossary |
| SG-17 The Krew's goal per district; scrap; no revive | 10 | It matches the Undercity goal of taking the first Uplink so the Krew's signal can broadcast, with the signal crawling through as the hack progresses. | [GDD-D172](../../../../decisions/gdd-decisions.md); [LORE-D13](../../../../decisions/lore-decisions.md); [LORE-D9](../../../../decisions/lore-decisions.md) |
| SG-18 Specific to Metr0niks | 10 | Code: Game nouns found: dz33, undercity, uplink, krew, netsight, the state, juggernaut. Model: It uses Dz33, Undercity, Uplink, Krew, Netsight, the State and Juggernaut correctly in one short line. It could not be moved into a generic cyberpunk game unchanged. | assignment brief |

## Round 2 (refined draft)

```text
Dz33: Undercity Uplink's half open, pilot. Krew signal's crawling through. Netsight's full of heat signatures dropping in. Juggernaut's coming. Keep typing.
```

**Overall 97.3/100.** Overall 97.3 ≥ 90 and every rule ≥ 7.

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
| SG-09 Length by kind | 10 | 21 words, within the comms cap of 25. | lore/style.md Lengths |
| SG-10 Voice: plain, clipped, show through things | 8 | Short plain sentences and a clipped, tired radio tone. It leans a little on exposition ('Krew signal's crawling through') rather than a concrete object like a cable or lamp colour. [quote: "Krew signal's crawling through."] | lore/style.md Voice |
| SG-11 The cast speaks in its lane | 9 | Dz33 is the hacker in the pilot's ear and runs Netsight, and the line talks about the hack and the heat signatures. The Juggernaut warning is Spooky J's lane, but Dz33 only announces it. [quote: "Juggernaut's coming."] | GDD World and story; GDD Audio |
| SG-12 Colour ownership (Krew pink/cyan, State red on gunmetal, sodium = lamps) | 10 | Code: No violations found by the code check. Model: The line has no colour content, so it breaks no colour-ownership rule. | GDD Art direction; art bible Palette; [LORE-D1](../../../../decisions/lore-decisions.md) |
| SG-16 Netsight and its powers | 9 | Code: No violations found by the code check. Model: Netsight shows enemies as heat signatures, which matches the rule. No powers are named, and Dz33 is the right operator. | GDD Netsight; Glossary |
| SG-17 The Krew's goal per district; scrap; no revive | 9 | The Undercity Uplink hack lets the Krew's signal broadcast, which fits the district goal. Nothing contradicts the story rules. | [GDD-D172](../../../../decisions/gdd-decisions.md); [LORE-D13](../../../../decisions/lore-decisions.md); [LORE-D9](../../../../decisions/lore-decisions.md) |
| SG-18 Specific to Metr0niks | 9 | Code: Game nouns found: dz33, undercity, uplink, krew, netsight, juggernaut. Model: It uses Dz33, Undercity, Uplink, Krew, Netsight and Juggernaut correctly, and these nouns tie it firmly to Metr0niks. 'Keep typing' is a slightly generic hacking beat. [quote: "Keep typing."] | assignment brief |
