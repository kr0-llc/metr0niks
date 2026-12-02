# Hardlight 2026-12-02: released

**Pushed 2026-12-02 on kr0's go ("cut release and push"):** version `20261202-0322-f31c0f928` (main f31c0f928; Hardlight code identical to b9c15304f and to main's tip at 647b526b3, the later commits are SailOut only) to `kr0nies/metr0niks` channels `windows-hardlight`, `linux-hardlight`, `mac-hardlight`. Web not deployed.

Verified before the push: `npm test`; `npm run simtest` 2592 passed, 0 failed; `npm run utest -- --final` 222 classes green on 055a6a55b and every later change rerun green; Linux preflight GO (boot 8.9 s, drop-in 12.1 s, raid build 4.3 s, worst frame 193 ms, tick-3600 pin re-recorded for protocol 127); co-op LAN smoke with --chaos passed; hands-on pass `feedback/synthetic/qa/2026-12-02-release-candidate-f31c0f928.md` (software GL, no blockers).

Since the 2026-12-01 release (487332a95): shared F2 feedback form with logs, desk fixes (Esc to Settings, hazards trip on a few hits, drone orb falloff, the Elite no longer vanishes round a corner), easier First Light (three waves, GDD-D251 First Light only), First Light Alert Level, Swarm vow, co-op map and rejoin fixes, Dao's map intro, onboarding hints, Undercity waves 0 to 2 and the deck raise (protocol 127). Protocol 127: old and new builds do not connect in co-op.

Known and left: F2 text overlaps INCLUDE LOGS; Esc differs per screen; TO METR0NIKS looks live while it refuses; first EQUIP magenta flash (check on a real display); unconfirmed on real hardware: Top-down shots on the cursor, waves and Alert Level at 21:9, extract, co-op lobby poster.
