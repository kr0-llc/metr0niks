# Critic: ASSET-063 r1 megacity day views and the dusk key (2026-11-14)

Brief: `feedback/synthetic/tech-artist/2026-11-14-lights-review.md` section 3a (day look, lines 54 to 63), section 3b (Dusk key, line 67; schedule, lines 73 to 80) and the proposed style wording in Open questions (line 117): "Day is the same comic on paper: cream key, violet shadow band, neon signs dim and unlit, lamps dark; neon is the only saturated light again once the boss lands." Spec: `art/specs/ASSET-063-megacity-day-views.md` (Look, lines 29 to 33). Prompts: `art/prompts/ASSET-063-megacity-day.txt`. Style: `art/style/hardlight-ink.md`, `art/bible.md`. These are drafts, not canon.

Canon compared:
- `art/levels/megacity/canon/avenue-canyon-v4.jpg`: rain, indigo wash, lit neon, a hologram ring, grey concrete barricades, biped red troopers and Bulwarks. The crew has four frames in the foreground: a twin-stack gunner, a hammer brawler, a jet frame and a shield frame, all with pink lenses.
- `art/levels/megacity/canon/black-market-street-v1.jpg`: a pink and sage round crew mech with twin exhaust stacks, a gatling arm, a drill-spike arm, one round lens and a pink fist-and-gear emblem. The image carries sign lettering.
- `police-walker/canon/turnaround-v2.jpg`: a quadruped bull with a gunmetal plow, a red eye slot and a red back strip, about 6.5 m (`lore/enemies/enemy.police-walker.md:19-20`).
- `riot-drone/canon/turnaround-v3.jpg`.
- `bulwark/canon/turnaround-v1.jpg`.
- `juggernaut/canon/turnaround-v1.jpg`: one colossal right fist, a small left arm, a bald deadpan head, a chest core, hazard bands (`lore/enemies/enemy.juggernaut.md:24`; `art/specs/ASSET-045-juggernaut.md:28`).

Method limit: my Bash is limited to the `rag`, `lore` and `art:find` scripts, so I judged colours, sizes and glow by eye on the 2000 px preview and did not sample pixels or zoom. The sizes below are estimates.

## 1: `art/drafts/ASSET-063/r1/avenue-day.jpg`: SHIP to the Review Desk (with notes)

| Check | Result |
| --- | --- |
| Ink style | **Holds.** Same camera and composition as canon v4, thick wobbly contour, flat washes, two bands, paper grain. The facades read pale lavender-white more than cream. The cream key is there but weak |
| Day wording | Sun drawn, cream, in the canyon gap. Sky gradient from deeper blue to a pale horizon haze. The clouds are small, pale and lightly outlined, with no clear blue underside. Long **violet shadows** fall toward the lens, slightly left. **Neon signs unlit**: the canon tubes are now pale pink and cyan line work, and the hologram ring is gone. **Lamp heads dark**, no lit windows, **no rain**, dry street |
| State reds | **Read.** Four red walkers and about 14 red riot drones stand out clearly against the pale city |
| Crew pink and cyan | Present: the pink lenses on the hammer, jet and shield frames, and the pink-cyan jet plume |
| Scale | Plausible. The walkers at the barricade line look slightly shorter than the 8 m crew frames once depth is allowed for, and the cars and trams agree |
| Units on model | **Walkers on model**: quadruped bull, gunmetal plow, hunched red plates. This is better than canon v4, whose walker slots hold bipeds. **Drones on model**: ducted rotors with hazard rims and one red eye. There are no Bulwarks, and no lasers (the prompt said "lasers kept small"; here there are none, so the fight reads paused). The crew frames are faithful to canon v4 |
| Stray text | The left vertical sign and the right cyan panel have glyph scribbles carried over from canon v4. They are not words, but they are borderline under `art/style/hardlight-ink.md:19` |
| Pink or cyan glowing in day | **Yes, the jet plume.** A saturated pink and cyan bloom at the bottom centre, the most saturated thing in the frame, against spec:32 ("accents, not glow") and wording line 117 ("neon is the only saturated light again once the boss lands"). The crew lenses glow too, but one glowing lens is canon crew design (`hardlight-ink.md:40`) |
| Helps the tech-artist | **Yes.** It is the direct A/B against canon v4 for the Day key: the unlit sign tubes as tinted line work (the 0.25 sign target), dark lamps, the violet shadow band, the paper tone |

