---
id: ASSET-055
name: "Hardlight drop splash (replaces the briefing): mockups"
category: ui
status: canon
owner: art-director
lore_ids: [faction.crew]
target: ui
size: 1920x1080
format: jpg
tool: hand
model: ""
credit_budget: 0
reference_images: []
canon: [art/ui/canon/drop-splash-underpass-v2.jpg, art/ui/canon/drop-splash-smelter-row-v2.jpg, art/ui/canon/drop-splash-freight-yard-v2.jpg]
tags: [hardlight, ui, mockup, briefing, redesign-r2]
canon_tags: []
updated: 2026-11-21
---

## Why

kr0, 2026-11-13: "i want a thorough review of existing UI screens, then many suggestions for improvements, mockups etc. i like the splash screen with art idea it had." Full critique: `research/2026-11-13-hardlight-ui-review/README.md`.

## Look

Round 3 (r2), for kr0's note "right now we only have 1 map": the splash names the raid (1 of 5) and the band, not a district, and uses the canon ASSET-053 panels.

- `a-one-map`: canon panel, raid N of 5 and band, contract, condition, twist; auto-continues
- `b-route`: the same plus the climb drawn as the one district's five bands, where you land and the uplink (kr0 starred the route idea)
- `c-dao`: Dao's radio line changes with the raid number

Round 4 (r3), for kr0's mark "add variation in poses. same scenes. make the scene a bit animated." (2026-11-20): the a-one-map layout and its GDD text over three of the new ASSET-053 r5 pose variants (stills), plus one seamless 8 s loop per drop-splash scene (`r3/ASSET-055-r3-loop-<scene>.mp4` with `-poster.jpg`, 1920x1080, 25 fps, fixed frame, under 6 MB: rain, steam or smoke, flickering lamps and signs, a distant light or drone, and small Breaker motion: breath, head settle, cannon and spike arm settle, a servo twitch, lens glow). The Breaker is a warped plate patch (`r3/puppet.js`, a copy of the ASSET-052 r6 tool with a larger canvas); the lower-left logo zone stays calm.

Round 5 (r4), for kr0's mark "i liked the old ones better all with the same pose bring those back. they just need some animation for the background." (2026-11-20): the five CANON drop-splash panels with the Breaker in its original pose (the r3 pose variants are dropped from this track; ASSET-053 r5 stays a draft, nothing retired), each as one seamless 8 s loop (`r4/ASSET-055-r4-loop-<scene>.mp4` with `-poster.jpg`, 1920x1080, 25 fps, fixed frame, under 6 MB). Only the background moves: rain, splashes, haze, steam or smoke, flickering lamps and signs (no letters), State red lamps and drones, a far light. The Breaker is masked out of every animated layer and copied back from the canon plate each frame (no warp; only a very faint lens glow); the lower-left logo zone stays calm. Three stills (`-r4-a-underpass`, `-b-glass-quarter`, `-c-freight-yard`) rebuild the a-one-map layout and GDD text over the canon panels, with no footer caption.

