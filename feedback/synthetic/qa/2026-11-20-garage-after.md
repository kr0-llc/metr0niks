# Garage pass: after captures, fixes and UX notes (2026-11-20)

Garage finish thread, the verifier's hands-on round on `claude/project-thread-j9w4xb` (slices (a) frame tease, (b) animated bay, (c) UI polish, (d) the ASSET-043 cards). Before set and notes: [2026-11-20-garage-before.md](2026-11-20-garage-before.md). Captures: `art/hardlight/garage-pass/after/`, the same names as `before/` plus `12b`, `17a`, `41`, `80`, `81` and `82`.

**How it was run.** The same way as the before pass: Editor play mode on kr0-linux in worktree `../Metr0niks-garage`, muted (PulseAudio off, `audioMasterMute`), a sandboxed campaign with First Light taken and 450 scrap (so the DEV chip shows), 1920x1080 `ScreenCapture`. Buttons were pressed by invoking `onClick`; keys went through Input System state events, released after 3 frames. Captures wait out the 1.2 s push-in (review nit 19).

## Compile and tests

- Both slices compile clean in the Editor (no compile error at any step).
- `HardlightUiBuildTests` 85/86. The one failure, `NoRuntimeType_DeclaresOnGUI` (`Hardlight.Runtime.BuildStamp` has an `OnGUI`), is already failing on main and is outside this branch.
- `HardlightGarageViewTests` 23/23, after one test fix (below). `GarageFxTests` 12/12.
- Full Hardlight EditMode suite on 7f884e5: 3731 tests, 3663 passed, 16 failed, 52 skipped (48 min).
  - The failures are outside this branch's files. The branch changes no `Sim/`, `Core/`, `Net/`, boss, Convoy or skin file.
  - Failing tests:
    - `HardlightBossStagingTests` wave-5 state hash
    - three `HardlightConvoyTests` (an extract, the 90 s decision gap, 11 rests)
    - ten `HardlightJuggernautViewTests` (gorilla gait and lope)
    - `HardlightStateSkinTests` (Spear is not classified for the lens)
    - `HardlightUiBuildTests` BuildStamp IMGUI
  - The branch base is main at 1d4511a7, so these look like failures already on main. They were not re-run on main to confirm.

## What I fixed

| Item | Where | Fix |
| --- | --- | --- |
| Leak test failed 7 > 6 after slice (b) | `Tests/HardlightGarageViewTests.cs` | The chest lamp hangs on the turntable, so the test counted it as a mech; it now counts `Breaker` children |
| 15 new card JPGs had no `.meta` (review 3) | `Resources/HlItemCards/*.jpg.meta` | Committed the metas Unity generated (same import settings as `rail.jpg.meta`) |
| Scrap count-down ticked every frame (review 1) | `Feel/GarageFx.cs` | Keeps `Cue.Gap` by hand, as `UiFeel` does |
| Scroll arrows could take and lose keyboard focus (review 2) | `Ui/GarageScreen.cs` | `Navigation.Mode.None` on both arrows |
| Q, E and 1 to 3 played two sounds (review 12) | `Ui/GarageScreen.cs` | Dropped the extra click; `UiFeel.OnTab` plays the tab cue |
| Glint light stayed enabled into the raid (review 10) | `Feel/GarageFx.cs` | Enabled for a fit, off when the glint ends |
| FRAME strip hid Dz33 at 16:9 and 16:10 (review 5) | `Garage/GarageStage.cs` | `Dz33At` (-8.4, 0, 4.6) to (-6.6, 0, 6.8): back and right; clear at 16:9, 16:10 and 21:9 (`10`, `80`, `81`) |
| Longshot art hard to read (review 6) | `Ui/GarageFrames.cs` | Lighter grey (0.82, 0.81, 0.86, 0.9), hatch alpha 170 to 80, a dark ink stamp on a band at the art's foot, one line (`12b`) |
| Spare trolley ran into the gantry leg, hook in the mech's reach (review 9) | `Garage/GarageStage.cs` | Run ends at x 7.4 (edge 8.4, leg face 8.65); hook strut 3.6 m to 1.8 m, so it hangs above the REFIT BAY board |
| Hazard diamond sat on Dao's head from the front camera | `Garage/GarageStage.cs` | Removed from the right pillar |
| Range pill's first digit hidden under its ink end ("?20 M") | `Ui/GarageScreen.cs` | Label centred, 16 px inside the pill |
| BOUGHT and NOT ENOUGH SCRAP sat on the shelf's bottom ink edge | `Ui/GarageScreen.cs` | The detail stack is packed higher (bars 27 px apart, the action button 44 high); the overlap test still passes |
| No-op NEXT RAID card said CONTRACT (review 16) | `Ui/GarageScreen.cs` | Header empty when no op is picked |
| Dao called "he" in comments (NC-3) | `Garage/GarageCrew.cs` | "they" |
| Slice (b) missing from spec and TDD (review 7) | `design/prototypes/hardlight.md`, `hardlight-tdd.md` | Garage bullet describes the animated bay and beats; section 10 lists `GarageFxTests` |

