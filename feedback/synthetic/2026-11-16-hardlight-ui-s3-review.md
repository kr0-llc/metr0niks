# Reviewer: Hardlight UI build S3 (garage tidy, Netsight keys, names), round 1

Date: 2026-11-16. Branch `ui-redesign`, commits dc2e8817 (views) and 7c7f104a (tests), implementer note 3ee931f7.
Read against: BOARD.md "Hardlight UI build: plan (architect, 2026-11-16)" S3 items 1 to 3, its Tests, Player moment and Fun criteria; GDD Garage, Netsight, Interface, Controls; kr0's marks art-asset-056 ("call them netsight powers not netsight hand. don't need compare screen") and art-asset-059 ("start with what we already have") in `feedback/human/2026-11-16-review-desk-marks.md`; kr0's garage rules (`research/2026-11-13-hardlight-ui-review/README.md`, "Carried over": keep it simple, one bay, the part shows on the mech before you buy); LORE-D8.
Not run in Unity (machine at the Editor cap). I read the code, worked out the garage rects at the 1920 x 1080 reference by hand, and measured the new labels against the shipped TTFs (`Resources/Fonts/Bangers-Regular.ttf`, `PatrickHandSC-Regular.ttf`, hmtx advances). Every new label fits its box (SHOULDER 73/94 px, SCRAP 12345 178/234, powers hint 611/870, Trace card head 137/204).

**Verdict: changes requested.** The slice follows the plan closely and the tests are good. Three must-fix items: the open map now shows no wave count at all, two rules for "open slots" make the screens disagree, and the contract note covers the garage's error line.

## Rules and determinism

- No rule is ported, so `tests/reference-sim/sim.js` does not apply. `Sim/`, `Core/`, `Gen/` and `Net/` are untouched in both commits (empty diff stat). `LegendFor` and `NetsightView.Title` only read the raid. `LegendFor` does not allocate (it uses List struct enumerators), and `ShowLegend` lays the legend out again only when the rows change.
- HlInput: removing `Esc -> NetsightOpen = false` changes no sim input path. In co-op the paused pilot still sends idle input with no Netsight bit (HlRunner.cs:410), as before.

## On the M3 departure (map title wave line)

The plan says "the title tab drops the wave line (the HUD has it)". The implementer followed the plan text, and as a reading of the plan that is defensible. But the code makes the plan's premise false: `HlHud.cs:748` hides the HUD's wave line whenever the map is open ("the map's frame carries the wave and the hint strip"). The coordinator's ask (build the title from `HudText.WaveLine`) was the right call. See M1.

## Must fix

**M1. With the map open, the player sees no wave or enemies-left count.**
- Where: `NetsightView.Title` returns plain "NETSIGHT" in waves 1 to 4. `HlHud.cs:748` turns the HUD's wave line off while the map is open.
- Why it matters: GDD Interface lists "wave and enemies left" on the raid HUD. The map is where a pilot decides whether to spend a cast on the last few enemies.
- Fix: in the Waves phase, make the title `"NETSIGHT  ·  " + HudText.WaveLine(raid)`. That is one source, so it can never say n/5. Add `raid.Wave` and `HudText.Left(raid)` back to `TitleFor`'s key. Change `TheMapTitle_HasNoWaveLine...` so it asserts the title carries `WaveLine` during waves and never "/5". (The other way, keeping the HUD line visible over the map in HlHud, collides with the map's top flap. Don't do that.) Architect: fix the plan wording in S3 item 2.

**M2. Two "open slots" rules, so the cast keys disagree between screens.**
- Where: `PlayerWords.CastSlots(CampaignSave)` uses `HandOpen`. `CastSlots(Loadout)` counts slot 3 only when it holds a power.
- The case: `HandOpen == 3` with slot 3 empty is valid and reachable. The crate gives slot 3 before Supply (`CampaignSave.cs:84, 112`), and the only hand powers are Blackout, Decoy and Supply. In that case the garage hint says "1 to 3 cast" and the pause key cap says "1-3" (both from the save), while the nudge and the map hint say "1 2" (from the loadout). The plan's fun criterion is "the cast keys match the open slots on garage, pause, nudges and map".
- Fix: one rule. Make `CastSlots(save)` return 3 only when `HandOpen >= 3 && Hand[2] != 0`, the same as the loadout version. Add a test with HandOpen 3 and Hand {1, 4, 0} that checks garage hint, pause cap, nudge and map hint all say 1 and 2. `ThePowersHint_SaysOneAndTwoCast_UntilTheThirdSlotOpens` currently builds exactly this case and expects "1 to 3". Give it a power in slot 3.

**M3. The contract note covers the garage's error line and clips UPGRADE.**
- Where: `GarageScreen.Build`. The body sits 20 px below the panel centre (y 110). `msg` is at body y `below - 138` = -358, so root y -248, rect y [-262, -234], x [340, 900]. The Note at (420, -380), 330 x 300, turned 2.5 degrees, has its top edge running from y -237 at x 255 to y -223 at x 578. It is drawn after the panel, so it sits on top. The left half of every message ("NEED 30 MORE", upgrade errors) is hidden under it. UPGRADE (rect y [-232, -184], x [345, 615]) loses up to 9 px of its bottom edge under the note's right corner. Before this slice the note top was about -270 and both were clear.
- Fix: move the note down or left, or lift msg, upgrade and repair, so that msg and the buttons clear the note's rotated corners. Add a rect test in the style of HardlightHudLayoutTests: the world corners of msg, upgrade, repair and action never intersect the Note's rotated rect.

