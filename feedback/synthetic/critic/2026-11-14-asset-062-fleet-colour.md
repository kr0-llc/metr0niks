# Critic: ASSET-062 r1 State fleet colour study (2026-11-14)

Brief: `feedback/synthetic/tech-artist/2026-11-14-state-skins-art-request.md` (context: `2026-11-14-state-skins-review.md` beside it). Style: `art/style/hardlight-ink.md`, `art/bible.md`. These are drafts, not canon.

Canon compared: `art/characters/police-walker/canon/turnaround-v2.jpg` (hunched quadruped bull, gunmetal plow, red eye slot, red back strip, hazard on forelegs; `lore/enemies/enemy.police-walker.md:16`), `riot-drone/canon/turnaround-v3.jpg` (four ducted rotors with hazard rims, one red eye, four short legs), `rooftop-sniper/canon/turnaround-v1.jpg` (slate-leaning biped, three-lens head, hazard-edged shoulders, long twin-barrel rifle), `bulwark/canon/turnaround-v1.jpg` (red biped, shield with slit and two hazard bands plus a hazard foot, pistol in the free hand, red core on the back), `tick-drone/canon/turnaround-v1.jpg` (red sphere, one hazard belt, gunmetal lower band and eye housing, six red legs), `juggernaut/canon/concept-v1.jpg` (hazard bands on limbs). The Elite has no sheet; it is a walker with darker plates and a gold edge (`feedback/synthetic/tech-artist/2026-11-14-state-skins-review.md:20`; nav "Elite walker", `design/prototypes/hardlight.md:23`). In-game problem: `art/hardlight/playtest/2026-11-14-state-skins/02-bulwark-walkers-wave5.jpg` (walkers and the Bulwark read as one red over near-black, no hazard, no cream).

Method limit: my Bash is limited to the `rag`, `lore` and `art:find` scripts, so I judged hue shares and lamp colours by eye and did not sample pixels. Percentages below are estimates.

## A: `art/drafts/ASSET-062/r1/A-issued.jpg`: REROLL

| Unit | Silhouette | Colour placement | Notes |
| --- | --- | --- | --- |
| Walker | **FAIL.** Drawn as a huge biped brawler with arms, fists and a single round eye. Canon is a quadruped bull with a plow (`enemy.police-walker.md:16`). No plow, no eye slot, no back strip | Gunmetal joints, hazard on upper arms and shins, bone "02" stencil | About 70 to 75% red: at or over the cap (brief:50) |
| Riot drone | PASS. Ducted rotors with hazard rims, one red eye, legs | Red body, gunmetal rotors, hazard rims. No stencil | Red-dominant like canon |
| Sniper | Mostly on-model (three-lens head, hazard shoulders). The rifle is a short carbine, not the canon long twin barrel: a weapon change | Red plates, gunmetal legs. No stencil | OK |
| Bulwark | Shield, slit and bands on-model. **Added weapon:** a big two-handed carbine replaces the canon pistol | Hazard bands on the shield as canon. No stencil | Exempt from the 70% cap |
| Tick | PASS. Sphere, hazard belt, gunmetal eye housing, red legs | Matches canon. No stencil | About 65 to 70% red, borderline |
| Elite | **FAIL.** A humanoid biped in power armour holding a sidearm (added weapon); not a walker | Oxblood plates, thin gold edge, gunmetal joints: the treatment is right | Exempt |

- Lamps: **FAIL against brief:25.** Every lens is red. There is no amber idle lens next to the red one (only two tiny amber pips on the walker chest).
- Bone stencils: only the walker has one. The brief asks for stencils "in the same spots" on every unit (brief:25).
- Pink, magenta, cyan, teal: none on plates. The lens cores glow a hot pink-red, the same as the canon sheets. Watch this (brief:48); it is not a fail.
- Ink: holds. Thick contour, flat washes, two tones, no gloss.
- Labels: correct. Five units are `b8283c` and the Elite is `620a12`.

## B: `art/drafts/ASSET-062/r1/B-role-coded.jpg`: SHIP to the Review Desk (with notes)

