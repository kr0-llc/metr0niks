# Review: collection at the tear (I3), ADDED TO COLLECTION (U4), mortar tears boards, kitbash State boards

Reviewer, post-land, 2026-11-23. Commits ca1637db, ef002c03, 96a0a925, cb321963, 53c9b32f (protocol 43). Read cold; no code edited.

**Verdict: pass with follow-ups.** No determinism, desync or double-pay defect found. One process gap is a must: the GDD rule
text now contradicts the build.

## Findings, newest problem first

1. **Must: the GDD rule contradicts the build (ef002c03).** `design/gdd.md:369` still says the cut "joins the collection when the
   mission is banked; a death or a downed pilot banks nothing and loses it." I3 changes that rule. Triage row I3 only says it "reads as a
   rule kr0 wants", and no GDD-D row exists. CLAUDE.md puts "changing a rule in the GDD" under ask kr0 first. Fix: the architect adds a
   Proposed GDD-Dn row (entry at the tear, bonus owed until an extract that re-carries the cut) and puts it on the Review Desk; the
   gdd-keeper folds it once kr0 accepts. Until then BOARD should list it under Open questions, not under Done.
2. **Question for kr0: the bestiary still files at the bank (gdd.md:370).** I3's wording is "collection unlocks", but the change covers
   posters only, so monsters a pilot kills before dying are still lost. Ask kr0 whether I3 covers the bestiary too. Add it to the same
   decision row.
3. **Low: a dev switch is not latched (HlGame.cs:693, `CollectsNothing`).** It reads `raid.Dev.Any` live. Under a solo console, a pilot
   can turn God on, tear, turn it off, and the next frame files those cuts. In co-op `Dev.Used` sticks, so co-op is safe; the solo
   console probably sandboxes the save as well. Fix: latch a raid-level flag the first time `Dev.Any` is true, and add a test for
   God on, tear, God off.
4. **Low: the receipt and the NEW strip can disagree (ReportScreen.cs:153 vs :169).** The receipt counts `LastBonusCuts`, which can
   include a cut filed in an earlier lost raid. The NEW strip shows `NewPostersLastRaid`, which leaves that cut out. Accept this and
   note it, or have the receipt line say "BONUS" rather than "NEW".
5. **Medium: no determinism test for propBlast with boards.** The goldens are unmoved because no golden raid has a board list, so a
   two-sim run (or a replay) with boards plus a mortar landing is untested. `HashPropaganda` covers Down and By, so a live desync would
   show up, but no test catches it before it ships. Add a two-Raid hash-equality test: same seed, boards, a shell landing on 2 boards.
6. **Low (fun): the splash ignores walls and can tear several boards at once.** propBlast is a box-distance test with no line of sight,
   like camBlast. A 1.7 m splash on a paste-up wall can tear several boards in one tick, and each board adds Crackdown. Pay is capped
   at 20, but the Crackdown has no cap here. Ask the playtester to check that a mortar on a paste group is not a Crackdown spike.

## Checked and fine

- **propBlast determinism.** It walks the boards in list order, does multiplies, adds and compares only, runs inside shellImpact after
  camBlast and before the damage loop, never tears a board twice (`Down`), credits a live shooter only and goes through the same
  propTear and PropagandaDown path. HashPropaganda already covers it; protocol 43 and the pins were bumped and the TDD updated.
- **Co-op parity.** Each machine files only `PropagandaCuts(run.LocalIdx)` into its own save, which is not sim state. The FX returns
  early when `e.B != LocalIdx`, so a partner's tear shows no card. No double write.
- **Saves.** JSON saves without PostersOwed read 0, so nothing already collected pays again. Old v15 codes have zero high bits. Validate
  refuses an owed cut that is not collected; older builds refuse new codes that owe a bonus, which is acceptable. A 14-cut mask shifted
  by 16 stays clear of the sign bit, and a test covers it.
- **Bonus.** It pays only in BankExtract, once per cut: `newCuts = cuts & (~Posters | Owed)` and then Owed is cleared. Tests cover an
  extract, a lost raid followed by an extract, and never paying twice. A lost-raid farm earns nothing extra: a filed cut still needs an
  extract that re-tears it, and Posters gates no rule, only the display.
- **Dev raids, rooms and campaigns file nothing** (`CollectsNothing` and `Save.Dev`; tested).
- **Per-frame cost.** `CollectTorn` allocates nothing (NothingBankedNote returns a literal) and saves only when the collection grows. The
  card builds once and is reused; it builds strings and loads BoardRefs only on a tear.
- **Card layout.** The card sits under the monster card and is tested to stay clear of it and the crosshair: 32 px pink on dark, 24 px
  line. A hand-play check is still owed (BOARD).
- **Kitbash.** `Dropped` matches "Prop_State_" only, and a test covers both the prefabs and the preview scene.
- **reference-sim.** No propaganda rules exist in `tests/reference-sim/sim.js`, so there is nothing to compare.
