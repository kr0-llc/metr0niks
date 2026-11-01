# Reviewer: voxel art boards (2026-11-01)

**Verdict:** not ready for kr0 to compare yet. Scope is clean and the three styles really differ in the voxels, not only in post. But the "game camera" insets aren't the game's view, and on board A Tim-o reads as four-legged. 2 High, 7 Medium, 5 Low.

Reviewed cold against the "Voxel art boards" plan on `BOARD.md`, `art/characters/tim-o/canon/hero-v1.webp`, GDD Enemies and AI (lines 412 to 416), `design/concepts/01-hardlight-raid.md` (City, Enemies, Art direction) and the CLAUDE.md brand rule. I read all three PNGs at full size and in crops of the insets, hero and building rows. I changed no code or images.

## Scope (check 6): clean

`git status` shows only `unity/Assets/ArtBoards/`, `unity/Assets/Scenes/ArtBoards.unity` (+ metas), `art/voxel-boards/`, `BOARD.md` and `INDEX.md`. Nothing changed under `unity/Assets/Metr0niks/`, `Prototype.unity`, `ProjectSettings/` or `Packages/`. No `Assets/Temp` was left over from the captures. The INDEX row is present. Brand: "Metr0niks" has the pink `#ff4f9a` 0 on all three titles.

## Items, most serious first

### High

**H1. The insets aren't the game camera's view.** Where: `ArtBoardRunner.Inset` (`InsetYaw = 215`; enemies placed at yaw `face = 15`, Tim-o at yaw 30), the "Game camera: pitch 30, 72 px/m" captions, and README Known limits.
- The game camera is Euler (30, 315, 0) (`GameRunner.cs:38`). The insets turn it 100 degrees, and every subject is rotated to face the lens. Each enemy is shown from its best side under the board's lights.
- This matters most for the Bulwark. Its GDD behaviour is "slow to turn, so one mech holds its attention while the other flanks", and its open back is never shown.
- What to do:
  - Render the insets at yaw 315, with the key and rim turned by the same 100 degrees for inset cameras (or a per-inset light rig).
  - Pose enemies at a neutral facing, not toward the lens.
  - Add a second Bulwark seen from behind or the side.
  - If yaw 215 stays, change the caption to "game pitch and scale, yaw 215 (game: 315)".

