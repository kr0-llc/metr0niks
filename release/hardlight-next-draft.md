# Hardlight next release: draft (not released)

Prep only. Nothing goes to itch or the web until kr0 says "cut release". Base: main since `537efb528` (itch `20261203-0019-537efb528`), about 375 commits. When the cut happens, this file becomes `hardlight-<date>-notes.md` with the build id and the checks.

## Player notes (for the itch devlog and the landing page)

**Netsight, rebuilt.** The map is on M and Netsight vision is on Tab. In vision the mouse looks around the street; 1 to 3 pick a power and a click places it (pressing 1 to 3 or R turns vision on for you). Bandwidth starts at 50, refills over time and drains while you look. Trace (R) reveals enemies, State cameras, vaults and pods within 80 m, marks them with lock-on brackets and sweeps a wave across the minimap.

**A new HUD.** Objectives sit in one box under the Alert Level panel, the Krew's calls slide in beside it, and the whole HUD deals in when a mission starts. Fewer messages: hold prompts sit on the thing you hold E at, and the Krew talk less often.

**The Juggernaut, remodelled.** The Undercity boss has a new model and over twenty animations, a knuckle gallop for its charge, an arm shield, and its weak point on the back skull with a twin lens on the chest. Its ricochet is one spread that also hurts the State's own drones. Model by Stumoya.

**A quieter Uplink ending.** When the boss falls nothing more lands: hold E at the Uplink, then everyone extracts after a 5 second count. Vaults open again after the boss.

**Combat.** A good heavy hit staggers most enemies for half a second. Explosive drums and tanks glow as you hit them and blow on 3 hits in 3 seconds. Repair pods drop with a thud, say what they give and wait if your armour is full. The Bunker-buster has a real blast, and overheating vents steam.

**The Undercity at night.** Neon ad boards and screens line the streets, the Krew take over every screen when you hack the Uplink, signs point to real places, sodium lamps light the avenue, and the Uplink terminal is a real machine now.

**Screens.** The ? stops deal their choices as a row of big cards, with Repair as a card. Locked districts on the city map show their card, and the cards read like dossiers. The Collection blurs what you have not found yet; click a monster for its details.

**Settings.** Chase is the default camera again (T still switches). Display has a Shader list with look profiles (Standard, Bold comic, Noir rain) and three slots to save your own, plus a colour-vision setting.

**First Light.** Patrol walkers start well away from your drop, training never takes your armour below 30%, and the hunt counts four cameras.

**Co-op:** this build does not connect with older builds. Both players need the latest download.

_To add if they land before the cut:_ Flat Bold as the default look (Shift+T switches looks), field repair robots, cover on the boss arenas, long legs and First Light's square, Bell-E as a coming-soon frame.

## Release checklist

Status 2026-12-07 19:00Z. ✓ done, ✗ blocks, ○ at cut time.

| # | Item | State |
| --- | --- | --- |
| 1 | Main-tip gate green | ✗ HardlightTipCardTests red since `cf09d186b` (a Krew once-per-device comms line shares the tips' seen store; test fix in this thread). DaoGreeting red once at `cf09d186b`, re-run here |
| 2 | `HardlightMobPerfTests.ASniperIsFourteenBakedMeshes` (line renderers) | ✓ fixed in `be9982aba` (expects 3) |
| 3 | Neon Ad Kit: may the baked, pack-derived kit ship inside builds? | ✓ yes (kr0 2026-12-07 18:54Z); raw packs stay out of git |
| 4 | Neon Ad Kit baked in the main checkout (`npm run packs:link` done there; Hardlight > Build > Bake Neon Ad Kit not yet: `Resources/NeonAds/NeonAdKit.asset` missing). Without it the build preflight fails | ✗ at cut, needs an Editor slot in `~/Developer/Metr0niks` (that checkout is 9 behind with a local `manifest.json` change) |
| 5 | Juggernaut V5 licence | ✓ kr0 holds it (2026-12-06); Stumoya in the credits |
| 6 | In-flight threads landed or left out on purpose | ○ Flat Bold default, field repair robots, level critique fixes (protocol 145), Bell-E coming soon, feedback triage |
| 7 | Preflight on the release commit, tick-3600 hash pin re-recorded (last pin `537efb528`, protocol 136; main is at 144+) | ○ at cut |
| 8 | Load time: drop-in freeze about 5 s (kr0 accepted on Dec 3); READ ME still warns of 20 s | ○ measure on the preflight, keep or trim the warning |
| 9 | Co-op smoke `smoke.sh --lan --chaos` on the release commit | ○ at cut |
| 10 | READ ME FIRST controls (Tab vision, M map, Chase default, F2, hold E to extract) | ✓ updated in `tools/playtest/TESTERS-HARDLIGHT.md` |
| 11 | Landing page text | ✓ no change needed (no controls or version text); deploy only if the devlog links from it |
| 12 | itch page text and devlog | ○ player notes above, kr0 to read |
| 13 | BOARD Release state and Known issues | ✓ refreshed |
| 14 | Upload: `tools/playtest/build.sh` windows, linux (mac on request), butler push; web only if it builds and kr0 says so | ○ on kr0's "cut release" |
