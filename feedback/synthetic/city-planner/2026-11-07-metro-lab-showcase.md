# Showcase Street, Stage 1: city-planner review

Nov 7, 2026 · city-planner (synthetic) · Brief `feedback/synthetic/city-planner/briefs/2026-11-07-metro-lab-showcase-captures.yaml`, change 83c54b5 · Against `design/city-planning.md` sections 2, 4, 8 and checks 6 and 8, `art/style/hardlight-ink.md` and the canon in `art/levels/megacity/canon/` (Uplink Crown, security base, junction station, hospital, layer cake).

Captures: `art/metro-lab/showcase-verify-{overview,hero,bazaar,chopshop,junction,megablock,spire,power,base,hospital,walk,marker,jumplist}.png`. Plain blocks, no kit art (ASSET-042 not marked), so this review covers silhouettes, sizes against the 6.5 m mech, order along the street, networks and line ends, and colour roles. Code was read to confirm what the captures could not show (`Gen/Showcase/MetroShowcase.cs`, `MetroBuildings.SpireAt`); nothing was edited.

## Verdict

The street works as a walk. The 72 m section holds up: lanes are clear, plinths run along both kerbs, and the El stays over the S lots with the crowd lane clear under it. The Undercity end reads well: containers, stall neon, the kr0 sign and the Krew shutter spilling pink onto the pavement. The order (Undercity, Junction, Stacks, State posts, Foundry, Corp facing the base, Crown, hospital) climbs through society as section 8 intends, and the Crown stands about 250 m over the HQ. Three things stop it reading as a city slice. First, one line end is a registered run-out that is not built, so it is a dead end in the air (now ruled below). Second, the rows stand in a strip about 260 m deep inside a 1024 m plot, so the Cross line runs over bare paper. Third, the tall landmarks (Crown, surveillance spire, HQ, hospital, Junction hall) are plain shafts and boxes that do not match their canon silhouettes. Brand pink also shows in State and corporate windows through the shader.

