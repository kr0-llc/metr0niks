# Foundry industrial scale, slice C (blast furnace): capture set (2026-11-21)

Capture set for slice C (blast furnace (-230, 400), stoves x -248 z 440/460/480, 84 m chimney (-290, 355)), playtester. Stills only; no code touched. Same method as `../2026-11-21-foundry-heroes-b/README.md`.

## Build and settings

- Worktree `Metr0niks-fk-heroesc`, branch `claude/foundry-heroes-c`, code at `0480f9ce` (stamp in the gameplay shots: `2026-11-21.0480f9ce editor`). Protocol 33.
- Unity 6000.6.5f1 Editor (opened with `-hlnosave`), `Assets/Scenes/HardlightRaid.unity`, play mode, captured 1920x1080 with `capture game_view`, saved 1280x720 JPG q85. Audio muted (`EditorUtility.audioMasterMute`). Console: 0 errors at the end. One Editor, closed after (ps: none left for this worktree).
- `strike 4242`, then `clear; god on; freeze on; look kit on; look heroes on`. Night `look night 1; look rain on`; day `look night 0; look rain off`. `ScriptedInput` = an empty input aiming west.
- **Gameplay (`play-<x>-<z>-p<pitch>-*`)**: HUD on, `photo off`, `cam chase`, `HlGame.CameraIndex = 0`, `Chase.Yaw` 270 (west), `Chase.Pitch` 12 (rest) and 5. Mech `tp` to the point. Lens FOV 60, camera about 19 m east of the mech (e.g. (148.9, 12.45, 267) from (130, 260)).
- **Photo (`photo-*`, `heroes-ab-*`)**: `hud off; photo on`, `HlRunner.CameraFree = true`, pose on `HlRunner.Cam`, FOV 58, 4 s held before each capture. Poses (camera -> look-at, m): hero (-140,4,330) -> (-238,38,412); scale (44,7,474) -> (-230,24,436), mech at (1,476); orbit (330,230,60) -> (40,20,520); r2match (-125,70,392) -> (-245,30,418); corridor-edge (10,20,380) -> (-200,0,380); corridor-high (-10,70,240) -> (-120,0,420); topdown-west (-40,260,400) straight down (day only).
- `heroes-ab-*`: left half heroes on, right half heroes off, same pose and light.
- Grid is 600 x 480 m (x 0..600); the mech can't leave it (`tp -40 400` lands at x 1).

## A) Gameplay camera, facing west

Objective panel ("Plant the charges 0/3") bottom edge sits at about y 95 of 720. Nothing of slice C touches it from any point, at either pitch.