| Unit | Silhouette | Colour placement | Notes |
| --- | --- | --- | --- |
| Walker | **PASS.** Quadruped bull, gunmetal plow, red eye slot, hazard on the forelegs: the closest of the three sheets to canon | Brick red hull, gunmetal plow and joints, bone "WP12" | About 60% red |
| Riot drone | PASS | Signal red body, hazard rims. No stencil | OK |
| Sniper | PASS. Long rifle, three-lens head, hazard shoulders | Oxblood, gunmetal legs, bone "SN45" | **The rifle's barrel crosses the Bulwark's chest.** The two units overlap, which breaks "each unit reads by silhouette" (`art/style/hardlight-ink.md` pillar 3) |
| Bulwark | On-model shield (slit, two bands, hazard foot). The pistol is hidden behind the sniper's rifle | Crimson, bone "BL27" | Exempt |
| Tick | PASS | Crimson, hazard belt, bone "TD09" | About 65% red |
| Elite | Partial. Walker hood, eye slot, plow and hazard on the forelegs, but drawn upright on two legs with fists, a hybrid of walker and biped | Oxblood, gold edge (a different treatment from the hazard, as asked), bone "EP01" | Exempt |

- Lamps: **FAIL against brief:26 ("same ratios as A").** All lenses are red; there are no amber idle lenses.
- Role reds: the labels are correct (walker `a63a34`, drone `d4303a`, sniper `8e1830`, Bulwark and tick `b8283c`, Elite `620a12`). **On the sheet, though, the walker, drone, Bulwark and tick are hard to tell apart.** Only the sniper (slightly darker) and the Elite (clearly oxblood) separate. The variant's premise is only partly visible.
- No pink, cyan or teal. The lens glow is the same as canon (watch).
- Ink: holds. Labels are on cream tags, correct.
- Stencils are on 5 of the 6 units (not the drone). This is the best match to brief:25 to 26.

## C: `art/drafts/ASSET-062/r1/C-slate-fleet.jpg`: REROLL (priority 1)

Its proportions depart from canon on purpose (brief:27), so I do not fail it for that. The silhouette breaks below are separate from the proportion change.

| Unit | Silhouette | Colour placement | Notes |
| --- | --- | --- | --- |
| Walker | **FAIL.** A biped with arms and a box head with a lens cluster. No plow, no quadruped body | Slate frame, crimson chest and shins, hazard on the chest, bone "01", amber beacon | About 55% slate: on the brief's 60/40 |
| Riot drone | **FAIL (added props).** Two open propellers on masts above the ducted rotors; canon has the four ducts only | Slate body, red face plate, bone "02" | Labelled `d4303a`. Role reds are B's idea, so this mixes the variables |
| Sniper | **FAIL (weapon removed).** No rifle, and the head is shortened | Slate-dominant, red chest, bone "02 03" | The canon is already slate-leaning, so the colour is fine |
| Bulwark | Changed. The red core with gears is on the chest (canon: exposed on the back). The shield has a hazard border instead of the canon's two bands. No pistol | Red-dominant as asked | The shield is about 90% one red; exempt |
| Tick | Mostly on-model, but the front three-quarter view shows the rear hex vent and **no red eye** | Slate legs, red dome, hazard belt | About 50/50 |
| Elite | **FAIL.** A biped with a box head and one lens, not a walker | Oxblood, gold edge, bone "62", hazard on the chest | Exempt |

- The sheet does not mark itself as a departure from canon (brief:27). That is acceptable: the Review Desk note can carry it, and the brief bans extra text on the image (brief:52).
- No pink, cyan or teal. The ink holds (it has the most visible watercolour bloom of the three, which is fine).
- Labels: "slate+hex" is readable and correct to intent.
- As drawn, the sheet cannot answer the review's open question ("are slate-leaning walker, drone and tick acceptable?", `2026-11-14-state-skins-review.md:72`). The walker, drone and sniper are not the canon bodies, so kr0 would be judging new robots, not a new palette.

