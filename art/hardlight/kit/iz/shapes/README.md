# Industrial Zone voxel shapes

Derived 1 m voxel shapes (per column runs `[y0, y1, ink]`, ink names in `inks`) of the bought Big Medium Small pack (plan K1/K2, `design/plans/2026-12-01-foundry-overhaul.md`). The pack itself stays out of git and is never sent to any AI service (listing: no AI use).

| Shape | Zone | Scale | w x d x h (m) | Voxels | KB | Ink share % |
|---|---|---|---|---|---|---|
| Barrels_A_02 | props | 1 | 12 x 7 x 5 | 238 | 0.8 | Slate 100 |
| Barrels_B_01 | props | 1 | 13 x 7 x 5 | 231 | 0.9 | AwnRed 100 |
| Barrier_01 | props | 1 | 15 x 3 x 11 | 140 | 0.5 | Slate 100 |
| Barrier_02 | props | 1 | 15 x 3 x 9 | 101 | 0.4 | Slate 100 |
| Clarifier_assembly | tank farm | 1 | 152 x 105 x 26 | 36450 | 123.4 | Slate 83, Stone 11, Ochre 5, AwnRed 1 |
| Cooling_tower_assembly | reactor | 1 | 57 x 76 x 75 | 32479 | 69.8 | Slate 51, Stone 42, Ochre 4, Rust 2 |
| Crane | apron | 1 | 10 x 61 x 22 | 2467 | 7.1 | Slate 78, Rust 12, Ochre 5, AwnRed 3, Podium 1 |
| Crates_01 | props | 1 | 4 x 4 x 3 | 16 | 0.2 | Slate 100 |
| Generator_B_assembly | generator hall | 1 | 133 x 51 x 77 | 27922 | 64.7 | Stone 49, Slate 45, Ochre 5, AwnRed 1 |
| Grain_terminal_02 | conveyor yard | 1 | 27 x 270 x 38 | 13388 | 49.7 | Slate 77, Stone 23 |
| Greeble_A_02 | props | 1 | 13 x 4 x 9 | 69 | 0.4 | Slate 100 |
| Greeble_B_02 | props | 1 | 7 x 8 x 9 | 175 | 0.5 | Slate 100 |
| Lights_C_02 | props | 1 | 7 x 7 x 32 | 86 | 0.5 | Slate 100 |
| Mega_factory_assembly | bay | 0.68 | 62 x 80 x 95 | 28407 | 44.5 | Slate 83, Stone 15, Ochre 2 |
| Mega_pipes_01-06_assembly | canyon | 1 | 285 x 25 x 16 | 15157 | 47.2 | Rust 74, Stone 20, Slate 4, AwnRed 2 |
| Steel_refinery_assembly | furnace | 1 | 118 x 174 x 93 | 98601 | 207.6 | Stone 48, Slate 44, Ochre 5, Rust 2, AwnRed 1 |
| Vents_04 | props | 1 | 5 x 4 x 6 | 60 | 0.3 | Slate 100 |
| Warehouse_01-02_assembly | hall | 1 | 135 x 77 x 28 | 26343 | 79.4 | Slate 79, Stone 12, Ochre 5, Podium 2, Rust 1, AwnRed 1 |
| set-Crane | props | 1 | 30 x 7 x 13 | 277 | 1.3 | Slate 100 |

Notes: Mega_pipes_01-06_assembly is 75% Rust by design (the pipes are the piece). Mega_factory_assembly is scaled 0.68 (0.7 gave h 98, over the 96 m cap). Steel_refinery_assembly is the largest, well under 600 KB. Barrels_A reads Slate (its Barrel_A material is not red).

Cleanup (finding 9, thin parts speckle): assemblies of 40 m or more drop loose parts whose smallest bound is under 0.6 m (railings, cables, ladders; props keep theirs), then solid voxels with at most one face neighbour go (twice, never out of a vertical run of 4 or more), horizontal holes of one voxel fill with the majority ink, and lone ink dither is recoloured. Sizes only shrink; the output line prints the counts.

## Regenerate

`bash art/hardlight/kit/iz/blender/iz_all.sh [piece ...]` reads `iz_pieces.json`, runs `blender/iz_voxelize.py` per piece (Blender 5.3 headless, pack in `~/Downloads/industrial-zone/`, override with `IZ_PACK`), writes the shapes here and previews to `~/Downloads/industrial-zone/voxels/` (preview needs numpy and PIL for `python3`).
