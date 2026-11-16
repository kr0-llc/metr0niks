# Reviewer: Hardlight UI S4 (match the 11-16 canon), round 1

Date: 2026-11-16. Branch `ui-redesign`, diff df045f1e..23bc9025: report 16229e6d, views 6791a96a, tests dc824af8, feel fb3d1900, implementer and juicer notes 7698ad6f and 23bc9025.
Read against: BOARD.md "Hardlight UI S4: match the 11-16 canon (architect, 2026-11-16)" items 1 to 5, its Tests, Player moment, Fun criteria, Juicer line, claims and both notes; the narrative report `narrative-consistency/2026-11-16-hardlight-ui-s4.md`; the canon frames `art/ui/canon/{report-receipt-v1, report-destroyed-v1, garage-bay-v1.jpeg, garage-shelf-v1, garage-powers-v1, hud-v1, netsight-v1}`; GDD Economy, Death and the climb, Netsight, Interface; `design/prototypes/hardlight.md` (Menus, garage and HUD screens); LORE-D7, LORE-D8.
Not run in Unity. I read the code, traced every scrap path in `Sim/` and `Core/Campaign` against the receipt, checked `CatchCount` against the Sim's Blackout and Decoy code, followed the 3D camera through every phase change, and measured the new labels against the shipped TTFs (hmtx advances, `Resources/Fonts`).

**Verdict: changes requested.** The slice is close to the canon frames, and it stays in views only: Sim, Core, Gen and Net are untouched. The title loop is built safely and will ship. Two must-fix items. The receipt's BANKED shows the whole bank, not the raid's take, so the lines never add up to it on screen. The test that should have caught this checks the arithmetic of numbers the test itself picked.

## Rules and determinism

- No rule is ported, so `tests/reference-sim/sim.js` does not apply. `git diff --stat df045f1e..23bc9025 -- unity/Assets/Hardlight/Sim unity/Assets/Metr0niks.Core unity/Assets/Core unity/Assets/Hardlight/Net` is empty. The feel layer only reads the screens' public hooks and moves transforms, alphas and sounds.
- `NetsightView.CatchCount` matches the Sim. Blackout uses 24 m on x/z, alive and not dropping, the same test as `Raid.updateBlackouts` (Raid.cs:491). It also counts a sniper mid-hop, which the Sim catches when it lands, and the Juggernaut, which resists but is still shut off. Decoy uses 60 m (`DecoyFor`, Raid.cs:477). Only drones, walkers, ticks and Bulwarks call `DecoyFor` (RaidEnemies.cs:155, 263; RaidTick.cs:44; RaidBulwark.cs:84), so `DecoyLures` excluding Sniper and Boss is exact.
- Scrap sources: `Mech.Scrap` changes only at the cube pickup (RaidWorld.cs:252, written to ScrapKills or ScrapCollapse), the contract pay (RaidPods.cs:195, ScrapContract) and the revive (RaidRevive.cs:33, ReviveSpent). `Campaign.Advance` banks `res.Scrap`, clamped to `MaxBank` (1,000,000), and the crate adds no scrap. So Kills + Spans + Contract − Revives equals the carried scrap and the bank delta. The pure `Receipt` is right. Its display is wrong (M1).
- The 3D camera: `HlGame.CameraFor` turns it off only in `Phase.Title` while `CoversScreen` holds. Every other menu phase (Garage, Splash, Report, Lobby) runs `CameraFor` and turns it back on. `Phase.Raid` forces it on every frame (HlGame.cs:287). Every path I traced comes back: co-op (`OpenLobby` sets Lobby, `StartNetDrop` sets Raid), the dev console `restart` (`DropIn`), `scenario` (runs in Raid), a dev raid's report and Abandon. The `AudioListener` sits on the camera's GameObject, not on the Camera component, so UI sound keeps playing while the camera is off.

## Must fix

