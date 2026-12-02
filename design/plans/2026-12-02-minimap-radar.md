# Minimap radar: three designs (2026-12-02)

Design only, no code. Source: kr0's desk report `7933d672` (2026-12-02, Uplink raid, Undercity): "giving the user a minimap radar widget for the UI. with a radar sweep that show enemies that fade away." kr0 asked for a separate thread to create designs. Proposed decision: [GDD-D253](../../decisions/gdd-decisions.md). Desk question: `q-minimap-radar`.

- Live mock-up (phone-viewable, the scopes run): https://claude.ai/artifact/V9dp6g1KeidyYYnU69mkNC (source `art/hardlight/ui/minimap-radar/page-source.html`)
- Stills: `art/hardlight/ui/minimap-radar/` (`options-sheet.png`: each option as is, with Trace, at Alert Level 5 with a patrol landing, and with reduced effects; `a-`, `b-`, `c-*-hud.jpg`: each scope at its real size on a raid capture)

## The constraint that shapes it

The GDD's **Cover hides** rule (kr0 2026-11-29: "I don't want to see the enemies through cover") says an enemy behind a wall shows no outline, silhouette or tint, and that **Trace** (R) is the one exception. A radar that shows every enemy in range is a wallhack: it breaks that rule, takes most of Trace's reason to exist, and spoils patrols that land out of sight and the Liberation's camera hunt. The options differ in how they answer that.

## A · Ink Scope (classic)

Round ink scope with the street plan in faint cream lines, a cyan beam every 2.0 s, every State unit within 60 m painted through walls, blips fading in 1.6 s. Trace doubles range (120 m) and beam speed for 8 s. Rim turns State red from Alert Level 5. Exactly kr0's words, but it needs "Cover hides" changed.

## B · Krew Ears (recommended)

Same scope on a cream HUD bezel, with faint building outlines drawn behind everything (map data, never a blip; kr0 comment 2026-12-02). A subtle pulse, not a turning beam (kr0 comment 2026-12-02): one thin low-contrast ring leaves the centre every 2.4 s and reaches the rim as it fades. Camera-up, 60 m. Blips are painted as the ring passes them, and it paints only what the team knows:

- **Seen:** an enemy in any mech's sight paints a solid red blip by shape (dot drone, square walker, diamond sniper, ringed Elite). Sight uses the view's existing cover test (`EnemyCover`), from the mech's eye instead of the lens.
- **Heard:** an enemy behind cover paints only if it made noise in the last 3 s (a shot, a landing, a stomp, a guard site waking): a hollow dashed ring at the spot heard, which never moves.
- **Fade:** one full turn, so each enemy shows at most one ghost.
- **Trace:** for its 8 s every enemy in the district paints solid with a cyan ring; those past 60 m sit on the rim with their direction. Trace stays the one full reveal.
- **Alert Level:** a patrol landing is noise, so a red chevron flashes on the rim toward it for 2 s; a level-up sends one ripple from the centre; from level 5 the rim turns State red with the panel.
- **Pips:** relays numbered in pink (filled once spliced), the terminal beacon, the Liberation zone as a cyan ring, State cameras once seen, the partner mech in their colour, Pings. Off-range objectives pin to the rim. The boss shows as a large red pip always.
- **Netsight:** hidden while the Netsight map is open (the map is the big version).
- **Onboarding (GDD-D250):** fades in with First Light's SHOOT beat, so the two training drones are its first blips. No text, no tip.

## C · Grid Tap (Netsight-tied)

A square Netsight tile, north-up, a cyan scanline every 3 s, heat signatures through walls but only inside hacked grid (40 m round spliced relays, the Krew junction box, a held zone). Splices widen it; Trace lights the whole tile; from Alert Level 3 the State jams cells. Blank early in every mission, when a new pilot needs it most, and three new rules to teach.

## Rules for every option

- **Placement (kr0's layout, 2026-12-02, drawn on the Placement board of the design canvas https://claude.ai/artifact/V3pnS9Aysx9TgBLx7vJTYN):** radar bottom right. The armour, heat and bandwidth bars move to the bottom left, with the Netsight powers ([1] [2] [R]) as their own strip under them; the objective strip stays top centre; the Alert Level panel and scrap stay top right; tips and pods stay bottom centre. kr0 drew the radar about 285 px across at 1080p; the first proposal was 176 px, so the size is still to be confirmed. Moving the bars is a change to the Interface section beyond the radar.
- **Never shown:** scrap cubes, pods, the crate, damage numbers, labels. Direction and distance stay on the world markers and edge arrows.
- **Hidden:** Netsight map open, pause, report or MECH DESTROYED card, drop splash. A Settings row (Radar on or off, default on).
- **Reduced effects (F8):** no pulse ring, beam or scanline; the whole scope refreshes once a period and blips cross-fade; ripples and chevrons become short colour fades.
- **Co-op:** lockstep, every machine runs the full sim, so each draws its own scope. In B, "seen" means seen by either mech.

## Sim, perf, protocol

All three are views only. A new HUD view class (its own file, not `HlHud.cs`, which the playthrough QA crew is editing) reads enemy positions, each enemy's Ping timer (Trace), and events the view already gets (`EnemyShot`, `EnemyLanded`, `EnemySpawn`, `SiteAlert`). No sim field, save change or protocol bump. B adds about 12 short grid marches a second (one per enemy as the beam passes); at most 48 pooled blips, one draw call. Tests: a pure `RadarRules` (paint or not, seen or heard, fade, rim pinning) in the sim tier with no view types.

## Next

kr0 picks on the desk (`q-minimap-radar`) and accepts or edits GDD-D253. Then a quick-track or full-crew slice (new HUD view, a Settings row, a First Light reveal line) after the playthrough QA thread releases the HUD files.
