# Hardlight art gap audit (2026-11-08)

Audit only: no art generated, no credits spent. Asked by kr0: "what art is missing? pay close attention to the art pipeline and whether we have references for art, meshes for enemies, any missing animations ... the walker and drone and the player frame look ok right now, lets keep them." Evidence: `art/CANON.md`, the specs, `unity/Assets/Hardlight/Runtime/*`, the 2026-11-08 playtest shots (`art/hardlight/playtest/2026-11-08/`), `feedback/synthetic/qa/2026-11-08-playtester.md`. Credit maths: Gemini 3.1 ref 13 CU, Tripo P2 mesh 240 CU (220 standard texture), weekly cap 2,000 CU (`art/spend.md`), so a week buys about 7 meshes.

## 1. The pipeline as it is

| Step | Where | How it is done today |
| --- | --- | --- |
| Spec | `art/specs/ASSET-NNN-*.md` (`_template.md`; `tests/art/spec-check.mjs`) | Hand-written; `credit_budget` is a 100 CU "ceiling" that real jobs ignore (ASSET-017 spent 1,570, ASSET-033 1,784, noted in the spec) |
| Reference sheet | Scenario Gemini 3.1, `art/prompts/`, drafts in `art/drafts/<id>/`, marks on the Review Desk, keeps to `art/characters/<name>/canon/` and `reference.html` | Works; every `reference.html` shows only canon files (checked all 15). Marks still wait on two sheets (ASSET-007 pedestal, ASSET-008 rename, kr0 2026-11-06) |
| Part reference for a mesh | Gemini redraw of one part alone, on white, from the canon sheet (`art/hardlight/meshes/*-ref.jpg`) | Trial and error (whole-mech and biped refs retired); ink is baked into the Tripo texture |
| Mesh | Tripo P2 image-to-3D, one rigid GLB per part, normalised to 1.0, no skeleton | Files land in `art/hardlight/meshes/`, `v2/`, `v3/` (not `art/drafts/`, and `art/README.md` calls `art/hardlight/` "not reference art" while `CANON.md` lists them) |
| Pivots | README tables of u, v, w fractions "read off vertex plots, plus or minus 0.07" | By eye, per part; no rig data travels with the GLB |
| Into Unity | Hand copy to `unity/Assets/Hardlight/Art/Meshes/*.glb` (v1, v2, v3 flattened), menu Hardlight > Build > Rebuild Mesh Refs (`HlMeshRefsBuilder.cs`) writes `Resources/HlMeshRefs.asset` and a 2048 px `Tex/<name>.jpg` | Two copies of every GLB with no check that they match; adding a mesh also means editing `TripoPart`, `files` and `Yaw` in `TripoKit.cs` and a mount in a view |
| Mount and animate | `TripoRig.cs` (Breaker), `EnemyView.Tripo.cs` (walker, drone), `HlDressing.Props.cs` (props); every clip is C# on transforms, held on twos (`Twos = 1/12`); primitives stay under each Tripo mesh for F1 | No Animator, no clips, no skinning: a new move is code, a new unit is a new view class (`EnemyViews/*.cs`) |
| Check | `HardlightShowroom` lists every mesh and animation with tris and size; `HardlightTripoTests`, `InkLookTests`, `MechSkinSniperLookTests` | Good; the showroom is the one place to compare against the sheets |

Broken or undocumented: ASSET-044's pick (kr0 2026-11-08, "#1", recorded in `design/prototypes/hardlight.md`) is not in the spec's marks ("None yet"). ASSET-039 has placeholder Why and Look ("0390"). `ASSET-008-scuttler-pack.md` and `TickView.cs` ("after art/characters/scuttler") use the old name; the folder is `tick-drone`. Three paid refs (vending machine, sign post, pipe run, `v3/`) never got their Tripo run (429). Tim-o's October Tripo mesh (`asset_xhPHTKBPCQgbrwErBttNdQVC`) is outside this pipeline. No spec exists for anything primitives-only (sniper, tick, Bulwark, boss, pods, crate, garage crew), so those units have no art step at all.

## 2. Coverage matrix

Sheet: canon unless said. Mesh: Tripo GLB in `Hardlight/Art/Meshes`, else primitives (`PInk` boxes and balls) or procedural. Anims are code; "tell" means the pre-attack read the GDD rule gives.

