# Foundry kit s2c: does kit on beat kit off? (tech-artist, review mode)

2026-11-20. Read-only on code. Branch `claude/project-thread-udktbq` at `b02854ce` (fix round `fc08c6af`). Captures: `art/hardlight/playtest/2026-11-20-foundry-kit/s2c/` (`kit-off-*`, `kit-slate-*`, `kit-warm-*`, stacked in `c2cmp-*`). Rain and fog are on at night in all of them. Previous verdict: `2026-11-20-foundry-kit-slice-2b-look.md` (kit did not yet beat kit off).

**Canon target (ASSET-079, art canon):** `art/levels/foundry-belt/canon/kit-concept-a-jsr-street-v1.jpg`, `kit-concept-a-jsr-district-v1.jpg` (starred). ASSET-081 is still at review.

**Sim hash:** `git diff -- unity/Assets/Hardlight/Sim unity/Assets/Metr0niks/Sim | sha1sum` = `da39a3ee5e6b4b0d3255bfef95601890afd80709` (no diff) at the start and the end. This review changes no code. **GPU cost is not measured.** Frame time with kit on vs kit off still needs kr0's PC.

## Measurements (whole frame, downsampled to 320 x 180)

"Warm" is the share of pixels where R - B > 30. "Bright" is the share where max channel > 220. "Amber" is the share where R > 200, 110 < G < 200 and B < 120.

| View | off: R-B / warm / bright | slate | warm |
| --- | --- | --- | --- |
| street day | -59.6 / 3.2 % / 2.98 % | -47.2 / 6.4 % / 3.88 % | -26.4 / 13.1 % / 3.80 % |
| street night | -51.1 / 4.0 % / 0.88 % | -39.3 / 6.0 % / 3.65 % | -25.8 / 9.0 % / 3.63 % |
| mid day | -59.8 / 1.8 % / 1.87 % | -44.6 / 7.3 % / 1.98 % | +5.1 / 41.0 % / 1.71 % |
| mid night | -48.3 / 5.9 % / 2.78 % | -38.5 / 6.5 % / 1.58 % | -3.4 / 20.4 % / 1.52 % |
| high day | -25.1 / 26.2 % / 0.06 % | -22.0 / 25.3 % / 0.18 % | -7.6 / 35.4 % / 0.19 % |
| high night | -26.9 / 20.6 % / 0.57 % (amber 0.01 %) | -20.4 / 11.8 % / 3.05 % (amber 1.18 %) | -12.1 / 16.3 % / 3.05 % (amber 1.20 %) |

The glow pixels sampled on `kit-slate-street-night.png` read about (252, 200, 148), which is peach. The target is `#ffa940` (255, 169, 64).

## (1) Slate (kit on, the stored default) vs kit off

| View | Day | Night |
| --- | --- | --- |
| Street 6 m | **Yes.** It has structure: the band, frame, cornice, base and roller doors. The voxel pink and cyan confetti is gone. The walls are the same blue as kit off. | **Yes.** The furnace band and upper window runs make the lane four times brighter in lit share (0.88 % to 3.65 %). The cones now show on the right wall, and the far end has a warm haze. It is still a blue picture. |
| Mid 22 m | **Yes.** Pilasters, aligned window columns, the band and the plated courses read as designed cladding. The rust stickers are gone. | **Mixed, leaning yes.** Ordered window columns and a band beat kit off's blotchy grid. But there is still less lit area than kit off (1.58 % vs 2.78 %), and the slate facade under the night wash is the same royal blue as kit off. |
| High 90 m | **Mixed, leaning yes.** The corrugated ribs read as sheet roofs, not clay tile, and the teeth read. The rib lines are dense, though, almost a dark hatch at 90 m. The roofs are still terracotta-rust where concept A has slate grey. | **Yes, clearly.** North-light glazing on every tooth row: amber share went from 0.01 % to 1.18 %. This is the concept's signature from above. |

## (2) Warm (`look kitwalls warm`: walls `#94775f`, trim `#5e4536`) vs kit off

| View | Day | Night |
| --- | --- | --- |
| Street 6 m | **Yes.** Warm masses against blue doors and a blue street, close to A's split. | **Yes.** The best frame of the set. Brown walls, peach band and window runs, blue doors and street, and warm haze at the end. Nearest to A's street. |
| Mid 22 m | **Yes, with a caveat.** It reads ochre or sand (R-B +5, 41 % warm) because the cream sunlight lifts `#94775f` toward tan. The glow panes are cream on tan, so they have low contrast by day. | **Yes.** Warm brown under the night wash, with lit columns and the band. The pane-to-wall contrast is lower than slate, but the frame reads as a lit factory, not a blue box. |
| High 90 m | **Mixed.** Rust roofs on tan walls make one brown family from above, so roof and wall separate by value only. Concept A separates them by hue (grey roofs, brown walls). | **Yes.** North lights plus warm walls. Same roof-wall merge as by day, softened by the dark. |

