# Mech map and camera best practice (2026-11-21)

kr0 pasted "Cyberpunk Mech 3D Environment & Traversal Guide (Unity)" and asked to keep it as best practice for maps and cameras in mech games. The source is kept word for word at the end. This note compares it with what Hardlight actually ships and says what to take, what we already do, and what to leave. **Read it before any map, district, kit or camera work.** It is reference, not rules: nothing here changes the GDD, and the adoption candidates in section 3 wait for kr0 (`design/proposals.md`).

## Summary

The guide is written for a free-orbit third-person walker game with Unity physics, Cinemachine and long traversal (jump, dash, hover glide) across an open city. Hardlight is a 6.5 m mech in a twin-stick combat game: a deterministic voxel sim shared in co-op, our own chase camera sitting farther back and higher than the guide's, short combat dashes, and a web build with a 90 draw call budget. So the **scale and street numbers carry over almost as written** (and we already meet most of them), the **camera numbers do not** (ours are deliberately looser and higher), and **physics-prop advice must stay view-only** so co-op never desyncs.

Worth adopting, in order: (1) a near-lens fade for view-only hanging clutter, (2) the three-band facade and human-scale anchor props as kit checks, (3) chamfered corners at fight-street crossings, (4) a step-up skyline as a roof-route check, (5) ledge forgiveness only after the roof-camping fix. The guide's tier for us is the **Tactical Walker** (5 to 8 m).

## 1. Where we stand against the guide

Our numbers are from `HlTune.cs`, `HlRoster.cs`, `ChaseCamera.cs`, `design/city-planning.md` and `design/prototypes/hardlight-tdd.md` on main, 2026-11-21. Speeds and heights are computed from the tune, not measured in play.