**M1. BANKED shows the bank balance, so the receipt never adds up on screen.**
- Where: `ReportScreen.Open`, Runtime/Ui/ReportScreen.cs:120-122: `from = g.BankBefore; to = s.Bank; ... bank.text = ShownBank.ToString()`. `Tick` and `Skip` (lines 267-274) write the same value.
- What the player sees: with 100 already banked and a raid that carried 39, the lines say 31 + 6 + 2 and BANKED counts 100 to 139. In canon `report-receipt-v1`, BANKED 39 is the sum of the lines. The plan's fun criterion is "its lines sum to BANKED".
- Fix: count BANKED from 0 to `to - from` (keep the `ShownBank` name or rename it to `ShownTake`, and keep the count ticks). If the running total matters, put one small "BANK 139" line under the receipt or leave it to the garage's scrap chip. The juicer's `BankText` pop does not care which number is shown.
- Test: in `HardlightReportReceiptTests`, open a receipt with bankBefore 100 and bankAfter 139, call `Skip()`, and assert the BANKED text is "39" and equals `ReportScreen.Sum` of the shown lines.

**M2. `Receipt_LinesSumToBanked` checks the test's own numbers, not the rule.**
- Where: HardlightReportReceiptTests.cs:47-61. The test passes `bankDelta = 55` after it set the stats to 31 + 6 + 18, then asserts `Sum == 55` and `Total == 55`. `Total` is the argument handed back. The guest half does the same with 24. Nothing ties the lines to what the Sim carried or the bank received, and nothing reads the text on screen, which is how M1 got through.
- Fix: pin the rule end to end. (a) Run a raid through the Sim paths: drop scrap cubes from both sources next to the mech and tick until they are picked up, pay the contract, and in a 2-player raid pay one revive. Then assert `Sum(Receipt(Snapshot(raid, slot))) == raid.Mechs[slot].Scrap` for both slots. (b) Run `Campaign.Advance(raid, slot)`, open the `ReportScreen` with the real `BankBefore` and bank, `Skip()`, and assert the BANKED text equals the sum (this is the M1 test). Keep the pure cases for the floor, crate and revive lines.

## Should fix

- **S1. Errors on the POWERS tab are invisible.** `PickPower` and `UpgradeNet` write to `msg` (GarageScreen.cs:441, 451, 571), and `msg` is a child of the shelf `Panel` (line 174), which `ApplyTab` hides on POWERS. A refused `SetHand` or `UpgradeNet` says nothing. Before S4 the fold sat over a visible shelf. Fix: give the holo its own error line (under `bwLine`, e.g. y -178 inside `handPanel`, 22 px, pink) and route `Done` to whichever line is visible. Test: open POWERS, force an `UpgradeNet` error (bank 0, button made interactable), and assert the error text is `activeInHierarchy`.
- **S2. The destroyed card's KEPT line wraps out of its box.** `kept` is 920 x 50 at 34 px (ReportScreen.cs:93). "KEPT: every part you owned, every upgrade and unlock, 142 banked scrap" measures 911 px in Patrick Hand SC before the `<b>KEPT:</b>` bold, and 940 px with a five-digit bank. It wraps to two lines, and with `VerticalWrapMode.Overflow` it spills about 40 px each way onto the LOST line above and YOU REACHED below. LOST also wraps to two lines (1131 px) whenever a crate item is named. Fix: make `kept` 920 x 90 like `lost`, and move `reached` to y -110 and the button to -270 (the card has the room). Or drop KEPT to 30 px. Add a test that measures each destroyed line's preferred height (`Text.preferredHeight` with the box width set) and asserts it is no taller than its box, for bank 12345 with a crate item.
- **S3. A dev raid prints a receipt that does not add up.** `EndDevRaid` banks nothing (HlGame.cs:228-240), but `Open` still prints Kills, Spans and Contract lines, BANKED 0 and PAID. That also happens when the dev raid ended in a death, because `LastWasDeath = false` there. It is dev only, but it is the one path where the lines and BANKED disagree by design. Fix: in `Open`, when `Sum(rc) != rc.Total`, hide the PAID stamp and add one line "Dev raid: not banked" with the value `−Sum`, so the receipt still adds up. The M2 test covers the normal path. Add one for this.
- **S4. YOU REACHED LEVEL n reads the pilot's level, not the raid's.** `DestroyedLines(snap, g.LevelBefore, ...)` (ReportScreen.cs:116). In co-op a pilot can play a lower lobby level (HlGame.cs:258 keeps the own level on extract). Then the card names a level the pilot never played. Fix: add `Level = r.LevelNo` to `Snap` in `Snapshot` and use it. Test with a 2-player raid at level 2 and `LevelBefore` 3.
- **S5. The boss bar sits lower than canon and leaves an empty band above it.** `BossBarPlace.TopFromTop` is still 222 (BossBarPlace.cs:12), sized for the old top line. While the bar is up, `HlHud` now hides the top line (HlHud.cs:826), so 222 px sit empty over JUGGERNAUT. In `hud-v1` the name is at y about 30 and the beat at about 130. Fix: dock the bar at about 24 px from the top while `underBar` holds (`BossBarPlace.TopY` takes a `topLineHidden` flag). Keep the column-avoid search as is. Extend `Hud_BossBeatUnderBar_NotTopLine` to assert the bar's top is within 40 px of the canvas top in the boss phase.
- **S6. The garage plate is a video frame, not the canon plate.** `ApplyBackdrop` loads `TitleBackdrop.GaragePoster` (GarageScreen.cs:243). Open question 6 asks kr0 to compare the live bay with the canon `garage-bay-v1` plate. A RawImage with no `AspectRatioFitter` also stretches at 21:9 and 16:10. Fix: ship a 1920 x 1080 crop of `garage-bay-v1.jpeg` (under 2 MB) as `Resources/Ui/Garage/plate`, and add an `AspectRatioFitter` (EnvelopeParent) as the title backdrop has. Or say in the BOARD note that the comparison uses the loop's poster.
- **S7. Fun risk: BANKED lands after 3.5 s.** `CountTime` is still 3.5 s, and the juicer starts the count only once BANKED prints (about 0.4 s in), so the total settles near 3.9 s. The fun criterion is "readable in 3 s". The lines are readable sooner, and a click skips the count, so this is a judgement for game-feel. I would set `CountTime` to 1.5 s for a receipt (the number is small now, after M1). Flag it in the game-feel brief.

