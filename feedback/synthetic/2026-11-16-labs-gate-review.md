# Review: labs gate (TDD-D34), 309c40a..0fa74a8, 2026-11-16

Verdict: PASS (one minor fix, one housekeeping note). `npm test` passes in the worktree (labs-check and metrolab-check included).

## Checked and fine
- All 16 pre-existing lab asmdefs (MetroLab 8, Voxel2 3, FrameMech 2, ProtofactorMech 2, CircuitForms 2... plus new) carry METR0NIKS_LABS; test asmdefs keep UNITY_INCLUDE_TESTS, overrideReferences, nunit, Editor platform, autoReferenced false; references and platforms unchanged.
- New asmdefs Jimmys7777.Mech00 (Scripts) and .Editor: Scripts uses UnityEngine and UnityEngine.InputSystem (CameraSwitcher(2).cs), so Unity.InputSystem is right; UnityEditor calls in RobotPartSwapper.cs are all inside `#if UNITY_EDITOR`. Editor asmdef is includePlatforms Editor, references only Mech00 (RobotPartSwapperEditor uses RobotPartSwapper, RobotPartVariant). Nothing outside Mech_00 uses these types.
- .meta files valid (AssemblyDefinitionImporter); both GUIDs unique across the repo.
- No .cs under the five lab folders or elsewhere under Assets sits outside an asmdef. No non-lab asmdef references a lab assembly. None of the 110 lab .cs.meta GUIDs appears in Scenes, Hardlight, Core, Legacy, ProjectSettings or Packages. Build Settings holds only HardlightRaid.
- Docs: Legacy README, prototypes README, hardlight-tdd, metrolab(-tdd), voxel2 are accurate. TDD-D34 row matches the table format and the D33 status style.

## Findings
1. Minor, tools/legacy.mjs `labs status` (the `read().split(';')` line): `read()` is not trimmed, so a trailing newline from the eval makes METR0NIKS_LABS, if last in the list, report "off" while it is on. Fix: `read().split(/[;\s]+/).includes(LABS)`. `on`/`off` are idempotent (Remove then Add) and cannot leave the define wrongly set; a failed wait only throws after the set, same as legacy.
2. Housekeeping: BOARD.md is not in the diff (CLAUDE.md step 4). Orchestrator should update it. tdd-decisions.md now has 19 rows; the trim-at-milestone rule is not triggered by this change.
3. Note: labs-check only compares asmdef references by name, which is the form this repo uses; GUID-form references would slip past it. Not needed now.
