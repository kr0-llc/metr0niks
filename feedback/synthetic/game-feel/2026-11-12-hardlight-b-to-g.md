# Game feel, Hardlight B to G build, 2026-11-12

**Verdict: concerns (no block).** Basis: code, plan and bot numbers only. No capture, no human play since kr0's four fixes, so nothing here is `pass`.

| Stream | Verdict | Why |
| --- | --- | --- |
| B readable threats | concerns | Telegraphed (dodgeable about 1.0) but ram is 43 to 51% of damage, target 40; unseen |
| C1 first-raid tips | concerns | Rookie gate met (6 of 6); cards repeat until a first extract few will reach |
| D extraction | concerns | Bots extract 0 of 24; the 16 m zone, airborne and trickle are in no sweep yet |
| E Bandwidth, Trace/Ping | concerns (on paper cap) | Mean 218 in range; casts 6.7 to 8.2 vs 4 to 6, Ping-inflated |
| G revive, Tandem | concerns | Tandem hold ties Perfect at 5 frames; the tell is stamp and sound, unverified |

## Rulings asked for

- **D97 "STILL · DRAINS x2".** Not a punishment at 16 m: still means under 6 m in 3 s, so a mover circling the ring keeps the combo, and trickle kills pay half anyway. No exemption (kr0's rule). Fix only the 2 s E-hold, where standing still is the job: hide the label there (GF-2).
- **Tandem hold.** Five frames is about 83 ms, the same as a Perfect, so the hold is not what you feel. The stamp in two colours, the chord and the tether must carry it. Pass only after a muted capture (GF-3).
- **Trickle tuning (cap 6 to 4, every 6 to 8 s).** Take it. The playtester's deaths are orbs landing on a stand with no cover. Then re-sweep zone ace seeds 4 to 21 and autopilot seeds 1 to 20 on current main; aim for 30 to 50%; keep ChargeTime 60 s. Note the log: 4 of 20 before the review fixes, 0 of 20 at head (36e885b3, before the 16 m zone), so it is unproven that the fixes help (GF-1).

## Findings

1. **GF-1 high, D.** Extraction unproven for any player. Quote: "0 of 24 aces extract (6 plain ace, 18 zone ace), best charge 73%." Do the trickle, re-sweep, then kr0 plays one extraction.
2. **GF-2 medium, D97.** See ruling. Hide STILL during the E hold.
3. **GF-3 medium, G.** Tandem vs Perfect. If a muted capture fails, add hold frames or a 0.15 s slow-down on the Tandem, not a longer Perfect.
4. **GF-4 medium, B.** Try WalkerTell 0.5 to 0.6 before cutting WalkerDmg 22.
5. **GF-5 medium, C1.** Cap cards at three raids shown, not first extract. The Player moment says "I never read the same tip twice".
6. **GF-6 low, E.** Count Trace casts apart from Ping before touching gains.
7. **GF-7 medium, D.** kr0's four fixes look right in code: one shared radius constant, edge line 0.3 m inside the sim edge, a wall. Whether the bubble is obvious and the Netsight cut is smooth needs a capture or kr0's yes/no.

## Rubric (D, the worst case)

readable 1, responsive 2, satisfying 1, on-theme 2, fair 1. No 0, so no block. G, B, C1, E score 1 to 2 throughout.

## Not checked

Captures or play of B tells, C1 cards, zone wall, Netsight cut, Tandem stamp, spectate camera, revive cues; levels 3 and 5; the crate-lost-on-death rule (playtester's question for kr0); revive pricing feel. `npm run rag:context` and the report checker were not run (no Bash).
