# Review: Collection round 2, megacorp ads and kills (reviewer, 2026-11-20)

Scope: `git diff 8714c441~1 8714c441` (26 files) plus docs commit 64aa6a08, against the BOARD.md plan, GDD-D135/D140/D141, TDD-D45 and the exploit-hunter plan audit. No Unity here: Runtime and UI code was checked by reading every called API. Engine-free build (`/tmp/claude-0/simbuild`): **Build succeeded**, no errors. Tests were not run (Unity only).

## Verdict: ship (approve). No must-fix.

Nothing breaks the build, a rule, a save or determinism. Three doc/pin items below are should-fix.

## Must-fix

None.

## Should-fix (docs and pins; none blocks the push)

1. **`design/prototypes/hardlight-tdd.md:229`, stale Protocol row.** It still reads "`HlBuild.Protocol` = 26 (26: ...". Code, tests and line 143 say 27. Prepend "27: the megacorp ads join the propaganda target list (list and FNV grew), sim change, no message change" and change the leading number. A spec claim the change made false.
2. **`unity/Assets/Hardlight/Tests/HardlightPropagandaTests.cs:343`, seed 4 and 42 list pins are 0.** The test is `Inconclusive`, so it neither passes nor guards the list until the verifier re-records on the PC (`HLPROPPIN` log lines) and sets the real count and FNV. The plan says "re-pinned". Open item for the verifier, and the counts quoted in the comment are the old State-only ones.
3. **Stale rule text of 8 cuts and "met" monsters.**
   - `design/gdd.md:342` (8 cuts, State only; Collection section), `:344` ("monsters they have met"), `:671` (glossary: "torn (8), the monsters met (7)").
   - `design/prototypes/hardlight.md:133` ("POSTERS n OF 8").
   CLAUDE.md folds accepted rows into the GDD at the milestone, so this can wait; just do not forget it. The GDD must not keep saying 8 and "met" after kr0's ruling.
