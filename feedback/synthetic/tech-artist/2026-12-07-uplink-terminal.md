# Uplink terminal look (QA U2), 2026-12-07

View only. Files: `unity/Assets/Hardlight/Runtime/DistrictView.Terminal.cs`, new `unity/Assets/Hardlight/Runtime/Feel/Tests/HardlightUplinkTerminalLookTests.cs`. `Sim/` and `Core/` diff hash unchanged (empty diff, da39a3ee...).

Changed: console is torso-sized (2.6 x 3.4 m with flank panels, slanted lit screen facing the Route's last leg), a tapering four-leg lattice mast with rings and diagonals to 11 m, a tilted dish and a blinking lamp (0.8 Hz, steady in reduced effects), a flat cyan ring on the floor at 5.5 m (follows the screen colour, brighter on the E hold, dim slate before the point lights), and one lock slab per relay (max 8) on the mast front, cyan as each relay is spliced. Static parts merge to 3 meshes (plinth, console, mast); the whole node is about 6 renderers plus one per relay, no colliders, no new assets.

Not done: the sky beam is still the PodBeacon ladder column in `DistrictView.Extract.cs`. It writes depth on purpose (the ink pass paints no-depth pixels as sky) and `HardlightExtractViewTests` pins its 3.2 m width, so thinning it needs a test change outside this claim. Suggested follow-up: BeaconWidth 2.4 and update lines 529-531. No pink "taken" colour: the sim has no taken phase for the terminal; colour follows the existing BeaconColour logic.

Captures: none taken (Editor capture not run); needs kr0's PC or a capture pass at `tp 580 262` in the Undercity.

Tests: not green yet. `npm run utest -- --class ...` stops at a compile error on main that is not in this change: `Runtime/Ui/CreditsScreen.cs(132,46) CS0103 'Order'`. Line 19's `//` comment swallowed `public const int Order = 40;`. Put it on its own line and re-run `HardlightUplinkTerminalLookTests` and `HardlightExtractViewTests`. My own files showed no compile errors in that log.