| Topic | Guide (Tactical Walker) | Hardlight today | Verdict |
| --- | --- | --- | --- |
| Units | 1 Unity unit = 1 m, 1:1 with Blender | 1 m voxels, metres everywhere; the Blender-scripted Foundry kit pieces are built in metres | Match |
| Mech height | 5 to 8 m | Breaker 6.5 m (`MechHeight` = 10 x 0.65); concept art 8 m | Match |
| Collider radius | 2.0 to 3.0 m | Mech 1.56 m (`MechRadius`); walker 2.6, Bulwark 2.7, Juggernaut 3.7 (16 m tall), Elite walker 3.4 | Ours is slimmer; deliberate (claustrophobia fix C1, kr0 2026-11-02). Keep |
| Min street width | 12 to 18 m; 2.5 to 3x mech width | Fight streets 20 m, Foundry streets 24 and 32 m, arterial 40, local 24, Showcase lanes 16 m each way, two mechs abreast 16 m | Match, wider |
| Overhead clearance | 11 to 14 m | 12 m over every street and alley (`NavClear` 11 for the nav) | Match |
| Modular wall grid | 4 x 4 m panels | 8 m plan grid; Foundry kit 4 m bays, 3 m housing floors on a 4 m base | Match |
| Micro-alleys | 3 to 5 m, blocked to the mech | Slum alleys 8 m, walkable by the mech (and headroom kept above 12 m) | Deviates on purpose: our alleys are flanking routes. A 3 to 5 m closed alley could still be set dressing |
| Arteries | 25 to 40 m+ | Arterial 40, highway 32, avenue canyon floor 120 m | Match |
| Human-scale anchor props | Never scale cars, containers, doors, lamps | Street props and the Foundry kit keep true sizes (containers in 6 to 12 m stacks, 6 m lamps, 3 m floors); no written rule says so | Adopt as a written kit check (3.2) |
| Facade bands | 0-4 m human, 4-12 m sign band, 15 m+ mass | Housing 4 m base with shopfronts, floors above, parapet; slum cables, laundry and signs only above 12 m | Partly. Note the guide's 4-12 m sign band means signs **on the wall**; anything **hanging over the street** keeps our 12 m rule |
| Chamfered corners | Bevel corners at turns | Convoy route corners filleted R 24; building corners square | Candidate (3.3) |
| Camera boom | 10 to 14 m | Chase 21 m back, 9.5 m pivot, 4.2 m right shoulder; Far chase 27 m; Shoulder 12.6 m; Top-down 34 m at 40 to 68 degrees | Deviates on purpose: a higher, farther lens reads crowds and the Netsight fight. Do not adopt the guide's boom |
| Pivot height | 5.5 to 7.5 m | 9.5 m open sky, 7.5 m under a deck | Ours higher on purpose |
| Camera ceiling | Skybridges at 12 to 14 m so the lens does not snap | A ceiling within 12 m over the mech's head drops the pivot to 7.5 m, the boom to 17 m and widens FOV 58 to 70; highway deck at 24 m, El at 40 m | Match, by a different method |
| IgnoreCamera layer | Hanging clutter off the camera mask, dither near the lens | The lens rays only see the voxel district and big-enemy cylinders, so view-only kit, signs and cables never push the lens. Blockers between lens and mech stipple out (`HlLook`) | Match for collision. A near-lens fade is missing (3.1) |
| Over-the-shoulder | Mech frames a third, reticle clear | 4.2 m right shoulder, shrinks against a side wall | Match |
| Damping | Cinemachine, X/Z 0.3-0.5, Y 0.6-0.8 | Own `ChaseCamera` (no Cinemachine): lens pulls in at 70 m/s, eases out at 25 m/s, FOV at 20 deg/s | Match in spirit. Do not add Cinemachine: our camera has tests, Netsight blend and co-op lens rules, and the package costs web download |
| Collider pull-in / return | 0.2 s in, 0.8 s out | Fast in, slower out (above); a 15 m jump snaps the lens state | Match |
| Upward pitch | Clamp low pitch, lift pivot | Pitch -35 to +55; -35 to +30 under a deck | Match |
| Dynamic FOV on dash | 65 to 78 deg, boom 12 to 15 m with speed | FOV punch springs from feel events (`HlCameraFx`); no speed-driven FOV or boom | Optional; dash is 0.4 s, a punch fits it better than a speed lerp |
| Gravity | -18 to -22 | 30 (jet 6 while burning) | Punchier on purpose; keep |
| Jump apex | 10 to 14 m | Jump-jet: about 15 m apex (20 m/s for 0.6 s, then gravity 30) | Match |
| Dash | 18 to 25 m | 8.8 m (22 m/s for 0.4 s), one air dash per airtime | Deviates on purpose: a combat dodge, not traversal. Do not size street gaps to the guide's dash |
| Hover glide | 40 to 60 m | None | Not our game; skip. Roof hops are sized to gaps of 6 m or less and climbs of 4 m per cell (Foundry F6) |
| Ledge forgiveness | Auto-vault if 1 to 1.5 m short | None | Candidate after the roof-camping fix (3.5) |
| Crushable clutter | Bollards, bins, stalls on a crushable layer | Box street props are on a trample list and go under the mech's foot (`Trample_APropGoesUnderTheMechsFoot`); hulks are background | Match |
| Landing and downwash | Dust, decals, shake, prop impulses | Landing dust ring and shake scale with fall speed; jet burst; boss and deck landings ring dust | Mostly match. Jet downwash on nearby clutter is a cheap juicer add if wanted |
| Landmarks (weenies) | Silhouettes above the roofline | Uplinks are lit towers on the skyline; Foundry chimneys 60 m, cooling towers 160 m, kit landmarks ASSET-085 | Match |
| Step-up skyline | 8-12 m, 20-35 m, 80 m+ | Foundry: street 0-8, galleries 14, hall roofs 24+, chimneys 60, cap 96 | Partly; roofs are combat perches more than a climb (3.4) |
| Rooftop landing pads | Clutter at edges, flat centres | Not written | Fold into 3.4 |
| Elevated expressways | 12 to 15 m | Highway at 24, El at 40, transit deck | Ours higher (traffic underneath, 12 m headroom). Keep |
| Streaming, floating origin | Over 2 x 2 km | Districts 600 x 480 m; Metro Lab plots up to 6 km but are viewers | Not needed for Hardlight |

## 2. Where the guide conflicts with our design