## Low and nits

- Overlaps measured at 1920 x 1080 (the canvas is Expand, so 16:10 and 21:9 only add margin; no piece is cut). Shelf: `line` [92,140] over `Chips` [70,98] by 6 px (the S3 nit, still there); `msg` [-140,-112] under `action` [-110,-46], 2 px apart; `upgrade` and `repair` at x 805 to 955 run 15 px past the shelf's right edge (940). Boss: the JUGGERNAUT label box [-2,48] over the track [44,78] by 4 px. Holo: the hint with NEW third slot and a 3-digit price measures 820 px in a 780 px box and wraps onto `costLine`. Scrap chip: "12345 SCRAP" is 196 px in a 200 px box, so six digits wrap. All of these are cosmetic. Fix them in the capture pass.
- The receipt's dotted leader runs the full row width under the words (`Leader`, ReportScreen.cs:73). In canon the dots fill only the gap between the label and the value. Size it from the label's `preferredWidth` to the value's left edge, or leave it for the tech-artist.
- The cast list sits at a fixed `CastTop`, and the condition tag at a fixed `ConditionTop` (-386). With three rows (1, 2, R) that leaves an 84 px gap above the condition tag. Ride the tag up with `LayoutCast`, as the comms card rides with the effects.
- `HlGame.SetBackdrop(Loop)` at the title shows the poster but never calls `Begin`. A reduced-effects toggle on the title keeps the poster until the title is shown again (`Show` skips `Begin` while `FallbackReason` is set). Both are dev or Settings edges. Call `Backdrop.Begin()` from `SetBackdrop` when `Phase == Title`, and from the Settings close.
- `TitleBackdrop.Begin` with a missing poster leaves the `Image` GameObject inactive, and a VideoPlayer on an inactive object will not prepare. Set the GameObject active before `Prepare()`.
- If `run.Raid` is null at boot, `HlGame.Update` returns before `CameraFor` (HlGame.cs:281), so the camera stays on under the poster. That costs only performance. The verifier should check that the first title after launch runs with the camera off.
- `UiFeel` finds the garage with `GetComponentInChildren<GarageScreen>(true)` (the juicer flagged it). Add `HlGame.Garage` the way `Report`, `Title` and `Pause` are exposed.
- The crate line says KEPT even when the item was already owned (`SalvageRules.Apply` returns false, nothing new). This is rare. Consider "Salvage crate: X · ALREADY OWNED".
- Outside this slice, still on screen: `TipNudges.cs:94` "A boss. Aim for the glowing weak points" says "boss" in a player string (LORE-D8). One line in a file nobody has claimed. Hand it to whoever claims TipNudges next.

