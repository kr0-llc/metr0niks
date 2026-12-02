# frame-skins

Paints the FRAME mech skins (`unity/Archive/FrameMech/SKINS.md`): colour-blocked armour plates plus graffiti, stencils or ad decals.

```bash
python tools/frame-skins/make_skins.py                 # all six
python tools/frame-skins/make_skins.py --only Breaker --preview some/dir
```

Python 3.6, numpy and Pillow only. It reads the pack's `Plates_M_Khaki_Color.png` (the pack must be imported at `unity/Assets/Frame_M_BW/`) and writes `unity/Archive/FrameMech/Skins/Plate_<name>.jpg`. The pack's files are only read.

| File | What it is |
| --- | --- |
| `make_skins.py` | The generator. `SKINS` at the top holds each skin's ramps, share of pieces in the second and third colour, mark colour and decal style |
| `export-islands.cs.txt` | The Unity snippet that wrote the island map |
| `plate-islands.png`, `plate-islands.csv` | Which mesh piece owns each pixel of the plate texture (id in RGB), and where each piece sits on the mech. Exported from the pack's meshes in Unity: the pieces are the UV islands of every renderer that uses an `Armor_M_*` material |

How it works: the khaki plate bake goes through a two-colour ramp (so panel lines and wear stay); each piece is hashed into the main, alt or patch colour, which gives the colour blocking; the pack's orange markings take the mark colour; paint chips run along piece edges; then decals are drawn inside the large pieces and clipped to them. The seed comes from the skin name, so a run is repeatable.

If the pack's meshes change, re-export `plate-islands.*` with `export-islands.cs.txt` (its header says how).
