# FrameMech skins

Seven skins, K cycles them (kr0, 2026-11-07: "include all the skins"). Breaker is the first and the default, reused from Hardlight; the rest come from the faction pages of the lore bible. **All proposed**: nothing here is canon until kr0 accepts it. The target mechs always wear State Security, so the pilot's skin stands out.

| Skin | Lore | Plates | Marks | Lights |
| --- | --- | --- | --- | --- |
| **Breaker** | `frame.breaker`, `faction.crew`: Hardlight's crew palette (`TripoKit.CrewPalettes`), canon art `art/characters/breaker/canon/turnaround-v1.jpg` | dusty pink, `#9c5c78` to `#eea6bc`; frame and weapons slate (`#4a5468` to `#8a93a3`) | cyan `#7fe3dc` | magenta |
| Krew Pink | `faction.crew`: the Krew's brand pink and cyan | pink `#e0407f` | cyan | cyan |
| Krew Stolen | `faction.crew`, `place.chop-shop`: a stolen mech stripped and rewired for a night raid | dark slate `#2b303b` | pink `#ff4f9a` | pink |
| State Security | `faction.government`, `enemy.enforcer`: the State's units turn red on dark gunmetal (LORE-D1) | red `#b01e28` | black | red |
| State Clinical | `faction.government`: clinical white, blue and sodium orange are the State's districts | white `#e4e9ee`, semi-gloss | blue `#2f6fd6` | sodium orange |
| Megacorp Gloss | `faction.megacorps`: ads in glossy cyan and magenta | cyan `#1cc4d6`, high gloss | magenta `#ff2fb0` | magenta |
| Pack stock | The pack's own camo, set by the look (1-6) | by look | | |

How they are made: `Editor/FmSkinAssets.cs` runs a half-size copy of the pack's plate texture (`Plates_M_Khaki_Color`) through a two-colour ramp, so panel lines and wear stay as light and dark; the orange markings take the mark colour. Breaker uses Hardlight's own ramp; the other skins give one plate colour and the ramp is a darker and a lighter step of it. It also makes white copies of the three emissive maps so each skin can recolour the lights. The copies live in `Skins/` (about 6 MB); the pack's own files are only read. They are derived from the pack, so the same licence limit applies: private repository only (see `SOURCES.md`).

Gotcha: the pack's shader is Autodesk Interactive, which reads `_MainTex` and `_Color`, not URP Lit's `_BaseMap` and `_BaseColor`.

History: the first five skins were made on 2026-11-07, cut to Breaker alone when kr0 asked for "like 1", and restored the same day when kr0 asked for all of them.

Change a colour in `Editor/FmSkinTable.cs`, delete the matching `Skins/Plate_*.jpg` if its plate or mark colour changed, and run Metr0niks > FrameMech > Build Scene.
