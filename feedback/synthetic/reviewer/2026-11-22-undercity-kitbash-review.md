# Review: ASSET-102 undercity kitbash import (branch `district`, 4 commits)

Reviewer, read cold. Verdict: **approve with small fixes** (no blocker). Round 1 of 3.

## Checked and clean
- No change under `Sim/`, `Gen/`, `Net/`, `tests/`, `tools/`. Code diff is 4 Runtime files, an Editor-only folder, one test file, the tests asmdef.
- No new `Resources.Load`. Only `Resources/HlMeshRefs.asset` changed: +15 entries, all `uc-kit-*`. Packs, prefabs and the preview scene are outside Resources.
- `Build_CarriesTheKitMeshesOnly...` is real: transitive `GetDependencies` of HlMeshRefs plus every enabled scene, asserting nothing under `Art/Kitbash/`. It also asserts the preview scene is not in Build Settings. It does not scan other `Resources/` content (fine today).
- `Hardlight.Kitbash.Editor` has `includePlatforms: [Editor]`, so the builder and postprocessor stay out of players. The tests asmdef is Editor-only too.
- `look uckit off`: `Sync(false)` removes only what it filled (reference-equal). `QuarterTurn` sits inside `if (kit != null)`, so off is the old path. `UndercityStale` rebuilds on the flip. `LookProfile` is wired in Set, Get, Describe and SetAll. The test checks the kit key is absent and the renderer count is equal.
- No per-frame cost: `Sync`, `Shipped` (cached) and `QuarterTurn` run per build only. `Banned` allocates a Regex, but only in tests.
- `KitbashPostprocessor.Applies` is scoped to `Assets/Hardlight/Art/Kitbash/` and tested against the handoff's wider "pack_" match.
- `resign.py`: no random, time or uuid. Objects are iterated `sorted` by name and clusters by a rounded key. The only `save_as_mainfile` is `copy=True` into the mark folder, so source blends are never rewritten. I did not re-run Blender, so "two runs, same bytes" is unverified by me.
- `WORDS` in resign.py and `BannedWords` in C# match, whole-word, same separators.

## Findings
1. **Medium - spec numbers disagree.** `art/specs/ASSET-102-undercity-kitbash-import.md` Runs row says triangles "763,524 to 647,502"; the Packs table total says 647,408; BOARD says 648k. Pick one (re-sum the reports) and fix the row.
2. **Medium - "no readable letters" is untested.** The BMS-name test (`HardlightKitbashTests.cs`, `NoImportedNodeMeshMaterialOrPrefabCarriesABmsSignWord`) covers names only, and only the listed 15 words; the geometry check is by eye. It is meaningful for names (it loads real GLBs and prefabs and asserts at least 29 files). Add a note in the spec that lettering geometry is verified visually only, or have resign.py report remaining lettering islands per pack and pin them at 0.
3. **Low - `BannedWords` ships in the runtime assembly** (`UndercityKitbash.cs:15`). Move it, with `Banned`, to the Editor or Tests assembly.
4. **Low - `Shipped` caches an empty table forever** if `HlMeshRefs.Instance` is null on first call (`UndercityKitbash.cs`, `Shipped`). Do not cache when refs is null.
5. **Low - budget drift.** `ShippedKit...` test asserts at most 900 triangles; the TDD and spec say counters 300 and roof clutter 600. Tighten to 600 (300 for Counter) so a regression shows.
6. **Low - provenance and licence.** kr0's quote cannot be checked in `feedback/human/` (project thread only); transcribe it there. The repo now holds the source blends (19 MB) and 27 previews that keep BigMediumSmall-style lettering. kr0 should say whether they stay in git. BOARD line 63 still says to buy BMS Industrial Zone; leave it, but note it next to the originals claim.
7. **Info - GDD/prototype.** `hardlight.md` adds `look uckit` to the console text; build-specific, so it belongs in the prototype spec. Correct. The magenta proposal is labelled "proposal, not used" and is mapped to violet. Right.
8. **Info - 74 MB added to git** (19 MB master GLB). Not a determinism issue; watch repo size.

Replaced-sign list: the Packs and Signage tables are consistent with each other. I did not check them against `report/*.json` row by row.
