# Foundry floor, "F2" set (2026-11-23)

Captures for slice F2 (real wall trenches and loading docks as voxels), branch `claude/foundry-floor-f2` at `27e9def8`, worktree `Metr0niks-fk-f2`. Playtester pass, no code touched.

## Build and settings

- Unity 6000.6.5f1 Editor, `Assets/Scenes/HardlightRaid.unity`, play mode, game view 1280 x 720 (`PlayModeWindow.SetCustomRenderingResolution`), `capture game_view` (screen, HUD in), JPG via ffmpeg `-q:v 3` (about q85), 1280 wide. Compares are 1280 x 1440 (top F1b, bottom F2).
- Save sandboxed (`HlGame.SaveDirOverride` to a temp folder before play). Audio muted (`EditorUtility.audioMasterMute`), `Application.runInBackground` at run time, `HlRunner.ScriptedInput = new PilotInput()` (empty) so focus loss does not pause, `ChaseCamera.Sensitivity = 0`.
- **Shader pinned to FLAT**: PlayerPrefs `hl.shaderLook2` = 4 before play, and `look shader flat` (the look dump reads `shader flat`).
- `strike 4242`, then `clear; god on; freeze on; look kit on; look heroes on; look ground on; cam chase; photo off; hud on`. Night `look night 1; look rain on`, day `look night 0; look rain off`. Each shot: `tp X Z`, `Chase.Yaw`/`Pitch` set, set again after 3 s, captured 2 s later.
- Console: 0 game errors (the 2 logged were the Editor's QuickSearch indexer at startup and one rejected capture path of mine). Editor closed after (`unity close`, graceful; ps shows none for this worktree). `Assets/Temp` removed; git status clean but this folder.
- Seed 4242 layout (read from `Raid.District.Level.Foundry`): 6 halls, 6 docks (one a hall), 22 trench runs; the dock shot uses hall 0's east dock (x 263-267, z 182-190).

## Shots (each p12 and p35, night and day)

| File | tp, yaw | Notes |
| --- | --- | --- |
| `a-trench-works-yard-*` | 228 212, 90 | The canyon between hall 0 and hall 2: both trench runs (z 200 and z 217) read end to end, each closed by its Ochre trench-end housing, grates alternating with darker open lengths. At p35 the open cuts show a real recess with lit side walls (`a-trench-works-yard-detail-day.jpg`); at p12 the cuts and grates merge into one dark band: depth reads only from above. Bay 11 before hall 2's door sits between the runs. |
| `b-loading-dock-*` | 271 172, 345 | Hall 0's dock: a 1 m step against a roller door, hazard chevrons on the front and the open side, the nosing reads. The apron numeral (01/10) is laid to read from the east approach, so it is upside down from this (south) line and half under the mech's shadow at p35. Bay 08 before hall 1 and the hall 1 trench run (x 284) on the right. The dock top is a bare pale slab (no skin yet, ASSET-094 has no 1 m dock). |
| `c-trench-end-*` | 309 286, 180 | Hall 3's north run, split for a door: two housings face each other across bay 14. Housings read as low Ochre boxes at both pitches, the gap and numeral read at p35. Fine. |
| `d-cut-kit-off-*` | 228 212, 90, `look kit off` | Stand-in for "a chunk with no set-F kit": none exists on seed 4242 or seeds 1, 7, 42, 99, 2026 (every open trench cell lies in a 64 m kit chunk that draws set F; checked by reflection on `DistrictView.fkChunks.HasF`). With the kit off (no set F anywhere) **the cut bottoms still draw**: no void, no sky, no blue under any cut (`d-cut-kit-off-detail-day.jpg`); only the housings go, as kit pieces should. |
| `e-photo-trench-*`, `e-photo-dock-*` | 236 206, 90 / 279 197, 218 | Photo mode (`photo on`), lens pulled in (`Distance 9, Height 4`). The trench close-up shows grate, open cut with a lip and dark floor, grate; the cut reads as 1 m deep. The dock close-up reads as a real step with striped sides; its top is flat and very light against the warm concrete (it pops more than it should by day). |
| `f-handson-mech-over-cut-p35-day` | 235 216.4 | The mech stopped centred over an open cut (x 232-239): it stands at floor height (Y 1.00), feet bridging the 2 m gap. Reads acceptable; a pit is visible under the feet. |
| `f-handson-mech-on-dock-p35-day` | 264 186 | The mech on the dock against the roller door (Y 2.00). |

## Hands-on (ScriptedInput, sim positions)

- **Into a trench and out: no snag, nothing to step out of.** Walking +z across hall 2's south run over an open length (x 235): Y stayed 1.00 the whole way, full speed to the wall at z 220. Stopped over the cut (z 216.4): Y 1.00, the mech stands over it (Nav `OverCut`). Along the run over grate, cut, grate, cut (x 235 to 262 at z 216.4): Y 1.00, steady speed (about 3.9 m every 59 ticks), no hitch. Back out -z across both runs: same. **Verdict: the mech never drops in, so it always "steps out"; the trench is cosmetic for the mech.** (Ticks were not tested.)
- **Dock edge:** along x 268 (1 m off the front), z 176 to 201: Y 1.00, no snag. Along x 266 and 264 (over the dock): steps up to Y 2.00 at z ~181 and down at ~191, constant speed, no stall. Head-on from the east (z 186): up at x ~268, stops on the door wall at x 264, back off cleanly. The step is an instant 1 m pop in Y (no visible ease; worth a look in motion).

## F1b vs F2 (same lens as the before/F1/F1b sets, matched to the centimetre)

| Pose | Notes |
| --- | --- |
| 1 Main street (`1-*-compare.jpg`) | Near identical. At p35 the left trench reads as F1b's, now broken by open lengths. At p12 F1b's dark band at the lower left is gone: Gen's run starts 2 m in from the corner (x 290), so the stretch nearest the lens has no trench. |
| 2 Works yard | Hall 0's north run now reaches into the frame on the right with a housing at its west end; hall 2's west run is lighter at p12. Bay number before hall 2 moved (now at the trench gap). |
| 3 Smelter apron | **F1b's trench along the smelter (centre, with its housing) is gone in F2**: Gen places trenches on hall faces only, not on the smelter. Bay 01 before the smelter door unchanged. |

Crackdown reads TIER 1 in F2 shots vs 0 in F1b (raid time after several restarts), HUD only.

## For the crew

- Owed: a `trench-open` mesh and a 1 m dock skin (dock top too light, art-director); decide whether the smelter keeps a trench (F1b had one); the dock numeral reads only from the east; trench depth reads at p35 and in photo mode, not at the resting p12. GPU ms not measured.
