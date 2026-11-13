# Juggernaut part meshes (ASSET-048)

Six Tripo P2 parts for the Juggernaut boss, made 2026-11-13 by the Unit mesh playbook from kr0's canon turnaround (`art/characters/juggernaut/canon/turnaround-v1.jpg`; crops from turn-r6 in `crops/`). Drafts until kr0 marks them on the Review Desk. Spec: `art/specs/ASSET-048-juggernaut-meshes.md`.

| File | Part | Tris | Ref asset | Mesh asset | CU |
| --- | --- | --- | --- | --- | --- |
| `juggernaut-torso.glb` | Torso, head, shoulder pads; bare shoulder and hip balls | 14,063 | asset_oEH19SPVT9VRHVU7kcJ38cSi | asset_B5tPuEvo7PdAyJghqvtScNGk | 253 |
| `juggernaut-super-upper-arm.glb` | Super-arm (right) shoulder ball to elbow socket | 5,844 | asset_4SGh695rKLoqXiFGbZDuH8ZJ | asset_eiYa9S94dU6D4Ku9eXVCi3jT | 267 |
| `juggernaut-super-forearm.glb` | Super forearm and fist | 7,994 | asset_e7ESCB8LyXWGYeRFD3tJoF9d | asset_GYuoJ5qRwbzAscMz5emio9rk | 253 |
| `juggernaut-small-arm.glb` | Small left arm, one piece | 4,950 | asset_U9VJAT5uLiHMTJTvBDq6gmaq | asset_83F9kzoaS3HWe8AGLw3K4Emd | 253 |
| `juggernaut-thigh.glb` | Thigh (mirror for the left) | 4,805 | asset_APA2xLDw6BBAuF5YgQ9Jw4Kh | asset_Y8eHSeUSqZEWcUMurxr8K2ig | 253 |
| `juggernaut-shin.glb` | Shin and foot (mirror for the left) | 6,004 | asset_qfWBE8HRrNfJHWYWeKWtDVbF | asset_AkE7vmym3ee1ACuRroXCDkrG | 266 |

Each file has `-ref.jpg` (the image Tripo saw) and `-thumb.jpg` (front, side, three-quarter render, three.js, flat light). Retired refs are in `_retired/` with the reason in the name.

## Rig data

`juggernaut.rig.json` holds, per part, the bounds and pivots as u (across), v (up), w (forward) fractions of the bounds **in the scene frame** (after Tripo's -90 degree Y scene node: raw (x, y, z) becomes (-z, y, x); front faces +Z, as for the other Tripo units). Pivots are read off the vertices (end clusters along the part's main axis; for the torso, the lowest 10% split left and right for the hips, the outer side clusters for the shoulders), so treat them as ±0.07 and check in the showroom. Limbs also carry `axis_up`, the unit vector from the bottom joint to the top joint: Tripo laid the super upper arm and forearm diagonally (align image keeps the three-quarter view), so the rig must turn each part to align that axis before mounting.

Auto size is on, but like the other units every part comes out about 1.0 long; scale in the rig. Lengths along the axis, as a share of the torso's height, read off the canon front view: super upper arm 0.42, super forearm with fist 0.75, small arm 0.85, thigh 0.30, shin with foot 0.45. The Juggernaut stands about 2.5 mech heights (GDD; RaidBoss.cs uses 2.5 x the 8 m mech).

The super-arm is the character's right (viewer's left in the front view), on `shoulder_r`.

## Preview

`juggernaut-assembled-preview.jpg` hangs the parts on the torso pivots with those lengths in a straight A-pose. It is a check that the parts fit, not a rig: the super forearm's roll and the elbow need the tech-artist's pass (playbook step 9), and the joint gaps show where the pivots are approximate.

## Not done (needs kr0's PC or the lead thread's claimed files)

Unity import (playbook step 8: `TripoKit` part enum, Rebuild Mesh Refs), mount and three-point lope animation in `EnemyView` (step 9), grade and verify (step 10). The Sim boss (`RaidBoss.cs`) and GDD-D105's block belong to the lead thread.