**H2. Board A: Tim-o's arm weapons read as a second pair of legs.** Where: `BoardSubjects.TimOCoarse`, `Cells(b, 3, 3, 1, 2, 0, 1, GunDark)` (minigun) and `Cells(b, -3, -3, 1..2, ...)` (piston and spike).
- Both columns reach down to 0.2 to 0.6 m, level with the shins and beside them.
- In the hero panel and all five A insets he reads as a box on four legs. No barrel or spike tip shows, so the canon arm sides (minigun on the viewer's left, pile-bunker on the right) can't be read.
- What to do: end the forearms at row 3, give the minigun a barrel cell pointing forward (z = 2) at row 3, and make the spike a single tip cell forward or below the forearm at row 2, clear of the legs. Then check the silhouette in the inset.

### Medium

**M1. Board A's palette snap puts crew colours on the police.** Where: `StyleFx.Nearest` applied to `RiotShieldWalkerCoarse`, `PoliceWalkerCoarse`.
- The slab face `0x9FB2C8` snaps to Tim-o's sage `0x8DB59C` (weighted distance 315, against 840 for concrete). So the Bulwark wears two sage bands.
- `PoliceWhite` snaps to cream, Tim-o's joint colour.
- On a board whose whole read is crew colours against government colours, the shield looks friendly.
- What to do: set the coarse slab face to concrete or slate explicitly, or swap cream for a cool police white in `BoardStyle.Eight` and move cream into the eight some other way. Then check the A Bulwark inset.

**M2. Board B: Tim-o turns orange and the government enemies sink into the dark.** Where: style B in `BoardStyle.All[1]` (`LampColor 0xff8a2a`, `LampIntensity 9`, ACES, grime).
- Under the sodium lamps, salmon plus grime renders as the most orange thing on the board. Orange is the government's colour in the Hardlight direction.
- Meanwhile the navy enemies, the riot drone and the tick drones read only by their lamp pixels (the implementer flagged this too).
- What to do: add a cool fill on crew subjects, or lower the lamp on the hero and insets. Lift `AmbSky`, or make the police-white panels on government bodies big enough to survive the grime.

**M3. Board C replaces Tim-o's canon palette and loses his eye.** Where: `StyleFx.Apply` (`BodyDark`, `EdgeGlow`) and the eye parts in `TimO()` at 0.1 m.
- Salmon becomes dark matte and sage becomes cyan glow.
- His legs vanish into the background, so he reads as a floating cyan torso with feet.
- The single eye renders as a white 1 x 2 vertical bar, which reads as a slot, in the hero and every inset.
- What to do: keep salmon as the crew body tone (darken only government bodies), or glow the salmon trim. Build the eye at 0.1 m as a 2 x 2 dark lens with a glowing cream ring.
- kr0 should know that C, as built, recolours canon.

**M4. Rooftop sniper: the roof pad outweighs the shooter, and "tripod" contradicts the GDD.** Where: `RooftopSniper()`, `RooftopSniperCoarse()`, `Inset`.
- The 1.6 x 1.6 x 0.5 m concrete pad is part of the enemy and is its biggest shape. The shooter is a thin navy box, so in every inset it reads as a crate with a red line.
- The GDD sniper (line 414):
  - hops to a new roof perch every 6 to 9 s;
  - falls when the voxel under it is destroyed;
  - can be yanked off its perch by the mag-winch.
- A tripod emplacement on its own pad says "static turret", and the pad would not be map voxels.
- In the inset, Tim-o is cut in half at the left edge and the beam runs out of the bottom.
- What to do: drop the pad from the enemy, make the shooter a crouched legged unit with the long barrel and the tell beam, and stand it on a roof edge 3 to 4 m up, as the game would show it.

**M5. The Scuttler doesn't read as a fast bomb.** Where: `TickDrone()` and `TickDroneCoarse()`.
- It is a dark body on thin legs with small lamps.
- On A the pack of 4 reads as debris with red cubes, on C as flames, and on B as dark spiders.
- Nothing says "explodes" (GDD line 415: runs straight at you, flashes for 0.4 s, 10 damage in 1.5 m), and next to the riot drone both small enemies read only by their lamps.
- What to do: give it a bigger round body with hazard stripes or a red cap, one strong strobe on top, and a low, splayed, forward-leaning stance. Make it clearly brighter than the riot drone.

**M6. Building scale is inconsistent, and the board raises a mech-size question for kr0.** Where: `Tenement()`, `GlassTower()`, `TransitDeck()`, `ContainerYard()`, and the per-panel `Frame` in the building row.
- The glass tower's floor lines are 1.6 m apart (Tim-o's height). Tenement floors are 2.0 m with 1.1 m windows, and the tram car is 1.5 m tall. Yet the containers are real 2.6 x 6 m boxes.
- Each panel is framed to fit, so the Tim-o silhouette changes size from panel to panel (tiny beside the tower), and the row can't be compared at a glance.
- The concept's hook is "small next to the towers, huge next to the riot police" with a 6 to 8 m mech. At the GDD's 1.6 m, the police walker and the Bulwark tower over Tim-o.
- What to do: pick one rule (for example 3 to 3.5 m floors and a 2.6 m tram height against the 1.6 m mech) and frame the building row at one shared px per metre. Add the 1.6 m vs 6 to 8 m mech size to kr0's open questions; don't solve it on the boards.

**M7. Text is unreadable on a phone.** Where: every `Label` call under 20 px in `ArtBoardRunner.Build` and `Title`.
- The GDD names, inset captions, enemy lines, hero notes, style notes and building caption are 13 to 15 px on a 1920 px board.
- On a phone (about 800 px wide in landscape, about 390 in portrait) that is 3 to 6 px. Only the titles and enemy names survive.
- What to do: set body text to at least 22 px, replace the five repeated "Game camera: pitch 30, 72 px/m" captions with one footnote, and shorten the hero note. Or add a phone crop per board.

### Low

**L1. Board A has no sodium light.** Where: `BoardStyle.All[0]`. The key is `0xffdcb8` (pale peach) and `LampIntensity = 0`, but the plan and the board notes say "one sodium key". A reads as neutral blue-grey, without the theme's orange. What to do: warm the key toward `0xffa040`, or reword the note.