Counts: **3 High, 7 Medium, 3 Low** (13 findings, one over the brief's 12 because the run-out ruling is its own item).

## Run-out ruling (deviation 3)

**Ruling: change the rule. No run-out on the Showcase; both Cross line ends are tunnel portals.** A run-out only works if fog hides the end of the deck. The Showcase has an overview camera (shot 3) that sees both edges of the 1024 m plot, and fog closes at 3 km. Even if the plan held 256 m more, the deck would still visibly stop at the edge of the plan. Section 2 now says a run-out is legal only where the plan holds its 256 m outside the walkable plot **and** fog hides the deck's end from every camera the level offers; otherwise build a tunnel portal (or, on a highway, a gantry). Section 8 now ends the Cross line in a portal at each edge, and gives the Stage 2 interchange east leg a portal at the N edge too. Row 26's cues say the run-out is reviewed on the procedural city, not here. The row name and slot cell are unchanged, so `metrolab-check.mjs` still matches the manifest.

**What to build:** at the N edge, a second El portal like the S one (16 m opening, 16 m clear above the 40 m deck, wall at least 64 m wide rising to 64 m), with cyan El signage. Per the new section 8 sentence, each portal wall is the **end face of a backdrop block** at least 64 m wide, 64 m deep and 64 m tall, so it reads as the next block of the city and not a lone wall. In code: remove the two pylons at x 826/850, z 500 to 516, change the `eN` node from `EndKind.RunOut` to `EndKind.Tunnel`, and make the line-end test assert the built object's size, not only its kind.

## High

**H1. The N end of the Cross line is a dead end in the air.** In `showcase-verify-overview.png` and `-jumplist.png`, the Cross line runs north from the Junction over empty ground and stops at the plot's back edge, with only two 4 m pylons beside it. `MetroShowcase.Ends` says "nothing is drawn past the plot", yet `Rail` registers the end as `EndKind.RunOut`. So the check "every line end legal and built" passes on a run-out that was never built. This breaks section 2's hard rule and is kr0's old "stops abruptly" complaint (2026-11-02 H1).
- Fix: build the ruling above. Test: every `RunOut` end has 256 m of deck inside the plan past the walkable bound (none on the Showcase); every `Tunnel` end has a wall at least 64 x 64 m with a 16 x 16 m opening over the deck, and a solid block behind it.

**H2. Brand pink shows in State, corporate and Stacks windows.** In `showcase-verify-megablock.png` (Stacks), `-hospital.png` (Medical) and `-walk.png`/`-marker.png` (megablock face), pink `#ff4f9a`-looking windows are scattered among the WinWarm ones. This is `MetroLab/InkLit` (BOARD "Open": about 3.5 percent of lit windows pink, some cyan). Check 6 only reads boxes and lot windows, so it cannot see this. Colour roles bind every row (section 4): brand pink belongs only to crew tags, crew holograms, Krew lots and allowed shop fronts. A pink window on the hospital or the megablock says "crew" where the crew does not live.
- Fix (tech-artist, shader): no pink window tint by default. Allow pink and cyan windows only through a per-lot flag that Slum, Market, Bazaar, Undercity and Krew lots set. Test: render a chunk of the megablock, hospital and HQ and count pixels in the brand-pink hue band; expect zero outside tag decals.

**H3. The Cross line runs over bare paper; the strip is not a city slice.** In `showcase-verify-overview.png`, every row stands within about 130 m of the axis (the factory reaches about 290 m on the N side; the power plant halls and the S portal are the only things further south). The other 60 to 70 percent of the 1024 m plot is an empty cream plane. The El crosses about 400 m of it on each side and the S portal stands as a lone box in the void. The ink pillar is "huge city, the skyline running to the edge", and section 2's portal wall is meant to be "the next block's face". Here there is no next block. From above, the gallery reads as a model on a table.
- Build: backdrop filler from row 11 (ordinary blocks, zone heights: Stacks 96 m around x 896 to 1136, Undercity 8 to 48 m west of 880, Foundry and Corp further east). Fill from the back of each row to 64 m short of each plot edge, on both sides of the Cross line, with the line's 12 m corridor and pillar cells reserved. The portal walls become those blocks' faces. Label the filler as backdrop so check 8 ("each row stands once, nowhere else") does not count it as row 11. Alternatively, put skyline cards on the plot edge at 128 to 240 m. This is a gallery, so filler can stay low-detail and unlabelled.

## Medium

**M1. The Uplink Crown reads as a radio mast, not the canon Crown.** In `showcase-verify-hero.png` and `-overview.png`, the Crown is a thin shaft with a crossbar at the top. Canon `uplink-tower-v1.jpg` is a heavy tapering lattice packed with dishes, with guy cables spreading wide to the ground, one giant dish **tilted** at the top, and big signal rings. The build's giant dish is a flat 22 m disc 2 m thick, which reads as a line from below. Its guy cables step out only 6 to 30 m from the axis, so they merge with the legs. The Ochre beacons are 2 x 2 x 3 m and the cyan rings 2 m thick, so at 600 m they vanish (verifier note 5).
- Fix: tilt the top dish 30 to 45 degrees as a stepped bowl at least 8 m deep; hang 6 to 10 mid-size dishes (6 to 12 m) on the lattice faces; run guy cables from about 360 m out to anchors 96 to 128 m from the axis; make beacons 4 m and the cyan rings 4 m thick, 16 to 24 m out from the lattice. The lattice base should be at least 40 m across, so it reads as a tower and not a pole.

**M2. The surveillance spire (row 14) reads as a chimney.** In `showcase-verify-spire.png` it is a plain grey 4 x 4 m shaft (`SpireAt`; row 14 says 8 x 8). Its six 2 m red lights are off the top of the frame, and it has no red banners. It stands next to a 160 to 200 m cooling tower and the 200 m megablock, so its 128 m read as the shortest thing in view. Canon `security-base-v1.jpg` shows a spire crowned by a cluster of many red searchlights.
- Fix: an 8 x 8 m shaft as row 14 says; a head 16 to 24 m across of 12 or more searchlight boxes of 3 to 4 m in GovRed, with beams (cones or cards) sweeping out; two red banners at 1/3 and 2/3 height. Aim the stop's eye shot up so the head is in frame. Check: the row 14 head has at least 12 GovRed lights.

**M3. The Junction station does not read as a glass hall where two lines cross.** In `showcase-verify-junction.png`, from the street the hall is a dark slate hopper on a heavy pillar. The glass arch (three 2 m Glass steps) cannot be seen from below, and the eye shot is half blocked by a Cross line pillar in the foreground. In `-walk.png` it reads as a skybridge. Canon `junction-station-v1.jpg` is a bright glass hall with two lines visibly crossing, glass footbridges and a cyan transit sign.
- Fix: glazed side walls (Glass with WinCyan) for the full 48 x 96 m hall, 16 m high above the deck; a cyan transit sign on both street faces; the Line 1 deck visibly entering the hall from the west. Move the stop's eye shot off the pillar's line, or aim it so the pillar is not in frame.

**M4. Eye shots of tall rows show a wall of windows, not a silhouette.** In `showcase-verify-megablock.png`, `-hospital.png` and `-power.png`, the frame is filled with facade texture. The megablock and hospital look the same (Cream/Stone with a WinWarm grid), and the power stop is a gap between two tower flanks with a pylon that reads as a grave cross. This breaks the fun criterion "each building named by silhouette before its label". No eye shot has the 6.5 m mech outline for scale (BOARD "Open").
- Fix: for rows over 64 m tall, open the stop on the hero shot (eye shot on key 1). Build the 6.5 m outline at every stop's plinth, not only the first. Hospital: put the canon's cross-plan and helipad ring where the street can see them (a red-free cross glyph in cyan on the ward tower's face, plus the queue canopy and gates on the podium edge), so it does not read as housing.

**M5. The Tech HQ is a plain box, not a blade.** In `showcase-verify-overview.png` and `-hero.png`, row 20 is a vertical slab with dotted cyan points on its roof edge. Canon `tech-hq-v1.jpg` is a glass blade (a tapering or slanted top) on a guarded podium, with a hologram ring crown.
- Fix: taper or slant the top 25 to 30 percent (a stepped wedge on 8 m steps); make the crown ring a continuous cyan ring 4 m thick, 8 to 16 m above the roof; podium 24 m with the guard posts.

**M6. Row 6 (Market) reads as a brick tenement.** In `showcase-verify-chopshop.png` (left) and `-walk.png` (right), the lots east of the Chop Shop show Rust walls with regular window grids, the same as row 7. Row 6 asks for awning rows, stalls on stumps and hung laundry (canon `undercity-market-v1.jpg`). Heights look inside the 32 m cap, so this is a shape issue, not a rule breach.
- Fix: no window grid on Market lots; awning cloth (AwnRed and AwnTeal) every 8 to 16 m at 4 to 6 m height; stalls on 2 m stumps. Laundry above 12 m only.

**M7. Magenta may read as brand pink at game zoom.** In `showcase-verify-walk.png` and `-marker.png`, the far plinth fronts glow in one pink hue. I cannot tell `CorpAccent` `#e23dd0` apart from `#ff4f9a` at this distance through fog. If the corporate vending machines and kiosks read as crew pink, the colour roles fail by eye even though check 6 passes by value.
- Ask kr0 along with the magenta question: keep magenta only if it moves clearly toward violet (for example a hue at least 30 degrees from `#ff4f9a`), or drop it and use cyan for corporate ads. A capture with both colours side by side on one plinth would settle it.

## Low

**L1. The base spire meets the rule only by standing far back.** The spire is 192 m at z -168 or beyond, so the 300+ m HQ and the 600 m Crown across the street are just over 192 m away. The rule holds, but in the overview the base has no landmark at all (no spire can be picked out among the base blocks). `showcase-verify-base.png` shows the red bays well, but no perimeter wall or corner turrets. No change to the rule. Make the base's GovRed searchlight head as large as M2's, and aim the base eye shot so the 16 m wall and a corner turret are in frame.

**L2. Row 2 is only "street under the El" in Stage 1.** The highway on the median over x 400 to 640 comes in Stage 2, so the layer cake of canon `undercity-valley-v1.jpg` (highway at 24 m, El at 40 m) is half there. Expected; the Stage 2 review covers it.

**L3. The S portal's opening reads oddly from above.** In the overview, the opening sits mid-face on a free-standing 72 m box. It will read correctly once H3's backdrop block stands behind it. The cyan sign over the opening is right (El signage).

## Top fixes

1. Build the ruling: both Cross line ends become tunnel portals, each the face of a backdrop block; drop `EndKind.RunOut` on the Showcase; test the built size of every end (H1, L3).
2. Fill the empty plot with low-detail backdrop blocks to 64 m short of each edge, so the El runs over a city and the portals have a block behind them (H3).
3. Stop the shader's pink and cyan windows outside crew and shop lots, and add a pixel-hue test on State, Corp and Stacks chunks (H2).
4. Give the landmarks their canon silhouettes: a tilted giant dish, wide guy cables and big rings on the Crown; a red searchlight head and banners on the surveillance spires; a glass Junction hall; a blade HQ (M1, M2, M3, M5).
5. Open tall rows on the hero shot and put the 6.5 m outline at every stop (M4).

Queries I could not run (no Bash): `npm run art:find -- "uplink crown dish lattice"`, `npm run art:find -- "junction station glass hall"`, `npm run lore:ask -- "who owns the power plant"` (to confirm "megacorp-owned, kr0" has a lore id).
