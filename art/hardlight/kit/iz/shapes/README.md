# Industrial Zone voxel shapes

Derived 1 m voxel shapes (per column runs `[y0, y1, ink]`, ink names in `inks`) of the bought Big Medium Small pack (plan K1/K2, `design/plans/2026-12-01-foundry-overhaul.md`). The pack itself stays out of git and is never sent to any AI service (listing: no AI use).

| Shape | Zone | Scale | w x d x h (m) | Voxels | KB | Ink share % |
|---|---|---|---|---|---|---|
| Barrels_A_02 | props | 1 | 12 x 7 x 5 | 237 | 0.8 | Slate 100 |
| Barrels_B_01 | props | 1 | 13 x 7 x 5 | 231 | 0.9 | AwnRed 100 |
| Barrier_01 | props | 1 | 15 x 3 x 11 | 140 | 0.5 | Slate 100 |
| Barrier_02 | props | 1 | 15 x 3 x 9 | 101 | 0.4 | Slate 100 |
| Clarifier_assembly | tank farm | 1 | 152 x 105 x 26 | 43194 | 158.2 | Slate 76, Stone 14, Ochre 6, Podium 3, AwnRed 1 |
| Cooling_tower_assembly | reactor | 1 | 57 x 78 x 76 | 35267 | 97.9 | Slate 46, Stone 41, Ochre 6, Rust 5, Podium 1, AwnRed 1 |
| Crane | apron | 1 | 12 x 62 x 22 | 3122 | 11.9 | Slate 69, Rust 13, Ochre 12, AwnRed 4, Podium 3 |
| Crates_01 | props | 1 | 4 x 4 x 3 | 16 | 0.2 | Slate 100 |
| Generator_B_assembly | generator hall | 1 | 134 x 51 x 77 | 30466 | 76.6 | Slate 48, Stone 44, Ochre 8, AwnRed 1 |
| Grain_terminal_02 | conveyor yard | 1 | 27 x 270 x 38 | 15276 | 59.9 | Slate 67, Stone 20, Ochre 10, Rust 3 |
| Greeble_A_02 | props | 1 | 13 x 4 x 9 | 69 | 0.4 | Slate 100 |
| Greeble_B_02 | props | 1 | 13 x 8 x 9 | 175 | 0.7 | Slate 100 |
| Lights_C_02 | props | 1 | 7 x 7 x 32 | 86 | 0.5 | Slate 100 |
| Mega_factory_assembly | bay | 0.68 | 62 x 80 x 95 | 38742 | 62.3 | Slate 81, Stone 12, Ochre 6 |
| Mega_pipes_01-06_assembly | canyon | 1 | 285 x 26 x 16 | 16574 | 54.4 | Rust 75, Stone 16, Slate 4, Ochre 2, AwnRed 2 |
| Steel_refinery_assembly | furnace | 1 | 118 x 174 x 93 | 129110 | 284.1 | Slate 49, Stone 39, Ochre 7, Rust 4, Podium 1, AwnRed 1 |
| Vents_04 | props | 1 | 5 x 4 x 6 | 60 | 0.3 | Slate 100 |
| Warehouse_01-02_assembly | hall | 1 | 136 x 78 x 28 | 29684 | 89.4 | Slate 78, Stone 13, Ochre 6, Podium 2, AwnRed 1, Rust 1 |
| set-Crane | props | 1 | 30 x 7 x 13 | 277 | 1.3 | Slate 100 |

Notes: Mega_pipes_01-06_assembly is 75% Rust by design (the pipes are the piece). Mega_factory_assembly is scaled 0.68 (0.7 gave h 98, over the 96 m cap). Steel_refinery_assembly is 284 KB, the largest, under 600 KB. Barrels_A reads Slate (its Barrel_A material is not red).

## Regenerate

`bash art/hardlight/kit/iz/blender/iz_all.sh [piece ...]` reads `iz_pieces.json`, runs `blender/iz_voxelize.py` per piece (Blender 5.3 headless, pack in `~/Downloads/industrial-zone/`, override with `IZ_PACK`), writes the shapes here and previews to `~/Downloads/industrial-zone/voxels/` (preview needs numpy and PIL for `python3`).
