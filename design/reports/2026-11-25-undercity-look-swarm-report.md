# Undercity look swarm: final report, 2026-11-25

The swarm ran 2026-11-23 to 2026-11-25 from the thread "Make the Undercity look cyberpunk". Nine look streams on smaller-model agents, each in its own worktree, plus test-red, golden and capture agents. The lead read each diff and capture and landed to main. Plan: [design/plans/2026-11-23-undercity-look-swarm.md](../plans/2026-11-23-undercity-look-swarm.md). Critique it answers: [2026-11-23-undercity-look-critique.md](2026-11-23-undercity-look-critique.md).

**State:** the Undercity is playable on main and on metr0niks.web.app. Web build `a651406b` went live 2026-11-25 03:47Z; `4d1e28b6` on main adds the street puddle fix and goes out with the next auto-deploy.

## What landed, per stream

| Stream | What it did | Key commits on main | Captures |
| --- | --- | --- | --- |
| S1 Grounding | Float lint; shop signs and kit glow in amber, orange, warm white and rare red; sign text in traditional Chinese; window accents warm on Undercity materials only (gated on `_KitGround`); one neon colour per building; tags flush to walls; unseatable AC units no longer placed | 089cc458, 5e8f7e49, f1637568, f75648ce, c35672f8 | `art/hardlight/playtest/undercity-look-s1/` |
| S2 Collision truth | Kit shapes re-baked so collision matches the meshes (protocol 84) | b4698e39 | `undercity-look-s2/` (E-14 and E-19 never shot: the capture launch was denied and not worked around) |
| S3 Lighting and night | Dark night, lit windows, wet street term in the ground shader, hologram red. Closed by rule after nine rounds | d6dc0b93 to eb3b6d72 | `undercity-look-s3/` |
| S4 Haze and distance | Distance haze | f22df8b4 | `undercity-look-s4/` |
| S5 Kit shading | Kit palette, grime, streaks, panels, windows and ground terms on the kit material; night road blue-grey; civic lots' lit colours to grey-white | 85bf3ce0, 0644f714 to c4c3fc34, 559f99d0 | `undercity-look-s5/` |
| S6 Map edits | Map rework (protocol 95), then three walled lanes at x 140, x 40 and x 120 (in the combined set) | c9be609d, 2b1353b2 | `undercity-look-s6/` |
| S7 Favela layers | Ground dressing, market stalls, lane shop fronts and overhead layer, strings and banners over the wide streets. Closed after round 8 | 089cc458, faae95d6, 8caea57e, 3917bfd4, 34224505, 71630a89, 3ca9a400 | `undercity-look-s7/` |
| S8 State and surveillance | State fortress and deck pieces (ASSET-104) | 570756e4, 606e0ae8 | `undercity-look-s8/` |
| S9 Signs and landmark | Krew signs, the plaza hologram, State notices clamped to their kerbs, a smaller fallback roof frame, a roof-band test on the shipped map | f3094913, f03a01bb, 0e8554c7, e10bd031, ed8cad15 | `undercity-look-s9/` |

Other landings:

- **Combined set, protocol 100** (`2b1353b2`): the three walled lanes, the sniper leap fix (no leap over the leap maximum), the autopilot's own drop edges (jet edges coded but off), `TandemRevivePair` moved to seed 1, and the third golden re-record.
- **Fixtures and test reds:** WalkerPack frame, Squad spot, Wave4Lull roof (`8d8711ea`), Juggernaut wall-bash face read off the grid (`73976f81`), kit-voxel test skips only roof-route decks (`559f99d0`), neon constants pin (`94fa30fb`).
- **Final pin pass** (`b889470f`): dressing counts and sums, the look dressing and roofs pins, the propaganda list, three boards hashes. No rule or tolerance changed.
- **Playability fixes, 2026-11-25:** one objective strip and a clear splice prompt (`1b9afa7b`); street lights stay on through a jump, a jet and a roof climb (`dc72a8a6`); ground marks and grime in the street's own grey, softer podium blotches (`a651406b`); puddles fewer, larger and gathered at kerbs (`4d1e28b6`). Frames: `art/hardlight/playtest/undercity-fix-2026-11-25/`.
- **Captures and notes:** screencast (`911a6058`), full re-tour with before and after sheets (`eb708b44`, `art/hardlight/playtest/undercity-retour-2026-11-24/`), solo playtest (`f9608de2`), pacing note, golden runtime split note.

## Before and after, in numbers