**L2. Insets crop their subjects.** Where: `Inset`, the `c0` offsets.
- The police walker's light bar and van top touch the top or right edge (A and C).
- The Bulwark slab touches the right edge (all three).
- The sniper inset cuts Tim-o and the beam (see M4).
- What to do: move the subjects inside the frame. Don't zoom, since the scale must stay 72 px/m.

**L3. Billboard and kr0 tag.** Where: `Billboard()`.
- The tag is drawn with 0.1 m font pixels and sits at x -1.35 to -2.5, overlapping the end of ORDER (which ends at -1.4).
- At 0.2 m it merges into the R ("ORDEB" on A); on C, bloom smears both.
- The kr0 pink 0 doesn't resolve on any board, yet the README says the billboard carries it.
- What to do: move the tag clear of the word, draw it at least one style voxel per font pixel, or say in the README that it shows only on B.

**L4. The inset camera constants are copies, not reads.** Where: `ArtBoardRunner.GamePitch/GameYaw/GameOrthoSize`. The plan said to read them from `GameRunner.cs`. If `GameRunner.CameraSize` changes, a regenerated board silently shows the wrong scale. What to do: add an EditMode test that compares them with `GameRunner`'s values, or at least a comment pointing at `GameRunner.cs:16` and `:38`.

**L5. No test covers the coarse Tim-o's handedness.** Where: `ArtBoardTests.TimOMinigunRightSpikeLeftPackBehind`. It only checks the fine part list, so board A's version (and the four-leg problem in H2) is untested. What to do: add a check on `TimOCoarse` cells: minigun at +X, spike at -X, both above 0.4 m.

## Checks 1 to 5 in short

- **Tim-o fidelity:**
  - B is closest: round torso, the eye right of centre in 3/4, two pack cylinders with cream caps, the spike on the viewer's right. Its grime breaks the shape up, though.
  - A has the right arm sides in code but not on screen (H2), and a box torso.
  - C has the right silhouette but loses the palette, the legs and the eye (M3).
  - All three put the minigun on the viewer's left, as canon does.
- **Enemies:**
  - Distinct from Tim-o on A and C. On B only by brightness (M2), and on A the Bulwark's sage blurs it (M1).
  - Distinct from each other mostly by silhouette. The riot drone and tick drones are the weakest pair (M5), and the sniper is unreadable in its inset (M4).
  - The police walker's plow and the Bulwark's slab signal charge and front-block well, especially C's hologram shield.
- **Styles differ:** yes, in voxel size, palette and light, not only post. A and B look almost the same in the building row, where 0.2 m is already fine for buildings. The difference shows on characters.
- **Buildings:**
  - The six types are varied and fit the concept's walkways, transit deck, gantry crane and billboard.
  - Scale is inconsistent (M6).
  - The concept's glass atriums and stacked districts are not represented; that is fine for a first board.
- **Text:** captions don't spill. Legibility (M7) and the tag (L3) are the problems.
- **Code (check 7):**
  - The README's regenerate steps match the code.
  - The style pass is hash-seeded and deterministic.
  - Nothing reads the clock or `Random`.
  - Only L4 could mislead someone regenerating the boards.

## For kr0: the three styles side by side (no pick)

| | Strengths | Weaknesses |
| --- | --- | --- |
| **A, Street Block (0.2 m)** | Largest voxels in the game camera (about 14 px each), so the cleanest silhouettes. A simple 8-colour faction read. Fewest voxels to mesh and destroy. | Tim-o loses the round torso and readable weapons. The palette snap mis-colours some parts. Flat light gives little wet-night mood. Signage can't hold letters. |
| **B, Grime Micro (0.05 m)** | Closest to canon Tim-o. The richest surface story, fitting "scrapyard builds, hand-painted tags". POLICE lettering reads. Strongest wet-street mood. | Voxels are only about 3.6 px in the game camera, so the noise turns into mottling. Dark government enemies and small drones disappear. Tim-o drifts toward government orange. 64 times A's voxel count (8 times C's) for meshing and destruction. |
| **C, Hardlight (0.1 m)** | The strongest at-a-glance crew-against-government read (cyan vs orange). The most distinct of the three. The hologram shield says "blocked from the front" instantly. Closest to the concept's neon and bloom. | Replaces Tim-o's canon palette and hides his legs and eye. Every government enemy is the same orange, so types rest on silhouette alone. Bloom smears small text. Edge glow would light up every new hole in a destructible city, so destruction could flood the screen. |
