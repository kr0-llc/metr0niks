# Game feel: Metro Lab Slice 2, level picker (build, 2026-11-07)

**Verdict: concerns (not a block).** Rubric: readable 1, responsive 2, satisfying 1, on-theme 2, fair 1. No zero, so the slice stays Done.

Judged as a showcase and level-design tool (kr0: "its so we can load and showcase entire levels"), not the game loop. Basis: the verifier's seven captures and scripted play log at dd3d6cc, plus the code in scope. No person at the keyboard.

## What lands

- Play lands on Hardlight's real district, held at tick 0 with no HUD (`slice2-landing.png`). The insertion shot (`slice2-verify-hardlight.png`) shows the full ink: signs, outlines, paper floor, the Breaker in frame.
- Swaps: 0.08 to 0.23 s into the sandbox or city, 2.74 to 2.77 s into Hardlight. Nothing is left after 7 swaps (1 camera, 1 listener, 1 HlRunner, 0 errors).
- The city works as before: F2 panel, presets, `[` `]` R reseed in the same or next frame, seed 4 hash stable (`slice2-verify-city-f2.png`, `-avenue.png`).
- The picker is plain and quick: P, arrows, Enter, "(loaded)" tag (`slice2-verify-picker.png`).

## Findings

**GF-1 (medium, agency): the marker cannot be dropped.** `MetroLevelHost.cs:158` "The marker stands where the screen centre meets the level's ground". At eye level it runs off: about 200 m away and unreadable in the Hardlight insertion shot (brief line 39), 40 m ahead and below the frame in the city street shot (line 53). The Player moment, "drop a 6.5 m mech on a corner, read a gap", needs it to stay put while you fly around it. Try: M pins at the hit point; follow only while M is held; clamp the fallback to 15 to 60 m.

**GF-2 (medium, readability, routes to kr0): Hardlight's keys change the look silently.** F1 (Tripo kit), F8 (Reduced effects, written to PlayerPrefs), F11 (ink v2) act with the HUD hidden: "nothing on screen says what changed" (brief line 40). F11 and F1 outlive Play. A showcase capture can show the wrong ink with no warning. Options: show their state in the footer and restore it on swap, or swallow the keys in the lab.

**GF-3 (low, readability): the landing overview is half haze.** `HardlightLevel.cs:135` puts the camera at (L/2, 250, -70) inside fog that ends at 680 m. In `slice2-landing.png` the west blocks read; the east half (plaza, towers, H pad) is a flat pale slab with no ink. Try (L/2, 170, 0). Only the camera moves; Hardlight's fog stays as it is.

**GF-4 (low, feedback): the Hardlight swap is a 2.6 s freeze.** Within the 3 s budget, but the only feedback is a 12 pt footer line for one frame. Show a centred loading card for that frame.

**GF-5 (low, readability): key hints differ per level.** The city's panel lists every key and shot. In Hardlight and the sandbox the footer says only "P levels, M 6.5 m marker", and the shot names sit in F2, which is off by default. Put each level's 1 to 5 shot names in the footer.

**GF-6 (low, agency): the marker turns off on every swap** (`MetroLevelHost.cs:73`, brief line 48). Turn it back on at LevelReady if it was on.

**GF-7 (low, readability): in the sandbox the marker is lost.** It is a few pixels of grey among grey crates (`slice2-verify-sandbox.png`). Add a hot pink band and a ground ring so it reads against any palette.

## Top 3 changes for browsing levels

1. **A marker you can drop** (GF-1, GF-6, GF-7): it stays where you put it and survives a swap, with an accent colour and a ground ring. This turns "size is honest" from a hope into a tool.
2. **One status line per level** (GF-2, GF-5): the 1 to 5 shot names, plus Hardlight's look state (ink v2, Tripo, reduced effects). Without it you cannot trust a capture.
3. **A first frame that sells the level** (GF-3, GF-4): a Hardlight overview below the haze and a loading card over the 2.6 s build, so Play and every swap open on something readable.

## Fun criteria

| Criterion | Holds? |
| --- | --- |
| The level is the raid's level, side by side | Same runner and ink. The same-camera comparison is not captured (tech-artist) |
| A swap lands in about 3 s with nothing left over | Yes, 0.08 to 2.77 s, no strays |
| A new seed is one key | City only; Hardlight and the sandbox are fixed by design |
| The marker makes size honest in every level | Partly: overview and city avenue yes, eye-level shots no (GF-1, GF-7) |
| The city works as it did, F2 and all | Yes |

## Not checked

Same-camera raid vs lab capture; a person at the keyboard; the muted ambience (open for kr0); sessions longer than 7 swaps.
