# Narrative consistency: Convoy race plan and LORE-D9 (kill-code, Relink spike)

**Verdict: concerns.** Request `2026-11-21-convoy-race-plan`, plan mode, 2026-11-21.

LORE-D9 fits the world well. A black-market chip sold by Bazaar fixers suits canon `place.night-bazaar` ("stalls are run by fixers who also run Krew garages") and Dao ("asks no questions about where parts came from"; sells at the stall, rebuilds at the garage, "never mentioned in the same breath", which backs "never in the garage"). A living pilot sealed in a dark frame explains GDD-D136 (goes with the team, banks nothing) and GDD-D152 (no revive) better than any rule note can. The Convoy's lockdown, impound and wheel-clamp procedure is the State's clinical voice. Three gaps need kr0 or the architect before the lore-writer drafts `term.kill-code`: where the code fires from, the "garage bench" with no garage mid-op, and the lost-mission fate.

## High

- **NC-1 'District sealed' brings back a dropped canon word.** Plan 2.1 (line 27) "the district is sealed and the truck impounded" vs canon `place.extraction-point` line 25: the "seal" wording is dropped (and line 40 asks whether the Warden's "District sealed. Nobody leaves." still fits). Options: drop "sealed" and keep LOCKDOWN / IMPOUNDED; or kr0 brings the seal back as a Convoy procedure (proposed), which also settles the Warden bark; or "locked down". LORE-D9 also uses "sealed" for the cockpit: two seals in one mission.
- **NC-3 Where the kill-code comes from.** LORE-D9: "the State floods its link" vs canon extraction-point line 29: in a Krew-held uplink, bots "can no longer receive signals from the State". If it is a grid flood, it fails in every Sweep, in First Light's Krew-held Undercity, after the node flips, inside a Blackout (`term.netsight` line 19), and when a collapse kills a mech. Options: the code is local, in every State-built core, including the salvaged cores in Krew frames (proposed; fits "the bots continue", line 33); or the nearest State unit fires it; or keep it and ignore the edge cases.
- **NC-5 "Garage bench" vs ops.** LORE-D9: "A burnt link needs a garage bench and a fixer" vs GDD line 596: refits happen only in the garage before an op's first mission. A pilot downed in mission 1 plays mission 2 with no garage visit. Options: a fixer patches the link wherever the Krew picks the pilot up (proposed); the link recovers once the flood stops (proposed); the architect first states what a downed frame carries into the next op mission. Routes to architect.

## Medium

- **NC-2 LOCKDOWN and Crackdown.** Two State-pressure names on one HUD (plan line 107, GDD line 87), neither with a lore entry. Give each a one-line meaning, rename the clock (e.g. CURFEW, proposed), or show the clock with no noun.
- **NC-4 No lore says why a Krew frame can be kill-coded, and none mentions a "neural link".** Bible: mechs are scrapped "out of what the city throws away", "stolen and rewired". One sentence in `term.kill-code` closes it: salvaged State cores keep the backdoor (proposed).
- **NC-6 Lost mission (the open question).** Both floated answers break something: "pulled out before the seal" contradicts LORE-D9's instant seal, and "the State takes the frames" contradicts "parts never lost" and the starter that can't be lost. GDD line 596 keeps the bank and parts and loses the mission scrap, the crate and the op's progress. Options below; never picked here.
  1. **Impound buy-back (proposed):** the State tows dark frames and their sealed pilots to an impound yard. Dao's fixers buy them back through the Night Bazaar, no questions asked, and the mission's scrap is the price. This maps onto what the rules take and keep, echoes the Convoy's "truck impounded", and fits Dao's voice ("Bring it in. I won't ask whose it was.") and his fear of a State sweep.
  2. **The seal holds (proposed):** the State can't open a sealed cockpit, so it dumps the frames, and the Krew pulls them from the heap.
  3. **The State keeps the frames** and Spooky J rebuilds from owned parts. This strains the keep rules.

## Low

- **NC-7** LORE-D9 "goes with the team" vs canon line 31 "every living mech leaves together": a dark frame needs a way out in the fiction (the Krew pickup tows it, proposed; or "living" means the pilot).
- **NC-8** GDD still says "destroyed" (line 147) and "a death" (line 512), and the report has a VOID receipt, while the lore says the pilot lives. Keep "death" as a rules word and put DOWN or DARK on screen, or let gdd-keeper reword it once LORE-D9 is canon.
- **NC-9** The clamper is a new State unit role with no lore line. Add a clamp fact to `enemy.police-walker` and `enemy.enforcer`, or treat "clamper" as a generic job.

## Not checked

`faction.megacorps` (megacorp districts and the kill-code); the stall-card and relink FX art; the Relink spike item text (not drafted yet); "Overtime" as a player word after GDD-D102 retired the old overtime.

`npm run lore:check`: 0 errors, 19 warnings (canon entries relating to proposed ones; none new to this plan).
