# GDD review: Hardlight merge (design/gdd.md, Nov 15 2026)

Reviewer: gdd-designer (critique mode, no edits to gdd.md). Spot-checked against `HlTune.cs`, `Parts.cs`, `RulesProfile.cs`.

## Summary

The merge is strong. It has a clear pillar set, a single ruleset, a readable raid flow, and complete part, Netsight and Juggernaut tables. The doc is nearly free of decision-log language. The weak spots are a few under-specified rules (heat, hand slots, scrap formula, level growth), broken links, and a handful of small contradictions. The most important fix is the heat section, because the doc uses "heat" for both a part stat and the live meter. Spot checks passed: the 1.75 price scale reproduces every part price (shotgun 25 to 44, rail 110 to 192, cold-fusion 140 to 245); the zone is 45 m over 9 s; Bandwidth gains, the Juggernaut health ladder and the 6.5 m mech all match the code.

## 1. Contradictions and number disagreements

| # | Sev | Where | Problem | Fix |
|---|---|---|---|---|
| 1.1 | High | 8 Mech stats vs 6 Heat | "Heat" means the part stat (base 100, parts +15 / -33) and the live meter (0 to 100). The drain formula `20 x (1 + (100 - heat) x 0.015)` is ambiguous about which it uses. Read as the meter, it drains faster when cool and slowest at 100, which looks odd. "A part's heat stat scales heat gain and drain" gives no formula. | Rename the stat "Heat rating" (or "Cooling"), keep "heat" for the meter. State the gain and drain formulas in terms of the rating, and confirm the meter/stat reading against code. Say plainly that a positive part change is worse (hotter). The table currently only implies it with "runs hotter". |
| 1.2 | Medium | 7 Abilities | "Every pilot starts with Blackout and Decoy and two open slots; Supply and the third slot are locked" contradicts "the hand has three slots". It is unclear whether the start is 2 open slots filled by 2 abilities, or 3 slots with 2 locked. | Rewrite: "A hand holds up to three abilities. You start with two slots, filled by Blackout and Decoy. A salvage crate can unlock Supply or the third slot; Supply needs the third slot to be fitted alongside the other two." Also state what the "hand picking" choice is while only two abilities exist. |
| 1.3 | Medium | 4 Waves vs Glossary "Wave" | Glossary says "the next starts 3 s after it is cleared". That is false for wave 4 (opens extraction) and wave 5 (zone charges). | "Waves 1 to 3 are followed by the next wave after a 3 s breather." |
| 1.4 | Medium | 4 Bands, Twists, Glossary "Band" | "Wave N lands in band N" is stated as a rule, but wave 5 lands around the terminal and the twists "Deeper insertion" and "Wave 4 elsewhere" break it. | Add "except wave 5 (around the terminal) and where a twist moves it". Define what "one band further on" means for wave 1 and the insertion. |
| 1.5 | Medium | 4 Levels vs 12 Juggernaut | "+20% per level above 1" reads as compounding. The Juggernaut ladder (810, 1,071, 1,224, 1,377) only works as linear: 900 x (1 + 0.2 x (L-1)) x ease. Level 3 compounding would be 1,102. | State "each level adds that percentage of the level-1 value (linear, not compounding)". The same applies to +35%, +15%, +10%, +8% and +20% scrap. |
| 1.6 | Medium | 11 Economy | The Elite appears twice: the table gives "1.5 x its walker's cubes" and the payout formula also multiplies by "Elite". The Juggernaut row "x 2 and x its level ease" is unexplained (x2 for what?). It is also unclear whether "half cubes for a normal kill" applies to the boss and collapse cubes. | Give one worked example (e.g. level 3 Elite walker killed by a Perfect at x3 combo) and state which rows are exempt from the half/double rule. |
| 1.7 | Low | 6 Armoured, Parts, Damage order | "Armoured take half from minigun and shotgun; rail rifle and plasma cutter ignore armour" while Damage order step 10 only covers "non-piercing light gun". The plasma cutter is a heavy-arm weapon and has no step. Heavy hits, mortar and the vent are not stated as full damage vs armour. | Change step 10 to "x 0.5 for the minigun and shotgun against an armoured enemy" and add "all other weapons ignore armour". |
| 1.8 | Low | 5 Controls vs 7 | "R: Trace, always available" and "Tab opens the map; 1 to 3 cast" is fine. "Esc: Pause (solo) or close the map" conflicts with 14 "co-op never pauses; Esc shows the pause screen". | Say once that Esc closes the map first, and that in co-op the pause screen is an overlay. |
| 1.9 | Low | 4 Extract vs 14 | Extract says "Every living mech extracts". 14 says a pilot who is down at extract counts as a death. It is not said whether a downed mech can still extract. | One line: "A downed mech is left behind; its pilot takes a death." |
| 1.10 | Low | 1 Overview vs 4 | The overview says "hold the ground until the Krew can pull you out", but the zone only charges after the Juggernaut dies (or wave 5 clears). | "Bring down the Juggernaut, then hold the zone while the node charges." |

