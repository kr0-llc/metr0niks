# Review: 2b view helpers (branch `helpers`, c36feda + c818446)

Verdict: PASS, with four non-blocking nits. No compiler was available; this is a read-through.

## Compile
- Brand and PrimitiveMeshes are in `Hardlight.Runtime` (asmdef Hardlight.Runtime). The callers in `.Feel` and `.Ui` see the parent namespace, so no new usings are needed. The only other `Brand` is a private property in the Legacy NetPoc assembly, so there is no clash.
- Removed `quad` in CreakFx and GroundTells, with the `Quad()` builders and the OnDestroy lines: no references remain (grep clean).
- HlPodFx, HlPowerFx.Hand, ItemFx, PolishFx and HlBursts have no remaining `Destroy` of a cached mesh.
- Const concatenation in Brand compiles. The interpolated-hole expression in ReportScreen:67 is parenthesised, so it is fine.
- HardlightBrandTests: the Hardlight.Tests asmdef references Hardlight.Runtime and Hardlight.Ink. `Hardlight.InkKit.Ink.Pink` exists (Hex("ff4f9a")), so the test compiles.

## Pixel identity
- The brand strings are byte-identical in Comms, ReportScreen, TitleScreen and HlBursts. Pink is parsed the same way as `HlPalette.Hex`.
- GroundQuad: same 4 vertices, same 6 indices and RecalculateBounds as both old builders. Neither old builder set UVs or normals. Nothing mutates it: GroundTells' fan is a separate `Sector` mesh, and there is no `.mesh`, `.colors` or `MarkDynamic` on the quad.
- Primitive meshes are the same built-in assets as before.

## Lifetime
- No old OnDestroy destroys a shared mesh. The GroundQuad `HideAndDontSave` flag survives scene loads, and the `!= null` checks in `Get` and `GroundQuad` cover a destroyed mesh. With no domain reload the static survives and is still valid.
- Nit 1, `PrimitiveMeshes.cs:25`: with domain reload on, an Editor session leaks one 4-vertex mesh per reload, because HideAndDontSave objects are never auto-destroyed. This is harmless.

## Text keys
- PartnerCard: title, state and dist keys cover every input, and no other writer touches those Texts. Shown text is identical.
- LoopHud: `ContractStrip` is a separate Text, so the stripKey -1 shortcut is safe. The chip, keep, timer and pod keys are complete. A frame-for-frame difference can occur in only one case.
- Nit 2, `LoopHud.cs:104`: the strip key rounds `Breather` as a double, while `{:0}` formats the float at 7 digits. At x.4999998 or similar the text could lag one frame. Same for the pod `T*10` key at line 164. This is negligible, but it is not strictly identical.
- Nit 3, `LoopHud.cs:104`: the strip key packs `Breather` without masking, so a Breather of 4096 or more would collide with the `e` field. Not reachable at current values.

## Allocations
- No new per-frame allocations. The `"Pilot "+(p+1)` concatenation in PartnerCard predates this change.

## Scope
- Every changed file is in the 2b claims plus the two new files and the new test.
- Nit 4: the plan lists `HlUi`/`InkUiArt` builder adoption and the FlagView, HlFeelHud, HlPodHud, HlBlackoutFx, NetsightScreen, NetsightArt and ItemInfo files. None were touched, so 2b is partial. Say so on BOARD.md.
