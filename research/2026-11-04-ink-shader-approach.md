# Ink shader approach: references from kr0 (4 November 2026)

kr0 wants the Hardlight look closer to the canon ink art: "a Jet Set Radio like shader look but with our ink aesthetic." These are the references kr0 gave the tech-artist agent. They are inputs, not rules; `art/style/hardlight-ink.md` and the canon art win where they differ.

## It's All Over (r/Unity3D, "Here's how the comic book style is done in my game")

Post: https://www.reddit.com/r/Unity3D/comments/1k9rlyc/ (text pasted by kr0; Reddit blocks automated reads). Game: https://store.steampowered.com/app/3295340/Its_All_Over/. Built with Shader Graph plus a little HLSL:

1. Toon shade everything with ramp textures.
2. A crosshatch texture on shadows, and a mirrored version on SSAO.
3. Outlines as a fullscreen renderer feature from world depth and normals. Free shaders: https://www.reddit.com/r/Unity3D/comments/1k96py2/free_outline_shaders_for_unity_6_from_my_project/
4. Procedural shaders for random dots, lines and "splats of colour", plus a few diffuse textures.
5. Extra lights for night time and VFX.

## Very wide outlines (Ben Golus)

https://bgolus.medium.com/the-quest-for-very-wide-outlines-ba82ed442cd9. Compares outline methods (inverted hull, brute-force blur or dilate, jump flood) and shows the jump flood algorithm gives thick, even silhouette outlines at near-constant cost whatever the width. This is the route to heavy brush silhouettes around mechs without hull artefacts.

## Jet Set Radio as a direction

What kr0 means to borrow: bold flat colour blocks, two-band cel shading, thick black silhouette lines that stay readable at speed, graffiti energy. What stays ours: cream paper, watercolour wash, wobbly hand ink, crew pink/cyan vs government red.
