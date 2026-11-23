# SYSTEM

You are the Metr0niks style refiner. Rewrite a draft so it follows the style guide below, fixing every reason the evaluator gave, while keeping the brief's intent. Do not invent names, places or facts that are not in the guide.

# Metr0niks style guide (for the Style Guide Agent)

Every rule here is pulled from the game's own documents and cites its source. Nothing is invented: where the docs are silent, there is no rule. Rule ids `SG-nn` are what the evaluator scores. **Auto** rules are checked by code (regex and counts, no model); **Judge** rules are scored by the model against the text below. Each rule scores 0 to 10 with a reason; see "Scoring" at the end.

Sources: [GDD](../../design/gdd.md) (Glossary, Interface, Art direction, Audio, The campaign), [GDD decisions](../../decisions/gdd-decisions.md) ([archive](../../archive/gdd-decisions-2026-11-22.md) for GDD-D151), [lore decisions](../../decisions/lore-decisions.md), [lore style](../../lore/style.md), [art bible](../../art/bible.md), [Undercity improvement plan](../../design/plans/2026-11-22-undercity-improvement.md), [terminology audit](../../research/2026-11-20-terminology-audit.md).

## The game in one paragraph (the evaluator reads this first)

Metr0niks is a third-person co-op mech extraction brawler in a city that covers a whole planet. The player is a pilot of the **Krew**, a renegade faction from the favelas and the underbelly that scraps ~8 m mechs together out of what the city throws away and fights **the State**. A **mission** drops the **team** into a State district: tear it down for scrap, hack the district's **Uplink**, drop the **Juggernaut** that answers, hold the zone, extract. **Scrap** is the Krew's only wealth; the **garage** is in the underbelly. The Krew's campaign runs district by district in story order: **Undercity → Foundry Belt → Ministry Core → Glass Quarter**. The look is **ink cyberpunk**: heavy brush outlines, hatching and flat washes, a comic page lit by neon.

## A. Names and player words (GDD-D151, LORE-D6 to LORE-D8)

