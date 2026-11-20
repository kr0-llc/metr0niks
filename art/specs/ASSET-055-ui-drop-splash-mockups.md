---
id: ASSET-055
name: "Hardlight drop splash (replaces the briefing): mockups"
category: ui
status: review
owner: art-director
lore_ids: [faction.crew]
target: ui
size: 1920x1080
format: jpg
tool: hand
model: ""
credit_budget: 0
reference_images: []
canon: []
tags: [hardlight, ui, mockup, briefing, redesign-r2]
canon_tags: []
updated: 2026-11-20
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

## Critic (2026-11-13)

[critic](../../feedback/synthetic/critic/2026-11-13-hardlight-ui-r2.md): a, c and d named conditions and a contract the GDD does not have; fixed in place to Heat wave, Reinforced, Night and Full combo with their GDD effects, and contracts pay +18 (level 3). Pick: b.

## Critic (2026-11-16)

r2 [critic](../../feedback/synthetic/critic/2026-11-16-hardlight-ui-r3.md): fixed the twist line, the route now shows the one district's five bands (only Undercity and podium are named), all three use the Undercity panel. Pick: a.

## kr0's marks

2026-11-15 (Review Desk, sub-20261115232120-854): **fix**, note: "right now we only have 1 map.". Answered by run r2.

2026-11-20 (Review Desk, sub-20261120025857-220): **fix**, "add variation in poses. same scenes. make the scene a bit animated." Run r3 (with ASSET-053 r5) answers it: two new Breaker poses per canon panel, one 8 s loop per scene, three stills.

2026-11-20 (Review Desk, sub-20261120120642-234): **fix**, "i liked the old ones better all with the same pose bring those back. they jsut need some animation for the background." Run r4 answers it: the five canon panels with the original pose, only the background animated.
