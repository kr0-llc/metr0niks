---
id: ASSET-083
name: "Night Bazaar stall: full-screen animated Unknown stop"
category: ui
status: review
owner: art-director
lore_ids: [char.dao-mandela, faction.crew]
target: ui
size: 1920x1080 full screen (24 s seamless loop plus poster); the focus in the left 53%, the right side quiet under the Unknown stop panel
format: webm (VP8, Unity) + mp4 (review) + jpg poster
tool: scenario
model: "Nano Banana 2.1 via Scenario (plates) + hand compositing (loops)"
credit_budget: 60
reference_images: [art/ui/canon/chapel-b-plate-v1.jpg]
reference_approved_by: "kr0 (ASSET-077 canon, 2026-11-20)"
canon: []
tags: [ink, hardlight, night-bazaar, stall, unknown-stop, ui, animated, loop, full-screen, dao]
canon_tags: []
updated: 2026-11-20
---

## Why

kr0, 2026-11-20 (Review Desk, q-unknown-nodes and [GDD-D153](../../decisions/gdd-decisions.md)): Unknown stops are Chapel, Night Bazaar and Meet the Defector; "same 2d art with choices as the chapel". The Night Bazaar sells exotic weapons and Netsight powers, very expensive.

## Look

- Dao Mandela's stall in the Night Bazaar at night, people-free (Dao has stepped away): a canopy of tarps and paper lanterns, racks of strange salvaged mech weapons, glass jars and cases of glowing Netsight power chips, cables, a battered counter, a small brass bell.
- Busy market lanes fade into rain and steam behind; neon in the State palette with tiny Krew pink and cyan accents; no lettering.
- Animated like the chapels: lanterns sway, chips pulse, steam from a noodle cart, rain at the edges, a flickering tube.
- Friendly but shady; the counter and the goods sit in the left half.

## Prompt

`art/prompts/ASSET-083-084-r1.txt` (block D), sent to Nano Banana 2.1 in the Scenario "Metr0nik" project with the canon overpass chapel plate as the style reference (the Gemini API had no credits left). Animated by `art/drafts/ASSET-083/r1/stop-loop.html#bazaar` and `DIR=ASSET-083/r1 PAGE=stop-loop.html PREFIX=stop node art/prompts/ASSET-077-capture.cjs r1 bazaar`, like the chapels.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-20 | Scenario Nano Banana 2.1 | asset_VGipebx2zoVeUv15a3XZyEgp, asset_ro3n8NtcmvPn1aGEWyQqJV5c | 26 | 2 plates at 2K; plate 1 animated, after the critic (`feedback/synthetic/critic/2026-11-20-asset-083-084-r1-stops.md`) blanked the glyph signs, tightened the lantern patch, dropped the tarp and plant sway, pink charge cells (loop: lanterns, bulbs, hologram glitch, chip case, noodle steam, rain, swaying lantern). In Unity as `Art/Safehouse/stop-bazaar-loop.webm` and `Resources/Ui/Safehouse/stop-bazaar-poster.jpg` (not wired yet) |

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
