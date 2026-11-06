# Review: TDD-D28 part 1 (commits 9369f04, 7f23267), round 1 of 3

Newest problem first. Paths under unity/Assets/Hardlight/.

## Blocker / high

1. **A tune whose only change is MechSpeed counts as default and is silently dropped.** Sim/HlMoveTune.cs `IsDefault`
   compares `Hash()`, and `Hash()` leaves MechSpeed out ("MechSpeed is hashed by the raid already"). Consequences:
   - NetMsg.cs `Setup`: `bool tuned = s.Move != null && !s.Move.IsDefault;` writes flag 0, so a host with only MechSpeed changed sends the default and the guest builds at speed 8 (desync, or at least a wrong raid).
   - InputLog.cs `Flags` has the same hole.
   - DevConsole.cs:284 `run.Tune = t.IsDefault ? null : t;` makes `tune MechSpeed 12` a no-op that reports "(default)".
   Fix: make IsDefault compare every wire field (`ToArray()` against Default's, with `==`), or add MechSpeed to the IsDefault check. Add a test: MechSpeed-only tune goes through Setup round trip, Replay and `tune`. EachChangedField_ChangesTheRaidHash does not catch it because its `Fields` list evidently skips MechSpeed.
2. **SniperView still reads the const.** Runtime/EnemyViews/SniperView.cs:99 `aim.y - HlTune.ChestY + 0.15f`. With MechScale != 0.65 the lock ring sits at the wrong height, and the sim (RaidEnemies.cs:193 uses `Move.ChestY`) aims elsewhere. View only, no sim state, but the sniper telegraph lies. Use the raid's `Move.ChestY`.

## Medium

3. **Wire form depends on reflection and a count check only.** HlMoveTune.cs `WireFields = typeof(...).GetFields(...).OrderBy(Name, Ordinal)`.
   - Order is deterministic (ordinal name sort; the GetFields result order is not relied on). No dictionary, no float compare.
   - Weak spot: the check is `v.Length != WireFields.Length`. Renaming a field, or adding one while removing another, keeps the count and silently maps values to the wrong fields. Adding a field changes the count, so old and new builds refuse, but only if both are built from different commits and HlBuild.Id differs; in the Editor Id is "dev" and two dev runs match.
   - The Protocol bump to 3 is manual: nothing ties it to the field set. Fix: send a hash of the sorted field names (or the names themselves) in the Setup message and refuse on mismatch, or make Protocol derive from it.
   - The mismatch path throws `InvalidDataException` in `R.Setup()`; confirm the caller in NetClient.cs:82 catches it and surfaces a refusal rather than dropping the connection (not verified).
4. **`tune` has no range checks.** DevConsole.cs:280-285 accepts any finite number: `tune MechScale 0` or `-1` gives zero or negative radius, height and Len (NaN/Infinity are rejected by `Num`). Division by MechHeight in ActorViews.ScaleFor, and Nav, could blow up. Clamp MechScale to the Lab slider range (0.4..1) and positive ranges; reject negative gun/drone/walker numbers. Field names are validated (TrySet throws "no tune field"), reset works, net refusal works (`c.Mutates && Ctx.Net`, line 69). The no-arg list uses `typeof(HlMoveTune).GetFields()` re-sorted; it matches WireFields order by construction but is a second copy of the logic: use a shared `HlMoveTune.WireNames`.
5. **NetHost.Tune is never set** (Net/NetLink.cs:146 builds the host, nothing assigns `Host.Tune`), so a tuned net raid cannot be started. Intended as a seam; harmless today. Rated low-medium: the Setup/Build/Hash path for a tuned guest is only covered by NetCoreTests, not an end-to-end session. Either wire it to HlRunner.Tune (and refuse with the dev flag off) or say in the TDD that net tuning is not reachable.

## Low

6. **PileReach does not follow MechScale** (known). At MechScale 0.4 the pile reach stays 1.4*LenK*0.65 (about 5.7 m) while the mech is 4 m tall: the pile hits from much too far, and HlAutopilot uses `Move.PileReach` so the bot is consistent. Lab only; the TDD states it. Acceptable if the Lab slider note says so; otherwise add a `PileReachK` or derive it.
7. **Lab previews and the garage use the default scale** (ActorViews.MechScale => ScaleFor(Default), LabAnim.cs:35,52,104, HlGame.cs:309). The Lab MechScale slider changes the sim but not the preview clip scale. Cosmetic.
8. **Test gaps:** (a) no test for MechSpeed-only (item 1); (b) no test that NetMsg rejects a wrong field count end to end (check NetCoreTests only covers the happy round trip); (c) no test for `tune` with an out-of-range value; (d) no test that SniperView/ActorViews follow a tuned scale (views, acceptable).

## Checked and fine

- Default HlMoveTune adds nothing: Raid.cs:900 `if (!Move.IsDefault) Move.Hash(ref h);` (but see item 1 for the hole). Non-default hashes all fields in fixed declaration order with `h.F`; no reflection in the hash path.
- Derived properties return the exact HlTune const at the default scale (`D(...)` checks `MechScale == HlTune.MechScale`, exact float compare of an unmodified copy: safe because the default is copied, not computed). `BossHeight` default returns `HlRoster.BossHeight`.
- Raid construction paths: HlRunner.cs:209, RaidSetup.Build, InputLog.Replay and LabSession.Build all pass the tune (copy via `With`). QA runner and tests build with defaults only, consistent with their own logs. No place builds a raid with defaults while another side holds a tune, except the unset NetHost.Tune (item 5). Replay passes `mechSpeed: null`, so Move.MechSpeed is used: right.
- Remaining `HlTune.X` reads outside Tests are only: SniperView (item 1, a bug), HlRoster.BossHeight (const definition), TripoRig comment, HlMoveTune defaults. DevConsole noclip, HlRunner idle aim and Raid.cs now use `Move.`.
- Spec/TDD: hardlight-tdd.md rows 56 and 191 match the code, except they claim "the sim reads them as Move.X" with no mention of SniperView, and say hashing is complete (item 1 contradicts "the five fields hash inside the term" for MechSpeed-only). Add a line on the Protocol 3 flag byte and the field-count refusal.