Round 6 (r5), for kr0's mark "Make these work for the districts we currently have in the game... Just need the name of district maybe the name of op or raid too." (2026-11-20 17:30Z): splashes for the two districts in the game only. The district's real name is huge (UNDERCITY, FOUNDRY BELT), the amber line above it names the op, the step and the raid kind and the level, then the contract, condition and twist cards (left column, off the Breaker's fist and feet) and the GDD's one-line job; no footer caption. Four stills on the r4 canon plates: `-r5-a-undercity-underpass` (op 1 FIRST LIGHT), `-b-foundry-smelter-row` (op 2 step 1 of 5, Convoy), `-c-foundry-freight-yard` (op 2 step 3 of 5, Strike), `-d-undercity-terminus-yard` (op 1 FIRST LIGHT). The glass-quarter plate is unused (a planned district, so the r4 glass-quarter fault is gone). Loops stay as r4. Strings the build should print are in "Drop splash strings per district" below.

Round 7 (r6), for kr0's ruling (2026-11-20, GDD-D151): the same four stills with the alert number gone from the splash (the alert rises over time and the HUD has its meter), "mission" wording (no "raid n of 5"), mission kinds Uplink raid / Convoy / Sabotage (Strike is gone) and no level in the amber line: `OP 1 · FIRST LIGHT · UPLINK RAID`, `OP 2 · STEP 1 OF 5 · CONVOY`, `OP 2 · STEP 3 OF 5 · SABOTAGE`, with the district name huge below. Contract, condition and twist cards show names only, as the game prints them (no pay, no effect text). Panels, card positions and the one-line job as r5; no footer caption.

Round 8 (r7), for kr0's mark (2026-11-20 21:57Z, starred r6 a, b, c and r4-b glass-quarter, which stays a draft for the planned district): "dn't have to include 'step x of y'. I'd like for the screen sequence to start with the background, then the mech drops in, then the rest comes in." Three stills (`r7/ASSET-055-r7-a-undercity-underpass`, `-b-foundry-smelter-row`, `-c-foundry-freight-yard`; source `research/2026-11-13-hardlight-ui-review/mockups-055-r7.html`): op line has no step count (`OP 1 · FIRST LIGHT · UPLINK RAID`; Foundry Belt `FOUNDRY BELT · CONVOY` or `· SABOTAGE`, `· UPLINK RAID` for the step 5 raid), cards narrowed to 600 px so nothing nears the Breaker's fist and feet. Plus one 4.5 s animatic per scene (`r7/ASSET-055-r7-seq-<scene>.mp4` with `-poster.jpg`, 1920x1080, 25 fps, under 2 MB): the build's beat order, with the r4 ambient loop (rain, steam, lamp and sign flicker) running throughout.

Round 9 (r8), for kr0's mark (2026-11-20 22:30Z, "raid type on the button ... they all have instructions to play Uplink Raid rather than convoy or sabotage ... make sure they are properly animated for the game"): same three stills (`r8/ASSET-055-r8-a-undercity-underpass`, `-b-foundry-smelter-row`, `-c-foundry-freight-yard`; source `research/2026-11-13-hardlight-ui-review/mockups-055-r8.html`) with the mission type on the drop button (`DROP IN · UPLINK RAID`, `DROP IN · CONVOY`, `DROP IN · SABOTAGE`: the garage's own `DROP IN` label plus `PlayerWords.MissionKindCaps`) and a job line per type from the GDD (Convoy: `Escort the truck to the end: it moves only while you stay close.`; Sabotage: `Plant the charges at the guarded sites across the district.`; Uplink raid unchanged); Foundry head line `OP 2 · CONVOY` / `OP 2 · SABOTAGE`. Game-ready package per scene in `r8/game/<scene>/` (`background.jpg`, `breaker.png` with clean alpha, `ambient.mp4` 8 s loop, `sequence.json` with a 4.5 s review and a 2.5 s game variant, `README.md` in `r8/game/`); animatics `r8/ASSET-055-r8-<district>-<mission>-<frame>.mp4` (4.5 s) and `-game.mp4` (2.5 s) are rendered from those exact files; dust, debris and shadow are clipped above the plate's dark bottom band and the ambient loop runs throughout.

