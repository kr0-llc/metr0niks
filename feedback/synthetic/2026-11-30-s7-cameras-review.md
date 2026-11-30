# S7 Liberation cameras: review (2026-11-30)

Reviewer, one round (kr0 2026-11-23). Diff `git diff 208806177 s7-cameras` (31a22da6a), landed on local `land-s7` (04c39ef96, protocol 112). Read against GDD-D214 (kr0: "Any time before LIBERATED"), BOARD.md "Liberation tutorial and cameras (2026-11-30): plan" slice S7 and its folds, the game-feel and exploit-hunter plan reports, and the Unity sim (`Sim/RaidLiberation.cs`, `Sim/RaidVaults.cs`, `Sim/RaidCrackdown.cs`, `Core/Rules/ScrapPayout.cs`). Unity tests not re-run; the hand-off's simtest/utest output taken as given.

**Verdict:** the sim rule matches D214 and the plan. LIBERATED needs fill 1, wave 5 ended and `LibCamsLeft == 0`, checked every tick. The cameras never gate wave 1. A break is one ray within `CamHitR` 1 m, or a blast, with `CamNoise` 2 and no Rng draw. The bar holds at 1 with nobody inside. `CrackdownLate` is on and `PreClimax` off, so patrols come x2 at the full cap. The vault list, `HashVaults` and `vaultsTouched` are untouched. One must-fix: a view the accepted rule names is missing. The rest is minor.

## Must-fix (back to the implementer/juicer once)

- **M1. A broken camera's sector arc on the zone ring is not built (GDD-D214 (2); plan S7 juicer line).** `LiberationZoneView` draws only the incoming-wave arc (`LibSector`, red `Held`); nothing paints a broken camera's sector. The GF-4/EX-6 fold, "each pop darkens one side of the block", depends on it: it is the Player moment's payoff. Build it in views only from `LibCameras[i].Broken` and `Raid.SectorOf(c.X, c.Z)` (or `LibCamBroken`'s X2). Make it dim, at the 120 degree span, and clearly unlike the incoming arc (alpha or width, not the same red line), so it never reads as "the next wave comes from here". Settle the length: the plan says "until a wave lands", D214 says it shows (with no end). Follow D214 unless kr0 says otherwise, and add a utest (an arc per broken camera, none on an Uplink raid).

## Minor (fold into the next slice's plan, S6)

1. **Farm in the full-bar wait (quantified): unbounded but slow, and not new.** Patrols pay half scrap and the normal kill half (x0.25 of the rolled cubes; a Perfect heavy x1), Elites x1.5. A Liberation usually ends wave 5 at about tier 1 (roughly 350 to 450 points). Waiting climbs about 2 points a second plus kill noise:
   - tier 1: one drone every 40 s, about 1.5 scrap a minute (Perfect play about 6);
   - tier 2 after about 5.5 min: about 6 a minute (Perfect about 26);
   - tier 3 after about 6 more minutes: about 11 a minute (Perfect about 45);
   - tier 5 after about 25 min: about 50 a minute (Perfect play well over 100).

   Health and damage grow without a top from tier 5 (+8% / +6% a tier). The x2 has no lasting cost, because LIBERATED resets the op meter (`CrackdownResets`), so "leaving a camera up is not free" holds only as danger in the moment. The same farm already exists without S7: kill wave 5 down to its count, then stay out of the zone. The fill stops short of its cap, wave 5 never ends, and patrols land x2 at the full cap. S7 adds no new channel. Exploit-hunter build mode should confirm. Options for kr0: patrols landing while `LibCamsWait` pay 0, or the reset skips a run that waited longer than N s. Open question.
