# Narrative consistency: D extraction zone (plan mode)

**Verdict: concerns.** No high conflict. No canon is broken: `place.extraction-point` and `enemy.juggernaut` are proposed, and the factions agree (the Krew resists, the State sends security). Every fix below is text or lore; no rule changes.

Answer to the question: the fiction (the Krew cuts a State seal at the far point; the cut wakes the heaviest unit; security keeps dropping; scrap on the floor is lost) fits `faction.crew`, `faction.government` and `term.scrap` ("Scrap only counts if you get out"). It does not yet fit the timing of the rules, and one player string works against D97.

## Medium
- **NC-1 ludonarrative.** Tip "Stand in the ring to charge it" (FirstRaidTip.cs:29) vs the D97 drain (gdd.md:239, combo timer 8 s when still). Smallest fix: "Stay in the ring" or "Fight inside the ring". Routes to implementer.
- **NC-2 lore_vs_lore.** Lore: "lets it work while they hold the ring" (place.extraction-point:20). Rule: charge starts when the wave-5 boss dies (gdd.md:62). Smallest fix: one lore line saying why the cut waits for the boss (proposed: its jammer).
- **NC-3 timeline.** Lore has security answering the cut (place.extraction-point:21), but the approach trickle runs from the wave-4 clear, before activation (gdd.md:60). Smallest fix: lore says the trickle is the State's sweep, the cut adds the heavy unit (proposed).

## Low
- **NC-4 uncited_fact.** The seal and cutting charge are lore-writer inventions (line 29); the plan calls the point "the Krew's point" (plan line 50). Not canon; decide whose mast it is.
- **NC-5 lore_vs_lore.** Bible: "tear the block down on the way out" (bible.md:7) vs the cut-and-hold exit. Compatible with one line.
- **NC-6 lore_vs_lore.** Juggernaut "lands in the street" (enemy.juggernaut:7) vs lands at the point; "wakes" vs "lands".
- **NC-7 ludonarrative.** "floor cubes lost: N" and half pay for trickle have no fiction. Matches the pillar, so no clash; "left on the floor: N" reads kinder.
- **NC-8 name_collision.** "cutting charge" (a thing) vs the zone's "charge" percent. Rename the lore object (proposed: "cutter").

## Not checked / passes
Twist "Wave 4 lands in another band" agrees with gdd.md:57. The other HUD strings agree with GDD-D101. Partner outside still leaves (gdd.md:64), matching "every living mech leaves together". See the JSON `not_checked` for the Warden bark attribution.

Options for each finding are in the JSON; none is chosen. Suggested facts are marked proposed.