## Should fix

- **S1. Ping is now taught nowhere.** The garage line "Middle click drops a Ping" and the map hint's "MIDDLE ping" are both gone (the hint change follows the plan). The pause CONTROLS has no Ping row. The legend's "PING · middle click" row shows only once a Ping is already on the map. `PlayerWords.Ping` ("Ping (middle mouse)") is defined, whitelisted in the BandwidthGain scan, and used nowhere. Fix: add a Ping key to the pause CONTROLS row beside R Trace (`PauseScreen.BuildKeys`, from `PlayerWords`), and use `PlayerWords.Ping` for the legend row so the game has one phrasing.
- **S2. SAVE CODE keeps saying COPIED after the code goes stale.** `CopyCode` sets COPIED and the short code. Only `Show` resets them. A buy, fit, upgrade or repair after copying changes `ResumeCode()`, but the button still says COPIED and shows the old short code. Fix: in `Refresh`, if `game.ResumeCode() != HlGame.LastCopied`, reset the button to SAVE CODE and clear `codeText`. Test: copy, buy, Refresh, then expect "SAVE CODE".
- **S3. The powers fold hides the mech while parts can still be picked.** The fold is now 920 x 470 at (-470, 130), covering x [-930, -10], y [-105, 365], which is most of the bay mech. It stays open while the player clicks tabs and rows on the right panel, so the "selected part shows on the mech before you buy" rule (kr0 2026-11-08) plays out behind paper. Fix: close the folds in `PickSlot` and `PickRow`, and also on `Show(true)`, since fold state survives a trip to the title today. Make Esc close an open fold before it leaves the garage. Today Esc with a fold open, or with the seed field focused, jumps straight to the title.

## Low and nits

- Cursor after resuming onto the map: `HlInput.Poll` unlocks the cursor on Esc. It can run in the same frame, after `SetPaused(false)` has locked it, because HlGame and HlRunner have no execution order. Then the map cursor ignores the mouse until a click. This was already true in the street, but S3 now promises "resume onto the map". Verifier: check it by hand in the capture pass.
- Co-op garage: BACK and DROP IN (which reads BACK TO LOBBY there) do the same thing. `GarageBack` keys on `coopGarage` while DROP keys on `InCoop` (link alive), so if the partner leaves they split: BACK goes to a lobby with no link, DROP goes to a solo splash. The split predates S3 (it is the old Esc path). There is no test for the co-op BACK path.
- `PlayerWords.Trace` (not caps) and `PlayerWords.Ping` are unused (see S1).
- `line` (body y [35, 89]) and `Chips` (body y [10, 38]) overlap by 3 px. That only shows when a part's line wraps to two rows.
- In co-op the map stays drawn under the pause, because net play never sets Paused. Pause is at sort 40 and the map at 5, so this is fine.

## Tests

I read every new EditMode case against the code and found none that should fail. The `Object` alias is there, `Enemy.Alive` defaults to true, and EnemyKind 1, 2, 4, 5 are walker, sniper, bulwark and boss. `StripComment` drops the "1 to 3" in TipNudges.cs:74's comment. My own copy of the name scan finds no other hits. In PlayMode, `DropIn()` sets `Phase.Raid` directly and `Held` is dev-only, so Tab reaches `Poll`. Missing: tests for M1 to M3, S2, and the HandOpen 3 / empty slot case.

## Plan, scope and docs

- Built as planned: Netsight powers, Trace (R) set apart, SCRAP n, SAVE CODE out of the seed fold, BACK key cap and Esc to the title with the campaign kept, garage text at least 22 px, Tab as the only map close, a legend that shows only what is on the map, the short hint, JUGGERNAUT on the map (S2 review S5), cast keys through `PlayerWords`, and dev help that says save code. No layout redesign and no compare screen (art-asset-056). No Netsight redesign (art-asset-059). The folds grew to fit 22 px text. That is not scope creep, but see S3.
- Two test files outside the claims (`HardlightTipNudgeTests`, `HardlightBandwidthGainTests`) were edited by one line each, and both edits were needed. No other thread claims them.
- LORE-D8: there is no bare "Upl1nk" and no WARDEN in the touched files. The "Uplink antenna" part name has gone to narrative-consistency, which is correct, because `Core/` is out of the claims.
- Docs for the architect: these are now false. `design/prototypes/hardlight.md` Controls, Esc row ("or close the map"). Its Garage section ("Netsight hand", "Replay a seed (seed field, twist, resume code)", "Scrap top left with two small links"). GDD Garage ("Netsight hand", "the resume code" under Replay a seed), which waits on GDD-D115. `hardlight-tdd.md` section 10 needs the new test files.
