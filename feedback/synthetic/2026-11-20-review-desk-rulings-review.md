# Review: Review Desk rulings 2026-11-20 (round 1)

Reviewer, 2026-11-20. Plan: BOARD.md "Review Desk rulings 2026-11-20 (thread Apply Review Desk decision rulings)" and its three build notes. Rows: GDD-D147 (6, 7), GDD-D149, GDD-D144, GDD-D140 (kr0's receipt note); kr0's words in `feedback/human/2026-11-20-review-desk-marks.md`. Commits: b6f9acc, 24b8a5c, a4640b5, dfd5c28, bdc4ccc, 99bd979, 52e0cf7.

Checked here: `HardlightWalkerPackTests` and `HardlightJuggernautShoulderTests` in the .NET harness (`--no-build`, 30/30 pass). Views not compiled (no Unity); member names grepped.

Every Sim path I traced is deterministic: integer tick clocks, list-order loops, raid `Rng` only, no clock or Unity reads, and every new field hashed. The bash push goes through `MoveBody`'s 0.5 m sub-steps and the grid edge counts as a wall (`RaidWorld.cs:52-68`), so a bash cannot push a mech through a wall or out of the map. Pack-called drones are `Called` with `Owner` -1, so they pay nothing (`RaidCombat.cs:293`, Perfect and Tandem guards) and do not count toward the Juggernaut's `calledAlive`. Save v6 migration and code v9 are correct: `SeenBytes` is in `OpBlockBytes`, v8 is refused, and `Validate` checks both masks. The "seen" timing matches the row: `SeeSafehouse` runs before `ShowOpPhase`, and inside `TakeVow` it runs before `Save.Vows` changes, so the offer it records is the one on screen.

## Findings, worst first

### 1. major: the Marked exemption turns the lurk off 20 s after a wave's last drop (D149 rule mismatch)
`Sim/RaidPack.cs:60` (`packOn`: `!b.Marked`), `Sim/Raid.cs:675-676`.

D149 says "the **last walker** of a wave (Marked) never lurks". In the code, `Marked` covers much more than the last walker:
- `updateWave` marks **every** enemy still alive once the queue is empty and `TailT` reaches `CloseInAfter` (20 s).
- It also marks every enemy once `alive <= MarkLast` (2).
- In wave 5, `Minors5Full` marks every enemy after the same 20 s.

So a roof camper who waits 20 s after the last drop sees every walker drop its lurk, walk back under the roof and get shot. That is the exact cheese kr0 asked to remove. The pack call needs 10 s of lurking, so it barely fires before then.

- **Fix:** the architect picks a narrower exemption, for example: only when `alive <= MarkLast`, or only the wave's last living walker, or the tail mark ends the lurk with a rush instead of a hunt.
- **Test:** add one where a roof camper outlasts `CloseInAfter`. Today `AMarkedWalker_NeverLurks` only sets `Marked` by hand.

### 2. major: a jet jump dodges the shoulder bash every time (D147 (7) against rejected alternative (g))
`Sim/RaidShoulder.cs:77` (`Math.Abs(q.Y - b.Y) >= ShoulderRise` skips the mech).

- A jet climbs about 11 m in its 0.6 s burn (`JetVy` 20, `JetGravity` 6), so it clears the 4 m band well inside the 0.7 s tell.
- The jet cooldown is 1.2 s against the bash's 6 s, so a hugging pilot can jet on every ring and never be thrown.
- The row's own rejected alternative (g) is "a bash that a jump or dash clears (the push is the point; the ring is the warning)".
- The rule text says "every mech **on the ground** inside 9.5 m", which reads the other way.
- **Ask:** the architect settles which reading holds.
  - If (g) holds: hit any mech whose feet are within the ring's column up to, say, `BossHeight`. A jumping mech is still shoved; only a roof clears it.
  - If the jump dodge is intended, strike (g) from the row.
- **Test:** either way, add one for a jet during the tell.

### 3. major: the co-op protocol was not bumped for this sim change
`Net/HlBuild.cs:14` (`Protocol = 25`).

- b6f9acc and 24b8a5c change the sim: boss speeds, new hashed fields, pack AI, and new `Rng` draws in `packCall`.
- Every earlier sim change bumped `Protocol` so that mixed builds refuse each other at join (13 through 25). With 25 kept, a pre-change peer can join a post-change host and desync on the first walker or Juggernaut.
- The implementer's note flags it as unclaimed. It needs an owner before the verifier pushes: `Protocol` 26, plus the Protocol row in `hardlight-tdd.md` §11 (still "= 25").

### 4. major: a known red EditMode test ships
`Runtime/EnemyViews/JuggernautRig.cs:378`, `Tests/JuggernautPoseMain.cs:30`.

- `WalkRef`/`ChargeRef` are still `3.0f`/`7.0f * SpeedK`.
- `HardlightJuggernautViewTests.ViewSpeeds_MatchTheSim_OnceSliceSLands` (line 789) now gets past its Inconclusive guard (BossSpeed 6.0 > 5) and fails on kr0's PC.
- The juicer's pass did not touch `JuggernautRig` (the bash pose is waiting on sim events). Move both refs to 3.3 and 7.6 before Done. Because the gait cadence keys off them, the walk would otherwise skate about 10%.

### 5. minor: a lurker that cannot reach its spot stands in the open forever
`Sim/RaidPack.cs:201-233`.

- `lurkTick` walks in a straight line to `PkX/PkZ`. `seekLurk` checks only the spot's floor, room and sight, not the path.
- If a wall blocks the walk, the walker pushes against it in the camper's sight. The think re-casts sight **at the spot** (line 210), not at the walker, and lurkers have no timeout (`unstick` skips them), so it never re-plans. The camper shoots it.
- **Fix:** on a think, also re-test the walker's own position, or cap the walk to the spot (as `PackSlotMax` caps a flank) and then back off.

### 6. minor: a backed-off walker wanders back into the open
`Sim/RaidPack.cs:78, 212`.

- Back-off stops at `LurkFar` 28 m even when the walker is in sight (line 212).
- The next think sees it there and backs off again. Past `LurkHold` 40 m it drops the role and follows the flow back toward the mech, then lurks again on the next think.
- So it cycles between 28 and 40 m, partly in the open, against "lurking walkers do not walk back into the open". Each re-back-off also emits `SquadMove` B 5 again, which spams the view cue every 0.5 s.
- **Fix:** hold the back-off point, and only end the lurk at `LurkHold` when the mech has moved, not the walker.

### 7. minor: trickle and Crackdown walkers can lurk and call all raid
`Sim/RaidPack.cs:60`.

- `packOn` does not exclude `Trickle`/`Crack` walkers, and the tail never marks trickle walkers.
- Their pack-called drones are not `Trickle`, so they join the wave's `alive` count. A drone called during the Approach lands in wave 5's count.
- No softlock (the tail marks the drones) and no pay, but the row is about the wave's walkers. Decide whether trickle and patrol walkers form packs. If they do, give their drones `Trickle`.

### 8. minor: the shoulder tell and its cancel play the swarm roar
`Runtime/Feel/RosterCues.cs:60-65`.

- `BossTell` B 7 is not owned by `MobCues.Owns`, so it falls to the roster's default branch: `Sfx.BossRoar` with a red flare, trauma 0.35 and punch 3.
- That plays on every shoulder drop **and** on every cancel (V 0).
- Until the juicer's ring and pose land, map B 7 to a quieter cue and silence V 0, or own it in `MobCues`.
- Related view gaps for the juicer's item 5:
  - the pack call (`BossCall` X2 2) is owned by `MobAiFx` but has no case there, so it is silent;
  - `SquadMove` B 5/6 has no cue.

### 9. minor: the bash keeps a pending spear slam
`Sim/RaidShoulder.cs:85`.

- `shoulderBash` sets `ShoveT` but leaves `SlamDmg`/`SlamBy`.
- A mech bashed while an Elite spear shove is still pending slams into the next wall with the spear's damage (`spearWallSlam`).
- Clear `SlamDmg` there (the Bulwark and the boss ram have the same gap; the bash makes it likelier next to Elites in the Uplink).

### 10. minor: tests missing for co-op and a wall
- Every new test is solo. Add a two-mech twin run for the pack and the bash:
  - the ram beat is per mech;
  - `PkMech` flips when the nearest mech changes;
  - `packTick` runs per mech.
- Add a bash against a wall: the mech stops at the wall and never ends inside it.

### 11. minor: a typed seed reuses the seed base (D144 "each campaign sees different offers")
`Core/Campaign/Campaign.cs:325`.

- The implementer's open edge: `SeedBase` takes a typed seed or `ClimbSeed`. A new campaign started with the same typed seed shows the same vow offers.
- Low risk, since the collection resets with the campaign. List it under Open questions, or draw `SeedBase` from a fresh roll whatever the climb seed is.

### 12. minor: no "new card" mark on the Vows tab
`Runtime/Ui/CollectionScreen.cs:328-349`.

- Vow and chapel stickers are built but never switched on (posters and monsters use `UnseenPosters`/`UnseenMonsters`).
- The row does not ask for one, but `SeeSafehouse` already returns true when the collection grew. The juicer can use that later. Not a blocker.

### 13. minor: commit hygiene
- b6f9acc adds shoulder fields that it does not hash; `HashShoulder` is only wired in 24b8a5c. Harmless now that both are pushed, but a bisect landing on b6f9acc gives a hash that misses live state.
- The build note says `Raid.cs` "got four hook lines"; the diff shows three.

## Rules checked and matching

**D147 (6), speeds:**
- walk 3.3 x `SpeedK` and charge 7.6 x `SpeedK`;
- the gallop and its 8.4 cap unchanged.

**D147 (7), shoulder bash:**
- 9 m and 4 m reach, 2.0 s count, drains x2, frozen while `Weak` > 0 (core included);
- tell 0.7 s, ring 9.5 m, 16 x `DmgMul`, 16 m in 0.35 s, treads not pushed;
- a stagger or Blackout cancels (`bossClock`);
- cooldown 6 s and 4 s enraged, counted from the tell; the count resets;
- fires from the walk only;
- both Juggernauts bash, the Warden never.

**D149, the pack:**
- lead and flanks: 16 m at +-75 degrees, then behind; the 4 s slot cap;
- 0.8 s ram gap per mech, the sprint's ram included;
- roof: 4 m for 1.0 s; lurk spot within 12 m and out of sight, else back off to 28 m; at most 4 rays;
- rush after 0.5 s down, sprint wait waived once;
- call after 10 s, then every 15 s, at most 2 alive, pays nothing;
- a Decoy beats every part;
- the Marked exemption as written, but see finding 1.

**D144, vows:**
- the offer is unchanged (a passed-over vow stays in the pool; held vows are left out);
- `VowsSeen`/`Chapels` are set when the Safehouse is shown, never on a dev campaign;
- a new campaign starts empty (`NewCampaign` builds new `Records`);
- the Vows tab shows name, kind and text, or "?" when unseen.

**D140 note, receipt:**
- "NEW IN BESTIARY · n" is a non-scrap line, dropped before any scrap line when the receipt is full.

**Item 6, Crackdown meter (views):**
- members exist (`CrackdownPts`, `CrackTiers`, `Sfx.FarSiren`, `CrackdownTier` A = tier);
- the reduced-effects paths are still.

## Hand-off
- To the implementer: 1 (after the architect's call), 2 (after the architect's call), 3 (with the verifier), 5, 6, 7, 9, 10.
- To the juicer: 4, 8.
- Open questions for kr0 via the architect: 2 (does a jump clear the bash?), 11.
