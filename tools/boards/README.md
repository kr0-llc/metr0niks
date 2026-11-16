# Board atlases (tools/boards)

`pack_v0.py` repacks the canon ASSET-042 cuts the boards draw (`art/levels/megacity/canon/kit/cuts`) into two family atlases,
`unity/Assets/Hardlight/Art/Boards/boards-state.jpg` and `boards-commerce.jpg` (2048 x 1024, under 2 MB, never one sheet for both),
and writes `boards-v0.json`: each cut's rect and `ink`, the lines of lettering the packer finds in the cut's pixels (small dark letter
components of one height on one baseline). Run `python3 tools/boards/pack_v0.py` after any change to the cut list.

**These atlases hold the cuts whole, words and all.** The garbled lines ("UMARYG SLOGAN!", "SATISFACION" and the glyph noise) and the
unaccepted English lines are still in the pixels so that `look boardwords on` can show ASSET-042 r2 as kr0 kept it, for his compare. They are
not canon text: the default draw crops them off in engine (`BoardRefs.Cuts` `Pic` and `Bands`), and `HardlightBoardsTests` checks the crop
against `ink` and against the atlas pixels (`Lettering_*`). ASSET-064 replaces this atlas with picture-only cuts.

Excluded cuts (narrative-consistency 2026-11-16): `a-not-ours`, `b-metro-fuel-a`, `b-metro-fuel-b`, `b-titan-flex`, `a-re-education`,
`f-torn-fist`, `b-nutrient`, `b-hacked-skull`. `tests/tools/boards-check.mjs` (in `npm test`) enforces the list, the sizes and the rect ids.
