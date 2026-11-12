# Review: dcea1d66 Elite walker skin and thinner enemy outlines (2026-11-12)

Verdict: **pass** (no must-fix). Four should-fix items, all tests or docs. Read from the commit only; nothing was run, no Game view seen.

## Checks
- No `Sim/`, `Core/`, `Gen/` or `Net/` files in the diff (14 files, all `Hardlight/{Ink,Runtime,Shaders,Tests}` plus the note). Look only. No determinism risk.
- Elite only: `ActorViews.cs:299-301` and `EnemyView.Tripo.cs:41,60,75,82` gate every Elite colour and `BuildEliteParts` on `Elite`. Plain walker keeps GovRed, GovPale and GovGlow. Drones and the other kinds are not touched.
- Government red: `Plate` 7a1226 and the grade stops pass `IsGovernmentRed` (test asserts it). Gold 'ffb02e' is the existing EliteTrim; the white-gold core 'fff0b0' is not red and is not crew pink or cyan. Fine.
- Crate: `EnemyView.Carrier.cs` is unchanged except the layer bit. It hangs off the view root at -0.95 R behind the hull, gold on `GovDark`; the Elite plates are `7a1226` and the Tripo dark stop is (0.16,0.04,0.08). Dark crate on a dark hull is the weak point, but the gold bands carry it. The crest sits on top, not behind. Unverified by eye.
- Outline width: mech path is unchanged. Mech mask value is 1, so `JfaInit` gives `at` unchanged and `frac(x)` stays 0.5; `_HlActor.w` is 0 where `EnemyLayer` is 0 (FrameMech `FmInk.cs:46`, ProtofactorMech use `InkOutlinePass` without it), so the shader branch is dead for them. Mechs keep 6 px at 1080p with the 60 m to 260 m thinning. Enemy: 3.2 px, from 20 m to 0.55x at 140 m, capped at the mech line (`HlLook.cs` `Mathf.Min`). C# constants (20, 120, 0.55) match the shader literals (20, 120, 0.55).
- Layer bit 9: grep over `unity/Assets` finds the only layer-mask users are `HlLook` bit 8, `TripoKit.cs:195`, `TripoRig.cs:102`, `FmLooks.cs:78`, `PfLooks.cs:76`, none at bit 9. `TagManager` rendering layers 8 and later are unnamed. No collision. `|=` keeps the Default bit, so lighting is unchanged.
- Coverage: `Make` calls `MarkActorParts` after `BuildWalker/BuildRoster/TripoInit` (`ActorViews.cs:277-278`), so Tripo meshes, primitives, Elite parts, and every roster kind (Bulwark, Sniper, Tick, Boss are added inside `BuildRoster`) get both bits. The lazily built crate sets both bits itself. No enemy pooling found (views are made and destroyed), so there is no recycle path to miss. Tell and mark stay off the mask, as before.
- Other prototypes: Metro Lab and Voxel2 do not reference `HlInkJfa` / `InkJumpFlood` (only the four ink files and `InkLookTests`). FrameMech and ProtofactorMech do, and are unaffected as above. `JfaInit` threshold moved 0.5 to 0.3, which only matters for the new 0.6 value.
- Per-frame cost: no allocations added. `HlLook` per-frame assigns floats; the pass adds one renderer list and one `DrawRendererList`, only when `EnemyLayer != 0`. Skin is built once at spawn (about 12 renderers per Elite).

## Should-fix
1. `Tests/HardlightEliteSkinTests.cs`: no test that a mech never carries `EnemyLayer` (the "mechs keep 6 px" rule rests on this) and none that a plain walker, a drone and one roster kind (Bulwark) do. Add: build each via `EnemyView.Make` and assert every non-tell renderer has both bits; build a mech and assert `EnemyLayer` is 0 on all of its renderers.
2. `Tests/HardlightEliteSkinTests.cs:51-60` and the shader: the enemy-vs-mech width choice (`frac(seed.x) > 0.625` in `HlInkOutline.shader`, the +0.25 in `HlInkJfa.shader`) is tested nowhere. The test only checks `HlLook.EnemyLinePx`, which the shader does not call; the two copies can drift. Add a test that reads the shader source for `0.25` and `0.625`, or a small render test; at minimum put the three constants in one place and have the test assert the shader literals.
3. `design/prototypes/hardlight-tdd.md`: the ink pass now has a fourth JFA pass, an enemy layer at bit 9 and a mask encoding (0.6 and a +0.25 px tag). Add one row; no existing claim is false, but a render assembly change went in without it. Also add the Elite skin line to `design/prototypes/hardlight.md` if the spec lists enemy looks.
4. Fun risk (not blocking): the visor, brow and crest are placed from hull-mesh bounds, so on the real Tripo hull they may float or clip. Ask the playtester or tech-artist for a capture before calling the skin done. Gold edge lines (ffb02e) are the same hue as the crate's bands (ffd34d); if the crate stops reading in the capture, drop the Elite flank lines first.

## Open questions for kr0
- Is 3.2 px the width you want, or thinner? `HlLook.EnemyLine` is an Inspector field; setting 6 restores the old line.
