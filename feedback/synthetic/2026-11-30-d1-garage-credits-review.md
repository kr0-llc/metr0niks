# Review: District 1 polish slices B and C, garage polish GF-3/5/6/7 (2026-11-30)

Reviewer, one round. Branch `d1-garage` (head 22f177382), diff `60f9e2508...d1-garage`, against BOARD.md "District 1 polish, Krew and Garage simplify (2026-11-30): plan" (B, C), GDD-D222 and GDD-D223 as on origin/main, and game-feel 2026-11-21-garage-signoff-build. Unity tests not re-run: utest `--changed` 37 classes, 35 green, 2 fixed and green on `--class`; `npm test` green (hand-off). Captures read. No `Sim/`, Core, protocol, save or golden change: no determinism risk. The branch merges cleanly onto origin/main.

## Rules vs D222, D223 and the plan

The code matches both rows: TO METR0NIKS opens the city map in solo with or without an op, BACK TO LOBBY in co-op, the counter button is gone, Dao's tab, menu and garage feed are gone, kr0's line is exact, there is no scrap (`Campaign.MeetDao` is unused), the greeting is once a campaign (it also plays after a Tab skip), one press buys and fits under the refit rule, and there is no Sell. Credits: solo, own step, not a Sweep, first take only; a 20 s roll; Space, Enter, Esc or a click skips it; CONTINUE selects op 2; FEEDBACK opens the form; ? is not swallowed. kr0's names are in kr0's order. The spec `hardlight.md` is updated. No TDD change is needed (views and flow only).

## Must-fix (newest first)

1. **PlayMode `Tests/PlayMode/MenuInputPlayTests.cs:65,79` still finds "DROP IN"**, and the garage button now reads TO METR0NIKS and opens the city map. This change breaks the test. Claim the file and point it at the new label (find the button by its object name, not its label) and at the city map. If the claim is refused, record the red under Known issues on BOARD.md. Either way it must not ride silently to the next nightly.

## Minor (fold into the next slice's plan)

2. Rest stop exception: `GarageScreen.DropLabel`/`OpensMap` keep DROP IN or the rest stop route at a rest stop. That is the plan's default, but D222 (1) says "always opens the city map". The gdd-keeper fold should name the exception.
3. Dead words: `pw.keystabs` ("1 2 3 PARTS, POWERS, SHOP"), `pw.tabnext`, `pw.daosellsmore`, `pw.daosellsline`, `pw.needmoreprice` and the shop keys are still in `en.json`/`es.json`. `GarageScreen.ApplyTab` line 809 still has a branch that can no longer be reached (`GarageKeysTabs`). Trim them.
4. Stale comment: `DaoFeed.cs` header still says "his 30 scrap are HlGame's (DaoGreetTick, Campaign.MeetDao)".
5. `DaoFeed` is built and shown in co-op too. Clicks do nothing there, but the feed is a dead, clickable-looking box. Hide it when `InCoop`.
6. The `GF3` captures show the first build (a 10 px inset), not the outline rim that shipped. Re-shoot `garage-cta*.jpg` in the verify pass.
7. C landed before S3, against the plan's pin. `Arm`/`TakeDue` read `IsDone(FirstLight)`, so the three-step op 1 should still work. Re-check after S3's lost-Uplink restart: a loss followed by a retake must still roll once.
8. City map width at 1280x720: in the captures the map is narrower than the view, with the world visible at both sides. The verifier should compare against a main capture to say whether this change caused it.

## Fun risks

- In the middle of an op, TO METR0NIKS adds a city map step before every mission (START or RESUME, then the splash). D222 accepts this. game-feel's build-mode pass should time the 90 s target from the plan's fun criteria.
- The credits font is all caps, so "kr0", "mushislove" and "my love mhz" render as KR0, MUSHISLOVE, MY LOVE MHZ.

## Open questions for kr0

- The pink 0 on the pink TO METR0NIKS button barely reads (`garage-cta.jpg`). Keep it, or allow a dark 0 rim on pink buttons only?
- Credits: the headings "A GAME BY" (kr0) and "WITH" (the rest) are architect defaults, and so is the "HARDLIGHT RAID" line. Are they right? Should the names keep their lowercase (needs a font with lowercase)?
- Lore: canon `char.dao-mandela` (lines 20, 24) still says he "works the garage counter ... buys scrap, sells parts" and sells at the stall. D222 and D224 (5) make both false. A lore change needs kr0. The plan's narrative-consistency pass (plan mode) left no report.
