# Hardlight ink props v3 (ASSET-035)

2026-11-03 · street props for the Hardlight prototype, drafts for kr0's marks; **canon since 2026-11-06** (kr0 keep on the Review Desk): the three `.glb` files and their `-ref.jpg` renders (the vending machine, sign post and pipe run refs are not meshed and not listed as canon). Spec: [`art/specs/ASSET-035-hardlight-props-v3.md`](../../../specs/ASSET-035-hardlight-props-v3.md). Same pipeline as `../README.md`: Gemini 3.1 ink reference on white (13 CU, style-referenced to the v2 rubble pile), then Tripo P2 image-to-3d with texture quality **standard** (220 CU, not detailed: props read small), face limit 4,000, pbr off, delight off, align image, auto size.

**Spend: 738 CU of the 1,500 allowance**: 3 Tripo runs (660) and 6 Gemini refs (78). Three more Tripo runs (vending machine, sign post, pipe run, refs made and kept here) were refused with a 429 rate limit, cooldown 14,520 s (4 h), so they wait for a later session. Scenario project `proj_Qey5XfhNQ5eSm5cbRWQvUR9D`.

| File | What | CU | Asset ids (ref, mesh) | Triangles | Mount |
| --- | --- | --- | --- | --- | --- |
| `ac-unit.glb` | Two wall AC units on a bracket with a duct | 13 + 220 | `asset_B6nRcGdHosgHaAc844NCTSSr`, `asset_58pJFQGgv696tthtTnDHQ5TR` | 3,589 | Upper walls above the mech's headroom, 2.4 m wide, `TripoPart.AcUnit` |
| `skybridge.glb` | Glass and rust-steel box truss tube, one pane smashed | 13 + 220 | `asset_mSS62w4KDnGVZxyJ7eMzMQoq`, `asset_SNY4ZvQGCCz8gK6UtPmJbRff` | 3,549 | Spans an open gap of 8 to 30 m between two walls, stretched to length, 3.8 m tall, `TripoPart.Skybridge` |
| `dumpster-crates.glb` | Dumpster with two crates | 13 + 220 | `asset_4VYbpgCLghJDLCDBTiSwDLNa`, `asset_QV3R51YqeDF6B58sqRoVpqDQ` | 3,816 | Replaces about one wall-foot crate in four, 2.6 m wide, trampled like a crate, `TripoPart.Dumpster` |
| `vending-machine-ref.jpg` | Reference only (pink panel, no mesh yet) | 13 | `asset_SFtFhBajddZ3EePP58EzoanK` | | next session |
| `sign-post-ref.jpg` | Reference only (two pastel signs on a pole) | 13 | `asset_24jGA3uZd8uEBtM4HT5fB14o` | | next session |
| `pipe-run-ref.jpg` | Reference only (pipes and cable bundle on a brick wall) | 13 | `asset_gmqdMwaciXmepSiLaf8kTbXp` | | next session |

Rolling shutters were already procedural (`HlDressing` shutters with graffiti); no model was spent on them.

Raw axes (all `autoSize` normalised to longest side 1.0): AC 0.27 x 0.59 x 1.00, forward +X (code yaw 90 like the torso); skybridge 1.00 x 0.45 x 0.65, long axis X; dumpster 1.00 x 0.63 x 0.90.
