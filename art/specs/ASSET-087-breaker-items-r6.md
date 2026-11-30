---
id: ASSET-087
name: "Breaker items in the r6 look: one piece per item, plus the Breaker wearing it"
category: item
status: canon
owner: art-director
lore_ids: [faction.crew, frame.breaker, place.garage]
target: concept
size: 896x1200
format: jpg
tool: scenario
model: "Gemini 3.1 Flash (Scenario)"
credit_budget: 100
reference_images: [art/characters/breaker/canon/turnaround-v1.jpg, art/characters/breaker/canon/assembled-r6-4-views.jpg, art/hardlight/playtest/2026-11-21-breaker-quality/after-probe.jpg]
canon: [art/characters/breaker/canon/items-r6/nanite-mounted.jpg, art/characters/breaker/canon/items-r6/nanite-mounted-alt.jpg, art/characters/breaker/canon/items-r6/cryo-mounted.jpg, art/characters/breaker/canon/items-r6/composite-mounted.jpg, art/characters/breaker/canon/items-r6/fusion-mounted.jpg]
tags: [hardlight, garage, items, cards, breaker, r6, mounted, ink]
canon_tags:
  - "art/characters/breaker/canon/items-r6/nanite-mounted.jpg | breaker r6 mounted item nanite repair core garage ink"
  - "art/characters/breaker/canon/items-r6/nanite-mounted-alt.jpg | breaker r6 mounted item nanite repair core alternate garage ink"
  - "art/characters/breaker/canon/items-r6/cryo-mounted.jpg | breaker r6 mounted item cryo vent heatsink garage ink"
  - "art/characters/breaker/canon/items-r6/composite-mounted.jpg | breaker r6 mounted item composite frame garage ink"
  - "art/characters/breaker/canon/items-r6/fusion-mounted.jpg | breaker r6 mounted item cold fusion cell garage ink"
updated: 2026-11-22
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
| r1 (mounted views, 5 items) | 2026-11-21 | Scenario, Gemini 3.1, 4:3 1K, reference turnaround-v1 (asset_xGJjzhoDGEzKdz8TtJCrm8Jn) | rail EY7jRMZMdcg4RJNdfHLh8KGf, pSn9J3Z89gTQk3qwbN6oFHki; shotgun S1EF96rfjhGeAoZnmCoLjrpe; winch pftbhXDvC7ADeJPHnc22kjsM; mortar PC7gDmjxypHKn1N2BhkV3mT5; uplink Uoy4N9TMm6pLG4iN9MoGtR5N (all prefixed `asset_`) | 78 | Style matches the r6 Breaker (pink-slate, mint spray, ink line); weapons read as embedded arm systems; mortar and Uplink sit on the pauldron. Files `art/drafts/ASSET-087/r1/`, sheet `sheet.jpg`. Rail pick: a (b shows the same weapon on the left arm) |
| r1b (mounted views, 6 items) | 2026-11-21 | Scenario, Gemini 3.1, 4:3 1K, same reference | vent YLyoQA97t7HTKxkeztQFpnWk; cryo 36b47zwzPVTdBJpZh2njgR4b; magnet 321X1E6rpZvjeuthMY2sJw3F; slag 2eSVRodYrpkWsBFqTDApyLJY; nanite T3CJ2Bh4YN9U9iGVxeEriuYG; wall-jump legs (treads replacement) uMfGw3ENuAr1SrfJYRsbN6mF (all prefixed `asset_`) | 78 | Same r6 look. Slag reads as slabs over the plates, Nanite as a small glowing core behind a hatch (no glass window), wall-jump legs show kick pistons and toe spikes on a wall. Sheet `sheet2.jpg` |
| r1c (mounted views, 8 items) | 2026-11-21 | Scenario, Gemini 3.1, 4:3 1K, same reference | starter S9EcCsQtoVDJATkPVPSU4xjV; jets WxatR9W2MVMBNE6TYLxsdD7K; strider 6gQx1JV6jzavsvhTY5UFYifR; composite JHKWKbcFfkhkcqbYwYacDsnG; mk2 Fqhhqixnyjcndi73RZGeEi7k; mk3 7oRPRZxGUcSm52TW4gRRKikp; fusion 2mDjcV5Qs9KXkZErQJCYsXw9; mk1 bPezUrNN5uNR6XPYh54Qp4PQ (all prefixed `asset_`) | 104 | Rear three-quarter for the reactors, front for the rest. Sheet `sheet3.jpg`. Notes: the jump-jets frame has stray cyan wing flames at the shoulders (reroll if kept); pile-bunker and minigun appear as the starter pair. Item-alone pieces and the card crops are still to do |
| fit (mounted views after the item fit) | 2026-11-21 | Unity, same render path | none | 0 | `art/drafts/ASSET-087/fit/<id>.jpg`, `sheet.jpg`, `before-after.jpg` (r0 vs fit, three-quarter). TripoRig fits the item anchors onto the r6 meshes: the forearms ride the minigun's barrel axis and the bunker's spike axis (a new light gun replaces only the barrels, a new heavy only the spike; the arms stay), `ItemShoulder` seats shoulder items on the mirrored pauldron, `ItemChest` puts chest plates on the torso front, `ItemShin`/`ItemFoot` put strider and treads on the kept shins with the treads on the ground |
| r2 (mounted views, redo nanite and mortar; magnet dropped) | 2026-11-22 | Scenario, Gemini 3.1, 4:3 1K, same reference, 2 variants each | nanite WrWJKiVGGdSciTtGmT96W1vb, az6LnnUzpyebq48MXAwkdw3F (pick b); mortar hYqNXxYcHC7vU7jRKuPr9uK3 (three tubes, rejected), yZu2PJkKMZPUc28gEockjhg2 (pick b) (all prefixed `asset_`) | 52 | kr0 mark on the Review Desk: fix. Keep the starred (mk3, mk2, mk1, cryo, fusion, composite) and the jump-jets art; redo nanite and mortar; drop the Salvage magnet. Nanite: no window, no hatch, a mint glow in the chest seams and threads over repaired plates. Mortar: twin tubes fixed into a reinforced pauldron with a feed hose, not a ring on a post. Files `art/drafts/ASSET-087/r2/` (`nanite-mounted.jpg`, `mortar-mounted.jpg` are the picks) |

