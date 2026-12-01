# Foundry 2 look profile (view only), 2026-12-01

Cause: the Foundry 2 voxels went through Foundry 1's dressing: BoardPalette's Slate (blue 2c8fbc / teal Transit block), facade windows
(`_FacadeKind` from BuildingKinds), ground decals, daytime sky (smog look off by default).

## The switch
`LookProfile.Foundry2` = `Foundry2Look` (A/B bool, default true) && `District.FoundryMapName == "foundry2"` (only the FoundryLab scene sets it).
Foundry 1 and the Undercity never see it. When it holds:
- BoardPalette.District returns `Foundry2Role(ink)` first (table below; unlisted inks fall through).
- Facade windows off: DistrictView.FacadeKindOf returns 0; DistrictView.Kit facade halls skipped.
- Ground decals off: HlDressing.Ground (`nu`).
- Smog key on: `LookProfile.SmogOn` (= Smog || Foundry2) read by HlDayNight.SmogFor and HlSmoke (smoke plume, molten glow, dark sodium fog, no cumulus/sun).
- Night forced: HlLook.DriverT passes the Foundry 2 case as the Undercity's forced-night flag (SmogNight: near-black air, sodium-brown horizon).

## Colour table (BoardPalette.Foundry2Role, tune the hex there)
Slate 3a3f45 gunmetal | Stone 7b7e82 grey | Podium 1e2024 trim | Rust d2691e sodium | Ochre f2a94a light sodium | AwnRed b3231f red |
Deck 34363a | Lane, Pave a4a6a8 light grey | Glass, Indigo 2c3036 | AwnTeal 5a5d61 | WinCyan, NeonCyan fff0d0 warm white | Cream d9d6cf.
PadPaint pink, Street, Holo unchanged.

## Files
Runtime/Dressing/{LookProfile,BoardPalette,HlDressing.Ground}.cs, Runtime/DistrictView{,.Kit}.cs, Runtime/Feel/{HlDayNight,HlSmoke,HlLook}.cs.
Sim/, Gen/, Net/, maps untouched.

## Not verified (needs a capture on kr0's PC)
- FoundryLabTests pass (4/4) but no screenshot was taken: the look is unseen.
- Whether the forced night is too dark (try `look night 0.7` style fixed blend), whether the sodium glow at furnace and casting hall reads
  (HlMoltenGlow covers foundry+smog; Foundry 2 lots may need their own glow anchors), and whether the Foundry kit (Tripo/pack meshes) has colours of its own.
- No new EditMode test for Foundry2Role; GPU cost not measured (no new passes).

## Fix 2026-12-01 (why the captures looked unchanged)
Real paths: voxel colours = DistrictView.BuildMaterials/Recolour -> `DistrictView.InkColour` -> BoardPalette.District (one material per band and ink, built once and kept across raids);
old day windows = HlInkLit.shader `else` branch of the facade block (`inWin`, drawn when `_FacadeKind` is 0, so FacadeKindOf 0 did not remove them);
night = HlLook.DriverT -> HlDayNight.TargetFor (Foundry 2 passes the forced-night flag); smog = LookProfile.SmogOn.
Bugs: (1) DistrictView.Init only recoloured on an Undercity change, so a Foundry 1/2 flip (the Lab panel) kept the old materials: it now also recolours when Foundry2 changes;
(2) the old window cells ignored the facade switch: new global `_HlNoWin` (set in DistrictView.Init) zeroes `inWin` on Foundry 2.
Init order is fine (FoundryLabApp is order -100, sets the map in Awake and Begin). The shots2 captures came from the Editor in worktree dazzling-mclaren-c8f927: check it recompiled before the capture.
Test: Tests/Lab/FoundryTwoLookTests.cs. Still unseen in game: shader compile and the capture.

## Polish 2026-12-01 (night captures apron/overview)
- Floor: Foundry2Role Pave 5a5c5f, Lane 4e5053 (was a4a6a8), below the Slate/Stone buildings in value.
- Light-blue specks: ground decals. Foundry 2 set `nu` false, so PlaceGround used the raw old colours (grime 3d4866 navy, patch 5a6e90, puddle 7f9fc2 light blue; the puddles are the light specks). On Foundry 2 they are now dark greys (3a3b3e, 4a4c4f, 45474a) in HlDressing.Ground.cs. Decal placement unchanged.
- Cyan/teal signs: HlDressing.MeshB.Lin (every neon quad, panel and box colour) maps cyan/teal hues to sodium orange via BoardPalette.Foundry2Warm, Foundry 2 only. Pink, red, amber untouched.
- Not covered: textured boards (Billboards.*, picture atlas) keep baked cyan; if a board still reads teal in the next capture, tint its glow material on Foundry 2. Unseen in game; tests only.
- Test: FoundryTwoLookTests.TheFloorIsDarkConcreteAndCyanSignsGoSodium.
