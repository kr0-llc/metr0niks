# Review: GDD-D283 ground run (one round)

Read cold from the diff; Unity tests not re-run. Rule logic matches the GDD text (15 -> 10 m/s, 8 heat/s, x DashHeatMul, x HeatMul via addHeat, no drain, overheat ends, standing still or air pauses). RunOn is computed in moveMech before the dash press and the drain skip sits after moveMech in the same tick, so the order is sound. Hash includes Running, RunOn and the three tune floats.

## Must-fix
1. Protocol not bumped. `unity/Assets/Hardlight/Net/HlBuild.cs:14` (Protocol = 144) is unchanged, but the GDD-D280 row says "protocol bumped". The hash gains two bools per mech and the tune hash three floats, so a 144 client and a 144 host with different builds will desync instead of being rejected. Fix: bump to 145 with a one-line note.
2. Autopilot now runs. `Sim/HlAutopilot.cs:59` and `:206` set the Dash bit with no Prev check, and `:149/:159` hold it while a threat persists. The first tick is a press (starts Running); the bit then stays held for the whole Tell/Charge/orb window, so the bot runs at 10-15 m/s, adds 8 heat/s with no drain, and can overheat itself. That moves every autopilot/sweep golden and the tuning-run numbers. Fix: in the autopilot, drop the Dash bit unless `(p.Prev & Dash)==0` (release after the press tick), same as lines 173/196/217. Add one test that a bot dodge never sets Running for more than the burst.
3. Running survives a Relink reboot. `Raid.cs:323` returns early, so moveMech never clears Running/RunOn, and neither is cleared when the mech dies (RaidRevive does clear them on revive). Hold Shift through the 0.3 s reboot and the mech resumes running without a new dash press, with stale RunOn in the hash. Fix: clear `Running = RunOn = false` in the relink early-return branch (and at the death path).

## Should-fix / test gaps
4. No tests for shove (ShoveT ends the run), siege treads NoDash, Relink reboot, revive, or the autopilot case. The test file covers the happy path, overheat, Overclock, air and hash only. Add shove + NoDash + reboot tests.
5. Overclock run: addHeat returns early and the run keeps its speed, so an Overclock run is free and unlimited (Overclock move bonus x run = 15 x 1.x). GDD and decision row say this is intended; flag it for kr0 as a fun call (kiting a boss for the whole Overclock). No code change unless kr0 wants a cap.
6. Drain gap at the burst. RunOn is false during DashT (0.4 s), so heat drains 8 points during the burst, then stops. This is harmless but not written in the GDD; "no drain while running" reads as the whole hold. Either say so or set RunOn during the burst.

## Minor (fold into the next slice)
- Kiting: run 15 m/s at heat 0 beats walk 8 and most chasers; the heat cost (about 11 s from cold, Strider longer) is the only limiter. Playtest before tuning.
- `HeatLabel` third parameter default hides a missed call site; check other callers if more are added.
- Tutorial JetDash beat is unaffected (it keys on HlEv.Dash only); Netsight map open does not strip the Dash bit, so a run continues through the map, as the walk does. Fine.
- GDD edits are rule text only, no build detail found.