## Best answer to "mostly red, one red for everything" while on-model

**B.** It is the only sheet whose walker is the canon bull. It brings back the gunmetal, the hazard and the bone stencils the game lost (compare the wave-5 frame), and it has a per-unit red. Its weak points are the lamps (no amber) and role reds too close to see. C breaks the red monotony harder, but not on-model.

## Reroll list (budget: 2, in order)

1. **C (slate fleet).** It tests the one open question and is unusable as drawn. Prompt fixes:
   - "Use the exact silhouettes of the attached canon sheets. The police walker is a hunched four-legged armoured bull with a grey steel ram plow on its face and a slot of small red eyes, never a biped. The rooftop sniper holds its long twin-barrel rifle across its body. The riot drone has exactly four ducted rotors with no open propellers or masts. The tick drone faces the viewer with its single red eye showing. The Bulwark's red core is on its back, not its chest; its shield has two horizontal hazard bands and a hazard foot, and it holds a pistol in its free hand. The Elite is the police walker body (four legs, plow) with deeper oxblood plates and a thin gold edge."
   - "One crimson `b8283c` for every red panel." This keeps C's only variable the slate share; drop the role reds from its labels.
   - "Small amber idle lenses beside one red lens on each unit."
   - "Keep every unit separate, with a gap between silhouettes."
2. **A (issued).** kr0 needs a true canon-ratio baseline, and A's walker and Elite are not canon. Prompt fixes:
   - The same walker, Elite and Bulwark-pistol lines as above, plus "the sniper's rifle is the long twin-barrel rifle from the canon sheet, not a short carbine."
   - "A cream stencilled number plate on every unit, in the same spot: the walker's flank, the drone's face plate, the sniper's shoulder, the Bulwark's chest, the tick's dome, the Elite's flank."
   - "Each unit has one amber `ff9a2a` idle lens beside its red lens."
   - "No unit is more than about 70% red: show the gunmetal belly, joints and legs."

If the art-director keeps to the brief's "rerolls of the best one" (brief:11) instead, spend the reroll on B with these fixes:
- "Amber idle lenses beside one red lens."
- "Push the role reds apart in value: the walker is a brown brick, the drone a bright signal red, the sniper a dark oxblood."
- "Keep the sniper's rifle clear of the Bulwark."
- "The Elite stands on four legs like the walker."

## Verdict summary

| Sheet | Verdict | Score (fit to brief and canon) |
| --- | --- | --- |
| A issued | Reroll (2nd) | 0.45 |
| B role-coded | Ship to the Review Desk, with notes (amber lamps missing, role reds too close, rifle overlaps the Bulwark, Elite is a hybrid) | 0.7 |
| C slate fleet | Reroll (1st) | 0.35 |

## r2 re-check

The coordinator spent both rerolls on A and C with the r1 fixes. No rerolls are left. Prompts: `art/prompts/ASSET-062-state-fleet-colour.txt`.

### A r2: `art/drafts/ASSET-062/r2/A-issued.jpg`: PASS (with defects for kr0)

| Unit | Silhouette | Colour placement | Notes |
| --- | --- | --- | --- |
| Walker | **Fixed.** Quadruped bull, gunmetal plow, red eye slot, hazard on the foreleg: matches `turnaround-v2.jpg` | Crimson hull, gunmetal joints and legs | About 65% red, under the cap. **No bone stencil** |
| Riot drone | PASS | Crimson body, hazard rims | A small cream plate on the top has unreadable two-line text, probably the hex again (see below) |
| Sniper | Head and shoulders on-model. **The rifle is malformed.** It is held upright and runs from above the head to the ground, with twin muzzles at both ends: it reads as two guns, or one gun twice the canon length | Red plates, gunmetal legs | **Hex as stencil:** the chest plate reads "e8dcc4", and a second small plate on the shoulder looks like the same |
| Bulwark | **Fixed.** Pistol in the free hand; the shield has its slit, two bands and a hazard foot | Crimson, gunmetal belly | **Hex as stencil:** the chest reads "e8dcc4" |
| Tick | PASS. The eye shows | Matches canon. No stencil | About 70%, at the cap |
| Elite | **Fixed.** The walker body with deeper oxblood plates and a thin gold edge, plow and hazard on the forelegs | As the brief asks | The tick stands in front of the Elite's foreleg: a slight overlap |