Notes for kr0:
- **Red barricades.** The barricades at the avenue end are now red (the prompt asked for it, after lights review:63). Canon v4's are grey concrete. Red blocks right under red walkers merge the walkers' lower halves into one red band, which weakens pillar 3 (one silhouette, one colour block per unit; `hardlight-ink.md:11`). kr0 should say whether barricades are State red.
- **Sky.** The sky is only a thin slot between the towers. The clouds are too small to judge "cream, pen outline, blue underside" (lights review:59); use the street view for the clouds.
- **Sun direction.** The sun sits in front of the camera, but the crew's backs are lit cream: the light is not consistent. It is still usable as a mood, but not as the key direction (lights review:56 wants yaw -38 with shadows to lens-left).

Score 0.75.

## 2: `art/drafts/ASSET-063/r1/street-day.jpg`: SHIP to the Review Desk (with notes; the units are not reference)

| Check | Result |
| --- | --- |
| Ink style | **Holds**, and it is the strongest paper feel of the three: warm cream, grain, wobbly line, two-band washes |
| Day wording | **Best sky of the set:** a pale cream sun in a pen-outlined disc at about 40 to 45 deg, blue sky deep at the top and pale at the horizon, cream cumulus with pen outlines and blue undersides, which is exactly lights review:59. A violet shadow band under the viaduct. Signs unlit, lamp head (right) dark, dry street, no rain |
| State reds | They read, both small: one riot drone at mid-left and one walker beside the crew mech |
| Crew pink and cyan | Present: pink armour panels and a cyan visor |
| Scale | **FAIL (walker).** The walker overlaps the mech's legs from in front, yet it reaches only to about the mech's knee: about 2 to 2.5 m against canon's "about 6.5 m tall at the 8 m mech scale" (`lore/enemies/enemy.police-walker.md:19`; `hardlight-ink.md:53`). The 8 m crew mech against the pedestrians is acceptable |
| Units on model | **Walker:** the quadruped bull body reads, but its plow is not visible from this angle. **Drone:** on model. **Crew mech: off model** against its source, canon black-market-street-v1. The canon frame is round and pink-sage, with twin stacks, a drill-spike arm, a round single lens and the pink fist-and-gear emblem. The draft frame is a boxy grey and pink mech with a wide cyan visor screen, a gatling and a bare fist, and no stacks, drill or emblem. The prompt asked for "slate and pink with a cyan visor", so this is a new frame, not the canon one |
| Stray text | **Heavy:** "REPAIRS" x3, "SALVAGE", "TECH CHROME", Chinese lines, "SAD" on the right edge. The canon street carries the same signs, and the prompt invited them ("Signs may carry short Chinglish words only"). Both break `hardlight-ink.md:19` and `:98` (image-model lettering is never canon) and `art/bible.md:44`. The prompt line is the cause |
| Pink or cyan glowing in day | **The cyan visor** is a flat, saturated panel that reads as lit. It is mild, but it is the brightest colour in the frame. No neon glows |
| Helps the tech-artist | **Yes, for the sky.** It is the only view that shows the sky gradient, the cloud shapes, the sun disc and the ambient bounce (warm on the stalls, violet under the deck) large enough to pick colours from. It is not a gameplay camera |

Score 0.6. Ship it as **the sky and cloud reference** for the Day key. The desk note must say that the crew mech is not the canon black-market frame, that the walker is under scale, and that the sign lettering is placeholder.

## 3: `art/drafts/ASSET-063/r1/avenue-dusk-boss.jpg`: REROLL (the pick)

| Check | Result |
| --- | --- |
| Ink style | **Holds.** Same camera as v4, warm wash edge to edge, two bands |
| Dusk key wording | **Good as a key:** salmon-orange horizon at the vanishing point up to violet-indigo at the top, clouds gone indigo with pink rims, a warm orange key, long violet shadows, dry street. **Over-lit for t = 0.5:** every neon sign is near full glow and most windows are lit. The lights review schedule (lines 77 to 78) has signs at 0.25 to 0.65 and windows at 0.40 to 0.95, so at the midpoint signs are about half on and windows only starting. The draft reads more like t = 0.7. Lamp heads are barely on, which is right |
| State reds | **The Juggernaut reads**, thanks to its gunmetal and hazard bands. **The background units fade.** The red troopers and Bulwarks at the barricade sink into the salmon haze: red on orange loses the contrast that day and night both keep |
| Crew pink and cyan | Present: lenses and jet plume (glow is allowed at dusk) |
| Scale | The Juggernaut is about 3x the Bulwarks at the same depth, roughly 20 m. That fits "much bigger than the Krew's mechs" (`enemy.juggernaut.md:19`) |
| Units on model | **Juggernaut: FAIL.** Both arms end in the same colossal fist, symmetric. Canon has one giant right super-arm and a small left arm: "the small left arm stays tucked" (`lore/enemies/enemy.juggernaut.md:24`); "knuckle-walks on one colossal right super-arm; the left arm is small" (`art/specs/ASSET-045-juggernaut.md:28`); see `juggernaut/canon/turnaround-v1.jpg`. Head, chest core and hazard bands are on model. **Police walkers: FAIL.** The prompt asked for "red State police walkers" around the boss. The draft has the biped red troopers copied from canon v4, not the quadruped bull (`lore/enemies/enemy.police-walker.md:20`). Bulwarks with hazard shields are on model. Drones are on model |
| Stray text | Glyph scribbles on the right vertical cyan sign ("LIFE"-like) and a second vertical sign. Borderline, inherited from v4 |
| Pink or cyan glowing | Allowed at dusk; too much for the midpoint (see above) |
| Helps the tech-artist | **The colours, yes.** It is the only Dusk key image, and the sky and cloud colours are usable now. **The boss moment, no.** An off-model boss on the Review Desk invites kr0 to mark the wrong silhouette |

