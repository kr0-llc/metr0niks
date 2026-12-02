# FrameMech pack

| Pack | Author | Source | Licence | Added |
| --- | --- | --- | --- | --- |
| FRAME Project (`Assets/Frame_M_BW/`) | LPSF | https://assetstore.unity.com/packages/package/404660 (kr0 bought it; My Assets, product 404660) | Standard Unity Asset Store EULA: the pack ships no licence of its own (`FRAME_Readme_EN.pdf` only welcomes add-ons). Fine to use in a game; do not redistribute the source files, so never put them in a public repository | 2026-11-06 |

**The pack is not in git.** It is 586 MB without its Bonus zips, and `Frame_Basic_Animations_Pack_1.fbx` is 258 MB, over GitHub's 100 MB file limit, so `unity/Assets/Frame_M_BW/` is in `.gitignore`. Only our scene, controller and code are committed. They point at the pack by GUID, so the scene works once the pack is imported.

To restore it in a checkout: start Unity Hub first, then open the Editor, then Package Manager > My Assets > FRAME Project > Download > Import, unticking `Bonus` (1 GB of Blender and Substance sources). The download sits in `%APPDATA%\Unity\Asset Store-5.x\LPSF\`. Keep the pack at `Assets/Frame_M_BW/`. The menu Metr0niks/FrameMech/Build Scene rebuilds the scene and controller.
