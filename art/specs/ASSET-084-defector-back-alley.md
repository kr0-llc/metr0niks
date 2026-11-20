---
id: ASSET-084
name: "Meet the Defector: back-alley full-screen animated Unknown stop"
category: ui
status: review
owner: art-director
lore_ids: [faction.government, faction.crew]
target: ui
size: 1920x1080 full screen (24 s seamless loop plus poster); the focus in the left 53%, the right side quiet under the Unknown stop panel
format: webm (VP8, Unity) + mp4 (review) + jpg poster
tool: scenario
model: "Nano Banana 2.1 via Scenario (plates) + hand compositing (loops)"
credit_budget: 60
reference_images: [art/ui/canon/chapel-b-plate-v1.jpg]
reference_approved_by: "kr0 (ASSET-077 canon, 2026-11-20)"
canon: []
tags: [ink, hardlight, defector, alley, unknown-stop, ui, animated, loop, full-screen, state]
canon_tags: []
updated: 2026-11-20
---

## Why

kr0, 2026-11-20 (Review Desk, q-unknown-nodes and [GDD-D153](../../decisions/gdd-decisions.md)): Unknown stops are Chapel, Night Bazaar and Meet the Defector; "same 2d art with choices as the chapel". A State officer who wants out meets the Krew in a back alley: pay to cool the Crackdown, or buy St0len OEM Plans.

## Look

- A narrow wet back alley at night between megablocks: fire escapes, AC units, steam from a grate, a dumpster, puddles; one warm lamp over a side door.
- The defector: one figure in a long State officer's coat (gunmetal and grey, a small red collar light), face hidden under a hood and a cheap umbrella, standing in the lamp light left of centre, holding a slim case; seen from the side, calm, no weapon.
- Tense but not hostile; the State's red only on his collar light and a far searchlight.
- Animated: rain, the umbrella drips, his cigarette or breath glows, a searchlight sweeps far above, the lamp buzzes.
- No lettering, no State insignia that reads as text.

## Prompt

`art/prompts/ASSET-083-084-r1.txt` (block E), sent to Nano Banana 2.1 in the Scenario "Metr0nik" project with the canon overpass chapel plate as the style reference (the Gemini API had no credits left). Animated by `art/drafts/ASSET-083/r1/stop-loop.html#defector` and `DIR=ASSET-083/r1 PAGE=stop-loop.html PREFIX=stop node art/prompts/ASSET-077-capture.cjs r1 defector`, like the chapels.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-20 | Scenario Nano Banana 2.1 | asset_7y9iUMaidQNQjQKiCmgBm17z, asset_yCwsqixEDK7u3teJzspQgoLA | 26 | 2 plates at 2K; plate 1 animated, after the critic (`feedback/synthetic/critic/2026-11-20-asset-083-084-r1-stops.md`) failed plate 2 (fake notice text, no umbrella shaft); dropped the second searchlight beam, the lamp-stutter box and the lean (loop: rain, door lamp buzz, searchlight flare, grate steam, umbrella drips, puddle splashes, far signs, the defector breathes). In Unity as `Art/Safehouse/stop-defector-loop.webm` and `Resources/Ui/Safehouse/stop-defector-poster.jpg` (not wired yet) |

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