## Canon closeness

- **Receipt** (`report-receipt-v1`): very close. Paper, torn foot, title, sub line, dashed rules, dotted lines, BANKED with a gear, cyan PAID tilted, pink BACK TO THE GARAGE and dark SAVE CODE beside it. Chunks and Pods are dropped as planned, and the header is KREW GARAGE. Apart from M1, BANKED shows the wrong number.
- **Destroyed** (`report-destroyed-v1`): close. The State red stamp, the three lines, LEVEL for RAID (open question 3), NEW CLIMB inside the card. S2 is the only layout risk.
- **Garage shelf** (`garage-shelf-v1`): close. The scrap chip, three crew tabs with one open and pink, SAVE CODE, the six slot tabs, cards with art or hatch, the detail column, the change chip and DROP IN above the shelf on the right. The action button sits inside the shelf rather than hanging below it, which is fine. BACK top right is extra (S3).
- **Powers holo** (`garage-powers-v1`): close. Cyan rim, see-through teal, the title, four cards with key caps, the Mk and cost line, Supply dim with FROM A SALVAGE CRATE (NC-7), the hint line. The extra `costLine`, `bwLine` and the UPGRADE button make it about 360 px tall against canon's 310. That is acceptable.
- **HUD** (`hud-v1`): close. No panel, three outlined bars with numbers, ten segments, ▼ markers with keys, the cast list with caps and cyan costs, the scrap gear top right. The boss bar sits too low (S5). The reticle is untouched (`Hud_ReticleUnchanged`).
- **Netsight** (`netsight-v1` r2-a): close. The header card, the bar with markers, the big cards bottom centre with n INSIDE in pink, the controls card bottom left, the L · LEGEND cap right, solo YOU.
- **Title**: not compared frame by frame. The poster is the canon loop's first frame. The verifier's player check stands.

## Title loop: lifetime and shipping

- The clips ship. `Resources/Ui/Title/TitleLoops.asset` references both VideoClips by GUID, so a player build pulls them in from `Art/Title`, as `HlMeshRefs` does for meshes. `Title_ClipsLoad_NoAudioTrack` loads them through `TitleLoops.Get()`, so moving the asset out of Resources would fail a test. The importer has `targetSettings: {}`, so there is no transcode and VP8 plays in software on all three desktop players. The cost is about 11 MB of build size.
- Lifetime is sound. Each `Begin` makes one RenderTexture. `StopPlayer` stops the player, clears `targetTexture`, swaps the poster back, then releases and destroys the RenderTexture. It runs on `Show(false)`, `Set`, fallback and `OnDestroy`. The `errorReceived`, `prepareCompleted` and `started` handlers are added once in `Attach`. The 2 s timeout is safe: once `isPrepared` is true, a slow `started` cannot trip it.
- Reduced effects, batch mode, an error, a missing clip or a timeout all keep the poster. Sound is not involved (the clips have no audio).

## Feel layer (juicer)

- Reduced effects keep every sound and drop the feed, slams, shakes, flicker and scan, with 150 ms fades on the same beats (`FeedOffset`, `Shake`, `TabOffset`, `HoloAlpha`, `HoloScan` all return still values when reduced). Nothing blocks input. The report buttons sit outside the receipt's CanvasGroup, the destroyed card's group stays interactable during its fade, and the holo stays clickable through its flicker. `EndReport` and `EndGarage` reset every offset, alpha and scale. Nothing waits on or changes Sim state.
- The PAID sound is always the confirm. That matches the stamp always saying PAID (deviation 4).

## Deviations listed by the implementer