Round 10 (r9), Undercity underpass only, for kr0's marks on the r8 and r8b animatics (2026-11-21): "it's blurry. The jpg looks better and the cloud of dust when landing is cooler", then "The underpass still looks bad. The background itself is not rendered correctly. Should look more like concept." The r8 empty plate was a patch-copy inpaint (barriers repeated five times, a ghost column, doubled shacks); r9 drops it. Every frame is the canon panel `art/ui/canon/drop-splash-underpass-v1.jpeg` sampled from its full-res source through a camera: it opens on the top left of the painting (overpass, sodium lamps, rain, pillar, water tower; zoom 2.2, the Breaker out of view), whips down and out (inCubic, 0.2 s) and slams onto the full frame at impact (0.60 s in the game cut, the same moment as the r8 Foundry Belt convoy cut kr0 liked), with a 7 px shake, a white flash, the lens flash and the canon's own painted dust, splash and chips cut as a layer that punches out from the feet and shrinks back onto the painting. It settles to zoom 1, so the last frame is the canon v2 still. Ambient is light overlays only (rain, rain rings, lamp and sign flicker, a far headlight). UI as r8. Files: `r9/ASSET-055-r9-undercity-uplink-raid-breaker-game.mp4` (2.5 s), `-breaker.mp4` (4.5 s review), each with `-poster.jpg`, `-open.jpg` (the opening frame), and the option B comparison `-dark-game.mp4` (the full frame darkened, then a flash reveal), plus the game package `r9/game/underpass/` (`sequence.json`, `dust.png`, `breaker.png`, `poster.jpg`, `README.md`: build it from the canon plate and a camera transform, no empty plate). Pick: the tilt, because the dark reveal shows the Breaker's pink silhouette from the first frame and loses the painting's colours. Smelter row and freight yard follow once kr0 marks this.

Round 11 (r9b), Undercity underpass only, for kr0's note on r9 (2026-11-21, relayed by the coordinator): "I want undercity to be like foundry belt where the character comes down. Otherwise it looks good.", then "Just regenerate the background without the mech if you need to." The Breaker falls in as in the r8 Foundry Belt convoy cut (fixed frame, fall 0.45 to 0.60 s in the game cut, squash and spring, 2.6 px shake, lens flash), onto an empty underpass. That plate is a Scenario GPT Image 2.5 inpaint of the canon panel (30 CU, run by the coordinator), composited into the canon so only the mech and dust area differs. Post: the top seam's lighter haze arch is tone-matched to the canon and two mid-air chips are replaced by the pixel-aligned ASSET-053 r5 brace variant (`r9b/tone-seam.py`). Kept from r9: the full-res painting, the canon's own painted dust punching out from the feet (r8b numbers), the ambient overlays, CRF 17 encodes. After the landing the canon fades in over the plate, the full-res Breaker cutout and the dust (impact + 0.55 s, 0.25 s), so the end frame is the canon still. Files: `r9b/ASSET-055-r9b-undercity-uplink-raid-breaker-game.mp4` (2.5 s), `-breaker.mp4` (4.5 s), posters, `-open.jpg`, `-fall.jpg`, and the game package `r9b/game/underpass/` (`plate.png`, `breaker.png`, `dust.png`, `sequence.json`, `README.md`). A hand-built plate from the canon and the r5 variants was tried first and retired: the three Breakers overlap, leaving a ghost mech (`r9b/_retired/`).

Drop splash timing for the build (seconds; the whole screen is skippable, and the game shows it for about 2.5 s, so ship the compressed column):

| Beat | Full (animatic) | Compressed (2.5 s) |
| --- | --- | --- |
| Empty background only (ambient moving) | 0.00 to 0.80 | 0.00 to 0.40 |
| Breaker falls in from above (ease-in, motion trail, ground shadow grows) | 0.80 to 1.02 | 0.40 to 0.52 |
| Impact: squash (0.07 s) then spring settle to 1.0 s; dust ring and chips 1.0 s; plate shake 2 to 3 px for 0.3 s (plate only, UI not shaken); lens flash 0.4 s | 1.02 to 1.45 | 0.52 to 0.75 |
| Paper frame fades in | 1.75 to 2.00 | 0.80 to 0.90 |
| Op line slides in from the left (0.28 s) | 1.80 | 0.90 |
| District name stamps in huge (scale 2.4 to 1 in 0.2 s, 0.14 s kick) | 2.15 | 1.20 |
| Contract, condition, twist cards pop (0.24 s each, overshoot) | 2.60, 2.75, 2.90 | 1.45, 1.53, 1.61 |
| One-line job and DROP bar rise | 3.10 | 1.75 |
| Hold (player can press SPACE from the first beat) | 3.4 to 4.5 | 2.05 to 2.50 |

