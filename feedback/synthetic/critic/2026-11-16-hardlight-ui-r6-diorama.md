# Critic: ASSET-052 r6 title diorama loops (2026-11-16)

Request: kr0's r5 fix, "The diorama scene shouldn't zoom. Just have characters animated inside it. Otherwise it's good loop. What about the edges of seems empty."
Spec: `art/specs/ASSET-052-title-diorama.md` (Look lines 26-35, r6 Runs row). Canon checked: `art/characters/breaker/canon/turnaround-v1.jpg`, `art/bible.md`, `art/style/hardlight-ink.md`.

Method: ffprobe (both 1920x1080, 25 fps, 600 frames, 24.000 s). Frames 0, every 50, 599, plus crops of every person at frames 0/120/240/330/450/560, the lightning burst (322-330), the seam (598, 599, 0, 1) and the hologram at 236-244. Numbers from a 480x270 greyscale pass: mean per-frame difference, seam difference (599 to 0), phase-correlation shift vs frame 0 every 3 s, corner-patch motion, lower-left-third brightness.

## Verdicts

| Loop | Verdict | Score |
| --- | --- | --- |
| `art/drafts/ASSET-052/r6/ASSET-052-r6-a-rooftop-loop.mp4` | **pass** | 0.8 |
| `art/drafts/ASSET-052/r6/ASSET-052-r6-b-garage-loop.mp4` | **fail** (lower-left; see G1) | 0.6 |

## Checks

| # | Check | Rooftop (a) | Garage (b) |
| --- | --- | --- | --- |
| 1 | Loop closes 24 s to 0 | Pass. Seam diff 0.88 vs mean frame-to-frame 0.75; 598/599/0/1 look identical. | Pass. Seam diff 0.67 vs mean 0.38 (rain and drips only). |
| 2 | No zoom or camera drift | Pass. Shift vs frame 0 is (0,0) at every 3 s; corner medians 0.5-4.4 (drips, panel). kr0's zoom note is answered. | Pass. Shift (0,0) throughout; corner medians below 0.8. |
| 3 | No tearing, doubled limbs, rubbery joints | Pass. Spooky J's hands stay on the barrel, Dz33's hands and wrist glow track; no mesh tear seen. Motion is subtle (good for a title, maybe too subtle on Spooky J between welds). | Pass. Spooky J torch arm, Dz33 swipe and Dao's sort read cleanly; the cyan glow over Dz33's near hand is the hologram, not a doubled hand. |
| 4 | No letters on panels; red only on State units/lamps | Medium: the pink tower screen keeps glyph rows and the mech's back plate keeps letter-like tags (both from r3/canon sheet; flagged in the r6 row). Red: tower lamps, a far antenna lamp and the small patrol drone with a red beam (frames ~150, ~240): all State or lamps, allowed (`art/style/hardlight-ink.md:35`). Hanging panels are blank. | Pass on letters: both hanging and street signs are blank; the holo ring is pink (crew). Low: Dao's desk lamp is warm orange, against "no sodium orange inside" (`art/specs/ASSET-052-title-diorama.md:33`), carried from r2-full. |
| 5 | Lower-left calm for a logo | Pass. Lower-left third mean brightness 55 vs 80 frame mean, temporal motion half the frame's; holds only the cable reel and a dim puddle. | **Fail (G1, high).** Lower-left third 70 vs 72 frame mean and moves more than the frame average (puddle splashes, lit pink puddle, crate, drain grate). Spec: "Lower-left third calm and dark: no people, no bright light" (`art/specs/ASSET-052-title-diorama.md:31`). |
| 6 | Dz33 vs railing; Dao's hands over the parts | Low. The near railing's top bar crosses Dz33's lap and hides her shins; it reads as her sitting behind the rail, not a cut-out error. Her r3 halo is not visible at 1080p. | Pass. Dao's recut keeps both hands on the parts in every sampled frame; the parts stay on the counter. |
| 7 | Garage on-model vs canon Breaker and bible style | n/a (rooftop Breaker from behind: spike viewer-left, cannon viewer-right, matches the turnaround back view). | **Medium (G2).** Seen from the front, the arms are mirrored against the turnaround front view (canon: minigun on the mech's right, viewer-left; here the spike is viewer-left and the minigun viewer-right), and the spike is drawn as a thick drill cone, not the canon thin rod (`art/specs/ASSET-052-title-diorama.md:29` "each as on their canon sheet"). Carried from r2-full, not new in r6. Ink style holds: wobbly line, flat washes, indigo night. The edit made it a shopfront from the street, no longer a paper dollhouse (spec line 28 allows straight-on cutaway, so a note, not a fail). |
| 8 | Edges no longer empty | Pass. Cables, the blank cyan panel, antenna, near railing, vent, drips, a passing train on the overpass, the courier drone at top right; all four corners carry something. | Pass on fill (sky strip, alley, fire escape, pavement), but the right corners barely move (corner motion max under 1.0; the AC fan is small). Low. |

## Findings by severity

- **High G1 (garage):** lower-left is as bright and busy as the rest of the frame; the logo spot is not calm or dark (`art/specs/ASSET-052-title-diorama.md:31`).
- **Medium G2 (garage):** Breaker arms mirrored vs canon front view, spike drawn as a drill cone (`art/characters/breaker/canon/turnaround-v1.jpg`; spec line 29).
- **Medium R1 (rooftop):** glyph-like marks on the tower's pink screen and the mech's back plate (`art/bible.md:44`; spec line 34).
- **Low:** Dz33's shins under the railing (rooftop); Dao's orange desk lamp (garage, spec line 33); garage right corners nearly still; hanging-panel tube frames stay lit when the face drops out (both, as the run row says).

## For the spec (orchestrator to paste; the critic does not edit `art/`)

```
## Critic (r6, 2026-11-16)

Rooftop loop passes ([critic](../../feedback/synthetic/critic/2026-11-16-hardlight-ui-r6-diorama.md)): seamless at 24 s, no zoom or drift (zero shift across the loop), people move by part without tearing, edges filled and moving, lower-left dark and calm. Left over: glyph marks on the tower screen and mech back, Dz33's shins under the railing. Garage loop fails on the lower-left (as bright and busy as the frame; the lit pink puddle sits in the logo spot) and keeps the r2-full Breaker with arms mirrored against the canon front view; loop, no-zoom, animation and edge fill all pass.
```
