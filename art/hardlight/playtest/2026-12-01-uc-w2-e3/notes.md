# E3: fill the moat (wave 2)
Change: `UndercityRing.MoatPlan` (pure, hash placement) + `HlDressing.BuildMoat` in Undercity/UndercitySkyline.cs. Low block mass in the first 50 m past every edge:
3 depth rows (8-22, 22-36, 36-50 m out), heights 10-18 / 16-24 / 22-30 m stepping up toward the ring, sparse lit window bands on the inward face, a water tank on some roofs.
One merged lit mesh per side (4 draws, culled to the sides the camera sees), tri cap MoatMaxTris 30000. Nothing within 8 m of the edge; west rows start 16 m out at the 4 street mouths (z 87, 195, 301, 408, +-14 m);
x 280-490 clear on both N and S (deck 320-354 and x440 lane with 40 m each side). East mass sits low: base y -30, tops -16 to -4 (under the E4 canyon plane/fog).
Test: Tests/HardlightUndercityMoatTests.cs (3 seeds/sizes: never inside rect+8 m, corridors, mouths, east low, tri cap, deterministic) 3/3 pass.
Draws w1-final -> now (night): e1 330->342, e1b 318->329, e2 402->398, e4 352->360 (all within 10%). h1 4706->4648, h2 5125->5107, h3 5187->5177, h4 4613->4561, t0 7025->6455.
Tris (frame logs): h1 1869540->1892090, e4 832481->851744 (moat adds ~15-19k tris when in view).
Iteration 1 ink was near black (a second dark plane); brightened to gunmetal blue-grey, bands warmer. Other builders' changes also move some draw counts.
