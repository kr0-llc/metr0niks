# Review: uplink HOLD E juice (408fc83c) and zone dome (ad955509)

Verdict: **pass**, no must-fix. Four should-fix items. Reviewed from the commits on `worktree-agent-a83a885d20748a2ff`; line numbers are in the files at ad955509. Read-only; nothing committed.

## Must-fix
None. The brief's "comms obey Show tips" does not hold in this diff: `HlHud.cs:302` calls `comms?.Feed` before the partner filter, and `HlHud.cs:613` calls `comms.Tick` unconditionally. `TipSettings.Show` is read only in `TickTips` (`HlHud.cs:674`). The comms always show, as wanted.

## Should-fix (newest first)
1. **Missing test: comms with Show tips off.** Nothing in `HardlightUplinkJuiceTests.cs` sets `TipSettings.Show = false`, so a later change could gate the comms again unseen. Add a `TheHud_TypesTheComms_EvenWithTipsOff` test (copy the one at ~line 194, with tips off). Also check that the `H` key (`HlHud.cs:677`) does not hide the comms.
2. **Fun risk: the dome's "cut" seam can paint over enemies near the edge.** `HlZoneField.shader:87,111,114` add colour and alpha (`+cut*0.5`, `*1.4`) over anything within 1.6 m of the dome surface, not only the floor. An enemy or mech touching the edge gets a bright, half-opaque wash at the moment wave 5 closes in. Narrow the band to about 0.5 m, cap the cut alpha at about 0.25, or fade it where the scene is not the floor (compare the scene's world y). While it emerges (`_Grow`) alpha reaches the 0.6 cap on the whole rim (`:115-116`), for 6 s while wave 5 drops. Lower the cap during `_Grow`. Have the playtester confirm that enemies at the edge can be read.
3. **Silent no-draw path.** `ZoneFieldPass.cs:29` returns without drawing if the active target is the back buffer. `requiresIntermediateTexture` (line 22) should prevent this, but nothing logs it or tests it. Add a one-time `Debug.LogWarning` or a play-mode test that checks the dome draws with post-processing off.
4. **Missing test: reduced effects on the field.** `TickField` (`DistrictView.Field.cs:50-51`) halves the emerge glow and stops the scroll under `FeelSettings.Reduced`, but no test pins `_Drift == 0` and `_Grow == glow*0.5`. Add one. The same goes for the ring shake in `HlHud` (the `calm` branch).

## Checks passed
- **Views only.** The diff touches `Runtime/`, `Shaders/`, `Tests/` and `design/prototypes`, nothing under Sim/Core/Gen/Net. `Time.unscaledTime` and `Time.y` appear only in views.
- **HOLD E.** `HoldText`, `HoldPrompt` and `InReach` ("Hold E. Patch us in.") all use HOLD E. A grep of the Hardlight code and docs finds no "PRESS E". `ThePrompt_SaysHoldE_NeverPress` asserts it.
- **Fill follows ActivateT.** `ExtractHud.HoldFill` is unchanged and still reads `ActivateT` plus render time. The tone pitch uses the same value. A let-go drain only runs while `live <= 0`, and `ActivateT > 0` cancels it.
- **Lock-in once.** `UplinkVoice` latches `locked` per `Activated` and resets on `ExtractOpen`. A partner's activation locks it in too, which is intended. The tests cover this.
- **Comms once per event.** `CommsPicker.Once` uses a bit per beat. The queue drops stale beats. The card is top left (y -268), clear of the crosshair and the partner card. The lines are 8 words or fewer. Frames are built once per line. The `Upl1nk` pink digit follows the brand rule (pink on the digit only inside words).
- **Render pass.** The `RecordRenderGraph` usage is correct:
  - It uses `AddRasterRenderPass`, `SetRenderAttachment(activeColorTexture)` and `UseTexture(cameraDepthTexture)`.
  - It calls `UseAllGlobalTextures(true)` and sets a static render func, with no captured state.
  - It uses `RasterCommandBuffer.DrawMesh` directly.
  - Its event is `BeforeRenderingPostProcessing + 1`, after the ink pass, so bloom still catches the seams. It is enqueued per Game camera only, in `beginCameraRendering`, and unhooked in `OnDestroy`.
  - Cost is one draw, one material and one mesh (72x18 verts) built once.
- **Other prototypes.** The pass lives in `Hardlight.Runtime` and is hooked only by `DistrictView`. MetroLab and Legacy use their own passes. The shader sits in `HlShaderRefs.asset`.
- **Dome readability.** There is no depth write. The shader depth-tests itself (`ZTest Always` plus `clip`), so mechs in front hide the dome correctly. Alpha is 0.025 to 0.3 on the face, and `_Fade` drops to 0.45 inside, so it reads from inside. Only the seam and the emerge are strong (item 2).
- **Allocation.** `TheZoneTick_AllocatesNothing` measures with `GetAllocatedBytesForCurrentThread`. The material uses cached property ids.
- **Third-party assets.** None. The mesh, shader and audio are procedural (`HlSynth`).
- **Docs.** `hardlight.md` (controls row, Next) and `hardlight-tdd.md` (new view bullet, shader list) were updated in the same commits.

## Notes for kr0
- A pink `1` in "Upl1nk" extends the brand's pink-0 rule to a second digit. kr0 asked for "Upl1nk", so it is kept. Say if only the 0 should be pink.
- The comms strings sit in `Ui/Comms.cs` and have no lore ids yet. The strings have no `content/text` entry and the lore-writer has not seen them. The notice above for a bark is not canon until kr0 accepts them.
