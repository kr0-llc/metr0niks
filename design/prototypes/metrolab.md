# Metro Lab prototype spec

Archived to `unity/Archive/MetroLab/` on 2026-12-02 (outside Assets, not imported, kept in git). The `METR0NIKS_LABS` switch, the legacy define script and the Metro Lab layering check (removed 2026-12-02) are gone; the text below is the history of the build.

Updated Nov 7, 2026 · architect, for kr0 · A lab, not a build of the GDD's rules: no combat, no Netsight, nothing played. It loads and shows whole levels (kr0, 2026-11-07): Hardlight's real level, the FrameMech sandbox and the procedural city from the start, Showcase Street later. City rules are in `design/city-planning.md` (all proposed); this file holds what is specific to the build. Technical design: `design/prototypes/metrolab-tdd.md`. Handoff: `research/2026-11-07-metro-lab-handoff.md`. Plans: `BOARD.md`, "Metro Lab: plans".

**Status.** The code lives in `unity/Archive/MetroLab/` and is gated behind `METR0NIKS_LABS` since 2026-11-16 (TDD-D34; run the labs define switch (removed) before opening the scene, `labs off` after; it compiled by default before) (Slice 1, 2026-11-07, TDD-D32 accepted; verified Done 2026-11-07: scene starts, 0 console errors, capture `art/metro-lab/slice1-verify.png`). **Slice 2 built (2026-11-07, TDD-D33 Accepted):** the picker, Hardlight's level (default), the FrameMech sandbox and the procedural city, captures `art/metro-lab/slice2-hardlight.png`, `slice2-sandbox.png`, `slice2-city.png`; reviewed (round 2, no must-fix) and verified Done 2026-11-07 with real key presses: swaps 0.08 to 0.23 s into the sandbox or city, 2.7 to 2.8 s into Hardlight's level (one frame), 0 console errors, captures `art/metro-lab/slice2-verify-*.png`. **Picker polish verified Done 2026-11-07:** M drops the pink 6.5 m marker where you point (15 to 60 m, else 40 m ahead), it stays while you fly, re-drops on each level after a swap, Shift+M hides it through swaps; the loading card is on screen before Hardlight's build; captures `art/metro-lab/polish-verify-*.png`. Open for kr0: Hardlight's F1, F8, F9, F11 still act inside its level with no on-screen word (HUD hidden); its ambience is muted; its district has no seed key (a Hardlight change). Everything marked *(Slice 3)* or *(Slice 4)* is planned, not built. Known gap: its runtime DLLs ship in Hardlight builds like the other prototypes (TDD section 11). **Slice 3, commits 1 and 2 built and verified Done (2026-11-07; review round 2 no must-fix; swap into the street 0.09 to 0.11 s, 476 to 574 fps at 1080p in the Editor, captures `art/metro-lab/showcase-verify-*.png`; the kit layer and the cuts wait for the art-director):** Showcase Street is the fourth level in the picker, Stage 1's 20 rows laid by hand, with the walk, stops, labels and colour roles; captures `art/metro-lab/showcase-eye-bazaar.png`, `showcase-eye-chopshop.png`, `showcase-eye-hospital.png`, `showcase-hero-crown.png`, `showcase-overview.png`, `showcase-walk.png`.

## What it is

| Item | Fact |
| --- | --- |
| Scene | `unity/Archive/MetroLab/Scenes/MetroLab.unity`. Editor only, never in Build Settings |
| Stack | Unity 6000.6.5f1, URP 17.6, Input System; IMGUI panels |
| Look | Each level brings its own: Hardlight's ink for its level, plain URP Lit for the sandbox, and for the city Metro Lab's own ink stack (`MetroLab/InkLit`, `MetroLab/InkOutline`, script-enqueued outline, haze and paper). No shared renderer asset is edited |
| Unit | The **6.5 m mech**, matching Hardlight (kr0, 2026-11-07). A blockout proxy stands in; it is not drivable (the marker is 6.5 m since Slice 2). The procedural city keeps its street and network numbers sized for the 8 m mech (`design/city-planning.md` sections 1, 7): a space that fits 8 m fits 6.5 m. Showcase Street and the district spike are sized for 6.5 m (sections 8, 9) |
| Who plays it | kr0 and the crew, in the Editor |

## Scale and generated sizes (procedural city)