- **Lamps: still all red.** There is no amber idle lens on any unit, so brief:25 is still unmet.
- **Hex written as a stencil** ("e8dcc4", the bone stencil colour) on the sniper and the Bulwark, probably also the drone. The brief allows text only in the labels (brief:52) and wants number plates (brief:19). The model took the hex as the stencil's content. This text cannot go into a texture as is.
- Stencils: there is none on the walker, tick or Elite, so "the same spots on every unit" is not met.
- No pink, cyan or teal on plates. The lens glow is the same as canon. The ink holds. Labels are correct (`b8283c` x5, Elite `620a12`).

### C r2: `art/drafts/ASSET-062/r2/C-slate-fleet.jpg`: PASS on silhouettes, FAIL on its own premise

| Unit | Silhouette | Slate-dominant as brief:27 asks? | Notes |
| --- | --- | --- | --- |
| Walker | **Fixed.** Canon quadruped with plow | **Overshoots.** About 85% slate: red only in the eye slot, a back strip and thin trim, with no red panels or red face plate | Over the about-70% one-hue cap (brief:50), on slate this time |
| Riot drone | Fixed. Four ducts, no masts | **No.** Red body, about 65% red, the same as A | The label says "slate+b8283c" |
| Sniper | Fixed. Long twin-barrel rifle, held diagonally like canon | **No.** Red chest, thighs and shins, about 55% red: redder than the canon sniper, which is already slate-leaning | The label says "slate+b8283c" |
| Bulwark | Fixed. Pistol, two bands, hazard foot, no core on the chest | Red-dominant, as asked | **Hex as stencil:** "e8dcc4" on a plate on the shield's black band |
| Tick | Fixed. The eye shows | **No.** All red with a hazard belt, identical to canon and A | The label says "slate+b8283c" |
| Elite | Fixed. Walker body, oxblood, gold edge | Red-dominant, as asked | OK |

- **Answer to the coordinator's question: no.** C r2 makes only the walker slate-dominant. The drone, sniper and tick are red-dominant, and their labels claim "slate", so the labels misdescribe the drawing. In effect C r2 is A with a slate walker.
- It is still worth showing: a slate walker beside a red Bulwark and Elite is the case the wave-5 frame needs (the walkers are what crowd the screen). But kr0 cannot judge a slate drone, sniper or tick from this sheet. Only C r1 shows those (in slate), on off-model bodies.
- Lamps: all red, no amber. No pink, cyan or teal. The ink holds.

### Defects kr0 should know when marking

1. **No sheet has amber idle lenses** (A r2, B r1, C r2). The "free note on lamp amber" (brief:56) has nothing to look at; the tech-artist must mock it in engine.
2. **A hex code is written as a stencil:** "e8dcc4" on A r2's sniper and Bulwark (and probably the drone) and on C r2's Bulwark shield. Read them as "a cream number plate goes here"; the text must not be copied into textures.
3. **C r2's labels claim slate on the drone, sniper and tick, which are drawn red-dominant.** Only the walker answers the slate question, and it overshoots to about 85% slate.
4. **A r2's sniper rifle is malformed** (twin muzzles at both ends, ground to above the head).
5. **B r1's notes still stand:**
   - no amber;
   - the role reds are hard to tell apart except the sniper and Elite;
   - the sniper's rifle overlaps the Bulwark;
   - the Elite is a biped hybrid.
6. **Stencils are not consistent:** A r2 has none on the walker, tick or Elite.
7. The silhouettes are now on-model on A r2 and C r2. kr0 can compare A r2 and C r2 unit by unit, because their bodies match.

### r2 verdict