1. The clips in `Art/Title` behind `TitleLoops.asset`: accepted. They ship (see above), and `npm test`'s 2 MB rule for Resources is the reason. The architect should write it in `hardlight-tdd.md` section 6.
2. `Ui/EffectsRow.cs` (`EffectChips.Top` -250 to -420), outside the claim: the move is needed (the panel is gone and the cast list fills -196 to -376), and the change is one constant. No other S4-era thread claims EffectsRow on BOARD.md. Accepted. The test-only edits in `HardlightGarageViewTests` (NC-2) and `HardlightSalvageViewTests` (NC-7) only change words. The `HardlightOverclockFeelTests` edit replaces literals with `LoopHud.ChipAt` and `PartnerCard.At`, which makes the test stronger. Accepted. The juicer should acknowledge it, since it is the juicer's file.
3. The comms card riding up (`TopFor`), with the worst case ending at y 606 with two effects: accepted. The plan's bound of 560 is stated for one effect, and `Hud_TopLeftStackBound` tests exactly that. Change the plan text to say "one effect".
4. PAID is always PAID: matches canon.
5. Docs left to the architect: correct per the claims. See below.

## Tests

- Good: `Netsight_CatchCount_RadiiAndIgnores` (GDD table with dead and ignore cases), `Garage_TabsCrewNames_OneOpen`, `Garage_PowerClick_SwapsThroughPickPower`, `Title_LoopStopsAndReleasesOnHide` (checks the RenderTexture is destroyed), `Title_PosterFallback_...` (pure `KeepPoster` plus a live timeout), `KeyMap_LegendDefaultL_Remaps` (with swap), `Hud_BossBeatUnderBar_NotTopLine`, `Receipt_NoChopShop` (self-test plus a source scan), and the 17 juicer rules.
- Weak: `Receipt_LinesSumToBanked` (M2). `Garage_NoOverlap_16x9_16x10_21x9` checks only the top row, the shelf, DROP IN, the holo and the note against each other. It misses the shelf's own pieces (the nits above) and the S1 visibility. Add `msg`, `action`, `upgrade`, `repair`, `line` and `Chips` as a second set inside the shelf.
- Missing: M1's displayed BANKED, S1, S2, S4, S3's dev path. Also missing: a test that the 3D camera is on again after `ShowTitle` then `OpenLobby`, `ShowGarage`, `DropIn` and the dev `Restart`. One EditMode test can drive the phases with a stub runner and read `run.Cam.enabled`. The plan asks the verifier to check this by hand, but a test is cheap.

## Plan, scope and docs

