# Critic: ASSET-053 r5 pose variants and ASSET-055 r3 loops and stills (2026-11-20)

Scope: kr0's note "add variation in poses. same scenes. make the scene a bit animated." Checked against `art/characters/breaker/canon/turnaround-v1.jpg`, the five canon panels (`art/ui/canon/drop-splash-*-v1.jpeg`), `art/bible.md`, `art/style/hardlight-ink.md` (pink and cyan are crew, red is State, orange is street light), `design/gdd.md` and the specs (`art/specs/ASSET-053-drop-splash-panels.md`, `ASSET-055-ui-drop-splash-mockups.md`). Drafts only; nothing here is canon. Method: every r5 web image and the three stills read by eye; loops decoded with ffmpeg (frame diffs at the seam, 1 s block averages, a 4-frame montage of the Breaker).

Verdict in one line: keep 9 of 10 r5 panels (one needs a fix), all 5 loops, all 3 stills. The flame fault is real but is inherited from two canon panels.

## 1. ASSET-053 r5: ten panels

Turnaround rule: front view has the cannon on the viewer's left and the spike on the viewer's right; the back view mirrors it (turnaround-v1.jpg, centre and right views). Minigun and spike must both be present and not cross.

| Panel | Anatomy (cannon/spike sides, both weapons, no crossing) | Scene unchanged vs canon | Colour rules | Verdict | Severity |
| --- | --- | --- | --- | --- | --- |
| underpass-stride | pass: front 3/4, cannon L hanging, spike R lifted out | pass (same deck, shacks, red barriers; barrier at right redrawn smaller, a dust plume added) | pass | pass | none |
| underpass-brace | pass: cannon L level, spike R angled down; wide stance, arms clear of torso | pass | pass | pass (best brace; strongest read) | none |
| glass-quarter-brace | pass: back 3/4, spike viewer-left, cannon viewer-right as the back view; both lenses present; no crossing | pass in the main, but the billboard frame behind the mech is now a glass gantry and the building behind has changed (low) | pass: red only on barrier lamps and the State drone | pass | low |
| glass-quarter-stride | pass: front, cannon L, spike R | pass | **fail: two orange flame tongues above the shoulders** (see section 2) | **fail, fix** | medium |
| smelter-row-stride | pass: cannon L down, spike R out; the cannon arm overlaps the left thigh in view only | pass; furnace orange kept to furnaces and sparks | pass | pass | none |
| smelter-row-brace | pass: cannon L level, spike R down | pass; oil drum and extra crates added at right (low) | pass | pass | low |
| freight-yard-raise | pass: cannon arm raised viewer-left, spike R down | pass (crane, load, drone, containers kept) | pass in the main: magenta sparks and a purple haze are crew pink and read as the Breaker's; the red-eyed drone sits inside the purple haze (watch: pink light on a State unit) | pass, watch | low |
| freight-yard-stride | pass | pass; full bleed, which the canon freight panel already is | pass | pass | none |
| terminus-yard-stride | pass: cannon L down, spike R out | pass; ring on the ground, red pylons, signals unchanged | pass: red only on pylons, signals, hazard stripes | pass | none |
| terminus-yard-brace | pass: cannon raised viewer-left at 45 degrees, spike R down (this is a raise pose in practice) | pass | pass | pass | none |

Letters on signs: none in any scene. The terminus shed sign is a blank blue panel, the glass billboard is blank. Letter-like marks on armour (chest, back, shin) are present on every panel; the canon turnaround sheet has the same marks (turnaround-v1.jpg, shins and chests), so they are inherited, not new. glass-quarter-brace shows the largest legible-looking back scrawl; low.

Border: freight-yard panels are full bleed. The canon freight-yard panel is also full bleed (drop-splash-freight-yard-v1.jpeg), so this is not a loss; the spec table should say "as canon" rather than "lose the cream border".

## 2. Orange flames above the shoulders in glass-quarter-stride: fail

Fail, medium. Orange is "street light only" (`art/style/hardlight-ink.md` palette row) and the Breaker has no lit jets after landing, as the r5 run notes admit. The Breaker's back is only two pink lenses (turnaround-v1.jpg, back view).

Context the report missed: the canon glass-quarter panel already has the same orange flames above both shoulders (`art/ui/canon/drop-splash-glass-quarter-v1.jpeg`), and the canon freight-yard panel has pink flame tongues in the same place. So the fault was copied from canon. It is still a fault. Recommend: do not keep glass-quarter-stride until the tongues are removed or recoloured pink as a jet glow; kr0 may also want the canon panels fixed, which is a separate decision. Do not ship it as the glass-quarter default pose.

## 3. Pose variety: the stride repeats

The report says four scenes; it is five. Every scene has a stride (underpass, glass-quarter, smelter-row, freight-yard, terminus-yard). Four of them (underpass, smelter-row, freight-yard, terminus-yard) are close to the same figure: front 3/4 walk-in, cannon arm hanging forward at the left, spike R lifted, right knee up. That is a problem if the splash picks a pose at random per scene, because a player sees the same Breaker in four of five scenes. It is not a problem as one of three poses.

Pose count across the ten: stride 5, brace 4 (one is the back view, one is really a raise), raise 1 (freight-yard-raise) plus terminus-yard-brace. Real distinct poses: stride, level brace, cannon raised, back-turned lunge. Fail on variety as a set, medium; pass per image. Recommended pairing so no two scenes share a pose:

| Scene | Pose to keep |
| --- | --- |
| underpass | brace (cannon level) |
| glass-quarter | brace (back view) |
| smelter-row | stride |
| freight-yard | raise |
| terminus-yard | brace (cannon raised) |

