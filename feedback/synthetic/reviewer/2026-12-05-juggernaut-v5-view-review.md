# Review: Juggernaut Robot V5 view (GDD-D268), one round

Reviewer, 2026-12-05. Uncommitted tree on `claude/project-thread-v1xab7` compared with HEAD d6b0f18a8. Plan: the BOARD row "Juggernaut Robot V5 view (GDD-D268)". GDD: "The Juggernaut" section, damage order item 12. View only: `git status` shows nothing under `Sim/`, `Gen/`, `Net/` or `Core/`, and there is no protocol bump. I did not re-run Unity. The hand-off gives only the BOARD line "JuggernautV5ViewTests 19/19". It has no utest output for the other boss suites, which now build v5 by default (see M3).

## Verdict

One must-fix item. The rest is minor and folds into the next slice. The state to clip table covers every boss state the sim sets: Hunt, Tell, Charge, Recover (after slam, smash, charge, hurl, quake, leap, release, broken grip), Jump, Slam, Roar (swarm, call, quake, phase 3), Block (tell and guard), Grab, Throw, Smash and Hurl, plus Off, Stag, Dropping, the landing and the shoulder bash. I checked every segment timer against the value the sim sets in `RaidBoss.cs` (BossTell 0.9, BossSlamTell 1.3, SmashTell 1.1, BlockTell 0.5 and BlockHold 3, GrabTime 0.9, ThrowTell 1.3, HurlTell 1.2, QuakeRingTell 1.2, CallTell 1, BossRoar 1, LeapTell+LeapAir, recovers 0.7 / 1.4 / 0.4 / 0.8). They match.

Other checks:
- No root motion (`applyRootMotion = false`, clips in place).
- The graph is manual and is destroyed in `OnDestroy`. In EditMode, `SweepDestroyed` frees it.
- The per-frame path (`Animate`, `Show`, `Choose`, `AddParts`) allocates nothing that I can see.
- The toggle re-shows every live boss through `ApplyTripo`.
- A missing GLB or missing refs make `Build` return null, and the boss stays on r12.
- Co-op: the view reads only `Enemy` and `Raid.Lobs`, which every lockstep peer has. `BossView.V5` is a local view switch (`NetPolicy.Any`, no taint). That is correct.
- The rules tests stay free of view types. `JuggernautV5ViewTests` uses `Hardlight.Runtime`, so simtest leaves it out.

## Must-fix (back to the implementer, once)

1. **The whole v5 body hides when the chase lens enters its box.** Where: `ActorViews.cs:701-716` (`HideAroundLens`) with `BossView.cs:342`.
   - What happens: `HideAroundLens` hides any renderer whose inner 70% box contains the lens. The v5 body is one `SkinnedMeshRenderer` whose bounds cover the whole boss, arms out (about 2.5 mech heights tall and wider than that). The slice gives the chase lens limb boxes (`AddParts`), so the camera keeps out of the limbs. That frees the camera to sit between the arms and the torso, which is inside the skin's inner box. There `forceRenderingOff` turns off the entire Juggernaut, and only the skull and vents (KeepDrawn) stay.
   - Why it matters: with r12, each Tripo part hid on its own. `HardlightShipCheckTests.ALensInsideTheJuggernaut_...` still passes because the "torso" it finds is now the whole skin. The test therefore pins the regression in place.
   - Fix: leave the v5 skin out of the lens hide. Either add `v5.Skin` to `Kept`, or make `HideAroundLens` skip it while `V5Showing`, and rely on `AddParts` for the keep-out. Then add a v5 test: a lens between an arm and the torso leaves `Skin.forceRenderingOff == false`.

## Minor (fold into the next slice's plan)

1. **Deck Juggernaut clips** (`JuggernautV5View.cs:91, 105`).
   - The deck rear-up is `EState.Smash` with `T = DeckSmashTell` (1.6 s), but the segment is stretched over `SmashTell` (1.1 s). The clip sits on frame 0 for 0.5 s, then plays.
   - While it rides the span (`DeckRide`, a Recover with T 0 or 1 that does not count down), the view holds the smash's tail frame.
   - After the deck landing (`RaidDeckBoss.cs:318`), Recover after Smash replays the smash tail instead of `Land`.
   - Fix: when `e.DeckStep == Raid.DeckTell`, use `DeckSmashTell`. When `DeckStep` is `DeckRide` or `DeckLanded`, use `Land`.
