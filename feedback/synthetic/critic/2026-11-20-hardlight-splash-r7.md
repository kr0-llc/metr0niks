# Critic: ASSET-055 r7 drop-splash animatics and stills (2026-11-20)

Checked `art/drafts/ASSET-055/r7/` against `art/specs/ASSET-055-ui-drop-splash-mockups.md` (r7 row, Drop splash strings per district, timing table), `art/style/hardlight-ink.md` palette rules and the kr0 note (no "step x of y"; background, then mech drops, then the rest). Method: ffmpeg frames at 0.4, 0.9, 1.1, 1.5, 2.0, 2.8, 3.5, 4.4 s, a full-resolution crop of the impact, SSIM of each still against the last frame, and a frame-difference check for ambient motion. All three files are 1920x1080, 25 fps, 4.52 s. No emojis, no commits.

## Verdicts

| Item | Verdict | Severity of worst issue |
| --- | --- | --- |
| seq-underpass | pass with notes | medium |
| seq-smelter-row | pass with notes | medium |
| seq-freight-yard | pass with notes | medium |
| still a-undercity-underpass | pass with note | low |
| still b-foundry-smelter-row | pass with note | low |
| still c-foundry-freight-yard | pass with note | low |

No hard fail: no contradiction with a doc line found.

## Checks (all three animatics unless noted)

- **Background-only first beat**: pass. At 0.4 s only the plate and ambient (rain, drifting haze, flicker) show; no frame, text or mech. Spec: 0 to 0.8 s empty.
- **Drop and landing**: pass overall. At 0.9 s the Breaker enters from the top edge. At 1.1 s it is in the squash, with dust, chips and impact lines, and the mech stands on the street, no teleport. At 1.5 s it has sprung up with a dust ring, then it settles into the final crouch by 2.0 s. Fall, squash, dust and settle read well. The shake was not measurable in frame grabs; judge it in motion.
- **Halo**: medium. A pale blue-white rectangular glow (the cut-out patch behind the Breaker) is visible around the mech during 0.9 to 2.0 s. It is strongest in freight-yard (a lighter box left of the mech at 1.5 s) and visible in underpass (blue glow around the shoulders). It reads as an energy aura in underpass, but as a pasted rectangle in freight-yard.
- **Dust ring leaks into the letterbox**: medium. Before the paper frame fades in (0.4 to 1.7 s) the plate ends about 80 percent down the frame and a dark band fills the bottom. The dust ring's pale blobs at 1.1 to 1.5 s spill over the edge of the plate onto that band (visible in all three; clearest in freight-yard at 1.5 s). The band is also a plain dark strip, not paper, for the first 1.7 s, so the frame swaps from dark to cream when the frame fades in.
- **Reveal order**: pass. Frame (1.75 to 2.0 s), then op line (about 1.8 s), then district name at 2.0 s (already stamped in the 2.0 s frame, close to the 2.15 s spec), then the contract card (at 2.0 s the condition card is mid-pop and dim), then all three cards, then job line and DROP bar by 2.8 s. In the 2.0 s frame the district name is already huge, so the order op line then name is tight but holds.
- **No "STEP x OF y"**: pass in all frames and stills.
- **Strings**: Undercity `OP 1 · FIRST LIGHT · UPLINK RAID` matches the spec and `OpTitle`. Foundry: `FOUNDRY BELT · CONVOY` (smelter-row) and `FOUNDRY BELT · SABOTAGE` (freight-yard) match the r7 row. Issue (see recommendation): the amber line repeats the huge district name directly below it, and the bare `Convoy` and `Sabotage` kind labels do not exist in the build yet (spec flagged mismatch 2).
- **Contract and condition names**: pass, names only: `Full combo` and `Wrecking crew` (contracts), `Scrap storm`, `Heat wave`, `Reinforced` (conditions), `Wave 4 elsewhere`, `Deeper insertion`, `Elite on wave 4` (twists). Not re-verified against `LevelPlan.Name` in code (outside critic tools); spec says these are the game's. Note: the smelter-row and underpass sets differ in contract name, and `Full combo` appears on the freight-yard Sabotage card; confirm a Sabotage mission can draw it.
- **Letters on signs**: pass. No readable text on plate signs, lamps or containers; only the UI text.
- **Government red**: pass. Red appears only on State lamps (smelter row left lamp, freight drone's red lamp). The orange and red barriers and containers are street kit, not units. No red on the Breaker (pink and gunmetal).
- **Cards clear of fist and feet**: pass. Cards end near x 680 of 1000 (display scale); the nearest Breaker part (left fist and knee) starts at about 735 in underpass and about 770 in the Foundry scenes. Underpass has the tightest gap.
- **Ambient motion continues**: pass. Frame difference stays above zero through the hold (3.6 to 4.4 s: average luma change about 0.05 underpass, 0.15 smelter row, 0.11 freight yard). Rain and flicker are visible; the underpass is calmest.
- **Patch-copy inpaint repeats**: medium, noticeable only on a pause. Underpass: the repeated red barrier trio and similar stacked sheds on the right pillar bank. Smelter row: the repeated row of lit furnace sheds looks like a loop of one unit (already repeating in the original art, made more regular). Freight yard: the repeated grey sheds and the lit-window rows behind the Breaker. In motion with rain and the Breaker drop, the repeats are mostly hidden; after the frame and cards cover the left side they are hardly seen. Acceptable for an animatic; a Gemini plate should replace them before any shipping art.
- **Stills equal the final animatic frame**: pass with low note. Layout, text and Breaker pose match; SSIM against the last animatic frame 0.89 (underpass), 0.86 (smelter row), 0.90 (freight yard). The differences are ambient (rain, steam, flicker) and re-encode noise, not layout changes. The stills are not literal frame grabs.

## Recommendation: Foundry head line

`FOUNDRY BELT · CONVOY` sits directly above the huge `FOUNDRY BELT`. Print only the kind plus the op instead, for example `OP 2 · CONVOY`, `OP 2 · SABOTAGE`, `OP 2 · UPLINK RAID`. This follows spec flagged mismatch 2 ("drop the district from the head") and mirrors the Undercity pattern of `OP n`, then name or kind. Undercity's `FIRST LIGHT` is an op name that Foundry does not have, so Foundry should not invent one.

## Keep-list

- Beat order and timing: empty plate, fall, squash and spring settle, frame, op line, name stamp, cards, job line and DROP bar. Matches kr0's note.
- Impact read: squash pose, dust, chips and impact lines (underpass 1.1 s is the best frame).
- No step count anywhere; bare `UPLINK RAID` kind tags.
- Names-only contract, condition and twist cards, in the narrow 600 px column.
- Ambient rain, haze and lamp flicker running through the hold; State red limited to lamps and drone.
- Cards clear of the Breaker's fist and feet.

## Fix list (for the next run)

1. Clip the dust ring and impact haze to the plate, or make the letterbox the paper cream from the start (medium).
2. Feather or darken the cut-out halo behind the Breaker in freight-yard (and trim the underpass glow) (medium).
3. Replace the patch-copy plates with a real inpaint when credits return (medium, known from the r7 row).
4. Change the Foundry head line as recommended above (low, copy).
5. Make the stills true grabs of the final frame, or note they are re-rendered (low).
