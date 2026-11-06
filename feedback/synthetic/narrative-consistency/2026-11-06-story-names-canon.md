# Narrative consistency: story names and the eight canon entries (2026-11-06)

**Verdict: concerns.** The renames are clean: Metr0polis appears nowhere in lore, content or the GDD body, and "the crew" survives only as the lowercase alias of The Krew. Having the game title and the city share the name Metr0niks is deliberate (GDD Story, LORE-D6), and no contradiction was found. Ten findings remain. Most are in Dz33, plus canon facts that assume nations or a city edge in a world-spanning city. kr0 resolves; nothing here picks a side.

Scope: commits b36f09e and 420dcfe. lore/characters, factions, places, term.nutrient-plus, bible, GDD Overview and Story, LORE-D1 to D6, unit codex, Dz33 voice. JSON: `2026-11-06-story-names-canon.json`.

## Medium

- **NC-1 Dz33's voice vs GDD audio.** `char.dz33.md:25` says she is "a constant companion in the pilot's ear", but the GDD's only raid voice is "a short, dry synthesized voice" with ten lines (`gdd.md:621`). Options: add Dz33 radio lines to GDD Audio; keep the synth voice for warnings and give Dz33 the briefing and a few barks; or narrow the lore to garage and briefing. kr0.
- **NC-2 "Four out, four back" vs two-player co-op.** The sample line (`dz33-voice.yaml:10`, `char.dz33.md:38`) counts four pilots, but `gdd.md:95` allows two players. Options: say "Two out, two back", or drop the count. kr0.
- **NC-3 Secret backstory vs known father.** `char.dz33.md:19` says "No one knows her back story", while line 20 says "Her dad is the CEO of a megacorp". Say who knows: a late reveal to the player only, the Krew knows only the father, or everyone. kr0.
- **NC-6 Real nations in a one-city world.** `char.dz33.md:18` has "all-American" and `char.dao-mandela.md:19` has "Afro-Brazilian", but `place.the-city.md:17` says the city "encompasses the whole world". Options: mark these as casting notes that never appear in in-world text, or have kr0 name the old regions. kr0.
- **NC-8 Megacorp and Krew colours collide.** `faction.megacorps.md:24` (canon) gives megacorp ads "glossy cyan and magenta", while `faction.crew.md:22` and `bible.md:15` give the Krew pink and cyan. Options: they differ by finish only (spray vs gloss), or megacorps get a distinct accent colour. kr0.

## Low

- **NC-4** `char.dz33.md:21` says "radio voice in solo raids", but line 25 says "through the whole game". Does she also talk in co-op? kr0.
- **NC-5** `char.dz33.md:33` says she "answers questions about herself with a question", but her sample at line 36 is "Not your business." Either loosen the behaviour to "deflects" or rewrite the sample as a question. kr0.
- **NC-7** In a world-spanning city, `char.dao-mandela.md:19` has the "city's outskirts" and `place.uplink-crowns.md:24` has a signal "across the whole metro". Define both words at world scale (district rim; the region one Crown serves). kr0.
- **NC-9** The codex says "Eight metres" (`unit-codex.yaml:8`) and gives the police walker "about 6.5 m at the hump" (line 62), but the build's mech is 6.5 m (`gdd.md:285`). LORE-D2 calls the 6.5 m a build scale only, yet codex text ships in the build. Options: use ratios instead of metres in the codex, scale the build to 8 m, or accept the gap. Architect.
- **NC-10** `gdd-decisions.md:14` (GDD-D75) still says "Metr0polis" with no pointer to LORE-D6. Add a superseded note so the RAG does not serve it as current. Architect.

## No contradiction

- State robots are red in every codex line and enemy entry. LORE-D1's reworded colours agree with `faction.government.md:23` and the bible sides.
- Dz33's facts fit together: an NPC in the garage who runs the holo-table and installs powers, also heard by radio. Only NC-1, NC-3 and NC-4 strain them.
- GDD Overview and Story match the bible premise word for word on Metr0niks, The State and The Krew.

## Not checked

- term.netsight's orange heat signatures and pink crew icons vs GDD player 1 orange (out of scope).
- frames, the remaining enemy facts, art boards, proposals.md.
- lore:check reports 18 warnings: canon entries relate to the still-proposed faction.crew, faction.government and place.the-city.
