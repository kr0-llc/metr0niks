# Elite walker skin and thinner enemy outlines (build, 2026-11-12)

Source: kr0's playtest of 2026-11-12: "the elite walkers need to have a different skin." and "the outlines are still sort of thick on the enemies." Not seen in a Game view: numbers below, captures need kr0's PC.

## 1. Elite skin (`Runtime/EnemyViews/EliteSkin.cs`, hooks in `EnemyView.Tripo.cs`, `ActorViews.cs`)

- Hull (Tripo): gradient map dark/mid/light = (0.16,0.04,0.08) / (0.55,0.09,0.15) / (0.86,0.24,0.26), `_GradeKeep` 0.1, gain 1.05. The plain walker is a pale grey-white shell with a little red; the Elite is now a dark State-red machine. All three stops pass `HlPalette.IsGovernmentRed`. Replaces the old 1.0/0.93/0.84 warm tint.
- Primitive build (F1): plates `#7a1226`, edges gold `#ffb02e` (EliteTrim), visor/core `#fff0b0` HDR glow (plain lamps stay GovGlow red).
- Added parts under the body ("elite skin", about 11 boxes and one ball, built once): a crest fin (8% x 30% x 62% of hull box) with a gold top line, two shoulder slabs (14% x 40% x 58%, tilted 12 degrees) with gold top edges, gold flank lines, a white-gold visor slit, a lit core ball and a gold brow line. Sizes are shares of the hull's mesh bounds, so they fit the Tripo hull and the primitive body. The crest and slabs sit on top of the 1.3 size, so the silhouette is wider and taller.
- The crate on the back (gold bands on dark) is untouched; the white-gold core is on the chest/visor, the crate on the back.
- Cost: about 12 draws per Elite, no new shader or variant, no per-frame work (built at spawn).
- Open for kr0: visor/brow placement on the Tripo hull is derived from its bounds, not hand-placed; may need a nudge after a look.

## 2. Enemy outline (`HlInkJfa.shader`, `HlInkOutline.shader`, `InkJumpFloodPass.cs`, `InkOutlinePass.cs`, `HlLook.cs`)

Cause: the jump-flood actor line was one global width, 6 px at 1080p, for mechs and enemies alike, thinning only past 60 m (to half at 260 m), so every enemy at chase range had the full brush line.
Change: enemy parts carry `HlLook.EnemyLayer` (bit 9) as well as the actor bit. The mask draws them in a second pass (value 0.6); the flood tags an enemy seed with +0.25 px in x (no extra render target, no format change); the composite reads that and uses `_HlActor.w`.
- Enemies: 3.2 px at 1080p (was 6), thinning from 20 m to 0.55x at 140 m (about 1.8 px). Capped never wider than the mech line. Mechs unchanged (6 px, 60 to 260 m).
- Toggle: `HlLook.EnemyLine` (Inspector on the look object); setting it to 6 restores the old width. FrameMech's pass leaves `EnemyLayer` 0, so it is unchanged.
- Cost: one extra renderer-list draw over the enemy layer in the mask pass; the composite adds one frac and a lerp. Unmeasured, expected well under 0.1 ms.

## Tests

`Tests/HardlightEliteSkinTests.cs`: Elite view owns the Elite materials, the plain walker does not; Elite parts are on the actor and enemy layers; the Elite colours are government red with a non-red core; enemy line is under the cap and under the mech line at 720 to 2160 p and 20 to 120 m.
