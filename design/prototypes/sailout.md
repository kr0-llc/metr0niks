# SailOut prototype spec

Started 2026-11-29 · for kr0 · A prototype of Metr0niks next to Hardlight (kr0, 2026-11-29). Step 1 explores kr0's Asset Store library for a new look: Daelonik's Neon City world with Neon Ads, toon shading from Flat Kit, and the FRAME pack's mech. Not a build of the GDD's rules yet: no combat, no raid, no Netsight. Technical design: [sailout-tdd.md](sailout-tdd.md). Packs and how to restore them: `unity/Assets/SailOut/SOURCES.md`.

**Status (2026-11-29).** Steps 1 and 2 built in the Editor: the Neon Ads demo street in URP, Flat Kit toon shading on the mech and the plain pack materials, a free cam and a drivable Frame_M_BW, T to swap, controls always on screen. **Open:** the Neon City packs are not in kr0's My Assets yet (the bundle is a 1 MB pointer; each of its four packs must be added from the bundle's store page), so the demo street's buildings and floor are missing and a flat toon street plane stands in.

## What it is

| Item | Fact |
| --- | --- |
| Scene | `unity/Assets/SailOut/Scenes/SailOut.unity` holds the mech, cameras, post and level list; each level is its own scene in `Levels/`, loaded additively (number keys 1 to 9). All built by Metr0niks/SailOut/Build Scene. Editor only, not in Build Settings |
| Levels | Every demo scene in the Daelonik packs (found by search, so the Neon City packs join when imported), the Neon Ads street, the Neon Ads catalogue (the pack's showroom), and the Gallery: an empty floor with every pack prefab in labelled rows by folder. The mech lands under the demo camera's spot, or hovers when nothing is below |
| Stack | Unity 6000.6.5f1, URP 17.6 (the packs agree on URP: Flat Kit ships URP, Neon Ads' shaders are swapped to a URP stand-in), Input System, IMGUI HUD |
| Look | SailOut's own URP asset (a copy of Flat Kit's example: per-object outline feature), Flat Kit Stylized Surface (one cel band, pink rim on the mech), the ads as emissive screens with bloom, violet moon, violet fog, gradient night sky |
| Unit | The FRAME mech as shipped: 9.2 m tall (Hardlight's mech is 6.5 m). The demo street was built for people, so the mech towers over it |
| Who plays it | kr0, in the Editor |

## Controls

Always on screen top left; H hides them.

| Mech | | Free cam | |
| --- | --- | --- | --- |
| W A S D | walk, strafe, back up | W A S D | fly along the view |
| Shift | run | Q / E | down / up |
| Mouse | look around | Mouse | look around |
| Wheel | zoom | Shift / Ctrl | 4x / slow |
| Space | jump; climb while flying | Wheel | base speed |
| F | fly on and off | T | back to the mech |
| Ctrl | descend while flying | | |
| Left click | melee swing | | |
| T | free cam | | |
| 1 to 9 | switch level (list top right) | 1 to 9 | switch level |

Esc frees the mouse; a click grabs it again. Walk 2.7 m/s and run 12.6 m/s are the clips' own speeds, so the feet plant.
