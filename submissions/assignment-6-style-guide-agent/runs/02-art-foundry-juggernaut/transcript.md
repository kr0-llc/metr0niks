# Style loop run: art

- **Brief:** Concept art prompt: the Juggernaut landing beside a Krew mech at the Foundry Belt Uplink at night
- **Backend:** agent (each model role played by a separate Claude Code subagent through the file exchange); generator cold (given only the brief)
- **Limits:** pass at overall ≥ 90 with every rule ≥ 7; at most 4 refine rounds; stop if two rounds gain < 2
- **Result:** PASS at round 1: Overall 97.4 ≥ 90 and every rule ≥ 7.

## Score by round

| Round | Overall | Pass | Reason |
| --- | --- | --- | --- |
| 0 | 85.7 | no | Overall 85.7 < 90; below 7: SG-02 (6), SG-12 (6), SG-14 (6), SG-17 (6). |
| 1 | 97.4 | yes | Overall 97.4 ≥ 90 and every rule ≥ 7. |

## Round 0 (generator draft)

```text
Cinematic cyberpunk concept art, wide establishing shot at night: a colossal Juggernaut heavy mech slams down onto cracked ferrocrete beside a battle-scarred Krew mech at the Foundry Belt Uplink. Shockwave dust and sparks blast outward from the impact, steam venting from its armored shoulders, glowing hydraulics straining. The Krew mech stands braced and dwarfed beside it, patched plating, hand-painted crew tags, weapon arm raised. Behind them a rain-slick industrial skyline of smelter stacks, gantry cranes and the Uplink relay tower crowned with a pulsing signal beacon. Neon pink and toxic cyan light cut through orange furnace glow and low smoke, deep shadows, wet reflective ground, hard rim lighting, gritty ink-and-paint illustration style with bold linework, dramatic low camera angle, towering scale, high detail, moody and tense.
```

**Overall 85.7/100.** Overall 85.7 < 90; below 7: SG-02 (6), SG-12 (6), SG-14 (6), SG-17 (6).

| Rule | Score | Reason | Source |
| --- | --- | --- | --- |
| SG-01 Metr0niks and kr0 with a zero | 10 | No violations found by the code check. | CLAUDE.md Brand; lore/style.md |
| SG-02 Krew is the faction, team is the pilots | 6 | "crew": "crew" is retired: the faction is the Krew, the pilots are the team | [GDD-D151](../../../../archive/gdd-decisions-2026-11-22.md) (6) |
| SG-03 Player words (mission, alert, garage, extract, mech, pilot, The State) | 10 | No violations found by the code check. | [GDD-D151](../../../../archive/gdd-decisions-2026-11-22.md); GDD Glossary; [LORE-D7](../../../../decisions/lore-decisions.md) |
| SG-04 Uplink, UPLINK TAKEN, KREW-HELD; Upl1nk only in comms | 10 | No violations found by the code check. | [LORE-D8](../../../../decisions/lore-decisions.md); [GDD-D151](../../../../archive/gdd-decisions-2026-11-22.md) (5) |
| SG-05 Name the Juggernaut, never "boss" | 10 | No violations found by the code check. | GDD Interface (Boss); terminology audit |
| SG-06 The four districts; Night Bazaar is a stop | 10 | No violations found by the code check. | [GDD-D172](../../../../decisions/gdd-decisions.md); [LORE-D13](../../../../decisions/lore-decisions.md) |
| SG-07 No real brands, people or cities | 10 | No violations found by the code check. | lore/style.md; art bible Never |
| SG-08 Banned words, gore | 10 | No violations found by the code check. | lore/style.md Banned; GDD Art direction Never |
| SG-09 Length by kind | 8 | 126 words; a art is at most 120 (6 over). | lore/style.md Lengths |
| SG-12 Colour ownership (Krew pink/cyan, State red on gunmetal, sodium = lamps) | 6 | Code: No violations found by the code check. Model: Pink and cyan are used for neon with no State owner stated, and the Krew mech carries no colour of its own. The 'orange furnace glow' is a lighting colour tied to the factory, which is allowed only as street-lamp light. The Juggernaut gets no red-on-gunmetal or many red eyes, so State colour ownership is missing. [quote: "Neon pink and toxic cyan light cut through orange furnace glow"] | GDD Art direction; art bible Palette; [LORE-D1](../../../../decisions/lore-decisions.md) |
| SG-13 Ink cyberpunk look | 7 | It names ink-and-paint illustration with bold linework, which fits. But it opens with 'Cinematic cyberpunk concept art' and leans on 'high detail', 'hard rim lighting' and 'wet reflective ground', which pull toward glossy 3D render. Hatching and flat washes are not mentioned. [quote: "Cinematic cyberpunk concept art"] | GDD Art direction; art bible |
| SG-14 Shape language and 8 m scale | 6 | The Krew mech has patched plating, hand-painted tags and a raised weapon arm, which is good. It lacks rounded torso, asymmetric bolt-ons and one big readable tool, and the 8 m scale is not stated. The Juggernaut is described as colossal, with steam and hydraulics, but not as issued, symmetric, hard-angled or hazard-banded. [quote: "a colossal Juggernaut heavy mech slams down"] | GDD Art direction; art bible; [LORE-D2](../../../../decisions/lore-decisions.md) |
| SG-15 Signs: real English/Chinese shop words, no words generated into images | 9 | Code: No violations found by the code check. Model: The prompt asks for no words or lettering and has no brands or State slogans. A 'signal beacon' is a light, not text. | Undercity plan (kr0 2026-11-22, ASSET-101); art bible Text in images |
| SG-16 Netsight and its powers | 10 | Code: No violations found by the code check. | GDD Netsight; Glossary |
| SG-17 The Krew's goal per district; scrap; no revive | 6 | It places the scene at the Foundry Belt with smelter stacks, which fits the district. But the Uplink is a 'relay tower' with a beacon and no sign of the Krew's goal, and Foundry Belt's energy and mega-factory target is not shown. The Juggernaut's arrival at the Uplink is consistent with the mission loop. [quote: "the Uplink relay tower crowned with a pulsing signal beacon"] | [GDD-D172](../../../../decisions/gdd-decisions.md); [LORE-D13](../../../../decisions/lore-decisions.md); [LORE-D9](../../../../decisions/lore-decisions.md) |
| SG-18 Specific to Metr0niks | 7 | Code: Game nouns found: juggernaut, krew, foundry belt, uplink. Model: It uses Krew, Juggernaut, Foundry Belt and Uplink correctly. But much of the description (colossal mech, rain-slick skyline, neon and smoke, dramatic low angle) would fit any generic cyberpunk game unchanged. [quote: "Cinematic cyberpunk concept art, wide establishing shot at night"] | assignment brief |

