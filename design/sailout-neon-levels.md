# SailOut: Undercity-style levels from the Neon packs

Proposed, 2026-11-29 · for kr0 · Three plans for a SailOut level that plays like the Undercity, built from Daelonik's Neon City Bundle (Neon City, Neon Buildings, Neon High City, Neon Underground) and Neon Ads. Nothing here is a GDD rule; pick one (or parts of several) and it becomes a SailOut level slice. Prototype spec: [prototypes/sailout.md](prototypes/sailout.md).

**What the packs are known to hold.** Neon City: over 800 modular prefabs for streets, building shells inside and out, props and neon signs, with demo scenes. Neon High City: over 300 prefabs for high platforms and floating bridges. Neon Buildings: premade buildings. Neon Underground: metro system and graffiti tunnels. Neon Ads: 1093 prefabs of screens, holograms, neon pieces and support beams (in SailOut now). Until the four city packs are in My Assets and imported, these plans go by the bundle's store description, not by the prefabs themselves; each plan gets a fit check against the real kit before it is built.

## What carries over from the Undercity

The Undercity's frame, from the GDD: a hand-made map about 768 by 512 m and up to 96 m tall; five height bands from the slums to the podium, wave N landing in band N; 20 m streets with headroom for a standing mech, narrow lanes and roofs as routes; an overpass deck on pillars whose spans are the main collapse targets; 3 relays that pull the Krew across the map; four State vaults; the Uplink about 96 m from the far end in a 63 m clear disc ringed by breakables, a hospital, a vault tower and a metro station with a train.

## The one call every plan needs: scale

Daelonik's kit is built for people. The Neon Ads demo street is about 8 m wide with 4 m storeys. Hardlight's mech is 6.5 m and the FRAME mech is 9.2 m. Each plan below names its answer:

- **A. Scale the kit up** (x2.5): a 4 m storey becomes 10 m, an 8 m alley becomes 20 m, the Undercity's street width. Props and signs scale with it, so the city reads as normal size and the mech reads as human-ish. Cheap, but texel density drops by 2.5 and signs read huge in free cam.
- **B. Keep the kit at 1:1 and give mechs the big spaces**: mechs walk the boulevards, the high-city platforms and the roofs; the human streets are texture below them, entered only by breaking through. The mech reads as a giant, which fits "the Krew's mechs in the State's city".
- **C. Mixed**: 1:1 kit for dressing, signs and interiors seen through windows; scaled-up shells (x2) for anything a mech walks through.

## Plan 1: Neon Undercity, a straight port

The Undercity's layout cell for cell, reskinned. Same bands, same relays, same Uplink ring, so Hardlight's rules and waves drop in unchanged. Scale answer: **A** (x2.5).

```
 W                                                        E
 +-------------+------------+------------+--------------+
 | SLUMS b1    | SLUMS b2   | OVERPASS   | CIVIC  | POD |
 | Neon City   | shacks,    | DECK b3    | STRIP  | IUM |
 | back alleys | stalls,    | High City  | b4     | b5  |
 | ramen,      | Neon Ads   | bridge on  | Neon   | UP- |
 | laundromats | stacked on | pillars    | Bldgs  | LINK|
 | [insert]    | roofs (R1) | (R2)       | towers |  ◎  |
 +-------------+------------+------------+--(R3)--+-----+
                     metro (Underground) under b3 to b5, opens at the podium station
```

- **Band 1 to 2, slums:** Neon City street kit at its densest: shop fronts, stalls, cables, neon pieces. Relay 1 on a slum roof under a stack of Neon Ads screens.
- **Band 3, the overpass:** High City platforms and a floating bridge as the deck, on pillars a Juggernaut can slam. Relay 2 mid-span.
- **Band 4, civic strip:** Neon Buildings premades as the megablock row; the State's annexes in the same shells, repainted red. Relay 3 on the megablock row. Two vaults here, two in the slums.
- **Band 5, podium and Uplink:** the 63 m clear disc. The ring: the hospital and vault tower from Neon Buildings, the metro station from Underground with its train on an elevated span.
- **Neon Ads job:** the district's read. Every megacorp tower carries curved screens and holo logos; the State's buildings carry none, so a dark facade says State.

