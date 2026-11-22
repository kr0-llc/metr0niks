# V3 floating props review (claude/playtest-v3-floating, 99043603 vs f15cb55e)

Verdict: pass, with notes. No Sim/Gen/Net/Core files touched. `npm test` passes (JS side); Unity tests not run (no Unity).

## Checks
- View only: yes. Place and the boards list are untouched. SeatItems runs after Billboards.Place, so propaganda ids and Boards stay as placed. SeatingLeavesThePropagandaTargetsAlone asserts it. Protocol unchanged.
- Deterministic: yes. It uses only grid reads, in list order, with no clock, RNG or hash-set iteration. The hidden set is used only for Contains.
- Hidden-not-removed: Items keeps its order and count. Draws() carries the check, and it feeds both region and chunk (collapse) builds, so falling chunks respect it. The Tripo AC path in Props.cs is guarded too. No renderer is created for a hidden piece, so nothing leaks.
- Test support: AC and Trim must have a solid voxel at their bottom and their top at or under the WallTop. Other wall pieces need solid voxels at their lowest metre. Roofs, Uc pieces, street props and standalone boards are checked against solid voxels. That is real support, not just height. Foundry 4242 and both Undercity seeds are covered.

## Notes (none block)
1. Hidden key is (Kind, original Pos). If a lowered piece ever lands on another piece's original key it would hide the wrong one. Unlikely, but add an index-based hidden set if it is cheap.
2. SeatAll(SpillItems, ..., null) never hides spill copies. A hidden AC or trim ad sign may still throw neon spill light (HlNeonSpill) with no visible source. Pass a hidden set, or filter SpillItems with SeatHides.
3. The neon-pool loop (HlDressing.cs ~506) checks UcHides but not SeatHides. This only matters if BladeSign or FasciaSign ever get seated. Today Seats() is AC and Trim only, so no bug.
4. State trim signs (glyph >= 40) feed Billboards as sign sources before seating. A lowered or hidden one leaves its board at the old height. The board is a sim target, so that is intended, but the board then hangs over the roof it was meant to avoid. Out of scope for V3; log it if kr0 sees it.
5. The test has no EditMode assertion that SeatDropped stays small on Foundry. Add a bound if it is cheap.
6. HardlightBoardsTests failures (2) pre-exist on main, as stated.