Skip: any key jumps to the final frame (frame, text, cards on, Breaker landed) and drops. The shake is a 2 to 3 px offset of the art plate only; no camera moves.

Round 1 (r1): Today: a full briefing screen of text, then a second confirm (DROP IN, then DEPLOY in a different red); it says 'Clear four waves' while the HUD counts to 5; the raid then starts with no loading moment. Star the options to build; Fix with a note to mix them. kr0 2026-11-03 picked briefing A (drop splash) and liked the splash-with-art idea (2026-11-13). Art: ASSET-053.

Options (1920x1080 layout mockups; backgrounds are canon art or ASSET-052/053 drafts, not in-game frames):

- `a-smelter`: Drop splash A: district art, name huge, contract and condition stickers, auto-continues
- `b-underpass-route`: Drop splash B: same splash plus a small route inset (insert, uplink)
- `c-dao-pitch`: Drop splash C: Dao gives the job over the radio while it loads
- `d-glass`: Drop splash, glass quarter, for the set


## Prompt

Hand-made layout mockups: HTML and CSS in the game's own fonts (Bangers, Patrick Hand SC) and palette, rendered to JPG with Playwright. No image model. Source: `research/2026-11-13-hardlight-ui-review/mockups.html`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-13 | hand (HTML, Playwright) | none | 0 | 4 mockups in `art/drafts/ASSET-055/r1/` |
| r2 | 2026-11-16 | hand (HTML, Playwright) | none | 0 | 3 mockups in `art/drafts/ASSET-055/r2/`, source `research/2026-11-13-hardlight-ui-review/mockups-r2.html` |
| r3 | 2026-11-20 | hand (HTML, Playwright) over ASSET-053 r5 pose variants; loops: layered canvas and WebGL plate-patch puppet, Playwright capture, ffmpeg (libx264) | none | 0 Scenario CU, 0 Gemini (art from ASSET-053 r5) | 3 stills in `art/drafts/ASSET-055/r3/` (`-a-stride`, `-b-brace`, `-c-raise`; source `research/2026-11-13-hardlight-ui-review/mockups-055-r3.html`) and 5 loops (`-loop-underpass`, `-glass-quarter`, `-smelter-row`, `-freight-yard`, `-terminus-yard`; each `.mp4` + `-poster.jpg`; tooling `loop.html`, `capture.mjs`, `plates/`). Stills a and b use the Undercity panel (raid 1 text as r2); c uses the freight-yard canon scene with the raid 3 text, a different look, no district named. Text is the r2 GDD text unchanged. |
| r4 | 2026-11-20 | hand (HTML canvas, Playwright capture, ffmpeg libx264) over the five CANON drop-splash panels; Breaker masked and held still | none | 0 Scenario CU, 0 Gemini | 5 background-only loops in `art/drafts/ASSET-055/r4/` (`-loop-underpass`, `-glass-quarter`, `-smelter-row`, `-freight-yard`, `-terminus-yard`; each `.mp4` 1.2 to 1.7 MB plus `-poster.jpg`; tooling `loop.html`, `capture.mjs`, `loopkit.js`, `plates/`) and 3 stills (`-r4-a-underpass` raid 1, `-b-glass-quarter` raid 3, `-c-freight-yard` raid 5; source `research/2026-11-13-hardlight-ui-review/mockups-055-r4.html`; r2 GDD text, no footer caption). Prompts in `art/prompts/ASSET-055-r4.txt`. Answers kr0's 2026-11-20 12:06Z mark. |
| r5 | 2026-11-20 | hand (HTML, Playwright) over the r4 canon plates | none | 0 Scenario CU, 0 Gemini | 4 stills in `art/drafts/ASSET-055/r5/` (`-r5-a-undercity-underpass`, `-b-foundry-smelter-row`, `-c-foundry-freight-yard`, `-d-undercity-terminus-yard`; source `research/2026-11-13-hardlight-ui-review/mockups-055-r5.html`). Undercity and Foundry Belt only; glass quarter not used. Prompts in `art/prompts/ASSET-055-r5.txt`. Answers kr0's 2026-11-20 17:30Z mark. |
| r6 | 2026-11-20 | hand (HTML, Playwright) over the r4 canon plates | none | 0 Scenario CU, 0 Gemini | 4 stills in `art/drafts/ASSET-055/r6/` (`-r6-a-undercity-underpass`, `-b-foundry-smelter-row`, `-c-foundry-freight-yard`, `-d-undercity-terminus-yard`; source `research/2026-11-13-hardlight-ui-review/mockups-055-r6.html`). Amber line has no level or alert number and no raid word (`OP 1 · FIRST LIGHT · UPLINK RAID`, `OP 2 · STEP n OF 5 · CONVOY / SABOTAGE`); cards show names only. Prompts in `art/prompts/ASSET-055-r6.txt`. kr0 2026-11-20, GDD-D151. |
| r7 | 2026-11-20 | hand (HTML canvas + DOM, Playwright, ffmpeg libx264); empty plates by local patch-copy inpaint (`clean-plate.py`), Gemini edit refused (HTTP 402, prepay credits depleted) | none | 0 Scenario CU, 0 Gemini (402) | 3 stills and 3 animatics (`-r7-seq-underpass`, `-smelter-row`, `-freight-yard`; `.mp4` 1.0 to 1.2 MB + `-poster.jpg`) in `art/drafts/ASSET-055/r7/`; tooling `build-anim.py`, `seq.js`, `anim.html`, `capture-seq.mjs`, `stills.mjs`, `cut-breaker.py`, `clean-plate.py`, `edit-plate.mjs` (Gemini route, for when credits return), `plates/`. Faults: empty plates are patch-copied (repeated pillars and barriers in the underpass, repeated sheds in the Foundry plates), so a Gemini edit should replace them. Prompts in `art/prompts/ASSET-055-r7.txt`. kr0 2026-11-20 21:57Z. |
| r8 | 2026-11-20 | hand (HTML canvas + DOM, Playwright, ffmpeg libx264); Breaker cutout by outline flood-fill mask with edge decontamination (`cut-breaker.py`); empty plates still the local patch-copy inpaint, Gemini edit refused again (HTTP 402, prepay credits depleted) | none | 0 Scenario CU, 0 Gemini (402) | 3 stills, 3 review animatics (4.5 s, `-r8-<district>-<mission>-<frame>.mp4`, renamed 2026-11-21 from `-r8-seq-<scene>`: underpass is `undercity-uplink-raid-breaker`, smelter-row `foundry-belt-convoy-breaker`, freight-yard `foundry-belt-sabotage-breaker`), 3 game animatics (2.5 s, `-game.mp4`) and 3 game packages (`game/<scene>/`, `sequence.json`, `README.md`) in `art/drafts/ASSET-055/r8/`; tooling `gen-seq.py`, `seq.js`, `build-anim.py`, `capture-seq.mjs`, `stills.mjs`, `cut-breaker.py`. Faults: patch-copy plates (repeated pillars and sheds); a few dust specks and a debris squiggle remain at the Breaker's feet in the cutout; the build has no per-type job line yet (`TipText.BriefingLine` is the Uplink line). Prompts in `art/prompts/ASSET-055-r8.txt`. kr0 2026-11-20 22:30Z. |
| r9 | 2026-11-21 | hand (HTML canvas + DOM, Chrome headless over the DevTools protocol, ffmpeg libx264 CRF 17, yuv420p, faststart); no empty plate: the canon panel at full resolution through a camera transform; dust layer cut from the canon (`make-dust.py`) | none | 0 Scenario CU, 0 Gemini | Underpass only, in `art/drafts/ASSET-055/r9/`: game cut `ASSET-055-r9-undercity-uplink-raid-breaker-game.mp4` (2.5 s, 3.4 MB), review cut `-breaker.mp4` (4.5 s, 4.3 MB), posters, the opening still `-open.jpg`, option B `-dark-game.mp4` (not the pick), game package `game/underpass/` and `game/README.md`; tooling `anim.html`, `capture-seq.mjs`, `gen-seq.py`, `make-dust.py`, `plate.json`. Self-check: the end frame matches the canon v2 still (same frame and sharpness, side by side at 100%); encode PSNR 45 dB against the frames; no repeated or smeared areas, no stray text, crew pink and cyan only, red only on the painted barriers. Dropped: option B as the pick (the Breaker reads through the dark before it lands; the lamp glows go soft). Faults: the opening is a 1.6x enlargement of the source (still sharp ink, a little softer than the end frame); the Breaker is the painted one, so it does not fall: the camera whip, speed lines and impact sell the landing. Prompts in `art/prompts/ASSET-055-r9.txt`. kr0 2026-11-21. |
| r9b | 2026-11-21 | Scenario GPT Image 2.5 inpaint for the empty plate (coordinator); hand: HTML canvas + DOM, Chrome headless over the DevTools protocol, ffmpeg libx264 CRF 17, yuv420p, faststart | asset_PDtEnZir5FWLyMMg9Ser1Yno (picked), asset_dqeUq873HpiPo1mrAhfsgaid | 30 Scenario CU (ledger row 2026-11-21), 0 Gemini | Underpass only, in `art/drafts/ASSET-055/_retired/r9b/`: game cut `ASSET-055-r9b-undercity-uplink-raid-breaker-game.mp4` (2.5 s, 2.4 MB), review cut `-breaker.mp4` (4.5 s, 2.9 MB), posters, `-open.jpg`, `-fall.jpg`, game package `game/underpass/` and `game/README.md`; tooling `anim.html`, `capture-seq.mjs`, `gen-seq.py`, `make-mask.py`, `compose-plate.py`, `tone-seam.py`; the Scenario plates in `r9/plates/` (`underpass-empty-a.png` used, `-b` alternative). Self-check: plate at 100% has no repeats or smears, three red barriers as in the canon, the top-seam arch tone-matched; the end frame is the canon still plus UI (mean difference 1.4 levels against the r9 end frame, the rain); takeover at impact + 0.55 s shows no jump. Dropped: the hand-built plate (ghost mech where the three Breakers overlap), retired in `r9b/_retired/`. Prompts in `art/prompts/ASSET-055-r9b.txt`. kr0 2026-11-21. |
| r11 | 2026-11-21 | Scenario GPT Image 2.5 Sunburst inpaint for the two empty plates; hand: HTML canvas + DOM, Chrome headless over the DevTools protocol, ffmpeg (libx264) | none | 60 Scenario CU, 0 Gemini | Smelter row and freight yard in the r9b way: `art/drafts/ASSET-055/r11/` (game-ready package in `game/`, animatics `ASSET-055-r11-foundry-belt-{convoy,sabotage}-breaker[-game].mp4`, prompts in `art/prompts/ASSET-055-r11.txt`). Answers kr0's "Keep, build it" on r9b and the ask to do the other two. |
| r12 | 2026-11-21 | r11's package with the dark reveal added in the animation | none | 0 (r11's plates reused) | `art/drafts/ASSET-055/r12/` (game-ready `game/` per scene, animatics `ASSET-055-r12-foundry-belt-{convoy,sabotage}-breaker[-game].mp4`). Smelter row and freight yard follow r10, the Undercity version kr0 kept ("r10 looks good", 08:30Z). r11 is the unused lighter version. |

