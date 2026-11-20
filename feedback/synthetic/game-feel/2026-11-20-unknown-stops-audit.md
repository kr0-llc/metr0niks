# Game feel: Unknown "?" stops (GDD-D153), audit

**Verdict: block** (readable 0 on GF-1). It clears when the juicer views the plan already lists are built (WIPED tag, weak-point tick), or if kr0 overrides. Basis: plan and code read by hand, art posters seen; nothing played. Request `2026-11-20-unknown-stops-audit`, game-feel, 2026-11-20.

**Rubric (slice):** readable 0 · responsive 1 · satisfying 0 · on-theme 2 · fair 1.

## What works

- Every price reuses a number the game already has (alert scrap scale, garage prices, Tithe's rate), and every deal costs scrap. No stop pays scrap.
- The draws are fixed by seed, run and step, so a death or a quit never rerolls a stop. The malfunction odds are on the card, and the roll cannot be save-scummed.
- Cards grey out when the bank is short. CONTINUE names the next mission. The Defector's "The officer is gone. The rain isn't." is a good close.
- Art is strongly on theme: the chapel-b shrine, Dao's rainy stall with its bell, the officer under the umbrella.
- Stop spacing on op 2 (Convoy, ?, Sabotage, ?, Uplink) gives a breather roughly every 10 to 20 minutes.

## Prices against income (alert 2, op 2)

Income targets (campaign spec, x1.2 at alert 2): Sabotage about 48 to 72, Uplink 84 to 132, a whole op about 180 to 300.

| Choice | Price | In missions of income |
| --- | --- | --- |
| Wipe the file | 48 | about 1 Sabotage |
| St0len OEM Plans | 72 | about 1 Sabotage |
| Chapel repair, 100 armour | 25 | under half a mission |
| Bazaar repair, 100 armour | 50 | under a mission |
| Supply / third slot | 200 | most of an op (otherwise crate only) |
| Bazaar weapons | 88 to 384 | 1 to 2 ops (garage price is half) |

The Defector deals feel like real but affordable prices. The Netsight goods and the top weapons are aspirational, which meets the plan's criterion. The cheap weapons are not: they cost twice the garage price for a forced fit (GF-4).

## Findings

- **GF-1 (high, readability, raid).** Wipe and Plans are invisible in the mission. `RaidCombat` applies x1.25 and `RaidCrackdown` halves the clock, but no Runtime code reads `WeakPoints`, `CrackTimeEvery` or `WIPED`. The plan's fun criterion is "the Plans tick reads in a fight". Fix: build the planned WIPED tag on `CrackdownMeter` and the weak-point tick in `MobAiFx`.
- **GF-2 (high, feedback_juice, minute).** A buy, a deal or a MALFUNCTION is one 22 px pink line and a re-layout. Nothing reads `LastMalfunction`. The garage already rings a register, counts the bank down and jolts the mech; reuse that grammar here, plus a stamp on the card, a shake and an armour drain for a malfunction.
- **GF-3 (medium, feedback_juice, campaign).** There is no "?" reveal. `OpFlow.Name` still returns "Unknown" and `ShowRestStop` hard-cuts to the screen. The Player moment is "a '?' opens". Fix: a skippable 0.8 s card turn into the title, with a sound per type.
- **GF-4 (medium, agency, campaign).** Bazaar weapons cost 2x for "fit now", and fitting is mandatory. A Mk I part replaces whatever is in that slot (maybe a Mk III) until the op ends, and the card shows neither the slot, the replaced part nor the garage price. Fix: show them. Options for kr0: the part arrives at Mk II, or the player can take it home unfitted.
- **GF-5 (medium, fairness, minute).** The malfunction rule is fair, but the card says "1 in 3 installs surge" without the cost (25% armour). The sting is about 13 scrap at the stall's own repair rate, so it bites only when the 200 buy drains the bank. Repairing first and then buying wastes the repair. Fix: state the cost and nudge "repair after you buy".
- **GF-6 (medium, fairness, raid; kr0).** In 1 op run in 3 the stop before the Uplink is the Defector, so the boss mission starts with no repair since stop 1. D153 guarantees a repair per op, not one before the Uplink. Options: no Defector right before an Uplink, or a small patch sold at the Defector.
- **GF-7 (low, agency, minute).** The Wipe card says "half speed". Its real value lands after wave 4 (roughly tier 5 vs tier 3 at the end of a 7-minute mission), so write it in tiers as the GDD does. Plans cost the same whatever the unit.
- **GF-8 (low, readability, minute; capture).** The panel (x 1020 to 1800) covers ASSET-083's guns and chip case (x 960 to 1260). Fix: mirror the panel at the stall, or ask for an r2 with the goods left of centre.
- **GF-9 (low, downtime, campaign).** With all nine goods owned, the stall shows no cards but keeps the buy prompt and WALK ON. Fix: an empty-stall line from Dao, repair only.

## Reward cadence across an op

Two stops per op, one of each type at most, spaced after the long Convoy and the Sabotage: good. Vows show in 2 runs of 3 and the Defector in 2 of 3. The weak spot is repair placement (GF-6). The Bazaar's best goods take most of an op's income, which fits "one buy every few ops". Plans are capped at 5 a campaign, so they stay a campaign-long thread.

## Not checked

Nothing was played or captured. There is no campaign-layer income sweep, and no Crackdown noise sweep (GF-7's tier estimate needs one). Also not checked: vow balance, co-op stops, exploits (exploit-hunter), text voice (lore-writer), and the ASSET-083/084 video loops. Build mode after the juicer pass owes captures of a buy, a malfunction, a wiped mission and a fight with an exposed type.

## Hand-off

- To the orchestrator: route GF-1 to GF-3, GF-5, GF-8 and GF-9 to the juicer. Route GF-4 to the architect, and GF-6 (plus GF-4's options) to kr0 on the Review Desk.
- RAG queries still needed (no Bash here): `lore:ask "Dao stall Night Bazaar prices"`, `lore:ask "St0len OEM Plans"`, `art:find "ASSET-083 stall composition"`.