- Built as planned, nothing extra. Out-of-scope items stayed out (no per-pilot co-op receipt, no reticle arcs, no Keys row). The narrative fixes NC-1, NC-2, NC-4, NC-7 and NC-11 are in, and all words live in `PlayerWords`. NC-3, NC-5, NC-6, NC-8 and NC-9 wait on kr0, correctly.
- uGUI only. No WARDEN and no BOSS in S4 strings. Government red is never pink (`HlPalette.GovRed` on the stamp, the boss bar and the phase pips). The crew's pink is used for PAUSED · NOBODY IN THE ZONE and for FAILED and negative lines, which is right.
- Docs the change made false (architect's claim):
  - `design/prototypes/hardlight.md:93`: "LiveGarage (the default ...)". Loop is now the default.
  - `hardlight.md:102`: "A DONE +N or FAILED stamp, one best moment ...". Now the receipt and the destroyed card. The Netsight and HUD bullets need the same pass.
  - `hardlight-tdd.md:157`: the screens line (`LiveGarage` default; `ReportScreen` "one page").
  - `hardlight-tdd.md:162`: "HlHud builds the vitals panel"; `LoopHud.ChipAt` "in the vitals header".
  - `hardlight-tdd.md` section 6 needs the VideoPlayer and VP8 path, `TitleLoops` in `Art/Title`, the poster fallback, `PosterFade` and the holo `Scan`. Section 10 needs `HardlightReportReceiptTests`. The Controls table needs the L row.
- The GDD Charge line `design/gdd.md:78` still prints "CHARGED · KILL THE BOSS" (NC-1, LORE-D8). kr0's call. It is not in this diff.

## Hand-back

To the implementer: M1, M2, S1 to S4, S6, and the test gaps. To the juicer: acknowledge the `HardlightOverclockFeelTests` edit; S7 if game-feel agrees. To the architect: S5 (or the implementer, it is in `BossBarPlace`), the doc list above, and the plan's stack-bound wording. This is round 1 of 3.

## Round 2

Date: 2026-11-16. Diff bcb40e86..aaccdd1d: report 85e397cf, garage 035e3f1a, HUD and title e4fc36b8, BOARD aaccdd1d, architect docs 9e9c6aee. Not run in Unity. The implementer's full EditMode run: 2348 total, 2331 passed, 1 failed (the known -nographics StateSkin test).

**Verdict: one must-fix (R2-M1), then approve.** Every round-1 item is closed, apart from those the coordinator listed as not done. R2-M1 was introduced by the S5 fix.

### Round-1 items

- **M1, closed.** BANKED prints `ShownTake` (`ShownBank - from`) in `Open`, `Tick` and `Skip`. The juicer's ticks still read `ShownBank`. `Banked_ShowsTheTake_NotTheBank` asserts "0" at the start, "39" after `Skip`, and that the shown lines add up to it.
- **M2, closed.** This is the test I asked for. A 2-player raid with no enemies picks up cubes from both sources with each mech (`Step`, through `updateScrap`). It pays the contract through the Sim and runs a real `reviveCheck` paid by slot 1. For both slots it asserts `Sum(Receipt(Snapshot)) == Mechs[slot].Scrap`. Then `Campaign.Advance` banks for the guest, and the screen's BANKED text equals the take and the sum. It would have caught M1.
- **S1, closed.** The holo has its own `netMsg`. `PickPower` and `UpgradeNet` write to it, `Done` writes to whichever line is visible, and `OpenTab` clears both. `Garage_PowersError_ShowsOnTheHolo` checks the line is `activeInHierarchy`.
- **S2, closed.** LOST and KEPT are 920 x 92 at 32 px, with REACHED and NEW CLIMB moved down. My check: LOST [46,138], KEPT [-50,42], REACHED [-138,-78], the button [-312,-212], the stamp [156,316], the card down to -350. Nothing touches. `Destroyed_LostAndKept_FitTheirBoxes` measures preferred heights at bank 12345 with a crate item, which is the right test.
- **S3, closed.** When the summed lines differ from the bank delta, one "Dev raid: not banked −N" line is added and the PAID stamp is hidden. Tested.
- **S4, closed.** `Snap.Level = r.LevelNo` is used on the destroyed card. Tested with a level-2 raid and `LevelBefore` 3.
- **S5, fixed, but see R2-M1.** `BossBarPlace.DockTop` is 24 while the beat is under the bar. The JUGGERNAUT label moved up 4 px, clear of the track.
- **S6, closed.** The plate is a crop of the canon `garage-bay-v1` at `Resources/Ui/Garage/plate` (349 KB), with an `AspectRatioFitter` (EnvelopeParent). Tested.
- **S7, closed.** `CountTime` is 1.5 s, so the total settles about 1.9 s after the report opens. Game-feel should still confirm it on the captures.
- **Nits:** closed: the leader dots now run only between the words and the number (`FitLeader`); the shelf positions changed and a new `Garage_ShelfPieces_NoOverlap` test covers them; `SetBackdrop` calls `Begin` on the title; the image is active before `Prepare`; `HlGame.GarageUi` exists; the scrap chip no longer wraps. Accepted as not done: the condition tag riding up, the crate's ALREADY OWNED, the camera-back-on test, the reduced-effects toggle on the title and `TipNudges.cs:94`. Carry the last one and the camera test to the next slice that claims those files.
- **Docs (9e9c6aee), closed:** the spec and TDD now describe the loop default, VP8 in `Art/Title` behind `TitleLoops`, `PosterFade`, the receipt and the destroyed card, the crew-tab garage, Netsight r2-a and the L row in Controls.

### Must fix

**R2-M1. In co-op at 16:9 and 16:10, the docked boss bar always clashes with the partner card, so the bar drops to the bottom band for the whole fight.**
- Where: `BossBarPlace.Choose` (BossBarPlace.cs:77-93) with `docked = true`, called from `HlHud.PlaceBossBar` (HlHud.cs:505). `BusyFor` adds the partner card whenever it shows (HlHud.cs:483).
- Numbers at 1920 x 1080: the docked bar is x [550, 1370], 24 to 154 px from the top. The partner card is `PartnerCard.At` (546, -30), 300 x 150, so x [546, 846], 30 to 180 px from the top. They overlap, so `homeFree` is false on every frame. The first loop in `Choose` then searches up from `LowFloor` (120 px from the bottom) and returns the first free band. The bar and its beat sit in the bottom 20%, which should be empty. They stay there for the whole boss fight in every co-op raid, even with nothing in the top band. At 21:9 (bar x from 850) there is no clash. Round 1's home (222 px from the top) cleared the card, so this is new. The solo-only rig tests cannot see it.
- Fix (pick one):
  - (a) In `Choose`, when the docked home is busy, try the undocked home (`TopY(canvas, false)`) with the same checks before the search. This is the smallest change and keeps round 1's co-op placement.
  - (b) Shrink or offset the docked bar so it clears the partner card's right edge (x 846 at 1920 wide). With the bar centred, that needs `BarW` under about 228 px, which is too narrow, so (a) is the fix.
- Test: in `HardlightHudLayoutTests`, build a 2-player rig with the partner card shown, at 1920 x 1080 and 1920 x 1200, boss phase, no column. Assert the bar's top is within 230 px of the canvas top, never below the canvas middle, and that the bar does not overlap `PartnerCard`'s rect.

### Low

- With the first-visit hint showing ("Nothing to buy yet", bank 0 and no extracts) and POWERS open, the hint back y [364, 420] overlaps the taller holo's top edge (370) by 6 px. Move the hint to y 400, or hide it on POWERS.
- On the shelf, the bar labels (y [33, 67]) touch `Chips` (y [63, 91]) by 4 px. The new shelf test leaves the bars out. Add the three bar labels to its set.
- `hardlight-tdd.md:153` still says the R and TAB key caps sit "of the vitals panel". `hardlight-tdd.md:239` says "the implementer is adding it" about the end-to-end receipt test, which is now done. Both are one-line edits for the architect.
- The "Dev raid: not banked" line would also print if `MaxBank` ever clamped the bank. That cannot happen at 1,000,000, but name it "Not banked" if the cap ever drops. In a dev raid with all six other lines, the cap of six lines cuts the crate line. Dev only.

### Round 3

If R2-M1 is fixed as (a) with its co-op test, approve without another full pass. The verifier should then capture the boss phase in co-op at 1920 x 1080 and 1920 x 1200.

## Round 3

Date: 2026-11-16. Diff ed4f0cd2..9f7ab501: the F1 guard f90e2d56, F2 to F5 53bc9d8c, BOARD 9f7ab501. Against the verifier's note `art/hardlight/playtest/2026-11-16-ui-s4/README.md` (ed4f0cd2). Not run in Unity. Short pass, focused on the F1 submit guard (`HlGame.LateUpdate`, HlGame.cs:343-357).

**Verdict: approve.** I found no path where the guard swallows a key press a player would expect to work, or leaves keyboard navigation off for good in a shipping build. There is one should-fix (G1, a cleanup gap when HlGame is disabled) and one condition on the evidence (G2: show the tests catch the bug), which the verifier's player re-run settles anyway. R2-M1 is closed: 9a134a0d (before this diff) falls back to the old home when the docked band is busy (BossBarPlace.cs:82), as option (a), and adds a co-op test at 16:9 and 16:10.

### F1 guard: how it behaves

- **What it blocks.** `sendNavigationEvents` only gates the EventSystem's move, submit and cancel events. It does not touch:
  - the pointer, so mouse clicks always work;
  - an `InputField`'s own typing and its Enter (the lobby join field, the seed field, the dev console);
  - the keys the game polls itself: Esc in `MenuInput` and `RaidEsc`, Tab focus stepping (`StepFocus`), `LobbyScreen`'s Enter for JoinNow, `DropSplash`'s any key, and every `HlInput` raid key.
  
  So pause, Esc-back, Settings and the dev console are never blocked by it.
- **When it turns on.** Only on a `Phase` change. Opening pause, Settings, the title's question or the dev console does not change the phase, so those never engage it.
- **When it turns off.** On the first frame after the change where Enter, numpad Enter and Space are all up. A press made after that works. The PlayMode test proves this: a fresh Enter on the receipt goes to the garage.
- **Focus loss.** The project has no InputSystem settings asset, so the default background behaviour applies (ResetAndDisableNonBackgroundDevices). Losing window focus resets the keyboard, so `isPressed` reads false and a key cannot stay "down" across an alt-tab. With no keyboard, `SubmitKeyDown` returns false and the guard lifts at once.
- **Controller.** The UI module's default actions take gamepad South as submit. The guard ignores gamepad buttons, but the module only fires submit on a press, not while a button is held. A held A on a new screen therefore cannot submit, and the opening frame is blocked anyway. Nothing in `Runtime/` reads a gamepad for gameplay, so no gamepad press can open a screen and submit it in the same move.
- **Co-op lobby.** Title to Lobby, Lobby to Raid (`StartNetDrop`) and back to the Lobby or Garage are all phase changes, so each gets the opening-frame block. The join field's Enter is polled by `LobbyScreen`, not by navigation, so it is never swallowed.
- **Dev console.** `restart` and `scenario` change the phase while Enter is still down from typing the command. The guard holds until it is released. The console's own field is not navigation.
- **A key that is swallowed, acceptably.** A pilot jet-holding Space through the extract who presses Enter on the receipt before letting go of Space gets no submit until Space is up. Nothing is lost: the next Enter works, and the mouse works throughout.

### Should fix

- **G1. Restore navigation in `OnDisable`.** If HlGame is disabled or destroyed while `guarding` is set, the EventSystem keeps `sendNavigationEvents = false`. That can happen through a dev scene swap, a test teardown, or the Lab showroom reusing a surviving EventSystem. Add `void OnDisable() { if (guarding) { guarding = false; var es = EventSystem.current; if (es != null) es.sendNavigationEvents = true; } }`. Also remember the `EventSystem` the guard turned off, and turn that same one back on, rather than whatever `EventSystem.current` is when the guard ends (the two only differ if HlRunner's EventSystem is ever replaced). This is cheap and has no player-facing cost today.
- **G2. Show that the tests catch F1.** The UI module submits only on a press. In `Enter_Extracts_AndTheReceiptStaysUp` the Enter is released three frames after the press, and the report opens about 1.6 s later (`endT`). In `AHeldEnter_DoesNotSubmitTheNextScreen` the press frame is over before `ShowGarage`. On paper, neither test would fail without the guard, so they may not reproduce what the verifier saw: the garage 0.4 s after one Enter, and the same with a 2.5 s hold. The implementer should run both tests on f90e2d56^ and confirm they fail there (red, then green). If they pass on the old tree, F1's real path is something else, for example a button selected during the Extract prompt. Then find that path, and the guard stays as a safety net. Either way, the verifier's player re-run of the exact repro (one main Enter on UPLINK READY, then a 2.5 s hold) is the deciding evidence. I approve on the condition that the re-run passes.

### F2 to F5 (read only)

- **F3 title loop.** A slow prepare now keeps the poster but no longer stops the player. The clip crossfades in whenever it starts, unless reduced effects came on meanwhile (checked in `started`). Hitches count as at most 0.1 s, and every `Show(true)` retries a loop that is not playing. RenderTexture lifetime is unchanged: `End` still stops and destroys it on hide. `Show(true)` also runs from the dev console's `RefreshUi`, so a broken clip is re-prepared on each refresh. That happens per command, not per frame, so it is fine.
- **F2, F4, F5:** the part-card layout, the soft title wash (`HlUi.SoftCorner`), the Settings path box moved up 12 px and the pod distance hidden past 999 m (`HlPodHud.DistText`) are all view-only and come with tests. No issues.

### Close

With G1 done and G2's red-then-green shown (or the verifier's player re-run passing), S4 is approved. Still open for later slices, as agreed:
- the condition tag riding up with the cast list;
- the crate line "ALREADY OWNED";
- a camera-back-on test;
- `TipNudges.cs:94` "boss".

I found nothing for kr0's Open questions beyond the plan's own items 1 to 10.
