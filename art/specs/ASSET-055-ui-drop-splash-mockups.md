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
updated: 2026-11-16
---

## Why

kr0, 2026-11-13: "i want a thorough review of existing UI screens, then many suggestions for improvements, mockups etc. i like the splash screen with art idea it had." Full critique: `research/2026-11-13-hardlight-ui-review/README.md`.

## Look

Round 3 (r2), for kr0's note "right now we only have 1 map": the splash names the raid (1 of 5) and the band, not a district, and uses the canon ASSET-053 panels.

- `a-one-map`: canon panel, raid N of 5 and band, contract, condition, twist; auto-continues
- `b-route`: the same plus the climb drawn as the one district's five bands, where you land and the uplink (kr0 starred the route idea)
- `c-dao`: Dao's radio line changes with the raid number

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

## Critic (2026-11-13)

[critic](../../feedback/synthetic/critic/2026-11-13-hardlight-ui-r2.md): a, c and d named conditions and a contract the GDD does not have; fixed in place to Heat wave, Reinforced, Night and Full combo with their GDD effects, and contracts pay +18 (level 3). Pick: b.

## Critic (2026-11-16)

r2 [critic](../../feedback/synthetic/critic/2026-11-16-hardlight-ui-r3.md): fixed the twist line, the route now shows the one district's five bands (only Undercity and podium are named), all three use the Undercity panel. Pick: a.

## kr0's marks

None yet.

2026-11-15 (Review Desk, sub-20261115232120-854): **fix**, note: "right now we only have 1 map.". Answered by run r2.
