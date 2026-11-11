# Review: C1 fixes and tips (98a4b627, 56d5f18a, 797c15a2) - 2026-11-11, reviewer, round 1

Plan: master plan C (C1 and tips), BOARD "First raid onboarding", GDD-D90, GDD Teaching and Settings. Not re-run: Unity (builders report 1846 pass). Paths below are under `unity/Assets/Hardlight/Runtime/` unless noted.

## Checked and fine
- No `Sim/` change; no float or clock use in the sim. `TipSequence` is plain C#, view-side.
- Never two at once (single `current`), a moment tip waits behind queued cards (`FirstRaidTip.cs:159`), hidden under the map (`HlHud.cs` TickTips `suppressed`), H hides cards and queue, Show off: `Trigger` returns early so nothing is queued and `markSeen` never runs (`FirstRaidTip.cs:146`).
- Keys `hl.tips` (default 1), `hl.tips.seen` (CSV) match the plan and are in `hardlight.md`. `ResetSeen` leaves the switch alone.
- Chip numbers: shotgun 30 m < `DroneRange` 6.5 x 6.25 = 40.6 m (weak, red); minigun 220 and rail 31 x 6.25 x 0.65 = 126 are not. Matches `HlTune`.
- TODO(D) switch is one const (`TipText.ExtractionZone`); pre-D texts present ("ENTER extracts", "Clear five waves, then extract."). Heat lockout 3 s matches `Rules.HeatLockout` default (legacy Tune 3; confirm RulesProfile).
- No Metr0niks/kr0 strings in the new text, so no brand slip.
- `TipChime` is appended at the end of `Sfx` (FeelCues.cs:29) and `HlSynth` has a case; enum count stays under 128.

## Must-fix
1. **Moment tips are marked seen but can expire unseen behind the map.** `HlHud.cs` TickTips runs `tips.Tick(dt)` while `m.InMap`; `Next()` calls `markSeen` the moment the tip becomes current (`FirstRaidTip.cs:163`). A first overheat, then Tab within 6 s, burns the once-per-device tip with no one reading it. Same for cards (8 s clock runs under the map). Fix: do not Tick (or do not start the timer) while suppressed, and mark seen only after the card was visible (`TipCardState.Visible`/Chime frame), via a callback from the HUD rather than from `Next()`. Add a test: tip up, map opens for 10 s, closes, the tip is still current.
2. **Per-frame allocations in `HlHud` while a tip is up.** (a) `TipSequence.TextOf(Move)` builds `"WASD..." + (canDash ? ... : "")` on every `Current` call, so the Move card allocates a string every frame (`FirstRaidTip.cs:86`); cache the text in the constructor like `fireText`. (b) `TipCard.Place` allocates `new[]` of 3 Vector2 per frame (`Ui/TipCard.cs:259`); use fixed locals. (c) `EliteInView` walks all enemies with `WorldToViewportPoint` every frame until the Elite tip is seen, and `CollectEnemyPoints` does it again for the card; gate (c) to a few Hz or only when the card is up (it is), and stop (b)-type work after `Seen("elite")`. Project habit (metr0niks-unity): no per-frame allocation in HUD.

