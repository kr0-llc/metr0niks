# Foundry op 2 screencast, 2026-11-24

`foundry-op2-screencast.mp4`: 91 s, 1280 x 720, 30 fps, H.264, 6 MB, no audio. A screen recording (ffmpeg x11grab) of the Editor's Game view on main 9c2e273f (protocol 97): the op-2 Uplink (`OpFlow.FoundryUplink(2)`) on `foundry.json`, played by the autopilot with god mode on (so nothing dies mid-take). It is cut from five takes; a caption at the bottom names each part. `contact-sheet.jpg` is one frame every 9 s.

| Part | Time | What it shows |
| --- | --- | --- |
| 1 | 0:00-0:10 | The drop and wave 1 on the Foundry map |
| 2 | 0:10-0:25 | After wave 1's clear: the HUD's SPLICE RELAYS n OF 3 and NEXT RELAY n M (GDD-D198), the relays' cyan sky beams, the beacon |
| 3 | 0:25-0:38 | The furnace works from the north street's west end: day, then night (the flare on the head frame, the lit plume, soot rust and gunmetal) |
| 4 | 0:38-0:59 | The furnace catwalk roof relay: the jet up, the splice under the beam (relays 0 and 2 were spliced by dev command so the autopilot went for the roof) |
| 5 | 0:59-1:31 | Activation and the Warden: INCOMING, the landing, WARDEN bar with the part pips, the zone hold |

Not in frame: the cyan safe-spot shade under the hull (the autopilot holds the zone instead of going under the Warden), and the solo add rule's effect (god mode). Parts 2 and 4 used dev steps (`relays splice 0`, `relays splice 2`, `tp`, `freeze` while getting into place).