## Critic (2026-11-13)

[critic](../../feedback/synthetic/critic/2026-11-13-hardlight-ui-r2.md): a, c and d named conditions and a contract the GDD does not have; fixed in place to Heat wave, Reinforced, Night and Full combo with their GDD effects, and contracts pay +18 (level 3). Pick: b.

## Critic (2026-11-16)

r2 [critic](../../feedback/synthetic/critic/2026-11-16-hardlight-ui-r3.md): fixed the twist line, the route now shows the one district's five bands (only Undercity and podium are named), all three use the Undercity panel. Pick: a.

## kr0's marks

2026-11-15 (Review Desk, sub-20261115232120-854): **fix**, note: "right now we only have 1 map.". Answered by run r2.

2026-11-20 (Review Desk, sub-20261120025857-220): **fix**, "add variation in poses. same scenes. make the scene a bit animated." Run r3 (with ASSET-053 r5) answers it: two new Breaker poses per canon panel, one 8 s loop per scene, three stills.

2026-11-20 (Review Desk, sub-20261120120642-234): **fix**, "i liked the old ones better all with the same pose bring those back. they jsut need some animation for the background." Run r4 answers it: the five canon panels with the original pose, only the background animated.

## Drop splash strings per district

Checked against `unity/Assets/Hardlight/Runtime/Ui/DropSplash.cs`, `OpFlow.cs` and `unity/Assets/Core/Campaign/Ops.cs` on main (2026-11-20). Only districts in the game: Undercity (op 1) and Foundry Belt (op 2). Night Bazaar, Stacks, Glass Quarter and Ministry Core get no splash until they play.