**Best for:** testing whether the Neon look can replace the ink look without touching any rule. **Risk:** the x2.5 scale and blurrier textures; it may read as "Undercity with a new coat" rather than a new place.

## Plan 2: Neon Stack, the city goes up

The Undercity's five bands turned vertical. The district climbs from the metro to the sky platforms, and band N is a floor, not a district strip. Scale answer: **B** (1:1 kit, mechs on the big floors).

```
  b5  SKY PODIUM      High City platforms, the Uplink on the top deck      ~90 m
  b4  BRIDGES         floating bridges between Neon Buildings towers       ~65 m
  b3  ROOF MARKET     roofs of the street blocks, Neon Ads everywhere      ~40 m
  b2  STREET          Neon City boulevard, 1:1, mechs fill it              ~15 m
  b1  UNDERGROUND     metro hall and tunnels, the insertion                  0 m
```

- **Footprint:** about 400 by 400 m, so a smaller map than the Undercity, with the same walking distance spent climbing.
- **Climb:** ramps, freight lifts and jet jumps join each floor to the next; every floor has two ways up so a wave cannot plug the route.
- **Relays:** one in the metro, one on the roof market, one on a bridge; each pulls the Krew to the far side of its floor.
- **Uplink:** the top deck holds the 63 m disc; the ring's breakables are sky-platform kit (rails, antennas, a moored shuttle) and the drop off the edge is the hazard.
- **Neon Ads job:** each floor gets one ad family, so the floor is readable at a glance: holograms underground, screen walls on the street, neon pieces on the roofs, giant curved screens on the bridges.
- **Destruction:** bridge spans and platform struts are the collapse targets; dropping a bridge sends the fight down a floor.

**Best for:** a fresh shape that uses High City and Underground fully and shows the mech's jump and flight. **Risk:** vertical maps are harder to read top down; the Netsight map and wave landing rules assume a flat district and need a GDD call before this could be a Hardlight map.

## Plan 3: Neon Night Market, one long street

A tighter, linear take: one long, wide market boulevard from the slums to the Uplink, side alleys as flanks, and the city towering over it. Scale answer: **C** (scaled-up shells, 1:1 dressing).

```
 insert                                                            Uplink
   ▼                                                                  ◎
 ══╦═════════╦═════════╦══════════════╦═════════════╦══════════════╗
   ║ alley   ║ alley   ║  overpass    ║ megablock   ║   podium     ║
 b1║ (vault) ║   b2    ║  crosses b3  ║  row b4 (R3)║   b5 metro   ║
 ══╩═════════╩═════════╩══════════════╩═════════════╩══════════════╝
       (R1 on a roof)       (R2 on the overpass)
```

- **Size:** about 900 by 260 m. The boulevard is 30 m wide (two mechs side by side with room for a convoy), alleys 20 m.
- **Read:** the whole run is visible down the boulevard: the Uplink's tower glows at the far end from the insertion, like the hologram that is hard to see from the Undercity's streets today.
- **Bands:** the boulevard rises in steps (stairs, ramps, a broken overpass), so the bands are both distance and height.
- **Flanks:** alleys loop back to the boulevard, so a wave can be dodged; vaults sit in alley dead ends.
- **Neon Ads job:** the market's identity. Screens hang across the boulevard on support beams, low enough that a jump clips them. They break when shot, and the street gets darker as the fight moves through it.

**Best for:** a fast, readable first SailOut level and a good Convoy map. **Risk:** linear, so less choice of route than the Undercity; relays have less room to pull players across the map.

## Recommendation

Build **Plan 3 first** as SailOut's first hand-made level. It needs the fewest new rules, the boulevard handles the scale problem, and it shows Neon Ads best. Use **Plan 1** if the question is only "can Neon replace the ink look in the Undercity". Keep **Plan 2** for when the bundle is in and High City and Underground have been looked at in the Gallery.

## Next steps

1. kr0 adds the four Neon City packs to My Assets (and OKs, or fetches, Daelonik's URP add-ons). They then join SailOut's level list and Gallery on the next Build Scene.
2. Fit check: walk the Gallery with the mech, measure street, storey and platform sizes, and settle the scale answer.
3. kr0 picks a plan; the city-planner and architect turn it into a level slice (layout, bands, relays, vaults, Uplink ring) for SailOut.
