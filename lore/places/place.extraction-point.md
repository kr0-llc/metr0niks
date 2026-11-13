---
id: place.extraction-point
type: place
name: Extraction point
aliases: [the extraction point, the uplink node, the far point]
status: canon
summary: "The State's uplink node in a raided district: the Krew hacks it, the State sends its boss, and once the boss is down and the area held, the node goes Krew and State bots lose their signal."
relations:
  - { rel: part_of, id: place.the-city }
  - { rel: related_to, id: faction.crew }
  - { rel: related_to, id: faction.government }
  - { rel: related_to, id: place.uplink-crowns }
  - { rel: related_to, id: enemy.juggernaut }
rules: [GDD-D101, GDD-D102]
source: "kr0, 2026-11-12, Review Desk lore-place-extraction-point (accept with change: no podium, uplink node, hack, boss response, Krew control); lore-writer, 2026-11-12, rewrite of the 2026-11-11 proposal (2026-11-11-workstream-i)"
updated: 2026-11-12
---

## Facts

- Canon by kr0, 2026-11-12 (Review Desk: "largely correct", with the change below). Id kept; the earlier "podium", "seal" and "cutter" wording is dropped.
- Every raided district has one uplink node. The Krew activates it in order to hack it (kr0, 2026-11-12).
- The hack triggers the State's response: its boss (kr0, 2026-11-12). The wave's boss, or an Elite, lands at the node and the sweep thickens (GDD-D101).
- Once the Krew defeats the boss and secures the area for some time, the uplink goes under Krew control (kr0, 2026-11-12).
- A Krew-held uplink means the State's government bots stop working: they can no longer receive signals from the State (kr0, 2026-11-12).
- The node is a terminal the Krew activates by hand; starting the hack is the Krew's call (kr0, 2026-11-12: "make the uplink terminal an object players can activate with E"). As the boss lands, the zone the Krew must hold grows out of the node to its full size, about 30 m (kr0, 2026-11-12; GDD-D103). With a full crew inside, the hold takes 60 s, longer with fewer, and it waits with nobody inside (GDD-D101).
- When the hold is done, every living mech leaves together. Scrap still on the floor is lost (GDD-D101).
- Proposed: the drones that drop from the wave-4 clear onward are the State's sweep, already running before the node is activated; the activation brings the boss and thickens the sweep.
- When the node flips, the State's bots already on the field keep fighting (kr0, 2026-11-12: "the bots continue"). Only the signal for new orders is cut; nothing on the field drops dead.
- The uplink node is not an Uplink Crown (`place.uplink-crowns`): a Crown is a giant city mast, the node is a district relay on the same State network (kr0, 2026-11-12).
- No proper noun for the node itself: kr0 has not named it.

## Open questions

- "Secures the area after some time": whether this is the same 60 s hold as GDD-D101 or a longer one.
- Whether the Warden's "District sealed. Nobody leaves." (proposed bark) still fits; the seal idea is gone.