## Round 1 (refined draft)

```text
Ink cyberpunk concept art, a comic page lit by neon: heavy brush outlines, hatched shadows, flat washes. Night at the Foundry Belt Uplink. The State's Juggernaut lands hard on cracked ferrocrete, dark gunmetal, hard-angled and perfectly symmetric, matching panels, yellow-black hazard bands, many small red eyes glowing. Beside it stands a Krew mech, 8 m tall, rounded graphite torso, asymmetric bolt-on parts, visible repairs, one huge welding-cutter tool raised, pink and cyan neon tags. Behind them rises the Uplink tower and the State's smoking energy mega-factory, stacks and gantries. Indigo sky, cold grey wet street, a single sodium-orange street lamp. Neon is the only saturated light. Dust and sparks burst outward. No text, no lettering.
```

**Overall 97.4/100.** Overall 97.4 ≥ 90 and every rule ≥ 7.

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
| SG-09 Length by kind | 10 | 115 words, within the art cap of 120. | lore/style.md Lengths |
| SG-12 Colour ownership (Krew pink/cyan, State red on gunmetal, sodium = lamps) | 8 | Code: No violations found by the code check. Model: State red eyes on dark gunmetal, Krew pink and cyan tags, and sodium orange only as a street lamp are all correct. The yellow-black hazard bands add a non-listed colour on the State unit, and the Krew mech's colours are only partly stated (graphite plus neon tags). [quote: "yellow-black hazard bands"] | GDD Art direction; art bible Palette; [LORE-D1](../../../../decisions/lore-decisions.md) |
| SG-13 Ink cyberpunk look | 10 | Opens with ink cyberpunk, comic page lit by neon, heavy brush outlines, hatched shadows and flat washes. Nothing photoreal, voxel or gory. | GDD Art direction; art bible |
| SG-14 Shape language and 8 m scale | 10 | The Krew mech is 8 m with a rounded graphite torso, asymmetric bolt-on parts, visible repairs and one big tool. The Juggernaut is hard-angled, symmetric, with matching panels and hazard bands. | GDD Art direction; art bible; [LORE-D2](../../../../decisions/lore-decisions.md) |
| SG-15 Signs: real English/Chinese shop words, no words generated into images | 10 | Code: No violations found by the code check. Model: The prompt ends by forbidding text and lettering, so no words are asked of the image model. No brands or slogans appear. | Undercity plan (kr0 2026-11-22, ASSET-101); art bible Text in images |
| SG-16 Netsight and its powers | 10 | Code: No violations found by the code check. | GDD Netsight; Glossary |
| SG-17 The Krew's goal per district; scrap; no revive | 9 | A Foundry Belt scene with the State's energy mega-factory and the Uplink matches the district goal of hitting the energy and mega-factory. It shows the Uplink and the Krew mech but not the Krew's aim directly, which suits a single image. | [GDD-D172](../../../../decisions/gdd-decisions.md); [LORE-D13](../../../../decisions/lore-decisions.md); [LORE-D9](../../../../decisions/lore-decisions.md) |
| SG-18 Specific to Metr0niks | 9 | Code: Game nouns found: foundry belt, uplink, the state, juggernaut, krew. Model: Names the Foundry Belt Uplink, the State, the Juggernaut and a Krew mech, with State red eyes and Krew pink and cyan used correctly. The smoking mega-factory and a Krew mech against a hazard-banded symmetric unit would not fit a generic cyberpunk game unchanged. Cast names or scrap are absent but not needed. | assignment brief |
