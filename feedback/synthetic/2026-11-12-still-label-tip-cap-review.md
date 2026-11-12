# Review: STILL label hidden on E hold; tip cards capped at 3 raids (dfbb2d7f)

Verdict: PASS (no must-fix). Three should-fix items below.

Checked
- Scope: only Runtime/ (HlHud, FirstRaidTip, TipSettings), Tests, hardlight.md. No Sim/Core/Gen/Net change. Spec line updated and true.
- STILL label: `ExtractHud.StillLabel` = fast && ActivateT <= 0 (HlHud.cs ~344, ~886). Bar colour still uses `ComboDrainFast`, so it stays orange. Read from the local mech `m` only. No new allocation (bool, same SetActive guard as before).
- Raid count: `RaidStarted()` runs in `TipsFor` (HlHud.cs:612), behind `ReferenceEquals(r, tipRaid)`. That is once per Raid object, not per frame. Dispatch and TickTips both call it and the guard holds. Co-op: one HUD per client with one local mech, so each device counts once per raid.
- Reset: `ResetSeen` and `ResetAll` clear `hl.tips.raids`; `FirstRaidTip.Reset` does too.

Should-fix (non-blocking)
1. HlHud.cs:612 + FirstRaidTip.cs (`RaidStarted`): a rebuilt HUD on the same Raid (`tipRaid` null; tests use `TipsRestart_ForTest`) would count again. Also, if tips are switched off, the raid still counts, so turning them back on in raid 3 may show nothing. Decide whether that is intended. Suggest: count only when `TipSettings.Show`, or note it in the spec.
2. Reset mid-raid: the count clears, but the running sequence keeps `FirstRaidDone` (set at construction). The cards do not return until the next raid, which then counts as raid 1. Fine, but add one line to the spec ("takes effect next raid").
3. Missing tests: nothing asserts one count per Raid through `HlHud.TipsFor` (calling it twice with the same Raid gives Raids == 1), and `StillLabel` has no test with Combo <= 1 or Still false (only the one case is covered). Add both. `TipsFor` and `TipsRestart_ForTest` are in HardlightTipCardTests' rig.

Determinism: views only, PlayerPrefs only in the HUD; no Sim state read or written beyond `Mech.ActivateT` reads.
