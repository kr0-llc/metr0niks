# State skins review: one red for everything (tech-artist, review mode, 2026-11-14)

Question (kr0): the government bots read mono-tone, mostly red. Read-only; no Unity run, no fresh captures. I read code and the existing captures in `art/hardlight/playtest/2026-11-14-state-skins/` (copies of 2026-11-13 frames: 01 boss and far walker at night, 02 Bulwark and walkers at wave 5, 03 boss close).

## Finding in one paragraph

The canon sheets are red plus gunmetal plus hazard stripes plus a red-glow eye, on cream paper. The game keeps only the red. `TripoKit.GradeGov` (`TripoKit.cs:243-254`) replaces the bake with one three-stop ramp (`3a0f1c / b8283c / c84a56`) and `_GradeKeepLo 0.78` (`GradeGov`, `TripoKit.cs:~238`) lets almost none of the bake's own hue through, so the bake's hazard yellow, cream plates and gunmetal are flattened into the ramp. The slate block exists only as the bake's blue-minus-red accent split (`HlInkLit.shader:179-183`). The yellow hazard colour `GovHazard` is declared (`TripoKit.cs:206`) and never drawn ("waits on a third block"). Every lamp, tell, flash and vent is also a state red. Result: all reds, one hue, one value family. Note the canon itself is red-dominant on the walker, drone, Bulwark, tick and Juggernaut; only the sniper is slate-dominant. A slate-dominant walker, drone and tick is a proposal, not canon (see section 2).

## 1. Per-unit table

Canon refs: `art/characters/<unit>/canon/*.jpg` and `art/levels/megacity/canon/security-base-v1.jpg` (red lamps, slate-blue base, red-brown plates).

| Unit | Canon sheet shows | Game now | Blocks in game | Set in |
| --- | --- | --- | --- | --- |
| Walker | red shell plates, gunmetal belly and joints, hazard on shins, red eye strip | red hull, near-black slate legs with red panels (cap 02: legs read black); no hazard, no cream | 2 per material (hull red/slate, legs slate/red), same red | `TripoKit.SetGovRamp` 243-254, `EnemyView.Tripo.cs:58-59` |
| Riot drone | red body, gunmetal rotor rings with yellow-black stripes, red eye | one material, red body plus slate accent; rotors read red or dark, no stripes | 2 (same ramp as walker) | `GradeGov` on `TripoPart.Drone`, `EnemyView.Tripo.cs:40` |
| Sniper | gunmetal legs, red torso and thigh plates, hazard shoulders, 3 red lenses | primitives and a baked skin: gunmetal `3a3d4d`, `GovRed e0263f`, deep `8e1830`, dark, hazard, ink, glow: closest to canon | 6-7 | `SniperView.cs:64-66`, `EnemyViewRoster.cs:45-47` |
| Bulwark | red armour, gunmetal joints, red shield with yellow-black bands, red core | walker Tripo body (red/slate ramp) plus primitive shield: red, deep, dark, hazard, glow slit | 5 (primitives), body 2 | `BulwarkView.cs:34-35` |
| Tick | red sphere, black-yellow belt, gunmetal belly and hex vent, red legs | Tripo bake straight, no `GradeGov` (canon note in code); bake carries its own colours; primitive fallback has hazard | bake (unchecked) | `TickView.cs:40,70-71` |
| Elite | not on a sheet; Elite is a walker, darker plates plus gold edge | one ramp `1f080f / 700f1c / eb8c4d` ramp, `620a12` plates in one block, gold `ffb02e` edge, core `fff0b0` | 1 ramp plus 2 trims | `EliteSkin.cs:13-24` |
| Juggernaut | red plates, gunmetal torso and limbs, hazard bands on limbs and shoulders, red chest core | boss look keeps the bake's colour (cap 03: red, navy, yellow stripes visible); richest of all; vents red, amber, white | bake plus 3 vents | `BossView.cs:118`, `Look` 165, `BossView.cs:68` |
| Rubble | not a unit | intentional grey, one block | 1 | `TripoKit.GradeRubble` 269-277 |

Not asserted by tests: the ramp dark ends (`3a0f1c`, Elite `1f080f`) fail `IsGovernmentRed` (`Feel/HlPalette.cs:63`, needs r > g + 0.3). `HardlightAmbienceLookTests.cs:31-32` checks mid and light only.

## 2. Proposed State palette: an issued family

One family, three jobs. Hue stays 350 to 10 degrees for every red (never pink; never within 25 degrees of crew `ff4f9a`).

| Slot | Hex (working) | Use |
| --- | --- | --- |
| Role red, mid / light / dark | `b8283c / c84a56 / 3a0f1c` (existing ramp) | the unit-role colour; variants per unit below |
| Gunmetal, mid / light / dark | `3a3d4d / 5c6074 / 22232e` | chassis, joints, legs, rotor rings (cool, low chroma; sits apart from crew slate `4a5468`) |
| Bone stencil | `e8dcc4` | number plates, unit stencils, shield slit surround; the paper cream, canon stencils in the base sheets |
| Hazard | `ffc21a` on ink `15121c` | diagonal bands; matte, never glowing (so it cannot be mistaken for Elite gold `ffb02e`, which is a thin edge) |
| Lamp (idle, scanning) | `ff9a2a` sodium amber, glow | passive sensors, cheek vents, idle lens |
| Lamp (hunting, tell) | `ff2a3c` (`GovGlow`), unchanged | any hostile lock, tell ring, ram lane, Bulwark fan, drone lead markers, sniper ring and beam |

