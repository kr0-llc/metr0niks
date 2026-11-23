# Foundry industrial scale, slice A: capture set (2026-11-21)

Capture set for the "Foundry industrial scale plan" (BOARD.md, item 3), playtester. Stills only; no code touched.

## Build and settings

- Worktree `Metr0niks-fk-huge`, branch `claude/foundry-industrial-huge`. Code at `5209a80e` (slice A implementer commit); HEAD was `7e5e8ece` when the shots were taken (two doc commits on top, no code change). Protocol 32.
- Unity 6000.6.5f1 Editor, `Assets/Scenes/HardlightRaid.unity`, play mode, game view 1920x1080, saved 1280x720 JPG q85. Audio muted.
- `strike 4242` (shot 4: `convoy 4242`), then `clear; god on; freeze on; hud off; photo on; look kit on; look heroes on; look night 1; look rain on`. Day: `look night 0; look rain off`.
- Free camera: `HlRunner.CameraFree = true`, pose set on `HlRunner.Cam` (FOV 58 unless noted), about 4 s (well over 40 frames) held before each capture. `ScriptedInput` set to an empty input aiming north so focus loss never pauses. The mech is placed with `tp`.
- Console log: `[kit] foundry heroes: 4608 triangles (tower 2284, stack 1134, pipe run 1190), 2 submeshes`.
- Frame stats, shot 1 pose (Editor, all passes): heroes on 270,042 tris, 760 draws, 48 SetPass; off 260,826 tris, 756 draws, 48 SetPass. Heroes cost **+4 draws, +9.2k tris** (inside the plan's 6-draw budget).

## Shots (camera position -> look-at, metres, x east, z north)

| File | Plan shot | Camera | Notes |
| --- | --- | --- | --- |
| `s1-street-{night,day}` | 1 and 2 | (258, 7, 326) -> (268, 55, 600) | North street at the plate store, mech at (272, 352) as the 8 m cue |
| `heroes-ab.jpg`, `heroes-ab-day.jpg` | A/B at 1 | same | Left heroes on, right off |
| `s3-scale-{night,day}` | 3 | (262, 4, 438) -> (270, 62, 600) | Mech at the cooling-zone fence (270, 462) facing north, tower and pipe run over it |
| `s4-convoy-{night,day}` | 4 | (231, 3, 298) -> (300, 30, 362), FOV 64 | Truck at stop 5 (260, 305), placed by eval on `Raid.Truck`; see "Broken" 3 |
| `s5-run-{night,day}` | 5 | (34, 9, 52) -> (150, 50, 560) | Insertion pad looking north, mech on the pad |
| `heroes-ab-run.jpg` | A/B at 5 | same, mech away | Left on, right off |
| `s6-jet-{night,day}` | 6 | (165, 32, 405) -> (118, 48, 545) | Jet apex over the smelter yard, north-west at the stack and pipe run |
| `s7-orbit-{night,day}` | 7 | (300, 175, -80) -> (280, 20, 430) | High orbit from the south |
| `r2-match-{night,day}`, `r2-compare.jpg` | r2 pose | (206, 3, 538) -> (292, 62, 610) | Low at the tower's south-west foot, as ASSET-089 r2 (draft, not canon) |
| `r2-pipe-{night,day}` | extra | (222, 3, 505) -> (290, 58, 600) | Under the pipe trestles and filter box, tower behind |

## What reads huge

- **Scale shot (s3)**: the tower over the mech at the fence works. The 14 m deck, trestles, filter box and the two risers and ladder give the 140 m shell a ladder of sizes; night best.
- **Jet apex (s6)**: the hero stack with its Ochre bands and the pipe bridge on blue trestles reads as a big works; the bands give it a height scale.
- **Orbit (s7)**: tower and stack are the two tallest things and sit on the north axis; the size order (works towers < stack < hero tower) reads from the air.
- Night is stronger than day in every pose: the sodium lamps on the box, the lip and the stack top pick the shapes out of the sky.

## What does not read huge

1. **From the run (s5, `heroes-ab-run.jpg`) the heroes barely show.** At 500-560 m the stack is a thin stick and the tower a pale smudge, no taller than the outskirts cards; on/off look almost the same. Plan item 5 wants them to lead the skyline here.
2. **From the street (s1, `heroes-ab.jpg`) the hero tower reads as a sibling of the two in-play works towers**, not a giant: it is 300 m away and they are 100 m away, so all three are about the same size on screen; by day its top is only just above theirs. The stack does read taller than anything in play.
3. **Day haze flattens the heroes**: the tower shell turns into a flat grey with no shading band and little line (s1-day, s7-day, r2-match-day).
4. The tower shell is a big untextured face up close (r2-match): no panel lines, staining or ring seams, unlike the r2 ink. The skirt lattice and risers do match the r2 shapes.

## Broken

1. **Outskirts cards stand inside the hero tower** (`r2-match-*`, `r2-compare.jpg`): a tall card building cuts through the shell at its south-west foot, and cards crowd both sides of it in s3. HlOutskirts' footprint + 20 m keep-out is not in yet (tech-artist claim, reviewer round 1).
2. **Orbit sky band** (`s7-orbit-*`): from 175 m a ring of skyline cards hangs upside down from the top of the frame (an inverted city across the sky), clearest by day. Also a seam at the grid edge: the lit, speckled play ground ends in a hard line against a darker plain ground under the outskirts (both sides of s7-night).
3. **Shot 4 as planned is not possible**: at the truck's stop 5 spot (260, 305) the plate-store gantry deck covers the sky; from behind the truck the deck hides the hero tower's top half (tried 6 poses). `s4-convoy` is from the west side of the plaza, where only the tower's top shows past the deck. A clean truck-and-tower shot needs the truck on the street north of the gantry (z 330+) or a different stop.
4. **The mech x-ray lens shows in photo mode** when the mech is behind a wall from the free camera (seen in drafts, kept out of the final shots by moving the mech). Photo mode hides other guides; this one stays.
5. Pipe run west end: from s6 the pipes reach the stack's plinth, but the join is hard to judge at this distance (reviewer round 1 says it misses; not confirmed or refuted here).
6. One Editor play session ended on its own between captures (no error in the console); the next frame after that came out flat cyan with only outlines. A restart fixed it; the shots here are all from the restarted session or before the stop.
7. No popping, z-fighting on the heroes themselves, or fog mistakes on them were seen at the shot poses; ink outlines hold on the tower and stack silhouettes at 150-550 m.

## Fix pass (tech-artist, 2026-11-21)

After shots at the same poses, same commands (`strike 4242`; `clear; god on; freeze on; hud off; photo on; look kit on; look heroes on`; night: `look night 1; look rain on`, day: `look night 0; look rain off`), the free camera on `HlRunner.Cam` at FOV 58, captured with `capture game_view --source camera` at 1920x1080 and saved 1280x720 JPG q85. The Settings shader pick was flat in both sessions (PlayerPrefs).

| File | Pose | What changed |
| --- | --- | --- |
| `fix-s7-orbit-{night,day}` | as s7 | The sky skyline now stands on the far horizon behind the outskirts (no band hanging from the top, no pale gap above the far ground: `HlFogRules.SkyDrop`); the skirt is the street's colour, so no seam at the grid edge. |
| `fix-s1-street-{night,day}` | as s1 | The tower shows a shadow side, a mid step and the lit side, two thin Slate rings, grime streaks from the lip and eight lip lamps; ring 1's north cards stop at 60 m and none stand by the stack, so the stack and tower lead. On screen the tower is still about the works towers' size here (it is 300 m off, they 100 m): open for kr0. |
| `fix-s3-scale-{night,day}` | as s3 | The same form on the tower over the mech; no card inside the tower's base. |
| `fix-pipe-elbow-day` | (75, 35, 505) -> (104, 15, 532) | The pipe run's west end: each pipe turns north over the first trestle and a cross trestle into the stack's shell. |

The see-through lens is off in photo mode (`HlLook.FadeGlobal`, EditMode test); no behind-a-wall pose was captured for it.
