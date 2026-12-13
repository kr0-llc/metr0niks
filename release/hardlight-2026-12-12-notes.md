# Hardlight 2026-12-12: released

**Pushed 2026-12-13 02:37Z on kr0's "go"** (windows #2692215, linux #2692216, mac #2692218): build `2026-12-12.48a73ff83` (main 48a73ff83, protocol 156) for `kr0nies/metr0niks` channels `windows-hardlight`, `linux-hardlight` and `mac-hardlight` (universal, signed and notarized). Web stays down (kr0 2026-12-08): not built, not deployed. Replaces `20261208-2133-453b5e510` (protocol 150). Old and new builds do not connect in co-op.

## Player notes (for the itch devlog)

**Climb onto ledges.** Push your mech into a ledge up to 3 m high and it hops up onto it. It takes a firm push, and the ledge has to be deep enough to stand on, so window sills and balconies don't count. Your partner sees the vault cue on their own mech.

**Easier rooftops in the Undercity.** The first roof on two of the roof routes is now a wide, flat restaurant roof you can land on, and the route roofs are cleared of clutter, with panelled decks, a lit edge trim and props tucked into the corners, so you can see where to go.

**Nothing in your face.** Walls and props right in front of the camera now fade out instead of hiding your mech.

**The Juggernaut has new moves.** It runs at you in a clumsy charge, braces in a sumo block under a State slogan dome, and gallops on closed fists. Its elbows bend the right way now.

**First Light.** The scout's Trace now points arrows at the State cameras, and the map for the camera hunt opens with every camera marked.

**Co-op:** this build does not connect with older builds. Both players need the latest download.

## Internal (not for public pages)

- Protocol 150 to 156: ledge vault (GDD-D284), Undercity wide first roofs and cleared route decks, Sandbox per-raid tune (dev tool, not in the notes).
- Co-op smoke `--lan --chaos` passed: equal StateHash to tick 1200, guest killed and rejoined (same hash to 1800), host-left.
- Preflight (Linux, 100 s): GO after re-recording the tick-3600 pin (sim rules changed on purpose): boot 10.6 s, drop-in 4.8 s, raid build 873 ms, worst frame 24.8 ms, 0 hitches, 0 errors, 1099 MB under the 1300 MB budget. New linux pin 9527769902316304023.
- npm test green on 48a73ff83. Main-tip gate: last Unity run 90959f518 PASS; nothing under `unity/` changed after it.
- Still open from the last playtest (not fixed in this build): First Light's camera phase is harsh for a new player; HUD boxes can hide enemies and markers; STAMP PENDING is hard to read. The credits were never reached by the bot.
- Left out on purpose: the Undercity cover fixes (`park/level-critique-cover`, held for kr0's playtest).
- The auto-deploy timer (`metr0niks-autodeploy.timer`) was found running and trying to push main with the web build; stopped 2026-12-13 02:25Z. It never uploaded (preflight NO-GO both tries).

## Upload (only on kr0's typed go)

```bash
butler push ~/Developer/Metr0niks-build-win/unity/Builds/Hardlight-Win64 kr0nies/metr0niks:windows-hardlight --userversion 20261212-48a73ff83
butler push ~/Developer/Metr0niks-build-linux/unity/Builds/Hardlight-Linux64 kr0nies/metr0niks:linux-hardlight --userversion 20261212-48a73ff83
butler push ~/Developer/Metr0niks-build-mac/unity/Builds/Hardlight-Mac kr0nies/metr0niks:mac-hardlight --userversion 20261212-48a73ff83-signed
```