Why amber and not cyan: cyan and pink are the crew's and the megacorps' (`art/style/hardlight-ink.md` palette; neon is the only saturated light at night). A cold white lens would read as a street lamp. Sodium amber is off the pink/cyan axis, already in the game (boss vents `BossView.cs:68`, core `ff6a3a`), and gives a free state read: amber while idle, red once it hunts. Canon eyes are red, so this is a departure to confirm with the art director; the red tells stay untouched either way.

Per unit (dominant / accent / trim / lamp):

| Unit | Dominant | Accent | Trim | Lamp | Reads red-dominant? |
| --- | --- | --- | --- | --- | --- |
| Walker | gunmetal legs and belly | red hull plates (brick `a63a34`) | bone number, hazard on shins | amber idle, red hunt | mixed, 50/50 |
| Riot drone | gunmetal frame and rotors | red face plate (signal `d4303a`) | hazard on rotor rings | amber to red eye | slate-lean |
| Sniper | gunmetal (as canon) | oxblood `8e1830` torso, thighs | hazard shoulders | red lenses (always, the tell) | slate-dominant |
| Tick | red sphere (crimson `b8283c`) | gunmetal belly and legs tips | hazard belt | red eye | red-dominant (canon ball) |
| Bulwark | red shield and armour | gunmetal joints | hazard bands, bone slit | red slit | red-dominant |
| Elite | oxblood `620a12` plates | gunmetal joints | gold edge (existing) | white-gold core | red-dominant |
| Juggernaut | red plates | gunmetal torso and limbs | hazard limb bands | red chest core | red-dominant |

Read: "State" from gunmetal plus hazard plus red together; "which unit" from silhouette plus the role red and its proportion. Size is the other cue (drone small and flying, walker 6.5 m). Canon cross-check: this makes walker, drone slate-leaning against canon (red hull). Variant B in the art request keeps canon proportions so kr0 can mark which he prefers.

## 3. How to implement

Order by look bought per cost:

1. Stop the flattening (no shader change, EnemyView.Tripo.cs and TripoKit.cs only): raise `_GradeKeep` and lower `_GradeKeepLo` per unit so the bake's yellow and slate survive; set per-unit role red in `SetGovRamp` via a `StatePalette` table. Cost 0 ms. Risk: baked pinks creep back; keep the walker's 0.08/0.05.
2. Third colour block in `HlInkLit.shader` (kr0 allowed shader edits). Edit points: properties after line 33 (`_GradeTrimAt` Vector: x,y thresholds on yellowness, z on; `_GradeHazLight` / `_GradeHazDark` Colors; `_GradeBone` Color); the matching fields on `CBUFFER` lines 62-63 (so the SRP Batcher holds); in the fragment inside `if (_GradeSplitAt.z > 0.5)` after line 183: `float yel = smoothstep(_GradeTrimAt.x,_GradeTrimAt.y,min(tex.r,tex.g)-tex.b)*_GradeTrimAt.z; gm = lerp(gm, lerp(_GradeHazDark.rgb,_GradeHazLight.rgb,gq), yel);` and a bone mask on bright neutral (`smoothstep(.62,.8,min(tex.r,min(tex.g,tex.b)))`, zero when the property is off). Cost: about 12 ALU per graded pixel, one uniform branch, zero new keywords or variants, no new pass; GPU ms unmeasured (needs kr0's PC), expected under 0.05 ms at 1080p with a screen of actors. It only works if the Tripo bakes carry yellow and cream; I did not open the GLB textures, so check first with a texture dump.
3. Fallback if the bake lacks them: object-space hazard bands, no art needed. Add `float3 os : TEXCOORD4` to Varyings (line 99, set in `vert` 107-111) and a `_HazBand` Vector (axis, start, end, stripe frequency): drone rotors by radial distance, tick belt by equator y, Bulwark and Juggernaut limbs by y ranges per mesh (the Juggernaut meshes are already separate parts). Same cost class, one more interpolator.
4. Sensor repaint: the existing `_SkinTag` / `_SkinLight` repaint keyed on the bake's lens colour (`HlInkLit.shader:160-166`) can paint the lens State amber for free; the amber to red swap on hunt is a property-block tint in the view (EnemyView, Hardlight lead's file: change request, not edit).
5. Toggle: `LookProfile.StateSkin` stays; add `StateFleet` (or an int level) so kr0 can A/B old red, one red, family. `RegradeGov` already re-applies live.

Not recommended: per-part materials for the drone (needs a mesh split, an art spend) or an ID atlas (new Tripo run, 240 CU each).

Tests that must hold (`HardlightStateSkinTests`, EditMode, relaxed from "red at 40 m"): each unit has a red block that passes `IsGovernmentRed`; its dominant block hue is the role colour (350 to 10 degrees); no block, lamp or trim passes `IsCrewNeon` (`InkLookTests.cs:61`), so no crew pink or cyan; role red and gunmetal mids differ by at least 0.08 grayscale (two tone bands); hazard and amber lamps are not red; tells (`Laser`, `LineColour`, `GovGlow`) unchanged; old look (`StateSkin` off) leaves one block; rubble stays grey; `RegradeGov` keeps Elite Elite. Keep the existing ramp assertions.

## 4. Open questions for kr0

- Is amber idle then red hunting acceptable, given canon eyes are red? (View only; can be dropped.)
- Are slate-leaning walker, drone and tick acceptable against canon red-dominant sheets? The art study (variants A canon-ratio, B role reds, C slate fleet) answers it.
- Texture dump of the walker, drone and tick bakes needs the Editor on kr0's PC.

Sim hash: `git diff -- unity/Assets/Hardlight/Sim unity/Assets/Metr0niks/Sim | sha1sum` = `da39a3ee5e6b4b0d3255bfef95601890afd80709` (empty diff) before and after. No code edited.