| Item | Value |
| --- | --- |
| Plan cell | 8 m; macro walk 10 m headroom, at most 4 m climb per cell |
| Voxels | 2 m (`vm 2`) in 64 m chunks |
| Streaming | Load within 320 m of the camera, unload past 384 m; at most 2 uploads a frame |
| Skyline | Plain boxes, merged per 512 m tile far away, per chunk within 1100 m |
| Map size | Length 1280 to 6144 m, width 1280 to 3072 m, in 256 m steps; Default 2560 x 2560, Legacy preset 1536 x 1536 |
| Height cap | 416 m for lots; a plan can raise the chunk height (`MetroPlan.YMax`): Showcase Street's is 640 m, for the 600 m Uplink Crown |

## Levels

A picker of whole levels (Slice 2, built). P opens the list (click, or Up, Down, Enter). Every level gets the same fly camera, the 6.5 m mech marker (M) and overlays. Nothing is played: no raid runs, no enemies, no driving.

| Level | What loads | Seed | F3 | Look |
| --- | --- | --- | --- | --- |
| Hardlight's level (default, loads on Play) | The real district: Hardlight's own generator, views, dressing and ink, through a real `HlRunner` held still, with no title or HUD. Hardlight itself does not change. The Breaker stands at the insertion. The district is Hardlight's one fixed layout (seed 4; `HlRunner.Restart` always builds it), so there is no seed key | none | Overlays (bounds, labelled marks) | Hardlight's |
| FrameMech sandbox | The test range of `FrameMechPrototype`: floor, blocks, ramp, 8 crates, sun. No mech or guns, so it loads without the FRAME pack | none | Overlays | URP Lit, as in that scene |
| Procedural city | The generator, kept and maintained: the whole map from a seed, with F3 knobs and presets below, and overlays for networks, zones, labels and the graph | `[` `]`, R | All knobs and presets | Metro Lab's ink |
| Showcase Street *(Slice 3)* | Hand-laid Stage 1, see below; last in the picker | none (`[` `]` step stops) | Row list and labels | Metro Lab's ink |

City settings and seed survive a swap to another level and back.

**Showcase Street (*Slice 3*).** `design/city-planning.md` section 8: one straight street, a walk through society from the Chop Shop to the Ministry, each row of section 4 standing once at true scale. Stage 1 is x 400 to 1904, with the El and the Cross line; stage 2 adds the interchange, depot, avenue, plaza, State Crown and Ministry.