- **Unity physics on props.** The guide pushes props with Rigidbody impulses. In Hardlight the voxel sim is the only truth and must hash the same on every co-op machine. Anything that moves a prop and matters (cover, blocking, damage) stays in `Sim/`; a physics impulse is allowed only on view-only debris that nothing reads.
- **Camera numbers.** The boom, pivot and FOV tables assume a close orbit camera. Our Chase is farther and higher so a pilot sees the swarm, the Warden's rings and teammates; Top-down is a supported view. Size spaces for our lens, not the guide's.
- **Traversal-first metrics.** Dash 18 to 25 m and hover 40 to 60 m would make every gap and roof reachable and wreck sniper perches, the roof-camping balance and Convoy ambush pockets. Our dash is a dodge.
- **Mech-blocking micro-alleys.** Our slum alleys are 8 m and walkable by design (flanks, ambushes). A closed 3 to 5 m alley is fine as dressing, not as the alley rule.
- **Ledge forgiveness vs roof camping.** An auto-vault makes roofs easier to reach while the roof-camping fix is still open (EX-1, reviewer F9). It needs kr0 and the exploit-hunter first.
- **Web budget.** Hanging clutter, neon signs and downwash VFX all cost draw calls and overdraw; the web build holds 90 draw calls (kit share 120 row) and a 96 m LOD1 ring. Every add from this guide is desktop-first or merged into existing kit materials.
- **No revive, co-op, extraction.** Nothing in the guide touches them.

## 3. Adoption candidates (kr0 2026-12-09: 1, 2, 4 and 5 adopted, 3 skipped)

Built 2026-12-09: 1 is `HlLook.NearFade`; 2 and 4 are checks M1 to M6 in [design/city-planning.md](../design/city-planning.md) section 15; 5 is the ledge vault ([GDD-D284](../decisions/gdd-decisions.md), protocol 151), capped at the jet's own apex so roof camping is unchanged.

1. **Near-lens fade for view-only clutter.** Hanging signs, cables, banners and kit glow pieces dither out when they come within about 3 m of the lens, using the stipple the blocker fade already has. View-only, no `Sim/`; a tech-artist or juicer quick fix. Matters most for the first district expansion's sign and cable dressing.
2. **Kit scale checks.** Human-scale anchors (cars, containers 2.4 x 2.6 m, doors 2.1 m, 6 m lamps) are never scaled; facades read in three bands: a 0 to 4 m human floor, a 4 to 12 m wall sign band that frames the mech's torso, mass above. Hanging-over-street clutter stays above 12 m. A city-planner row in section 13.
3. **Chamfered fight-street corners.** Bevel or set back building corners where fight streets cross (about one 4 m bay), so a turning mech and the chase lens do not snag on a square corner. Generator change; full crew if it moves voxels (golden re-cut).
4. **Step-up skyline and clean roofs.** Where a district has a roof route, step its heights in reachable tiers (a jet apex is about 15 m) and keep roof clutter at the edges so the middle is a clean landing. Must be checked against perches and roof camping.
5. **Ledge forgiveness.** If a jet comes up 1 to 1.5 m short of a roof lip, a short thruster-vault instead of a bonk. Sim change (co-op risk) and roof-camping risk: only after the camping fix, with an exploit-hunter pass.

## 4. Source text (verbatim, as kr0 pasted it)