| Sheet | Verdict | Score |
| --- | --- | --- |
| A r2 | Ship. It replaces A r1 (walker, Elite and Bulwark fixed) | 0.65 |
| C r2 | Ship. It replaces C r1 (on-model). Its desk note must say that only the walker is slate | 0.5 |

**Review Desk: A r2 (`art/drafts/ASSET-062/r2/A-issued.jpg`), B r1 (`art/drafts/ASSET-062/r1/B-role-coded.jpg`), C r2 (`art/drafts/ASSET-062/r2/C-slate-fleet.jpg`).**

## r3 re-check (2026-11-15): kr0's "fix" on A r2

kr0's note: "Add a little variety too use a white in there too. It's too red all the time. Looks good though. Include the juggernaut in the art for review." Both sheets are built from A r2. The Juggernaut is checked against `art/characters/juggernaut/canon/turnaround-v1.jpg` and `lore/enemies/enemy.juggernaut.md`. As before, colour shares are by eye.

### Juggernaut (both sheets)

- **On-model parts:** the round bald deadpan head (`enemy.juggernaut.md:24`), the red chest core with two vent grilles, red armour on gunmetal, and one giant fist with a small other arm.
- **Wrong arm (FAIL point on both sheets).** Lore puts the giant fist on the **right** arm, with "the small left arm tucked" (`lore/enemies/enemy.juggernaut.md:24`). The canon front view agrees: the big fist is on the viewer's left. On both r3 sheets the unit faces the viewer and the giant fist is on the viewer's right, so it is the Juggernaut's **left**. The small arm is not tucked either: it reaches out with an open hand.
- **Symmetry:** on both sheets one shoulder is white and the other red. Government machines are "issued, symmetric" (`art/style/hardlight-ink.md:10`, `:46`), and the canon sheet has matching red shoulders.
- **Hazard bands:** the canon has hazard bands on both shoulders and on the big forearm.
  - W1 drops **all** of them.
  - W2 keeps them on the white shoulder and the big forearm, but not on the red shoulder.
- Placement: on both sheets the Elite stands in front of the Juggernaut's legs, so the two silhouettes overlap.

### W1: `art/drafts/ASSET-062/r3/W1-white-trim.jpg`: PASS with defects (score 0.6)

| Unit | White | Other notes |
| --- | --- | --- |
| Walker | Hood stripe, **plow** and one foreleg panel. The plow is a "steel ram plow" in canon (`lore/enemies/enemy.police-walker.md:16`); painting it bone changes a material read, not just a trim | On-model. Red stays dominant (about 65%) |
| Riot drone | Top deck | **Fake text:** a cream plate with a block of model-written pseudo-lettering |
| Sniper | Head and chest | **Fake text:** a stencil like "SNIZEK" on the chest. The rifle is now one long twin-barrel rifle held upright (the r2 double-ended defect is gone), but it is still upright, not diagonal like canon. A **soft white smear** (gradient) by the hip breaks "flat washes, no gradients" (brief:11). The Bulwark's shoulder overlaps the sniper |
| Bulwark | Helmet, and a white band on the shield in place of the canon black middle band | **Fake text:** a word-like stencil on the chest. Pistol on-model |
| Tick | Top of the dome, about 35% | On-model. It overlaps the shield and the Elite's leg |
| Elite | Plow | Oxblood, gold edge, on-model |
| Juggernaut | Head (canon bone) and one shoulder | See above: wrong arm, asymmetric, no hazard |

- **Against kr0's note:** it is less red all the time. White appears in the same top-light spots on every unit, which reads as an issued livery: "a little variety" that keeps the A r2 look kr0 liked. The white is warm bone with ink shadow, not the cool grey-white shells of the old look. It does not read as the old look.
- **Text:** no hex codes now (the r2 "e8dcc4" defect is fixed). Pseudo-words on the drone, sniper and Bulwark replace them. Model-drawn lettering is banned (`art/style/hardlight-ink.md:19`, `:98`). Read them as "a plate goes here".
- **Lamps: still all red, no amber idle lens** (third round in a row, brief:25).
- Labels: names only; the role hexes are gone (brief:11 asked for them). All five units share one red, so nothing is lost for kr0, but the label strip no longer states the colours.
- No pink, cyan or teal on plates. The ink holds, apart from the sniper smear.