- **Getting to an item:** walk it (V), step stop to stop (`[` `]`), or pick from the jump list (J). A low row's eye shot is 48 m out at 16 m up (1); a row over 96 m tall is framed from the near lane 1.2 x its height back down the street (at most 400 m), aimed at mid-height, so the whole building reads before its label does; its hero shot pulls back until the top fits (2; the Crown's comes in to .45 x its height); 3 is the overview, 4 and 5 the two ends of the street.
- **Walk:** eye at 5.8 m (the 6.5 m marker's head), 8 m/s, held to the macro walk (no walking through lots). Stage 1 is about 3 minutes end to end.
- **Before the kit cuts:** every row ships as voxels, plinth objects and six code-built roof meshes; wall cards (signs, posters, ads, trim) appear when ASSET-042's cuts land.
- **Corporate accent:** one palette entry, `MetroInk.CorpAccent`, proposed Magenta `#e23dd0`, which kr0 has not answered; the answer is a one-line change.
- **Label:** set in engine. Row number, name, spec id, status; a proposed name says proposed; a row with no canon art says so. L toggles labels: those within 200 m (fading from 100 m) and the current stop, none behind a solid. The jump list is as wide as its longest row.
- **Fixed placement:** the street's coordinates, from the axis in metres, are the manifest's. The Showcase is one fixed plan with its own golden hash.
- **Built (Slice 3, commits 1 and 2, and the fix pass):** the 20 Stage 1 rows, the El from the terminal to the Junction station, the Cross line with a tunnel portal at each plot edge (no run-out here), a low-detail backdrop of blocks to 64 m short of each edge, the Junction's stair, 8 x 8 x 2 m plinths with their objects, lamps, plain walls closing the street at x 384 to 400 and 1904 to 1920, a 6.5 m line-mech outline at every stop. 20 stops, one a row. Shots 1 to 5, `[` `]` stops (they wrap), J list, L labels, V walk (faces down the street).
- **Colour roles apply to Showcase Street only.** The fixes (Ochre corporate lights, WinWarm data strip, all-red searchlights, `CorpAccent` magenta, crew tags on slum and market lots only) sit in the shared builders behind the plan's `Gallery` flag, so the city keeps its colours and its Default goldens stand. Applying them to the city moves four Default goldens (the plan hashes of seeds 1, 4 and 42 and the junction-station chunk); that needs kr0's word and a re-record.
- **Not built:** the facade wall's trim and every sign picture (kit, commit 3). No run-out on the Showcase (its overview sees both plot edges; `city-planning.md` section 2); the run-out is reviewed on the procedural city.
- **V** always stands you at the current stop's spot in the lane, not where the camera is; `[` `]` while on foot move you to the next stop's spot. The Showcase keys are ignored while the picker is open.
- **Also not built:** the Stacks open-lot set (N 1072 to 1136: parking, a 10 x 3 x 5 m car) and the run-out's 256 m past the plot edge.
- **Known gap:** `MetroLab/InkLit` paints about 3.5 percent of lit windows pink and some cyan in the shader (line 108), so brand pink appears on non-slum lots; the box-level colour test cannot see it. It is a shader file the plan gave to the tech-artist.
- **Placement fact not in the planning doc:** the security base's surveillance spire stands at z -168 or further south, so that the HQ and Crown across the street are outside its 192 m clearance. The Showcase's overlap check runs per layer (ground, deck), because the terminal and junction hall stand over other rows on purpose.

**Slum district spike (*Slice 4*).** `design/city-planning.md` section 9, a 1024 x 1024 m plot on seed 4 in the procedural city level, built districts-first beside the old method for side-by-side captures. It decides whether the generator migrates; it does not replace it.

## Hybrid geometry minimum (*Slice 3*)

Voxels keep the massing. The trim, signs and boards come from the canon sheets as a small layer on top; shape-grammar facades wait for the spike's verdict.

| Layer | What | Source |
| --- | --- | --- |
| Cards | Flat alpha-cut pictures on walls: shutters, balconies, fire escapes, cornices, grilles, signs, posters, ads, tags, mural | ASSET-029, 030, 031, 032 cut to an atlas |
| Roof meshes | Six code-built instanced shapes: tank, dish, antenna, AC box, vent, pipe run. The sheets draw them from one side, so a flat card fails from the street | ASSET-031 as the guide; no model file |
| Plinth objects | `Box`es through the existing voxel path | Section 8 table |

Model-drawn words are never cut (`lore/style.md`, Banned; `design/city-planning.md` section 4). Nearly every State poster, underbelly sign and ad has them, so signs are picture-only (kr0, 2026-11-07), and the kr0 sign is rebuilt in engine with its 0 in `#ff4f9a`. Shop signs keep their drawn colours (kr0): no tint at cut.

## Controls

| Input | Action |
| --- | --- |
| WASD, right-drag | Fly, look |
| Q, E | Down, up |
| Shift, wheel | Speed x4, change speed |
| 1 to 5 | Shots. City: overview, avenue, plaza, interchange, street. Hardlight: overview, avenue, plaza, insertion, extraction. Sandbox: overview, south eye level, west, east, top down |
| `[` `]`, R | Previous, next, random seed (city only; Hardlight's district and the sandbox are fixed) |
| M, Shift+M | M drops the 6.5 m mech marker where the screen centre meets the level's ground (a pink belt and a pink ground ring make it read among grey crates). It stays put while you fly; M again moves it. Shift+M hides it (Shift is also the fly camera's x4 speed, so a hide while flying fast speeds you up for that frame; harmless). A ground hit more than 60 m along the ray is not used: the marker lands on the ground 40 m ahead of the camera. Once dropped it stays on through level swaps and is re-dropped on each new level's ground. A loading card shows while a level builds (Hardlight's takes about 3 s). The status line under every level names its shots 1 to 5 |
| K | Skyline on and off (city) |
| F2 | Feedback: the shared card (screenshot, marks, note), sent as game `metrolab`. |
| F3 | The level's panel. City: knobs, presets, settings string (Copy, Paste), seed lock, overlays. Hardlight and sandbox: bounds and labels |
| Tab | Hide the stats panel |
| P | Level picker |
| F1, F8, F9, F11 | Hardlight's own keys, live in its level and not changed: F1 flips `TripoKit`, F8 writes the Reduced effects setting, F9 Autopilot (nothing moves while held), F11 flips the ink look v2 (stays on after Play). Open for kr0. The raid's ambience beds and cues are muted in the lab (there is no music: no `HlGame`) (also open) |
| J, L, V | Showcase: jump list, labels, walk *(Slice 3)* |
| `[` `]`, 1, 2 | Showcase: previous and next stop, eye shot, hero shot *(Slice 3)* |

## F3 knobs

Source of truth: `MetroSettings.cs`. All integers; flags are 0 or 1, weights 0 to 100. The settings string is `seed=4` plus every knob that differs from Default.

