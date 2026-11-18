# Jet Set Radio influence: options for Metr0niks

Nov 18, 2026 · @kr0 · Discussion paper, not a rule, except where kr0's picks below say so. Nothing here is in the [GDD](gdd.md) until kr0 picks it and a decision row lands in the [decision history](../decisions/gdd-decisions.md). Questions are on the Review Desk (`q-jsr-*`).

kr0 wants to evolve Metr0niks with Jet Set Radio (JSR) as an inspiration: the look and shader first, then which parts of its play could fit. JSR is already named in the GDD's audience line, and on 2026-11-04 kr0 asked for "a Jet Set Radio like shader look but with our ink aesthetic" ([research](../research/2026-11-04-ink-shader-approach.md), [tech-artist review](../feedback/synthetic/tech-artist/2026-11-04-ink-look-review.md), not built). We take ideas only: no JSR names, art, music, text or characters.

**What JSR and Metr0niks already share:** a youth crew against a militarised State and its megacorps, a city you reclaim, bold neon colour on flat shapes, and a soundtrack people come for. **What must not be lost:** the mech's weight (a 6.5 m scrap mech, not a skater), the heavy weapon's timing ring, the city as a weapon, scrap that only counts if you extract, two-pilot co-op with a deterministic sim, the small hand-sized district, Krew pink and cyan against State red on gunmetal, and Dz33, Dao and Spooky J as the voices.

## kr0's picks (2026-11-18, 09:00 UTC)

- **Crackdown: yes, always on.** "Always just in the background, regardless of wave or event." When wave 4 ends there is pressure to leave, because the meter is getting worse and brings more and harder mobs. Built in the thread "Build Crackdown pressure meter"; its rule gets a decision row there.
- **Look: yes** to flat two-band cel shading and thick mech outlines. Built in the thread "Add cel shading and mech outlines".
- Still open here: tagging (2), pirate radio (3), rail-riding (5), the tag editor (6).

**Code pointers for the builders** (read 2026-11-18 on main ccd9c7c, not changed here):

