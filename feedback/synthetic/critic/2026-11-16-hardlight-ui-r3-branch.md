# Critic: Hardlight UI round 3 (2026-11-16), ASSET-069 to 068

Checked against kr0's marks `feedback/human/2026-11-16-review-desk-marks.md:10-17` (art-asset-052, 056, 057, 059, 061), `design/gdd.md` (Netsight 215-246, Garage 311-320, Co-op 418-432, Interface 434-446, Death 121-128, Contracts 97-120), kr0's garage rules `research/2026-11-13-hardlight-ui-review/README.md:102-104`, GDD-D115 (Proposed, `decisions/gdd-decisions.md:7`), the build plan and its Open for kr0 list (`BOARD.md:342-381`), `art/style/hardlight-ink.md:23-35`, `lore/style.md:30`, `lore/characters/char.dz33.md`, and the canon UI frames in `art/ui/canon/`. Drafts are not canon. The captions along the bottom of each frame are notes, so they don't count as on-image text. The METRØNIKS logo uses the slashed zero that kr0 kept on ASSET-054 a, so the brand rule is not broken.

All 22 frames are hand-made HTML over real captures or canon art, with no image model and 0 credits. The two fails are a colour-rule break (064 d) and a naming break (065 d). One more fail (068 b) is model lettering left on canon concept art. Everything else passes with fixes, and kr0 picks from every pass.

## Cross-cutting (not a fail by itself)

1. **WAVE 5/5 in every HUD frame (064 a to e).** GDD-D115 (6) counts "WAVE n/4" for waves 1 to 4 and names wave 5 by the Uplink beats. It lists "WAVE n/5 with a wave-5 label" as the rejected alternative (`decisions/gdd-decisions.md:7`; plan `BOARD.md:362`). D115 is still Proposed, and today's GDD (`design/gdd.md:438`) allows "wave and enemies left". Fix: show the frames at wave 3 ("WAVE 3/4 · 6 LEFT"), or put the wave-5 frames under an Uplink beat (DROP THE JUGGERNAUT) instead of a counter.
2. **Heat is amber.** In the ink palette, sodium orange is "Street light only" (`art/style/hardlight-ink.md:33`). The plan says heat is "ink that warms toward pink near lock" (`BOARD.md:359`). Fix: re-tint the heat fill, or record amber as a working UI exception on kr0's word.
3. **Combo placement.** `design/gdd.md:438` says "the combo sits beside the heat bar". In a, b, d and e the combo is top right, and c drops it. Fix: move the combo beside heat, or add the move to D115's Interface text.
4. **Save code format (065 e, 067 e).** The mock codes "HL3-7KQ2-M9XA" and "HL4-2PXQ-R7TB" can't exist. Every code starts "HL1-" (format version, not level: `unity/Assets/Core/Campaign/CampaignCode.cs:16`) followed by a base64url body of roughly 60 or more characters (lines 8-11, 45). A card sized for 12 characters will overflow. Fix: mock it with a real-length "HL1-…" string (wrapped or ellipsed, Copy as the main action).
5. **District names (067 a, b, e).** "Smelter Row" is printed as a fixed name. NC-4 and NC-5 are still open for kr0, and the plan adds no fixed names (`BOARD.md:348`, `BOARD.md:380` item 5). Fix: show the name as coming from `DistrictName(level)` and label it as pending, or drop it.
6. **Contract stamp colour (067).** The JOB DONE stamp is teal-green, which isn't in the ink palette (`art/style/hardlight-ink.md:23-35`). The canon pause uses a yellow note for the contract. Fix: use cyan, pink or the canon yellow.
7. **Title links (068).** "NEW CLIMB · PLAY WITH A FRIEND · SETTINGS · RECORDS · QUIT" follows the GDD (`design/gdd.md:436`). The plan's S1 title, though, reads "NEW CLIMB · CO-OP · SETTINGS · QUIT" with Records out of scope (`BOARD.md:347`, `BOARD.md:379`). The save-code box also drops the paste field that S1.1 builds. Fix: match whichever the build ships.
8. **Text at 1080p.** Body text is 20 to 24 px in Patrick Hand SC (small caps), so lowercase letters render well under 22 px. The plan's garage and menu bar is 22 px (`BOARD.md:353`, `BOARD.md:376`). Worst cases: 065 d "a salvage crate can give it" (20 px), 064 tick key caps (20 px, `art/prompts/ASSET-069-068-r1-mockups.html:47`), 066 a "½ damage", and 066 b "Middle click: ping here".

## ASSET-069 HUD (kr0: bars, boss bar, Bandwidth ticks beside them, no bottom card, real game view)

Every frame keeps the armour and heat bars, the ten Bandwidth ticks, and the red Juggernaut bar on real captures, with no flat bottom card. kr0's note is met in all five.

