# Review: District 1 polish slice A, boss fight clarity (GDD-D221), one round

Reviewer, 2026-11-30. Diff `60f9e2508...d1-boss` (head 6dfba61e6). Plan: BOARD.md "District 1 polish, Krew and Garage simplify (2026-11-30): plan", A. Rows: GDD-D221 Accepted, GDD-D225 Rejected (only the units the boss called die with it). Suites not re-run; hand-off results taken as read.

## Rules and determinism (no findings)

- Who dies is unchanged. `RaidRoster.rosterDown` still kills `Owner == boss` units. The only sim line is one `Emit(HlEv.BossWipe, ...)` per non-`Part` unit, placed before that unit's `EnemyKilled`, with every wipe before `BossDown`. This matches the plan, D221 and the D225 rejection.
- `Raid.Emit` only appends to `Events`. I read every scan of `Events` inside the sim: `RaidCrackdown.noiseOf` (default 0, so `BossWipe` makes no noise), `RaidRelays` (only `ResponseDrop` and `SiteAlert`), `RaidConvoyHazards.tripHazards`, `RaidGarrison` (`Heavy`) and the slag/live index rewrites (`EnemyHit` only). None of them reacts to `BossWipe`. The emit uses no RNG and changes no iteration order. Events are not on the wire and not hashed, so no protocol bump is needed. The TDD s5 row says so.
- `HlEv.BossWipe` is appended after `Liberated`, at the end only. `s2-uplink` also appends `SpliceResponse` and `ResponseCancelled` after `Liberated`, so the two branches will conflict as text. Whichever lands second puts its block after the other's and does not reorder it. The order does not matter on the wire, but the TDD rule "no rebase may reorder" applies.
- The tether and callout views read `Raid.Enemies` and events and write nothing.

## Must-fix (newest problem first)

1. **The toast does not name the called units** (`BossWipeLook.Toast`, `Runtime/Feel/BossWipeFx.cs`). "4 DOWN WITH IT" does not say what went down. Wave drones that stay alive look the same as the ones that popped, and kr0's complaint is exactly that this is unclear. Fix: name them by kind and boss. The Juggernaut gets "n CALLED DRONES DOWN WITH IT" or "n OF ITS DRONES DOWN WITH IT", counting ticks as drones or splitting them. The Warden gets "n TICKS DOWN WITH IT". `OnSim` already sees the unit kind through the following `EnemyKilled` B, or it can use the boss kind. Update `BurstCount_EqualsWipeEvents_AndOneToast` and the TDD s5 row. No capture shows the toast. Recut `boss-wipe.jpg` with the toast in frame.
2. **The callout sits under the JUGGERNAUT slam card for its first second** (`Runtime/Ui/BossWipeCallout.cs`, capture `boss-callout.jpg`). The line is small red text drawn across the card's top edge, so of its 3 s only about 2 s can be read. This is the main answer to kr0's ask. Fix: start the 3 s when the card clears. A read-only `HlHud` getter for the card's end time is one line outside this claim, so claim it on BOARD. Otherwise wait a fixed delay equal to the card's duration constant, if that constant is public. Recut the capture with the line clear of the card.

## Minor (next slice's plan)

- `TheWipeEvent_ChangesNoState` is close to circular. Both runs emit, and the wipe is removed only after an out-of-step kill, so no in-tick scan ever sees it. Kill the boss inside a `Step` instead, for example with a scripted heavy or a `Collapse` the tick applies, and keep the 30-tick hash compare. My read of the scans covers the risk for now.
- The words drift from the accepted row. D221 (1) reads "ITS DRONES DIE WITH IT"; the build reads "KILL THE JUGGERNAUT: ITS DRONES AND TICK SWARMS DIE WITH IT" (59 chars). That repeats the mission line D221 (4) keeps, and the plate is capped at 1.2 bar widths while the text overflows. Consider "THE DRONES IT CALLS DIE WITH IT", which says "called" in plain words. Have gdd-keeper update the row's words to the final text.
- `gdd.md` (The Juggernaut, l.502) states the rule. D221's on-screen line, tethers and toast are not yet folded into the Interface section; that is gdd-keeper's job at landing.
- The boss's own collapse (`RosterCues` Kill burst 120) still drowns the pops at close camera (juicer's open item a). Halving it is one view number in an unclaimed file. Plan it next slice.
- The callout uses `unscaledDeltaTime` and `raid.State == Playing`. In a solo pause where State stays Playing, the line fades out behind the pause menu. Use scaled time or skip while paused.

## Open questions for kr0

- Toast and callout words: the toast should name the units (must-fix 1, words above). Pick the final text, or accept the reviewer's suggestion.
- Halve the boss collapse burst so the "goes with it" pops read (a view number, not a rule)?
