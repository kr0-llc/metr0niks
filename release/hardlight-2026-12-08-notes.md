# Hardlight 2026-12-08: released

**Pushed 2026-12-08 on kr0's "Cut release" (06:13Z):** version `20261207-2033-0670c5275` (main 0670c5275, protocol 150) to `kr0nies/metr0niks` channels `windows-hardlight`, `linux-hardlight`, `mac-hardlight` (universal, unsigned). Web not built this round. Replaces `20261203-0019-537efb528`. Protocol 150: old and new builds do not connect in co-op. Checks: preflight GO (drop-in 3.7 s, worst frame 11.8 ms, 0 errors, hash pin match, folder 1098 MB under the 1300 MB budget kr0 OK'd); co-op smoke --lan --chaos passed; hands-on playtest of c6223e89a GO (`feedback/synthetic/qa/2026-12-07-release-candidate-playtest.md`; credits not reached by the bot).

## Player notes (for the itch devlog and the landing page)

**Netsight, rebuilt.** The map is on M and Netsight vision is on Tab. In vision the mouse looks around the street; 1 to 3 pick a power and a click places it (pressing 1 to 3 or R turns vision on for you). Bandwidth starts at 50, refills over time and drains while you look. Trace (R) reveals enemies, State cameras, vaults and pods within 80 m, marks them with lock-on brackets and sweeps a wave across the minimap.

**A new HUD.** Objectives sit in one box under the Alert Level panel, the Krew's calls slide in beside it, and the whole HUD deals in when a mission starts. Fewer messages: hold prompts sit on the thing you hold E at, and the Krew talk less often.

**The Juggernaut, remodelled.** The Undercity boss has a new model and over twenty animations, a knuckle gallop for its charge, an arm shield, and its weak point on the back skull with a twin lens on the chest. Its ricochet is one spread that also hurts the State's own drones. Model by Stumoya.

**A quieter Uplink ending.** When the boss falls nothing more lands: hold E at the Uplink, then everyone extracts after a 5 second count. Vaults open again after the boss.

**Combat.** A good heavy hit staggers most enemies for half a second. Explosive drums and tanks glow as you hit them and blow on 3 hits in 3 seconds. Repair pods drop with a thud, say what they give and wait if your armour is full. The Bunker-buster has a real blast, and overheating vents steam.

**The Undercity at night.** Neon ad boards and screens line the streets, the Krew take over every screen when you hack the Uplink, signs point to real places, sodium lamps light the avenue, and the Uplink terminal is a real machine now.

**Screens.** The ? stops deal their choices as a row of big cards, with Repair as a card. Locked districts on the city map show their card, and the cards read like dossiers. The Collection blurs what you have not found yet; click a monster for its details.

**A bolder look.** The game now starts in a bold flat-shaded comic look. Press Y to cycle the looks, or pick one in Settings > Display, which also has look profiles (Standard, Bold comic, Noir rain), three slots to save your own and a colour-vision setting. Chase is the default camera again (T still switches).

**First Light.** Patrol walkers start well away from your drop, training never takes your armour below 30%, the hunt counts four cameras, the jet-and-dash lesson asks for an air dash, and wave 3 comes as three spaced packs with half the drones.

**The Elite.** The Riot Captain is a little bigger, with thicker arms that no longer flail.

**Bell-E, coming soon.** A new frame waits in the garage: click its card to see it stand in the bay. You can't fit it yet.

**Small things.** The Uplink's field no longer shows before you activate it. A click or a hold rolls the credits four times faster.

**Co-op:** this build does not connect with older builds. Both players need the latest download.

**Field repair robots.** Broken droids lie around the district. Hold E for 2 seconds to fix one, then tap E to send it to your mech: a repair droid restores 40% armour, and a hack droid gives you Overclock. Badly damaged State drones will try to steal working droids.

**Hold Shift to run.** A tap is still a dash. Hold Shift after it to keep running: you start fast and slow down as your heat climbs.