| Option | Verdict | Reason and fix |
| --- | --- | --- |
| a-corner-stack | pass 0.75 | Clean and closest to plan S2.1. Trace sits in the cast row with an R key, never called a power, which is OK. Fix: items 1 to 3 above. |
| b-caption-slant | pass 0.6 | The meters sit bottom-left at y 670-880, which breaks the spec's own "bottom half is left to the fight" (ASSET-069 Look) and the plan's "bottom 20% holds no panel in solo" (`BOARD.md:367`). The R (20) and 2 (25) notches collide and read "R2". There is no enemies-left count (`design/gdd.md:438`). Fix: lift the slant above y 650, offset the R notch, and add "· 6 LEFT". |
| c-at-the-mech | pass 0.55 | The plate sits in the fight's lower half beside the mech. The combo is missing (`design/gdd.md:438`). "ARM" and "BW" are abbreviations. The pink and cyan edge arrows are from the capture, not the mockup. Fix: add the combo to the plate and spell out ARMOUR and BANDWIDTH. |
| d-left-rail | **fail** | The off-screen boss arrow "◀ 60 M" is crew pink (`art/prompts/ASSET-069-068-r1-mockups.html:94`, class `pk`). It marks the State's Juggernaut, against "pink and cyan belong to the crew; red belongs to the government … never pink or cyan on a government unit" (`art/style/hardlight-ink.md:35`). A pink arrow reads as a crew Ping. The enemies-left count is also missing. Fix: make the boss arrow State red and add "· 6 LEFT". |
| e-coop-load | pass 0.8 | Best proof that the layout survives load: P2 is in cyan, Overclock has its time, the contract strip uses Wrecking crew 312/400 (`design/gdd.md:105`), and the bottom half is clear. Dz33's "Core's open. Hit it now." fits a bark (5 words) but isn't in `content/text/`. Fix: items 1 to 3; dock comms right under the stack (plan S2.3) instead of mid-left at y 520. |

## ASSET-070 Garage (kr0: "Netsight powers", no compare screen, options for the garage view, what was jobs & code)

All five keep one bay and one panel, the three stats and the large mech, with no compare screen and "Netsight powers" on the button. The spec answers "what is the jobs & code screen".

| Option | Verdict | Reason and fix |
| --- | --- | --- |
| a-one-panel | pass 0.8 | The safest fit to kr0's 2026-11-08 rules. Prices and the contract are right (Shotgun 44, Rail 192, +18 at level 3, Elite on wave 4: `design/gdd.md:107,119`). Issues: the big button says UPGRADE and FITTED is a small chip, while the GDD's one button is FIT/BUY/NEED/FITTED with "Upgrade and repair sit under it" (`design/gdd.md:315`); there are no Power and Weight chips; the plate's "Development Build" watermark and the old "70" link edge show. Fix: swap the button roles, add the chips and crop the plate. |
| b-bottom-tray | pass 0.6 | The tray covers the arm, so the selected shotgun is barely visible on the mech, against kr0's "the part shown on the mech before you buy" (`research/2026-11-13-hardlight-ui-review/README.md:104`). Power and Weight chips are missing for the shotgun (+10 power, +18 weight, `design/gdd.md:270`). Fix: frame the mech so the selected slot sits above the tray and add the chips. |
| c-tags-on-mech | pass 0.65 | Strongest "part on the mech" read, and it has the chips. The next-job note is gone, against the GDD Next level card (`design/gdd.md:318`) and the spec's own Look. Upgrade and repair are missing too (`design/gdd.md:315`). Fix: pin the sticky note bottom-left and add the upgrade and repair row under BUY. |
| d-powers-tab | **fail** | The POWERS heading lists TRACE as the fourth power, and the spec says "four powers". GDD-D115 (4) says "Powers names only those cast from the map; Trace stays 'Trace (R)' and is not a power on screen" (`decisions/gdd-decisions.md:7`). The plan says the same: "Powers names Blackout, Decoy and Supply only" (`BOARD.md:371`), as does the brief's naming answer. The rest is right: Blackout Mk II 34, Mk III 70, Decoy 25, Supply locked 50, slot 3 "a salvage crate can give it" (`design/gdd.md:234-243`), and Dz33's "Two slots. Bring what you'll cast." is in voice. Fix: put Trace (R) on its own line under the three powers, outside the POWERS heading. |
| e-job-and-code | pass 0.7 | Answers kr0's "jobs & code" question. Three issues. Replay a seed sits inside the SAVE CODE drop-down, re-merging what D115 (3) and plan S3.1 separate ("the code leaves the Replay a seed fold", `BOARD.md:371`). The seed panel has no twist (`design/gdd.md:319`). The selected row is the fitted Minigun, yet Heat shows +15 (the shotgun's change). Fix: SAVE CODE shows only the code and Copy, seed replay stays its own fold, and fix the stat preview; see item 4 for the code format. |

## ASSET-071 Netsight (kr0: start with what we have, only what applies to Hardlight now)

All four are built on real map captures. Every element is in `design/gdd.md:219-243` (braced, half damage, footprint count, Bandwidth, 1 to 3 at the cursor, R Trace, middle-click Ping). Nothing is invented, so kr0's "not applicable" note is answered.

