# Critic: Hardlight UI redesign r2 (2026-11-13), ASSET-052 to 061

Checked against design/gdd.md, design/prototypes/hardlight.md, decisions/gdd-decisions.md (D86, D100, D102, D103, D105, D106, D107), lore/characters, lore/enemies, art/bible.md and the canon Breaker turnaround. Drafts are not canon. Brand: every logo shows a pink slashed zero (METR0NIKS), no brand fail. Mockup captions are annotations, not counted as on-image text.

Note to the caller: the brief says "middle-mouse marker is NOT called Ping; Ping is an ability". The docs say the opposite since GDD-D100 (decisions/gdd-decisions.md:14; design/gdd.md:105, 148; hardlight.md:52): middle click = Ping (crew marker), R ability = Trace, and the four abilities are Blackout, Decoy, Supply, Trace (gdd.md:533). I judged by the docs. If you meant otherwise, 056-d fails anyway (below).

Cross-cutting, not a fail by itself: every contract shows "+35" (055 a/c/d, 056-a, 060-a, 061 a/b). gdd.md:65 pays 15 x (1 + 0.10 x (level - 1)), so 18 at level 3 and 17 at level 2. Change the mock numbers. Part ranges on garage cards (plasma cutter 25 m, rail 70 m, shotgun 30 m) differ from gdd.md:335-337 (5 m, 31 m, 8 m); check they are display units.

## Key art