Score 0.45.

## Reroll pick (budget: 1): avenue-dusk-boss

This view needs the reroll most. It is the only Dusk key reference, its subject is the boss, and the boss's asymmetric arm is a fresh kr0 canon mark (2026-11-13). The two day views each have a clear use, and their defects are in background units or are carried over from canon.

Prompt fixes (pass `art/characters/juggernaut/canon/turnaround-v1.jpg` as the boss reference instead of, or with, concept-v1):
- "The Juggernaut is asymmetric: ONE colossal right super-arm ending in a giant fist planted on the ground like a gorilla's knuckles, and a SMALL left arm tucked against its chest. The two arms must not match. Hunched gorilla stance, round bald deadpan head, red core in the chest, hazard bands on the shoulders and the big forearm, red plates on dark gunmetal, as the attached turnaround."
- "Around the boss: red State police walkers that are hunched four-legged armoured bulls with a grey steel ram plow and a slot of small red eyes, as the attached walker sheet. Never bipeds. Bulwarks with hazard-banded riot shields beside them."
- "Halfway from day to night: neon signs only faintly lit, about half brightness, some still dark; only a few windows lit; street lamps just flickering on. The sky gives most of the colour, not the signs."
- "Keep the State units readable against the warm sky: put the boss and the walkers on the violet shadow side of the avenue, or rim their dark gunmetal edges so the red stays separate from the orange haze."
- Keep: same camera as `avenue-canyon-v4.jpg`, the salmon horizon to indigo top, the indigo clouds with pink rims, the landing dust ring, the four crew frames, no rain, no text.

If a second reroll is ever funded, use it on street-day:
- Drop "Signs may carry short Chinglish words"; use "blank sign boards, no letters".
- Pass the black-market mech: "the crew mech is the pink and sage round frame of reference 1, with twin exhaust stacks, a gatling arm, a drill-spike arm, one round lens and the pink fist-and-gear emblem".
- "The police walker is about 80% of the crew mech's height, its back reaching the mech's hip, with its plow facing the camera."

## For the tech-artist (Day and Dusk keys)

- **Day sky and clouds:** take them from street-day (sun disc, gradient, clouds with pen outlines and blue undersides).
- **Day street-level values:** take them from avenue-day (the sign tubes as tinted line work, dark lamps, the violet band, the paper).
- **Dusk:** take the colours from the dusk draft, but its sign and window levels are ahead of the lights review:77-78 schedule at t = 0.5.
- **Sun direction:** neither avenue view places the sun at yaw -38 with shadows falling to lens-left. Keep the direction from lights review:56, not from these images.
- **Jet plume:** the pink and cyan plume glows at full in daylight in both avenue views. If it is an emissive VFX in engine, it should follow the day suppression too, or kr0 should say it is exempt.

## Verdict summary

| View | Verdict | Score |
| --- | --- | --- |
| avenue-day | Ship to the Review Desk, with notes (red barricades merge with the walkers, the jet plume glows in day, the sky is too small for clouds, the sun direction is inconsistent) | 0.75 |
| street-day | Ship to the Review Desk as the sky reference, with notes (crew mech off model, walker about 2.5 m against 6.5 m, sign lettering) | 0.6 |
| avenue-dusk-boss | **Reroll (the one reroll)**: symmetric Juggernaut fists, biped walkers, neon over-lit for t = 0.5 | 0.45 |

## r2 re-check

The coordinator ran the dusk reroll with `juggernaut/canon/turnaround-v1.jpg` as a reference and my prompt fixes, and also the street-day fixes (still under the 150 CU cap). No rerolls are left. I judged both by eye, as in r1.