2. **The line is BREAK THE CAMERAS with no "· n LEFT".** That differs from the D214 (4) wording, following D211/S4's no-count rule, and the pips carry the count. Not a defect, but the decision row and the build disagree. kr0 picks one, then the row or the line changes to match.
3. **Comms lines are not built** (plan: `Runtime/Ui/Comms.cs` + `krew-comms.json`, a line per camera and one at the last). The `LibCamBroken` event is ready. Add placeholders until the lore-writer's lines are accepted.
4. **The ring turns red (`LiberationLook.Ring` → `LibHeld`) during the wait** whenever a patrol stands in the zone with a pilot inside. `libFillStep` still counts contests although the fill cannot move, so it reads as "losing the zone". Fix in `Ring` with `!r.LibCamsWait`, or skip the contest count in the sim once every wave has ended (the latter would move the hash; prefer the view).
5. **`ObjectiveStrip.Line` repeats the wait test with `LibTune.Segments`**, while the sim uses `Rules.Waves.Length`. Use `r.LibCamsWait` so there is one source.
6. **Tests to add:** the plan named a pile-lance break (`camRay` from the pile path in `RaidCombat.cs:204`), and it has no test of its own. There is no two-pilot break where pilot 1's ray sets `BrokenBy` 1. Add a real shot in the wait that liberates on the same `Step` (the tests break between ticks with `DevLibCamBreak`). For co-op, run the two-pilot Liberation with a camera broken by the guest and compare host and replay hashes.
7. **`LibTune.Cameras` is not enforced in the sim.** A Liberation on a map without `lib-camera` marks liberates with no cameras, silently. Only the Undercity carries a zone today. Add a lint over every map with a `liberation` mark (exactly `LibTune.Cameras`).
8. **Netsight** `DrawLibCams` builds each dot through `MakeCam()` and drops its watch-line Image: one dead inactive object per camera. Make a dot-only builder.
9. **Placement had no city-planner pass** (the plan says the city-planner picks spots). The spots pass every D214 number on my check: 46.9 / 33.3 / 37.6 m out, lens 7.5 / 6.5 / 6.5 m, sectors 0 / 1 / 2, wall-backed. Fold a city-planner check into S6's `tut-*` spot pass. The east camera (x 204) is the far side from the insertion (about 69 m past the near edge). Watch the playtester's "find without Netsight" and "no 30 s with no marker" counts for it.
10. **Fun risk:** three red CAMERA markers with edge arrows stay on screen from the drop and share the red of the wave call arrow. Check readability in game-feel build mode (camera markers a different shape or a dimmer red).
11. **Docs:** GDD body still has no Liberation section (D208 and D214 both unfolded). gdd-keeper fold. `hardlight.md` and `hardlight-tdd.md` were updated and read true.
12. **Golden `LiberationCameras`** was recorded on .NET 8 (sim tier). It shares the known Mono float status of the other goldens; list it with them for the Unity verify.

## Checked, fine

- Determinism: a break draws nothing (`TheNextWavesSide_StaysADraw` proves it). The hash block appears only once a camera breaks or the wait is said, so LiberationSolo, LiberationPair and the Uplink goldens hold. A view-triggered `initVaults` is pure (no draw). The `LibCamBroken` sector uses `DetMath` and serves the views only. Protocol bumped for the map hash.
- Uplink and vaults: `libCams` exists only in a Liberation. On an Uplink raid, a ray through the camera spots changes nothing (tested). `breakLibCam` leaves `vaultsTouched`, `CamerasBroken` and the vault watcher noise alone.
- Reach: `TheLightGun_FromTheZonesEdgeOnTheStreet_BreaksEachCamera` fires the real gun from a street point on the edge (`GunRange` 220 m, `CamHitR` 1 m). The lint covers edge and approach sight.
- Co-op: a partner inside keeps the fill at their share (tested). Markers use `runner.LocalIdx`. The console `libcams` is `NetPolicy.Off` and marks the campaign as dev.
- Revive: no wave-5 revive, as before (`reviveCheck` never runs on the wave-5 clear and is off by default).

## Open questions for kr0 (after this round)

- The wait farm (minor 1): leave it, pay 0 while waiting, or skip the meter reset after a long wait?
- The line: BREAK THE CAMERAS alone (pips carry the count) or with "· n LEFT" as D214 reads?
- The broken-sector arc: does it last the whole raid (D214) or only until the next wave lands (plan)?
