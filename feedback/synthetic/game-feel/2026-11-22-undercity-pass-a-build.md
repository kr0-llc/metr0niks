# Game feel: Undercity visible pass, sub-slice A (build)

**Verdict: concerns.** Basis: captures (8 frames, 4 poses, on and off). No 0 on readable, responsive or fair, so no block, but not pass.

- **On beats off at night, clearly** (wave1-night, night-rain): rain, pink and amber pools under the signs, warm stall light at the wall foot. This is the Player moment's night walk.
- **By day, only a little** (insertion, wave1-street): more order and goods (counters, awnings, small signs), but no lit mouths and the frame is still mostly the old pink verticals.
- **Toward canon:** partly. Three sign heights exist on paper, but at the game camera the frame is pink. Canon's amber and violet blades and its glowing shop mouths are the missing beats.
- **Lane open below 12 m:** yes, in every frame. Nothing hangs over the street, and the counters sit at the wall foot.
- **Enemy red lamps and pickups:** unproven. No frame has an enemy or a pod in view.

Rubric (slice): readable 1, responsive 2, satisfying 1, on-theme 1, fair 1.

## Findings

| id | sev | what | change |
| --- | --- | --- | --- |
| GF-1 | med | No enemy or pickup in any capture; the 60 to 100 m red-lamp read is unproven | Recapture wave1 day and night facing the walker at (52, 263) in front of a sign wall, plus one pose with a pod beside stall signs |
| GF-2 | med | insertion-street-on and night-rain-on carry build stamp 2a92b05d (round 1): opaque beige discs dot the street like floor plates | Recapture both poses with round 2. Any disc left = block |
| GF-3 | med | Pink dominates the signs. Crew is 25% of shops, and the old pink verticals stay on top of that | Shop kinds 35/25/30/10 food/repair/bar/crew; blades 6 to 9 m; FieldGain 0.6 to 0.8; favour wall-flat faces the camera sees |
| GF-4 | med | Six pink stall signs at mech height beside the pink OVERCLOCK arrow (wave1-street-on) | Crew pink only in the blade and roof bands; none within about 10 m of a pod spawn |
| GF-5 | low | Roof frame back is a black slab on legs and the dish sits on a black base: it reads as a roof emplacement | Lattice back in lifted Structure grey (canon frame 8); dish base off black |
| GF-6 | low | Day mouths do not glow | MouthGain 0.42 to 0.6; apply DaySignFloor to mouths |
| GF-7 | low | Rain splash rings fill the lane at night | One frame with a live enemy telegraph. If the rings compete, shrink them, tint them down, or fade them near the mech |

## To reach pass

1. Recapture insertion-street and night-rain on the round 2 build, with no discs (GF-2).
2. One day and one night pose with a walker at 60 to 100 m and one with a pod, on and off (GF-1).
3. Retune the colour mix and keep crew pink out of the stall band (GF-3, GF-4).
4. Roof frame lattice (GF-5). GF-6 and GF-7 are tuning, not gates.

## Not checked

Jet-height roofline pose; load and collapse hitch, GPU ms, web frame; chunk falls and flicker in motion; co-op and quality low. No RAG queries run (no Bash). Still needed: art:find 'undercity sign', 'roof frame'; lore:ask 'Undercity market'.
