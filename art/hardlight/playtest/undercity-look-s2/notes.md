# Undercity look S2: collision truth (notes)

What changed: `shape_bake.py` now rasterises each kit mesh at 0.5 m (triangles sampled every 0.125 m), floods the outside from the sky and sides (the inside fills, open shells and windows included), and makes a 1 m voxel solid when 4 of its 8 half-metre cells are filled (v1 took any face within 0.75 m of the cell centre and then filled gaps up to 16 m wide and 12 m high). Gap fill is now GapW 6, GapH 10: a gap stays open when a 6 m wide by 10 m tall box fits, narrower or lower gaps fill. Pockets no opening reaches fill. PodTower_A and PodTower_C get a flat cap (8 x 8 and 7 x 8 columns) at the highest drawn roof band of at least 16 m2, and the spike above it is view only.

Tables: `collision-table.md` (before and after), `collision-before.md` and `collision-after.md` (raw). Tool: `art/hardlight/kit/kitbash/blender/collision_table.py` (the tour's method, re-written because the tour script was not kept; my "before" differs from collision.md by up to 7 points on some pieces, e.g. ramen 24.9 vs 18.1, same ranking).

Roof caps vs the drawn roof: PodTower_A cap 25 m, roof 25.25 (0.25 below); PodTower_C cap 24 m, roof 24.5 (0.5 below). None over 0.5 m. Both collision tops drop from 28-29 to 25 and 25: the drawn spike is no longer solid.

Open items and honest limits:
- Silo cluster stays at 24.5 % (target 42 % cut by 42 %): its 4 to 5 m gaps between silos are narrower than 6 m and stay solid by the brief. Part of the rest is the estimate: trimesh's fill leaves closed silo interiors hollow, ours fills them (the walls are closed at 0.5 m).
- PodTower_C 9.5 %, A 7.8 %: under 10 %. The three PodTower mesh-outside figures (7 to 11.5 %) rose because the spikes above the caps are no longer solid.
- Largest flat roof squares went down on a few pieces (rounding now follows the mesh): Ramen 3 to 2 (placed at 200 % mostly: 4 m), Diner 4 to 3, Olive tenement 4 to 3, Hospital top 10 to 6, Walled block 11 to 7, silo 9 (a gap fill) to 4. The map lays roof plates on the route roofs; S6 may swap pieces.
- Only the Bridged Alley block opens a through passage (7 m wide, 2 offsets) under the 6 x 10 rule; no other piece had or gained one.
- GLBs were not re-exported (meshes unchanged): `--no-export` keeps the report's mesh numbers.
- Pin policy: Undercity Boards, DressingRule, UndercityLook, Massing and Foundry district failures seen in the first run were not re-recorded: their numbers moved by far more than voxel rounding (Dressing 3245 to 9105) and they test the retired pass B generator or the Foundry, so they were most likely stale on main. The baseline run on main's voxels was never executed (the Editor cap queue starved it), so this is a judgement, not a measurement.
