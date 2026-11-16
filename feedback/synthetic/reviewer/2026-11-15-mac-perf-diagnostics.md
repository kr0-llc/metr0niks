# Review: Mac performance and diagnostics (round 1)

Reviewer, 2026-11-15. Diff `2207e2e6..12137caf` against the BOARD plan "Mac performance and diagnostics" and its implementer note. No GDD rule touched; no `Sim/` or `Core/` file in the diff, so no reference-sim comparison applies and the Sim hash should stay empty. Findings come newest problem first. Each has a verdict and says what to do.

## Must-fix

**M1. The body lag is still frame-rate dependent for one-tick impulses: dash, dash end and jet. That is kr0's case, and the test does not cover it.** (`ActorViews.cs` `Capture`/`Render`, `HardlightDiagTests.Lag`)
- `Capture` runs once per tick (`StepOnce`, and `StepFrames` in co-op), so `PrevVel`/`CurVel` hold only the last two ticks of a frame.
- A dash sets `Vx/Vz = dir * 22` in one tick (`Raid.cs:305`). A ground dash end clamps back to top speed in one tick (`Raid.cs:288`).
- At 30 fps, or at 60 fps with uneven 0/1/2-tick frames (no VSync, the Mac case), the frame that steps 2 ticks shows the impulse only if it falls on the frame's last tick.
  - If it does, `ExternalAccel` holds the saturated target for a whole frame (1/30 s), which is twice the impulse.
  - If it does not, the frame sees the next tick's ~0 and the lean is lost.
- So a dash leans 0x or 2x at random below one tick per frame. That is the same visible inconsistency S3 was meant to remove.
- `BreakerLag_PeaksMatch...` passes because `Lag()` feeds a 30-tick linear ramp (constant acceleration). The plan asked for "a tick-velocity sequence with a dash impulse".
- Do:
  - Make the test a one-tick velocity step: 0 to 22 m/s held, then back to 8. Run it at 30, 45, 60 and 144 fps and with an uneven 0/1/2 tick pattern.
  - Then fix the hand-off so the velocity change of every tick since the last render reaches the lag once, with a hold that does not depend on frame length. For example: in `Capture`, add up `CurVel - PrevVel` over the frame's ticks. Hand the Breaker that sum as an impulse to the pitch and roll springs, or as an acceleration over `max(frame dt, Dt)`. Clear it after `Render`.
  - Keep the 10% bound.

**M2. The bug report can miss the last ~20 s of the perf log, which is the moment of the glitch.** (`DiagLog.cs` `PerfLogWriter`, `BugReportPanel.Save`)
- The writer has a 64 KB `StreamWriter` buffer, about 20 s of rows at 60 fps.
- `Build` copies the live CSV from disk without flushing it.
- The plan's flow is "play until it happens, then Report a bug". The rows nearest the glitch are the ones still in the buffer.
- Do: flush the live writer before `BugReport.Build`, for example with a static `DiagLog.FlushNow()` called at the top of `Save`. Add a test that writes rows and builds without disposing, then asserts the last row is in the zip.

**M3. Zip in the shipped Mono player is unverified and has no fallback.** (`BugReport.Build`)
- The text and log entries use the default (Deflate) compression. Mono's `DeflateStream` calls the native `MonoPosixHelper`. Medium stripping keeps `ZipArchive`, since it is referenced directly and makes no reflection calls, but the native side and the universal (x64+ARM64) Mac player have never run this code.
- If it throws, `Save` shows "Not saved" and leaves a truncated `.zip` in `bug-reports/`.
- Do:
  - Verifier: in a Linux player build and the Mac build, run Save once and unzip the result. This was already listed as gate (6). It blocks Done.
  - Implementer: on any exception, delete the partial file. Retry once with `CompressionLevel.NoCompression` for every entry (stored entries skip `DeflateStream`). If that also fails, copy the same files into a plain `metr0niks-bug-.../` folder and open it.
  - Add a test that the partial file is removed when an entry throws.

## Should-fix

**S1. The lag holds its last value while no tick runs: pause, raid end, report screen, `Held`.** (`ActorViews.Render`)
- `Render` runs every frame and keeps handing over `TickAccel(PrevVel, CurVel)` from the last tick.
- Pause mid-dash, or end the raid mid-jet: the hips stay leaned (up to 9 degrees pitch and 6 degrees roll) until the next tick.
- The old path settled to zero, because velocity was constant and the frame difference was zero.
- Do: hand over zero acceleration once the frame stepped no tick and more than one `Dt` has passed since the last `Capture`. M1's per-frame sum does this for free.
- Also check the spawn and revive frame: the first `Capture` takes `PrevVel` from zero.

