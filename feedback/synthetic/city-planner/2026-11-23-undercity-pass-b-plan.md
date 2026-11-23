# Undercity pass B plan: city-planner review (plan mode)

city-planner, 2026-11-23, proposed (nothing here is a rule until kr0 says yes). Read: BOARD "Undercity pass B: plan", `design/city-planning.md` s3, s4, s9, s10, my layout half (2026-11-22), ASSET-102, canon boards `undercity-fight-street-v1` and `undercity-stack-terrace-v1`. Newest, most serious first.

## Findings

1. **High: the terrace geometry does not close.** The mound is 24 to 36 m deep in x with 4 or 5 terraces, so a tread is about 5 to 7 m deep. An 8 m ramp plus a shack (6 m, 2 m back) cannot both fit on a tread. Change: ramps run on the mound's side or front face along z (the row is about 40 m deep, so 4 flights of 8 to 12 m run fit), and treads keep 8 m or more clear of ramp cells. Or widen the mound to 40 to 48 m. Add to M5: ramp path length from street to top is at most 90 m (15 s at 6 m/s) and every tread has an 8 m shack-free walking strip.
2. **High: the walled block may swallow the kerb.** 48 to 64 m along x in a band of 60 to 76 m leaves 12 to 28 m to the avenue, against kerb lots at 20 m or less and the band-2 vault face on the west kerb (`AvA - 16` to `DeckX`). Change: pin the block to `x <= AvA - 32`, and M4 asserts it never touches a kerb lot or the vault-face lot.
3. **Medium: the housing view can paint over the vault face.** Storefront bays, mouths and signs go "on street faces". Change: `UndercityLayout` flags the vault-face lot (Slate or Stone, State look); the view skips shutters, signs and AC there. Slate and Stone bases are State palette (s4), so restrict them to kerb lots; west and mid lots use Rust and Ochre (70 percent Slum palette, s9 check 6).
4. **Medium: the gate reads as a footbridge, not a fused block.** Canon `stack-terrace` shows the street passing under one mass with floors above the portal. Change: the bridge is 12 to 16 m deep and its top joins the roof course (underside 14 m or more, 2 or 3 floors tall), so the halves read as one block. The collapse hook stays (both ends lose support).
5. **Medium: red in canon.** The gate arch, the fight-street tower and the terrace water tower carry red bands. Red is State only, so the kit stays terracotta or Ochre (ASSET-102 already maps hazard red to terracotta). Only a State checkpoint gate may use GovRed; that is not planned here.
6. **Medium: the block's half widths.** A 20 m gate in 48 m leaves 14 m halves, under the 16 m lot minimum. Make the block 56 to 72 m with the gate offset, or accept halves as single lots (state which).
7. **Medium: wave-1 and the gate.** The gate street is a 44 m canyon. Do not wait for M6 to fail: exclude cells within 8 m of the gate and under the bridge from wave-1 landings.
8. **Low: height gradient.** 36 to 20 m reads "go east". But the block at 32 to 44 m is only +8 to 16 m over mid-band lots, and canon draws it about 2x its neighbours. Raise it to 40 to 52 m (under the slum hard cap of 80). Cap lots beside the mound at 24 m so the hill stays visible against the 36 m edge.
9. **Low, missing from canon (all out of scope, keep in proposals):** roof plank bridges, the mound's retaining wall and cliff face, sodium kerb lamps (allowed as street light, few, s3), laundry and cables across the street (pass A has them), balconies and fire stairs on the face (housing covers).

## Passes

- The gate street joins both east-west streets; ramps are reachable from street cells (M4, M5).
- Streets 20 m, 12 m clear, the bridge at 14 m or more.
- Terrace at the west edge, ramp feet 16 m from the insertion: not crowding wave 1.
- Alleys, yards and the Night Bazaar out of scope is consistent with s3.
