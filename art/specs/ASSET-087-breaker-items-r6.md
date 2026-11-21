---
id: ASSET-087
name: "Breaker items in the r6 look: one piece per item, plus the Breaker wearing it"
category: item
status: spec
owner: art-director
lore_ids: [faction.crew, frame.breaker, place.garage]
target: concept
size: 896x1200
format: jpg
tool: scenario
model: "Gemini 3.1 Flash (Scenario)"
credit_budget: 100
reference_images: [art/characters/breaker/canon/turnaround-v1.jpg, art/characters/breaker/canon/assembled-r6-4-views.jpg, art/hardlight/playtest/2026-11-21-breaker-quality/after-probe.jpg]
canon: []
tags: [hardlight, garage, items, cards, breaker, r6, mounted, ink]
canon_tags: []
updated: 2026-11-21
---

## Why

kr0's notes on the Breaker parts sheet (`feedback/human/2026-11-21-breaker-parts-sheet-notes.md`, artifact https://claude.ai/artifact/ARb7nPCqWQpNDuQkM4Gw3V): "The item art does not match the current Breaker frame in colour and art style. Nail ONE art piece per item, plus a 2D view of the Breaker with the item equipped, per row." The ASSET-034 and ASSET-043 cards were drawn in tan and rust before the Breaker went pink-slate (r5/r6). This replaces them, row by row, once kr0 keeps a row on the Review Desk. Goal: the Breaker looks nice online.

## Look

- **Match the Breaker r6 turnaround** (`turnaround-v1.jpg`): slate-grey plates, dusty pink panels, mint and pink spray graffiti, chipped edges, black ink line with a flat watercolour wash on cream paper. No tan, no rust, no government red.
- **Built into the mech, not carried.** Weapons are arm systems that replace the forearm (the minigun arm, the pile-bunker arm), never a hand-held gun. Shoulder items clamp on the pauldron; Core items sit in the chest; reactors on the back; leg items are the legs.
- **Piece:** the item alone, three-quarter view, the size it is on the mech, its mount (collar, clamp, socket) shown so it reads as a Breaker part. No words, no UI.
- **Mounted view:** the Breaker in the turnaround's front three-quarter pose wearing only that item (everything else stock: minigun, pile-bunker, jump-jets, Reactor Mk1), the item's mount point clearly visible.
- Starter parts look worn and patched; bought parts cleaner but sprayed by the Krew.

Per item (kr0's notes, 2026-11-21):

| Id | Item | Note for the art |
| --- | --- | --- |
| minigun | Minigun | Rethink: the r6 one-piece minigun arm (canon `assembled-r6`), six barrels, pink housing |
| pile | Pile-bunker | Keep the idea; redraw in the r6 style |
| shotgun | Shotgun | Rethink: a wide-bore drum arm, not a long gun |
| rail | Rail rifle | Rethink: "looks like a regular hand-held rifle, but our mech has embedded weapon systems": twin rails along the forearm |
| plasma | Plasma cutter | Later: the art can wait; its juice (the plasma effect) matters more |
| buster | Bunker-buster | kr0: "drop this one". No art |
| winch | Industrial mag-winch | Rethink: a cable drum and claw on the forearm (rules proposed in GDD-D168) |
| treads | Siege treads | kr0: "bad"; replace with a wall-jump leg item. Art: legs with wall-kick pistons on the calves, plus a mounted concept |
| composite | Composite frame | Rethink: lighter open-frame chest plates |
| slag | Ablative slag-plating | Rethink: "composite armour put on top of the Breaker model": thick bolted slabs over the r6 plates |
| nanite | Nanite repair core | Rethink: "not a glass window; a faintly glowing core where the nanites come from" (lore) |
| jets, strider, cryo, vent, magnet, uplink, mk1, mk2, mk3, fusion, mortar | the rest | No mark: redraw in the r6 style so the rack matches |

## Prompt

Style prompt: `art/prompts/ASSET-087-style.txt` (to write with the first run): the r6 turnaround as reference image 1, one line per item from the table above and its `Desc` in `unity/Assets/Core/Campaign/Parts.cs`. The mounted view also sends the in-game turnaround (`after-probe.jpg`) for the pose and proportions.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r0 (mounted views from the game) | 2026-11-21 | Unity, `BreakerProbe.CaptureItems` (each part fitted alone, front and three-quarter) | none | 0 | `art/drafts/ASSET-087/r0/<id>.jpg`, contact sheet `sheet.jpg`. Finding: on the r6 Breaker the item views do not sit on the mech. A light gun or heavy that replaces an arm (shotgun, rail, plasma, buster, winch) hides the Tripo arm and floats beside the body with no arm; shoulder items (mortar, magnet, uplink, cryo, vent) stand on posts well above the new pauldron; the treads float under the feet; slag and composite are flat boxes on the chest. The drawn art should show where each part really mounts; the item views need a fit pass to the r6 arms (`ArmScale` 1.7) and pauldrons |

Not run yet: no image model reachable from kr0-linux on 2026-11-21 (Scenario needs sign-in, the Gemini MCP failed to connect, no Gemini key in the environment). Budget: 100 CU until kr0 approves more; 600 CU proposed for the full set: 20 items x (1 piece + 1 mounted view) x about 13 CU, plus rerolls; kr0 to confirm.

## kr0's marks

None yet.