- **Pacing** (two autopilots, level 3, seven seeds): median 22,346 ticks on main before the lanes, 22,290 after; all three relays and the terminal reached on 7 of 7 seeds both times; 0 of 7 seeds extracted before, 1 of 7 after.
- **Solo playtest** (scripted harness, not a person): seed 11 unaided ran four waves, three relays, the terminal and the Juggernaut to Extracted at 465.7 s. No confirmed blocker.
- **Night draw calls:** each S7 round stayed within 10 per station.
- **Re-tour:** 33 stations day and night against the 2026-11-23 tour. Clearly better at stations 02, 03, 05 and 08; still thin at 01 and 19; not improved at 24 and 25.

## Parked, not done

- **Podium dressing, night-light lift and red route wash:** no longer parked. Resumed after this report was first written and landed 2026-11-25 as `876a3bee` after one tuning round (frames in `art/hardlight/playtest/undercity-look-s10/`). No pin moved. The podium slab is readable at night rather than lit, and stations 01, 06 and 20 got only a mild lift.
- **Enemy drop edges.** Branch `uclook-drop` (`584f2f4e`) holds a fallback with a switch and three tests. Not merged: enemies with no path already walk off an edge to the mech with or without it, so it would move one recorded hash for no shown benefit.

## Open decisions and findings

1. **Float split between Unity and the sim tier.** Mono keeps float intermediates wider than .NET 8; the two part at tick 152 of Level1Solo by 1 ulp. Every golden pin is a .NET 8 value and says so; the golden classes are red in Unity by design. `TandemRevivePair` on seed 1 does not finish under Mono. The fix is its own Sim slice. Web and desktop builds may also differ, untested. Note: [feedback/synthetic/qa/2026-11-24-golden-runtime-split.md](../../feedback/synthetic/qa/2026-11-24-golden-runtime-split.md).
2. **Hologram sightline.** It hangs at 52 m and is not in frame from the streets at the default view, nor clearly at a flatter one (`contact-H.jpg` in the re-tour). kr0's call: a stronger red wash along the route, a lower or larger hologram, or the camera.
3. **Podium and hospital approach** (stations 24, 25) are an empty slab and dark at night. Night street light is sparse away from shop fronts.
4. **Playtest watch items:** an enemy standing out of reach so a wave does not end (seen once on the deck, not reproduced in the sim); a possible wedge at roof route 3's first step (294, 10, 280); the 250 m detour from relay 3 to the terminal; a mid-map insertion on some seeds.
5. **Kit item:** kit pieces with floating roof detail, and two floating `kit near` pieces the float lint reports.
6. **Text:** the State screens and hologram still carry placeholder words.

## Tests that stay red, and why

- Golden classes under Unity (GoldenHash, RaidSpec Level1Solo, BossStaging wave 5, EliteKit switch-off, CoopReplay): the float split above.
- `Signs_AllThreeHeightBandsOnEverySeed` (48 of 300 seeds) and Massing M5 x2: they test the retired generator. Retiring them is kr0's call.
- Boards slogan art cut (0.895 against 0.9): boards art, not the map.
- FloatLint: the two kit pieces.
- `HardlightUndercityHousingViewTests` returned no results from the runner twice. Unexamined; not counted as green.

## What went wrong

- **Editor cap breached** early (up to 10 Editors). The swarm Unity token and a 20-minute hold rule followed; agents still overran the 20 minutes several times.
- **A fixture landed on sim-tier evidence only** used NUnit internals and broke the Unity compile on main for every thread. Reverted, then redone from map geometry. Rule since: a test-file change is green only after it ran in Unity.
- **Stray files:** an `InitTestScene` file and a ProjectSettings change reached a push once and were removed; a second attempt was caught before the push.
- **A wrong report:** the lead called the raid "twice as long" from a bad comparison; the measured change was 21 %.
- **A loosened tolerance** (the roof-band check at 80 % of seeds) landed and was reversed on the cloud lead's ruling.
- **The second golden re-record was reported as verified in Unity; it was sim tier only.**
- **A force-push** of an agent's own reset branch, against the rule. Main was only ever fast-forwarded.
- **Permission denials** (S5's first shader edits, S2's capture launch) were not worked around. The lead had widened S5's claim before learning it was a denial, disclosed it to kr0 and offered a revert; no reply.
- **Usage limits** stopped the helper agents three times; the podium pass was lost to one.
- **Not run:** GPU frame times, the floating-piece check on the re-tour, a person at the controls, co-op, the title, garage and report screens.