| District (huge name) | Op | Route (Ops.cs) | Head line the game prints today | Head line the mockups show (proposed) | Panel (art) |
| --- | --- | --- | --- | --- | --- |
| UNDERCITY | 1 FIRST LIGHT, level 1 | Uplink | `FIRST LIGHT` (OpTitle) | `OP 1 · FIRST LIGHT · UPLINK RAID · LEVEL 1` | underpass; terminus-yard as a variant |
| FOUNDRY BELT | 2, level 2 (alert 2) | Convoy, Safehouse, Strike, Safehouse, Uplink (steps 1, 3, 5 are raids and show a splash; the Safehouses show the chapel) | `FOUNDRY BELT · STEP n OF 5` (OpName is the district name, so the op has no name of its own) | `OP 2 · STEP n OF 5 · CONVOY / STRIKE / UPLINK RAID · LEVEL 2` | smelter-row, freight-yard |

Flagged mismatches for the build:
1. The huge district text is `DistrictName(level)`, a list indexed by level (`Underpass, Freight Yard, Smelter Row, Glass Quarter, Terminus Yard`), and the panel is picked by level too. Op 1 (level 1) prints UNDERPASS and op 2 (level 2) prints FREIGHT YARD, so the Foundry Belt would never print its name big and a Glass Quarter panel could show on the climb. It should print the op's district (`OpFlow.Name(DistrictId)` uppercased: UNDERCITY, FOUNDRY BELT) and pick the panel by district (a seeded choice among that district's panels, or by raid kind).
2. For the Foundry Belt the head line repeats the district name once the huge text is fixed, so the build should drop the district from the head and print `OP 2 · STEP n OF 5 · <kind>`; today only "STEP n OF 5" is numbered, and `OpFlow.Name(StepKind)` has no Convoy or Strike label (it returns the enum name; the kind tag needs one added). The "OP n" prefix and the raid-kind tag are proposals, not printed today.
3. The level is not printed in an op (the head replaces `LEVEL n OF 5`); the mockups add `LEVEL n` to the head.
4. The game shows contract and condition names only (`LevelPlan.Name`) with no effect text, pay or twist card; the mockups show effect text, pay (15 x (1 + 0.1 (level - 1)), rounded: 15 at level 1, 17 at level 2) and a twist card as the GDD describes. Keep, trim or build is kr0's call.
5. The one-line job is the same text for every raid kind (`TipText.BriefingLine`, "Clear the waves, get to the Uplink, drop the Juggernaut, hold the zone."); a Convoy or Strike raid does not use the Uplink beats, so a per-kind job line is open (not invented here).
6. The Foundry mockups skip Bring it down and Wave 4 elsewhere (overpass spans and deck); the build should apply the GDD rule that a contract the district cannot support is not drawn, and check twists the same way.

