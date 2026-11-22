# Foundry floor, "before" set (2026-11-22)

The Foundry Belt ground as it is now, before the industrial floor slice (`design/plans/2026-11-22-foundry-industrial-floor.md`). The "after" set repeats these poses exactly.

## Build and settings

- Worktree `Metr0niks-fk-floor`, branch `claude/foundry-industrial-floor` at `f1e9624a` (main + kr0's industrial refs). No code change.
- Unity 6000.6.5f1 Editor, `Assets/Scenes/HardlightRaid.unity`, play mode, game view **1280 x 720**, `capture game_view`, saved as JPG (ffmpeg `-q:v 3`, about q85) at 1280 wide. Audio muted (`EditorUtility.audioMasterMute`), `Application.runInBackground` set at run time only (no ProjectSettings change). Console: 0 errors. One Editor, closed after (`unity close`; ps shows none for this worktree). `Assets/Temp` deleted.
- `strike 4242`, then `clear; god on; freeze on; look kit on; look heroes on; cam chase; photo off; hud on`. `HlRunner.ScriptedInput = new PilotInput()` (empty). The focus-loss pause opened once before the scripted input was set: `HlGame.Instance.SetPaused(false)`.
- Night: `look night 1; look rain on`. Day: `look night 0; look rain off`.
- Each shot: `tp X Z`, then `Chase.Yaw` = heading and `Chase.Pitch` = 12 (resting) or 35 (looking down), set again after 3 s; captured 2 s later. FOV 60, `ChaseCamera.Play*` lens.

## Poses

Grid metres (origin south-west, `DistrictProfile.Foundry`). Lens is the logged `Chase.Cam` position at pitch 12 / 35.

| # | Zone | tp X Z | Yaw | Lens p12 | Lens p35 |
| --- | --- | --- | --- | --- | --- |
| 1 | Main street (avenue, x 118-528, z 100-132) | 300 116 | 90 (east) | 281.42, 12.45, 109.00 | 284.44, 19.40, 109.00 |
| 2 | Works yard between halls (canyon street) | 200 210 | 0 (north) | 207.00, 12.45, 191.42 | 207.00, 19.40, 194.44 |
| 3 | Smelter yard apron, inside the gate | 146 345 | 270 (west) | 152.61, 9.90, 347.49 (pulled in by the wall) | 152.27, 12.89, 347.82 |
| 4 | Plant compound edge (east lane, north end) | 384 460 | 0 (north) | 391.00, 12.45, 441.42 | 391.00, 19.40, 444.44 |
| 5 | Quay / dock (stop 10 "dock", the Stop 8 quay) | 552 104 | 90 (east) | 533.42, 12.45, 97.00 | 536.44, 19.40, 97.00 |
| 6 | Convoy stop plaza (weigh-gate, stop 2) | 152 62 | 90 (east) | 133.42, 12.45, 55.00 | 136.44, 19.40, 55.00 |
| 7 | Rail crossing (TrainAt, the spur at x 350) | 350 66 | 0 (north) | 357.00, 12.45, 47.42 | 357.00, 19.40, 50.44 |

Files: `<n>-<zone>-p12-night.jpg`, `-p35-night.jpg`, `-p12-day.jpg`, `-p35-day.jpg` (28 shots).

## What the floor looks like

Everywhere the same thing: one flat slate-grey plane with scattered blue-grey **rhombus decal tiles** (about 3 to 6 m, random rotation), thin black **ink crack strokes**, and cream **dash marks** (lane paint) that read as scattered stripes, not lanes. No texture at the mech's feet, no joints, no slab or plate grid, no kerbs, no wear by zone. The scale is not legible: nothing on the ground says 8 m mech or 24 m street. Night rain adds ripple rings and dulls it further; day shows the flatness plainly.

| # | Notes |
| --- | --- |
| 1 Main street | The avenue is a wide grey field; the dashes splay in a fan instead of running as lane lines; small ochre debris boxes. No kerb or pavement between the street and the brick block left. At p35 the ground fills the frame and is the same noise to the horizon. |
| 2 Works yard | Between the red hall and the brown hall the floor is the same street plane; no yard concrete, no drains, no rails or trench. The halls' bases meet the ground with no plinth line or dirt. Lamp pools (night) are the only ground variation. |
| 3 Smelter apron | Lens pulled in by the yard wall (the mech fills the lower half). The apron is plain grey with a few cracks; no heat, slag, scorch or plate floor by a smelter. The pink torso line runs to the HUD at the top left. |
| 4 Plant edge | A clear open apron before the fence and the sawtooth hall; floor is the generic decal noise, no change at the compound edge (no fence footing, gravel or kerb). |
| 5 Quay / dock | The dock pad is a flat **beige slab** with a cream border, untextured, very bright by day; the water beyond is a flat saturated blue band with a hard edge, no quay wall, bollards or edge lip. The strongest "reads wrong" in the set. |
| 6 Stop plaza | The weigh-gate plaza is indistinguishable from the street: same plane, same dashes, no plaza paving or bay marking; the scale house and gantry stand on nothing. |
| 7 Rail crossing | The spur is almost invisible: two faint dark lines (the `Ink.Rail` paint) along x 347/352; no sleepers, ballast, raised rail or crossing plates. Debris and walker wrecks sit on the same plane. |

**Reads wrong overall:** the floor is a uniform street noise with no zone identity, no joints or scale cues, flat paint for rails and the dock, and dashes that do not form lanes.
