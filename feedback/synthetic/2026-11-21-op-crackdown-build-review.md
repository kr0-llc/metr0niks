# Review: Op Crackdown build (GDD-D158), round 1

Reviewer, 2026-11-21. Branch `claude/project-thread-u0zl01`, `git diff origin/main...HEAD` (54 files). Read cold against GDD-D158, GDD "Crackdown", "The campaign" and "Collection", and the BOARD plan with its implementer and juicer notes. No Unity here, so compile was checked by hand: member names, signatures, usings, enums. Only Core was compiled by the implementer.

**Verdict: pass with items.** I found no compile break, no co-op desync path and no save or code asymmetry. kr0's rules hold in code:

| Rule | Where it lives |
| --- | --- |
| Tier 1 at 300, then one every 750, no top | `HlTune.CrackTierOf`; `CrackRow` clamps the table at 12, while the stat scale keeps growing |
| Stolen plans add +1,250 to this op only | `p.Crack`; `Exposed` is cleared by `Clear` and `LoseOp`, and `StopRules` reads it only in an op |
| Expunge records takes -1,000, floor 0, refused at 0 | Expunge path |
| Lore is kept for good | `Records.PlansLore`, untouched by `LoseOp` |
| From tier 5, health ×(1 + 0.08 × (tier − 4)) and damage ×(1 + 0.06 × (tier − 4)) | `dropIn`, on every kind except Boss and Part, so waves, sites, Convoy and Strike spawns and patrols all get it |
| Extra wave mobs 1, 1, 2, 2, 3 from tier 6, walkers from 8 | Wave 4's extras join its last Held group |
| Patrols of at most 3, bought by budget, upgraded from tier 5 | `CrackGroupPlan` matches every table row I traced (tiers 2, 4, 5, 6) |

## Items, worst first

1. **A dropped link that cannot rejoin loses the op.** Plan EX-1 says a pilot whose mission was ended by "the host left, the link dropped" keeps their op. `HlGame.Coop.cs` `NetEnded` returns early on `NetErr.Dropped`, so the only way out is the pause menu's leave. That runs `Abandon`, then `EndByDeath`, then `LoseOp(own)`, and the pilot loses the whole op for a network fault. Do one of these:
   - Route a leave after `Dropped` through `KeepOpAfterRoomEnd`.
   - Put the case to kr0 as a quit, since the pilot pressed leave.

2. **A crash while a teammate extracts still counts as a loss.** The plan's default for kr0's open case is "counts as extracted, not lost; keep the op at the mission's start". The implementer did not build it (BOARD, Open). `ResolveInterrupted` still runs `LoseOp`. Either build the keep or get kr0's answer; for now the build deviates from the plan default.

3. **The co-op rule in the GDD is wider than the code.** The GDD says "the highest meter in the room". `NetHost.RoomCrack` counts only connected pilots whose own op is the room's op, plus the host's climb clock in a climb room (EX-2). The code follows the plan. gdd-keeper should state the narrower rule so readers do not take it for a bug.

4. **Proposed lore ships in the build.** `CollectionScreen.PlansLorePlaceholder` holds the first candidate text from `content/text/_proposed/` until kr0 picks. That is not canon, and the Riot Captain's page has no card to show on. Keep it off the Review Desk's "done" list. narrative-consistency should check the lines once kr0 picks.

5. **Bulwark patrols are new and unplayed.** A patrol Bulwark drops through `dropIn` at a node chosen by `pickNear(walks)`, which is walker footing; its body is larger. The verifier should capture tier 6 and later patrols for clipping into geometry and for the shield's facing on landing.

6. **Stale comments.** Each now describes a rule that no longer holds:
   - `HlGame.cs:338, 365` still say "joins the campaign meter" and "keeps the mission's points".
   - `HlGame.Ops.cs:277, 279` still cite GDD-D154.
   - `RaidCrackdown.cs:35, 64` call the start tier "the campaign's".
   - The `ReportScreen` doc comment still says LoseRaid.

7. **For the exploit-hunter audit (not bugs):**
   - `LoseOp` keeps `OpSeed`, so a deliberate wipe redraws only the stops on the same layouts. This is a reroll for a Defector or Bazaar at the cost of the op's progress.
   - `CrateOps` survives a loss.
   - A same-op guest at a different step takes the room's end meter (`EndCrack` matches by op id), but `LoseOp(false)` leaves that guest's op standing.

## Checked and fine

- **Compile:** I checked every new reference in Net, Sim, Runtime, the UI and the tests, and each resolves. Covered: `NetHost.OpId`, `PilotInfo.CrackOp`, `OpAfter.CityMap`, `Campaign.Progress`, `Collection.Has`, `MonsterIds` and `PlansLoreKey`, `Stops.Unit`, the `CrackdownStrip` members, `StopText.DefectorPrompt`, the `UiCues`/`UiMotion`/`StopFeel` members, `HlHud.Hazard`, `Enemy.DmgMul`, and the queue codes 0, 1, 2 and 5. No reference to a removed member is left (`CrackTiers`, `CrackGroup`, `CrackdownShare`, `StepCrack`, `CrackHold`, `InRaidCrack`, `LoseRaid`, `TakeWipe`, `CrackTimeEvery`).
- **Determinism:**
  - Setup carries only `CrackStart`, and `RulesFor` applies it in both `Build` and `NewLog`.
  - `DevSetup` is untouched, and the 0xD153 hash is off at the defaults.
  - The stat scale reads `CrackdownScaleTier`, an int, so sites placed before the first tick land at the start tier.
  - The guest reads PilotSet's trailing `I()` reads behind `r.More`, and the op id is range-checked.
  - The meters, 2,000 against 500, hash alike in `NetCoreTests`.
- **Save and code:**
  - Save 10 has `Crack`, `ClimbCrack` and `PlansLore`.
  - v9 migrates them to 0 and clears `Exposed` outside an op.
  - `Validate` refuses a meter or `Exposed` outside an op, and lore bits beyond the 8 types.
  - Code 15 writes and reads the trailing 12 bytes symmetrically, and bits 3 and 4 are refused.
- **The LoseOp paths:**
  - A wipe runs `EndCrack`, then `LoseOp`: step 0, a new Run, full armour, and stops, stall, `Exposed` and `Crack` all at 0, with `Paid` and the bank kept.
  - `Abandon` and a crash in this pilot's own step lose the op the same way.
  - A foreign step, or a guest in a climb room, moves nothing.
  - A room-ended mission keeps the op with no meter.
  - A quit at a stop, or the resume through `StartOp`, keeps the op without rewinding.

## Owed

- `unity recompile` and the full EditMode suite.
- Re-recording, on kr0-linux, the op replays that reach tier 5.
- The verifier's op 2 pace run.
- game-feel build mode on tiers 5 to 10, which is the fun gate.