2026-11-20 (Review Desk, sub-20261120173017-994): **fix**, "Make these work for the districts we currently have in the game. You already have most of it. Just need the name of district maybe the name of op or raid too." Run r5 answers it: splashes for the Undercity and the Foundry Belt with district and op names.

2026-11-20 (Review Desk, sub-20261120215752-890): **fix**, "dn't have to include 'step x of y'. I'd like for the screen sequence to start with the background, then the mech drops in, then the rest comes in." Starred: r6 a, b, c and r4-b glass-quarter (planned district, kept as a draft). Run r7 answers it: stills without the step count and three sequence animatics.

2026-11-20 (Review Desk, sub-20261120223043-567): **fix**, "looking good. raid type on the button. currently they all have instructions to play Uplink Raid rather than convoy or sabotage. otherwise keep as is for now. make sure they are properly animated for the game." Run r8 answers it: mission type on the drop button, a per-type job line, and game-ready layers with a sequence file for the build.

2026-11-21 (Review Desk, sub-20261121000744-803): **keep**, no note. The three r8 stills are canon (`art/ui/canon/drop-splash-{underpass,smelter-row,freight-yard}-v2.jpg`). The game-ready package (ambient loops, Breaker cutouts, `sequence.json`) stays in `art/drafts/ASSET-055/r8/game/` for the build. The v1 drop-splash panels stay as the plates' source; nothing retired.

