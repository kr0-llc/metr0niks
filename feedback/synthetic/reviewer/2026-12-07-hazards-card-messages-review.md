# Review: hazards, stop-screen cards, message noise (2026-12-07)

The reviewer's one round on branch `claude/project-thread-54is4d`, `git diff 8969d1b2..HEAD`. It covers three merged slices: hazards (5a986401, 7ee87bec), the stop-screen card row (9c4cd77e, afb0fbf2) and message noise (dd65520a). Nothing was compiled in Unity. Sim tier, run here: `npm run simtest -- --class HardlightConvoyHazardTests,HardlightCrewHazardTests,HardlightMissionTuneTests` **PASS** (61/61). Every other finding comes from reading the code. Unity behaviour assumed below: `GetComponentInChildren<T>()` without `includeInactive` returns null when the GameObject is inactive in the hierarchy.

I checked these for compile and found no errors: new members, `using`s, signatures and the callers of every changed signature (`HazardPropMeshes.Fill`, `ConvoyHazardProp.Tick`, `CommsQueue.Push` now returning bool, `SafehouseScreen.Bought`/`SetCard`, `VowCardFace.Card`), and scope clashes in `HlHud.TickExtract` and `SafehouseScreen.Refresh`. `HardlightMessageNoiseTests.cs.meta` exists and its guid is unique. No determinism risk: the only `Sim/` change is two `MissionTune` defaults (protocol 140). The views only read `Hit`, `Tune` and the state.

## Must-fix (back to the implementer, one pass)

1. **The stop screen throws on every Refresh.** File: `Runtime/Ui/SafehouseScreen.cs:712-738`. Buttons are hidden first and then written through `GetComponentInChildren<Text>()`, which returns null on an inactive button, so each write throws a NullReferenceException:
   - While a vow waits (every solo Chapel): `Repair` is hidden at 712, then `SetRow(RepairSlot, ...)` at 718 calls `HlUi.SetText(Repair, ...)`. `Continue` and `Quit` are hidden at 733, then `GreyLink(Quit)` calls `HlUi.FitWord(Quit)`, which throws at `t.preferredWidth`, and `HlUi.SetText(Continue/Quit, ...)` at 737-738 throws.
   - Whenever no vow waits (the Bazaar, the Defector, the Chapel after the vow): `WalkOn` is hidden at 729, then `GreyLink(WalkOn)` at 735 calls `FitWord(WalkOn)` and throws.

   The same pattern sat in the old `GreyLink(Repair)` at the Defector, and `HardlightUnknownStopTests` already fails on the main tip. Now it covers every stop type.

   **Fix:** set the words first and hide afterwards. Or make `HlUi.SetText` and `HlUi.FitWord` use `GetComponentInChildren<Text>(true)`, and skip `GreyLink`/`FitWord` on a hidden link.

2. **Tests that will fail: the card slice** (fix the tests together with item 1).
   - `Tests/HardlightNightBazaarTests.cs:387` (`AnEmptyStall_OffersOnlyTheRelinkSpikeAndRepair`) still asserts `WalkOn` is active at the Bazaar. WALK ON now shows only while a vow waits. Assert `IsFalse`, as line 290 does.
   - `Tests/HardlightUnknownStopTests.cs:188-196` (`TheStopPanel_HasContinueAndSaveAndQuit_NoSaveCodeButton`) and `Tests/HardlightCityMapViewTests.cs:373` (`TheSafehouse_ShowsItsStep_...`) read `Quit`/`Continue` text at a Chapel whose vow is still open. Those buttons are now hidden, so `GetComponentInChildren<Text>()` is null. Call `sh.DoWalkOn()` first, or read with `(true)`.

3. **Test that will fail: the message slice.** `Tests/HardlightHudLayoutTests.cs:335` (`Hud_ReticleUnchanged`) still lists `HoldTrack`, `Hold` and the 320 px `Text` under `Combat/Crosshair`. `HlHud.cs:289` moved them to the new `HoldPrompt` node, so the child count and order fail. Fix: drop those three entries from `want` and add an assert that `Combat/HoldPrompt` holds them.

4. **A rule number changed with no decision row, and the GDD now says something false.** `MissionTune.HazTripHits` went from 4 to 3 and `HazTripWindow` from 2 s to 3 s. `design/gdd.md:733` still says "4 within 2 s", and [GDD-D247](../../../decisions/gdd-decisions.md) (Accepted) says the same. Report 09508d2a dates from 2026-12-01 and was already answered by D247. The 2026-12-07 "Fix now" call re-triages that same report; kr0 never named 3 in 3 s. BOARD has no hazards row for this either: no claim, no protocol 140.

   **Fix:** add a GDD-Dn row (Proposed, amending D247 (1), citing `feedback/human/web/2026-12-07-calls-0318.md`), a BOARD row, and an Open question for kr0. gdd-keeper changes `gdd.md:733` once kr0 accepts. Keep the code at 3/3 behind the row (ship-first, as before) unless kr0 says otherwise.

## Minor (fold into the next slice's plan)

