---
id: place.uplink-crowns
type: place
name: Uplink Crowns
aliases: []
status: retired
summary: "The tall comms towers with satellite dishes and lights, owned by the State or a megacorp. In a raid, the district's Crown is the uplink node (`place.extraction-point`)."
relations:
  - { rel: part_of, id: place.the-city }
  - { rel: controlled_by, id: faction.government }
  - { rel: controlled_by, id: faction.megacorps }
  - { rel: related_to, id: faction.crew }
  - { rel: related_to, id: place.extraction-point }
rules: [design/proposals.md#content]
source: "kr0, 2026-11-02, feedback/human/2026-11-02-poi-trim-concepts-r1.md (name kept, uplinks answer); lore-writer, 2026-11-02, poi-trim-lore"
updated: 2026-11-16
---

## Facts

- Retired 2026-11-16 (kr0: "lets rename 'crowns' to Uplink nodes everywhere. they are the same towers. simplify."; LORE-D7). Its facts now live in `place.extraction-point` (Uplink node).

- In play a Crown is called an uplink node; see `place.extraction-point` for the raid rules (kr0, 2026-11-13).
- A tall tower ringed with lights and dishes (kr0, 2026-11-02 and 2026-11-13).
- Name kept by kr0 (2026-11-02), canon 2026-11-06 (LORE-D5). Concept ASSET-027, to redraw much taller.
- Giant antennae and communications dishes that talk to satellites and transmit (kr0, 2026-11-02).
- Each one is owned by either the State or a megacorp (kr0, 2026-11-02).
- The State uses them for censorship, so people believe things are OK.
- The Krew hacks them to send a pirate signal across the whole metro.
- A hackable objective in a raid (design/proposals.md).

## Open questions

- What a hacked Crown costs the State, and how fast it takes one back.
