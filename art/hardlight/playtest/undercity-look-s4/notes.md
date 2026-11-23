# S4 Haze and distance: captures and numbers

Branch `uclook-s4`. Shot with the tour's cameras (C1 to C4: 120 m up, 40 m outside each corner, FOV 60; 27 to 30: the chase pose 21 m behind and 19 m over the mech, FOV 52), FLAT look, 1600 x 900, 4x MSAA, JPG under 400 KB. Night with rain is the default shot (`look night on`, `look rain on`); `-day` files are the same camera by day. X1 and X2 are extras: the north highway from the deck, and the west street looking out. 29 is the rail strip, as in the tour (it never shows the horizon).

## What changed

- **Skyline moved** out of `UndercityKitView.cs` into `Runtime/Dressing/Undercity/UndercitySkyline.cs` (first commit, no change), then rebuilt there.
- **City ring:** 3 depth rows of far-LOD kit towers and megablocks past all four edges, 22, 120 and 270 m from the grid edge (`UndercityRing.RowIn`), heights rising with the row (45 to 95, 95 to 175, 170 to 310 m; the east, the Uplink's side, stands at 55 %), re-coloured gunmetal, standing on a dark ground that now runs 1,250 m out (the far plane is 1,300). One merged mesh per side and row, no shadow, no collider, no sim. 281 pieces. Corner squares are filled (S and N rows run 90 m past the corners). A piece over its row's triangle cap gives way to the next candidate.
- **Monoliths:** 8 huge dark slabs 500 to 850 m out (190 to 450 m tall), with a plinth, a stepped crown and thin sodium and warm white light strips on the two faces toward the city. Strips are in the neon mesh (solid flag), so they cut through the haze. No pink or cyan.
- **Highways:** the overpass deck carries on north and south past the map edge on piers (x 320 to 354, top 15), rising 1:28 north and 1:60 south, with a fork off the north one that peels 16 degrees east and stacks over it. Sodium strips on the outer faces. The ring keeps 12 m clear of them (`HighwayClear`).
- **Fog (`HlLookFog.cs`, `HlStreetFog.shader`):** the Undercity keeps the Foundry's density, start and near cap (a fight at 60 to 100 m reads as before, pinned by a test), with a gentler height falloff (0.05, half every 14 m), a 0.88 cap, teal high and sodium low at night (teal mix 0.7, 30 % darker at night), and a new height-free distance haze (`UcHaze*`: from 140 m, 0.78 max, density 0.0028) so the rows stack as layers even from a 120 m camera. The map-edge thickening runs over 700 m to 0.88. Day keeps 60 % of the haze and edge. Foundry fog is unchanged (haze 0 by default).

## Numbers (ring only, in frustum, one pass; ground excluded)

Whole skyline build: **149,064 triangles, 15 draws** (ground 1, ring 12, highways and monoliths 1, light strips 1), against 22,616 triangles and 1 draw before. Per-mesh sizes in `meshes.txt`. The draw count is the whole build; a station sees fewer.

| Shot | ring draws | ring tris | ring tris total | UnityStats draws / tris |
|---|---|---|---|---|
| C1-high-sw | 12 | 137,987 | 149,056 | 28 / 1,006 |
| C2-high-se | 11 | 117,630 | 149,056 | 8961 / 2,087,206 |
| C3-high-ne | 11 | 117,718 | 149,056 | 8963 / 2,212,672 |
| C4-high-nw | 12 | 137,987 | 149,056 | 8957 / 2,221,094 |
| 27-edge-west | 3 | 12,608 | 149,056 | 8962 / 2,089,902 |
| 28-edge-north | 3 | 22,838 | 149,056 | 8962 / 2,089,902 |
| 29-edge-east | 4 | 24,433 | 149,056 | 8962 / 2,089,902 |
| 30-edge-south | 3 | 23,303 | 149,056 | 8962 / 2,089,902 |
| X1-north-highway | 5 | 54,333 | 149,056 | 8962 / 2,089,902 |
| X2-west-street | 5 | 23,677 | 149,056 | 8962 / 2,089,902 |
| C1-high-sw-day | 12 | 137,987 | 149,056 | 1746 / 2,953,231 |
| C2-high-se-day | 11 | 117,630 | 149,056 | 9037 / 2,293,062 |
| C3-high-ne-day | 11 | 117,718 | 149,056 | 8961 / 2,212,338 |
| C4-high-nw-day | 12 | 137,987 | 149,056 | 8955 / 2,220,760 |

UnityStats columns are dropped: in batch captures they read the previous frame and are not trustworthy. Whole-frame draws and triangles per station were not measured.

## Left open

- The pink and lavender wash over the near city at night (C1, C3, C4) is the ink pass's neon haze (`HlNeonMath.HazeWeight`, `HlInkOutline`), not this fog; S3 or S5 own it. The linear fog colour (`HlLook` night FogColor, purple) also tints lit materials by distance and will fight the teal haze until S3's night key lands.
- The painted sky band (HlInkOutline, S3's lowering) still floats at the horizon in C shots with a pale strip under it.
- Ring and monoliths use the plain `litMat`; once S5's `kitMat` lands, pointing `Emit` for the ring at it gives lit window slots and grime for free. I did not touch the kit near and far Emit lines.
- No lit window slots on ring towers (S5's shader job). Highway decks read thin by day; they are mostly the sodium strips and silhouettes.