| File | Verdict | Reason |
| --- | --- | --- |
| 052 r2 full | fail | The two neon street signs print "#ff4f9a" and "#38e1ff" as text. No text on images (lore/style.md Banned; spec ASSET-052:34). Also the mech arms look swapped against the canon front view (cannon on the mech's right, art/characters/breaker/canon/turnaround-v1.jpg). Otherwise four people, good. Best candidate once the signs are retouched. |
| 052 r2 plate-back | fail | Big graffiti lettering on the back wall (text-like tags, hardlight-ink.md:102). Empty bay is otherwise clean. |
| 052 r2 plate-mid | fail (unusable) | Green screen, yet keeps shutter wall, roof and floor (needs hand masking). |
| 052 r2 plate-front | fail | Not a cut-out: the whole room with only Dao. |
| 052 r1-a | fail | Five people (a second Dao at the counter); spec says exactly four (art/specs/ASSET-052-title-diorama.md:32). Breaker arms match canon. This is the backdrop used by the 054, 056, 060 mockups, so those carry the fault. Score 0.7 otherwise. |
| 052 r1-b | fail | Same extra Dao; cannon on both arms (canon has the spike on one arm); letter-like wall tags. |
| 053 r1 underpass, freight-yard, smelter-row, glass-quarter; r2 terminus-yard | pass (0.8) | No people, no text, mech pink and slate with pink lens, red only on State things (barriers, lamps, drone), orange only as light or furnace. Notes: cannon sits on the image-right arm in every panel, canon front view has it image-left; the paper border and panel border stay in, crop or keep. Terminus-yard bottom band is busier. |

## ASSET-054 title
- a-poster-diorama: pass 0.85. kr0's pick. Names right (Spooky J, Dz33, Dao). Carries the five-person backdrop fault.
- b-clipboard: pass 0.75. Dao's line is in voice ("Bring it in").
- c-cover: pass 0.7. "Issue #3 Smelter Row" matches level 3 (Smelter Row is district 3). People hidden behind the button.
- d-confirm: pass 0.8. Good warning with the code in reach.
Best: a, with d for the Start over / Quit warning.

## ASSET-055 drop splash
- a-smelter: fail. "Heat wave: heat builds 20% faster"; GDD: "Heat drains 30% slower" (design/gdd.md:87).
- b-underpass-route: pass 0.85. Scrap storm text matches (gdd.md:89), Full combo matches (gdd.md:72), uplink inset uses the right word.
- c-dao-pitch: fail. "Reinforced: walkers +25% armour"; GDD: "Chunks break at 30% instead of 20%; collapse scrap doubles" (gdd.md:85). Dao's line itself is fine.
- d-glass: fail. Contract "Clean hands: no armour lost in wave 2" is not in the contract table (gdd.md:66-76; nearest is Untouchable, wave 3, 20%). Condition "Night shift: snipers on every roof" does not exist (Night, gdd.md:87; Sniper's nest, gdd.md:89).
Best: b.

## ASSET-056 garage
- a-refined: pass 0.8. Slot 3 locked by salvage crate matches D88. Labelled scrap, code with Copy.
- b-stations: pass 0.85. Crew match lore (Spooky J on the rack, Dz33 holo-table, Dao jobs).
- c-compare: pass 0.65. The "NOW: Minigun" card shows a rifle picture.
- d-netsight-table: fail. Lists Ping as a hand ability "middle click, free" and leaves out Trace; gdd.md:533 says four abilities Blackout, Decoy, Supply, Trace, and gdd.md:105/148 make middle click the Ping marker (D100). Hint line "1 2 3 cast, R is Trace" is right, so the ability grid contradicts its own hint.
Best: b, with a's always-visible hand.

## ASSET-057 HUD
- a-two-zones, b-reticle, c-gutter: fail (cheap fix). "WAVE 2/4"; the raid is 5 waves (gdd.md:528; critique README.md:14 says the HUD counts to 5). Otherwise good: a 0.8, b 0.8, c 0.7. Heat in sodium orange breaks "orange only as street light" (hardlight-ink.md palette), low score only.
- d-busy: fail. (1) Boss bar at 65% with "UPLINK 40% HOLD THE ZONE": the charge starts only when the wave 5 boss dies (GDD-D103; gdd.md:62). (2) "Overclock 8.2 s +30% fire"; D107: 15 s, x1.5 fire rate, x1.25 damage, x1.5 heat. (3) A four-legged spider labelled JUGGERNAUT; that is the Warden (lore/enemies/enemy.warden.md:16; gdd.md:495), Juggernaut is a gorilla-lope walker (enemy.juggernaut.md:24). (4) Comms says "Upl1nk", the name the redesign is removing.
- e-callouts: fail. "Condition -> Pause"; the sector condition's HUD icon stays (GDD-D86, decisions/gdd-decisions.md:28; gdd.md:80).
Best: a or b after changing 2/4 to 2/5.

## ASSET-058 uplink, extract, boss
- a-one-name: pass 0.85. UPLINK used throughout, Hold E, Enter extract, no Overtime.
- b-extract-stamp: pass 0.8. One stamp with a fuse matches D102 (6 s, press or timer). The ENTER key chip is scribbled and unreadable.
- c-boss-banner: fail. Three phase bars; bosses have one health bar (Juggernaut only has block and enraged, gdd.md:490), so this invents a phase rule. The banner says JUGGERNAUT over the four-legged Warden art.
Best: a (naming) plus b (stamp).

## ASSET-059 Netsight
- a-paper-cyan: pass 0.85. Tab closes, uplink shown, red State pictograms, ink and cyan.
- b-blueprint: pass 0.6. Glowing cyan type and flat indigo leave the "ink on paper" pillar; no Tab hint.
- c-inset: fail. A live round map with "hold Tab to grow it" replaces the rule that Tab toggles the overview map and keys cast at the map cursor (gdd.md:146, 259, 262; hardlight.md:50). No cursor to cast at.
Best: a.

## ASSET-060 pause and settings
- a-pause: pass 0.85. Contract, code, controls; Abandon raid exists in the build; keys right.
- b-settings (Sound): pass 0.8.
- c-interface: fail. "Text size" and "Reduced effects" are accessibility options; the GDD non-goals exclude them (gdd.md:23). Note D106 and the F8 toggle assume reduced effects exists, so kr0 should settle that before building.
- d-camera: pass 0.8. Chase, Far chase, Shoulder, Top-down match hardlight.md:60.
Best: a with b and d.

## ASSET-061 report
- a-comic-page: pass 0.85. Extract flow and bank right.
- b-receipt: pass 0.8. Left on the floor line matches the built report; Dao's line is a canon sample.
- c-destroyed: pass 0.85. Matches gdd.md:98 (lose raid scrap, back to level 1, keep parts and banked scrap).
Best: a (kr0's pick), c for death.

## Fails
ASSET-052 r2 full, plate-back, plate-mid, plate-front, r1-a, r1-b; ASSET-055 a, c, d; ASSET-056 d; ASSET-057 a, b, c, d, e; ASSET-058 c; ASSET-059 c; ASSET-060 c.