**S2. Privacy: Player.log carries the OS user name and relay codes.** (`BugReport.Build`, `CopyIn`)
- The system text is clean (no device name or unique id, and tested).
- The copied Player.log has full paths such as `/Users/<name>/...` (Unity's Mono path lines, and our own `bug report saved: <path>` line). Co-op sessions also log `hosting relay code=` and `joined relay code=` (`NetSession.cs:87,118`).
- The spec says "no device name or unique id is written". That holds only for `system.txt`.
- Do:
  - When copying Player.log, Player-prev.log and the CSV error lines, replace the user's home folder (`Environment.GetFolderPath(UserProfile)`) with `~`. Mask `code=XXXX`.
  - Add one line to the form: "The zip includes the game's log and this screenshot."
  - Add a test that a log containing the home path comes out with `~`.

**S3. Render scale may break the ink outline width.** (`DisplaySettings.Apply`, not covered by any test)
- `HlLook.cs:398-406` sizes the outline in pixels from `Screen.height`.
- `InkOutline.shader` and `HlInkOutline.shader` step texels with `_ScreenParams`, which URP does not scale by `renderScale`; `_ScaledScreenParams` is the scaled one.
- At 75% or 50%, lines may come out too thick, too thin or patchy, on the very Mac setting the READ ME recommends.
- Do: the verifier captures one raid frame at 100%, 75% and 50% (Linux player is enough). If the lines differ, the fix is a tech-artist follow-up (the shaders are outside this claim). Until then, the READ ME should say "Render scale" only after Retina off has been tried.

**S4. The TDD's "allocation-free per row" is false while logging.** (`DiagLog.LateUpdate`)
- `(float)lowField.GetValue(run.Chase)` boxes a float every frame.
- The reflection itself is safe under Medium stripping: `low` is read and written by `ChaseCamera` code, so the field survives.
- Do: either change the TDD 11 wording, or in the next slice that claims `ChaseCamera.cs` add a public `Low` getter and remove the reflection. Log that in the plan's follow-ups.

**S5. Opening the folder on Windows with a %20 path is unverified.** (`BugReportPanel.OpenFolder`)
- `new Uri(dir).AbsoluteUri` gives `file:///C:/Users/.../Metr0niks%20Hardlight%20Raid/bug-reports`.
- macOS and xdg-open accept this. Unity's Windows `OpenURL` has a history of double-escaping.
- Do: the verifier checks it on the Windows build or with kr0. If it fails, use `Application.OpenURL("file:///" + dir.Replace('\\','/'))` on Windows only.
- In every case, the status line should show the full folder path as well as the file name, so a tester can find the zip when the folder does not open.

## Notes

- **N1. Typing in the bug description still reaches game keys.**
  - `H` hides the tips (`HlHud.cs:749`) and `F8` toggles reduced effects.
  - Esc unpauses with the form still open. It comes back open later with its text, which is fine, but the screenshot is held in memory until then.
  - Low impact. Skip the H handler while `BugReportPanel.Instance?.Open`, or accept it.
- **N2. The screenshot has no HUD.** In the solo pause, the HUD is hidden while Settings is open (`SettingsModal.HideHud`), so the shot shows the world only. The title screen leaves the empty drawer box in the shot (implementer note 5). Acceptable for round 1. The verifier should look at one shot.
- **N3. VSync is now on in the Editor too.** `DiagHost.Ensure` applies `vSyncCount 1` in Editor play mode. Editor perf captures (`tuning-runs/*mob-perf*`) are capped at refresh from now on. The verifier should record this in `tuning-runs/README.md` next time, or have QA runs set `ForceVSyncOff`.
- **N4. `FrameStats` covers less than 2 s above 120 fps.** Its 240-frame ring holds about 1.67 s at 144 fps. Say "last 240 frames or 2 s" in the spec, or grow the ring to 512.
- **N5. Toggling the log restarts the session file.** Each off-to-on starts a new file and prunes, so three toggles delete older sessions. Acceptable. Mention it in the consent line only if testers complain.
- **N6. The raid's last frame can snap.** When the raid ends mid-frame, the leftover `acc` is smaller (implementer note 1), so the final `Alpha` changes and the last frame can snap by under one tick. Cosmetic. Tick count, stepping order and float order are identical, and the 2000-frame equivalence test covers them.
- **N7. Retina switch: correct.** It is captured before `try`, set only for `StandaloneOSX`, and restored in `finally` before `SaveAssets`. A failed build leaves `ProjectSettings.asset` clean. Both tests restore the setting.
- **N8. Settings UI.** The new rows match the existing IMGUI rows. "Done" sits outside the scroll view, so it is always reachable. The verifier should capture the drawer in the solo pause, in co-op and on the title screen (the 360x430 area) to confirm the scroll view does not push Done off.
- **N9. No scope creep.** Every edited file is within the claims. `ChaseCamera.cs`, `Sim/**`, `Core/**`, the URP assets and `ProjectSettings/**` are untouched. The GDD is not touched; the spec and TDD were updated. `Breaker.LagStep` changes the Lab's roll easing from `6*dt` to `1-exp(-6dt)`, which is negligible at 60 fps and in the plan.

## Hand-back

Implementer: M1, M2 and M3 (fallback and cleanup); S1, S2 and S4 wording. Verifier, after that: M3 player zip on Linux and Mac, S3 render-scale captures, S5 Windows folder open, N8 drawer captures, EditMode `--filter Hardlight`, Sim diff hash `da39a3ee`.

# Round 2 (reviewer, 2026-11-16)

Diff `12137caf..ffe60586` (commits c8d7e5b5..c7094148, plus the BOARD note). Code was read, not run. There is no `Sim/` or `Core/` change.

## Round-1 items

- **M1, fixed.** `Diag/TickLag` keeps each tick's acceleration for exactly one tick of sim time. It integrates the per-tick `LagTarget` (clamped before the integration) over the visual time `(ticks - 2 + alpha) * Dt` that the frame covers. That interval matches `Lerp(Prev, Cur, alpha)`, and the loop bounds `first = floor(from/Dt)+1` and `last = min(ticks-1, ceil(now/Dt))` are right. Co-op advances `acc` in `StepFrames` (`HlRunner.cs:432,443`), so `Alpha` is meaningful there too. The test now uses a one-tick 0 to 22 m/s step and the 8 m/s dash end, at 30, 45, 60 and 144 fps and with an uneven 0/1/2-tick pattern. That is the right case.
- **S1, fixed.** When the visual time has not moved, the impulse is zero. The first tick has no acceleration, and a dead mech's clock keeps up. All three are tested.
- **M2, fixed.** `PerfLogWriter.FlushAll()` runs at the top of `Build`. The test checks that the last buffered row is in the zip.
- **M3, fixed in code.** A failed attempt deletes the partial file, retries with stored entries, then falls back to a plain folder. Two tests cover this through `EntryHook`. `ZipArchive` is touched only inside `WriteZip`, so a type-load or `DllNotFoundException` is raised at that call, inside the `try`. **Still a verifier gate:** one real Save in the Linux and the Mac player, and unzip the result.
- **S2, fixed.** The home folder becomes `~` (both slash styles), `code=` values are masked, and the form now says the zip includes the log and the screenshot. Tested directly and through a copied Player.log.
- **S4, fixed.** The TDD wording now says the reflection read boxes one float per logged frame, and the follow-up getter is noted.
- **S5, partly fixed.** The status shows the full path in a selectable field. The Windows `%20` folder open is still for the verifier.
- **S3, N8.** Still with the verifier: outline captures at 100, 75 and 50% render scale, and drawer captures in the solo pause, in co-op and on the title screen.

## New in round 2 (none must-fix)

- **R2-1, should-fix (small).** `CodeRx` (`code\s*[=:]\s*\w+`, ignoring case) also masks lines such as `error code: 404`, `exit code=1` and HTTP or Netcode status codes, which helps debugging. Anchor it to what we log: `relay code=` (`NetSession.cs:87,118`). Add a test that `error code: 404` survives.
- **R2-2, note.** `Files()` reads Player.log, Player-prev.log and up to three 20 MB CSVs into strings and runs the regex over all of them. That can be about 120 MB of UTF-16 plus the byte copies, and possibly a few seconds' freeze on Save in Mono. It is only a hitch, and the game is paused. If the verifier sees it, skip the regex for the perf CSVs (they hold numbers and error lines; the home replace is enough).
- **R2-3, note.** On Windows the home replace is case-sensitive, so a `c:\users\name` written in a different case stays in the log. Use `Regex.Replace` with `IgnoreCase` on Windows only, or accept the gap.
- **R2-4, note.** `TickLag.TimeAt` is a float of the whole raid's ticks. After 30 min the step is about 1.2e-4 s, or 2% of a 144 fps frame. That is fine for raid lengths. Each `Init` creates a new `TickLag`, so nothing carries across raids.
- **R2-5, note (game-feel, not this slice).** A one-tick dash saturates the target (9 degrees) for one tick only, so the dash lean peaks at a few tenths of a degree. The test asserts only more than 0.1 degree. That is the same size the old path gave at 60 fps, so it is not a regression. If kr0 wants a visible dash lean, that is a juicer follow-up: a dash-start pose, not a larger lag.

## Verdict

Round 2 passes the code review. There are no must-fix items. R2-1 is a one-line regex change and a test, and can go in with the verifier's pass or the next touch. Done is gated on the verifier: the player zip on Linux and Mac (M3), render-scale captures (S3), the Windows folder open (S5), drawer captures (N8), EditMode `--filter Hardlight`, and the Sim diff hash `da39a3ee`.
