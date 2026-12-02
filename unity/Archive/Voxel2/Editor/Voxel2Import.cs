using UnityEditor;
using UnityEngine;

namespace Voxel2.EditorTools
{
    // Import settings for the shipped packs. Settings only: no model or texture file is ever edited.
    public class Voxel2Import : AssetPostprocessor
    {
        public const string PacksRoot = "Assets/Voxel2/Packs/";
        public const float PeopleScale = 0.43f;   // Dictators stand 4.2 voxel units: 4.2 * 0.43 = 1.8 m
        public const float MechScale = 1.48f;     // Mecha01 OBJ assembly is 4.4 units tall: 4.4 * 1.48 = 6.5 m (GDD-D72)

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(PacksRoot) || assetPath.Contains("/UnityPackages/")) return;   // unitypackages keep their shipped import settings
            var t = (TextureImporter)assetImporter;
            t.filterMode = FilterMode.Point;
            t.mipmapEnabled = false;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.wrapMode = TextureWrapMode.Clamp;
            t.sRGBTexture = !assetPath.Contains("Roughness");   // roughness is data, colour and emissive are colour
            t.npotScale = TextureImporterNPOTScale.None;
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(PacksRoot) || assetPath.Contains("/UnityPackages/")) return;   // unitypackages keep their shipped import settings
            var m = (ModelImporter)assetImporter;
            m.isReadable = false;
            m.materialImportMode = ModelImporterMaterialImportMode.None;   // views assign the pack texture
            m.importCameras = false;
            m.importLights = false;
            if (assetPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
            {
                m.globalScale = MechScale * 100f;   // the FBX carries a 0.01 unit scale of its own
                m.animationType = ModelImporterAnimationType.Generic;
                m.importAnimation = true;
            }
            else
            {
                m.globalScale = assetPath.Contains("/Mecha01_Deluxe/") ? MechScale : PeopleScale;
                m.importAnimation = false;
            }
        }
    }
}
