# Review: web telemetry and feedback, game side (commit 4a213508), round 1

Reviewer read the diff cold against BOARD.md (2026-11-18 plan), TDD-D44, `design/plans/2026-11-18-online-play-plan.md` and `tools/web/serve.mjs`. Nothing was run (no Unity, no WebGL build). Reads only.

Verdict: desktop is safe, the Sim is untouched, the wire format matches the server. One real web defect in co-op, one in the jslib meta that a first WebGL build will show at once, and some UX and recorder gaps.

## Must fix before a browser test

1. **Co-op F2: typing in the form drives the mech.** `Runtime/Diag/BugReportPanel.cs:98-104` (FromHotkey) and `Runtime/HlGame.cs:322`. In co-op the form cannot pause, so it only sets `SettingsOpen`. `HlGame.Update` rewrites `run.InputMuted = IsPaused` every frame, and `HlRunner.cs:280` polls input unless `Paused/Held/InputMuted/DevMuted`. So W, A, S, D, space and the mouse reach the mech while the pilot types a bug description. Fix: while the form is open in a NetLive raid, set `run.DevMuted = true` (the flag the co-op dev console uses for exactly this, HlRunner.cs:280 and :316) and clear it in `WatchHotkey` when the form closes. Do not use `InputMuted`: HlGame overwrites it each frame.

2. **The jslib meta is bare, and the folder is nested.** `unity/Assets/Hardlight/Web/Plugins/WebGL/hl-web.jslib.meta` holds only a guid, and there is no other jslib in the project to copy from. Unity regenerates it as a PluginImporter on first import, so a batch build probably works. If it does not, the build fails at link time with an undefined `HlWebPost`. Fix: open the project once, or hand-write a PluginImporter meta with `platformData` enabling WebGL only (Any off, Editor off, Standalone off), and commit it. The jslib itself is fine: `UTF8ToString`, `mergeInto`, `Module.hlWeb` and the status polling are correct.

## Should fix (do in the same pass, small)

3. **F2 path never shows "Sent".** `BugReportPanel.cs:128-133` (Poll) and `:107-120` (WatchHotkey). On success Poll sets `Open=false`. In the same frame WatchHotkey sees `Open` false, closes Settings and resumes, so the pilot gets no confirmation (and a send that fails after a Cancel shows nothing at all). Fix: on `st == 1` keep a 1.5 s "Sent. Thank you." toast, or hold `Open` true for ~1.2 s (a `closeAt = Time.unscaledTime + 1.2f`) before closing. The title-screen path (Settings > Diagnostics) does show the status.

4. **The 4000 event cap can drop the outcome.** `Web/RaidRecorder.cs:62-64`. When the cap is hit every later event is dropped, including `extracted`, `lost`, `boss_down`, `extract_open`. A kill-heavy late raid then ends with no end event. Fix: keep a small reserve, for example let `kill`, `scrap` and `crate` stop at 3800 and let the rest go to 4000.

5. **Resync or rejoin in co-op sends a second raid.** `Runtime/Diag/WebHost.cs:27-28`. The BOARD plan itself notes `StartNetRaid` rebuilds from the log (second `Start`), which makes a new `Raid` object. The old one is finished as "quit" and a new raid_start, raid_end and raid JSON follow, and the fast-forward events are recorded again. Fix: skip a rebuilt raid whose `Seed`, `LevelNo` and `Tick == 0` match the one just finished within a few seconds, or at least tag the continuation (`resumed:true`). It can wait if co-op web is not in the first test.

6. **raid_start without raid_end for a dev raid.** `WebHost.cs:41-45` vs `:52-53`. `Dev(raid)` is tested at Begin and again at Finish. A pilot who turns a switch on mid-raid has sent raid_start but never raid_end. Fix: re-check at the first Step and flag `devSeen`, or send raid_end with outcome "dev" and no raid file. Low value; drop if kr0 does not care.

## Can wait

