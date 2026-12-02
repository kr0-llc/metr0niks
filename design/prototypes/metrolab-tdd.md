# Metro Lab technical design

Archived to `unity/Archive/MetroLab/` on 2026-12-02 (outside Assets, not imported, kept in git); the `METR0NIKS_LABS` switch and the legacy define script are gone.

Updated Nov 7, 2026 · architect, for kr0 · The technical design of Metro Lab: the code as it is, and what the plans on `BOARD.md` change. Spec (what it does, keys, knobs): `design/prototypes/metrolab.md`. City rules: `design/city-planning.md`. Slice 2 is built and verified (2026-11-07, review round 2 no must-fix; swap timings in section 11, tests on `BOARD.md`); Slice 3 commits 1 and 2 (Showcase Street, colour roles) are built and verified 2026-11-07, kit layer and cuts not built; lines marked *(Slice 3)* or *(Slice 4)* are planned.

## 1 Purpose and relation

| Item | Fact |
| --- | --- |
| Purpose | Load and show whole levels: Hardlight's, the FrameMech sandbox, the procedural city, later Showcase Street. Hardlight's sim is built but never stepped. No combat, no netplay, no saves |
| General TDD | `design/tdd.md` holds the project-wide rules; this file adds what is Metro Lab's |
| GDD | Not a build of the GDD's rules. Nothing is exported to Hardlight (kr0, 2026-11-07) |
| Decisions | TDD-D27 put Metro Lab under Legacy; TDD-D32 (Accepted) takes it out; TDD-D33 (Accepted) lets one assembly reference Hardlight |
| Root | `unity/Archive/MetroLab/`; moved out of `Legacy/` in Slice 1 |

## 2 Assemblies

