# Narrative consistency: the Convoy revision (GDD-D169)

**Verdict: concerns.** Request `2026-11-22-convoy-revision-d169`, plan mode, 2026-11-22. Nothing blocks.

The revision fits the world. Hacking State turrets turns the Krew's hacker look into a verb, which `faction.crew` left open (line 17). It matches the Uplink's HOLD E · HACK IT and Dz33's "hack started" comms (GDD line 569), and pink for a Krew-held turret is the crew colour. Energy cells in a State or megacorp district are backed by a drafted Dao line ("a corporate power cell ... I bypassed the tracker"). Alarm, then IMPOUND keeps LORE-D9's "same procedure for the truck" and reads more clearly than a clock that starts on the first roll. Neither file uses "sealed", and turrets are "destroyed", pilots "go down": the LORE-D9 word rules hold. The gaps are the cargo, who speaks the clock, the hack against LORE-D9's backdoor, and why the Krew trip the alarm.

## Medium

- **NC-1 Nothing says what the truck hauls.** A Krew truck goes "from a depot to a dock" (GDD-D129). Dao gets "the last load" and "the delivery", and IMPOUND needs a reason the State wants the truck back rather than destroyed. Options (all proposed):
  1. **Salvaged State mech cores** from the Foundry's war-machine assembly bay (canon ASSET-092), for Dao's fixers. These are the cores Krew mechs are built around (LORE-D9). The State impounds the truck to get its cores back.
  2. Contraband parts for Dao's Night Bazaar stall.
  3. Pirate-broadcast gear for the uplink campaign.
- **NC-2 The clock calls go to Dao, but counting seconds is Dz33's trait.** Plan line 329 gives Dao "the clock started ... overtime". `char.dz33` line 33 says she "always says how many seconds are left", and Dao "counts everything in scrap". Options:
  1. Move the clock start and overtime to Dz33.
  2. Keep them with Dao, but in scrap terms.
  3. Both speak at overtime.
- **NC-3 "Cannot be hacked back" against LORE-D9.** The kill-code "lives in every State-built core ... which keep the backdoor". A State turret hacked in 3 s would keep that backdoor too. Options:
  1. The hack burns the turret's link one way. When its armour breaks, its own kill-code fires and it goes dark, so "until destroyed" is the kill-code (proposed).
  2. Dz33 cuts it off the grid. The backdoor is local and only fires on breaking (proposed).
  3. Allow a hack-back, which changes the rule.
- **NC-4 Why the Krew trip the alarm on purpose, and why the State ignores mechs at its depot until then.** Options:
  1. Dz33 loops the district's sensors. The generator's draw breaks her loop, which fits "an audit she is failing on purpose" (proposed).
  2. The generator is a stolen megacorp unit whose tracker wakes when it powers up (proposed).
  3. Leave it unexplained, as LORE-D9 leaves the lost mission.

## Low

- **NC-5 The alarm must not come from a State core calling home.** LORE-D9 says the kill-code fires "with no signal from the State". If a State-core generator pings the grid, every Krew mech would ping too. Keep the generator megacorp-made or Krew-built.
- **NC-6 Energy cells have no lore entry.** Ground them in the proposed power-cell item, or in the Foundry switchyard (canon ASSET-088). Their trackers would explain why Netsight shows cell sites (proposed).
- **NC-7 The turret hack and term.netsight's "Turret hijack".** `term.netsight` line 17 still lists "Turret hijack" as a placeholder power. D169 makes the hack a paid map action, not a power. Options:
  1. Call it HACK everywhere and drop the placeholder.
  2. Call the map action TURRET HIJACK.
- **NC-8 Who drives the truck is unstated.** `faction.crew`: "nobody sits in the van". One option is a driverless truck whose autopilot Dz33 rigged to follow the pilots' links. That would explain the 12 m rule (proposed).

## Suggestion for the radio (for the architect and lore-writer, not a pick)

- **Dz33** (seconds, systems, hacks):
  - the generator start (her loop breaks)
  - the alarms (she reads the State's procedure back)
  - the clock start, 0:30 and overtime
  - energy at 25% and at 0
  - a cell spotted (its tracker)
  - a turret hacked, and a pink turret lost
  - a clamp bolted
- **Dao** (scrap, cargo, the truck):
  - the depot (what the load is worth)
  - each checkpoint (the repair)
  - the bail-out lit ("your call", half pay) and the bail taken
  - truck armour at 25%
  - the dock, the last load and the delivery

## Not checked

- Scouting cells and turrets before the alarm is for the exploit-hunter.
- The plan (R.2) and the D169 row list different radio events, so the architect should sync them.
- Spooky J stays out because kr0 named only Dz33 and Dao.
- `char.dz33` line 21 says "radio voice in solo raids". She speaks in co-op Convoys too, which GDD comms already does.
