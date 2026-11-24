# F3 molten glow under `look smog`, 2026-11-24

Package F3 of the megafactory look (`feedback/synthetic/tech-artist/2026-11-24-foundry-megafactory-look.md`, P3). Everything here shows ONLY with `look smog on`
(Foundry, never quality low); with smog off nothing is built and nothing draws, so the game is exactly today's (`HardlightMoltenGlowTests`).

Captured in the Editor on a clean pool project of this tree (`Metr0niks-run-1`), op 2 Convoy on `foundry.json` (`convoy 4242`), chase pitch 5, photo mode, `look night off`,
`look smog on`, audio muted, god and freeze, the same five stations and yaws as the round-3 shots in the folder above. 2560 x 1440, camera source (`unity command capture
game_view --source camera`, so no menu can be in the frame). `HlGame.Instance.SetPaused(false)` before every shot. I read all five PNGs: no menu, no HUD. The "before"
shots are the round-3 `*-smog-on.png` one folder up.

## What changed

- **`Runtime/Feel/HlMoltenGlow.cs` (new), `HlMoltenPass.cs` (new), `Shaders/HlMolten.shader` (new):** one mesh of flat quads, one material, one `DrawMesh` in its own render pass after the
  ink pass (the ink pass paints every depthless pixel as sky and erased the first version's shafts against the sky; the pass is the `ZoneFieldPass` pattern, the shader tests the camera depth
  itself). Four quad kinds: ladle-mouth glow (two bands, white-yellow `#ffd08a` core in an orange `#ff7a1e` band, HDR so the smog-day bloom catches it), a pour (yaw-billboarded stream, two
  bands, streaks scrolling on the sim clock `_HlSkyT`), light-shaft cards, and floor pools.
- **Hot faces:** the four gantry vats (`FoundryLandmarks.VatMouth`, DistrictView.Landmarks.cs), the three furnace tap holes (`FoundryHeroes.TapFaces`), the slag-cart crusts when the level has
  them (`ConvoyLevelDressing.SlagCrustFaces`; four carts at (386,75), (192,146), (236,314), (408,266) on this map, none in the five frames). These three files only list sites; nothing they draw today changes.
- **Pour:** from the lip of the last gantry ladle (the east one, 226, 88), falling to whatever is under it. Spec asked for the pour at the crane hook (230, 14, 66): there is no ladle
  mesh there (only ConvoyView's hook box, which comes down on its own clock), so a stream there hung from nothing. The ladles are the vats on the gallery gantry, which is the crane in the 05 view.
- **Shafts:** four cards (crane hook, the two vat pairs, the slag spill stop), 6 m wide at the source (26 m up) to 20 m at the floor, sodium `#ffc266`, faded by view angle and by distance to
  the lens (so none goes edge-on or fills the lens). The brief's "hall mouths": no hall mouth exists in the data, so they hang from the crane and the gantry.
- **Floor pools: only under a real slag hazard** (`Raid.Hazards`, kind Pour, state Armed): 6 pools on the H1, H2a, H2b, H5, H6 and H7 rects, each 0.8 of its rect, soft and unrimmed (no edge
  line in the shader, 0.5 colour cover). The pool goes the moment its hazard tells, burns or is spent (cover written to the vertex colour on a state change), so it never marks a pool the
  hazard is not about to make and never sits under the hazard's own amber outline and diamond (`HazardFx.cs` untouched).
- **Bloom:** `HlLook.SmogDayBloomThreshold 1.05`, `SmogDayBloomIntensity 0.95` under smog, easing to the night's values with the post blend (`HlLook.ApplyNeon`).
- **Day-gain exemption:** the C# twin `HlLook.KitGlowGain(wt, a, amber, up, smog)` (an always-lit amber pane holds gain 1 by day under smog). The panes themselves are drawn by `HlInkLit`
  (`kDay`, `HlFacade.hlsl`), which F3 does not own: the orange holds by day here because the molten mesh lays its own full-gain hot face over the vats and tap holes. The shader twin is a
  change request on BOARD.
- Quality low: nothing. Web: pools 4, shafts 3, faces 12 (half of 8, 6, 24).

## Frame cost

One transparent mesh, one draw, one render-graph pass (a raster pass on the colour target, plus the depth read the fog pass already pays for). On this map: 22 quads (88 vertices,
132 indices): 11 hot faces (4 ladle glows, 3 tap holes, 4 cart crusts), 1 pour, 4 shafts, 6 pools. Fill is the cost: the four shafts are the biggest quads (about 6 x 26 to 20 x 26 m
at 0.3 cover) and can stack 2 deep at most; the ladle glows are 5.4 x 4.4 m cards. GPU ms: **unmeasured** (batchmode Editor, no profiler capture); the shader is 2 texture reads (depth) and no loops.
Per-frame CPU: a 9-hazard state hash. No allocation.

## Median luma (PIL, 640 x 360; whole frame; sky = top 35 %). The mock is 0.181 (sky 0.180)

| Station | round 3 | F3 | sky r3 / F3 |
| --- | --- | --- | --- |
| 01 depot | 0.218 | 0.220 | 0.189 / 0.191 |
| 03 uplink west leg | 0.220 | 0.223 | 0.188 / 0.189 |
| 05 furnace gate | 0.223 | 0.222 | 0.188 / 0.201 |
| 07 north street | 0.223 | 0.226 | 0.192 / 0.193 |
| 08 readability | 0.214 | 0.216 | 0.185 / 0.185 |

Luma barely moves: the glow is a small share of any frame. The sky at 05 rises 0.013 (two shafts).

## Verdict against the 2D mock (`05-furnace-gate-after-2d-mock.jpg`)

- **Better, not there.** What reads: the two ladles on the gantry now glow (a white-yellow core inside an orange halo) and two wide sodium shafts hang from the crane and gantry into the smog.
  That is the mock's "something here is molten" accent, and it works at 08 too (the ladles glow at 150 m down the street). What does not: the mock's orange haze on the street, the ember
  specks, the bright slag strip and the lit ladle underside are not here (P5, P6 and the open-mouth ladle of F8); the floor pools under the gantry are a soft warm wash you have to look for, and
  the pour from the east ladle is hidden behind the gantry deck in the 05 view (it shows at a street-side yaw, not at this one). The street is still blue and tan blocks: the glow sits on
  a frame that is not dark or sooty enough yet (F2).
- **Could scenery glow be mistaken for a hazard?** The only floor glow is on a Pour hazard's own rect while armed, soft and without a rim, so it can only suggest where slag will land, which is
  true. A hazard's real pool (hard amber outline, diamond) is not touched and the scenery pool vanishes when it fires. The ladle glows, the pour and the shafts stand in the air and are not on any
  floor. One thing to watch: the ladle glow sits over the vats whose slag IS the H1 and H7 hazards (their trigger is the vat), so the east ladle glowing before the trigger is fired does read
  as "this one is live". That is a truthful tell, but kr0 may want the glow to drop when the hazard fires; not wired (ladle to hazard link is positional only).
- **Readability (08):** the crew pink/cyan mech, the red walker at 60 m and the drone at 100 m read exactly as in round 3; the glows and shafts are behind them and far.
- **Not done:** night under smog, quality low, web, GPU ms, the real-light rim from the `HlNeonSpill` pool (spec's optional), tap holes and slag carts are not in any of the five frames.
