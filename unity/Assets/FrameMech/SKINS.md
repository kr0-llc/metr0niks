# FrameMech skins

Paint jobs for the FRAME mech, taken from the lore bible. **Proposed**: nothing here is canon until kr0 accepts it (art and lore stay kr0's calls). K cycles them in the scene; the target mechs always wear State Security, so the pilot's skin stands out.

| Skin | Lore | Plates | Marks | Lights |
| --- | --- | --- | --- | --- |
| Krew Pink | `faction.crew`: the Krew's brand pink and cyan | pink `#e0407f` | cyan | cyan |
| Krew Stolen | `faction.crew`, `place.chop-shop`: a stolen mech stripped and rewired for a night raid | dark slate `#2b303b` | pink `#ff4f9a` | pink |
| State Security | `faction.government`, `enemy.enforcer`: the State's units turn red on dark gunmetal (LORE-D1) | red `#b01e28` | black | red |
| State Clinical | `faction.government`: clinical white, blue and sodium orange are the State's districts | white `#e4e9ee`, semi-gloss | blue `#2f6fd6` | sodium orange |
| Megacorp Gloss | `faction.megacorps`: ads in glossy cyan and magenta | cyan `#1cc4d6`, high gloss | magenta `#ff2fb0` | magenta |
| Pack stock | The pack's own camo, set by the look | by look | | |

How they are made: `Editor/FmSkinAssets.cs` repaints a half-size copy of the pack's plate texture (`Plates_M_Khaki_Color`): the khaki keeps its panel lines and wear as light and dark, the orange markings take the mark colour. It also makes white copies of the three emissive maps so each skin can recolour the lights. The copies live in `Skins/` (about 5 MB); the pack's own files are only read. Because they are derived from the pack, the same licence limit applies: private repository only (see `Packs/SOURCES.md` of the pack, `SOURCES.md` here).

Gotcha: the pack's shader is Autodesk Interactive, which reads `_MainTex` and `_Color`, not URP Lit's `_BaseMap` and `_BaseColor`.

Change a colour in `Editor/FmSkinTable.cs`, delete the matching `Skins/Plate_*.jpg` if its plate or mark colour changed, and run Metr0niks > FrameMech > Build Scene.