## 2. Missing or unclear (cannot be built from the text)

| # | Sev | Where | Gap | Fix |
|---|---|---|---|---|
| 2.1 | High | 6 Heat | No per-shot heat for the minigun, plasma cutter or buster. Dash and jet heat is stated (10 each) but Strider's "half the heat" is not tied to it. Overheat lock rules are fine. | Add a heat-per-use column to the Parts table, or a small "Heat costs" table. |
| 2.2 | High | 11 Economy | There is no income target. The doc says "income is kept low so that buying a part stays earned" but gives no expected scrap per raid, total price of all parts (~2,000+), or how many climbs it takes to own everything. | Add "Pacing targets (proposed, owner kr0)": scrap per level-1 raid, per full climb, and the number of climbs to a full garage. |
| 2.3 | Medium | 4 and 3 | No target raid duration or climb duration (minutes). Without it, "fast, arcade-like" cannot be checked. | One row: "Raid length target: TBD (kr0); a full climb: TBD". |
| 2.4 | Medium | 4 Contracts | "A contract the district can't support is not drawn" has no criteria. The twist "Wave 4 elsewhere... on the overpass deck" implies bands have decks. | List support conditions (e.g. at least N spans, N blocks). |
| 2.5 | Medium | 14 Revive | The revive "payer" is the living pilot with the most scrap, so a poorer pilot may be locked out. There is no stated rule when both are equal, or when the downed pilot's wallet could cover it. No timer on the downed state. | State tie-break and whether the downed pilot waits indefinitely. |
| 2.6 | Medium | 10 Pods | Salvage crate "only one crate item per climb: once one is extracted, the rest of that climb has no crate". The crate is a major progression source, but the item pool and the "free part, not fitted" rule are not tied to the price list. | Say which parts a crate can give (any unowned part?) and how a crate part counts toward Wear. |
| 2.7 | Medium | 8 Wear | "Wear cuts every stat change that helps you by that percentage". What about stat changes that hurt (weight)? Does wear affect weapon damage? Percentage of the stat change or of the total? | One worked example (e.g. Rail rifle at 50% wear: power +7.5). |
| 2.8 | Medium | 12 Enemies | Sniper, tick drone, Bulwark and drone numbers do not state damage-to-mech after level scaling, or sniper count by level cap. Elite health "double its walker's" is not computed. | Add a damage column and an Elite row (320 at level 1). |
| 2.9 | Low | 8 Upgrades | "Mk I/II/III" is used for weapon upgrades, Netsight upgrades and Reactor names. A new reader will conflate "Reactor Mk2" with a Mk II upgrade. | Rename upgrade tiers to "Level 1/2/3" or the reactors to "Reactor I/II/III". |
| 2.10 | Low | 14 | Disconnect, host leaving and late join are only touched by "a pilot who leaves takes a death". Host migration is not stated (either "the room ends" or not). | One line on host leaving. |
| 2.11 | Low | 15 Accessibility | Accessibility is only in the non-goals ("no remappable keys or colour-blind modes yet"). Pink/cyan pilot identity relies on colour. | Add an "Accessibility" bullet: what exists (tips, camera views, volume) and what is planned. |
| 2.12 | Low | Header | No owner per section (art, audio, engineering review) and no Open questions block in the file. Open questions live in a separate doc. | Link `open-questions.md` from the top. |

## 3. Decision-log or technical language still in the GDD

| # | Sev | Where | Text | Fix |
|---|---|---|---|---|
| 3.1 | Medium | 4 Waves "Drop-in" | "enemies drop one every 0.8 s" and "The last few... drops in again near the mechs" is design, but "Hold 6 s ... stuck for 6 s" is AI plumbing. | Keep rules the player feels; move the stuck-timer detail to the TDD. |
| 3.2 | Medium | 16 Feel | "Presentation only; it never pauses the game, so co-op stays in step." is an implementation reason. Also "hard caps" (twice). | "Feel effects never slow or pause the game." Remove "so co-op stays in step". |
| 3.3 | Medium | 6 Ring | "The windows are times, so they hold at any framerate, and the grade stamp lands on the release." | Move to the TDD. |
| 3.4 | Medium | 13 District and 13 Destruction | "blocks grouped into chunks", "Street chunks are 12 m, upper 8 m", "Guarantees: every district passes the same checks" are generator/engine detail. | Keep "chunks break as one piece, breach fits a mech"; move sizes and validation checks to `level-design.md`. |
| 3.5 | Low | 7 and 5 | "map cursor", "braces", "Time never slows" are fine. "Brace" glossary line is fine. "the map holds for a beat" is vague but not technical. | None. |
| 3.6 | Low | 1 and Links | The intro points to decision history, TDD, build spec. This is acceptable as pointers. Keep it, but check no decision ids (GDD-Dn) creep into the body. None found. | None. |
| 3.7 | Low | 5 and 15 Settings | Key names and camera views are fine for a game with one build. "saved on this device" and "resume code" are borderline implementation. | Fine as player-facing behaviour. |
| 3.8 | Low | 17 Art | Hex colours and "indigo, sodium lamps" are art direction, which the user asked to include. | None. |

