# Undercity look S8: State and surveillance (branch uclook-s8)

Dressing only (kr0, question 2): nothing here detects, blocks, collides, hashes or reads a sim stream. FLAT look, the day default of this branch (S3's night is not in it). Same cameras as the tour; the harness is temporary and not committed.

## What changed
- **Podium fortress**: 8 splayed plinth legs along the podium west wall (`st-leg`, red slot flush on the wall, 1.5 m into the street) and 2 command masses on legs over bare slab (`st-fortress`, at (537, 21, 64) and (537, 21, 300)). Placed only where the grid says the wall is plain and the slab footprint is bare, clear of the extraction disc, hospital, station, vault.
- **Annex**: the 2 band-3 vault buildings are skinned in gunmetal panels, red slots, pilasters and a cornice 5 cm off the voxel faces (door and poster field left bare). The Krew pink and cyan windows no longer show on them.
- **Cameras: 30 masts** = 12 at street crossings, 8 along the overpass deck, 10 on megablock roofs. Each head sweeps +-38 deg (9 to 16 s) with a pale warm-white cone (never changes colour, no lens red, no lock-on). Heads and cones are switched off beyond 240 m.
- **10 drone docks** on megablock roofs, **12 State screens** on megablock faces (10 x 16 m, eye pictogram plus a State board line).
- New view files only: `UndercityState.cs` (plan), `UndercityState.View.cs` (build, sweep, boot), `UcStateRefs.cs`, editor `UcStateRefsBuilder.cs`. No hook in a file I do not own: `UndercityStateBoot` attaches by itself.

## Numbers
- New meshes (Blender, `art/hardlight/kit/kitbash/blender/state/build_state.py`, deterministic): st-leg 1,280 tris 88 KB; st-fortress 4,512 tris 312 KB; st-mast 324 tris 23 KB; st-camhead 380 tris 31 KB; st-dock 1,680 tris 119 KB; st-screen 758 tris 58 KB. **Total 8,934 tris, 632 KB of GLB**; in a build only the 6 meshes (Resources/Undercity/UcStateRefs.asset, own asset, HlMeshRefs untouched). No texture.
- Layer: 7 merged draws (lit and glow per 128 m column), plus per camera head 2 draws and 1 cone, only within 240 m. 70,662 triangles in total, frustum culled by region.
- Measured in the Editor game view (noisy, includes the editor), State off to on: 22 401 to 702 draws (718k to 911k tris); 23 514 to 529 (623k to 883k); D7 3,273 to 3,328 (864k to 1,057k); D7b 2,000 to 2,016 (567k to 849k); C2 8,965 to 9,059 (1.97M to 2.10M). Draws grow 15 to 94 except at 22 (a camera mast with head and cone in frame beside the annex; shadow passes count too).
- Camera count by site: crossings 12, overpass 8, roofs 10 (the plan test pins 24 to 36).

## Requests for files I do not own
- **S5 / HlInkLit.shader** (lines ~323 and ~358): the neon window colours pink and cyan apply to every facade kind. Kit lots and other civic buildings still show them; for `_FacadeKind` 4 (State annex) the window palette should be sodium or white. My skin hides them on the 2 vault annexes only.
- **UndercityKitView.Colour**: kit lots of the civic band with State shapes still carry the kit's pink and cyan window vertex colours; map them to sodium and white there.
- **S3 / LookProfile**: add `look ucstate on|off` (feeds `UndercityState.Enabled`, rebuild through `UndercityStateView.Sync`). Until then `UndercityState.Enabled` is a plain static.
- **HlDressing.Build** may call `UndercityStateView.Sync(district, transform)` later instead of the boot poll (every 0.5 s, builds on district change). Optional.
- After landing: run Hardlight > Build > Rebuild State Refs if the GLBs change (the asset is committed).

## Placeholders
- State screen text: 4 English lines from the existing State board words in `SignWords` (UNITY IS MANDATORY, THE STATE LOVES YOU, SAFETY IS EVERYONE'S DUTY, MANY FACES). No Chinese (the font has no simplified glyphs). Lore-writer text later: replace `UndercityState.StateWords`.
- The eye pictogram on the screens is ASSET-100's State eye, geometry.

## Left
- Night: cones, red slots and dock lights are emissive and constant; no night schedule yet. Rain not checked.
- Fortress masses read as plain gunmetal blocks at 4.5k tris each; S5's cel pass may want them calmer.
- Podium towers (Megacorp kind) are deliberately not clad.
- Draft status: ASSET-104 spec (review), sheet `art/drafts/ASSET-104/r1/state-sheet.jpg`. Pushed on the branch, not on the Review Desk, never canon.
- INDEX.md rows for the lead: `art/specs/ASSET-104-undercity-state-kit.md`; `art/hardlight/kit/kitbash/blender/state/build_state.py`; `art/hardlight/playtest/undercity-look-s8/notes.md`.

## Captures
22, 23, D7, D7b, C2 (tour cameras), D9 camera mast with cone, E1 fortress, E2 State screen, E3 drone dock; `plan.txt` has the full placement list.

## Round 3 (lead review): what the frames show
- **Deck**: the Undercity's podium deck is now State concrete (`6a7080`), a view-only colour override of the Podium ink material in `DistrictView.Kit.cs` (`FoundryDiscTone`, the Undercity branch). No map, voxel, Gen or hash change. Lane lines kept; a thin red rim strip runs along the west edge.
- **Fortress**: masses are megablock scale now (70 m wide, 64 m tall, 48 m deep, legs 25 m apart) in a run along the west edge. Only 3 whole footprints are bare slab ((545, 41), (579, 113), (545, 461)); the rest of the edge has podium buildings, the plaza and the stair. So the run has gaps; a wall needs those buildings moved (map) or masses that sit on them. 2 big flat red-and-white banners (12 x 7 m x 2) sit on every other mass's slum-facing front.
- **Lit signs**: State screens are 6 (street-facing megablock faces) plus 2 banners = 8 emissive State graphics, none of them HlDressing lit signs (separate meshes). If the 146 cap counts them: 8.
- **Night** (D9, E1, C2 at `look night on` with rain): masses read as dark violet-grey concrete with thin red leg slots against the sky, the banner reads strongly; the red slots stay thin lines.
- **Cone**: at 0.05 vertex alpha both day and night frames still showed a pale wedge (it looks wide because the camera stands 9 m from the lens). Lowered to 0.025 (x6 at night, at most 0.15) and NOT re-shot: verify in D9.
- Not done: the annex red stripe (S1's trim) and the plaza overlay (none).

## Round 4
- Podium building inks (Glass, Stone, Cream, Indigo, Slate, awnings, Magenta, neon and window inks) take State civic colours through `UndercityState.PodiumRole`, painted by `DistrictView.Kit.cs` on the Podium band only (view only). Still pastel: the hospital and cream striped tower walls and the neon window pink and cyan (shader `_FacadeKind` windows, S5), and buildings drawn by HlDressing or kit meshes.
- Fortress masses have large panel divisions, thin red slots and narrow lit window slits (emissive, steady, 2,722 triangles per mass). Seen in C2, E1, D7b by day and night.
- Cone at alpha 0.025: a thin faint beam by day (D9) and night (N-D9); no sheet.
- HardlightUndercityStateTests: 15/15 in the Editor and PASS under `npm run utest` (one shard, 40 s).
