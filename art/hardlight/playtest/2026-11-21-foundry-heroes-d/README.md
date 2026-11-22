# Foundry industrial scale: grow pass and slice D's water (2026-11-21)

Tech-artist capture set for the grow pass under the relaxed K25 (kr0: "the industrial part must look and feel HUGE") and the slice D items owed (the water, the bay's card halo). Stills only, taken by the tech-artist in one Editor.

## Build and settings

- Worktree `Metr0niks-fk-heroesd`, branch `claude/foundry-heroes-d`, grow pass uncommitted on `dc3186ab` when shot (the build stamp reads `dc3186ab`). Protocol 33. View only.
- Unity 6000.6.5f1 Editor opened with `-hlnosave`, `Assets/Scenes/HardlightRaid.unity`, play mode, `capture game_view` at 1920 x 1080, saved 1280 x 720 JPG q85. Audio muted (`EditorUtility.audioMasterMute`), run in background on for the session and restored after. Console: 0 errors. One Editor, closed after (`unity close`, ps shows none for this worktree). `Assets/Temp` deleted; no `ProjectSettings/` or `Tex/street-*.jpg` change.
- `strike 4242`, then `clear; god on; freeze on; look kit on; look heroes on; cam chase; photo off; hud on`. Night `look night 1; look rain on`; day `look night 0; look rain off`.
- **Gameplay (`play-*`)**: HUD on, photo off, chase camera at rest (`Chase.Pitch` 12, FOV 60), mech `tp` to the point, `ScriptedInput` aiming along the heading, `Chase.Yaw` the heading. The lens read (391.0, 12.45, 286.42) from (384, 305) heading north: the test model's `ChaseCamera.Play*` lens exactly. At (260, 305) `tp` lands the mech on the plate store's 14 m roof (lens y 26.45).
- **Photo (`photo-orbit-*`)**: `hud off; photo on`, `HlRunner.CameraFree`, camera (300, 280, -380) looking at (300, 20, 420), FOV 70, so slices A-D and the water stand in one frame.
- Headings: `north` 0, `west` 270, `east` 90; `turned` is a part's named heading from the relaxed-rule test (`NamedHeadings`): the dome from (384, 305) 29.4, the pair from (260, 305) 18, the furnace from (130, 400) 297 (-63).

## What changed (code, see `BOARD.md` note)

Plant pair 104/96 to **132/122 m**; the compound (dome, hall, switchyard, fence) drawn **1.25x** (dome crown 87.5, hall 57.5 m) 16 m nearer; the works drawn **1.3x** (head frame 91, stoves 65, chimney 109 m); the **water** (x 600-640, z -120 to 480) in the district's water ink, no card in it; east harbour cards capped at 24 m (`BayHaloCap`), ring 2 north at 80; the painted sky skyline dips behind the plant (north) and the bay (east-south-east) as it did behind the works.

## Gameplay camera, night and day

| Shot | What shows | Panel | Reads huge? |
| --- | --- | --- | --- |
| `play-140-305-north` | Near brick block left, the in-play cooling towers right, the dome over their shoulder (right third) with its green panels; the pair is behind the brick block (known, slice B open item a) | Dome beside the panel; nothing behind it | Dome: big, but the in-play towers 100 m off stand taller on screen. Pair: not seen |
| `play-260-305-north` | From the plate store roof: the in-play cooling towers frame the view, slice A's stack ghosted at centre behind the uplink mast, the dome's crown just over the right tower | Slice A's stack runs behind the panel (unchanged, pinned); dome clear | No: the near towers dominate |
| `play-260-305-turned` (18) | Dome crown over the near right tower, the sawtooth hall beside it | Beside | Dome reads as the next rung up; the near towers still bigger |
| `play-384-305-north` | Dome dead ahead at the end of the east lane, green panels, the sawtooth hall right of it, no painted towers over it (sky dip) | **Dome's top behind the panel** (57 px, logged by the test: the trade the relaxed rule accepts) | The dome reads as a large building at the lane's end; the near blue hall (right) is still bigger on screen |
| `play-384-305-turned` (29.4) | Dome whole in the left third, beside the panel; hall teeth and red in-grid pillars at centre | Beside | **Best plant read**: the dome is the tallest thing left of centre by day and night |
| `play-416-305-north` | Dome behind the red pillars, hall right of it | Dome top behind the panel | Partly; the pillars cut it |
| `play-130-260-west` | The works at the street's end: stoves with goosenecks, head frame, the gas main crossing at 28 m, over the in-grid blocks | Clear (the scrubbers stay under it since they were lowered) | No: 300-450 m off, the 3-storey blocks either side stand taller |
| `play-130-400-west` | Head frame, stoves and gas main over the long low shed at the road's end | Clear | No: small far band |
| `play-130-400-turned` (297) | The works upper left, beside the panel; the near brick wall dominates | Beside | No |
| `play-stop8-east` | Across the water (the dark strip at the horizon) low 24 m harbour sheds, and at right the bay, whole, its door framing the half-built machine with its red chest lamps; no painted towers over the harbour | Bay beside the panel | **Yes**: the bay is the one tall thing across the water; by day the machine's silhouette reads through the door |

Day reads as well as night for shape; by day the bay and the dome's band read clearer, by night the green panels, the chest lamps and the stoves' heat carry them.

## Photo mode

| Shot | What shows |
| --- | --- |
| `photo-orbit-night`, `photo-orbit-day` | All four sites from the south, high: the works left (head frame, stoves), slice A's stack and tower and the plant's dome centre back, the bay right on its quay, and the water as a dark blue channel along the whole east edge from past the quay's south end to the grid's north-east corner. The south ring cards in front are near the lens, so they look big here |

## Verdict

- **Huge, now:** the bay from Stop 8 (the cleanest read in the set); the dome turned beside the panel from the north street.
- **Bigger, not yet huge:** the dome straight ahead (its top sits behind the panel); the pair (hidden by the brick block from (140, 305) and by the in-play towers from (260, 305), as before).
- **Still small:** the works from the west road. At 300-450 m a 109 m chimney subtends less than a 3-storey block 60 m off. The gas main's 40 m rule fixes how near the works can come; the options are in the BOARD note (a more compact gas plant so the works move about 40 m nearer, the camera look-up beat in `design/proposals.md`, or the in-play smelter skin).
- **Broken:** nothing new. The bay reads blue-grey at night under the grade (slice D's look, not this pass).
</content>
</invoke>
<invoke name="Bash">
<parameter name="command">cat /tmp/claude-1000/-home-kr0-Developer-Metr0niks--claude-worktrees-angry-banach-c90151/0665c1f4-2aa2-40b3-a16b-eac72e02c87b/tasks/bpj0alrlv.output