| Group | Knob | Range (step) | Default |
| --- | --- | --- | --- |
| City | Seed | any | 4 |
| City | Length, Width | 1280-6144, 1280-3072 (256) | 2560, 2560 |
| Areas | Avenue, Plaza, Interchange | flag | 1 |
| Areas | Districts | 0-4 | 4 |
| Zones | CoreR | 192-512 (32) | 384 |
| Zones | WCorp, WIndustry, WStacks, WUnder, WInfra | 0-100 | 50 |
| Zones | WCore, WMedical | hidden | 50 |
| Highways | Highways | flag | 1 |
| Highways | Legs | 2-4 | 4 |
| Highways | RampSpacing | 384-768 (64) | 448 |
| Streets | Arterial spacing min, max | 128-384 (8) | 256, 352 |
| Streets | Block size | 64-256 (8) | 192 |
| Streets | Street width | 24-64 (8) | 40 |
| Streets | Local street width | 16-40 (8) | 24 |
| Rail | Rail, Depot, Metro | flag | 1 |
| Rail | Freight | flag | 0 |
| Rail | CrossLines, MetroLines | 0-4 (0 = auto) | 0 |
| Rail | StationSpacing | 256-448 (32) | 320 |
| Rail | MetroSpacing | 256-384 (32) | 320 |
| Rail | Trams | 0-3 | 1 |
| Types | Types | flag | 1 |
| Types | TMinistry, TPolice, TSpire, THq, TData, TFactory, TPower, THospital, TMega, TMarket | 0-100 | 50 |
| Types | CampusScale | 50-150 (10) | 100 |
| Types | Bases | 50-200 (10) | 100 |
| Height | CoreCap | 160-416 (8) | 416 |
| Height | EdgeCap | 24-160 (8) | 64 |
| Height | Steep | flag | 0 |
| Density | TowerChance | 0-20 | 5 |
| Density | ParkChance | 0-15 | 4 |
| Density | Lot width min, max | 16-96 (8) | 48, 80 |
| Density | Alleys | flag | 1 |
| Density | Setback | 0-16 (8) | 8 |
| Density | Building gap | 0-32 (8) | 16 |
| Density | Open space | 0-30 | 12 |
| Density | Tower spacing | 0-256 (32) | 96 |
| Density | Mech-scale guards | flag | 1 |
| Look | SpireSpacing | 96-384 (32) | 128 |
| Look | Neon | 0-50 | 18 |
| Look | Tags | 0-100 | 50 |
| Slum | SlumShare | 0-40 | 16 |
| Slum | PatchMax | 2-6 | 6 |
| Slum | Trash | 0-12 | 6 |
| Slum | ShopKinds | 4-8 | 8 |

**Mech-scale guards (on):** arterials at least 24 m, locals 24 m, building gap 16 m; arterial spacing, lot width and block size have matching floors.

**Note:** Default's `SlumShare` is 16, while `design/city-planning.md` section 3 says 15 to 25 with a default of 20. The planning doc is proposed, so the code stays until the slum work settles it.

## Presets

| Preset | What differs from Default |
| --- | --- |
| Legacy | The old 1536 m city: no networks or types, narrow streets, guards off. Kept hash for hash until its retirement (TDD, section 9) |
| Default | 2560 x 2560 |
| District | 3584 x 2560, two interchanges |
| Manhattan | 6144 x 2560. A developer's size label, never a name in the game (`lore/style.md`) |
| Dense core | CoreR 512, more corporate and core weight, bigger edge cap, more neon, tighter arterials |
| Sprawl | 3072 x 3072, smaller core, more slum and Undercity, three tram loops, wider spacing |
| Industrial | Industry and infrastructure weights high, Freight line on, campuses at 150 percent |

## Level design: how Metro Lab relates to Hardlight

Handoff decision 4, settled by kr0 on 2026-11-07: "A only ... do not change how the hardlight level works ... metrolab loads the same level from hardlight". The flow is one way, Hardlight into Metro Lab, to show whole levels. Nothing is exported to Hardlight, `RaidGen` and the GDD's generated district stay as they are, and no baked level file or shared generator is planned. `design/city-planning.md` section 10's export list is not in any plan.

## Limits and open questions

- The CLI cannot press keys, so keys are exercised through scripted calls; a person has to feel the walk.
- Paused review items (2026-11-02): H1 built ends, H2 hard height caps and palettes, H3 a real slum, H4 base ring and spire, H5 colour roles, plus the interchange underside, the city edge, F3 preset clipping and warning UAC1001 (`MetroLabRunner.cs:26`). Slice 3 covers H1, H4 and H5 for what the Showcase shows; Slice 4 tests H3.
- Open for kr0: TDD-D33, Magenta, who leads the State.

## Tests

Assemblies, the move, determinism, tests and budgets: `design/prototypes/metrolab-tdd.md`.