| Option | Verdict | Reason and fix |
| --- | --- | --- |
| a-today-tidied | pass 0.75 | Most faithful to "start with what we have". The "1 2" key cap reads as "12". The legend's "DRONE ×6" disagrees with "BLACKOUT · 7" inside the circle. "P1 (YOU)" in solo comes from the plate (plan: no P1 in solo, `BOARD.md:359`). Fix: split the key caps and match the counts. |
| b-cursor-card | pass 0.7 | The footprint count at the cursor follows `design/gdd.md:220`. "MIDDLE CLICK: PING HERE" overlaps the "P1 (YOU)" label and is small. Fix: move the Ping hint into the card or the bottom hint row. |
| c-powers-rail | pass 0.7 | "NEED 2" at a glance is the clearest Bandwidth read, and the numbers check (38: Blackout needs 2, Supply needs 12). Trace hangs on the ladder too. That's fine because no on-screen text calls it a power, but the caption does ("powers rail"), so keep "powers" off the build's rail title. The plate's overlapping "REPAIR READY" pod labels are left unfixed. The legend says "repair pods", while the GDD pod is "Field repair" (`design/gdd.md:333`). Fix: de-overlap the pod labels and use "Field repair". |
| d-ink-frame | pass 0.6 | Keeping armour and heat in view while braced is useful. The panel frame costs about a quarter of the map. The Bandwidth ticks are thin, and their fill is hard to read at 1080p. Dz33 says "frozen" where the GDD says "shut off" (`design/gdd.md:240`). Fix: give the map more room, use thicker ticks, and change the line to "Seven shut off. Ten seconds." or similar from `content/text/`. |

## ASSET-072 Report (kr0: more versions, works in multiplayer, "save code", hidden behind a button, keep it simple)

Every frame has two buttons, the code hidden behind SAVE CODE, and "save code" wording. kr0's note is met.

| Option | Verdict | Reason and fix |
| --- | --- | --- |
| a-two-panels | pass 0.75 | The "► WAVE DETAILS" fold is the alternative D115 rejected ("keep the wave table folded under 'wave details'", `decisions/gdd-decisions.md:7`), and kr0 said "keep this screen simple". The crate item and "Left on the floor: N" are missing (D115 (2); `design/gdd.md:441`). Fix: drop the fold, add one line for the crate and the floor, and see items 5 and 6. |
| b-coop-split | pass 0.8 | Answers "in multiplayer it should work too". The down-at-extract pilot banks (GDD-D114, `design/gdd.md:429`). "+18 EACH" is only right for pilots alive when the contract completed ("pays every living mech", `design/gdd.md:108`). Fix: show the +18 in each column only when that pilot got it; see items 5 and 6. |
| c-splash-caption | pass 0.65 | Simplest of all. It has no best moment (D115 (2)). The caption strip covers TO THE GARAGE in the render. The splash is ASSET-053, kept but not yet canon. Fix: add the one best-moment line to the caption. |
| d-destroyed | pass 0.8 | Correct to `design/gdd.md:124`: raid scrap lost, back to level 1, and bank, parts, upgrades and powers kept. The "SCRAP" label is half hidden by the struck number. Fix: add "crate item lost" when one was held, and clear the label. |
| e-code-open | pass 0.7 | Right behaviour: one card, Copy, Close. The code format is wrong (item 4). The line omits upgrades and records (`design/gdd.md:128`). Fix: a real-length HL1- code that wraps, and "level, bank, parts, upgrades, powers and records". |

## ASSET-068 Title dioramas (kr0: animate it, other diorama scenes, from concept art)

The three scenes are canon concept art (ASSET-026, 028, 019) with 8 s loop callouts. Four loops are listed. I couldn't view the MP4s, so they are judged only from the spec and callouts.

| Option | Verdict | Reason and fix |
| --- | --- | --- |
| a-chop-shop-outside | pass 0.75 | Fits `place.chop-shop` and kr0's ask. The shutter graffiti and the cyan wall glyphs are image-model letter shapes (`lore/style.md:30`); the spec already flags them. Fix: blank or re-letter them before use, and add the paste field to the save-code box. |
| b-black-market | **fail** | Image-model lettering is legible and central in the frame: "REPAIRS 修缮", "SALVAGE 机械回收", "TECH CHROME 廉价铬金属", plus right-edge signs. `lore/style.md:30` bans "any text an image model put on an art board", and the spec admits "the market's shop signs … need blank or `content/text/` lettering before use". Shown as a title frame, it presents that text as real. Fix: blank the signs, or re-letter them from `content/text/`, then re-render. |
| c-undercity-stacks | pass 0.65 | Good favela read. The spec says it is laid out as kr0's kept ASSET-054 a, but the logo and menu move top-left (ASSET-054 a is bottom-left). The walking mech is brown with no pink or cyan tags, so it doesn't read as the Krew's (`design/gdd.md:465`, Night Krew tags in the pilot's colour). Fix: keep the ASSET-054 a placement, or tell kr0 it is a layout variant; tint the mech's lamps and tags pink. |

## Verdicts

Fail (3): 064 d (pink boss arrow), 065 d (Trace listed as a power), 068 b (image-model sign lettering). Pass (19): kr0 picks from these.