### W2: `art/drafts/ASSET-062/r3/W2-rank-white.jpg`: PASS with defects (score 0.55)

| Unit | White | Other notes |
| --- | --- | --- |
| Walker | Hood stripes. Bone "1" number stencil: a real number, the only clean stencil across all rounds | The plow stays gunmetal (canon). On-model |
| Riot drone | Top deck | On-model, no text |
| Sniper | Head pale grey, rifle stock white; the body is now **gunmetal-dominant, with red only on the shoulder plates and eyes** (about 10% red) | Canon has red chest, thighs and shins. Grey body with a pale head is **the closest any unit has come to the old grey-white shells** (brief:51). The rifle is single, twin-barrel, held upright (OK) |
| Bulwark | **The body armour is mostly white** (about 60% of the body). Red only on the shield, visor and lamps | Canon Bulwark armour is red. With the shield it still reads State, but **from behind (no shield) it would read white-grey**, which is the old look kr0 flagged. Pistol on-model |
| Tick | Small top stripe and a lower panel | On-model |
| Elite | **A white bristle crest** on the back | **Added prop (FAIL point):** it changes the silhouette (brief:52), and it reads as hair or plume, organic, not issued hardware (`art/style/hardlight-ink.md:46`) |
| Juggernaut | Head (canon bone) and one white shoulder with a hazard band | See above: wrong arm, asymmetric, keeps 2 of its 3 hazard bands |

- **Against kr0's note:** it is less red, and more so than W1. But it is not "a little" variety: the white takes over whole units (Bulwark, sniper). "White marks role" does make the sniper and Bulwark easier to tell apart, but it moves two units off their canon colours, and the Bulwark's body flirts with the old grey-white look.
- **Text: clean.** Only the "1" on the walker, no pseudo-words, no hex.
- **Lamps: still all red, no amber.**
- Labels: names only, no hexes (as in W1).
- No pink, cyan or teal. The ink holds.

### Which better answers the note

**W1.** kr0 asked for "a little variety" with white and said A r2 "looks good". W1 adds white as a trim in the same places on every unit and keeps every body's canon colour. W2 answers "less red" harder, but it repaints the Bulwark and sniper and adds a crest prop, so it goes past "a little" and near the old grey look. W2's useful idea is the clean bone number on the walker; that is a note for the tech-artist's `StatePalette`, not a reason to prefer the sheet.

### Defects kr0 should know when marking r3

1. **The Juggernaut's giant fist is on the wrong arm on both sheets** (its left; lore says right, left tucked, `enemy.juggernaut.md:24`). One white shoulder breaks the State symmetry, and W1 has no hazard bands on the Juggernaut.
2. **Still no amber idle lenses**, on any sheet in any round.
3. **W1 has model-drawn pseudo-text** on the drone, sniper and Bulwark. The hex text from r2 is gone.
4. **W1 paints the walker's and Elite's steel plow bone.** W2 keeps it gunmetal.
5. **W2's Elite has an added white crest prop.** W2's Bulwark body and sniper drift toward the old grey-white shells.
6. Units crowd: the Elite overlaps the Juggernaut, and the tick overlaps the shield and the Elite (W1 also overlaps the sniper and the Bulwark).
7. The labels dropped the hex codes.

No sheet fails outright: every failure point is on one unit or a detail, so no reroll is needed for the desk. If a reroll is ever spent, it is on W1:
- "Juggernaut: giant slam fist on its right arm, small left arm tucked; both shoulders the same colour with hazard bands on both shoulders and the big forearm."
- "Steel plow stays gunmetal."
- "Number plates show plain digits only."
- "One amber lens beside the red one."

**Review Desk (r3): W1 (`art/drafts/ASSET-062/r3/W1-white-trim.jpg`) first, W2 (`art/drafts/ASSET-062/r3/W2-rank-white.jpg`) beside it.**