- **Stale protocol pins, failing before this diff.** `HardlightSalvageTests:221`, `HardlightTuneDataTests:177`, `HardlightUnknownStopTests:70` and `HardlightFlagTests:32` assert 136. `Net/NetMapSyncTests:35` asserts 136. `Net/NetCoreTests:377,452` assert 138. These already fail on the main tip (BOARD gate line, 01:06 UTC). Moving them to 140 belongs with the bump. Also, `HlBuild.cs:14`'s comment repeats "138: 138:".
- **Chatter gap with no fallback.** `VaultFx.Beats.cs:182` ignores `Queue.Push`'s result. `VaultCameras` ("each camera left up is one more walker") and `VaultCracked` ("Squad inbound") are classed `Chatter` (`Comms.cs:487`), so within 12 s of any line they are dropped silently, and `beats.Step` has already spent them. The class comment says warnings are never held. Either take those two out of `Chatter`, or fall back to the call-out card when `Push` returns false. `LibCamsBlind` (the end of the hunt) is the same question.
- **`Picker.Spoke` fires when a beat only reaches `Waiting`.** A higher beat can still replace it, and the line is then marked heard on the device without ever being said. Mark it heard in `CommsQueue.Start` instead (or when the line goes on the card).
- **Relay HOLD E skips the keep-out.** The relay prompt is placed with `ExtractHud.PromptAt` but never goes through `HudKeepOut.KeepCentred` (`RelayFx.Hud.cs:92`), while the terminal's does. A relay near the top left can sit under Dz33's card. The vault HOLD E is still at the reticle (BOARD notes it).
- **Dead code.** `VaultFx.Beats.cs:186-190` (`tabPending` is never set now) and `VaultFeel.TabPrompt` remain. Its tests (`HardlightVaultFeelTests:398-409`) pass but test nothing that is drawn.
- **The pulse now stretches flat panels.** `ConvoyHazardProp.Tick` scales the whole accent mesh in x and z for every prop. That now includes the sign's plate stripes and the billboard's panels (±5% stretch, about 0.18 m on the 7.3 m panel). Pulse only the drum and tank bands, or limit it to GasCage and Transformer as before.
- **Hit flash can be skipped.** `HitFlashTime` 0.08 s can be shorter than one frame after `SinceHit += dt` (`ConvoyHazardTells.cs:577`). At about 12 fps or lower the white flash never shows. Start `SinceHit` at 0 after the tick, or floor the flash at one frame.
- **Lore line out of date.** Dz33's `HazardLure` line still says "Shoot the amber lamp". The trigger now reads as orange drums or a tank (send to lore-writer).
- **Canon text still has the removed Elite line.** `content/text/bark/2026-11-18-krew-comms.yaml:256-280` still holds the EliteInbound variants now removed from the JSON. Retire them to `_retired/` with kr0's OK. "Elite walker inbound" (the HUD toast) and the Elite tip stay; daab881c asked only for Dao's line.
- **Warning hidden on the closed card.** The Stolen plans card's State red Alert warning is now hover detail only (`Brief` keeps two lines). It shows again on the confirm line, so GDD-D154 holds. Even so, a mouse player who clicks without hovering long sees the price and the effect, not the cost to the Alert Level. Consider putting the warning in the brief.
- **Glow test depends on a device setting.** `Glow_StepsHotterWithTheTripsProgress` reads `ColorVision.Hazard`, which depends on the device's colour-vision setting (PlayerPrefs). Pin the mode in the test.
- **Specs not updated.** `design/prototypes/hardlight.md:64` (the crew hazard views) does not describe the 2026-12-07 props: drums or tank at the trigger, hazard-orange glow, steps with trip progress, flash and jolt, the prop blast. Add a sentence. The stop-screen and message rows are updated.
- **Fun risk.** At 11 rounds a second, 3 weighted hits is a 0.27 s brush of minigun fire, and the 3 s window lets stray partner fire add up. That is fine for "easy", but the game-feel pass should watch for accidental co-op trips.

## Does each slice answer kr0's words?

- **Hazards ("easier, no big zone, obviously destroyable, big barrels not in a wireframe, glow, more juice, simple"):** yes. Drums or a tank fill the trigger box (what you see is what you shoot). The wireframe was already hidden for props. The glow steps hotter per hit, with a flash and jolt. The blast adds debris, a flash and a punch. The zone shows only through the tell, and a drop or burst leaves no cooling zone. "Easier" depends on the unconfirmed 3/3 numbers (must-fix 4).
- **Card ("noisy, like Slay the Spire, on hover, fewer buttons, usable"):** yes in design. It is one centred row, hover raises a card and opens its detail, Repair is a card, and there are two links plus CONTINUE. As built, though, the screen throws (must-fix 1).
- **Messages (fewer, one per fact, no TAB telling, no Dao Elite line):** yes. The relay TAB tip and the vault TAB card are gone, the LOCKED and UPLINK OPEN cards appear only as a fallback, the Bandwidth tip stays quiet after Dz33, there is a 12 s chatter gap, four lines play once per device, and the SCOUT pill waits 10 s. The Elite entry was already dead code, and its removal is clean. QA U2: the terminal and relay HOLD E now sit on their world point.

## Open questions for kr0 (after this round)

- Accept 3 weighted hits within 3 s (from 4 within 2 s) as the amendment to GDD-D247 (1)?
- Should vault-camera and vault-cracked lines count as chatter (dropped within 12 s of another line) or as warnings (always said)?
