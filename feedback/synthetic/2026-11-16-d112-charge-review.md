# Review: GDD-D112 charge alongside the boss (HEAD 6469f846)

Verdict: pass with concerns. Sim logic matches the D112 row.

Checked and fine: chargeStep runs in Boss (RaidExtract.cs ~152) and Charge; activate resets Charge/lastInside/chargeTickT; startCharge keeps Charge; ChargeDone fires on the tick after the boss dies (PhaseTick reset, Tick > PhaseTick); held 100% ticks only on the transition; HashExtract already hashes Charge, chargeTickT, lastInside in Boss; resetExtract zeroes Charge; Raid.cs:618 no-boss fallback calls startCharge on the clear and the prompt opens next tick; all view readers switched to Charging.

Concerns:
1. HlAutopilot.cs:83, 208 (and :118) still test Phase == Charge. In Boss the bot heads for the point but is not kept inside the zone, so autopilot sweeps charge slower or not at all alongside the boss. Use r.Charging (changes sweep numbers; re-baseline tuning).
2. ChargedHold (RaidExtract.cs:42) is Boss && Charge>=1. If wave 5 has no boss or Elite, the HUD still says "KILL THE BOSS" until the wave clears. Edge case; consider ChargeBossId != 0.
3. The first test relies on a 30 s boss survival; fine, but no test for the no-boss fallback with Charge already full, or for a dev resetExtract mid-Boss.
4. GDD-D116 and D120 (Proposed) rewrite D112's start point and trickle trigger; expect this code to change again.