4. **Exploit-hunter EX-2 (boss card goes to the last hitter in co-op)** is still open by design (no pay, kr0's call). Not a defect of this diff; leave it on BOARD.md Open questions if it is not already there.

## What I checked and found correct

- **Mask width.** `PosterCuts = 14`, `PosterMaskAll = (1 << 14) - 1 = 0x3FFF`, `MonsterMaskAll` 7 bits; both int32. `CampaignSave.Validate` (CampaignSave.cs:89, :90) refuses bits past each mask. `Campaign.BankExtract` masks `PropCuts` and `Killed` again before OR-ing into the record, and the bonus is `Count(newCuts) * 9` at most 126, clamped through `Rules.MaxBank`. The `(int)bonus` cast is safe.
- **Order.** `Collection.PosterIds` (8 State, then 6 b-*) equals the order of `BoardRefs.Cuts` (checked by eye line by line; `HardlightCollectionTests` also pins it). `PropagandaTargets.CutOf` goes through `PosterIndex(Cuts[i].Id)`, so a cut with no id gets 255 and sets no bit; `propTear` guards `Cut < PosterCuts`.
- **Resume code.** `CampaignCode.Version = 10`, layout unchanged. Tests: `AVersion10Code_RoundTripsTheLastAdCut`, `AVersion9Code_IsRefusedAsOlder`; the `for v < Version` loop in `CampaignCodeTests:51` and the two version asserts (CampaignCodeTests:144, VowsTests:162) say 10. `CampaignSave.CurrentVersion` stays 6 as planned.
- **Protocol 27 everywhere.** `HlBuild.cs:14` is 27. Every `AreEqual(.., HlBuild.Protocol)` is 27: NetCoreTests:786, :971, HardlightSalvageTests:221, HardlightTuneDataTests:177, HardlightFlagTests:32. A grep for 26 next to Protocol finds only the TDD row (item 1) and old review notes.
- **SeenMask gone.** No reference to `SeenMask`, `seen(`, `seenKinds`, `seenBosses`, `RaidResult.Seen` or `res.Seen` remains in `unity/` (code, tests, Dev console). The remaining `seen` hits are local `out int seen` variable names in `HardlightCollectionTests.cs:188/201/214` (harmless; rename to `killed` for tidiness) and unrelated `TipSettings.Seen`/`Seen` flags.
- **Kill credit.** `killedBy(b)` runs in `killBot` after the `Part` early-out (a leg or platform never files) and `gripShot`, before scrap. It skips `Thrown` (also never reaches `killBot`), `LastBy < 0` and `LastBy >= Mechs.Count`, and `MonsterBit` returns -1 for anything but the five kinds and the two bosses. A `Boss` is the Warden when `W != null` (the Warden's `killBot` at `RaidWarden.cs:519` runs with `W` set) and the Juggernaut otherwise; a rider Sniper is an `EnemyKind.Sniper`. The swarm that dies with its boss goes through `rosterDown`, not `killBot`, so it credits nobody. `killed[]` grows to `Mechs.Count`; `KilledMask` is bounds-safe.
- **Warden gate.** `CampaignExtensions.Collected` strips the Warden bit unless `WaveTable.WardenSwitch(RulesProfile.Default)`; `PropagandaFeel.MonstersToAnnounce` does the same for the card. The dev console `RaidDev.cs:125` sets `LastBy = 0` and calls `killBot`, but `Dev.Used` makes `Collected` return 0 and the card code returns on `Dev.Any/Used`.
- **Nothing banked wrongly.** `Collected` returns (0, 0) for a dead pilot, a dev raid and an out-of-range index; `OpFlow.Result` and `Campaign.CompleteRaid` (`!alive` branch) zero `Killed` as they zero `PropCuts`. `Advance` banks `PropCuts` and `Killed` only with the scrap path, so a lost mission banks nothing.
- **Determinism.** `killed[]` is a per-raid array, not hashed and never read by sim logic. The only hashed change is the target list (ads join it, `Protocol` 27). `dropIn` lost only the `seen(e)` hook, which was a pure OR. No float, clock or Unity read added under `Sim/`. `PropagandaTargets.FromBoards` drops the State filter; the list is still built from the district seed with every look switch default, so both machines match.
- **Runtime/UI APIs (no compile available; read each call).**
  - `CollectionScreen.AtlasOf(BoardRefs, int)`: `refs.state` and `refs.commerce` are `Texture2D` (BoardRefs.cs:26); `BoardCut.Fac`, `Faction.Commerce` exist; it returns `Texture2D` and is assigned to `Texture`/`RawImage.texture`, fine. Used by `PictureUv` and `ReportScreen`.
  - `bestiary.json` `hint` and the `EntryFile { string hint; Entry[] entries }` JsonUtility class (private `[Serializable]`, matches the JSON); `Hint` falls back to `UndiscoveredLine`.
  - `HlUi.Label(parent, text, size, color, pos, box, align, shoutFont, outline)` matches the two new caption calls; `Caption` is a `Color`.
  - `PropagandaFx` polls `raid.KilledMask(runner.LocalIdx)`; `HlRunner.LocalIdx` is public (HlRunner.cs:34).
  - `ReportScreen`: `CollectionScreen.AtlasOf` and `PictureUv` are public static; the "of 14" line comes from `PosterCuts`.
  - Layout (1920x1080 reference): 8 tiles x (190+16) = 1648 wide and 6 under them, inside the 1720 wall; captions sit above each row; the EditMode layout test covers it.
- **Tests added** cover: spawn alone files nothing, kill files, assist does not, co-op killer only, Part none, rider Sniper yes, boss kill, downed pilot, ad bits 8 to 13, shared cap and Crackdown +2 (`ATornMegacorpAd_IsAsLoudAsAStateBoard`), `PosterIds` pinned to `BoardRefs.Cuts`, Core v10/v9 and bit 14 refused.

## Fun and scope notes

- A rider Sniper only dies to a pilot after the platform breaks; the card can come mid-fight. The plan limits it to one card at a time (`monstersShown` bit loop); that holds.
- The first-raid pool of 126 (EX-1) is a measure-first item that kr0 accepted ("pay size is fine").
- No scope creep: the Enforcer card, trophy and turntable stay in `design/proposals.md`.
