# Review: Blackout shutoff and Structural mark removal (round 1 of 3)

Reviewed commit 91e77c5 (the tree was committed while I read; same content as the working-tree diff), against BOARD.md plan, GDD Netsight/Edge cases, GDD-D74 to D77. Nothing was compiled or run (no Unity here); this is a cold read.

## Verdict
No compile blocker found. One test blocker (stale golden hashes, disclosed by the implementer). A few medium/low items.

## Removed-symbol sweep (grep across unity/Assets, including Tests and Legacy)
- `NearestPillar`, `MarkPillar`, `ChunkMarked`, `StructuralMark`, `BlackoutSight`, `SightAt`, `Chunk.Marked`: no live reference remains. Only hits are the comment at `Hardlight/Runtime/Feel/HlBlackoutFx.cs:38` and the reflection checks in `HardlightBlackoutTests.cs:416-431` (which look the symbols up by string, so they compile).
- `\bMarked\b` hits all refer to `Enemy.Marked` (Ping / last-of-wave mark), which is kept on purpose: `Raid.cs:46`, `RaidSniper.cs`, `RaidEnemies.cs:119`, `HlHud.cs:369`, `ActorViews.cs:390`, `HlAutopilot.cs:27`, `NetsightScreen.cs:357`, tests. `HlEv.Marked` is a different event and stays.
- `Power.Retired2` is used in `Bandwidth.cs`, `HardlightNetsightTests.cs:194`, `HardlightBlackoutTests.cs:425`. Nothing still names `Power.StructuralMark`.
- Every new member the new tests call exists with a compatible access level: `Raid.SpawnAt` (public), `Raid.Spawn` (internal), `firePile` (internal), `hitEnemy` (public), `Dev.God`, `FixedClock.Hz/Dt`, `PilotInput.WithSlot/Netsight/Fire`, `Pod.Landed/T`, `Raid.PodsStolen`, `Chunk.Cells`, `CampaignSave.NewCampaign/Migrate`, `Campaign(save, rules=null)`, `CampaignCode.Prefix`, FNV in the test matches `CampaignCode.Fnv`.

## Findings, newest problem first

### 1. blocker (test failure, not a compile error): golden hashes are stale
`unity/Assets/Hardlight/Tests/HardlightGoldenHashTests.cs:17`
> `const ulong Level1Solo = 1442810185276686400UL, Level3Pair = 13441307415414255284UL;`

`District.Hash()` no longer mixes `c.Marked` (`Sim/District.cs` ~line 425) and `StateHash` includes `District.Hash()` (`Raid.cs:808`), so every raid hash moves, whatever the run does. The Perfect-pays-only-on-connect change also alters `Bandwidth.Value`. Both tests will fail until re-recorded in Unity (Editor value, per the comment in that file) in the one commit the plan promised, with the reason in the comment. The commit message already says this is pending; it stays a blocker for "Done". Do: verifier re-records both and notes GDD-D74/D77 as the reason.

### 2. medium: drone positive-control test depends on unverified pod pickup geometry
`HardlightBlackoutTests.cs:234-241` (`ADroneShutOff_TakesNoPod_AndAnAwakeOneStillDoes`)
> `Assert.AreEqual(1, Taken(false), "an awake drone over the pod takes it");`

The awake case needs the drone (hover height `DroneHover` above the pod) to be inside the pickup test in `RaidPods.cs` (~lines 55-127) within 2 s. I could not confirm it uses horizontal distance. If it uses 3D distance, the control fails and the test says nothing about the rule. Do: when the run happens, check this one first; if it fails, put the pod and drone in the same state a real chase reaches (drone `PodId` set, close enough).

### 3. medium: first-contact timing assumptions in new tests are tight
- `AnEntrant_ShutsOffOnContact...` (`:129-141`) lets the walker hunt a mech for 4 s before the circle is teleported onto it (`:136`). A walker that has reached the mech may have been separated or pushed by `Separate()`; the test only needs `w.Off` close to `Blackouts[0].T` (0.1 tolerance), which holds, but `Assert.AreEqual(0f, w.Off, "outside it is awake")` at `:134` sits 60 m from the circle with radius 24, fine.
- `EveryKindInsideTheCircle...` (`:78-79`) asserts exact x/z after 1 s. `Separate()` runs after `updateBot` (`Raid.cs:180`) and moves enemies that overlap; with one enemy per raid and the mech 12 m away this is fine, but a Sniper or Boss with a large radius placed by `SpawnAt` is untested here. Low risk, flag only.