## Should-fix
3. **Elite text is false for some raids** (`FirstRaidTip.cs:93`): "It carries the crate" - GDD Salvage crate: only the raid's first Elite carries it, and none once a crate item was extracted in the climb. Say "It may carry a crate" or "Gold trim: an Elite. Double health, more scrap".
4. **Cards ignore what the player already did.** `NetsightOpened`, `Shot`, `Heavy`, `PodTaken` only end the card if it is current. A player who fired before the first `DroneTell`, or opened Tab before the first clear, still gets those cards later ("LMB: fire", "TAB: Netsight") and hears the chime. GDD says each is "gone once done". Remember the done-flag per card and skip it on dequeue (`Next()`); test it.
5. **Early events of a new raid go to the old sequence.** `OnEvent` feeds `tips` if it exists (`HlHud.cs:238`); `tips` is only rebuilt in `TickTips` (first Tick of the new `Raid`). Events from the new raid's first Step (before the HUD ticks) are fed to the previous raid's sequence and lost (drone count for the heavy card, boss spawn). Compare `Raid` in `OnEvent` (or reset `tips` in the runner when it creates a Raid).
6. **"never over an enemy" is not guaranteed.** `TipCard.Place` tests enemy centres only, with a fixed pad; the 16 m boss or a close walker covers the card with its body, and when all three spots hit it picks the least-bad one. Use the projected bounds (or a larger pad for `Boss`), and add a test where all spots are blocked (decide: hold the tip or accept). The 3rd spot (above the ring) is also reachable only if the 2 lower ones are blocked; fine, but untested with `floorY`.
7. **Dead code.** `FirstRaidTip.Text`, `ShouldShow`, `ShowSeconds` are no longer read by the HUD; `Text` still says "Clear 5 waves" and `HardlightQAFixTests.cs:85-91` keeps them alive. Remove with their test, or `Obsolete`.
8. **Netsight text "1 casts Blackout"** (`FirstRaidTip.cs:89`) is true only if hand slot 1 holds Blackout. Build it from the loadout's hand (`NetsightView.Name`) or say "1-3 cast your cards".
9. **Show tips lives only in the pause** (`Ui/PauseScreen.cs`), GDD Settings line lists it with the other settings. Plan says the pause, so this matches the plan, but a new player cannot switch tips off before the first card (8 s of Move card). Consider the same switch on the Settings screen next to camera/volume (one row), or note it in `hardlight.md` Known gaps.
10. **Reset mid-raid.** `ResetSeen` in the pause does not touch the running sequence's `seen` copy (`FirstRaidTip.cs:72`); a tip seen this raid stays hidden until next raid. Fine if intended; say so in the label ("next raid") or re-read the set.
11. **Tests that would pass without the feature:** `TheCardState_Suppressed_IsGoneAtOnce_AndChimesOnReturn` only covers a tip that never showed; it passes with the chime logic broken for a shown-then-hidden tip. `AMomentTip_AppearsOnItsEvent_AndOnceOnly` runs 400 ticks with `KeysLive` (default true) but no test covers a paused HUD (`KeysLive` false) holding the card. Plan test list asks "H hides" at HUD level and "wave-1 file `HardlightFirstRaidTests.cs`": tests sit in `HardlightTipTests.cs` / `HardlightTipCardTests.cs` instead (name change is fine, note it on BOARD).
12. **Docs.** `hardlight-tdd.md` not updated (new `TipSequence`/`TipSettings`/`TipCard`, `UiSfx` chime). `hardlight.md` says "H hides"; the old behaviour (H toggled back on) changed, say so.

## Not done, listed (acceptable, wait on D)
- "HOLD E - START THE BOSS" card (`TipText.ZoneHoldCard`) and `ZoneChargeStarted()` are defined but never called; both need the D events. Briefing zone line is behind the same const.
- C2 is not in this slice (plan says it waits for `Raid.cs`).

## Merge note (B appended Sfx on main)
`TipChime` is a trailing append in `Sfx` (FeelCues.cs:28-29); B's entries append at the same place, so expect a textual conflict, resolve by keeping both. Order does not matter functionally: no saved or hashed use of `Sfx` values; `HlAudio`/`HlSynth` index by enum at runtime, `RateGate` needs < 128 total (checked by `HardlightFeelTests.cs:298`). The only order test is `HardlightBlackoutFeelTests.cs:318` (BossResist > SniperLand), which both orders pass. Also `UiSfx.Play` has a second branch for the tip clip; B must not rewrite that line.

## Verdict
**Changes requested.** Fix 1 and 2 (must), plus 3 to 6 before the playtester run; the rest can follow in round 2. Sim is untouched and determinism is not at risk.
