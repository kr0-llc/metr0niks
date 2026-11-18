# Reviewer: Hardlight UI build, juicer pass S1 + S2 (round 1)

Commit f9f2baae on `ui-redesign` (code) and the "Juicer note, S1 + S2" with its Feedback map in BOARD.md (1a4d22db). Plan: "Hardlight UI build: plan (architect, 2026-11-16)", Juicer S1 and S2 lines and Claims. kr0 2026-11-16: reduced effects keeps the Bandwidth chime and drops only its pulse. No Unity Editor opened. EditMode on HEAD: 2179 run, 2 failures (garage, not this commit), `HardlightUiFeelTests` green.

**Verdict: changes requested (small).** Two must-fix items, then it can go to the verifier.

## Checks that pass

- **Views only.** `git diff f9f2baae~1 f9f2baae -- '*Sim/*' | sha1sum` = `da39a3ee` (the hash of an empty diff). Every touched file is under `Runtime/Feel/`. No implementer Ui/HUD file is edited: the hooks (`DropSplash.Root/District/Contract/Condition`, `ReportScreen.StampBox/Stamp/ShownBank`, `PauseScreen.Root`, `HlHud.BannerRoot/BannerCount/BannerShown/StripText/StreetShown/TickLit`) are read from outside. HudFeel reads `run.Raid` (the reference) and `raid.State` only; nothing writes game state. No clock or Unity reads in Sim.
- **Effects volume.** `HlAudio.Master` = base x `HlGame.EffectsVolume` (default 1, `hl.effects` defaults to 1, so nobody's mix changes). Every world cue and loop in `HlAudio`, `HlFeel` (drone, hold tone), `HlAmbience`, `FlagView` and `HlOffFx` reads Master. `UiSfx.Level` multiplies every UI sound. `HlMusic` does not read Master, so music stays on its own slider. No existing test writes `HlAudio.Master` as a field; nothing in a scene or prefab serialises it.
- **Reduced effects = fades only.** Splash panel, name, stickers, stamp, count pop, pause slide, buttons, title breath, banner scale and slide, strip pop and tick pulse all return 1 (or 0 offset) under `FeelSettings.Reduced`. The wipe becomes a fade. The sounds stay, and the Bandwidth chime stays, which matches kr0's decision.
- **Shake** is at most 6 px, lasts 150 ms and only moves the stamp panel. Menu scales are clamped by `UiMotion.MaxScale` 1.8.
- **Boot.** `RuntimeInitializeOnLoadMethod(AfterSceneLoad)` runs once per play session, behind an `Instance` guard, and the object is `DontDestroyOnLoad`. Scene loads do not boot it again, and EditMode never boots it. `OnDestroy` clears `Instance`. It cannot duplicate.
- **Per-frame allocations.** None in `UiFeel`, `UiPress` or `HudFeel` on a steady frame. The button scan reuses its list every 0.5 s, `Cue` is a struct, and `Find` only runs at bind. The one exception is S1 below.
- **UiSfx pool.** 4 voices: a free voice first, otherwise round robin. `Sfx` is a byte enum, so `clips[256]` is safe. `AudioGate.Muted` still silences automated runs.
- **The HUD strip pop** cannot get stuck: `HlHud` rewrites `extractRoot.localScale` every frame it is on, and HudFeel only raises it.

## Must-fix

- **M1. The Bandwidth tick pulse breaks the 1.8x cap.** `HudFeel.cs` `HudMotion.TickPeak = 2.2f`. The cap the coordinator set is no motion past 1.8x, and the Feedback map's "Caps" line narrowed it to "menu scale" to fit the tick. Fix: set `TickPeak` to 1.8 or less (for example 1.6 on the 5 x 10 px notch), or ask kr0 for an exception on BOARD. Add one test, `NoHudMotionScalesPastTheCap`, that samples `BannerScale`, `StripScale` and `TickScale` over `Times` and asserts each is at most `UiMotion.MaxScale`. Then change the Feedback map row and the Caps line to the new number.
- **M2. A tick can stay scaled after a restart.** In `HudFeel.LateUpdate`, when `run.Raid` changes, the code sets `tickT[i] = -1f` without resetting `tick[i].localScale`. A restart, a `level N` or the raid ending inside the 250 ms pulse leaves that notch enlarged until it lights again. The same happens when `raid == null` mid-pulse. Fix: on a raid change, set every non-null `tick[i].localScale = Vector3.one` before clearing `tickT`.

## Should-fix

- **S1. `HudMotion.BeatOf` allocates on every strip change.** It builds a `StringBuilder` and a string each time. While walking to the Uplink, the strip's metre count can change about 10 to 20 times a second, so this is close to per-frame garbage. Fix: replace it with a non-allocating `SameBeat(string a, string b)` that walks both strings and skips digits. Keep `BeatOf` for the tests if you want, or test `SameBeat` directly.
- **S2. PodWatch keep-out and the new stack.** 700 x 470 covers the solo stack: comms ends at x 680 and y 438, so 470 - 438 = 32 px of room for a roughly 60 px arrow, which is "half an arrow". Two gaps remain:
  - **The co-op partner card is outside it.** `PartnerCard.At` is x 546 to 846, y 36 to 186. An up-and-left pod's arrow on the top edge (y 190 from the top, half-height of about 30) between x 700 and 846 overlaps the card's foot. Widen W to cover the partner card when it is up, or test that rect too.
  - **Two keep-outs now disagree.** `HlHud.HudTopLeftW/H` is 540 x 440 and `PodWatch.HudTopLeftW/H` is 700 x 470. Make PodWatch derive from `CommsCard.At/Size` and `PartnerCard.At/Size` rather than literals, so the next layout move cannot drift.
- **S3. The report stamp parses player text for DONE or FAILED.** `UiFeel.TickReport` checks `r.Stamp.text.StartsWith("FAILED")`. Read `g.LastReport?.ContractDone` instead (the snapshot the report itself uses). A text rewrite would otherwise silently swap the thud and the confirm.
- **S4. The voice steal is not oldest-first, and it bends the ringing tail.** `UiSfx.Play` picks a stolen voice round robin, while the note says "oldest stolen". It also sets `src.pitch` on that voice, which re-pitches any one-shot still ringing on it. This matters in the report count: CountTick up to 14 a second plus CountDone. Fix: track a start time per voice and steal the oldest, or fix the note. Optionally stop the stolen voice before the pitch change.
- **S5. The wipe canvas ties with the co-op overlay.** The wipe uses sort order 90, which is also `NetOverlay`'s 90. Pick 89 if the net overlay should stay on top, or 91 if it shouldn't.
- **S6. A weak test.** `HlAudioMasterIsTheBaseWithNoGame` asserts against `HlGame.EffectsVolume` itself, so it passes whatever the game state is. Assert `HlGame.Instance == null` first (or `Assume`), then compare `Master` to 0.6.
- **S7. One claim in the note is false.** It says "Idle with no HlGame (Metro Lab, EditMode)". UiFeel is idle there, but HudFeel binds to `HlRunner.Instance` alone, so in Metro Lab it runs the banner, strip and tick juice and plays the beat and chime cues. That is probably fine, but say so, or have HudFeel bail out when `HlGame.Instance == null`.
- **S8. The fallback paths skip the Effects volume.** `FlagView` and `HlOffFx` use a fallback of 0.8 when `feel.Audio` is null, which bypasses Effects. Use `HlAudio.Mixed(0.8f, HlGame.EffectsVolume)` so "every cue" holds.

## Missing tests (the verifier, or the juicer with M1)

- The HUD cap test (M1).
- PlayMode: after a scene reload there is exactly one `ui feel` object, with UiFeel and HudFeel on it.
- PlayMode has not been reported on this commit. Run `MenuInputPlayTests` and `NetsightKeysPlayTests`: `UiPress` now scales focused buttons to 1.04, and the report stamp is at alpha 0 until 0.6 s. Any PlayMode check of world corners or stamp alpha could move.

## Fun risks (for game-feel)

- **The report count can sound up to about 50 Scrap chimes** in 3.5 s (a 70 ms gap). The rising pitch helps, but listen for fatigue; 100 to 120 ms may read better.
- **The Bandwidth chime reuses `UiConfirm`, the menu confirm, in combat.** Each cast and refill can give up to three chimes. That is good if it reads as "power ready", but check that it does not blur with menu sounds or get noisy in long fights. The once-per-crossing rule and the 150 ms gap hold.
- **The Effects slider now also dims the ambience beds** (city, wind, pulse). This is reasonable, but it is a design reading of "effects volume". Say so in `hardlight.md` Settings.
- **The JUGGERNAUT banner (1.5x of a 2700 px band) still covers the crosshair** for about 1.25 s before it slides. That timing is the implementer's and the plan's. Watch it in the captures at 0.6 s.

## Docs (architect)

- **The plan contradicts kr0's decision.** BOARD plan, "Juicer (S2)" line, says "none under reduced effects" for the chime. Record kr0's 2026-11-16 decision there: the chime stays and only the pulse goes.
- **`hardlight-tdd.md` section 6.** Add the UiFeel and HudFeel watchers (LateUpdate, boot once), the UiSfx 4-voice pool, the ink wipe canvas and Effects through `HlAudio.Master`.
- **`hardlight.md` Settings.** Say that Effects covers ambience. Line 65 says "There is no reduced-effects setting": still true for the player (F8 is a dev key), but the menu fades under Reduced should be noted with the dev tools.

## Scope

Clean. `PodWatch.cs` is outside the juicer's claimed files, but the S2 review (S7) and the coordinator assigned it there. No new asset or package. FeelCues gets cue rows only.
