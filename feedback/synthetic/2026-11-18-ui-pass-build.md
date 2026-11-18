# UI pass build note, 2026-11-18 (release pass, branch ui-pass)

Implementer, small-fix route (view only, no rule changes). Inputs: `qa/2026-11-18-playtester.md`, `qa/2026-11-18-anomaly.md`. After-captures (1280x720 Game view, sandboxed save): `art/hardlight/playtest/2026-11-18-release/after/`.

## What changed, by item

1. **Boss name.** `HlHud`: bar label, banner (`BossBanner.WordFor`) and beat (`ExtractHud.BossKindOf`, `DropBossFor`, `ChargedFor`) read the live boss's `BossKind` (else the wave table). `PlayerWords.Warden`, `BossName`. Capture 01 shows WARDEN. **Barrage tells**: `WardenFx` shell discs are filled from the call (`WardenFeel.ShellFill`, 35% to 100%, line 0.6). Note: the thin orange circles in playtest shots 24/25 are the HUD's off-screen threat marks (`HlHud.Arrows`, Marked enemies), not barrage tells; they are unchanged.
2. **City map locked op.** `CityMapScreen`: an open op whose raids are unbuilt shows `LOCKED · COMING SOON` on a gunmetal button (opaque when disabled) with a grey lock glyph. `Ops.KindBuilt` untouched. Capture 02.
3. **Death camera debris.** `HlBursts.ClearLens` drops shard and dust particles within 2.2 m of the lens-to-pivot line each frame (`HlFeel.LateUpdate`, off in Netsight). Falling district chunks themselves are drawn by `DistrictView` (buildings thread): not touched.
4. **HUD over the threat.** `HudCover`: the Uplink card and the top line fade to 35% while a street enemy (not the boss) is under them, back to 100% when clear (4/s). Card size unchanged (layout tests pin it). Capture 04 (wave line faded over a walker).
5. **Garage.** The first-visit tip takes the "Opens..." pill's place; NEXT line on an ink strip; HACK THE PLANET tag smaller and lower (`GarageStage`); upgrades the bank cannot pay say `NEED n MORE` (powers button dark). Captures 05, 05b.
6. **Small text.** OVERCLOCK chip line 22 px (`EffectChips.LineSize`); pod labels Bangers 32 (`LoopHud.PodLabelSize`); a Bandwidth ▼ whose neighbour is within 36 px puts its key on its left (`HudText.KeyOnLeft`); map controls `[1] [2] cast`. Yellow zigzag legend: skipped (they read as the overpass deck's bracing in the hologram, not a map symbol; needs the tech-artist to say what they are).
7. **Wording.** COPY SAVE CODE on the map and rest stop, save-code toasts; First Light splash says FIRST LIGHT (`DropSplash.OpTitle`); receipt says `Rubble` when no span fell; Dao's solo card says CONTRACT (SHARED in co-op only). **Wrecking crew 400 blocks**: a tuning number (`RulesProfile.ContractBlocks = 400`), display is right; left for the difficulty thread.
8. **Dev.** `spawn ... ring`; `setup elites N` uses it (solo). Co-op dev spawns stay the sim's row (`RaidDev`, Sim not touched).
9. **QA-1** `OpFlow.Result` sets `Propaganda` from the pilot's total (same rule as `CampaignExtensions.Advance`). **QA-2** `PropagandaTargets` caches per District object (weak reference).

Coordinator follow-ups: merged `claude/vigilant-shtern-42492f` (tree = theirs + the ui-pass diff, since the QA commit was rewritten upstream); HlGame's IMGUI op note is now a uGUI strip (`TickOpNote`); two tests stale against the First Light rule now read `NextRaidPreview`; the boss word scan allows WARDEN.

## Tests

Scoped EditMode, all green after the merge: HardlightUiBuildTests 75/75, HardlightTipTests 8/8, HardlightOpFlowTests 39/39; before the merge: HardlightHudLayoutTests 26/26, HardlightExtractViewTests 51/51, HardlightCityMapViewTests 31/31, HardlightGarageViewTests 17/17, HardlightFeelTests 71/71, HardlightWardenFeelTests 24/24, HardlightOverclockFeelTests 20/20, HardlightPropagandaFeelTests 12/12, HardlightPropagandaTests 21/21, DevSetupTests 54/54, DevConsoleTests 81/81, HardlightKrewCommsTests 15/15, HardlightShipCheckTests 23/24 (1 inconclusive: batch canvas 1280x720). `npm test` passes.

## Notes for the verifier

- After an EditMode run in this Editor, Play can throw `MissingReferenceException` (destroyed static sprites, domain reload off) and HlGame.Update NREs; `EditorUtility.RequestScriptReload()` clears it. Pre-existing, not from this pass.
- No PlayMode test added (no input-timing change).
