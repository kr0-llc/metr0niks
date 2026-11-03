# Ink proof of concept assets

2026-11-01 · for the ink PoC in `unity/Assets/InkPoc/` (findings: `research/2026-11-01-ink-poc-findings.md`). Not canon.

| File | What | How |
| --- | --- | --- |
| `breaker-ref.jpg` | Clean ink reference of the Breaker mech, front three-quarter, white background | Scenario, Gemini 3.1, 13 CU, with `art/boards-hardlight/ink-players-b.jpg` and `art/ink/canon/mechs.png` as references (asset_XQNsW5qHa5erV8ZB9HBViExg) |
| `breaker.glb` | Textured mesh of the Breaker, about 30k triangles, one 2048 JPEG texture with the ink shading baked in (no delighting) | Scenario, Tripo P2 image-to-3D from `breaker-ref.jpg`, 240 CU, about 2 min (asset_2BiesV5bZx9UGLE617ekw7er). Settings: pbr off, texture detailed, alignment original image, delight off, align image, face limit 30000, auto size |
| `breaker-mesh-thumb.jpg` | Scenario's render of the mesh (grey studio light, so the baked ink texture looks soft; the Unity outline pass supplies the ink lines) | Scenario thumbnail |
| `captures/` | Game view captures from the Unity PoC | The Remote Control session on kr0's PC |

Summary page with every capture: https://claude.ai/artifact/1Ks6Zm2BDsB3p2geeFAcWA

No Blender was used for the mesh. The GLB's generator string says Blender because Tripo exports through it server-side.

## Captures

1920x1080 game view captures from `InkPoc.unity`, staged with `InkPoc.InkDemo.Shot(...)`: `01-street-gameplay`, `02-aim-down-sights`, `03-jump-jet` and `04-heavy-strike` (procedural Breaker, to show its animation), `05a-closeup-scenario-mesh`, `05b-closeup-procedural`, `06-hud-timing-ring`, `07-netsight`, `08-plaza`, and the board side-by-sides `09-side-by-side-gameplay`, `10-side-by-side-netsight`, `11-side-by-side-breaker`. There's no clip: Unity Recorder isn't installed.
