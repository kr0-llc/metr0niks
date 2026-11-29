# Game feel: Liberation, Uplink split, simple HUD, interactables (plan)

**Verdict: concerns** (plan mode, on paper only; no capture, play log or sweep).
Rubric for the op as planned: readable 1, responsive 2, satisfying 1, on-theme 2, fair 1.

The direction is right. S5 (7 m reach, 2.5 s holds, kept progress, aim pick, keycap pop, quarter clicks, stamp and clunk inside the caps) and S4's one line plus one readout fix exactly what kr0 named. The risks are in Liberation's pacing, the op 1 loss cost, and pile-ups at the edges of the new rules.

## High

- **GF-1 The hill barely matters.** Fill is 90 s total, 18 s a segment, capped at n x 20% until wave n's kills clear (BOARD.md:135). Alert-1 waves run about 25 to 80 s each, so the bar is capped most of a 5 to 8 min run and leaving the zone costs nothing while capped. The "<20% of seconds with nobody in the zone" criterion has no rule behind it. Try: wave n ends on kills AND segment n full; or 30 to 40 s a segment. Sweep the capped share (target under 40%).
- **GF-2 A capped bar under HOLD THE BLOCK reads as a bug.** Add a CLEAR THE WAVE state (lock tick on the segment) while capped; pulse the segment when the last few get marked, since k LEFT is gone (BOARD.md:146, D211).
- **GF-3 A first boss death replays Liberation (kr0 call).** "a loss at step 2 restarts at Liberation" (BOARD.md:144): 11 to 17 min lost instead of 6 to 9 for today's First Light. Suggest an op 1 exception: a lost Uplink restarts at the Uplink step.

## Medium

- **GF-4 Rushed hack stacks on the boss.** "hack with 0 kills" plus wave 4 landing in three groups after splice 3 (BOARD.md:139, 141): up to 9 response units plus wave 5's minors (cap 4 at First Light, gdd.md:85) plus patrols. Cancel unlanded response groups at activation and count live ones inside wave 5's cap.
- **GF-5 Crackdown carries in.** Liberation ends near 570 points (tier 1); the Uplink reaches about 1,200 by the boss (tier 2). Minors land at 80 to 90% health, not the 70% First Light was tuned on (gdd.md:95, 106). Sweep; if extracts fall, drop Liberation's x2 at alert 1.
- **GF-6 Tutorial twist.** Liberation's only twist, Elite on wave 4, makes waves 3, 4, 5 all Elites at First Light and flattens kr0's 3-and-5 beat. No twist on op 1 step 1.
- **GF-7 No payoff claimed.** `LibWave`, `LibContested`, `Liberated` have no feel file; only the zone ring view (BOARD.md:136, 147). Liberation has no boss, so LIBERATED needs the stamp, the ring flipping pink, a Krew line and the +30 bounty counting up (about 25% of the ~115 scrap run).
- **GF-8 Back-attack tell missing.** Waves come from a new 120 degree sector; D211 bars direction from the strip. Light a red arc on the zone ring toward the landing sector 2 to 3 s before the first drop, plus an edge arrow.
- **GF-9 Op 1 teaches in a lump (kr0 call).** Liberation has no hold and no optional reward (vaults sealed); the Uplink then adds relays, responses, vaults, hack and boss at once. Open the band-2 vault in First Light's Liberation so the S5 hold debuts there. Prefer a Chapel-only op 1 stop: Bazaar goods at 88 to 384 sit out of reach of a ~150 bank.

## Low

- **GF-10 Splice into response.** Hold the response's first drop 1.5 to 2 s after SPLICED with a Krew bark and sky streaks, so the cost reads as caused by the splice; pitch the clicks per relay.

## Numbers used

| Item | Value |
| --- | --- |
| Liberation alert-1 units, waves 1 to 5 | 3, 6, 5, 9, 10 (33) |
| Kill scrap (half cubes) + bounty | ~84 + 30 |
| Crackdown at Liberation end / Uplink boss | ~570 (tier 1) / ~1,200 (tier 2) |
| Replay cost of an op 1 boss death | 6-9 min before, 11-17 min now |

## Not checked

Captures and sweeps (build mode); the zone cell; co-op fill and bounty; Foundry and climb Uplinks under D209; HUD options B and C in captures; exploits and lore (other briefs). RAG queries owed: `lore:ask "liberation broadcast"`, `art:find "zone ring"`.
