# SailOut packs

All four are in kr0's Unity account (Package Manager > My Assets). None is in git: they are paid, under the standard Asset Store EULA (fine in a game, never redistribute the source files, never in a public repository), and large. Only our code, scene, materials and render assets are committed; they point at the packs by GUID, so the scene works once the packs are imported.

| Pack | Publisher | Store id | Folder | Size | State |
| --- | --- | --- | --- | --- | --- |
| Neon City Bundle | Daelonik Artworks | 315692 | `Assets/_DLNK/Neon City/BundleSource` | 1 MB | A pointer only: the bundle's four packs (Neon City, Neon Buildings, Neon High City, Neon Underground) are separate store items that must each be added to My Assets from the bundle's store page. Added to My Assets by kr0 and imported 2026-11-29 (`Assets/_DLNK/Neon City`, 4.3 GB with its expansions) |
| Neon Ads | Daelonik Artworks | 280240 | `Assets/_DLNK/Neon props - Ads` | 1.6 GB | Imported. Its demo street is built from Neon City prefabs, so the street shows only once Neon City is in |
| Flat Kit: Toon Shading and Water | Dustyroom | 143368 | `Assets/FlatKit` (+ its URP sub-package) | 160 MB | Imported |
| FRAME Project | LPSF | 404660 | `Assets/Frame_M_BW` | 586 MB | Already used by FrameMech; see `../FrameMech/SOURCES.md` |

## Shared copy (kr0 2026-12-03)

The packs and the built `SailOut/Levels` also live once in `~/Developer/Metr0niks-packs`; `npm run packs:link` symlinks them into any checkout (`tools/packs/README.md`). Restore from the Asset Store (below) only to rebuild the master.

## Restore in a checkout

With the Editor open on `unity/` (signed in), from the CLI:

```bash
unity command script eval 'SailOut.EditorTools.SoAssetStore.ListPurchases(); return 1;'   # writes Temp/sailout-store.txt
unity command script eval 'SailOut.EditorTools.SoAssetStore.Download(143368L, 280240L, 315692L); return 1;'
```

Downloads land in `~/.local/share/unity3d/Asset Store-5.x/<publisher>/`. Import each with `AssetDatabase.ImportPackage(path, false)`, then Flat Kit's `Assets/FlatKit/[Render Pipeline] Universal (URP).unitypackage`. Then run **Metr0niks/SailOut/Build Scene** (or `SoSceneBuilder.Build()`): it converts the pack materials and rebuilds `Scenes/SailOutLab.unity`.

## Daelonik's URP add-ons

The Neon City packs ship for the built-in renderer. Daelonik's URP add-ons are separate unitypackages on OneDrive, linked from each pack's page on dlnkworks.com (kr0 OK'd the download, 2026-11-29). They are applied over the base packs, after each base pack is imported: Neon City 1.3.3 URP Additive (Unity 6, 272 MB), Neon Buildings 1.0 URP (2021, 121 MB), Neon High City 1.0 URP (2021, 0.9 MB), Neon Underground 1.0 URP Additive (2022.3, 132 MB). On kr0-linux they are in `~/Downloads/dlnk-urp/`. To fetch them again: open each OneDrive link in a browser (a plain curl gets 403), then ask the share's `_api/v2.0/shares/u!<base64 link>/driveItem` for `@content.downloadUrl` and curl that.

## What the builder changes in the packs

Daelonik's screens and holograms use built-in ASE surface shaders that render pink in URP. `SoMaterials.ConvertPacks` moves them to `SailOut/NeonScreen` (same property names, so textures and colours carry over) and moves the packs' Standard and plain Lit materials to Flat Kit's Stylized Surface. It edits the imported pack materials in place; re-run it after re-importing a pack.