2026-11-21 (Review Desk, q-splash-underpass-r9, sub-20261121015512-174): **Use the dark reveal instead**. Run r9 (`art/drafts/ASSET-055/r9/`) is the Undercity underpass splash: the canon painting in every frame, night-dark until impact, then flash, shake and the painted dust punch (the tilt cut stays as `-tilt` files, unused). The smelter row and freight yard follow the same way next.

2026-11-21 (thread, kr0): "I want undercity to be like foundry belt where the character comes down. Otherwise it looks good" and "Just regenerate the background without the mech if you need to." Run r10 (`art/drafts/ASSET-055/r10/`, retired 2026-11-21 when kr0 kept r9b, Scenario Ideogram 4.5 Precise Edit, 88 CU, prompt in `art/prompts/ASSET-055-r10.txt`): an empty underpass plate drawn in the concept's style, the r8 fall, the dark reveal until impact, and the painted dust and canon pixels at impact, so the Breaker drops in and the landed frame is the concept. kr0 kept the r9b version instead (desk q-splash-underpass-r9b, "Keep, build it"), so r10 is an unused alternate.

2026-11-21 (q-splash-underpass-r9b): **Keep, build it**. r9b is the Undercity splash; r10 is retired. Run r11 gives the smelter row and freight yard the same treatment.

2026-11-21 08:30Z (UI thread): kr0 picked r10 for the Undercity drop ("r10 looks good"). r9b moved to `art/drafts/ASSET-055/_retired/r9b/`; its two Scenario plates stay in `r9/plates/`. Nothing deleted.

2026-11-21 (thread, kr0 08:30Z): "r10 looks good". r10 (the dark reveal, drop-in) is the Undercity splash again; r9b is retired. Run r12 does the same for the smelter row and freight yard.

2026-11-21 09:58Z (Review Desk, q-splash-r12): **Keep both, build them**. r12 is the smelter row (Convoy) and freight yard (Sabotage) splash; with r10 for the Undercity, all three drop splashes are final and ready to build from `art/drafts/ASSET-055/r12/game/` and r10's package (still filed under `_retired/r10/`) (the build needs kr0's PC). r11 stays as the unused lighter version.

2026-11-21 10:04Z (UI thread): kr0 "build the splash". r10 moved back from `_retired/` to `art/drafts/ASSET-055/r10/` (kr0 kept it at 08:30Z); the build uses r10 for the Undercity and r12 for the Foundry Belt.
