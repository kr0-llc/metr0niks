# Review: audio gate (c18141ad) and GDD-D105 training nudges (aa62668a)

Branch worktree-agent-a921eb9984c917582. Read cold, nothing run (no Unity here). Verdict: **FIX** (one must-fix, rest advisory).

## Must-fix

1. `unity/Assets/Hardlight/Runtime/TipNudges.cs:141` - `if (idle >= IdleMove) Offer(TipId.Move); else if ...` is a chain, and `Offer` returns false when Move is used or seen. `idle` only resets on movement, so once a player has walked (Move used) and then stands still 8 s or more, the whole chain is skipped: Fire, Heavy, JumpDash, Trace and Netsight nudges never come while they stand still. That is the usual place for the Fire nudge (enemy in view, not shooting, not moving) and every returning device has Move in the seen set. Fix: `if (idle >= IdleMove && Offer(TipId.Move)) { } else if ...` like the other branches. Add a test: Move used, `V(moving:false, enemy:true)` for 9 s, assert Fire shows. Every current test uses `moving: true` by default, which is why none caught it.

## Checked against kr0's list

- Move (idle 8 s, start only), jump/dash (25 s, names only what is left, none on legs that cannot dash), primary (Fire) and secondary (Heavy, plasma via Beaming): present, each with a "comes on the condition" and a "never after use" test (HardlightTipNudgeTests).
- Trace: "no enemy seen for a little bit" is implemented (`quietT`, 10 s, EnemyInView false and Trace ready, never cast), wiggles the R chip; tests `Trace_ComesWhen...`, `Trace_NeverComes_WhileAnEnemyIsInView`, `_AfterATraceCast`, plus the HUD wiggle test. Note "in view" is refreshed every 10 frames and is 140 m range plus viewport; fine.
- Netsight (castable power, map never opened, 8 s) wiggles the TAB hint; in the map 6 s with a castable power and no cast gives the cast tip. Both have fires/never tests.
- Fire and Heavy wait for an enemy in view; kr0 did not say that, but a tip with nothing to shoot at is worse. Keep, mention in the thread.
- Once per device: `Offer`/`Mark` through `seen` and `TipSettings`; tested. Show tips off: `Enabled` gates Observe/Moment/Use marking; `WithTipsOff_NothingShows_AndNothingIsMarked`. Consequence: a feature used while tips are off is not remembered, so turning tips on later can nudge for it once. Acceptable, say so if kr0 asks.
- Reduced effects: `TipWiggle.Angle/Scale` return 0/1, tested; HUD test covers the Netsight hint highlight with no motion. The Trace chip reduced path is only covered by the static functions; add the same HUD assert for the chip (HlHud.cs TickWiggle, `pingCard.color` is set and never restored there, so check the chip block resets it next frame).
- Views only: changes are in `Runtime/` and `Tests/`; no `Sim/`, Core, Gen or Net. No per-frame allocation: `NudgeView` is a struct, queue preallocated, `TheNudges_AllocateNothingPerFrame` asserts it; `EnemyInView` foreach is on the raid list (confirm it is a `List`, not an interface, so no boxed enumerator).

## Audio gate

- Cannot mute a player build: the hook is in `Hardlight.Runtime.Editor` (`includePlatforms: ["Editor"]`), so the TestRunner refs never reach players. `AudioGate` itself is runtime and only reads `Application.isBatchMode`, `TestRun` (false unless the editor hook set it) and the opt-in. Editor Play mode by hand is not muted (TestRun false, not batch). A headless `-batchmode` player is muted unless `-audio`; document that this includes Unity CLI capture runs (the skill line does).
- Advisory (AudioGateTestHook.cs:27-31): if `IsRunActive` cannot be reflected, a stale `SessionState` flag from a crashed run stays true and mutes the Editor Play mode until the Editor restarts. Prefer to clear the flag when the method is missing and no run starts within the first update.
- Advisory: only `HlAudio`, `HlMusic` and `UiSfx` check the gate. `FlagView`, `HlAmbience`, `HlOffFx` and the charge drone in `HlFeel` rely on `AudioListener.volume = 0` set in `HlGame.Update`; scenes without HlGame (Lab, Dev, viewers) and the first frame stay audible. If those scenes are used in automated runs, set the listener in the hook too.
- asmdef: adding both `UnityEngine.TestRunner` and `UnityEditor.TestRunner` to the editor-only asmdef is correct and does not leak.

## Removed tips

- Pod, extract and Netsight-after-wave-1 are gone. Extraction is still told by the briefing line ("activate the uplink at the far point, hold the zone", BriefingScreen.cs:56), the extract strip, sub-line and arrow in HlHud, and the zone-charge moment tip. That is enough for the uplink/extract flow. The pod has the world marker only; if the playtester sees players ignore pods, add a pod moment tip (`HlEv.PodMarker` is still emitted). Dead strings now unused: `TipText.ExtractCard*`, `ZoneHoldCard` (FirstRaidTip.cs:10-20); remove or keep for the strip, and confirm they are not used by the strip before deleting.

## GDD-D105

- Row is in the newest-first position above D104, seven columns, status Accepted 2026-11-13 by kr0, matching D101-D104. The quote is kr0's with one `[...]` elision, which is fine. I could not check the sentence "basically, for training we want to let the user explore features ..." against kr0's message in the task (it was elided there); transcribe from `feedback/human/` if it is not already there.
- gdd.md Teaching text has no build wording (R chip, TAB are only in the prototype spec). hardlight.md and hardlight-tdd.md are updated and describe the new files; the TDD claims `HlRunner` calls `TipsFor`, unchanged.
- The old GDD sentence "none of these after the player's first extract" is gone and `hl.firstExtractDone` is only deleted on reset: fine.

## Open
- None needing kr0 beyond the optional pod tip.
