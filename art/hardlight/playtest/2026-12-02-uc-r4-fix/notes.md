# Round 4 fix pass (critic F3, F5, screen queue)
- F3 UndercityFloor.cs ~150-175: an alley paver band cell is paved only if a building cell stands across the alley edge within AlleyBand+1; the open lot at (64,400) stays asphalt (r9c: stripes gone). Test AlleyBandsAreOnlyPavedBesideAWall (seeds 4, 4242, 7).
- F5 StreetProps.cs ~374: BinBody and BagCol lifted (bags 4a4d52, 5a564e, 3f4a44 + one dark 2f3a36; bins 5f6e66, 6a665c, 506172). Bags read at r3 shop door. Paper scrap not added (kept to tone lift).
- UndercityLandmark.cs ~578: fallback screens use ScreenQueue (2450).
- Frames: night, district seed 4 (seed file removed). Draws: e1 339, e1b 326, r3 4075, r7 1125, a5 1138, r9c 1779.