Image runs are made from the cloud thread (Scenario MCP is signed in there; kr0-linux has no image model). Budget: 100 CU until kr0 approves more; 600 CU proposed for the full set: 20 items x (1 piece + 1 mounted view) x about 13 CU, plus rerolls; kr0 to confirm.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-22 02:13Z | r1, r1b, r1c | fix | keep the starred one. redo nanite, mortar, and let's just drop magnet because it's a dumb item. the jet should work as is. if the art reflects that then keep that art too. |
| 2026-11-22 22:45Z | r2 | keep | (no words; kept nanite-mounted, nanite-a, cryo-mounted, composite-mounted, fusion-mounted) |

Transcribed from `feedback/human/2026-11-22-review-desk-marks.md`.

**Canon (kr0 keep, Review Desk 2026-11-22):** nanite (r2 pick plus its alternate), cryo, composite and fusion mounted views moved to `art/characters/breaker/canon/items-r6/`. The other r1 and r2 mounted views stay drafts. Salvage magnet dropped from the game.

## Modeling brief (2026-11-30)

kr0 is hiring human 3D modelers to retopologise and remake the AI meshes. The brief for them is a phone-viewable page: https://claude.ai/artifact/R9Z2zJLLENFF6GbWv4fBkq (source in that thread's scratchpad). Per item: slot, mount point, size envelope in metres (Breaker 6.5 m, measured from `assembled-r6.glb`), named moving-part nodes the game animates, kr0's note, the concept (canon or the r1/r2 draft) and the in-game `fit/` view. Also the base Breaker retopo (shoulder and knee/hip fixes from kr0's notes) and proposed triangle budgets (desk `q-breaker-item-mesh-brief`). Order: P1 minigun, pile-bunker, jump-jets, Reactor Mk1; P2 cryo, composite, nanite, Mk2, Mk3, fusion; P3 shotgun, rail, winch, mortar, flash-vent, Uplink, strider, slag; later plasma and the wall-jump legs. Bunker-buster left out (kr0: drop it). No automated mesh runs until kr0 asks.