7. Per-second allocations on web only: `RaidRecorder.cs:50` (`new[] { e.X, e.Z }` for every live enemy every second). Fix: reuse the array in `lastEnemy` (`TryGetValue` then write in place). `EnemyPos` scans `raid.Enemies` per kill; fine at this size.
8. `Step` under rollback or a tick that moves backwards writes a second sample for the same second (`RaidRecorder.cs:44-46` only compares `sec == lastSample`). Use `sec <= lastSample`. Not reachable solo.
9. A page close or tab kill sends nothing for the open raid (no raid_end, no raid JSON; only session_start and raid_start). Expected for a polling design; say so in the TDD or add a `visibilitychange` keepalive raid_end later.
10. `hl-web.jslib`: `Module.hlWeb.status` is never pruned (one small int per post, so a leak of a few hundred bytes per session); the URL is root-relative (`/api/...`), so a build hosted under a sub-path or in an itch iframe will 404. Both are fine for the Firebase plan; note the second in the TDD.
11. Memory on a 4K or retina browser: the PNG is capped at 1280 px (good), but the post builds the base64 string (about 2-4 MB), the JSON StringBuilder, then the UTF-8 copy for the DllImport, so around 25 MB of transient managed and heap memory for one send. Check the WebGL heap growth setting in the first build; the 6 MB server cap is respected for 1280 px shots.
12. `BugReportPanel.cs:67-69` Fit blits through a default-format temporary RenderTexture; in a linear project the colours of the PNG may come out slightly off. Look at one `shot.png` in the first browser test.
13. F2 when `game.ended` is true: HlGame closes Settings every frame (HlGame.cs:326), so the form opens and is cancelled at once. Harmless.

## Checked and fine

- **Desktop unchanged.** `WebHost` turns itself off in `Awake` on non-web (no Update). `BugReportPanel.Update` adds one `Application.platform` compare per frame; `Grab`, `Save` and the SettingsScreen layout take the old branch when `HlWeb.Enabled` is false (shotView stays null, so the new `if (open && shotView != null)` line is skipped and the original `else if` still runs). Zip flow, `OpenFolder`, desktop Cancel and Status text are the same. `FetchSink` returns 0 off WebGL, so nothing can be sent from the Editor or itch builds. No send on desktop in code.
- **Sim safety.** `RaidRecorder` and `WebHost` only read `Raid` (Mechs, Enemies, Tick, State, Seed, LevelNo, Dev, Spec, District.Grid) and take `SimEvent` after the views. No `Sim/` file changed in the commit. The only writes outside web code are `game.SetPaused` and `SettingsOpen` in the F2 path, which the pause menu already does; solo pausing goes through `run.Paused`, so StateHash and co-op ticks are untouched.
- **Wire format against serve.mjs.** Field names `build`, `uid`, `text`, `shot`, `box`, `system`, `inRaid`, `level`, `raidSeed`, `districtSeed`, `tick`, `mech{x,z}` match; the server needs only an object, derives the path from `safe(build)` and strips `shot`. Event bodies are tiny (4 KB); raid JSON is capped at 900 K chars (the server takes 1 MB) with the grid dropped past it; keepalive is used only for the event route (64 KB limit not at risk); feedback text is 500 characters.
- **Privacy.** Posts carry the build id, a random 32-hex guest GUID (PlayerPrefs, pseudonymous), seeds, positions, the typed text, the screenshot, and `BugReport.SystemText` (OS, CPU, GPU, RAM, screen). No device name, no hardware id, no relay code, no player name (`hl.name` and `hl.nettoken` are not read). The screenshot can show the player's name tag or relay code if on screen; the form says what is sent (`WebLine`).
- **JSON writer.** Invariant culture, escapes, NaN to 0, key/value comma handling correct; `Raw("null")` after `Key` is handled.
- **Recorder logic.** Raid change detection (`cur != tracked`), phase-left finish as "quit", the 3-frame wait, the `finished` guard against double sends, and dev raids sending no raid file are all correct as written. Step sampling at 1 Hz from the first frame is right.
- **Cursor and pause.** `SetPaused(true)` is called before `SettingsOpen = true` (SetPaused closes Settings, so the order matters, and it is right). `WatchHotkey` restores pause or the cursor lock on every exit path I traced (Esc, CANCEL, Sent).

## Docs

`hardlight-tdd.md` and `hardlight.md` were updated in the commit. Add to the TDD: items 9 and 10 above (what is lost on page close; root-relative URLs) so they are not found in a browser test.

## Round

Round 1 of 3. Hand items 1 and 2 (and 3 to 6 if cheap) back to the implementer.
