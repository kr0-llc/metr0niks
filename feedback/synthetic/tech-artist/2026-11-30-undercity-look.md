# Undercity look and feel, FLAT kept: review and Flat Kit comparison method (2026-11-30)

Tech-artist, review mode (read-only on code). For kr0's 2026-11-30 ask: "Look through Hardlight Undercity and improve the look and feel" (lighting, props, readability), FLAT (`LookProfile.ShaderLook.Flat`, the default) stays the production look, and "show me the effect of the Flat Kit toon shader from my Unity assets" as side-by-side captures, never on main defaults.

Sim hash (`git diff -- unity/Assets/Hardlight/Sim unity/Assets/Core | sha1sum`): `da39a3ee5e6b4b0d3255bfef95601890afd80709` at the start and at the end (no code touched).

**What I looked at.** No new captures: no Editor was opened for this review. The latest captures on main:
- `art/hardlight/playtest/2026-11-29-liberation-interact/zone-ring-wave4.png` (the newest Undercity frame, night, chase camera).
- `art/hardlight/playtest/undercity-play-2026-11-25/01-dropin.jpg`, `02-wave1-kite.jpg`, `07-boss-fight.jpg` and `31-street-230-258.jpg`.
- `art/hardlight/playtest/undercity-look-s10/sheet-stations-1.jpg` and `notes.md`.

Code read: `Runtime/Dressing/Undercity/{UndercityDressing,UndercityPlan.Street,UndercityKitView,UndercityGround,UndercityGround.View,UndercityFloor}.cs`, `Runtime/Feel/HlNightPools.cs`, `Shaders/{HlInkLit.shader,HlNeon.shader,HlInk.hlsl}`, `Runtime/Dressing/LookProfile.cs`.

Canon used: the ink pillar "huge city, readable fight: each unit still reads by silhouette and one colour block" and the palette rules in `art/style/hardlight-ink.md`. Under FLAT that pillar is the one that matters: the paper and hatch layers are off by design. ASSET-102 (the kitbash import) is canon for the Undercity's flat/cel buildings.

Paths below are under `unity/Assets/Hardlight/` unless they start at the repo root.

## Layer table (FLAT, night, chase camera)

| Layer | What canon and kr0 want | What the game shows | Verdict |
| --- | --- | --- | --- |
| Line | Silhouette heavier than seams; actors read first | The actor JFA line was halved on 2026-11-29 (mech 4.5 px, enemy 2.5 px). Mechs still read by line by day. At night the dark mech line sinks into dark asphalt (01, zone-ring) | Weak at night |
| Tone | Two flat bands per surface | FLAT two steps hold on the kit and the props. Podium paint is dimmed to 0.5 at night, so its white lines vanish (S10 notes) | OK, podium weak |
| Texture | None under FLAT (by choice) | Halftone stipple only in the see-through cone | OK |
| Colour | Red is the State's only; pink and cyan are the crew's; sodium for street light | Red ground blots near the drop point (01) read as State or hazard in a safe street. Cyan is crowded by the Liberation zone ring and holograms, which another thread owns | Mixed |
| Light | Neon is the only saturated light; it lights the fight | Warm string-light bulbs make a grid of orange dots over the whole play frame (zone-ring). Near-lens windows blow out (31) | Top problem |
| Props and readability | Lanes, cover, enemies and interactables read at a glance | Overhead strings hide the lane. Cover and clutter look the same. Lit panes float inside the see-through cone (02) | Weak |

## Ranked findings (view only, one implementer pass each, no Sim/)

Each change goes behind a `LookProfile` value so kr0 can A/B it with a `look` console word. None changes collision, the map or a raid hash. GPU cost: **unmeasured** for all items (no Editor run). The estimates assume 1080p, and nothing adds a pass or a shader variant.