Keep the other four (underpass-stride, freight-yard-stride, terminus-yard-stride, smelter-row-brace) as alternates, and use at most one stride across the set. That gives four distinct poses.

## 4. ASSET-055 r3 loops

All five: 1920x1080, 25 fps, 200 frames, exactly 8.0 s, 0.8 to 1.1 MB each (under the 6 MB limit). Poses used: underpass brace, glass-quarter back lunge, smelter-row brace, freight-yard raise, terminus-yard cannon-raised brace.

| Check | underpass | glass-quarter | smelter-row | freight-yard | terminus-yard |
| --- | --- | --- | --- | --- | --- |
| Loop seam (last frame to first) | pass, 8 px over threshold | pass, 23 px | low: 94 px, lamp or ember flicker; normal frame step is 67 px here | low: 119 px (near top right, rain or light phase) | pass, 31 px |
| Fixed frame (no zoom, no pan) | pass: high motion confined to the Breaker, dust and lights | pass | pass | pass | pass |
| Tearing or rubbery warps | low: the spike arm and cannon edge flex slightly | low | low | low | low: spike arm swings a few pixels and the cannon arm's panel shifts; no tears |
| Lower-left calm | pass: mean change 0.2, never over 0.6 from frame 0 | pass: 1.2 max | pass: 1.3 max | pass: 0.8 max | pass: 0.9 max |
| Motion visible | pass | pass | pass | pass | pass |

Seam: no loop pops visibly. The last-to-first step is 3 to 4 times a normal step (about 1.0 against 0.3 mean abs difference) in all five, a small flicker or rain phase not closing exactly. Low. Not a fail. Mention to the art-director: close the lamp and rain phase on frame 200 if it ships.

"A bit animated": the report says only a head and arm settle is visible. In the montages the Breaker's spike arm swings by a visible angle, the torso breathes, the cannon arm moves, dust and spray change shape between frames, and rain and lamps run. One-second block averages change by 1.7 to 3.0 grey levels over the frame (about 3,400 to 7,100 pixels move by more than 12), so the scene reads as animated. That meets kr0's "a bit animated". Weakest are freight-yard (least change) and underpass (smoke drift at the right and small spray). Pass, severity none.

Seamless-ness at t=0 and 8 s: pass in the sense that no frame jumps; the first and last frames match within flicker.

## 5. ASSET-055 r3 stills against the GDD

| Line | Source | Result |
| --- | --- | --- |
| Condition "Scrap storm: +30% scrap, one more drone a wave" (a, b) | design/gdd.md:131 "Scrap drops +30%; every wave adds one drone" | pass |
| Condition "Reinforced: buildings take 50% more to break" (c) | design/gdd.md:129 (also pillars 15% more, collapse scrap doubles); a short form | pass |
| Contract "Full combo: reach a x4 combo, +15" (a, b) | design/gdd.md:122 and :125 (15 at level 1) | pass |
| Contract "Bring it down: drop 2 overpass spans, +18" (c) | design/gdd.md:121 and :125 (15 x 1.2 = 18 at level 3) | pass |
| Twist "Wave 4 elsewhere: wave 4 lands on the overpass deck" (a, b) | design/gdd.md:136 | pass |
| Twist "Deeper insertion: you drop one band further on" (c) | design/gdd.md:135 | pass |
| "Raid 1 of 5, Undercity drop"; "Raid 3 of 5, Deeper insertion" | design/gdd.md:62 (one district, five bands, Undercity to the podium) | pass: one district, only the Undercity is named; band 3 is not named, as the spec says |
| Heat wave, Wrecking crew, other conditions and contracts | design/gdd.md:123, :130 | not shown, not required |
| Title "THE DISTRICT" | placeholder | pass |

Raid-3 label on the freight-yard scene (still c): consistent with the GDD, since it names no district and no band. Two low points. The scene is the freight-yard panel, a different look from raids 1 and 2 in the Undercity; the GDD has one district, so the scene reads as a different place for the same district, and the spec already says "a different look". The "Bring it down" contract needs an overpass span (design/gdd.md:125); the freight scene has none in view. Cosmetic. Low.

Image faults on the stills: in a and b the mech's feet are hidden behind the three stickers, and in a the minigun muzzle sits under the condition sticker; in b the cannon reaches into the left mid-frame but clear of the title. The bottom-left logo zone is calm in a and b; in c the lamp post and containers run into the contract sticker (low). The footer caption ("A · Undercity, raid 1: striding in (pose variant)") is a mockup annotation, not game text; it must not ship. No letters on signs. Colour: still c's freight scene has a red-eyed State drone under a purple haze, same watch as the panel.

All three stills pass, with low notes.

## 6. Recommended keep-list

Keep (ten r5 images, nine usable now):
- underpass-brace, glass-quarter-brace, smelter-row-stride, freight-yard-raise, terminus-yard-brace (the one-pose-per-scene set in section 3)
- Alternates: underpass-stride, smelter-row-brace, freight-yard-stride, terminus-yard-stride
- Hold: glass-quarter-stride until the flames are removed or recoloured (fail, medium)

Loops: keep all five (`ASSET-055-r3-loop-*.mp4` and posters). Low: close the seam flicker.

Stills: keep a-stride, b-brace, c-raise. Low: lift the mech off the stickers in a and b.

Retired r5 failures (`r5/_retired/`): not re-checked in detail, retirement is fine.

Doc fixes for the art-director (this critic may not edit art/): the r5 row should say five strides, not four; the freight-yard border note should say "full bleed as canon"; the flame fault exists in canon glass-quarter and freight-yard panels too, which is kr0's call.

Status: no canon changed, no verdicts JSON (the brief did not ask for one).
