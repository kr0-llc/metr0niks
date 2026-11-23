# Game feel: Foundry relay tour (audit mode, basis: on paper)

**Verdict: concerns.** No 0 on readable, responsive or fair, but satisfying scores 0 on the two top findings. The Foundry Uplink's walk after wave 4 is not dead walking. It is a 4.5 minute drone drip that ends 433 m from the terminal, right before a solo Warden fight of about 4 minutes. The only evidence is the orchestrator's autopilot timing (God mode, solo, alert 2): 3 splices by 132 s, activation at 265 s from wave 4's clear. Nothing here is a capture or a hand play.

## The answers

- **Dead walking?** No, but it is samey. The trickle drops a drone every 12 s. Each relay wakes 2 riot drones and response drones. Patrols lead with a drone at tier 1. At alert 2 every threat on the tour is a drone, and the map's nine hazards are all Convoy-only (GF-3).
- **Readable order?** The order is readable after wave 4: the strip, NEXT RELAY metres, a marker, beacon segments and Netsight. Before wave 4, nothing points to the relays outside Netsight, even though all three sit 40 to 118 m off the waves 1 to 3 path (GF-1). The trail's cubes thin out on the long legs (GF-5). Beyond 60 m a relay is only a screen-edge chevron (GF-8).
- **Is ~4.5 min right?** No. The tour runs 1,155 m in straight lines against a 132 m direct walk: 1,023 m extra, 2.9x the 350 m the Undercity accepted. A new pilot who has to find the relays will take 5 to 6 minutes. Target: 120 s or less solo and 90 s or less for a pair from wave 4's clear (GF-2). In co-op the map splits well (about 100 s each), but both pilots get the same NEXT RELAY (GF-7).
- **Roof jet?** The jet is easy (9 m rise, 15.4 m peak). The landing is not: the catwalk is 4 m deep and the mech 3.12 m wide, and only Netsight says ROOF (GF-6).
- **Frustration points:** walking past all three relays during the waves and then backtracking (GF-1). The last splice at the south-west corner, 433 m from the Uplink (GF-4). The far-west relay with no landmark (GF-10).

## Fixes, ranked by effect

1. **GF-1 (high): point to the relays from wave 1's clear, at every alert.** Show the strip and NEXT RELAY for the current band's relay, with a Krew line in breathers 1 to 3: the catwalk is 94 m off the first leg, the smelter yard 118 m off the x 130 leg's north end, and the gantry 40 m off the north street. The walk after wave 4 drops to about 132 m (about 17 s). Each relay becomes a detour of 80 to 240 m with the wave following you in. GDD text: kr0.
2. **GF-2 (high): set a Foundry walk budget.** At most 120 s solo and at most 90 s for a pair after wave 4. Get a per-leg autopilot log: the last leg's 433 m took 133 s, 3.3 m/s against the mech's 8 m/s.
3. **GF-3 (medium): make each site a fight.** Change `RelayTune.WalkerFrom` from 3 to 2 (a Police walker per site at alert 2, a 20 to 30 s fight). Arm H4's drop at the gantry on the Uplink.
4. **GF-6 (medium): Roof relay.** Add an 8 x 8 m landing pad at x 206 to 214, z 36 to 44, or a rail on the north edge. Add a "JET · key" chip and a ring within 12 m of the jet cell.
5. **GF-4 (medium): choose the trail order by the whole tour.** Furnace, then smelter, then gantry is +20 m and ends 244 m from the terminal on the north street, not 433 m away.
6. **GF-5 (medium):** share the trail's cubes by leg length, with at least 1 cube per 15 m. Today the split is equal across legs of 119 to 433 m.
7. **GF-7 (medium):** give each pilot their own NEXT RELAY in co-op (HUD only).
8. **GF-8 (medium):** add a cyan sky beam over each unspliced relay, visible to 450 m while the terminal is locked.
9. **GF-9 (low):** the tour adds about 560 Crackdown points (0.75 of a tier) before the Warden. GF-1 cuts this to about 70.
10. **GF-10 (low):** the furnace works stand straight behind the smelter yard relay. The furnace read's night flare (fix 1) is that relay's landmark. Keep "furnace" out of the south relay's player-facing name.

## Numbers (straight-line, plan; wave 4 clear assumed at (384,320))

| Leg | m |
| --- | --- |
| wave 4 clear to plate-gantry (268,345) | 119 |
| to smelter-yard (60,400) | 215 |
| to furnace-catwalk (210,42) | 388 |
| to terminal (512,352) | 433 |
| total / direct | 1,155 / 132 |
| co-op split A (gantry, smelter, terminal) / B (furnace, terminal) | 789 / 761 |

## Not checked

Captures, a hand run, nav path lengths, alerts 1 and 3, 3 to 4 pilot co-op, the splice beats on this map, the Crackdown tier at wave 4 in a real op 2 run. Still needed from the RAG: `lore:ask` on Foundry relay names, `art:find` on the furnace works at night.
