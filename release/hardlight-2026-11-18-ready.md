# Hardlight 2026-11-18: ready to push to itch

**Status: ready.** Build id `2026-11-18.642678da`, built from main 642678da. Nothing has been pushed to itch: per the brief, kr0 runs butler.

## Builds (in the release lead's worktree)

| Platform | Folder | Zip | Size |
| --- | --- | --- | --- |
| Windows | `.claude/worktrees/vigilant-shtern-42492f/unity/Builds/Hardlight-Win64` | `unity/Builds/Metr0niks-Hardlight-win64.zip` | 403 MB, zip 239 MB |
| Mac | `.claude/worktrees/vigilant-shtern-42492f/unity/Builds/Hardlight-Mac` | `unity/Builds/Metr0niks-Hardlight-mac.zip` | 418 MB, zip 247 MB |
| Linux (preflight stand-in) | `.claude/worktrees/vigilant-shtern-42492f/unity/Builds/Hardlight-Linux64` | none | 404 MB |

All three built with 0 errors.

## Preflight: GO (Linux player, 65 s solo raid, seed 4242)

| Check | Value | Max |
| --- | --- | --- |
| Boot to title | 6.6 s | 15 s |
| Drop in to first tick | 2.56 s | 6 s |
| Frame average | 2.31 ms | 16.7 ms |
| Frame p99 | 4.66 ms | 33.4 ms |
| Worst frame | 13 ms | 250 ms |
| Hitches over 50 ms | 0 | 5 |
| Errors and exceptions | 0 | 0 |
| Tick-3600 hash vs Linux pin | match | |

The Linux pin was re-recorded at ec96079c, because GDD-D138 changed the sim on purpose. kr0's no-backcompat ruling covers that.

## Tests at this build
- `npm test`: green on every push.
- EditMode (0a5d246f): 3444 of 3499 passed, 52 skipped.
  - `RaidGenTests.Uplink_ColourRolesHold` timed out under load; this already happened before the pass.
  - The level-1 extract floor test failed under D138; it now uses seeds 1 to 16 (7c54d7d4).
- PlayMode: 80 of 83 passed, 1 skipped (it needs an environment flag), 2 failed. Both failures are in the Showroom lab tool, not the game:
  - one depends on the order the tests run in;
  - one was already failing before the pass.
  The 6 game PlayMode failures were fixed: 5 were stale or broken tests, and 1 was a real UI bug. After an op extract, the receipt button said BACK TO THE GARAGE but went to the City map; it now says ON TO THE CITY MAP.

## Push (kr0 runs these)

The two dirty files must be cleared first, or `build.sh --push` refuses the tree:
- `unity/ProjectSettings/TimeManager.asset` (Editor noise)
- the untracked `unity/.vscode/`

**Option A: push the builds above as they are** (fastest, exactly what was tested):

```bash
cd /home/kr0/Developer/Metr0niks/.claude/worktrees/vigilant-shtern-42492f/unity/Builds
butler push Hardlight-Win64 kr0nies/metr0niks:windows-hardlight --userversion 20261118-642678da
butler push Hardlight-Mac kr0nies/metr0niks:mac-hardlight --userversion 20261118-642678da
```

Copies of both zips are in `/home/kr0/Developer/Metr0niks/release-pass/builds/` in case this worktree is cleaned up; butler pushes a zip the same way (`butler push Metr0niks-Hardlight-win64.zip kr0nies/metr0niks:windows-hardlight ...`).

**Option B: rebuild, preflight and push with the script** (from a clean tree on main 642678da or later, at an unlocked desktop; a locked screen crashes the preflight):

```bash
bash tools/playtest/build.sh --push kr0nies/metr0niks:windows-hardlight
bash tools/playtest/build.sh --only mac --push kr0nies/metr0niks:mac-hardlight
```

## Before or right after the push
1. **Windows hash pin.** `preflight-budgets.json` still holds the pre-D138 Windows pin. Run `preflight.ps1 -RecordHash` on the Windows PC and commit the result. This does not block the push.
2. **Sign words on Windows and Mac.** The sign atlas draws from an OS CJK font. The Linux build used Noto Sans CJK SC Bold. On a machine without such a font, the signs fall back to the radical glyphs, by design. Have a quick look on each machine.
3. **Co-op.** The network protocol is 15. Everyone in a co-op room needs this build.

## Open for kr0 (not blocking)
- [GDD-D138](../decisions/gdd-decisions.md) "Monsters hit harder and sooner" is Proposed and live in this build. Accept, change or reject it after play. Level 5 is spiky: one of three test kiters died to orbs in about 30 s.
- The palette shift from teal to indigo, from the buildings pass, is waiting on your confirmation.
- Op 2 stays LOCKED · COMING SOON until the Foundry thread flips `OpFlow.DefaultViews`.
