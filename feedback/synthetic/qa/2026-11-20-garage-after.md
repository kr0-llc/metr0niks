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

## Round 3 (the look pass)

The captures in `after/` were retaken after these changes, with the same names.

| Goal | What changed | Where to see it |
| --- | --- | --- |
| Crew | Spooky J, Dz33 and Dao are their canon standees (`Resources/Ui/Garage/Crew`). Each is an alpha-tested unlit card that writes depth, so the ink outline draws the cut-out's edge. The card turns to the lens around Y, breathes (1.2%), sways (1.1 degrees), and hops and leans on its tab's beat. The arc tints Spooky J cyan, the screens glow on Dz33, and the desk lamp is warm on Dao. Dao bounces when the register rings. The two unnamed block walkers are gone. The block figures stay as the fallback when the art is missing | `10`, `60`, `61` |
| Crew size | 4.8 m (Dz33 4.15 m), not the 1.8 m in the brief. The bench, rig, counter and props are built for crew this tall beside the 8 m frame; at 1.8 m Spooky J would stand below his own bench top | `60` |
| Weld station | It stood behind the gantry leg, where the lens never saw it (the old block figure was hidden too). It now sits in the open between the frame and the leg: bench at (6.4, 5.2), a low 1.75 m top so his torch meets the work; the sparks stream from his torch point on the card. Dao's register moved off their shoulder | `10`, `60` |
| Card art | Each card is cropped to a band round the part (70% of its height, full width), so the part fills the art box (about 1.6 times bigger) | `10` to `15` |
| Steam | No ink rim; the alpha fades in and out; the mech's vent puffs are smaller and drift back and aside | `60`, `61` |
| Rail rifle | The raid uses the same primitive rail (`ItemViews.Rail`); there is no rail rifle mesh, which is an art gap. Left as in the raid | `17`, `60` |
| POWERS | The holo sits right of the mech (x 450); the frame stays in view | `30` |
| Intro | The garage UI waits 0.6 s and fades in over 0.4 s while the camera pushes in (at once with reduced effects) | `02` to `04` |
| Chinese tags | Not a Linux font problem: `GarageKit.ZhFont` cached the font in a static, and the next Editor play session got a destroyed font back, so it fell back to FREE. It now makes the font again. 自由, 自己人 and 废铁变机甲 show | `60` |
| Feet | The Breaker's soles reach 0.44 m below its origin, so they sat inside the turntable. `GarageMech.PadLift` is 0.6 m, and the feet now stand on the pad | `60` |

Tests after round 3: `HardlightGarageViewTests` 27/27 (new: `UiAlpha`, `CardCrop`, `OnStandee`, `PadLift`, and no walkers beside the standees), `GarageFxTests` 12/12, `HardlightUiBuildTests` 85/86 (BuildStamp, as on main).

## Round 4 (the game-feel verdict, `feedback/synthetic/game-feel/2026-11-20-garage-finish-build.md`)

Main as merged (ddfeffd) did not compile: two `HardlightCollectionTests` fixtures assigned `WaveStats.Kills`, which is now read-only. They now set `KillsDrone`. Pushed first (06cf3138).

| Item | What changed | Where to see it |
| --- | --- | --- |
| GF-6 Longshot | A click shakes the card (6 px, 0.25 s), flashes the stamp pink and plays a soft low Denied tone instead of the UI click. The locked card has a muted grey frame. With reduced effects, the flash only | `82`, `12b` |
| GF-2 fit beat | The clamp lands 0.08 s after the register, inside 0.1 s. More sparks at the mount (buy 48, fit 36), a 0.6 s pink glint, and BOUGHT / FITTED at 26 px with a 1.35x pop | `17a`, `17`, `63` |
| GF-3 title to bay | An ink wipe instead of a cross of two rooms: ink sweeps in from the left (0.16 s), holds, and sweeps out by 0.42 s while the camera pushes in. The UI fades in after it. Reduced effects keep the short fade | `02` to `04` |
| GF-4 NEXT RAID | Dao's card is 0.78x and sits left of Dao, so they and the counter stay in view. With no op picked it is short (300 instead of 520) | `31`, `32` |
| GF-5 POWERS | The holo fill is 0.55 and the cards 0.72, so the bench and the counter read through it | `30` |
| GF-7 floor | Crates with a tarp, a cable coil, a tyre, a jerry can and an oil stain on the bare front-right floor | `60`, `62` |
| GF-7 motion | `62-idle-frames.png` has one frame every 0.5 s over 8 s, no UI. Top left: Dz33's glow and the screens. Top right: the trolley, the neon and Dao. Centre: the turning frame. Bottom right: only the camera drift and the rain; the props themselves are still | `62` |
| GF-1 audio | `63-buy-fit-audio.mp4`, the only clip with sound: a buy at 0.4 s (register, then the clamp 0.08 s later) and a fit at 2.4 s (clamp, ratchet), over the garage bed, with the music muted. It was recorded offline through `AudioRenderer` at 30 fps (`Time.captureFramerate`) with the listener at 0.5, so nothing played on the machine's speakers. The peaks are -5 dB, the mean -24 dB | `63` |

Tests after round 4: `HardlightGarageViewTests` 30/30 (new: the deny shake, the wipe, the line pop, the clamp inside 0.1 s), `GarageFxTests` 12/12, `HardlightUiBuildTests` 85/86 (BuildStamp, as on main), `HardlightCollectionTests` 16/16.

## Still not great (by eye, after round 3)

1. The fitted rail rifle is still the raid's primitive bar. When the turntable swings it toward the weld station, its tip comes close to Spooky J (`60`, `77`). A rail rifle mesh is an art gap.
2. Round 4: Dao's NEXT RAID card now covers Spooky J's bench instead of Dao (`31`).
3. Round 4: the POWERS holo is see-through but still sits over the weld station (`30`).
4. The standees are flat cards: from the slot camera angles you see the cut-out turn to the lens.
5. The report's "nothing banked" toast still covers BACK TO THE GARAGE (`76`, the report screen).
6. The city map lock icons still sit on district names, and SCRAP, BANK and BANKED are still three words.