1. **Thin the overhead string lights over fight lanes.** *(Biggest gain, near-zero cost.)*
   - Canon: neon and lamps frame the fight and never cover it.
   - Game: in `zone-ring-wave4.png` the bulb strings cross the whole frame every few metres, between the lens and the mech. Drones and the lane edge are lost behind them.
   - Cause: `Runtime/Dressing/Undercity/UndercityPlan.Street.cs` around lines 240-247. Lanes 12 to 18 m wide get a wire every 3 m (`spacing ... lane ? 3`) and every one is kept (`lane ? 100u`). About a quarter of them are lights. Bulbs glow at `StringGain = 1.7` (`UndercityDressing.cs:744`), above the bloom threshold.
   - Change:
     - New `LookProfile.UcLaneWires` (default on = the new look). With it on, the lane spacing goes from 3 to 7 and the lane keep rate from 100 to 60.
     - Keep the market (`inMk`) as it is: the market is meant to be dense.
     - Lane bulbs use `StringGain * 0.7`. Only the market and plaza sails keep 1.7.
     - EditMode test: count wires per 100 m of a lane for one seed, before and after.
   - Cost: fewer vertices, about 0 ms.
   - Risk: lanes lose some of the "closed sky" from S7 round 5. The flag brings it back.

2. **Make the crew mech read at night: a soft ground pool under each crew mech.**
   - Canon: the unit reads by silhouette and one colour block.
   - Game: in `01-dropin.jpg` and `zone-ring-wave4.png` the gunmetal mech on night asphalt reads only by its pink trim. In 07 the red Juggernaut reads better than the player.
   - Change:
     - A new `Runtime/Feel/HlCrewPool.cs`: one additive `Hardlight/NeonHalo` quad under each crew mech, cold white `#cfd8ff` at about 0.18, radius 5 m, night only (`HlDayNight` blend). It works like `HlNightPools` (one mesh, no light, no shadow).
     - One mount line in `HlLook`.
     - Flag `LookProfile.CrewPool`.
     - Optional, as a **change request to the Hardlight lead** (I do not edit their file): `_SkinRim` > 0 at night in `TripoRig.cs:711`.
   - Cost: 1 draw per mech, under 0.05 ms.
   - Risk: it must not look like a selection ring. Keep a soft falloff with no edge, and never use pink or cyan for it.

3. **Stop near-lens window glare and the floating panes in the see-through cone.**
   - Game: `31-street-230-258.jpg` shows big white window slabs over the bloom close to the lens. In `02-wave1-kite.jpg` a block in front of the mech keeps its lit panes while the wall around them is cut.
   - Cause:
     - `Shaders/HlInkLit.shader:231` skips the see-through clip wherever `kitWin` is lit (S5: "the fade is a hole in a wall, not in a light").
     - The kit window emission does not fall off near the camera.
     - The 31 glare is *probably* kit or facade windows. Confirm with `look` toggles before building.
   - Change:
     - In the `InkKitWindows` call (`Ink/Shaders/InkNoise.hlsl`, which already takes the camera distance), scale emission by `lerp(0.35, 1, smoothstep(12, 30, dist))`.
     - In `HlInkLit.shader:231`, let the clip take lit panes when the fragment is above the mech's chest (`ws.y > _HlFocus.y`).
     - A float `_KitNearDim` set from `UndercityKitView.cs:575`. 0 gives today's look.
   - Cost: about 2 ALU, no variant.
   - Risk: this reverses an S5 choice. It needs kr0's eye on the before and after.

4. **Light the State plaza and the boss approach.**
   - Game: S10's own honest read: at night "the white lines almost vanish ... the slab is readable, not lit". In the boss fight the walk bands to the Uplink terminal are the only lane guide on an open slab.
   - Change: in `Runtime/Dressing/Undercity/UndercityGround.View.cs:96`, the night scale `Mathf.Lerp(1f, 0.5f, level)` becomes 0.72 for the red bands. The white edge lines and chevrons move to their own material with no night scaling, at about 0.8 of the day value. S10 suggested this itself: raise the paint scale rather than the pools.
   - Cost: +1 material and +1 draw on the podium.
   - Risk: white lines that are too bright read as UI. Keep them under the bloom threshold.