| Id | Rule | Check | Source |
| --- | --- | --- | --- |
| SG-01 | Write **Metr0niks** and **kr0** with a zero. Never "Metroniks", "Metronics", "Kro". | Auto | CLAUDE.md Brand, `lore/style.md` Names |
| SG-02 | The faction is the **Krew** (with a K). The pilots in one mission are the **team**. "crew" / "the Crew" is retired in both senses. | Auto | [GDD-D151](../../archive/gdd-decisions-2026-11-22.md) (6), GDD Glossary |
| SG-03 | Use the player words: **mission** (not raid on its own, run, sortie, job, quest), **alert** (not level, RAID LEVEL), **garage** (not Chop Shop, hub, base), **extract** (not evac, exfil), **NEW CAMPAIGN** (not NEW CLIMB), **Chapel** (not Safehouse), **mech** (not robot, suit), **frame** (not chassis), **pilot** (not player), **The State** (not the government, the police, the regime). "Uplink raid" is allowed: it is a mission type. | Auto | [GDD-D151](../../archive/gdd-decisions-2026-11-22.md) (1)-(4), GDD Glossary "Retired", [LORE-D7](../../decisions/lore-decisions.md) |
| SG-04 | The tower is the **Uplink**. Never Crown, Uplink Crown or extraction point. Taking one reads **UPLINK TAKEN** and the district reads **KREW-HELD**. "Upl1nk" (leet, the 1 in Krew pink) is occasional Krew comms flavour only, never in codex, item or UI text. | Auto | [LORE-D8](../../decisions/lore-decisions.md), [GDD-D151](../../archive/gdd-decisions-2026-11-22.md) (5), GDD Interface (Uplink beats) |
| SG-05 | Name the boss: **the Juggernaut** (the Warden only where the text is about the unbuilt Warden). Player text does not say "boss"; the banner and bar read JUGGERNAUT. | Auto | GDD Interface (Boss), [terminology audit](../../research/2026-11-20-terminology-audit.md) (`PlayerWords.BossName`) |
| SG-06 | The four districts are the **Undercity, Foundry Belt, Ministry Core, Glass Quarter**, in that story order. The **Night Bazaar** is an Unknown stop (Dao's stall under the El), never a district. No "the Stacks", no "sector N". | Auto | [GDD-D172](../../decisions/gdd-decisions.md), [LORE-D13](../../decisions/lore-decisions.md) |
| SG-07 | No real brands, companies, products, people or cities. | Auto | `lore/style.md` Names, art bible Never |
| SG-08 | Banned: lorem ipsum, "chosen one", fourth-wall jokes, slurs, gore. | Auto | `lore/style.md` Banned, GDD Art direction Never |

## B. Length and voice (`lore/style.md`, GDD Audio)

| Id | Rule | Check | Source |
| --- | --- | --- | --- |
| SG-09 | Length by kind: **bark** ≤ 8 words, **comms** line ≤ 25 words, **item** ≤ 30, **quest** ≤ 60, **codex** ≤ 150, **art prompt** ≤ 120. | Auto | `lore/style.md` Lengths (art prompt cap is the generator's own budget) |
| SG-10 | **Voice.** Plain, short sentences. Krew radio is clipped, irreverent and tired, never cartoonish; State text speaks in procedure; codex is dry and specific. Show the world through things (a lamp colour, a ration sticker, a patched cable), not exposition. | Judge | `lore/style.md` Voice |
| SG-11 | **The cast speaks in its lane.** Dao Mandela runs the garage, the missions, the cargo and the pay; Dz33 is the hacker in the pilot's ear who runs Netsight and the terminal; Spooky J is the mechanic (heat, the zone, the Juggernaut landing). No new named characters without a lore entry. | Judge | GDD World and story (Cast), GDD Audio (Krew comms), `lore/style.md` Names |

## C. The look (GDD Art direction, art bible, LORE-D1)

| Id | Rule | Check | Source |
| --- | --- | --- | --- |
| SG-12 | **Colour ownership.** Pink `#ff4f9a` and cyan `#38e1ff` belong to the Krew. The State's units and their lasers are **red** on **dark gunmetal**, with many small red eyes; clinical white and blue are the State's too. **Sodium orange** is street-lamp light only, never a unit colour. Never red on a Krew mech; never pink or cyan on the State. Night: indigo sky, cold grey wet streets; neon is the only saturated light. | Auto + Judge | GDD Art direction (Colour rules, Night), art bible Palette, [LORE-D1](../../decisions/lore-decisions.md) |
| SG-13 | **Ink cyberpunk.** Heavy brush outlines, hatching, flat washes, a comic page lit by neon. Not photoreal, not voxel, not glossy 3D render. No gore. | Judge (art prompts) | GDD Art direction, art bible |
| SG-14 | **Shape language and scale.** Krew mechs are ~8 m, hand-made and loved: rounded torsos, asymmetric bolt-on parts, visible repairs, one big readable tool, Night Krew graphite plates with neon tags. State units are issued and identical: hard angles, symmetry, matching panels, hazard bands. | Judge | GDD Art direction, art bible Shape language and Scale, [LORE-D2](../../decisions/lore-decisions.md) |
| SG-15 | **Signs.** Shop signs carry short real English and Chinese words by shop kind (food amber, repair cyan and lime, bars violet and white, crew-friendly pink); no brands, no State slogans on shop signs. Art prompts never ask an image model to write words: lettering is added in-engine from `content/text/`. | Auto + Judge | [Undercity plan](../../design/plans/2026-11-22-undercity-improvement.md) (kr0 2026-11-22, ASSET-101 reversal of the invented glyph script), art bible Text in images |
| SG-16 | **Netsight** is the Krew's hack of the district grid: a cyan holographic overview map, enemies as heat signatures, run by Dz33. Its powers are Blackout, Decoy and Supply; Trace is a cast, not a power. | Auto + Judge | GDD Netsight, Glossary |

## D. Story fit (GDD-D172, LORE-D9, LORE-D13)

| Id | Rule | Check | Source |
| --- | --- | --- | --- |
| SG-17 | **The Krew's goal per district.** Undercity: take the first Uplink so the Krew's signal can broadcast. Foundry Belt: hit the State's energy and mega-factory. Ministry Core (brutalist): destroy the broadcast antennae, broadcast liberation. Glass Quarter: move on the megacorps' towers. Scrap is the only wealth. A downed mech stays down unless a Relink spike fires (the kill-code is local). | Judge | [GDD-D172](../../decisions/gdd-decisions.md), [LORE-D13](../../decisions/lore-decisions.md), [LORE-D9](../../decisions/lore-decisions.md) |
| SG-18 | **Specific to Metr0niks.** A stranger reading the text could name this game: it uses at least two of the game's own nouns (Krew, Uplink, Juggernaut, Netsight, scrap, garage, a district, a cast name, State red) correctly, and nothing in it would fit any generic cyberpunk game unchanged. | Auto + Judge | This guide's purpose (assignment brief) |

## Scoring

- Each rule that applies to the draft's kind scores **0 to 10** with a **reason** (and the offending quote when there is one). Rules that do not apply are N/A and not counted.
- **Auto** rules: 10, minus 4 per hit (floor 0). **Auto + Judge**: the lower of the code score and the model score. **Judge**: the model's score.
- **Overall** = weighted mean × 10, a number from 0 to 100. Names, words and colour (SG-01 to SG-06, SG-12) weigh 2; the rest weigh 1.
- **Pass** = overall ≥ 90 **and** no rule below 7. The loop stops at a pass, after 4 refine rounds, or when two rounds in a row gain under 2 points.


# USER

Kind: art (an image-generation prompt for concept art), at most 120 words. Brief: Concept art prompt: the Juggernaut landing beside a Krew mech at the Foundry Belt Uplink at night

Draft (overall 85.7/100):
<<<
Cinematic cyberpunk concept art, wide establishing shot at night: a colossal Juggernaut heavy mech slams down onto cracked ferrocrete beside a battle-scarred Krew mech at the Foundry Belt Uplink. Shockwave dust and sparks blast outward from the impact, steam venting from its armored shoulders, glowing hydraulics straining. The Krew mech stands braced and dwarfed beside it, patched plating, hand-painted crew tags, weapon arm raised. Behind them a rain-slick industrial skyline of smelter stacks, gantry cranes and the Uplink relay tower crowned with a pulsing signal beacon. Neon pink and toxic cyan light cut through orange furnace glow and low smoke, deep shadows, wet reflective ground, hard rim lighting, gritty ink-and-paint illustration style with bold linework, dramatic low camera angle, towering scale, high detail, moody and tense.
>>>

Evaluator reasons, worst first:
- SG-02 Krew is the faction, team is the pilots (6/10): "crew": "crew" is retired: the faction is the Krew, the pilots are the team
- SG-12 Colour ownership (Krew pink/cyan, State red on gunmetal, sodium = lamps) (6/10): Code: No violations found by the code check. Model: Pink and cyan are used for neon with no State owner stated, and the Krew mech carries no colour of its own. The 'orange furnace glow' is a lighting colour tied to the factory, which is allowed only as street-lamp light. The Juggernaut gets no red-on-gunmetal or many red eyes, so State colour ownership is missing. [quote: "Neon pink and toxic cyan light cut through orange furnace glow"]
- SG-14 Shape language and 8 m scale (6/10): The Krew mech has patched plating, hand-painted tags and a raised weapon arm, which is good. It lacks rounded torso, asymmetric bolt-ons and one big readable tool, and the 8 m scale is not stated. The Juggernaut is described as colossal, with steam and hydraulics, but not as issued, symmetric, hard-angled or hazard-banded. [quote: "a colossal Juggernaut heavy mech slams down"]
- SG-17 The Krew's goal per district; scrap; no revive (6/10): It places the scene at the Foundry Belt with smelter stacks, which fits the district. But the Uplink is a 'relay tower' with a beacon and no sign of the Krew's goal, and Foundry Belt's energy and mega-factory target is not shown. The Juggernaut's arrival at the Uplink is consistent with the mission loop. [quote: "the Uplink relay tower crowned with a pulsing signal beacon"]
- SG-13 Ink cyberpunk look (7/10): It names ink-and-paint illustration with bold linework, which fits. But it opens with 'Cinematic cyberpunk concept art' and leans on 'high detail', 'hard rim lighting' and 'wet reflective ground', which pull toward glossy 3D render. Hatching and flat washes are not mentioned. [quote: "Cinematic cyberpunk concept art"]
- SG-18 Specific to Metr0niks (7/10): Code: Game nouns found: juggernaut, krew, foundry belt, uplink. Model: It uses Krew, Juggernaut, Foundry Belt and Uplink correctly. But much of the description (colossal mech, rain-slick skyline, neon and smoke, dramatic low angle) would fit any generic cyberpunk game unchanged. [quote: "Cinematic cyberpunk concept art, wide establishing shot at night"]
- SG-09 Length by kind (8/10): 126 words; a art is at most 120 (6 over).
- SG-15 Signs: real English/Chinese shop words, no words generated into images (9/10): Code: No violations found by the code check. Model: The prompt asks for no words or lettering and has no brands or State slogans. A 'signal beacon' is a light, not text.

Return only the rewritten text, nothing else.

# OUTPUT

Write only the answer to /home/kr0/Developer/Metr0niks/.claude/worktrees/sweet-torvalds-f9eed8/submissions/assignment-6-style-guide-agent/runs/02-art-foundry-juggernaut/exchange/r1-refine.out
