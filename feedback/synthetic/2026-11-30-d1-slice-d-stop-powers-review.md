# Review: District 1 polish slice D, Unknown stop powers (GDD-D224 with (5))

Reviewer, 2026-11-30. One round (kr0 2026-11-23). Branch `d1-stops` at 8ec054d85, diff `origin/main...d1-stops`.
Checked against: BOARD.md plan slice D, GDD-D224 (1) to (5) on origin/main, GDD-D222 (5), `design/prototypes/hardlight.md`, `hardlight-tdd.md`.
Unity tests not re-run; read the hand-off (simtest 2266/3 fail, utest --changed 19 classes pass, npm test pass).

## Verdict

The code matches D224 (5) on vows (Still Water and Glass only, cut bits masked at load, never offered or applied),
the Defector (Expunge records only, Stolen plans dormant), the stall (weapons only, no Malfunction, repair always
1 scrap per 2 armour) and "not Dao's" on screen. No Sim change, no new floats, no clock reads; the stall shuffle still
runs over all nine goods so a weapon's place never moves; save version, code version, `Validate` (still `AllMask`),
`StallBought` and protocol do not move. Two must-fix items, both about the written rule and the docs, not the logic.

## Must-fix (newest problem first)

1. **The stall's stock went from 3 to 1 with no rule saying so.** `Stops.StallGoods = 1` (`Core/Campaign/Stops.cs`),
   the prompt "One weapon on the rack" (`SafehouseScreen.StopText.BazaarPrompt`) and the tests pinning 1
   (`StopsTests` tunables, `HardlightNightBazaarTests.TheStock_IsOneWeaponThePilotLacks...`, the screen test's
   `Cards[1]` inactive). D224 (2) says "up to 3 weapons the pilot does not own"; (5) names the power "a Bazaar weapon"
   but does not change the count; the BOARD plan says "weapons at 2x". The implementer's BOARD note says the D224 text
   is "to be amended by the coordinator", but the (5) amendment on main has no count in it.
   Do: the coordinator either (a) amends D224 (2)/(5) to "one weapon a visit" with kr0's word and adds it to
   `q-unknown-stop-powers-pruned`, or (b) the implementer sets `StallGoods` back to 3 and reverts the prompt and the
   three test lines. Default to (b) if kr0 has not said "one": the plan's fun cap (at most 4 choices) allows 3 weapons
   plus walk on, and one random weapon is often a weapon the pilot does not want, so the stop collapses to repair only.
2. **The build docs now say false things (save behaviour changed without a TDD line).** `hardlight-tdd.md`: the vows
   bullet (line ~316: "ten `VowDef`s", the offer leaves out "only held vows") does not say a load masks
   `CampaignSave.Vows` to `Vows.KeptMask` in the `Campaign` constructor; the weak-points bullet (~312) and the op
   Crackdown paragraph (~182) describe Stolen plans as live and `PlansOffer` as drawing two types; the tests list (~418)
   names the malfunction tests that are gone. `hardlight.md` line ~163 ("up to 3 vows", "its Stolen plans gone") and
   ~164 (VOWS n OF 10). Do: implementer (or architect) updates both prototype docs in this slice: kept set, load mask,
   Stolen plans and Malfunction dormant (code kept, nothing sets `Exposed`), stall stock count per item 1. The GDD
   text stays the gdd-keeper's fold.

## Minor (into the next slice's plan)

1. BOARD slice D text is stale: "Kept: ... Bell, Swarm", Player moment "a wider Perfect", Fun criteria "each of the
   six", and "Open for kr0: ... the kept six powers". Coordinator: four powers.
2. Fun risk: with two vows, a campaign's Chapel choice is spent after two takes; every later Chapel is repair only.
   game-feel (build mode) should say whether the Chapel still feels like a ? reward by op 2, and whether Glass's
   trade-off reads as a power. `VowsTests.TheOffer_DiffersAcrossStepsAndSeeds` now can only differ by card order; check
   it still tests something.
3. Old-save edge: a save paused mid-visit at a Bazaar that bought the weapon on card 2 or 3 now shows the first
   unowned weapon on card 1 (the bought one drops off), so a second buy that visit is possible. Tiny; accept or note.
4. Dead text and code to trim: `Campaign.BuyAtStall` summary (Supply, third slot, malfunction), the `Campaign.PlansOffer`
   comment, `HlGame.TakePlans`, `Stops.BazaarNetPrice`/`MalfunctionOneIn`/`MalfunctionArmor`, the Supply and Slot3
   branches in `BuyAtStall`. Keep the indexes and consts that ride saves.
5. Collection (other owner): VOWS n OF 10 with eight uncollectable cards, and the Stolen plans monster lore pages now
   unreachable. Needs a call: hide cut vows or show them retired.
6. `SafehouseScreen.HeldText` iterates `Vows.All` with `Holds`; harmless today (only `TakeVow` writes the mask, after the
   load mask) but `Vows.Kept` there would make a stray bit impossible to show.

## Tests

Plan's named tests are present: only kept vows offered over 200 seeds (`VowsTests.TheOffer_IsStillWaterAndGlass_Both`),
a save with Iron loads without it (`ASaveHoldingACutVow_LosesItAtLoad`, through a code round trip), goods 7 and 8 never
stocked (`StopsTests`, `HardlightNightBazaarTests`, 200 seeds), Defector one deal (Core and screen). `CampaignTests`
was listed but not touched; nothing in it pinned the cut rules as far as the diff shows.
The 3 simtest failures: `HardlightUndercityMassingTests` M5 has no reference to Campaign, Stops or Vows (map builder
only), and the coop FastForward failure is a timing budget; both unrelated to this diff. Not re-run on main.

## Open questions for kr0

- Night Bazaar: one weapon a visit, or up to three (D224 (2) as written)? Default: three.
- The Collection's eight cut vow cards and the Stolen plans lore pages: hide them, or show them as retired?
