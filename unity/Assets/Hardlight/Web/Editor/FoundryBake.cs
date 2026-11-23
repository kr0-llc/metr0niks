using System.IO;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using UnityEditor;

namespace Hardlight.Web.Editor
{
    // The Foundry bake (design/plans/2026-11-23-foundry-authored-map.md, slice M2): writes Resources/Maps/foundry.json from
    // FoundryGen.Generate(DistrictProfile.FoundrySeed) through FoundryMapBake.Json (engine-free, so FoundryMapBakeTests re-bakes it and
    // compares bytes). Run it once; after that the file is the map and edits go into the file, not the generator.
    //
    //   Editor: Hardlight > Maps > Bake the Foundry map
    //   batch:  unity -batchmode -nographics -quit -projectPath unity -executeMethod Hardlight.Web.Editor.FoundryBake.Run
    public static class FoundryBake
    {
        public const string Path = "Assets/Hardlight/Resources/Maps/foundry.json";

        [MenuItem("Hardlight/Maps/Bake the Foundry map")]
        public static void Run()
        {
            string json = Write();
            AssetDatabase.ImportAsset(Path);
            UnityEngine.Debug.Log($"[Hardlight] baked {Path} from FoundryGen seed {DistrictProfile.FoundrySeed}: {json.Length} chars, map hash {AuthoredMap.Fnv(json):x16}");
        }

        /// <summary>Writes the file (LF line ends, no BOM) and returns its text; callable from a test.</summary>
        public static string Write(string path = Path)
        {
            string json = FoundryMapBake.Json(DistrictProfile.FoundrySeed);
            File.WriteAllText(path, json, new System.Text.UTF8Encoding(false));
            return json;
        }
    }
}
