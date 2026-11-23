# Review: GDD-D178 vault loot (436ef008, 0cfd54a3, e6c941b0)

Verdict: pass with two low items. No rule mismatch against D178/D166 or Round 2 EX-1/EX-8.

## Checked
- Stream order (RaidVaults.cs breach): crate roll, pod type, spray, then the spot. The spot is the last draw, so the stash lands as before. One Range call per spot, none when no node.
- Node choice: candidates come from Nav.Cols in array order, so the list order is fixed. Distances are plain float mul/add through Dist2, the same as the existing pod and supply code. No clock, no Unity.
- Mech-position dependence (RaidVaults.cs:313, nodeClearOfMechs): the breach runs inside the sim tick. Mech X/Z are hashed state under lockstep, so host and guest see the same positions at that tick, or the hash already diverges. Dead and revived mechs are sim state too. Safe. The candidate set changes with mech positions, but identically on both machines.
- Crate gates: both vault kinds use `crateRoll && crateWanted()` (EX-8); odds 1 in 3 podium, 1 in 6 street. Tests cover the odds, a needy pilot, no needy pilot, two rolls for one pilot, and Sweep.
- Hash: Vault.PodType is not hashed, but the pod's Type is in HashPods. Protocol 44 bumped. Goldens unchanged, as expected, because untouched raids draw nothing.
- Banner: built once per breach, so no per-frame garbage. Text tests cover repair, overclock, crate and no pod.

## Findings
1. Low, tests. No test covers the fallbacks (pass 2 at 4 to 12 m, then the door node, then -1) or a mech standing on a candidate (RaidVaults.cs:313). Add one test per fallback, plus a test that two Raids with the same mech positions pick the same node.
2. Low, doc. D178 Status is still Proposed and the Dz33 line is proposed, so kr0 has not accepted them. The pass-1 Los check from the door at DoorY is not in the GDD text ("in a line from the door"). Mention it in the D178 row.
3. Info. When the fallback ends at the door's node, the breacher auto-takes the pod. That is acceptable, but note it in the EX-1 follow-up.
4. Info. The Dz33 line says "a pod" even when no node existed. This is negligible.

Open for the verifier: EX-2, the four-vault tour after wave 4.