```
Cyberpunk Mech 3D Environment & Traversal Guide (Unity)


1. Core Scale & Grid Ratios (1 Unity Unit = 1 Meter)

Keep a strict 1:1 meter ratio between Blender and Unity so physics, lighting, and modular kits snap cleanly.

Mech Tier	Mech Height	Collider Radius	Min. Street Width	Overhead Clearance	Modular Wall Grid
Exoskeleton	2.2m – 3m	0.8m – 1.2m	4m – 6m (Alleys)	3.5m – 4m	2m × 4m panels
Tactical Walker	5m – 8m	2.0m – 3.0m	12m – 18m (2–4 Lanes)	11m – 14m	4m × 4m panels
Siege Titan	15m – 25m+	4.5m – 7.0m	25m – 40m+ (Avenues)	24m – 30m	8m × 8m blocks

• Human-Scale Anchor Props: Never scale up cars, vending machines, shipping containers (2.4m × 2.6m), doorways (2.1m), or streetlamps. Familiar human-sized props act as visual rulers so the mech feels massive.
• Facade Layering: Break building facades into three vertical bands: a detailed human-scale ground floor (0–4m), an industrial/neon sign band (4–12m) framing the mech's torso, and towering brutalist upper structures (15m+).
• Chamfered Corners & Turn Radiuses: Angle building corners or widen sidewalk setbacks at intersections so mech limbs don't clip during sharp pivots.

2. Third-Person Camera & Clearance Metrics


Mech Tier	Mech Height	Camera Boom Distance	Camera Pivot Height	Safe Overhead Clearance
Exoskeleton	2.5m – 3m	3.5m – 5m	2.2m – 2.8m	4.5m – 5m
Tactical Walker	6m – 8m	10m – 14m	5.5m – 7.5m	11m – 14m
Siege Titan	15m – 20m	22m – 35m	14m – 18m	24m – 30m

• Invisible Camera Ceiling: Push solid overhead skybridges up to 12m–14m (for a 6–8m walker) so a high-floating third-person camera doesn't violently snap forward when passing underneath.
• Exclude Hanging Clutter from Camera Collision: Place overhead cables, neon signs, and holographic banners on an IgnoreCamera layer. Exclude that layer from the camera collider mask and use a shader dither fade when props get close to the lens.
• Over-the-Shoulder Offset: Offset the camera slightly to the right or left so the mech's torso frames one third of the viewport while keeping the center reticle unobstructed.
• Street Canyon Width: Keep playable streets at least 2.5× to 3× the mech's width so the camera boom doesn't hit walls when orbiting laterally.

3. Open-City District & Verticality Design

• Tiered Street Hierarchy:
	• Primary Arteries (25m–40m+ wide): 4–6 lane highways and megacorporate plazas for high-speed booster dashes and wide-angle framing.
	• Mid-Tier Commercial Streets (14m–18m wide): Dense neon canyons with staggered setbacks that feel tight yet allow clean camera orbiting.
	• Restricted Micro-Alleys (3m–5m wide): Human-scale alleys physically blocked off to the mech to reinforce scale (or invite on-foot/drone exploration).
• Step-Up Skyline: Group buildings into stepped height tiers—warehouses (8m–12m), mid-rises (20m–35m), and corporate spires (80m+)—so players have natural stepping stones for vertical climbing.
• Clean Rooftop Landing Pads: Cluster HVAC units, antennas, and vents near rooftop edges or central elevator shafts, leaving flat central areas for clean landings and smooth camera movement.
• Elevated Expressways (12m–15m high): Layered highway overpasses create iconic cyberpunk silhouettes and offer dual-level road traversal.
• Elevated Landmarks (Weenies): Place giant silhouettes (megacorp pyramids, orbital tethers, massive holograms) well above the mid-rise roofline to guide exploration naturally.

4. Traversal Physics & Level Metrics (Jump, Dash, Hover)

Tuned for a 6m–8m Tactical Walker using punchy gravity (-18 to -22 m/s²):

Ability	Target Distance / Height	Level Design Rule
Standard Jump	10m – 14m vertical apex	Matches elevated expressways and low industrial roofs (1–3 stories) for clean vaulting without burning hover fuel.
Thruster Dash	18m – 25m horizontal burst	Crosses a standard 4-lane avenue or mid-tier rooftop gap in a single boost.
Hover Glide	40m – 60m horizontal span	Keep standard building-to-building street gaps around 16m–22m so rooftop-to-rooftop gliding feels forgiving.

• Ledge Forgiveness (Auto-Mantle): Add invisible trigger volumes or beveled ramps along rooftop lips and highway barriers. If a jump/hover comes up 1m–1.5m short, trigger an automatic thruster-vault instead of letting the mech bonk and fall.

5. Unity Implementation & Cinemachine Setup

• Cinemachine Damping for Weight: Set X/Z Position Damping to 0.3 – 0.5 and Y (Vertical) Damping slightly looser (0.6 – 0.8) so jumps and hovers convey heavy vertical momentum.
• Dynamic FOV & Boom Extension: Lerp Cinemachine FOV (65° base → 78° on dash) and Camera Distance (12m → 15m) based on Rigidbody.velocity.magnitude.
• Cinemachine Collider Smoothing: Set obstacle pull-in smoothing to 0.2s (fast wall protection) and pull-back return smoothing to 0.8s (smooth recovery).
• Upward Pitch Compensation: Clamp the lowest camera pitch or slide the camera pivot slightly upward along the mech's spine when looking straight up at skyscrapers so the camera doesn't clip into the ground.
• Interactive Micro-Clutter & Downwash:
	• Put bollards, trash cans, scooters, and street stalls on a crushable/pushable physics layer so the mech tramples them instead of snagging.
	• Cast downward rays/spheres during low hovers and hard landings to trigger dust/steam VFX, cracked-asphalt decals, camera micro-shakes, and outward physics impulses on nearby props.
• Large-World Streaming: If the city exceeds 2km × 2km, use Additive Scene Loading by district and a Floating Origin script to prevent floating-point vertex jitter at high dash speeds.
```