**A bigger Uplink.** The Undercity Uplink zone is now 70 m across (was 55), so there's cover inside the hold. The ending has its own sounds: a boom when the area is secure, a climbing tick while you hold E, and beats on the countdown.

_Left out on purpose:_ the Undercity cover fixes (on a branch until kr0 plays them).

## Release checklist

Status 2026-12-08 01:40Z. Release candidate 2: build `2026-12-07.0670c5275` (protocol 150; adds the garage POWERS-before-EQUIP fix and per-player co-op names to c6223e89a; preflight GO: drop-in 3.7 s, worst frame 11.8 ms, 0 errors, hash pin matches; smoke --lan --chaos passed; Windows zip 563 MB, Mac zip 571 MB) in `~/Developer/Metr0niks-build-win` and `-build-linux`. ✓ done, ✗ blocks, ○ at cut time.

| # | Item | State |
| --- | --- | --- |
| 1 | Main-tip gate green | ✗ reds since 19:00Z: HardlightGarageViewTests (frame strip, Bell-E), HardlightHoloAdsTests, HardlightUndercityAdScreensTests (3), InkLookTests (look default); two runs gave no results (runner exit 6). Re-running on the latest main |
| 2 | `HardlightMobPerfTests.ASniperIsFourteenBakedMeshes` (line renderers) | ✓ fixed in `be9982aba` (expects 3) |
| 3 | Neon Ad Kit: may the baked, pack-derived kit ship inside builds? | ✓ yes (kr0 2026-12-07 18:54Z); raw packs stay out of git |
| 4 | Neon Ad Kit baked in the main checkout | ✓ `Resources/NeonAds/NeonAdKit.asset` baked 2026-12-07 06:59 local; no kit code changed since. build-packs copies it into the build worktree |
| 5 | Juggernaut V5 licence | ✓ kr0 holds it (2026-12-06); Stumoya in the credits |
| 6 | In-flight work | ○ field repair robots (the cut waits for them, kr0 21:33Z). Landed: Flat Kit Bold default with Y (GDD-D276, D279), Bell-E coming soon (GDD-D277), Elite rework, First Light wave 3 and air dash (protocol 146). Out on purpose: Undercity cover fixes (branch, kr0 to play) |
| 6b | Flat Kit linked in the build worktree (Bold is the default look) | ○ check at build: `npm run packs:link` covers FlatKit |
| 7 | Preflight on the release commit, hash pin | ✓ size accepted by kr0 (23:19Z "It's ok to make the game bigger"; budget 750 -> 1300 MB). Was NO-GO on size only: build folder 1098 MB vs 750 (Dec 3: 639 MB; +360 MB Bell-E pack textures, +57 MB glb, +21 MB droid textures; Windows zip 563 MB). Everything else passes: boot 9.1 s, drop-in 5.35 s, raid build 694 ms, worst frame 12.3 ms, 0 hitches, 0 errors. Linux tick-3600 pin re-recorded: 8116949744747994807. |
| 8 | Load time | ✓ the Dec 3 drop-in freeze is gone (worst frame 12 ms). The READ ME still says about 20 s: now about 5 s |
| 9 | Co-op smoke `smoke.sh --lan --chaos` | ✓ passed on c6223e89a: equal StateHash to tick 1200, guest killed and rejoined (same hash to 1800), host-left |
| 10 | READ ME FIRST controls (Tab vision, M map, Chase default, F2, hold E to extract) | ✓ updated in `tools/playtest/TESTERS-HARDLIGHT.md` |
| 11 | Landing page text | ✓ no change needed (no controls or version text); deploy only if the devlog links from it |
| 12 | itch page text and devlog | ○ player notes above, kr0 to read |
| 13 | BOARD Release state and Known issues | ✓ refreshed |
| 14 | Upload | ○ waits on kr0's "cut release": butler push the built folders (Windows zip READ ME refreshed) to kr0nies/metr0niks windows-hardlight and linux-hardlight; Mac and web not built this round (web is low priority; build on request) |