| Point | p12 (rest) | p5 (start) |
| --- | --- | --- |
| (130, 260) west road | **All three show**, right of centre: furnace frame and skip bridge, three stoves with goosenecks, chimney as a thin brown stack left of the frame. Tops about 20 px under the panel. Sits on the smelter's teal block roofline; read as distant kit, not a landmark | All three, lower, mid-frame band; same size read |
| (140, 305) north street west end | **All three show** in the gap left of the near red block, over the plate store roof; chimney clear | Furnace frame top and chimney only; **stoves blocked** by the near red block's roof eave |
| (144, 340) smelter yard east lane | Chimney only (thin, dead centre at the alley's end); **furnace and stoves blocked** by the near building on the right | Same: chimney only |
| (130, 400) west road north (my pick) | **All three show**, dead centre, best gameplay read: chimney left, frame with orange hearth, stoves right, the pipe between | All three, low in frame |

Day reads as well as night for shape; by day the haze greys the stoves' teal and the chimney is a pale orange line. From the street every part is small: the furnace frame is no taller on screen than the in-grid three-storey blocks, and the outskirts cards right of it (north-west) are bigger than the works from (130, 400).

## B) Photo mode

| File | Verdict |
| --- | --- |
| `photo-hero-*` | **Best shot.** Low angle from the south-east: chimney, the bustle ring pipe, frame with the zig-zag stair, skip bridge raking to the right. Reads as a blast furnace at once, night and day |
| `photo-scale-*` | Mech (8 m) at the grid's west edge, works about 240 m beyond: the furnace frame is about 6 mechs tall but reads only 1.5x the mech on screen; the outskirts cards right are much bigger. The street runs on into flat grey plane past the edge |
| `photo-orbit-*` | Slices A (stack, cooling tower), B (dome, hall) and C (far left) in one frame. C is the smallest and farthest of the three; at this pose it reads as a toy beside B's dome |
| `photo-r2match-*` | ASSET-090 r2 (draft) pose: chimney left, furnace centre, stoves right, matches the painting's layout |
| `photo-corridor-edge-*`, `photo-corridor-high-*`, `photo-topdown-west-day` | The corridor: see below |
| `heroes-ab-hero-*`, `-orbit-*`, `-corridor-*` | Heroes on/off. Off, outskirts cards fill the corridor and the works site (keep-out follows the toggle, as slice B) |

## Map edge and corridor

No gap and no slab edge: the grid's speckled ground stops on a straight line at x 0 and a **flat untextured plane** runs on to the works and the outskirts cards (`photo-scale`, `photo-corridor-edge`, `photo-topdown-west-day`). From the gameplay camera the edge hides behind the west road's buildings and the low wall, so it does not show in play. In photo mode the works stand alone on an empty 200 m field with a plinth slab: they read placed, not built into a site (no yards, rails, sheds or ore piles around them).

## Against r2 (ASSET-090, draft)

Shapes match: frame and deck, bustle ring, uptakes and downcomer, skip bridge, three domed stoves with goosenecks, the hot-blast main, banded chimney. Missing: **no fire, glow or smoke at night** (no tap-hole glow, no flame on the chimney or flare; the r2 is lit by molten iron); the shells are clean flat orange and teal with no rust, staining or panel seams; stoves are teal, not the r2's weathered blue-grey steel; the cast house is a bare grey plinth; no surrounding sheds, rail wagons or trucks.

## What reads huge

- `photo-hero` (low angle): the chimney and frame tower over the lens.
- The silhouette is unmistakable at every distance: frame, three goosenecked stoves, thin stack.

## What does not

1. From every street point the works are a small far band (240-360 m off); no shot from play reads them as giant.
2. The outskirts cards nearby (north-west of the corridor) out-scale the furnace on screen (`play-130-400`, `photo-scale`).
3. Night has no heat: without glow the works read as cold kit, against both r2 and the "blast furnace" name.

## Broken

- Nothing broken on the slice C meshes: no popping, z-fighting or outline gaps; ink lines hold at 100-400 m.
- A floating speckle cloud (fine dots) hangs over the corridor near x -100..-60 at about 10-30 m up (`heroes-ab-corridor-night`, both halves; `photo-r2match-night` centre). Likely a particle field (ash or rain) bounded oddly; worth a look.
- With heroes on, the night ground and fog around the works take a warm maroon tint; off, the same view is grey-blue (`heroes-ab-corridor-night`). Possibly intended glow fog; it reads as a colour shift, not heat.
- The mech faces the camera in photo poses despite the west aim (cosmetic, as slice B).
- `git status` clean after the session except this folder: `ProjectSettings.asset` (run in background) restored, `Assets/Temp` removed, no `Tex/street-*.jpg` re-encode happened.

## Fix pass (tech-artist, 2026-11-21): `fix-*`

Same Editor recipe (`-hlnosave`, audio muted, `strike 4242`, `clear; god on; freeze on; look kit on; look heroes on`, 1920x1080 saved 1280x720 q85, one Editor, closed after). Gameplay: HUD on, chase camera, yaw 270 (west), pitch 12. Photo: `hud off; photo on`, FOV 58: hero (-128,4,318) -> (-226,40,410); edge (-10,70,240) -> (-120,0,420); orbit as before.

| File | What changed |
| --- | --- |
| `fix-play-130-400-*` | The works lead the skyline at the road's end: the painted skyscrapers behind them drop to low roofs in the works' sector (`_HlSkyDip`), the near north-west cards stop at 24 m, the 4 m gas main crosses the street end at 22 m, fat stoves with lamps right of the head frame |
| `fix-play-130-260-*`, `fix-play-140-305-*` | Scrubber domes and the gas main over the smelter roofline, stoves and head frame against open sky |
| `fix-photo-hero-*` | Bigger furnace, 28 m head frame, the cast house with its lit monitor (HeatGlow), grime on the shell, the downcomer on two supports |
| `fix-edge-*` | No speckle cloud (the rain box now stays within 60 m of the lens); the ground before the works is the cool haze, not maroon (warm fog fades past the edge); low capped cards in the corridor instead of an empty field |
| `fix-orbit-*` | The works as a site: furnace, stoves, chimney, gas plant and main, bunkers, low sheds round them |

Still true: under the objective panel (K25) nothing past the edge rises more than about 10 degrees over the horizon from a street, so a near 3-storey block always stands taller on screen than the works; the works now win on width, skyline and lights, not height. Moving the panel or letting slice C break K25 is kr0's call.
