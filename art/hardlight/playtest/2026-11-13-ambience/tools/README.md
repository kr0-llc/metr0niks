# Ambience capture tools

`values.py` measures the three values of a night frame (sky, skyline haze, facades) as median Rec.601 luma by region, the check
behind the plan's "sky, fog and facade are three readable values" (BOARD.md, District ambience and State skins). Run it on any
capture: `python3 -I values.py ../r2-s4-07-new.png ../r2-s4-07-old.png`. Regions: sky = top 10% of rows; skyline/haze = pixels in
rows 12-40% lighter than the sky median + 30; facades = rows 45-85% of the left 35% and right 30%. A new frame passes when the
smallest gap is over 20 (round 2 and 3 frames: 22 to 45; every old frame: 1 to 9). Needs Pillow only.

Cameras for the `r2-*` captures (cam far, HUD off, `god on; freeze on`, captured with `unity command capture game_view`, not
`capture screenshot`, whose actor lines come out too thick at a size other than the Game view):
- 07: `seed S; level 1; restart`, the level 1 drop-in (on the avenue deck).
- 11: then `level 3; wave 3; boss`, at the drop-in.
- 20: `tp 45 285`, then walker, Bulwark, drone and Elite spawned `at X Z` 19 to 24 m ahead and 3 to 10 m to either side.
- civic: `tp 185 205` (seed 4).
The level 1 district does not change with the raid seed, so seeds 4 and 42 show the same map at 07 and 20. A focus loss pauses a
solo raid: call `HlGame.SetPaused(false)` right before each capture.
