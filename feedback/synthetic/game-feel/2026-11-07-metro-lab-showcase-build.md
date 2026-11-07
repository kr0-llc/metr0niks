# Game feel: Showcase Street, Stage 1 (build, 83c54b5)

**Verdict: concerns.** Not a block. Rubric 1 readable / 2 responsive / 1 satisfying / 2 on-theme / 2 fair. Basis: the verifier's scripted play log and 13 captures; no person at the keyboard.

Judged as a browsing gallery of plain blocks (kr0: judge browsing and reading, not texture).

## Fun criteria

| Criterion | Result | Evidence |
| --- | --- | --- |
| Any row in two keys | Pass | J plus one click; `]` at most 10 presses (brief line 44) |
| Named by silhouette before its label | Mixed | Low rows read at their eye shot; tall rows do not (GF-2) |
| Labels say what is proposed | Pass, with a nit | The jump list cuts the status word (GF-4) |
| No dead stretch over 30 s on foot | Pass on paper, fails on the first V | Largest stretch with nothing on either side is about 184 m (23 s). V faces the wrong way (GF-1) |
| A swap in under 1 s | Pass | 0.09 to 0.11 s in |
| 60 fps at 1080p | Pass (Editor) | 476 to 574 fps |

## What works

- The walk through society reads by height in the overview and walk captures. Low warm slum blocks give way to the megablock slab, then chimneys, the HQ blade and the Crown mast.
- The Night Bazaar (stalls, pink neon, the kr0 sign) and the Chop Shop (shutter, pink pad under the El) are named at a glance. The base's GovRed gate bars say "State".
- Swaps are near instant and leave nothing behind.

## Findings

**Medium**
- **GF-1** V starts the walk facing the stop, so holding W walks into the kerb. The player then slides along a wall for 20 s with labels showing through it (`ShowcaseLevel.cs:113`, brief lines 52-53). Fix: face +x down the street. (implementer)
- **GF-2** Eye shots of tall rows (48 m out, 16 m up) frame a wall or a pole. The megablock is a window grid, the hospital looks like the megablock plus a cyan bar, the power plant is two walls and the spire is a pole. Fix: frame rows over about 96 m obliquely from down the street. This is a section 8 rule. (architect)
- **GF-3** With L on, every label within 700 m draws at once, with no occlusion or fade. Nine labels pile up at the vanishing point (`showcase-verify-walk.png`). Fix: show labels within about 200 m plus the current stop, and skip labels behind solids. (implementer)

**Low**
- **GF-4** The 340 px jump list cuts "proposed" and "canon name", the exact words criterion 3 needs. (implementer)
- **GF-5** A marker dropped before a swap lands at the plot's south edge (1408, 0, 4). The host places it on Ready, before the level's `Begin()` moves the camera. (implementer)
- **GF-6** "Small by the towers, big by the stalls" depends on pressing M. The planned 6.5 m outline beside each first plinth is not built, and the eye shot crops the marker at the waist. (implementer)
- **GF-7** The Crown hero shot reads as a grey mast. Its rings and beacons are lost in the fog, so the walk's climax is weak. (implementer, tech-artist on fog)

## Top 3 changes

1. **Walk faces down the street (GF-1).** On V, look toward +x along the axis so the first W walks through society. One line in `SetWalking`.
2. **Tall-row eye shots show the whole building (GF-2).** For rows over about 96 m, stand on the axis about 1.2 x the height back and aim at mid-height. Megablock, hospital, power plant and spire can then be named before their labels.
3. **Labels near and visible only (GF-3, with GF-4).** Use a 200 m range plus the current stop, occlusion via `ShowcaseInfo.Solid` and a distance fade. Widen the jump list or give status its own column.

## Not checked

The full 1504 m walk (only 168 m was walked), a person at the keyboard, a player build's fps, kit cards and roof meshes (not built), colour roles at overview range, and the code review report.