### `art/drafts/ASSET-063/r2/avenue-dusk-boss.jpg`: SHIP. It replaces r1

| Check | Result |
| --- | --- |
| Ink style | Holds. Same camera as v4 |
| Dusk key | Kept from r1: salmon horizon to indigo top, indigo clouds with pink rims, warm key, long violet shadows, dry street. **Windows fixed:** nearly all dark now, against most lit in r1. **Lamps fixed:** heads just warming. **Neon still ahead of t = 0.5.** The overhead tubes and vertical signs still glow pink and cyan near full, with some bloom. They are slightly calmer than r1, but not "about half brightness, some still dark" |
| State reds | **Fixed.** The walkers stand on the violet shadow sides of the avenue, and the red reads clearly against both the haze and the shadow. The boss reads |
| Crew pink and cyan | Present (lenses and jet plume; glow is allowed at dusk) |
| Scale | Juggernaut about 3x a walker, so about 20 m: fits "much bigger" (`lore/enemies/enemy.juggernaut.md:19`). Walkers against the crew look right for about 6.5 m against 8 m |
| Juggernaut on model | **Mostly fixed.** Hunched gorilla stance, the right super-arm's fist planted on its knuckles, the bald deadpan head, the chest core, the hazard bands. **Residual:** the left arm is smaller, but it is still a heavy plated forearm with a closed fist, hanging out, not the "small left arm tucked" of `enemy.juggernaut.md:24` and the canon turnaround (a thin arm with an open hand). The asymmetry reads; the tuck does not |
| Walkers on model | **Fixed.** Eight hunched four-legged bulls with gunmetal plows and red eye slots, as `turnaround-v2.jpg`. Drones on model. **The Bulwarks the prompt asked for are missing.** It is a minor omission |
| Stray text | The vertical signs still have glyph scribbles (left pink, right cyan), as r1 and canon v4. Borderline, not words |
| Helps the tech-artist | **Yes.** It is now usable for the dusk colours and for the boss moment. Read its sign level as about t = 0.65, not t = 0.5 |

Score 0.7. The desk note should say: "left arm not tucked; neon a step ahead of the midpoint; no Bulwarks".

### `art/drafts/ASSET-063/r2/street-day.jpg`: SHIP. It replaces r1

| Check | Result |
| --- | --- |
| Ink style | Holds. Warm cream paper, grain, wobbly line |
| Day wording | Cream sun disc, blue gradient, cream clouds with pen outlines and blue undersides, violet shadow under the viaduct, dark lamp head, no rain. **The clouds are smaller and thinner than r1's.** For cloud shapes alone, r1 is still the better sample in the drafts folder |
| Stray text | **Fixed.** All the boards are blank. The sign frames keep thin pink and cyan borders as unlit line work |
| Crew mech | **Fixed.** This is the canon black-market frame: round pink and sage body, twin exhaust stacks, one round lens, the pink fist-and-gear emblem, a gatling arm and a drill-spike arm |
| Pink or cyan glowing in day | None. The emblem and the sign borders are flat paint, and there is no visor |
| State reds | They read: one drone and one walker, both red against the cream and slate |
| Walker on model | **Fixed.** A four-legged bull with the plow facing the camera and a red eye slot, in front of the mech |
| Scale | **Note, not a fail.** Against the crowd, the walker is about 6 m, which is right. The crew mech is the outlier: about 2.5 to 3x the walker's height, so it reads as about 20 m, not 8 m (`art/style/hardlight-ink.md:52`, `art/bible.md:40`). The canon black-market-street-v1 frames the same mech at the same oversize, so the draft follows canon composition. If kr0 wants this image as an 8 m scale cue, it is not one |
| Helps the tech-artist | **Yes.** It shows the Day key at street level: the warm stalls, the violet deck shadow, unlit sign line work and a dark lamp |

Score 0.75.

### r2 verdict

| View | Verdict | Replaces r1? | Score |
| --- | --- | --- | --- |
| avenue-dusk-boss r2 | Ship, with notes (left arm not tucked, neon about t = 0.65, no Bulwarks) | Yes | 0.7 |
| street-day r2 | Ship, with notes (mech oversized against the crowd, as canon; clouds smaller than r1) | Yes | 0.75 |
| avenue-day r1 | Ship, with the r1 notes (unchanged) | n/a | 0.75 |

**Review Desk: avenue-day r1 (`art/drafts/ASSET-063/r1/avenue-day.jpg`), street-day r2 (`art/drafts/ASSET-063/r2/street-day.jpg`), avenue-dusk-boss r2 (`art/drafts/ASSET-063/r2/avenue-dusk-boss.jpg`).**
