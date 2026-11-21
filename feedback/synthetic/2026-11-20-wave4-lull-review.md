# Review: fixed wave 4 with lulls (GDD-D152), 85589ec7..40b73a90

Verdict: SHIP. No block, no major. Three minors, one fun note.

## Stall check (can wave 4 hang?)
- Empty groups: no stall. Group 2 and 3 are only added when non-empty; a Held list with only the 255 marker cannot occur (marker is added only when ticks > 0). Raid.cs:687-696: a leading 255 with an empty Queue is skipped (`continue`), so ticks land with group 2 if group 2 is empty. Trailing groups all drain.
- Held never released: the lull branch (Raid.cs:687) runs only with Queue empty and `alive == 0`. Units in group 1 that dodge are marked after MarkLast/CloseInAfter (Raid.cs:706, uses isWaveUnit), so `alive` reaches 0. Called drones, patrols and response drones no longer count, so they cannot hold it.
- Lull during Choosing/Approach: updateWave returns at Raid.cs:666 before the timer; wave 4 is never in those states. Breather and Done return earlier still. OK.
- Dev jumps: DevJumpWave, DevOps.Clear(1) and beginWave all clear Held and LullT (RaidDev.cs:82,111; Raid.cs:626). DevKillAll in the lull just continues the lull. OK.
- Hash: Held and LullT hashed only when set (Raid.cs:1038), PackCalls only when > 0 (RaidPack.cs:335). Deterministic (byte list, no clock, no float-order risk), goldens unmoved. Co-op: same sim on all peers; no snapshot code copies Queue, so nothing to extend.
- HUD LEFT: Unlanded + living wave units (HlHud.cs:1401) is right and monotone; it stays above 0 through a lull, hits 0 only at the clear. FinalWaveDone also uses Unlanded. OK.

## Findings
1. minor, Raid.cs:706 and :626 - TailT is not reset when a held group lands. If group 1 had more than MarkLast alive for a while, TailT carries into group 2 and the 20 s straggler mark can fire the moment group 2 empties its queue. Fix: `TailT = 0` where the lull releases a group (Raid.cs:693).
2. minor, Raid.cs:670-707 - isWaveUnit also governs wave 5 clear and the "Marked" rule there, which the plan lists as unchanged. A living called drone, patrol or response drone no longer holds the charge start. Probably wanted; note it in GDD-D152 or add a wave 5 test.
3. minor, Runtime/Feel/PodWatch.cs:35 - `EnemiesLeft` still counts every living enemy plus Queue only. It matters only in wave 5 (no Held) but now disagrees with HudText.Left. Reuse `HudText.Left`.
4. note, Raid.cs:690 - the first lull tick sets LullT = 6 without subtracting dt (one tick longer). Harmless.

## Tests
HardlightWave4LullTests (7) cover the plan's list. Missing: a test with a zero-count group (e.g. a level with no drones or snipers) and one with a straggler alive across the lull (finding 1). Autopilot wave 5 test still fails (no seed 1-32 reaches the prompt), as the implementer noted; not a regression, balance call stays on BOARD.
