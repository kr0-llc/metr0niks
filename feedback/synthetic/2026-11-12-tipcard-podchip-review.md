# Review: ee8fc7d5 tip card animation and pod chip (2026-11-12)

Verdict: FIX (one small layout item; everything else passes).

## Must-fix
1. Pod chip may overlap the Shoulder ability chip. HlPodHud.cs ChipW/ChipRight (line ~16-18): chip spans x 1290..1890, y 24..64 at 1080p. The ability chip (HlHud.cs:149, centre +270, 276 wide x HandScale 0.72, bottom 58, height 85) spans x ~861..1329 from the left edge, y 58..143. That overlaps by about 39 x 6 px in the corner. Narrow the chip to ~540 or raise the ability chip. Add a test that the chip rect does not overlap the ability and hand rects. The existing SafeRect test (HardlightTipCardTests, ThePodChip_SitsOutsideTheCentralView) is trivially true: the chip is always below 20 % height, so it cannot catch this.

## Checks
- Views only: pass. Files are Runtime/Feel, Runtime/Ui, HlHud and Tests; nothing under Sim/Core/Gen/Net.
- Reduced effects: pass. Step(reduced) gives full text, no wipe, no jitter and a steady cursor on frame 1. HlHud passes FeelSettings.Reduced. Tests cover it, both at state level and in the HUD.
- Strobe: pass. The cursor blinks at 2.5 Hz when idle and is steady while typing. The jitter is a position swing (not luminance), 10 Hz alternation for 0.2 s, decaying, amplitude 6 px. The wipe tint is one cyan-to-paper lerp. No sustained flash.
- Allocation: pass. Typed frames are built once per tip (BuildFrames); per frame only a pre-built string is picked and the text is assigned on change. The test only covers TipCardState, not TipCard.Tick (the string swap), which is fine by inspection. Rich-text frames need Text.supportRichText on (default true); the fallback for tips containing '<' shows the full text.
- Tests assert behaviour: pass (fixed reveal time, frame-rate independence, reduced, jitter cap, wipe shape, clean cut, HUD typing).
- Pod chip info: pass. The same line text (LineText test), moved to bottom right, font 34 to 26 (about 17 px at 720p; borderline, consider 28). PodLost stays top right; unchanged.
- HlHud edits: limited to the tip block (~lines 147-157, the TipText accessor ~609, and the Tick call ~648). The extraction strip is untouched, so the merge conflict risk is low (adjacent hunks in the same file may still need a manual merge).
- Third-party assets: none; procedural Images in the Hardlight palette.
- Fun risk: typing at 60 chars/s plus a 0.16 s wipe is about 1 s for a short tip. The cursor sits fixed at the box's bottom right, not at the text end; fine.
