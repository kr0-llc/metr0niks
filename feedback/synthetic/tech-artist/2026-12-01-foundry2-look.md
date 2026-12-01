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