2. **Missing tests.** The `Choose` table has no test for Hurl, the quake ring, the call, the phase 3 roar (Enrage), the Jump crouch and air split, Throw, the release vs broken-grip Recover, the CoreOpen drop, the landing hold, the shoulder bash, Dropping or the Charge loop rate. Also missing:
   - a v5 no-allocation check around `BossView.Animate`, like `HardlightThrowFeelTests:182`;
   - a test that `Dispose` (or the sweep) leaves the graph invalid;
   - a test that a missing model keeps r12 (for example, refs with null `juggernautV5` and the Editor fallback stubbed).
3. **Other boss suites now run v5 by default** (M3). About 30 Unity test classes build a boss view, for example ShipCheck, ThrowFeel, Hud and EventViews. They now load the 9 MB GLB and a graph per test. Only the r12 suite pins `V5 = false`. Confirm at the verifier's `utest --changed`/`--final` that `HardlightThrowFeelTests.ARealHeldDroneView...AllocatesNothing` and the ShipCheck lens tests ran green with v5. They were not in the hand-off.
4. **The weak point cannot be seen from the front** (fun risk). The skull lens and vents sit only on the back. The sim's weak point is a timer: any hit counts double while `Weak > 0` (`RaidCombat.cs:262`), whatever its position. A player in front gets no body cue that the window is open, only the HUD.
   - The front texture also shows a red ring on the chest (capture `idle-front.jpg`), which reads as the old core.
   - The GDD's "hits there do double damage" (Back skull bullet) implies a positional rule the sim does not have. The wording is older than this slice, but it matters more now.
   - Ask kr0 (open question): add a front cue (eyes or the chest ring flare while the weak point is open), or make the rule positional. The second is a GDD rule change.
5. **Ricochet block read.** `block.jpg` shows a single dark red slab. There is no capture of a ricochet block next to a plain one, so I cannot confirm that "the plates glow red" still reads on the chest mount. Add the capture pair.
6. **Null safety** (`BossView.cs:417`, `JuggernautV5View.cs:317`). If both claw bones are missing, `Grip` is null and the slam line's `v5.Grip.position` throws. Guard it, falling back to `Chest`.
7. **Recover after the shoulder bash** (`JuggernautV5View.cs:82`). The bash plays 0 to 0.6, then fades straight to Walk. The 0.6 to 1 follow-through never plays. That is a feel item for the juicer.
8. **The bob overwrites the model's local position** (`JuggernautV5View.cs:339`). This is fine while the prefab root is at the origin, which the `ChestRest` test pins. Note it in a comment, or add the bob to the prefab's own local position.
9. **Licence UNKNOWN** (`art/hardlight/meshes/juggernaut-v5/README.md`). `HlMeshRefs` is in `Resources`, so every build now carries the GLB. Autodeploy is off, which is fine, but put the question under Open questions for kr0 before any release.
10. **Repository size.** The same 9.1 MB GLB is checked in twice, in `art/hardlight/meshes/juggernaut-v5/` and in `unity/Assets/Hardlight/Art/Meshes/JuggernautV5/` (same md5). Keep one, or note the duplicate in the README. Also, the README's sha256 should be checked against the file that is checked in.
11. **TDD wording.** In `hardlight-tdd.md`, "hang off the chest bone" should name the part bone `PART_JUG_CoreMoun_9031467` (the plate), not `JUG_V3_Chest_JNT`. The comment at `JuggernautV5View.cs:159` has the same slip.

## Scope

In scope. The Editor capture probe (`Runtime/Editor/JuggernautV5Probe.cs`) and the `HlMeshRefsBuilder` menu are tools for this slice. I found no Sim, Net or save changes, and no GDD build detail crept in from this diff.
