# Foundry furnace in-play read, 2026-11-23

Does the blast furnace works (slice C, `FoundryHeroes.Furnace.cs`: furnace, three domed stoves, the banded chimney, gas main, smoke) read as the Foundry Belt's landmark at play camera height?

Captured on main d3f4ca7b (protocol 78), op 2 Convoy on `foundry.json` (`convoy 4242`), chase view (pitch 5, the play lens), photo mode on (HUD and guides off), default look (kit, heroes, smoke on), audio off, 2560 x 1440. Day is `look night off`; night is `look night on`, where the weather's rain is on. The works stand past the grid's west edge, at about x -250, z 405.

| File | Where | View |
| --- | --- | --- |
| 01-convoy-depot-day | Convoy lane start, the depot (60, 66) | north-west to the works (yaw -40) |
| 02-convoy-depot-night | same | same, night |
| 03-uplink-west-leg-day | Uplink route, the x 130 leg (130, 200) | west-north-west (yaw -61) |
| 04-uplink-west-leg-night | same | same, night |
| 05-convoy-furnace-gate-day | Convoy stop 2, the furnace gate (236, 66) | west-north-west (yaw -54) |
| 06-uplink-north-street-night | Uplink route, the north street's west end (150, 305) | west (yaw -76) |
| 07-uplink-north-street-day | same | same, day |

## Verdict: not yet the landmark

It reads only from two street ends that look west: the depot (01, 02) and the north street (06, 07). From there you see the stoves' teal domes, the chimney and two smoke plumes as a band just over the roofline, about a tenth of the frame tall. From the Uplink's west leg (03, 04) a tenement block hides the works completely; only a plume shows. At the furnace gate (05) the ladle crane and the halls hide it. Nowhere does the furnace body (the hearth, the shaft cone, the head frame) read as the biggest thing in the district.

- **Silhouette:** it's small and far. K25 holds everything past the edge under about 10 degrees over the horizon, so at 300 to 450 m the furnace sits at roofline height and the 5 to 7-storey blocks in front cut it. The head frame and furnace cone don't separate from the stoves; the chimney is a thin stick next to its own smoke.
- **Glow:** none reads at night (02, 06). The cast house monitor, the tap holes and the stoves' hot rings are too small at this distance. The works go dark against the night sky; the street lamps and windows in the foreground win.
- **Smoke:** this is the best cue by day (01, 07): two dark plumes against the sky say "industry over there". At night the same dark grey goes nearly invisible against the indigo.
- **Value and colour:** the blue-grey shells sit close to the haze value by day, and the teal domes match the teal kit buildings in the foreground, so the works don't stand apart from the city.

## Fixes, in order of effect

1. **Fire at night:** make the throat or the top of the head frame a flare (an emissive card or column, HeatGlow, about 6 m), and light the plumes' undersides orange for their first 20 to 30 m. Make the cast house monitor 2 to 3 times brighter, so the works show as one warm spot from every west-facing street at night. View only.
2. **Sight lines:** keep the view corridors open. The Uplink's x 130 leg (03, 04) faces a tenement at about 20 m: drop it 2 storeys, or move the route's look point so the works show between blocks. The depot view (01) is cut by the mid-height teal and yellow blocks: lower the near ones or space them, so the furnace cone clears the roofline. Map edits in `foundry.json`.
3. **Height where it counts:** loosen K25 for the furnace alone (the head frame and the shaft to about 14 degrees from the four west street points), or move the works' anchor (`WorksFromX` -130) 30 to 40 m east, so the cone and head frame stand clearly above the blocks. Today the stoves are the tallest-looking part, and they shouldn't be.
4. **Separate the value:** darken the furnace and stove shells 2 to 3 value steps (soot black-brown, not blue-grey), keep the chimney's red and white bands strong, and stop the stove domes sharing the kit's teal, so the works read as their own mass against both the sky and the city.
5. **Smoke at night:** tint the plumes lighter (lit by the city and the flare) when the night blend is past 0.5, so they still cut the sky.

1 and 5 are look-only (juicer or tech-artist, `Runtime/Dressing/Kit/FoundryHeroes*.cs`, `FoundrySmoke.cs`). 2 is a map edit. 3 is a K25 rule call for kr0 (city-planning s13), and 4 is an art-bible call.

## After: fixes 1, 2 and 5, and the taller furnace (`after/`, same names and cameras)

Main 7f9183f7 (protocol 80): the flare on the head frame's deck, the cast house monitor 2.5 times brighter, the plume's ember 2.4 times stronger at night and the smoke lifted past night 0.5 (0d8ad146). The tenement on the Uplink's x 130 leg is lowered 22 to 19 m (the lowest K8 allows) and the one in the depot view 25 to 19 m (0d8ad146). The shaft and head frame are 7 m taller in design, about 14 degrees from the west street points, kr0's K25 exception (56bd804b).

- **Depot (01, 02):** the head frame now stands clear over the lowered block, beside the stoves and the chimney. At night the chimney's plume burns orange at its base and the smoke reads lighter against the indigo. The flare is a small warm point on top: visible, but not yet a beacon.
- **Uplink x 130 leg (03, 04):** the tenement is one storey lower and the plume and head frame tip show over it. It still hides the furnace body: K8's 19 m floor allows only one storey. Moving the route's look point, or the block, would open it fully.
- **Furnace gate (05):** unchanged; the ladle crane and halls frame it out. That's by design: you're at the gate.
- **North street (06, 07):** the works read as a group, with the head frame taller than the stoves and the lit plume over them.

Left for kr0: fix 4 (darker shells, the domes off the kit's teal). A bigger flare is a cheap next step if one warm point should read from every street at night.

## After, round 2: kr0's palette, the bigger flare, the city-planner's map (`after/` replaced, same names and cameras)

Main ba5f9878 (protocol 86): the works in "Soot rust and gunmetal" (kr0's pick: soot rust #643834 shells, gunmetal frame and stoves, grey dome caps, Bone chimney bands; 7aba8300), the flare 8 x 5.5 m with a white-hot core, the monitor at 2.2, H1 narrowed to 28 m, and the H2 lot lowered.

- **By day** the works now read as one dark mass under the haze, apart from the city's brick and teal (01, 07). The chimney's bone bands mark it as a stack.
- **The x 130 leg (03, 04)** now shows the head frame and the stoves between the narrowed H1 and the next block. The furnace finally reads from the Uplink's west leg.
- **By night** the flare is a clear warm point on the head frame (02, 04, 06), the lit plume base glows over the chimney, and the dark shells give the glow a mass to sit on.
- **The furnace gate (05)** is unchanged (framed out by the crane, by design).
