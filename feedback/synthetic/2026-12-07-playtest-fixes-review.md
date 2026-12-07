# Review: playtest fixes Q2, Q3, Q5, Q6, Q8 (2026-12-07)

Reviewer, one round. Working-tree diff on `claude/project-thread-oogjk9` against origin/main; source `feedback/synthetic/qa/2026-12-07-main-playtest.md`.
Checks run: `node tests/tools/packs-check.mjs` (21 checks pass); `bash -n` on build-packs.sh, playtest/build.sh, web/build.sh, deploy-firebase.sh (all ok).
Unity not available: Runtime, Sim and test files were read for compile and logic errors. The sim tier is run separately and was not run here.

## Verdict: ok

No must-fix items. Every name the new code and tests use exists and is accessible: `GarageScreen.ActionY/SubY/ColW/ColH/LineTop/LineH`
are `public const`, `ActionButton`, `Ops.FirstLight` (= 1), `Progress.MarkPaid`, `map.Selected/Head/Sub/GivesHead`, the hunt tests'
`Run/Walkers/Plan`, `Mech.Dead/X/Z` and `HlEv.MechHit` B 1 (ram). The const and static-readonly initialisers are legal. No protocol pin is
left at 143: all 8 pins say 144.

## Must-fix

None.

## Should-fix (minor, fold into the next slice)

1. **GDD text for Q8.** `design/gdd.md:107` gives the walker placement rule (beats of 14 to 24 m, 40 m from every camera). The new 60 m
   clearance from living pilots (`Sim/RaidFirstLight.cs:26`, `:280`, `:313`) is a placement rule the GDD does not state. Have gdd-keeper add
   one clause, or log it as a tuning note if kr0 reads it as tuning only. A GDD rule change needs kr0, per CLAUDE.md.
2. **Q8 covers rams only.** `Tests/HardlightFirstLightHuntTests.cs:208` checks only MechHit B 1. The QA run had 6 drones alive as well, and
   the 66 armour may not all have come from rams. Before closing Q8, run one real NEW CAMPAIGN check as the QA note asks.
3. **Q8 in co-op.** With 2 to 4 pilots spread out, `flNearPilot` can leave too few candidates, and `FlWalkersTotal` silently drops below 3
   (`Sim/RaidFirstLight.cs:304`). The test covers solo only. Either accept that, or add a co-op seed to the sweep.
4. **The pill's spawn spot is still a literal.** `Runtime/Ui/GarageScreen.cs:632-633` still create the pill at `new Vector2(135, 296)`
   instead of `MsgPos`. If they drift apart, `:960` re-fits on every Refresh.
5. **The key hint shows a hidden button.** Mid-op, `keyLine` still names FIT through `PartsKeys` (`GarageScreen.cs:942`), while the button
   is now hidden (`:957`). Drop the FIT key from the hint when `!refit`.
6. **The refusal stays after the op ends.** After the op, `:960` moves the pill back to the name's row with the refusal text still in it.
   Clear `msg.text` there unless a result was just written.
7. **A stale kit copy.** `tools/packs/build-packs.sh:13` copies the kit into a worktree only when the kit is missing there. A worktree that
   holds an older bake keeps building with it. Compare mtimes, or always copy when `KIT_FROM` is set, and say so in `tools/packs/README.md`.
8. **Paths with spaces.** In `restore_packs`, `$(printf ... | sort -u)` splits on spaces (`build-packs.sh:34`). The default paths have
   none, but a `while read` loop would be safer.
9. **A duplicate test setup.** The new `TheOrbitCard_OfTheOpInProgress_SaysItsNumber_NotNext` (`HardlightCityMapViewTests.cs:60`) repeats
   the setup of `Resuming_TheOrbitCardSaysInProgress_WithTheStep` (`:93`). Folding the Head and GivesHead asserts into it would save one
   view build.

## Notes

- Q3: the Uplink job line is right for GDD-D265. The other "hold the zone" strings left are First Light or Liberation (`SplashWords.cs:11`,
  `Ops.cs:12`), which correctly keep their zone. The art drafts and research mockups are history.
- The Q6 text "The Krew's first Uplink / The Undercity turns KREW-HELD" matches GDD section 34 and `CityMapScreen.StateWord`.
- Q5 geometry: the pill's centre is at y -306.5, under the part's line (bottom at -248) and inside the shelf (-356). The test asserts both.
- Determinism: `flNearPilot` iterates `Mechs` in order on plan Dist2, and the protocol is bumped. If a First Light golden exists, the sim
  tier will show whether it moved.
- The parallel build's `( ... ) &` subshells do not inherit the EXIT trap, so `restore_packs` runs once, in the parent. `git clean -fd`
  keeps the git-ignored kit and its `.meta`.
