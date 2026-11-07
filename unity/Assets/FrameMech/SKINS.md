# FrameMech skin

One skin, **Breaker**, reused from Hardlight (kr0, 2026-11-07: "just do like 1, maybe reuse the breaker skin from hardlight"). K flips between it and the pack's own camo ("Pack stock"); the target mechs always wear the stock camo. Proposed, like the rest of the lore until kr0 accepts it.

| Part | Colour | From |
| --- | --- | --- |
| Armour plates | dusty pink, dark `#9c5c78` to light `#eea6bc` | `TripoKit.CrewPalettes` "breaker" body, the ramp Hardlight's `GradeCrew` uses |
| Frame, cockpit, weapons | slate, brightened toward `#8a93a3` | the same palette's accent (`#4a5468` to `#8a93a3`) |
| Lights | magenta | the eye and exhaust glow of `art/characters/breaker/canon/turnaround-v1.jpg` |
| Marks (where the pack has orange) | cyan `#7fe3dc` | the cyan graffiti of the canon art |

Lore: `frame.breaker`, `faction.crew`. Looks best in the ink look (1), where the plates sit like the canon turnaround.

How it is made: `Editor/FmSkinAssets.cs` runs a half-size copy of the pack's plate texture (`Plates_M_Khaki_Color`) through the two-colour ramp, so panel lines and wear stay as light and dark; the orange markings take the mark colour. It also makes white copies of the three emissive maps so the skin can recolour the lights. The copies live in `Skins/` (under 2 MB); the pack's own files are only read. They are derived from the pack, so the same licence limit applies: private repository only (see `SOURCES.md`).

Gotcha: the pack's shader is Autodesk Interactive, which reads `_MainTex` and `_Color`, not URP Lit's `_BaseMap` and `_BaseColor`.

The first five skins I made (Krew Pink, Krew Stolen, State Security, State Clinical, Megacorp Gloss) are retired, not deleted: textures in `Skins/_retired/`, captures in `art/frame-mech/skins/_retired/`. Change the colours in `Editor/FmSkinTable.cs`, delete `Skins/Plate_Breaker.jpg` if the ramp or mark colour changed, and run Metr0niks > FrameMech > Build Scene.
