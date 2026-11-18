# Break plan, 2026-11-18 (release pass before the itch push)

Scenarios in `feedback/synthetic/qa/plans/`; run each with `scenario feedback/synthetic/qa/plans/<file>.json` in the Editor on a temp save (`HlGame.SaveDirOverride`, music off, `check watch on`). Play only on kr0's go. Ranked by likelihood x harm.

| # | Scenario / console line | Abuse to try | Oracle |
| --- | --- | --- | --- |
| 1 | New save, First Light solo: `2026-11-18-firstlight-propaganda-tear` | tear 25 boards, extract, read Torn line and `code` (QA-1) | sequence, nan |
| 2 | Garage hub and city map: new sandbox save, finish First Light, open Dao's counter | select op 2: `NOT BUILT YET (Strike)`; `op 2` console; Esc at each screen; `code` then `resume` | softlock, sequence |
| 3 | `2026-11-18-uplink-juggernaut-dread` (level 3, boss 40 m) | quake ring dash/jump, leap crouch Blackout and Perfect, air stagger, kill mid-leap, `timescale 4` | crash, nan, softlock |
| 4 | `2026-11-18-juggernaut-leap-at-the-edge` | `tp` to the corner, ledge, under the overpass | nan |
| 5 | `2026-11-18-deck-juggernaut-wrecks` (`bosses warden`, wave 3) | stand in a wreck, dash, jet, kill while burning | nan, sequence |
| 6 | `2026-11-18-warden-after-dread-order` | extract before the Warden is down; `killall` with legs up | sequence |
| 7 | `setup level 3 wave 4 elites 10 mk 3`, then `2026-11-18-elites-cap-mk3-storm` | 40 elites + every kind, `timescale 8`, `killall`, `wave 5` | nan, softlock |
| 8 | `2026-11-18-propaganda-cap-collapse` | collapse buildings: 30 boards one tick, cap 20, rscrap range | nan, exploit |
| 9 | `2026-11-18-mk3-empty-wallet-boss` | `mk 3` with 0 scrap, die twice, report | nan, sequence |
| 10 | `2026-11-18-coop-propaganda-hash` (two machines, guest `look old`) | `log state` equal at the same tick (QA-2, QA-3) | desync |
| 11 | `2026-11-18-coop-downed-at-extract` | host down, guest extracts; then reverse; compare reports and `code` | sequence, desync |
| 12 | `2026-11-18-look-cel-nan` | `look celband nan`, `celline nan`, `cel off/on` with a boss up | nan, crash |

Blocked: Convoy (`op 2`, truck, stops, checkpoints, resume) cannot be started in the Editor (QA-4); it runs only in `HardlightConvoy*` tests and `ConvoyNearPlayTests`. If kr0 wants it in the pass, an implementer must pass a `RaidSpec` into `HlRunner.Restart` first.
Not a break plan: exploit-hunter brief for the board pay (20 scrap a pilot a raid; 1 scrap a board) is low risk; none written.
