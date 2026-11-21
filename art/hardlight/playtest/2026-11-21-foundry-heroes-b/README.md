# Foundry industrial scale, slice B (nuclear plant): capture set (2026-11-21)

Capture set for BOARD.md "Foundry industrial scale slices B-D plan", item 3 and item 8 (slice B), playtester. Stills only; no code touched.

## Build and settings

- Worktree `Metr0niks-fk-heroesb`, branch `claude/foundry-heroes-b`, code at `48f62741` (build stamp in the gameplay shots: `2026-11-21.48f62741 editor`). Protocol 33.
- Unity 6000.6.5f1 Editor (opened with `-hlnosave`), `Assets/Scenes/HardlightRaid.unity`, play mode, game view captured 1920x1080, saved 1280x720 JPG q85. Audio muted (`EditorUtility.audioMasterMute`). Console: 0 errors.
- `strike 4242`, then `clear; god on; freeze on; look kit on; look heroes on`. Night `look night 1; look rain on`; day `look night 0; look rain off`. `ScriptedInput` = an empty input aiming north, so focus loss never pauses.
- **Gameplay shots (`play-*`)**: HUD on, `photo off`, chase camera at rest: `Chase.Yaw` 0 (north), `Chase.Pitch` 12, view Chase (the Editor's saved camera pref was Top-down; set `HlGame.CameraIndex = 0` for the session, not saved). Mech `tp` to the point. Lens FOV read 60 in play (58 base, eased).
- **Photo shots (`photo-*`)**: `hud off; photo on`, `HlRunner.CameraFree = true`, pose on `HlRunner.Cam`, FOV 58, 4 s held before each capture.
- Frame stats at the orbit pose (Editor `UnityStats`, may lag a frame): heroes on 533,562 tris, 1,336 draws, 57 SetPass; off 511,502 tris, 1,332 draws, 57 SetPass (+4 draws, +22k tris; the off frame also lets outskirts cards back into the plant's keep-out).

## A) Gameplay camera (acceptance view), facing north from each street point

| File | Point | Dome | Turbine hall | Tower pair (180,772) (64,716) | Slice A tower (270,600) |
| --- | --- | --- | --- | --- | --- |
| `play-140-305-*` | north street west end | Only its east edge, at the frame's right behind an in-play works tower | No | In frame centre, but their tops sit **behind the objective panel** ("Plant the charges"); only the bodies read between the brick block and the works towers (`heroes-ab-play140-night`) | Behind the panel |
| `play-260-305-*` | north street at the plate store | **Yes, whole**, crown clear of the panel, green slits read; partly behind an in-play works tower | No (behind towers) | Yes, left of centre between the works towers; one lip in frame, the other under the panel's left edge | Yes, centre, top **cut by the panel** and the frame top; the Strike site's white dashed beacon line runs up its middle |
| `play-384-305-*` | north street, east lane mouth | **Yes, whole, dead centre, but the crown sits inside the objective panel** (panel bottom edge at the drum's top) | **Yes**, teeth and WinWarm ribbon right of the dome | No (out of bearing, west) | Partly, left edge, cut |
| `play-416-305-*` | north street east | Yes, crown **under the panel**; an in-play red lattice tower stands in front of its right half | Yes, teeth in frame | No | No |
| `play-384-330-*` | east lane | Yes, whole, crown just under the panel's bottom edge | Yes | No | Left edge, cut |
| `play-130-260-*` | west road (smelter row side) | No (blocked by the smelter block) | No | Only a sliver of one body right of the stack | Body at the right, top cut |

Verdict: the dome and hall pass "in frame" from 260, 384, 416 and the east lane, and the pair passes from 260. **But the 16-17 degree band the K25 rule fills is exactly where the top-centre objective panel sits** (screen y 15-95 of 720): from 384 and 416 the dome's crown, its lamps and the 40 m band's upper part are under a translucent panel, and from 140 the pair's lips are too. Day reads as well as night for the dome (green slits stay visible); the pair fades into haze by day.

## B) Photo mode

| File | Camera -> look-at (m) | Verdict |
| --- | --- | --- |
| `photo-street384-*` | (384,8,322) -> (395,45,560), mech at (384,345) | Dome dead centre over the lane, hall teeth beside it; reads as a mid-size building, not a giant: the in-play works towers left and the blue uplink block right are as big on screen |
| `photo-street260-*` | (260,8,322) -> (200,70,700), mech at (262,340) | Tower pair and slice A tower over the plate store; works; three towers of similar size, no single hero |
| `photo-scale-*` | (394,4,432) -> (384,46,560), mech at (384,470) | **Best shot.** The dome is about nine mechs tall over the mech at the grid's north edge, the sawtooth hall with its warm ribbon to the right, airlock block at the foot |
| `photo-orbit-*` | (420,190,230) -> (380,30,620) | The plan reads: fence box, dome, hall, pair and slice A tower NW, stack and pipe run. Ladder mech < hall < dome < towers holds. Pylons are hair-thin, transformers not readable |
| `photo-r2match-*`, `r2-compare.jpg` | (300,80,470) -> (440,25,590) | ASSET-088 r2 (draft, not canon) pose from the south-west: dome left, hall right, pylons behind. See "Against r2" |
| `photo-towers-*` | (205,40,440) -> (115,60,750) | The pair side by side over slice A's pipe run; clean silhouettes, lip lamps, ink lines hold at 300 m |
| `heroes-ab-orbit-*`, `heroes-ab-street384-*` | as orbit, street384 | Left half heroes on, right half off |
| `heroes-ab-play{140,260,384}-night` | gameplay camera | Left frame on, right frame off |

## What reads huge

- The scale shot (dome over the mech at the edge) and the orbit. The hall's sawtooth with the warm ribbon is the most "industrial" read of the set, night and day.
- The green slits are the plant's signature: they read at every distance and are clearly not the uplink's cyan.

## What does not

1. **HUD collision** (above): the objective panel covers the hero tops from 384, 416 and 140. Either the panel moves or shrinks while no prompt is new, or the K25 limit drops to about 12 degrees (panel bottom).
2. From the street the dome is no bigger on screen than in-play works towers and the uplink block; it is 255 m off. The towers again read as siblings of the in-play cooling towers (as slice A).
3. Outskirts cards stand right behind and east of the fence and are as tall as the dome (orbit, r2match): they crowd the plant and flatten its scale.

## Against r2 (ASSET-088, draft)

Shapes match (drum and dome, ring band, pipe bridge, sawtooth hall, pylons, fence). Missing: grime, rust and panel lines (the dome is a clean white shell, flat like slice A's first tower); the green is lines, not glowing panels; the airlock reads teal, close to the uplink's cyan family, not slate; pylons and cables are too thin to read past 150 m; the fence reads as a low rail, not a 10 m wall. The r2 has the towers behind the hall; in game they stand west of the dome, so no single pose holds dome, hall and pair together.

## Broken

- No popping, z-fighting, outline gaps or fog errors seen on the plant parts at these poses. Ink lines hold on dome, hall and towers at 150-500 m.
- With heroes off the outskirts cards fill the plant site (keep-out follows the toggle): expected, noted for the A/B.
- The mech faced the camera in photo poses despite the aim north (cosmetic).
- `git status` clean after the session (no `Tex/street-*.jpg` re-encode happened).

## Fix pass (tech-artist, 2026-11-21): `fix-*`

Same worktree and branch, code at the fix pass (uncommitted on `683f2a3c` when shot, so the stamp reads `683f2a3c`; committed right after). One Editor (`-hlnosave`), `HardlightRaid.unity`, play mode, audio muted, run in background on for the session and restored after. `strike 4242`, `clear; god on; freeze on; look kit on; look heroes on; cam chase`, night `look night 1; look rain on`, day `look night 0; look rain off`. Captured with `capture game_view --width 1920 --height 1080`, saved 1280x720 JPG q85. Console: 0 errors.

- **Gameplay (`fix-play-<x>-<z>-p<pitch>-<night|day>`)**: HUD on, `photo off`, chase camera, `Chase.Yaw` 0 (north), `Chase.Pitch` 12 (rest) and 5 (start), mech `tp` to the point. The lens read FOV 60 at (391.0, 12.45, 286.42) from (384, 305), exactly the test's model (`ChaseCamera.Play*`).
- **Photo (`fix-photo-dome-*`, `fix-photo-fence-*`)**: `hud off; photo on`, `CameraFree`, FOV 58. Dome: (326, 22, 548) -> (386, 42, 628). Fence: (318, 9, 548) -> (400, 9, 592).

| Shot | What it shows |
| --- | --- |
| `fix-play-384-305-p12-*`, `fix-play-416-305-p12-*` | The dome (now at z 628) stands whole **under the objective panel**, crown lamps a few px below its edge; green panels read night and day; the hall's teeth beside it. Pitch 5: the whole plant sits mid-frame, far under the panel |
| `fix-play-260-305-p12-*` | Nothing plant-side touches the panel; the pair (A at -8, B at -21 degrees) stands **behind the in-play cooling towers** from the plate store roof; the dome is behind them too (the named `DomeBlockedPoint`) |
| `fix-play-140-305-p12-*` | The dome under the panel at the right; **the pair is hidden by the brick block** in front (its top is higher on screen than the 104 m and 96 m lips at 500 m). Slice A's 140 m tower, pinned, still runs into the panel from here |
| `fix-photo-dome-*` | Rust and grime strips down the drum and dome, the green as glowing panels, the airlock a dark Stone block (no longer teal), the Ochre band and ribs |
| `fix-photo-fence-*` | The fence reads as a 12 m security fence: posts every 18 m, top and mid rails, the barbed outrigger leaning out, on a 4 m wall |

Still open (for kr0, BOARD): the pair is under the panel but out of sight from its own two points (in-grid blocks); the panel rule plus the 400 m line cap a hero at about 100 m from the north street.