| Thing | Lore id | Sheet | Concept | Mesh | Rig and clips (have / missing) | In game now | Gap |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Breaker frame | `frame.breaker` (proposed) | ASSET-013 | `art/ink/canon/mechs.png`, `art/ink-poc/breaker-ref.jpg` | 8 GLBs: torso, arm-minigun, arm-bunker, leg (v1); thigh, shin, minigun-housing, barrels (v2) | walk with folding knees, torso aim lag, barrel spin and kick, pile wind-back and strike, jet squash-stretch, hit flinch, idle breathing, death = cube burst / **dash pose** (streaks only), landing stomp, drop-in and extract pose, overheat body vent | Night Krew skin per pilot (`MechSkins`), shots 07, 11, 18 | Clips only; look kept |
| Parts, 7 Pack A | `faction.crew` | n/a | ASSET-034 cards and mounted views | primitives on rig pivots (`ItemMounts`, `ItemRig`): rail, plasma, winch, mortar, flash-vent, nanite, Mk2 | plasma flame, mortar yaw, nanite hands / rail recoil, winch reel | cards in `Resources/HlItemCards/` | None |
| Parts, 14 more in code | `faction.crew` | n/a | ASSET-043 spec, not run | 4 starters are the Tripo meshes; 10 plain still silhouettes (shotgun, buster, cryo, magnet, strider, treads, composite, slag, Mk3, fusion) | none | garage shows initials (shot 02); "shotgun preview is a flat pink block" (QA UX-4) | 14 cards (182 CU); better silhouettes |
| Parts, 7 not in code | none | none | none | none | none | Arc caster, Redline vent, Seismic hammer, Breach charges, Overdrive core, Grav-skids, Uplink antenna absent | Rules first, then cards |
| Tim-o | `frame.tim-o` | ASSET-012, ASSET-041 (hero, sheet, cutaway) | ink boards | none in Hardlight (old Tripo mesh outside the repo pipeline) | none | not in game; every pilot is a Breaker | Frame or skin? (Q1) |
| Runner, Tender, Longshot | `frame.runner`, `frame.tender`, `frame.longshot` | ASSET-014 (3 sheets), 015, 016 | none | none | none | not in game | Each about 8 parts, 2,000 CU (Q1) |
| Riot drone | `enemy.riot-drone` (canon) | ASSET-005 v3 (+v1, v2, board) | `ink/canon/enemies.png` | `riot-drone.glb` (v1, rigid) | hover, tilt, lean, hit flash, Blackout fall / **fire tell** (GDD 0.45 s hold: nothing visible), rotor spin, death (shard burst, view removed) | shot 07 | Tell and death clips; look kept |
| Police walker | `enemy.police-walker` (canon) | ASSET-006 v2 | enemies board | `walker-body.glb` + `walker-leg.glb` x4 (v2); `police-walker.glb` (v1 fallback) | diagonal gait on twos, lean -12 on tell, +18 on charge, red tell ball, hit snap / **ram wind-up pose** (crouch, plow drop), recovery, death | shot 20 | QA-3: ram is the top L1 killer and the tell is not read; look kept |
| Elite walker | none | none | none | walker meshes at 1.3 size, warmer tint | as walker | GDD says gold trim; primitive build has amber trim, Tripo build does not | Trim on Tripo, crown mark |
| Rooftop sniper | `enemy.rooftop-sniper` (canon) | ASSET-007 (fix: remove pedestal) | enemies board | primitives after the sheet, two-bone legs and arms (`SniperView`) | crouch, hop, land, aim, laser thin to thick, ground ring, slump when off / death, fall and stun pose | shot 18 (red figures on the roof) | Sheet fix; mesh (4 parts, about 1,000 CU); QA-2 sync fix is sim |
| Tick drone | `enemy.tick-drone` (canon) | ASSET-008 (rename) | enemies board | primitives (`TickView`) | leg scurry, eye strobe, beep blink tell / death pose (explodes) | shot 17 (small red dots) | Mesh (1 run, 240 CU) optional at 2.7 m |
| Bulwark | `enemy.bulwark` | ASSET-009 | none | primitives: walker body + shield plate (`BulwarkView`) | plate pull-back tell, thrust, shield drop and flicker, core pulse / death, stagger pose | `enemies-bulwark.png` | Tell is small; shield mesh on the walker body (1 run) |
| Wave-3 boss (Juggernaut) | none | **none** | none | primitives: walker frame at 16 m, fist, vents, core doors (`BossView`) | fist raise, slam line and ring, phase vents, roar shake, Blackout shrug / death | shot 11 | No sheet, no lore entry (Q2) |
| Warden | `enemy.warden` | ASSET-010 | plaza siege ASSET-004 | none | none | not in sim or view | Slice 7; about 3 parts, 760 CU, after the sim |
| Wrecker, Sniper pair | none | none | none | none | none | not in sim | Lore and sheet when scheduled |
| Enforcer | `enemy.enforcer` | ASSET-011 | none | none | none | not in GDD table or sim | Park |
| Drop pods (Repair, Overclock) | none | none | none | spinning cube + `HlPodBeacon` column + ring | fall-in, fizzle | shot 17 | Small pod mesh (1 run) |
| Salvage crate | none | none | none | gold cube and beam (`ItemFx`) | sparks | GDD-D88 rework in flight | Mesh after D88 lands |
| District: buildings, deck, plaza | `place.the-city` | n/a | ASSET-002, 003, 004 canon | voxel greedy mesh (`CityGen`, `RaidGen`), `BoardPalette` | collapse, creak outlines | shots 07, 11, 18 | Towers are boxes; no path from concept to facade kit |
| District: props and dressing | `place.the-city` | ASSET-029 to 032, 042 sheets (used by Metro Lab, not Hardlight) | `HlDressing`: glyph signs, shutters, AC boxes, pipes, cables, crates; Tripo `ac-unit`, `skybridge`, `dumpster-crates`, `rubble-pile` | trample, ride a falling chunk | shot 20 rubble | GDD hazard props (water tower, container stack, gantry crane, slag vat, billboard) absent; signs are random glyphs, not the canon sign sheets |
| HUD | n/a | ink boards | code-drawn (`InkUiArt`, Bangers and Patrick Hand fonts) | pulses, flashes | all shots | None (UX-3 layout is UI, not art) |
| Netsight | `term.netsight` | ASSET-039 retired by kr0 | code pictograms (`NetsightArt`), hologram shader | open 0.12 s | shot 12 | None |
| Garage screen | `place.chop-shop` | ASSET-044 r1 (review; kr0 picked #1) | `ink/canon/garage.png` | built set (`GarageStage`), 6 cached mechs (`GarageMech`) | crew walk and work | shot 02 | Transcribe the mark; cards above |
| Garage NPCs | `char.dao-mandela`, `char.dz33`, `char.spooky-j` | ASSET-036, 037, 038 | none | block figures in cyan jackets (`GarageCrew`), not the three characters | pace, weld, tap, bob | shot 02 | Meshes or ink cut-outs (Q3) |
| Title, briefing, report | n/a | none | text panels, pink 0 correct | none | shots 01, 06, 10 | Key art only if kr0 wants it |

Headline: 11 of 11 named units have a canon sheet; 3 of 9 built enemy kinds have a mesh (walker, drone, Elite as the walker); 4 are primitives (sniper, tick, Bulwark, boss) and the boss has no sheet; 7 of 21 built parts have cards; 0 of 3 garage NPCs are in the game as themselves; 0 of 4 other crew frames are built.

## 3. Walker, drone, player frame: keep as they are

- **Player frame (Breaker):** `TripoRig.Attach(Breaker, pilot)` mounts 8 GLBs (v1 torso 14,009 tris, arm-minigun 13,640, arm-bunker 13,266, leg 13,092 as fallback; v2 thigh 5,853, shin 6,081, housing 5,586, barrels 2,781) on `Hardlight.InkKit.Breaker`'s procedural rig, scales `TorsoScale` 2.24 etc. in rig units, paints the Night Krew skin (`MechSkins`, graphite body, pilot neon tags and lamps, two glowing back vents). Refs `art/hardlight/meshes/*-ref.jpg`, `v2/*-ref.jpg`; style ref `art/ink-poc/breaker-ref.jpg`. Do not regenerate. Clip gaps only: dash body pose, landing stomp, drop-in and extract, overheat vent.
- **Police walker:** `EnemyView.Tripo` v2 hull `walker-body.glb` (8,567) with four `walker-leg.glb` (5,104) on the README sockets, `GaitSwing` 24, diagonal gait on twos; v1 `police-walker.glb` (14,675) is the fallback. Clip gaps: ram wind-up pose, recovery, death. Elite: trim.
- **Riot drone:** `riot-drone.glb` (13,477), rigid, pivot a little above centre; hovers and tilts at `DroneSpan` 4.0 of the sim radius. Clip gaps: fire tell, rotor spin, death.

## 4. Ranked gaps

| # | What | Why it matters | Route | Cost | Who |
| --- | --- | --- | --- | --- | --- |
| 1 | Walker ram wind-up: crouch, plow drop, leg dig, ground tell line, louder cue | QA-3: 254 of 428 ace damage, every L1 death; a fair death needs a read | Hand animation in `EnemyView.Tripo.cs` + `GroundTells` | 0 CU, S | tech-artist, juicer |
| 2 | Sniper lock tell under decks and off screen (edge mark, ring through decks) and the sheet fix (no pedestal) | QA-2: 52-damage bursts land unseen; kr0's fix mark is 2 days old | Code in `SniperView`/`HlHud`; one Gemini redraw | 13 CU, S | tech-artist; art-director |
| 3 | Bulwark bash tell: bigger plate pull-back, a red ground arc, shield-break flash | GDD says one mech holds it while the other flanks; the read is small | Hand animation in `BulwarkView` | 0 CU, S | tech-artist |
| 4 | Elite under Tripo: gold trim band, Netsight crown | GDD rule "gold trim" is not drawn when Tripo is on (default) | `_SkinTag`-style repaint of the hazard band in `EnemyView.Tripo` | 0 CU, S | tech-artist |
| 5 | Wave-3 boss reference sheet and lore entry | The one boss players meet at L3 has no canon look; `BossView` is an invention | Scenario sheet from the walker sheet + `BossView` capture; `lore/_proposed/enemy.juggernaut.md` | 26 CU, S | art-director, lore-writer |
| 6 | Garage NPCs as Dao, Dz33, Spooky J | kr0 asked for NPCs on 11-08; the canon sheets exist and the game shows block people | Ink cut-out billboards from the sheets (0 CU) or 3 Tripo meshes (720 CU) | 0 or 720 CU, S or M | art-director, implementer |
| 7 | ASSET-043, 14 part cards | Rack shows initials; the fitted part should read in the garage | Scenario, 14 Gemini cards | 182 CU, S | art-director |
| 8 | Enemy death clips (walker folds, drone spins down, sniper topples) and a mech dash pose | Every kill is the same shard burst; a Perfect kill deserves a read | Hand animation on existing parts | 0 CU, M | juicer, tech-artist |
| 9 | Primitives to meshes: Bulwark shield plate on the walker body (1 run), tick (1 run), sniper (4 parts) | Three enemy kinds break the "comic on paper" look next to the Tripo units | Gemini part refs + Tripo P2 | 250 / 250 / 1,000 CU, M | art-director, then tech-artist mount |
| 10 | GDD hazard props and the 3 paid refs (vending machine, sign post, pipe run) | 6 hazard kinds in the GDD, 1 built; refs already paid for | Tripo (3 x 220 now; 5 x 233 for hazards) or procedural first | 660 + 1,165 CU, M | art-director, implementer |

Not ranked: the Warden (wait for the slice 7 sim), the other crew frames (Q1), title key art, a pod mesh (one run when a week has slack).

## 5. Questions for kr0 (ready for `review/questions.json`)

```json
{ "id": "q-art-crew-frames", "kind": "question", "title": "Other crew frames in Hardlight",
  "ask": "Every pilot is a Breaker with a pilot-coloured skin. Should Tim-o, Runner, Tender and Longshot become playable frames in Hardlight (about 8 Tripo parts and 2,000 CU each, plus rig code), or stay skins for now?",
  "options": ["Skins only for now", "Tim-o next", "All four, later", "Other"],
  "links": ["art/audits/2026-11-08-art-gap-audit.md", "art/CANON.md", "unity/Assets/Hardlight/Runtime/TripoRig.cs"],
  "from": "art-director", "added": "2026-11-08", "status": "open" }
```
```json
{ "id": "q-art-boss-sheet", "kind": "question", "title": "Reference sheet for the wave-3 boss",
  "ask": "The Juggernaut boss has no sheet or lore entry; BossView invents a 16 m walker with a slam fist and chest core. Make a sheet from that (26 CU), or call it a scaled-up police walker and skip the sheet?",
  "options": ["Sheet it", "Scaled walker, no sheet", "Redesign first"],
  "links": ["art/audits/2026-11-08-art-gap-audit.md", "unity/Assets/Hardlight/Runtime/EnemyViews/BossView.cs", "art/characters/police-walker/reference.html"],
  "from": "art-director", "added": "2026-11-08", "status": "open" }
```
```json
{ "id": "q-art-garage-npcs", "kind": "question", "title": "Dao, Dz33 and Spooky J in the garage",
  "ask": "The garage crew are block figures. Put the three characters in as flat ink cut-outs from their canon sheets (0 CU), as Tripo meshes (3 runs, 720 CU), or keep the blocks?",
  "options": ["Ink cut-outs", "Tripo meshes", "Keep the blocks"],
  "links": ["art/audits/2026-11-08-art-gap-audit.md", "art/characters/dao-mandela/reference.html", "unity/Assets/Hardlight/Runtime/Garage/GarageCrew.cs"],
  "from": "art-director", "added": "2026-11-08", "status": "open" }
```
```json
{ "id": "q-art-enemy-meshes", "kind": "question", "title": "Which primitive enemies get meshes first",
  "ask": "Sniper, tick drone, Bulwark and the boss are primitives next to the Tripo walker and drone. Within one 2,000 CU week: Bulwark shield plus tick (about 500 CU), the sniper (about 1,000 CU), the paid-for props first (660 CU), or keep primitives and spend on tells?",
  "options": ["Bulwark and tick", "Sniper", "Props first", "Keep primitives"],
  "links": ["art/audits/2026-11-08-art-gap-audit.md", "art/spend.md", "art/hardlight/meshes/v3/README.md"],
  "from": "art-director", "added": "2026-11-08", "status": "open" }
```
