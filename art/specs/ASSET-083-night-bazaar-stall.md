---
id: ASSET-083
name: "Night Bazaar stall: full-screen animated Unknown stop"
category: ui
status: canon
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
canon: [art/ui/canon/bazaar-plate-v1.jpg, art/ui/canon/bazaar-poster-v1.jpg, art/ui/canon/bazaar-loop-v1.mp4, art/ui/canon/bazaar-lady-edit-1-v1.jpg, art/ui/canon/bazaar-lady-edit-2-v1.jpg]
tags: [ink, hardlight, night-bazaar, stall, unknown-stop, ui, animated, loop, full-screen, dao]
canon_tags:
  - "art/ui/canon/bazaar-plate-v1.jpg | unknown stop night bazaar stall lanterns weapons hologram lady vape animated loop"
  - "art/ui/canon/bazaar-poster-v1.jpg | unknown stop night bazaar stall lanterns weapons hologram lady vape animated loop"
  - "art/ui/canon/bazaar-loop-v1.mp4 | unknown stop night bazaar stall lanterns weapons hologram lady vape animated loop"
  - "art/ui/canon/bazaar-lady-edit-1-v1.jpg | unknown stop night bazaar stall lanterns weapons hologram lady vape animated loop"
  - "art/ui/canon/bazaar-lady-edit-2-v1.jpg | unknown stop night bazaar stall lanterns weapons hologram lady vape animated loop"
updated: 2026-11-21
---

## Why

kr0, 2026-11-20 (Review Desk, q-unknown-nodes and [GDD-D153](../../decisions/gdd-decisions.md)): Unknown stops are Chapel, Night Bazaar and Meet the Defector; "same 2d art with choices as the chapel". The Night Bazaar sells exotic weapons and Netsight powers, very expensive.

## Look

- Dao Mandela's stall in the Night Bazaar at night, people-free (Dao has stepped away): a canopy of tarps and paper lanterns, racks of strange salvaged mech weapons, glass jars and cases of glowing Netsight power chips, cables, a battered counter, a small brass bell.
- Busy market lanes fade into rain and steam behind; neon in the State palette with tiny Krew pink and cyan accents; no lettering.
- Animated like the chapels: lanterns sway, chips pulse, steam from a noodle cart, rain at the edges, a flickering tube.
- Friendly but shady; the counter and the goods sit in the left half.
- r2 (kr0's fix, 2026-11-20): a shady, world-weary older woman of the night market leans on the crates in the left foreground, smoking a futuristic vape (pink tip); Blade Runner street mood, not sexualised.

## Prompt

`art/prompts/ASSET-083-084-r1.txt` (block D), sent to Nano Banana 2.1 in the Scenario "Metr0nik" project with the canon overpass chapel plate as the style reference (the Gemini API had no credits left). Animated by `art/drafts/ASSET-083/r1/stop-loop.html#bazaar` and `DIR=ASSET-083/r1 PAGE=stop-loop.html PREFIX=stop node art/prompts/ASSET-077-capture.cjs r1 bazaar`, like the chapels.

`art/prompts/ASSET-083-r2.txt` (r2, kr0's fix): an image edit of r1 plate 1 adding the lady; plate 1 of the edit was aligned to the r1 plate (0.989 scale, 8 px down) and only her silhouette pasted in (`art/drafts/ASSET-083/r2/lady-mask.png`), so the r1 loop's lights, glyph blurs and coordinates still fit. Animated by `art/drafts/ASSET-083/r2/stop-loop.html#bazaar` and `DIR=ASSET-083/r2 PAGE=stop-loop.html PREFIX=ASSET-083-r2 node art/prompts/ASSET-077-capture.cjs r2 bazaar`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-20 | Scenario Nano Banana 2.1 | asset_VGipebx2zoVeUv15a3XZyEgp, asset_ro3n8NtcmvPn1aGEWyQqJV5c | 26 | 2 plates at 2K; plate 1 animated, after the critic (`feedback/synthetic/critic/2026-11-20-asset-083-084-r1-stops.md`) blanked the glyph signs, tightened the lantern patch, dropped the tarp and plant sway, pink charge cells (loop: lanterns, bulbs, hologram glitch, chip case, noodle steam, rain, swaying lantern). In Unity as `Art/Safehouse/stop-bazaar-loop.webm` and `Resources/Ui/Safehouse/stop-bazaar-poster.jpg` (not wired yet) |
| r2 | 2026-11-20 | Scenario Nano Banana 2.1 (edit of r1 plate 1) | asset_NSwJgRWy17i36yo8rrDdLGCr, asset_P8AH3D9qv74WFrNN3fSxCAJh | 26 | 2 edits at 2K; edit 1 has the vape (edit 2 drew a cigarette, kept as a draft). The lady pasted into the r1 plate (`ASSET-083-r2-plate.jpg`) and animated: she breathes, draws on the vape every 6 s (the pink tip flares and lights her face) and exhales a cloud that drifts right and thins; her cutout sits over the lane's lanterns and steam, rain over her. Critic (`feedback/synthetic/critic/2026-11-20-asset-083-r2-lady.md`): plate pass 0.72, edit 2 fail (cigarette); its fixes done: the vape's painted tip tinted Krew pink and the loop's flare moved onto it, the mask grown 4 px to cover leftover counter lines; the coat hem seam it noted was left as is (a soft hem line, no redraw). In Unity as `Art/Safehouse/stop-bazaar-loop.webm` and `Resources/Ui/Safehouse/stop-bazaar-poster.jpg` (replacing r1; same files and GUIDs) |

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-20 | r1 | fix | "i like it. add a shady guy on the side or some cyberpunk hoe that looks like an old prostitute from bladerunner movie smoking a cigarette on the dark alley part of the photo." (Review Desk art-asset-083, sub-20261120223043-567) |
| 2026-11-20 | r1 | fix | "I want the shady lady character on the side smoking a futuristic vape." (Review Desk art-asset-083, sub-20261120225640-493; replaces the note above) |
| 2026-11-21 | r2 | keep | no note (Review Desk art-asset-083; kept images r2-1, r2-2, the loop preview, poster and plate) |

The keep makes r2 canon: the plate (the r1 plate with the lady pasted in), poster, the game's own 24 s loop (as a review MP4) and the two raw edits moved to `art/ui/canon/bazaar-*-v1`; the loop page now reads the canon plate. The preview WebP stays in `art/drafts/ASSET-083/r2/`.
