# Foundry floor, "F1b" set (2026-11-22)

The same 28 poses as `../2026-11-22-foundry-floor-before/` and `../2026-11-22-foundry-floor-after/` (F1), after slice F1b: trenches, bay numbers and stains made to read at the gameplay camera (look paper `design/plans/2026-11-22-foundry-industrial-floor-look.md` section 10). Side by side per pose: `<pose>-compare.jpg` (before | F1 | F1b, each scaled to 853 x 480).

## Build and settings

- Worktree `Metr0niks-fk-f1b`, branch `claude/foundry-floor-f1b` (main 44ecc013 + F1b), view only.
- As the before and F1 sets: Unity 6000.6.5f1 Editor, `Assets/Scenes/HardlightRaid.unity`, play mode, game view 1280 x 720 (a fixed size added by reflection), `capture game_view` (screen, so the HUD is in), JPG via ffmpeg `-q:v 3`. Audio muted (`EditorUtility.audioMasterMute`), run in background through the CLI override (restored when the Editor closed; no ProjectSettings change). One Editor at a time (it was closed from outside twice and reopened); closed at the end, ps clean. `Assets/Temp` deleted.
- `strike 4242` (a fresh raid just before the shots, so the crackdown tier stays at 0-1 as in F1), then `clear; god on; freeze on; look kit on; look heroes on; cam chase; photo off; hud on`, `HlRunner.ScriptedInput = new PilotInput()`, `SetPaused(false)`, and `ChaseCamera.Sensitivity = 0` (the desktop mouse turned the camera in a first pass). Night: `look night 1; look rain on`. Day: `look night 0; look rain off`. Each shot: `tp X Z`, `Chase.Yaw` and `Chase.Pitch` set, set again after 3 s, captured 2 s later; the lens was read back and the shot retaken until it matched the before README to the centimetre (all 28 match).
- **Shader look pinned to FLAT** (`look shader flat` before `strike 4242`). The first F1b set was shot in CEL without meaning to: the shader pick is read from PlayerPrefs (`LookProfile.ShaderKey`), which every Editor of this project shares on this PC, and it held 2 (Cel) from another session; F1 ran in the default FLAT. That washed the walls, sky and props. Proof: the same Editor, pose 2 p35 day, left hall wall mean RGB (60-180, 250-330): F1 code in CEL (112, 82, 80), F1b code in CEL (112, 82, 80), F1b code in FLAT (114, 61, 42), F1's capture (122, 55, 39). So F1b's code changes nothing off the floor; all 28 shots were retaken in FLAT. No A/B shot this time (an outside reaper closed the Editor twice); F1's `ab-ground-off-5-quay-dock-p35-day.jpg` still shows the floor off.

## Per pose

| # | Notes |
| --- | --- |
| 1 Main street | The hall's south wall trench (z 136) now reads as a dark band with grates and a thick ink edge along the left at both pitches; F1's was a faint hatch. The avenue itself is unchanged (no doors on it). |
| 2 Works yard | The strongest change. A trench runs 4 m off hall 0's north face in the foreground right, closed by its housing, and another along hall 2's west face up the canyon; bay 11 (2.4 x 6 m, worn bone on a dark panel) lies before hall 2's door, readable at p35 and foreshortened but present at p12; bay corners beside it. |
| 3 Smelter apron | Bay 01 now lies before the smelter's door (front right, the largest mark in the frame), and a trench runs along the smelter in the distance with its housing. F1 showed only the plate grid here. |
| 4 Plant edge | No hall here, so no trench or number; rust blooms now read as warm dark patches by day and night (F1: invisible). |
| 5 Quay / dock | No F1b mark in frame: the floor reads as in F1 (no hall, so no trench or number; no stain lands in view). |
| 6 Stop plaza | Unchanged from F1: quiet cells round the truck spot, the lane lines; no F1b mark in frame. |
| 7 Rail crossing | An oil quarter by the track under the mech's feet reads at p35; rails and hazard bands as F1. |

**Reads right:** trenches along the yard walls and the numbers before the doors are now the floor's strongest marks where the poses look along buildings (2 and 3), and stains show in the flat look. **Still weak / owed:** at p12 a 6 m number is a thin sliver beyond 40 m (that is the angle; it reads from p35 or on the approach); the trench has no parallax in a low photo shot; GPU cost **not measured** (kr0's PC: `look ground on|off` at poses 2 and 5, and one web frame).