5. **Keep State red off the safe start.**
   - Game: `01-dropin.jpg` (insertion street, x 14) has saturated red blots on the ground round the drop. Red is the State's colour (canon), and here it reads as a hazard or an enemy in a street with no State presence.
   - Cause: not confirmed. It is not the S10 red wash: that runs along z 205 and z 262, and the drop is at z 418. It is probably a red sign's puddle or pool (`Runtime/Feel/HlNightPools.cs` `Policy` and `OwnStreak`), or red-tinted puddles from `UndercityDressing`. First step: toggle the layers with `look` words at station 01 and name the source.
   - Change: in that source, desaturate red ground light to sodium or grey-violet when x < 120 (the slum bands). Pin it with an EditMode test on the colour mapping.
   - Cost: 0.
   - Risk: low.

6. **Cover reads as cover; clutter steps back.**
   - Game: from the chase camera, props that stop a mech (barriers, kegs, kerb plinths in the voxel grid) have the same value and line as non-colliding litter. kr0's playtests asked "what blocks me" (S2 collision truth).
   - Change: in `Runtime/Dressing/HlDressing.Props.cs` and `Runtime/Dressing/StreetProps.cs`:
     - Props with a solid voxel under their footprint (the S1 float lint's grid test) get their up-facing faces lifted one value step (`HlDressing.Shift(c, +0.12)`).
     - Non-colliding litter and decals drop toward the asphalt value (`-0.08`).
     - A pure function `CoverTone(bool solid, Color c)` with an EditMode test.
     - Flag `LookProfile.CoverTone`.
   - Cost: 0 draws (vertex colour only).
   - Risk: it is only as true as S2's collision bake. Props over a voxel gap would lie.

**Change requests to other owners (on `BOARD.md`, not edited here):**
- The Hardlight lead: the night `_SkinRim` from item 2 (`TripoRig.cs`).
- The Hardlight lead: a red lens gain at night for drones and walkers (`EnemyView.Lens.cs`). Small State units are hard to find at night in `zone-ring-wave4.png`.
- The Liberation thread: its cyan zone ring and holograms take most of the cyan on screen in that frame. Cyan is a crew colour, so that is their call.

## FLAT vs Flat Kit comparison: method

**Where.** A scratch worktree, never a utest pool folder: `utest` runs `rsync -a --delete` over `Assets` (`tools/utest/lib/io.mjs:172`), which would wipe the import. `unity/Assets/FlatKit/` is already in `.gitignore`. Nothing from the package is ever committed, and the branch is never pushed.

**Script (new, Explicit, compiles without Flat Kit).** `Tests/PlayMode/UndercityToonCapture.cs`, modelled on `Tests/PlayMode/UndercityLandmarkCapture.cs`. Reuse its boot (`NewCampaign`, `ShowGarage`, `DropIn`, waves off, `Paused`, `CameraFree`, `timeScale 0`), its 1600x900 4xMSAA RenderTexture `cam.Render()` and its JPG writer. Env: `UCTOON_OUT` and `UCTOON_NIGHT`.

1. **Views.** `ChaseCamera` pose: 21 m back, 17 m up, FOV 52. Mech positions come from `art/hardlight/playtest/undercity-tour-2026-11-23/tour-facts.md`:

   | View | Mech at | Notes |
   | --- | --- | --- |
   | `drop-point` | (14, 1, 418) | station 01 |
   | `market-lane` | (140, 1, 205) | station 05 |
   | `state-plaza` | (600, 21, 150) | station 25 |
   | `boss-arena` | (650, 21, 262) | camera looking at the terminal (672, 20, 262) |
   | `night-street` | (210, 1, 258) | station 14, always with `LookProfile.SetNight(NightMode.On)` |

   The first four are shot by day, and by night too when `UCTOON_NIGHT=1`.
2. **Shoot FLAT.** `LookProfile.SetShader(ShaderLook.Flat)`, then shoot every view as `<view>-flat[-night].jpg`, and log `UnityStats` draws and triangles.
3. **Swap.**
   - Find the shader with `Shader.Find("FlatKit/Stylized Surface")`. If it is missing, `Assert.Ignore`.
   - For every `Renderer` in the scene, replace each opaque material (`renderQueue < 2450`, shader `Hardlight/InkLit` or URP Lit or Simple Lit) with a **new** `Material(toon)` copy, cached per source material, and assign it to `sharedMaterials`. Never set `m.shader` on an asset: `KB_Lit` and friends are assets, and a change made in play mode would save.
   - Carry over `_BaseMap` and `_BaseColor`, and apply SailOut's recipe (`SailOut/Editor/SoMaterials.cs` `Toon`: single cel band, `_ColorDim` night violet, `_SelfShadingSize 0.5`, `_ShadowEdgeSize 0.05`, `_Flatness 0.6`). Copy the 8 lines: the `SailOut.Editor` asmdef cannot be referenced.
   - **Vertex colour is the catch.** The kit (`_UseVertexColor 1`) and every `HlDressing` mesh carry their colour per vertex. After import, grep the Stylized Surface shader for a vertex-colour toggle and enable it. If there is none, set `_BaseColor` to the mesh's mean vertex colour through a `MaterialPropertyBlock` and say so in `notes.md`.
   - Leave emissive and transparent materials alone (`_EMISSION` on, `_EmissionFromVertex 1`, `HlNeon`, `NeonHalo`, `HlNetsight`, `HlZoneField`, particles, UI), so the night lights stay. The ink outline passes stay as they are.
4. **Shoot again** as `<view>-flatkit[-night].jpg`, then build one side-by-side sheet per view with `python3` and PIL. Restore by leaving play mode: the copies die with it.

**Commands (run from the repo root):**

```
git worktree add ~/Developer/Metr0niks-flatkit -b ta/flatkit-compare origin/main
cp -a ~/Developer/Metr0niks-run-6/unity/Library ~/Developer/Metr0niks-flatkit/unity/   # a spare pool folder; check it is not busy first
npm run editor:slot -- --project ~/Developer/Metr0niks-flatkit/unity
U=~/Unity/Hub/Editor/6000.6.5f1/Editor/Unity; P=~/Developer/Metr0niks-flatkit/unity
$U -batchmode -quit -projectPath $P -importPackage "$HOME/.local/share/unity3d/Asset Store-5.x/Dustyroom/Shaders/Flat Kit Toon Shading and Water.unitypackage"
$U -batchmode -quit -projectPath $P -importPackage "$P/Assets/FlatKit/[Render Pipeline] Universal (URP).unitypackage"
DISPLAY=:1 UCTOON_OUT=$PWD/art/hardlight/playtest/2026-11-30-district1/flat-vs-toon UCTOON_NIGHT=1 \
  $U -batchmode -projectPath $P -runTests -testPlatform PlayMode -testFilter Hardlight.Tests.UndercityToonCapture -hlnosave -noaudio -testResults /tmp/uctoon.xml
```

- No `-nographics`: the camera has to render, on Vulkan, as the 2026-11-23 tour did.
- Then run `git worktree remove` on the scratch worktree. Only the JPGs and `notes.md` are committed (`art/hardlight/playtest/2026-11-30-district1/flat-vs-toon/`). Each JPG must be under 400 KB, with draws per view noted.
- The script may land on main as an Explicit harness: it never runs in utest, and it changes no default.

## Open questions for kr0

- Item 3 reverses S5's "never stipple a lit pane": yes or no after seeing its before and after?
- Should the comparison also show Flat Kit on actors (mechs and enemies), or only on the world? The method swaps every opaque InkLit material. Actor-only and world-only are a one-line filter on the render layer (bits 8 and 9).

## Build note (tech-artist build, 2026-11-30, branch `d1-uclook`)

Built items 1, 2, 4, 5 and 6 behind `LookProfile` switches that default on, and item 3 behind one that defaults off. Everything is view only. Spec lines are in `design/prototypes/hardlight.md` (dev console) and `hardlight-tdd.md` (District 1 Undercity look pass).

| Item | Switch | What changed | Files |
| --- | --- | --- | --- |
| 1 | `look uclanewires` | Fight lanes (12 to 18 m) and the round 8 fight streets (24 to 40 m) get a wire every 7 cells (was 3 and 5) and keep 60 in 100 (was 100 and 92). Their bulbs glow at 0.7 x `StringGain`. The market keeps its dense strings. | `UndercityPlan.Street.cs`, `UndercityDressing.cs` |
| 2 | `look crewpool` | New `HlCrewPool`: one soft additive cold-white disc (`#cfd8ff` x 0.22, 5 m) under each living crew mech, at Undercity night only. It is a fan with uv at the middle, so the see-through cone never cuts it and it has no edge. | `Runtime/Feel/HlCrewPool.cs`, `HlLook.cs` (mount and blend) |
| 3 | `look ucwindim` (OFF) | Global `_HlKitNearDim`. Lit kit panes dim to 0.35 within 12 m of the lens and reach full at 30 m. Panes above the mech's chest no longer keep their wall from the see-through cone. | `HlInkLit.shader`, `HlInk.hlsl`, `HlLook.cs` |
| 4 | `look ucpodium` | The podium's white paint is split onto its own material. At night red bands keep 0.72 and white keeps 0.8 (both were 0.5). | `UndercityGround.View.cs` |
| 5 | `look ucsafered` | West of x 120, red ground light from signs turns sodium at the same value. This covers the wet-street lobes and the sign puddles. The S10 red wash toward the hologram is the State's route guide and keeps its red. | `UcSafeStreet.cs` (new), `HlNightPools.cs`, `UndercityDressing.cs` |
| 6 | `look covertone` | Undercity only. `CoverTone.Of`: a procedural street prop over a solid voxel 1 to 3 cells above its floor lifts its up faces by +0.12 value. Every other street prop and the ground crates and cones step down by -0.08. | `CoverTone.cs` (new), `StreetProps.cs`, `UndercityDressing.cs` |

**What the captures show** (`art/hardlight/playtest/2026-11-30-district1/`):
- Item 4 is the clearest win. The podium's white lines and chevrons now read at night, and the terminal's hazard ring reads as a ring.
- Item 2 is subtle: a cool lift on the asphalt round the mech's feet.
- Item 1: the overhead wires within 60 m of the mech go from 25 to 15 at the drop point (lights 7 to 1), 80 to 66 at the market lane, 45 to 34 at the night street and 26 to 23 at the slum lane (harness log, same seed). The market's own strings stay.
- Item 5: the old drop-street red blots (2026-11-25 capture) do not show on today's map at the insertion (9, 1, 418). Most of the red on the ground in the market is the S10 wash, which stays.
- Item 6: the street props step back. On today's map I found no procedural street prop standing over a blocking voxel, so the lift branch is tested in EditMode only.
- Item 3: no visible change in the `win-off`/`win-on` frames. The big pale slabs near the lens in the night-street frame do not change. They are not kit panes. My guess is the Undercity sign lightboxes (blank lit fields) or shop mouths. See the change request below.

**Change requests (other owners; not edited here):**
- Hardlight lead, `TripoRig.cs:711`: `_SkinRim` above 0 at night on crew mechs (item 2's rim half).
- Hardlight lead, `EnemyView.Lens.cs`: a red lens gain at night for drones and walkers.
- `DistrictView` owner: lift the up faces of low street voxels that block a mech (planters, barriers, kerb plinths), the voxel half of item 6. Most real cover is voxel, which this build does not touch.
- Undercity dressing (next look pass): find the big near-lens light slabs in `night-street` (station 14 pose) with `look` toggles, and dim them near the lens as item 3 does for kit panes.

GPU cost: unmeasured (batch captures only). There is no new pass and no new variant. Draws: +1 for the crew pool and +1 per podium cell that has white paint.