- *Wave pacing:* `unity/Assets/Hardlight/Sim/Raid.cs` (waves, stragglers at ~620 to 650, `dropIn` at ~834, the state hash at ~997, where `Trickle` hashes only when set, so a new enemy flag can keep old golden pins); `RaidExtract.cs` (`updateExtract` per phase; `approachTrickle` after the wave-4 clear, one drone per `ApproachEvery`, `ApproachCap`, never grows (GDD-D107); `chargeTrickle` and `dropTrickle` with `Wave5Room` (GDD-D120's cap of 6); `recallTrickle` lifts every `Trickle` enemy off at activation; spawn pickers `pickTrickle` (ahead on the Route), `pickOutside` (round the terminal), `pickNear` in `RaidEnemies.cs` (near the mechs)). Tunables in `Sim/HlTune.cs` (~170 to 187). Per-raid switches ride `RaidSpec` (`IsPlain`, `WireBytes`, `Hash`), as the Warden switch does. Events in `Sim/HlEvents.cs` (`HlEv`). Crackdown should be its own `partial class Raid` file, keep its own enemy flag (so `recallTrickle` does not take it), and count in integer ticks for co-op determinism.
- *Shader:* actors and world draw with `unity/Assets/Hardlight/Shaders/HlInkLit.shader`; the light bands are `_InkRamp` (x lit, y mid, z wobble) at ~312 to 323, a three-step band today (1, 0.5, 0), set from `Hardlight/Ink/Render/InkLook.cs`. Two-band cel means dropping the mid step on actors. Thick mech outlines: the jump-flood line already exists (`Shaders/HlInkJfa.shader` masks actors and enemies, `Ink/Render/InkJumpFloodPass.cs` runs the flood, the line is composited in `Shaders/HlInkOutline.shader` via `Ink/Render/InkOutlinePass.cs`), so the width and the actor-vs-world weight are tuning there. Renderer: `unity/Assets/Settings/PC_Renderer.asset`.

## Ranked options

### 1. Look: cel blocks inside the ink (recommended first)

- **Idea:** keep cream paper, wobbly ink and washes, and add JSR's discipline: two flat light bands (no gradients) on actors, bigger flat colour blocks on Krew mechs, an even thick silhouette line from a jump-flood outline (thin world lines, so mechs pop), and more saturation on Krew and neon only. Add **Krew graffiti decals** (tags, throw-ups, stencils) on walls, breaches and torn boards; **motion lines** and ink smears on dash, jet and the heavy hit; spray-paint grade stamps and sticker-style UI accents.
- **GDD change:** one or two lines in Art direction (cel bands, graffiti decals, motion lines); the detail lives in the [art bible](../art/bible.md) and `art/style/hardlight-ink.md`.
- **Effort:** small to medium; views and shaders only, never `Sim/`. The 2026-11-04 review's build order already fits: shader-only fixes, jump-flood actor outlines with crew colour blocks, then hatching.
- **Risks:** losing the hand-drawn ink (JSR is clean vector, we are brush); readability at night; GPU cost on kr0's machines (unmeasured). Mitigate with a look switch and same-camera before/after captures.

### 2. Tag over State propaganda (recommended second)

- **Idea:** the Krew's answer to the propaganda boards. Small tags spray in one press on the move (like JSR's small spots); big spots (a State monument, a megacorp ad tower, the Uplink node itself) use the **timing ring** we already have, so tagging is "hit on the beat" with a spray can. A tagged board flips from State red to the tagger's pink or cyan and stays for the raid. It builds on [GDD-D135](../decisions/gdd-decisions.md) (Dao pays for torn boards): tear it down, or tag over it for a little more, never both.
- **GDD change:** a Tagging subsection under The raid (or Economy beside D135), one control (a key or the heavy press on a board), the Uplink activation as an optional XL tag instead of hold E, the Torn record widened to Tagged.
- **Effort:** medium; reuses the ring, boards and pilot colours. Needs a sim rule (pay, caps), decals in views, co-op sync of who tagged what.
- **Risks:** a scrap farm (exploit-hunter: cap per raid, as D135 does); slowing the fight (keep small tags instant, big ones under 2 s); clutter. Co-op gains: each pilot's colour shows who owns the street.

### 3. Pirate radio: Krew comms as a broadcast

- **Idea:** the Krew runs a pirate station that cuts into the State's grid. A host (Dz33, or a new DJ the lore-writer proposes) reads the drop splash, calls the Uplink beats, reacts to big moments (SPAN DOWN, a Juggernaut kill, a wipe) and reads the raid receipt on air in the garage. Music stays a radio mix: our synthwave spine with breakbeat and street-pop cuts between tracks, and State propaganda jingles the radio jams.
- **GDD change:** Audio (music presented as a station; possibly widening synthwave to synthwave plus breakbeat), Crew comms (radio host lines), lore (the station's name and host as `LORE-Dn`).
- **Effort:** small to medium in code (the comms card and portraits being built already carry it); the cost is writing and music.
- **Risks:** chatter over warnings (keep the 3 s comms rule and duck under tells); copying JSR's DJ (our host must be our own person with our own voice).

### 4. Crackdown: an escalating State response

- **Idea:** JSR's police escalate from beat cops to SWAT, helicopters and tanks as you tag. Ours: a raid-scoped **Crackdown** meter (not "heat", which is the mech's meter) that rises with tags, torn boards and spans dropped, and steps the State's answer: more drones, then walkers, then snipers on roofs, then a gunship or the overpass Juggernaut. It is the "farm before you press E, but it scales" rule kr0 asked for on 2026-11-12, and it rewards bold play with more scrap and more danger.
- **GDD change:** Waves (counts partly set by Crackdown, not only the table), Levels, Feel (a Crackdown read on the HUD), maybe a new State unit.
- **Effort:** medium to large; touches wave tables, tuning, the deterministic sim and the exploit and game-feel gates.
- **Risks:** fights the fixed wave rhythm and the op's alert level; snowballs a weak pilot. Start as a modifier on the waves, not a replacement.

### 5. Momentum and rail-riding for mechs

- **Idea:** mag-clamp the mech's feet onto long lines (metroliner tracks, overpass guard rails, conveyor belts in the Foundry Belt) by dashing onto them: it rides at speed, keeps momentum, can shoot the light gun, and jumps off with a boost. A ride chain could feed Bandwidth or the combo.
- **GDD change:** Controls, the mech's Movement, The district (rideable lines in the generator), Legs parts (Strider legs ride faster).
- **Effort:** large; a new movement state in the sim, generator rules (the city-planner), camera, co-op prediction.
- **Risks:** an 8 m mech on a power line breaks the fiction and the scale; a small district has few long lines; a fast mech skips fights. Prototype it in a lab scene before any GDD change.

### 6. Custom Krew tag editor

- **Idea:** a small stencil editor in the garage (Spooky J's bench): a 2-colour 32 by 32 tag that goes on your mech's plates and on every spot you tag; your partner sees it in co-op.
- **GDD change:** Garage, Co-op (tags travel with the join), save code (or a separate tag code).
- **Effort:** medium; UI, a compact format, co-op sync. Only worth it after option 2.
- **Risks:** save code length; offensive tags shown to a partner (only friends in a room today, so low).

## Recommended next steps

1. **Look:** tech-artist builds the 2026-11-04 shader-only fixes plus cel bands and jump-flood actor outlines behind a look switch, with before/after captures at the same camera. Art-director drafts a Krew graffiti decal sheet and dash motion lines (Scenario or Gemini, inside the budget).
2. **Tagging:** architect writes a decision row for tag-over propaganda on top of [GDD-D135](../decisions/gdd-decisions.md) (instant small tags, ring for big spots, a cap), with exploit-hunter and game-feel in plan mode.
3. **Radio:** lore-writer proposes the station and its host in `lore/_proposed/`, plus 20 radio lines for the drop splash, Uplink beats and receipt, critic-checked.

Options 4 to 6 wait for kr0's answers on the desk.
