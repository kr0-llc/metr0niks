# Assignment #06: Style Guide Agent (Metr0niks)

**Game:** Metr0niks, a third-person co-op mech extraction brawler by kr0. Pilots of the **Krew** scrap ~8 m mechs together and strike **State** districts across a planet-sized city: tear the district down for scrap, hack its **Uplink**, drop the **Juggernaut**, hold the zone, extract. Look: **ink cyberpunk** (brush outlines, hatching, flat washes, neon).

## What the loop does

A runner ([`tools/style/loop.mjs`](../../tools/style/loop.mjs)) takes a brief and a kind (bark, comms, item, quest, codex or art prompt) and runs **Generator → Evaluator → Refiner** until the text passes, with no human in the loop:

1. **Generator** writes a first draft from the brief alone (on purpose: like any off-the-shelf writer, it does not know the rules).
2. **Evaluator** scores each of the 18 rules that applies, **0 to 10 with a written reason** and the offending quote. Hard rules are checked by code (regex and word counts); judgement rules by the model; mixed rules take the lower score. It returns an **overall score of 0 to 100** (weighted mean) and a reason. Never a bare pass/fail.
3. **Refiner** rewrites the draft from the evaluator's reasons, worst rule first.
4. **Stop rules:** done at overall ≥ 90 with no rule under 7; or after 4 refine rounds; or when two rounds in a row gain under 2 points.

Model calls run through the Claude API when a key is set, `claude -p` when the CLI is logged in, or a file exchange played by Claude Code subagents. The logged runs used **Claude Code subagents (Sonnet)**: one fresh subagent per role call, each seeing only its prompt file. All scoring, gating and stopping is code.

## The style guide (all from the game's own docs)

Full text with sources: [`tools/style/guide.md`](../../tools/style/guide.md).

| Rules | What they enforce | Source |
| --- | --- | --- |
| SG-01 | **Metr0niks** and **kr0** with a zero | Brand rule, lore style |
| SG-02 to SG-05 | Player words: **Krew** is the faction and **team** is the pilots; mission, alert, garage, extract, mech, pilot, **The State**; **Uplink** (never Crown); **UPLINK TAKEN / KREW-HELD**; "Upl1nk" only in comms; name **the Juggernaut**, never "boss" | [GDD-D151](../../archive/gdd-decisions-2026-11-22.md), [LORE-D7](../../decisions/lore-decisions.md), [LORE-D8](../../decisions/lore-decisions.md), GDD Glossary and Interface |
| SG-06 | Four districts in story order: **Undercity, Foundry Belt, Ministry Core, Glass Quarter**; the Night Bazaar is a stop, not a district | [GDD-D172](../../decisions/gdd-decisions.md), [LORE-D13](../../decisions/lore-decisions.md) |
| SG-07, SG-08 | No real brands, people or cities; no gore, "chosen one" or fourth-wall jokes | Lore style, art bible |
| SG-09 to SG-11 | Length caps (bark 8 words, comms 25, codex 150); clipped, tired, irreverent Krew voice that shows things rather than explaining; the cast in its lanes (Dao the garage and pay, Dz33 Netsight and the hack, Spooky J the mech) | Lore style, GDD Audio |
| SG-12 | Colour ownership: pink `#ff4f9a` and cyan `#38e1ff` are the Krew's; State units are **red on dark gunmetal**; **sodium orange** is street-lamp light only; white and blue are the State's; neon is the only saturated light | GDD Art direction, art bible, [LORE-D1](../../decisions/lore-decisions.md) |
| SG-13, SG-14 | Ink cyberpunk look; Krew mechs rounded, asymmetric, repaired, one big tool; State units symmetric, hazard bands, many small red eyes | GDD Art direction, [LORE-D2](../../decisions/lore-decisions.md) |
| SG-15 | Shop signs use short real English and Chinese words by shop kind (kr0 dropped the invented glyph script on 2026-11-22); image prompts never ask the model to write words | Undercity improvement plan, art bible |
| SG-16, SG-17 | Netsight is the Krew's cyan hack map (heat signatures; powers Blackout, Decoy, Supply); the Krew's goal in each district; scrap is the only wealth | GDD Netsight, [GDD-D172](../../decisions/gdd-decisions.md), [LORE-D9](../../decisions/lore-decisions.md) |
| SG-18 | Specificity: uses the game's own nouns correctly, and would not fit a generic cyberpunk game | Assignment brief |

## Sample runs (full logs in [`runs/`](runs/))

**Run 1, Krew comms line.** Brief: *Dz33 on the radio the moment the pilot starts hacking the Undercity Uplink.* [Transcript](runs/01-comms-uplink-hack/transcript.md). Passed in 2 refine rounds: **91.4 → 96.8 → 97.3**.

| | Text | Score | Main reasons |
| --- | --- | --- | --- |
| Before | Dz33: "Uplink's cracking open, pilot, keep those fingers moving. The State just felt the door rattle, and its answer's already on the way down. Hold the line, we're live in three, two..." | 91.4, not passing | SG-09 **4**: 32 words, comms cap 25. SG-10 **6**: metaphor and exposition ("felt the door rattle") instead of things. SG-18 **6**: could be any cyberpunk hack scene, no Krew or Juggernaut. |
| Round 1 | Dz33: Undercity Uplink's half open, pilot. Krew signal's crawling through. Netsight shows the State's red eyes dropping in. Juggernaut's coming. Keep typing. | 96.8, not passing | SG-16 **6**: Netsight shows enemies as heat signatures, not red; the code check and the model both caught it. |
| After | Dz33: Undercity Uplink's half open, pilot. Krew signal's crawling through. Netsight's full of heat signatures dropping in. Juggernaut's coming. Keep typing. | **97.3, pass** | Every rule 8 or higher; SG-10 8: still a touch of exposition in "signal's crawling through". |

**Run 2, concept-art prompt.** Brief: *the Juggernaut landing beside a Krew mech at the Foundry Belt Uplink at night.* [Transcript](runs/02-art-foundry-juggernaut/transcript.md). Passed in 1 round: **85.7 → 97.4**.

- **Before (85.7):** "Cinematic cyberpunk concept art ... hand-painted *crew* tags ... Neon pink and toxic cyan light cut through orange furnace glow ... high detail". Reasons: SG-02 **6** (retired word "crew"); SG-12 **6** (no owner for the pink and cyan, no State red, the Krew mech has no colour of its own); SG-14 **6** (no rounded torso, asymmetric bolt-ons or one big tool); SG-17 **6** (no sign of what the Krew wants at the Foundry Belt).
- **After (97.4, pass):** "Ink cyberpunk concept art, a comic page lit by neon: heavy brush outlines, hatched shadows, flat washes. ... The State's Juggernaut ... dark gunmetal, hard-angled and perfectly symmetric, ... hazard bands, many small red eyes glowing. Beside it stands a Krew mech, 8 m tall, rounded graphite torso, asymmetric bolt-on parts, visible repairs, one huge welding-cutter tool raised, pink and cyan neon tags. ... the State's smoking energy mega-factory ... a single sodium-orange street lamp. Neon is the only saturated light. ... No text, no lettering."

## How to run

```bash
npm run style:loop -- --kind comms --brief "Dz33 when the Uplink hack starts"
```

`npm test` includes `tests/tools/style-check.mjs`, which checks that known-bad text scores low with reasons, known-good text passes, and every rule is in the guide. Setup and backends: [README.md](README.md).