## (3) Verdict on `look kit` on by default for the Foundry

**Yes. Kit on now beats kit off, so turn `look kit` on by default for the Foundry.**
- Slate wins or leans yes in 6 of 6 cells. Its one soft cell is mid at night.
- Warm wins in 5 of 6 cells and is mixed at high by day.
- The slice 2b blockers are fixed: north lights from above, window runs at mid, plated courses, line weight 1, and cones you can see.

The gate is unchanged: frame time with kit on vs kit off at 1080p, measured on kr0's PC before the itch build. The fog and glow passes and the kit draws are still estimates (about 0.1 ms and about 35 draws; see the 2b report).

## (4) Slate vs warm, for kr0's pick

**Warm reads closer to concept A.** A's walls are warm masses: brown, rust and greige, with the indigo in the sky, street and shadows. Warm puts it there. Slate keeps the whole frame blue, which is the "wrong way round" read from my 2b report, only better lit.

What is wrong with warm (all fixable without new pieces):
- **Day mid reads ochre or sand, not greige-brown.** `#94775f` under cream sun lands near tan. One tone darker or greyer (around `#86705f`), or a small day desaturation on the kit mass, keeps it out of a Mediterranean read.
- **Roof and wall merge from above.** Rust roofs on warm walls make one brown block. A's roofs are slate-grey corrugated sheet. With warm walls, the roof deck should go slate, with rust kept on the trim and walk ring. That is the other half of my 2b change 2, which landed as walls-only.
- **The glow loses contrast on warm walls.** Peach panes on brown read softer than on blue. This mostly goes away once the glow is true amber (issue 1 below).
- Trim `#5e4536` is far from government red `#e0283c`, so there is no colour-rule risk.

## (5) Remaining issues, ranked by look gained per cost

1. **The glow is peach, not amber.**
   - Measured about (252, 200, 148) against `KitAmber` `#ffa940` (`unity/Assets/Hardlight/Runtime/DistrictView.Kit.cs:46, 201-203`).
   - Likely cause: the emission is `KitAmber * Glow(WinWarm)` times the night gain (`_KitWin` up to 1.8). That overdrives the core, so R clips and G and B keep rising under tonemap and bloom, and the colour washes toward white-peach. This needs an Editor check to confirm.
   - Fix: lower the core gain (or use a deeper core near `#ff8a1e`) and let the night gain feed the halo or bloom rather than the core.
   - Cost: 0 ms. This is the single biggest step toward A's orange strips, and it restores contrast on warm walls.
2. **Roof decks slate, not rust**, for whichever wall colour kr0 picks, and essential with warm.
   - Deck colour role in `Runtime/Dressing/Kit/KitPlan.cs` (deck colours), and the deck strip in `paint_atlas.py`.
   - Also thin out the rib lines at 90 m: fewer ribs, or fade the inner rib lines with distance, so the roof is not a dark hatch.
   - Cost: 0 ms.
3. **Ground pools and the low warm fog are still faint at street level.** The cones show on walls, but the street under the lamps has only small salmon smudges. A's pools are roughly a lane wide and carry most of the street's warmth. Raise the ground-pool alpha and size, check the pool is not lost under the shadow-shape decals, and warm the low fog a little more at the far end. The cost is the same additive sprites as now.
4. **Mid at night lights less area than kit off** (1.58 % vs 2.78 %). Raise the night lit share of window runs on tenement and tower faces (not only hall long faces) to about 60 %, or add a second lit row per floor run. This costs glow-submesh triangles only. It turns mid at night from "leaning yes" to a clear yes for slate.

## Open (needs kr0's PC)

- GPU frame time with kit on vs kit off (1080p and WebGL), and the fog and glow pass ms.
- A moving capture at 22 m and 90 m for rib and line shimmer under line weight 1.
- An Editor check of the glow colour path (issue 1): what the band's final pixel is before and after bloom.

## Proposed wording for the art director (not canon)

"Foundry halls: warm masses (greige-brown) under slate corrugated roofs; amber is the only warm light (furnace band, window runs, north lights), deep enough to stay orange at night."