### 4. low: Perfect-stagger and half-payout are enforced through different mechanisms
`RaidCombat.cs` (~line 241)
> `PerfectHeavy = b.LastKind == HitKind.Heavy && b.LastGrade == Grade.Perfect && b.Off <= 0,`

Matches GDD line 404 ("always pays the half") and Edge cases. Note `LastKind`/`LastGrade` are still hashed, so determinism is fine. A kill from a non-Perfect heavy while shut off is unchanged. No change needed; the test `AKillOfAShutOffEnemy_PaysTheNormalHalf_EvenOnAPerfect` sets `Off = 5f` directly, which is a fair stand-in.

### 5. low: a sniper that lands from a hop is shut off for the full circle time, not the 3 s landing cap
`Raid.cs` `updateBlackouts` skips `State == EState.Jump`; `blackoutOnLand` is only called from `stepDrop`. A sniper hopping into a circle is caught on the next tick by the normal path (`landing=false`, so d = circle time left). GDD "Dropping in" says only enemies that drop in are capped, so this is arguably correct (it walks in). No change; mention to kr0 only if he reads the rule as "any enemy that lands".

### 6. low: stale text left behind (no compile effect)
- `Hardlight/Runtime/Ui/NetsightScreen.cs:162` legend still shows `(NetsightArt.Pillar(), MarkAmber, "MARKED PILLAR")`: the legend entry for a marker that no longer exists. Remove the entry.
- `Hardlight/Sim/HlEvents.cs:62` `PowerDenied,     // A mech, B power; V 0 short of Bandwidth, 1 no pillar in range` (1 no longer happens; Ping uses V=2).
- `Hardlight/Runtime/Feel/HlBlackoutFx.cs:38` comment still says the sim cuts sight to `BlackoutSight`; its blind-scribble view should now read as "shut off". Juicer pass is separate; note for it.
- `Hardlight/Runtime/Feel/HlPowerFx.cs:12,74` still describe the Structural mark crack code; `AddCrack` is now never called (dead code, compiles).
- `Hardlight/Tests/HardlightNetsightTests.cs:26` comment still mentions "Structural mark 2" in the default hand.

### 7. low: `blackoutIds` is not hashed
`Raid.cs` `int blackoutIds;`. Circle `Id`s are hashed, the counter is not. It is a pure function of the casts so two runs with equal inputs agree; only a hash taken after all circles ended could hide a divergence in the counter, and that cannot happen without a divergence elsewhere. No change required.

## Rule check against the GDD (all match)
- 24 m, 10 s, cost 40: `HlTune.cs` unchanged values; `BlackoutSight` removed.
- Boss: 30% of `BlackoutTime` = 3 s (`BossBlackoutFrac`), once per circle through `Blackout.Hit`; riders ordinary (test at `:339`).
- Late entrant: time left, floor 0.5 s (`shutOff`: `Math.Max(BlackoutMinOff, d)`).
- Drop-in cap 3 s (`BlackoutLandCap`), applied only from `blackoutOnLand` at landing.
- Overlap: `if (e.Off >= d) return;` keeps the longest.
- Reboot: `Wind = 0`, `Cd = max(Cd, 0.6)`, Tell/Charge/Slam/Roar reset to Hunt.
- Latched tick released (`Latch = -1`), drone falls then sits disabled, sniper stays on perch via `sniperBody`.
- Shut-off enemies take no pod (`RaidPods.cs`), still take damage and stagger (`Stag` ticks in `stepOff`).
- D77 Bandwidth: Perfect pays only on connect for pile, buster and winch (`perfectPays`).
- Events appended at the end of `HlEv` (`EnemyOff`, `EnemyOn`, `DroneDown`); no renumbering.
- Hash: `Off`/`OffFall` hashed only when active (golden stays valid for runs with no Blackout aside from item 1), circle `Id` and `Hit` list hashed in insertion order (deterministic, no dictionary or float-iteration risk). No clock or Unity reads in `Sim/`.
- Save migration: `Loadout.MigrateHand({1,2,5})` gives `{1,5,4}`; called from `CampaignSave.Migrate`, `CampaignCode.Decode`, `Campaign.ToLoadout` path (ignores an invalid hand) and `Raid.castSlot`. Power id 2 is never cast (`Bandwidth.Cost` default returns 0 and `castPower` returns on `cost <= 0`).

## Plan deviations to note (not errors)
- Plan said a `BlkImmune` id on the boss; the code uses a per-circle `Hit` list for everyone. Behaviour is a superset and is tested.
- Plan said re-record goldens in the same commit; the implementer could not. See item 1.

## Open for round 2
Item 1 (re-record) and a real compile and test run in Unity; items 2 and 3 only if those tests fail.
