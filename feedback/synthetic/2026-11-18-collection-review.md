# Review: Collection, poster art and monster discovery (2026-11-18)

Diff: `git diff 28f7f39a~1..HEAD` on claude/project-thread-8wvrvk. Rows: GDD-D135 (amended), GDD-D140, GDD-D141, TDD-D45.

**Verdict: pass, ship. No must-fix.** Nothing found that breaks the build, a rule, a save or determinism.

Checked:
- Core, Gen and Sim build clean (`dotnet build`).
- Engine-free dotnet run: 170 tests, 169 pass. The one failure is `HardlightCoopReplayTests.TandemRevivePairKeepsItsStateHash`. BOARD already lists it as failing before this slice (D138 re-pin owed), and nothing here touches a raid without a propaganda list. Not caused by this slice.

## Must-fix

None.

## Rules and save (all hold)

- **+9 at BankExtract** (`Campaign.cs:237-244`): `PropCuts & PosterMaskAll & ~Posters`. Count x 9 is computed in long, and `SweepScrap` is applied when `sweep` is true. The wallet is clamped at `MaxBank`. Unknown bits are dropped. All three `CompleteRaid` paths pass the right flag: no op or foreign step is true, `!full` is true, a full step is false. Bits are set only here, so a death (`Lose`) changes nothing.
- **Downed pilot and dev raid** (`CampaignExtensions.Collected`): returns 0 when `Dead`, `Dev.Any` or `Dev.Used`. Solo dev spawn goes through `ApplyDevInput`, which sets `Used` (`RaidDev.cs:75`). `Warden` bit is stripped while the shipped switch is off, which covers a spec-forced Warden raid. Climb `Advance` and `OpFlow.Result` both call it.
- **OpFlow.cs 3 lines**: a death zeroes `PropCuts` and `Seen`. The op-not-open path zeroes `PropCuts` but leaves `Seen`, so the bestiary still banks there; scrap is zeroed on that path, so this is the intended reading, not a bug.
- **Resume code v7**: `Version` 7 appends Torn, Posters, Bestiary. `OlderBuild` refuses versions 1 to 6, and the checksum is checked before the version. `Validate` refuses stray bits, and `CampaignCodeTests` round-trip and refusal tests pass.
- **Masks are not hashed**: `propCuts` and `seenKinds` are never read by the sim. `Cut` is mixed into `propFnv`, so the Protocol bump to 16 is right. Both Protocol asserts in `NetCoreTests` are updated.
- **SeenMask hook**: a single `seen(e)` in `dropIn` after `EnemySpawn`. `Part` is ignored. A rider Sniper on the Warden counts as a Sniper, which is correct. A boss is read lazily by `Boss`, so there is no tick-order problem. The deck boss is a Juggernaut.
- **Sim rules**: `PropagandaCuts` is set only under `credit`, so a collapse by an enemy gives nobody a cut. The cap does not block collecting a cut (consistent with the "past the cap +9" chip).
- **Exploit-hunter**: EX-2 (dev and Warden), EX-3 (Sweep), EX-5 (chip ORs the raid's own tears) and EX-6 (last hit) are folded in. EX-1 and EX-4 are left to kr0, as planned.

## Runtime and UI API check (no Unity here; checked by reading)

Every call exists with a matching signature:
- `HlUi` members (Canvas, Node, Img, Label, Button, SetText, Panel, Hatch, Ring, Paper, Dark, Ink0).
- `BoardRefs` members (Load, state, TryUv, Cuts, Fit, Into, Pic).
- `FeelSettings.Reduced`, `UiSfx.Play(Sfx, float, float)`, `UiCues.Sticker`, `Sfx.UiConfirm`, `Sfx.UiClick`, `Sfx.Scrap`, `Sfx.Whoosh`.
- `HlAudio.Play(Sfx, float, float, Vector3?)`, `runner.Game`, `Raid.Dev` and `Raid.Propaganda[].Cut`.
- `ReportScreen.Mid` and `CountTime`.

Other checks:
- **Resources paths**: `Ui/Portraits/enemies/{drone,walker,sniper,tick,bulwark,juggernaut,warden}` exist as JPGs, matching `MonsterIds`.
- **bestiary.json**: `JsonUtility` with `{entries:[...]}` matches the `EntryFile` and `Entry` classes. The extra `note` field is ignored.
- **Layout**: the feel tests' bounds check out by arithmetic. Tiles and cards fit 1920x1080, none overlap, and the report strip sits right of the receipt.
- **Phase.Collection**: appended to the enum (no reorder). `DefaultButton`, `RefreshUi`, Esc and `HlMusic` are handled.

## Should-fix (not blocking)

1. **Pin hashes are 0** (`HardlightPropagandaTests.cs`, `Pins`): `TheList_IsPinnedForSeeds4And42` stays Inconclusive until the verifier records `HLPROPPIN` for seeds 4 and 42 in Unity and writes them in.
2. **Garage entry is not wired.** `CollectionScreen.Open` has no caller. The only entry is the title's COLLECTION word, which the plan wanted in the garage too. The hand-over line for the garage-hub thread is on BOARD.
3. **`HlLook.DriverT` and `CameraFor`** (`HlLook.cs:120`, `HlGame.cs:454`) do not list `Phase.Collection`. Opened from the garage, the day/night look may follow the raid and the camera falls to the city orbit. The collection's 0.94 plate hides most of it. Add the phase to both lists.
4. **Co-op**: `InCoop` requires `Phase == Garage`, so while the collection is open from a co-op garage, `InCoop` reads false. `ShowGarage` restores it, but check that a lobby event arriving meanwhile is not mishandled.
5. **Title words row** is 900 wide (`TitleScreen.cs`). One more word adds roughly 160 px and may overflow it. It does not clip, but check at 1280x720.
6. **Same-tick double tear of the same new cut** shows two NEW chips (`PropagandaFx.cs`, `before` strips the bit). Cosmetic, pay is unaffected.
7. **Docs owed by the architect**: `design/prototypes/hardlight.md` (title word, screen, Q/E keys) and `hardlight-tdd.md` (Phase.Collection, code v7, masks). The juicer was not allowed to edit `design/`.
8. **Unity compile is still unverified** for Runtime, Dev and Tests (the new feel tests included). The verifier should compile and run `Collection*`, `CampaignCode`, `Propaganda*` and `HardlightGoldenHashTests`.