## 4. Clarity and structure

| # | Sev | Where | Problem | Fix |
|---|---|---|---|---|
| 4.1 | High | Links, header | `backlog.md` does not exist in `design/` yet (checked). `legacy/block-gdd.md` does not exist; `design/legacy/` holds `voxel-gdd.md` and `voxel-tdd.md`. The intro, section 19 and Links all depend on the backlog. | Create `design/backlog.md` before merging, and fix the legacy link to `legacy/voxel-gdd.md`. |
| 4.2 | Medium | 4 | Section 4 is a very long block (waves, extraction, levels, contracts, death). Extraction sub-bullets nest three deep. | Split into "4 Raid flow", "5 Levels, contracts and conditions", "6 Death, victory and the climb". A numbered step list for the extraction would scan better. |
| 4.3 | Medium | 3 vs 4 | The core loop is the right shape, but the "Title -> briefing -> ..." arrow line duplicates it and is hard to scan. | Delete the arrow line, or make it a diagram in the appendix. |
| 4.4 | Medium | Pillars | Pillars 1 and 2 are strong. Pillar 3 ("Drive in real time, hit on the beat") and pillar 5 ("Lose the run, keep the garage") are good. Co-op has no pillar, yet 14 and the Tandem rule are major. | Add "Two mechs, one fight" or fold it into pillar 3, so co-op content traces to a pillar. |
| 4.5 | Low | 7 | The Bandwidth table and ability table are fine. Cost column "40 / 34 / 28" is compact and good. | Keep. |
| 4.6 | Low | 8 Parts | The "six checks" paragraph reads as a design process note, and "five synergy lanes" are never defined anywhere else. | Move it to the part-design guide, or add one line per lane in the glossary. |
| 4.7 | Low | 19 | Content counts are complete. Add counts for rarities (Common/Rare/Epic) and key lore ids per section. | Add one row. |
| 4.8 | Low | Glossary | Missing: Bulwark, Decoy, Blackout, Overclock, Field repair, Revive, Mk. | Add one line each. |
| 4.9 | Low | Header | No changelog (acceptable, since decisions live in the log). A one-line "Last merged" would help trust. | Keep "Updated Nov 15, 2026" and add "(Hardlight merge)". |

## 5. Design risks to flag to kr0 (flag only)

1. **Wave 5 is the harshest moment and has the least safety net.** There is no revive once wave 5 starts, a downed pilot at extract takes a death, and death resets the whole climb to level 1. A level 5 wipe costs five raids of progress. Watch the quit rate after the first reset, and whether "keep the garage" feels like enough compensation.
2. **Onboarding versus a long first raid.** There are no tutorial screens, and the player must learn the timing ring, the combo, Netsight, pods, the terminal hold and the zone. Wave 1 is gentle (6 s no-fire), but the heavy weapon's ring and the Netsight map are the real learning curve. Worth a first-time-user test before more content.
3. **Netsight Bandwidth is scarce.** A good raid earns 4 to 6 casts, the only passive source is Perfects, and the antenna is the only boost. A pilot who rarely lands Perfects gets almost no Netsight, and the "city is a weapon" pillar partly depends on it. The standing-still combo drain (the zone hold) also penalises the Perfect-based economy exactly during the boss fight.
4. **Economy ceiling and sinks.** The price list totals roughly 2,000 scrap (with upgrades more), against low per-raid income, so most of the garage is out of reach in one climb, but a death costs the raid's scrap. Trickle is half-scrap by design. The crate (once per climb) is a large swing. Without pacing targets (finding 2.2) this cannot be judged.
5. **Co-op depends on host seed and level.** The room plays "never above the highest level every pilot has reached", but each pilot keeps their own climb. A level 1 player can bring a Level 5 partner's build to a lower room, and one pilot's death resets only their own climb. Check that Tandem, shared contracts and the wallet rules do not let a strong pilot carry a new one past level 5 gating.

## Strengths

- Pillars are distinct and each traces to a system (parts, destruction, ring, extraction scrap, climb loss).
- Numbers are present nearly everywhere, with edge cases (low-heat lockout, Blackout on bosses, zone with nobody inside).
- The damage order list is exactly the kind of rule two engineers would build the same way.
- The Juggernaut section is complete and readable; the ease table is clear.
- Backlog, TDD and decision links keep the GDD about the game as played.

## Questions for kr0

1. Heat: is a higher heat stat on a part always worse? Which reading of the drain formula is correct?
2. Target raid and climb length, and target scrap income per raid?
3. Should co-op get a pillar? Can a downed pilot extract with the team?
4. Should wave 5 allow a revive, or a different safety net, before the climb resets?