| asmdef | Covers | References | Notes |
| --- | --- | --- | --- |
| `Metr0niks.MetroLab.Gen` | `Gen/`, including `Gen/Base/` | none | `noEngineReferences`; namespaces `Metr0niks.MetroLab`, `Metr0niks.MetroLab.GenBase` |
| `Metr0niks.MetroLab.Rendering` | `Rendering/` | URP Core and Universal runtime | Own ink shaders and pass |
| `Metr0niks.MetroLab.Runtime` | `Runtime/` | `.Gen`, `.Rendering`, Input System, URP | Views, streaming, panels |
| `Metr0niks.MetroLab.Levels` (Slice 2, built) | `Levels/` | `Metr0niks.MetroLab.Gen`, `.Rendering`, `.Runtime`, and from Hardlight `Hardlight.Runtime`, `.Sim`, `.Gen`, `.Net`, `.Ink`, `Metr0niks.Core`, UnityEngine.UI (named in `HlHud`'s API), Input System, URP | Picker, host, levels. The only runtime assembly that may name Hardlight (TDD-D33). `Levels/Editor/` (`.Levels.Editor`, Editor only) holds the sandbox bake. Its PlayMode tests (`Tests/PlayMode/Levels/`, `.Levels.PlayTests`) may reference Hardlight too, to look inside the runner |
| `Metr0niks.MetroLab.Tests` | `Tests/` | `.Gen`, `.Rendering`, `.Runtime`, `.Levels` (its asmdef; no Hardlight type is used), test runner, nunit | EditMode, Editor only |
| `Metr0niks.MetroLab.PlayTests` | `Tests/PlayMode/` | `.Gen`, `.Rendering`, `.Runtime`, `.Levels`, test runner, nunit | The scene starts (the city first) |
| `Metr0niks.MetroLab.Levels.PlayTests` | `Tests/PlayMode/Levels/` | `.Gen`, `.Levels`, `.Runtime`, Hardlight and Core (as `.Levels`), test runner, nunit | Level loads, holds, swaps, leaks |

Names stay, so nothing serialized moves. Every assembly has the define constraint `METR0NIKS_LABS` (TDD-D34, 2026-11-16; before that, none had one); the test assemblies also have `UNITY_INCLUDE_TESTS`. the labs define switch (removed) turns it on. All have `autoReferenced: false`. None references Legacy, and nothing outside `MetroLab/` references them. Apart from `.Levels` and its PlayMode tests `.Levels.PlayTests` (which look inside Hardlight's runner), none references Core or Hardlight; `.Levels.Editor` references only `.Levels`.

## 3 The move

| What | How | Why |
| --- | --- | --- |
| `Legacy/MetroLab/` and its `.meta` | `git mv` to `Assets/MetroLab/` | GUIDs survive, so the scene's script references hold |
| `Legacy/Scenes/MetroLab.unity` and `.meta` | `git mv` to `MetroLab/Scenes/` | The scene lives with the lab |
| `Legacy/CityLab/Gen`: `CityGen`, `GreedyMesher`, `Palette`, `Rng`, `VoxelGrid` | Copied to `Gen/Base/` with no `.meta` (new GUIDs), namespace `Metr0niks.MetroLab.GenBase` | `MetroDistricts` calls `CityGen.Generate`, so all five are needed |
| `Legacy/RaidLab/Gen`: `Ink`, `RaidGen` | Same. **From Legacy, never from `Hardlight/Gen`**: Hardlight's `RaidGen` builds 400 x 336 m and would move the raid-site golden | `MetroDistricts` calls `RaidGen.Generate` and reads `RaidGen.L` |
| `Legacy/InkPoc/InkRender/InkVolume.asset` | Copied to `Rendering/` (new GUID), scene line `InkVolume` repointed | InkPoc keeps its own. The profile holds only URP overrides |
| `InkPoc.Render` reference | Dropped | No Metro Lab `.cs` uses it; only comments name it |

**Why one namespace is not enough.** `Gen/Base` cannot sit in `Metr0niks.MetroLab`: `RaidGen.cs` declares `Mark` and `MarkKind`, and so does `MetroPlan.cs`. A child namespace with `using` keeps today's lookup, where the enclosing namespace wins. It is not called `Base`, because `MetroBuildings.Base` and `Lot.Base` already use that word. `MetroStreetLights.cs:119` names `Metr0niks.RaidLab.Ink` in full and needs its own edit.

**Not a Hardlight cost.** `Metr0niks - Latest Game` is the only scene in Build Settings and `HardlightBuild` strips at Medium. The rendering pass is enqueued from script, so no shared renderer asset names Metro Lab. Shaders are found by name and no built scene uses them. Rules for this are in section 10. Voxel2 and the pack showcases already compile this way.

## 4 Plan pipeline and determinism

| Topic | Fact |
| --- | --- |
| Plan | `MetroPlan.Generate(MetroSettings)`: areas, highways, rail, sites, district sites, arterials, locals, streets, ramps, stations, metro, zones, trams, lots, types, ramps, roof caps, detail, networks, rail detail, draw, open props, nav, buckets |
| Chunks | `MetroChunks.Chunk(plan, cx, cz, vm)` cuts any 64 m chunk from the plan on a worker `Task`; `MetroMesh.Build` meshes it; the main thread uploads |
| Determinism | Integer maths; each system has its own `Rng`; same settings, same `PlanHash`. Same-build guarantee; nothing goes over a network |
| Palette | `MetroInk`: `Ink` 1 to 26 unchanged, then GovRed 27, Sodium 28, `CorpAccent` 29 *(Slice 3)*: every corporate accent uses that one entry, set to the proposed Magenta `#e23dd0` in one line, so kr0's answer changes one line. New colours are appended, so no box changes. `Ink.PadPaint` is `#ff4f9a` as well as `NeonPink`: a colour-role check must treat both as brand pink |
| Knobs | `MetroSettings`: a struct of integers with `[Knob]` ranges; `Clamped()` forces them into range |

## 5 Rendering

`MetroLabRunner.SetupLook` makes one material per ink colour. `MetroInkLook` pushes globals each frame and enqueues `MetroInkOutlinePass` from `beginCameraRendering`. `InkVolume` gives bloom on the neon. `MetroStreetLights` and `MetroOverlays` are added at start. No shadows from the moon; haze is drawn from depth.

**Window colour roles (tech-artist, 2026-11-07).** On a plan with `Gallery` (Showcase Street only) `MetroStreetLights` builds a point-filtered mask, one texel per 8 m cell (`WindowRoles`): r where brand pink and cyan windows may show (Slum, Market and Undercity lots, and the boxes of the Bazaar and Chop Shop rows), g under Glass or WinCyan boxes at El deck height (the Junction hall, the terminal arch, platform canopies). It sets `_MWinMask`, `_MWinMaskSize` and `_MWinGate`; `MetroLab/InkLit` loads the texel 1 m inside each window face. Outside r the pink subset stays warm and the cyan subset turns cool office white; under g the glass is a pale lit wash and the WinCyan band is lit transit cyan. Gate 0 (the procedural city, or `MetroStreetLights.ColourRoles` off for an A/B) draws the old windows, so the city's look and goldens are unchanged. Cost: one texel load per window pixel, no pass, no variant. Test: `MetroWindowColourTests` renders InkLit window walls on the megablock, HQ and hospital lots and counts brand-pink and cyan hue pixels (zero), with a slum wall and the gate off as the controls that do show pink.

## 6 Levels *(Slice 2, built 2026-11-07)*

**A shared interface, not additive scenes.** `IMetroLevel` (`Levels/IMetroLevel.cs`): name, `Build(Transform root)`, bounds, shots, `Ground(Ray, out Vector3)`, marks, `Panel()`. Additive loading was the other way, and it fails all three levels:

| Level | Why additive fails |
| --- | --- |
| Hardlight | `Metr0niks - Latest Game.unity` is one object, `HlRunner`, whose `Awake` boots the whole game: title, garage, HUD, its own main camera. Silencing that from outside is the same work as the interface, done worse |
| FrameMech | `FrameMechPrototype.unity` holds `FmPilot`, `FmCamera`, `FmHud` and six target mechs that are prefab instances from the gitignored pack. It is not in Build Settings either, so it needs an Editor-only load call |
| City | Not a scene: it is built in code |

| Piece | File | Fact |
| --- | --- | --- |
| Host | `Levels/MetroLevelHost.cs` | The scene's object. Loads Hardlight's level on Play. A swap destroys the level root, waits one frame (so `HlRunner.OnDestroy` and camera teardown finish), then builds. Each level owns its camera setup and sets all of `RenderSettings`. Owns the picker, fly camera hookup, marker, overlays |
| Hardlight | `Levels/HardlightLevel.cs` | Makes `HlRunner` on an inactive object, sets `LoopMode` false, `SkipTitle` true, activates. This is `LabSceneSetup`'s setup. Then `Raid.WavesOn` false, `Enemies` and `Queue` cleared, `Paused` and `CameraFree` true (as `DistrictBigPlayTests`), `Hud` hidden, cursor unlocked (`StartRaid` locks it). `MetroCamera` is added to `runner.Cam`; the raid's ambience beds and cues are muted (`AudioListener.volume` 0 while the level is up, restored on a swap). **No seed key:** `HlRunner.Restart` always builds `Raid` with `districtSeed` `HlTune.Seed` (4) and the runner's `Seed` only feeds the raid's RNG, so Hardlight's district is one fixed layout; a different district needs a Hardlight change (found while building; the plan had `[` `]` R here). `HardlightLevel.Restart()` is `Restart()` plus the same flags again, since it unpauses. All public members: no Hardlight change |
| Sandbox | `Levels/FrameSandboxLevel.cs`, `Levels/FrameSandbox.prefab` | Instantiates the prefab, sets its own `RenderSettings`. No reference to the FrameMech assembly. Materials `FmFloor`, `FmBlock` and `FmGrid.png` are committed and the cubes are built-in meshes |
| Bake | `Levels/Editor/FrameSandboxBake.cs` | Menu `Metr0niks/MetroLab/Bake Frame Sandbox`. Opens the scene in edit mode, where no `Awake` runs and missing pack prefabs are harmless. Copies `Range` (16 boxes), `Crate 1` to `8` with `FmTarget` removed, and the `Sun`. The prefab is committed, so the pack is never needed |
| City | `Levels/CityLevel.cs` | Holds `MetroSettings` and seed, activates `MetroLabRunner`, which keeps its streaming, F3, overlays and look. The runner's created objects (`chunks`, `skyline`, volume) parent under the level root, so teardown is one destroy. Its `BuildMech` marker stands down for the host's |
| Marker | `Levels/LevelMarker.cs` | Today's proxy at x 0.8125 (6.5 m), URP Lit materials, independent of any level's look, with a pink (`#ff4f9a`) belt and shin band and an unlit pink ground ring. The host drops it (`DropMarker`: the camera ray's ground hit, or the ground 40 m ahead when it looks at the sky), it never follows the camera, `MarkerOn` carries it through swaps (placed again at LevelReady) and `HideMarker` clears it. The height test measures mesh renderers only |
| Overlays | `Levels/LevelOverlays.cs` | Bounds and labelled marks for Hardlight and the sandbox; the city keeps `MetroOverlays` |

**How the dependency works.** `.Levels` references Hardlight; Hardlight references nothing of ours, so `tests/hardlight/layering-check.mjs` passes unchanged. `HlRunner`'s public API names `Hardlight.Net` and Core types, so those references are needed even though the level does not use them. The city stays free of Hardlight, so its goldens cannot be moved by a Hardlight change.

**Found while building and in review round 1.**
- **Dev console.** `HlDev` hooks run at scene load, so Hardlight's backquote console works in this level, and its `restart` and `level N` call `HlRunner.Restart`, which unpauses and builds a new raid with waves on. The level holds against it: `Held` (which `Restart` leaves alone) stops the sim and the devices, and `HardlightLevel.Frame()`, called by the host every frame, re-holds and re-reads the marks when the raid, `Paused`, `CameraFree`, `Held`, `WavesOn` or the HUD changed. Test: `Runner.Restart()` from outside, ten frames, tick 0.
- **Hardlight's own dev keys stay live (open for kr0, not changed):** F8 (`HlFeel`, writes the Reduced effects PlayerPref), F11 (`HlLook`, flips the static `InkV2`, which outlives Play with domain reload off), F1 (`ActorViews`, flips the static `TripoKit`), F9 (Autopilot, harmless while paused). None clashes with the host's keys. The ambience mute (`AudioListener.volume` 0) is global and also open for kr0.
- **Assets.** Destroying a root frees GameObjects, not runtime meshes, materials or volume profiles. The host runs `Resources.UnloadUnusedAssets` after each destroy; `MetroLabRunner` and `MetroOverlays` free their own in `OnDestroy`; the sandbox destroys its two material copies. Test: counts after a warm-up equal the counts after a round trip through every level.
- **One mesher.** `MetroMesh.Build` (GreedyMesher) shares static scratch arrays, so `MetroLabRunner`'s worker task is static: a city made right after another was destroyed waits for the old worker.
- **A failed build** (a null prefab, a Hardlight change that breaks the wrapper) tears the level down and destroys its root at once and puts the scene camera back; the next level loads normally.
- **Picker polish (game-feel report).** A centred loading card is drawn while a swap runs; the host counts rendered frames (`CardFrames`, in OnGUI Repaint) and waits for one, or six frames headless, before `Build` (`CardFramesAtBuild`). A failed build shows "Failed to load X: see the Console". Each level names its shots 1 to 5 in `IMetroLevel.Keys`, shown in the footer. The Hardlight overview is (L/2, 170, 0), camera only.
- **Landing shot.** Hardlight's linear fog runs 160 to 680 m, so the opening overview started 250 m up and 70 m south of the district (capture `art/metro-lab/slice2-landing.png`) and is now (L/2, 170, 0) after the game-feel report.

## 7 Showcase Street *(Slice 3)*

A `ShowcaseLevel : IMetroLevel` (`Levels/ShowcaseLevel.cs`), hand-laid, Stage 1 only, last in the picker. It runs a `MetroLabRunner` with a plan-source field set to `MetroShowcase.Build` (null keeps the city's `MetroPlan.Generate`) and the runner's F3 panel off. `HasSeed` is false, so the host leaves `[` `]` R alone and the level reads `[` `]`, J, L, V in `Frame()`. Shots: 1 eye shot, 2 hero shot, 3 overview, 4 and 5 the street's ends. Rows ship with no kit cards first; the kit layer draws nothing for a code with no atlas rect.

| Piece | File | Fact |
| --- | --- | --- |
| Manifest | `Gen/Showcase/ShowcaseManifest.cs` | Engine-free table, one row per slot of `design/city-planning.md` sections 4 and 8: row, name, status, side, x range, layer (Ground or Deck), depth, height, stage, spec id, canon files or "no art", palette, kit codes |
| Plan | `Gen/Showcase/MetroShowcase.cs` | Fills the same plan fields the generator fills (`Lots` with `Use`, `Sites`, `Kiosks`, `Spires`, `Net`, `Kind`) and then calls the same `Draw`, `BuildNav` and `BuildBuckets`. Chunks, skyline, ink and overlays need no change |
| Plan entry | `MetroPlan` | A blank-plan factory, internal to Gen, that skips `Clamped()`: the plot is 1024 m wide and the knob floor is 1280. The spike's 1024 m plot uses the same entry |
| Coordinates | Manifest | Metres from the axis. The axis sits on a cell centre, plan z 508, so section 8's ±4, ±20, ±36 fall on the 8 m grid |
| New builders | `Gen/Showcase/MetroShowcase.cs` | Night Bazaar, Chop Shop, Uplink Crown, run-out, tunnel portal and the slum fields (`SlumField`, which does not use `SlumBlock`) live in `MetroShowcase`, not `MetroBuildings`: it keeps the city's file small. The other rows reuse `Factory`, `Power`, `Data`, `Base`, `Hospital`, `Hq`, `Shop`, `Squares` and the rail code. South-side builders (Base, Hospital, Power, the shops) are mirrored in z so their fronts face the street |
| Views | `Levels/ShowcaseLevel.cs`, `Gen/Showcase/ShowcaseWalk.cs` | Stops, jump list, labels; `MetroCamera` gains a walking flag over the pure `ShowcaseWalk.Step`, eye 5.8 m, 8 m/s |

**Built (commits 1 and 2, 2026-11-07).**

| Piece | Fact |
| --- | --- |
| Ownership | `MetroShowcase.Own(row, build)` records the index range of the boxes and discs each row adds (`ShowcaseInfo.Owners`). Tests check every box of a row sits in its slots (grown by the 8 m apron) and nowhere else, and classify each emissive box by owner for the colour roles. The terminal's deck and canopy, and the Junction hall's, come from the network passes and are not owned |
| `ShowcaseInfo` | `MetroPlan.Gallery` (null on a generated city): owners, stops, line ends, plinths, `Solid`, `Tags(lot)`, `Hash`. Not in `PlanHash`. Its non-null value is also the switch for the colour roles |
| Seams in the city's code | `MetroPlan.Blank` and `YMax`; `Site.TowerR` and `Site.SpireTop` (0 keeps the city's draw); `MetroBuildings.Silhouette` (the per-cell roofs, moved out of `Shape`) and `SpireAt` (out of the spire loop); `Factory`, `Power`, `Data`, `Base`, `Hospital`, `Hq`, `Shop` and `Squares` made internal. A builder that draws its front toward -z is mirrored in z for the south side (`MirrorZ`) |
| Walk | `ShowcaseWalk.Step` over the plan's nav nodes; `MetroCamera.WalkStep` is the delegate that puts the fly camera on foot |
| Shots | `ShowcaseLevel.EyeAt`, `HeroAt` lift a start point in 8 m steps until it is clear of lots, boxes and discs (a block across the street) |
| Voxel size | Chunks are 2 m voxels, and a voxel's centre is on an odd metre on every axis. A box or disc with no odd metre inside it draws nothing, so a 1 m element can vanish. Every Showcase box and disc covers a voxel centre: `EveryBox_AndDisc_CoversAtLeastOneVoxelCentre_AtVm2` fails otherwise (decks' 1 m top plates are skipped: the body under them draws the surface). Where the city's own builder draws a 1 m part (the hospital ring, the base's cradle lights and bay lights, the data strip), the Showcase draws it 2 m behind the `Gallery` flag |
| Tests | `MetroShowcaseTests` (60 EditMode), `ShowcasePlayTests` (9 PlayMode, real key events), the manifest check in the Metro Lab layering check (removed 2026-12-02). Golden: plan, Showcase hash and chunk 8,8 at vm 2, recorded with the colour roles |

**Fix pass (2026-11-07), from the city-planner and game-feel reviews of the build.**

| Piece | Fact |
| --- | --- |
| Line ends (H1) | No run-out on the Showcase (`city-planning.md` section 2, section 8). Both Cross line ends are tunnel portals, 72 m wide, 64 m deep and 64 m tall with the 16 x 16 m opening and a solid block under the deck: south at plan z 0 to 64, north at 960 to 1024, each the end face of a block. `eN` is `EndKind.Tunnel`; the pylons at x 826 and 850 are gone; Cross line pillars inside the tunnels are removed. `LineEnds_AreLegal_AndBuilt` measures the built wall, lintel and block of each end |
| Backdrop (H3) | `MetroShowcase.Backdrop`: low-detail ordinary lots (`ShowcaseInfo.Backdrop` holds their ids), 40 to 56 m on 16 m gaps, in bands from 52 m north and 116 m south of the axis to 64 m short of each plot edge, either side of the Cross line's 816 to 864 corridor, wherever 16 m clear of every slot, site, street and reserved cell. Heights by zone, at most 128 and 48 inside the base's 64 m ring. Outside the manifest check (`Lots_AndSites_StandOnlyInASlot` skips them) |
| Landmarks (M1, M2, M3, M5, M6) | Crown: 44 m base, legs 8, 6, 4 m, three cyan rings 4 x 4 m on spokes, 4 m Ochre beacons, ten mid-size bowls on the faces, one giant 24 m bowl tilted 40 degrees toward the street (`Bowl`: 2 m cubes on a tilted parabola), five guy cables to anchors 112 m north, second manifest slot for the fan. Spire: 8 x 8 m shaft, head of 13 red 4 m lights on a 24 m platform, two banners on the west face. Junction: glazed walls with a cyan lit band, openings for the Line 1 deck and the Cross line, a transit sign on each face. HQ: 24 m podium, 48 x 64 m blade, top 28 percent slanting in 14 m steps toward the street, two continuous cyan rings. Market: `Stalls` (awning cloth, stalls on 2 m stumps); `MetroChunks` skips the window grid on `Use.Market` behind `Gallery` |
| Far skyline (GF-7) | Beyond the live radius (320 m) a chunk is its skyline, which drew only solid and neon boxes, so the Crown's dishes, beacons and cables and every high ring vanished. `MetroMesh.Skyline` now draws, behind `Gallery`, every box from 64 m up and high rings as a chain of squares. Plus the hero camera: for a row over 400 m it stands .45 x its height back |
| Shots (GF-1, GF-2) | `Gen/Showcase/ShowcaseShots.cs`: eye shot for a low row 48 m out; for a row over 96 m from the near lane 1.2 x its height back down the street (at most 400 m), aimed at mid-height; the Junction hall (row 8) is an along-street stop, its stand the first 8 m step west with no pillar in a 28 degree cone ahead. `Stop.EyeDX` slides a low row's eye shot along the street until no pillar stands between it and the row. V faces +x |
| Labels, list, outline, marker (GF-3 to GF-6) | `ShowcaseLevel.LabelFade`: current stop always, others within 200 m, fading from 100 m, none behind a lot or solid box (`ShowcaseInfo.Occluded`), refreshed four times a second; `ListWidth` sizes the jump list by its longest row; `LevelMarker.BuildOutline` is a 6.5 m line mech at every stop, turned to its eye shot; `MetroLevelHost` re-drops the marker after the level's first `Frame` |
| Tests | `MetroShowcaseTests` 91 EditMode (golden re-recorded: plan, Showcase hash; chunk 8,8 unchanged), `ShowcasePlayTests` 14 PlayMode. The city's 17 goldens are untouched |

`MetroLabRunner.Shot` assumes `Avenue`, `Plaza` and `Interchange` exist; stage 1 has none, so the Showcase uses stop shots instead. Overlays that read those fields need the same guard.

The manifest is written by hand. the Metro Lab layering check (removed 2026-12-02) ties it to the doc: it parses section 4's table and fails on any row, spec id or canon file missing from the manifest or from disk.

### Prop and decal layer

| Piece | Fact |
| --- | --- |
| Data | `Gen/Kit/KitPlacement.cs` *(built, 2026-11-08)*: `KitCut`, `KitCatalog` (rects by code), `KitPlacement` (row, code, cut id, centre x, bottom y, plane z, size, facing along z) and `KitPlan.Build(plan, catalog)`: engine-free and deterministic, for the Showcase only (null `Gallery` gives none), kept out of `PlanHash` and `ShowcaseHash`, so no golden moved. It walks the plan's lots and boxes for a flat street-facing wall; a code with no rect draws nothing |
| Cuts | ASSET-042 r2, canon in `art/levels/megacity/canon/kit/` (cut list `art/levels/megacity/cuts/kit-cuts.json`, cutter `cut_drafts.py`; no `cut_kit.py` was needed). `unity/Archive/MetroLab/Art/Kit/kit-atlas.png` (4096 x 2048) and `kit-atlas.json` (pixel rect, UV with v up, `size_m`, `words`) are copies. Shop signs E and U have `words` false; State posters, ads, billboards and tags may have words (kr0, 2026-11-08). `Levels/Editor/KitAtlasImport.cs` sets the import (clamp, mipmaps, bilinear) and dilates the colour under alpha below 128 so a cut edge shows no cream halo |
| Draw | `Runtime/MetroKitLayer.cs` *(built)*: one mesh of quads (64 cards, 128 triangles; not per chunk, no instancing, the count does not need it) under the runner, added only when `Plan.Gallery` is set; the atlas is loaded by `AssetDatabase` in the Editor. `Rendering/Shaders/MetroInkCard.shader` is an alpha-cut card (cut 0.5, no tint, a little moon light) that writes depth and normals, so the Sobel outline sees it |
| Meshes | Six shapes built in code at start |

## 8 District spike *(Slice 4)*

On the procedural city level, as a preset in its F3. `Gen/Spike/` holds a separate entry that fills a blank plan; `MetroPlan.Generate` is not touched. Risk to check first: `Lot` is a rectangle, and lots at 18 or 27 degrees are not. `LotId` and `Roof` are per cell, and `MetroChunks` reads the cell, so a lot can be a cell mask with its rectangle as a bounding box. Anything that reads `X0..Z1` as the true shape (`Shape`, `Capped`, the skyline) needs a look. Streets at an angle are stairs on 8 m cells; the 24 m clear check measures across the line, not along the cells.

## 9 Retiring the Legacy preset (follow-up, not in Slice 1)

Accepted by the architect, as `design/city-planning.md` section 6 left open. The byte-identical rule costs 22 `Legacy` or `Mech` branches in `MetroPlan`, `MetroBuildings` and `MetroSettings`, and every golden hangs on that preset today (17 hash literals, and `MetroPlan.Generate(int)` is the Legacy plan).

**Slice 1 keeps it**, because those goldens are the proof the move changed nothing. **The follow-up**, its own small slice, runs after Slice 1 is verified and before the spike's verdict changes Gen: record new goldens on Default, repoint `Generate(int)`, drop the branches and the preset, each step its own commit. It is a Metro Lab rule, not a TDD rule, so it needs no decision row.

## 10 Testing

| Topic | Fact |
| --- | --- |
| Tests | `Tests/`: `MetroGenTests`, `MetroNetworkTests`, `MetroScaleTests`, `MetroSettingsTests`, `MetroZoneTests`, `MetroInkLookTests`; 119 `[Test]` and `[TestCase]` lines. The last verify counted 532 cases (2026-11-02); Slice 1 records the real count before the move |
| Goldens | Plan and chunk hashes in `MetroGenTests` and `MetroSettingsTests`. Slice 1 changes none |
| Starts | EditMode opens the scene: runner present, `InkVolume` set, no missing scripts. PlayMode enters the scene: plan built, live chunks above 0, no error logged |
| Repo check | the Metro Lab layering check (removed 2026-12-02) in `npm test`: only the `METR0NIKS_LABS` define constraint (plus `UNITY_INCLUDE_TESTS` on tests), references only `Metr0niks.MetroLab.*` and Unity, no `CityLab`, `RaidLab` or `InkPoc` in any `.cs`, no scene GUID that resolves under `Legacy/`, no `Resources` folder, no `RuntimeInitializeOnLoadMethod` or `AlwaysLinkAssembly`, scene not in Build Settings, Gen free of `UnityEngine` |
| Levels *(Slice 2)* | Hardlight level's grid equals `RaidGen.Generate(HlTune.Seed)` on two builds (the district is fixed, see section 6); the sandbox prefab matches the scene's transforms and holds no pack GUID (this checkout has no pack, which proves it); swaps leave one camera, one listener, no strays. PlayMode: Play lands in Hardlight's level at tick 0. `MetroLabStartPlayTests` picks the city first, since it no longer loads by default. The repo check allows Hardlight references on `.Levels` only and fails on a prefab GUID missing from disk. Verify: no diff under `Assets/Hardlight` or `Assets/FrameMech` |
| Run | `unity command test run --mode EditMode --filter Metr0niks.MetroLab`; turn the labs on first (the labs define switch (removed)) |
| Not covered | Real keys and mouse; how the walk feels; whether a silhouette reads (a person and `city-planner` on captures) |

## 11 Performance and size

| Item | Budget or fact |
| --- | --- |
| Plan | At most 1000 ms at the largest size |
| Frame | 60 fps at 1080p, at most 1.5 M triangles. Last verify 236 to 329 fps at 1080p (2026-11-02) |
| Level swap *(Slice 2)* | About 3 s, measured per level. Verified 2026-11-07 (Enter to ready, Editor; re-measured after the picker polish: 0.08 to 0.22 s into the sandbox or city, 2.79 to 2.80 s into Hardlight's level, with 2 to 3 rendered loading-card frames before every build): into the sandbox 0.08 to 0.09 s, into the city 0.18 to 0.23 s (chunks then stream), into Hardlight's level 2.74 to 2.77 s, all in 3 to 4 frames: Hardlight's build is one frame of about 2.6 s, a freeze, after one "Loading" frame |
| Showcase Street *(Slice 3)* | Swap under 1 s, 60 fps at 1080p. Verified 2026-11-07 in the Editor at 1920 x 1080, vSync off: into the street 0.09 to 0.11 s (3 to 4 frames) from every level; hero shot 574 fps (1.74 ms), overview 553 fps (1.81 ms), walking 476 fps (2.10 ms) with 93 to 97 live chunks; plan 4.5 ms |
| Kit *(Slice 3)* | Must keep that budget; instanced, near the camera only |
| Hardlight build | Verified 2026-11-07 (Slice 1): Metro Lab's three runtime DLLs (`Metr0niks.MetroLab.Gen`, `.Rendering`, `.Runtime`, about 185 KB) survive Medium stripping and ship in Hardlight builds, like the other prototypes' (Assembly-CSharp, CircuitForms, FrameMech, ProtofactorMech, Voxel2, Hardlight.Lab). Waived for Slice 1 as the project norm; no Metro Lab asset is packed. Stripping every prototype assembly from Hardlight builds is one follow-up for all of them (for example a `UNITY_EDITOR` define constraint or a build-time define), listed on `BOARD.md` under "Next for the crew". The `includePlatforms: ["Editor"]` fallback is not adopted |

## 12 Technical risks

| Risk | State |
| --- | --- |
| Copied code drifts from Legacy | Intended: Metro Lab owns its copy, as Hardlight owns its own |
| A Hardlight change breaks `.Levels` *(Slice 2)* | The level leans on public `HlRunner` members and on the flags tests already use. A broken compile shows at once; a changed start order shows in the PlayMode test |
| The sandbox prefab drifts from the scene *(Slice 2)* | The EditMode comparison fails; run the bake again |
| Default compile grows | About 5,500 lines plus the seven base files; measure in Slice 1 |
| Metro Lab breaks with no one watching | It is gated behind `METR0NIKS_LABS` (TDD-D34), so with the define off its failure blocks no one; with it on, the crew fixes it the same day |
| Canon sheets are flat, cream-paper JPGs with words on them | Cuts need hand rectangles; the review shows them to kr0 before they are used widely |
| Warning UAC1001 at `MetroLabRunner.cs:26` | Now seen in the default project. Harmless; not fixed in Slice 1 because it could drop the scene's saved settings |