Review 4 (ASSET-043 drafts in `Resources`): shipped as they are, per kr0's approval of the spend; they go to the Review Desk for marks, and the hatch stays the fallback.

## Before vs after (the before notes' ids)

- **B1, B2 fixed.** DROP IN with no op says CITY MAP and goes straight there (no climb briefing) (`70`, `71`); NEXT RAID says "Pick an op at Dao's counter" (`31`).
- **B3 fixed.** SHOULDER shows a `>` arrow when cards overflow (`13`).
- **B4, B5, B6 fixed.** UPGRADE · 105, NEED 57 MORE and Repair · 87 fit beside FITTED; the error line clears on the next change (`19`, `20`, `21`).
- **B7 open.** The report's "Dev campaign: nothing banked" toast still covers BACK TO THE GARAGE (`76`). It is ReportScreen, outside this slice's files.
- **B8 fixed.** The counter button is named `Counter`.
- **B9 partly.** The rail rifle is still the item-mount stand-in, a long bar of discs. It still reaches the crew figure standing in front of the mech when the turntable swings (`17`, `77`).
- **U1 fixed.** Title to garage is a 1.2 s push-in over a 0.5 s dissolve (`02` to `04`); garage to city map and back is a 0.25 s fade.
- **U2 fixed.** Every part card has art; ASSET-043 in review.
- **U3 to U9 fixed.** The picked card has a pink face, rarity chip, Mk on the card, WORN 60% chip, UPGRADE as a verb, the range pill on the art's foot.
- **U10 fixed.** Spooky J welds at his bench, Dz33 types at her rig, Dao sorts at the counter, each with a portrait on their tab (`60`, `61`).
- **U11 open.** The POWERS holo still covers the mech's head and chest (`30`).
- **U14 fixed.** The REFIT BAY board moved clear of the top bar.
- **U15 open.** SCRAP, BANK and BANKED wording unchanged.
- **U17 open.** City map lock icons still overlap district names (`40`).

## Hands-on and keyboard pass

- Title, CONTINUE, push-in, every tab, buy, fit, upgrade, upgrade with no scrap, repair, Longshot click (soft deny, nothing changes, `82`), city map and back, Esc out to the title, SAVE CODE (COPIED), DROP IN to the map, START op 2, Esc pause, Abandon, report, back to the garage: all work.
- **Keyboard only works.**
  - Arrows move between the slot tabs and the cards; Enter picks a card.
  - Right from the last card reaches the action button; Enter buys. Focus then moves to DROP IN when the button turns into FITTED.
  - Q and E cycle the crew tabs; 1 jumps to PARTS; Esc closes a tab, then leaves.
  - The scroll arrows never take focus.
- Enter on a card picks it and does not buy (the plan said "Enter acts"). It is one more press, and it is safe. Left as it is.

## Still not great (by eye)

1. The vent steam above the mech's shoulders reads as two grey comic speech bubbles (`60`, `32`).
2. The rail rifle mount is a primitive bar that pokes at the crew (B9).
3. The garage UI is already up on frame 0 of the dissolve, so the bar and shelf pop in over the title before the bay arrives (`02`).
4. The POWERS holo hides the mech (U11).
5. The report toast still covers BACK TO THE GARAGE (B7).
6. The crew are still blocky primitive figures beside the inked mech.
7. A crew figure sometimes walks in front of the mech's arm.
