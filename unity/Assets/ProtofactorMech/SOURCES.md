# ProtofactorMech pack

| Pack | Author | Source | Licence | Added |
| --- | --- | --- | --- | --- |
| SCI FI: Quadraped Mech (`Assets/Protofactor/`) | ProtoFactor Inc | https://assetstore.unity.com/packages/package/187020 (kr0 bought it; My Assets, product 187020) | Standard Unity Asset Store EULA. Fine to use in a game; do not redistribute the source files, so never put them in a public repository | 2026-11-06 |

**The pack is not in git.** It is 350 MB, mostly 4K textures, so `unity/Assets/Protofactor/` is in `.gitignore`. Only our scene, controller, materials and code are committed. They point at the pack by GUID, so the scene works once the pack is in place.

To restore it in a checkout: start Unity Hub first, then open the Editor, then Package Manager > My Assets > SCI FI: Quadraped Mech > Download > Import. The download sits in `%APPDATA%\Unity\Asset Store-5.x\PROTOFACTOR INC\`. Keep the pack at `Assets/Protofactor/`. If a checkout already has the download, a `.unitypackage` is a tar.gz of guid folders: unpacking it and copying each `asset` and `asset.meta` to its `pathname` is the same as importing it. `AssetDatabase.ImportPackage` from the `unity` CLI hung the Editor on 2026-11-06, so do not script that call.

If the pack lands in a checkout that already imported the scene, the mech shows but `PfMech.controller` keeps an empty clip list and Play throws KeyNotFoundException on `Activate`: run Build Scene once there, or reassign the states' motions and save the controller.

The menu Metr0niks/ProtofactorMech/Build Scene rebuilds the scene and controller. The scripts reuse the FrameMech runtime (`FmCamera`, `FmTarget`, `FmShell`, `FmBlast`, `FmInk`), so keep `Assets/FrameMech/Runtime` while this scene lives.
