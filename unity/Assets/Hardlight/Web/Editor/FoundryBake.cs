using System.IO;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using UnityEditor;

namespace Hardlight.Web.Editor
{
    // The Foundry bake (design/plans/2026-11-23-foundry-authored-map.md, slice M2) wrote Resources/Maps/foundry.json once from
    // FoundryGen.Generate(DistrictProfile.FoundrySeed) through FoundryMapBake.Json. Since slice M4 (the Convoy lane) the file is hand-authored
    // and the bake is archived: a re-bake would erase M4, so the menu and the batch entry refuse to write the map and say why. Write takes an
    // explicit path for a scratch bake (never the map's own path).
    //
    //   Editor: Hardlight > Maps > Bake the Foundry map (refuses)
    //   batch:  unity -batchmode -nographics -quit -projectPath unity -executeMethod Hardlight.Web.Editor.FoundryBake.Run (refuses)
    public static class FoundryBake
    {
        public const string Path = "Assets/Hardlight/Resources/Maps/foundry.json";
        public const string Refusal = "[Hardlight] foundry.json is hand-authored since M4; the bake is archived (design/plans/2026-11-23-foundry-m4-lane-edits.md). Nothing written.";

        [MenuItem("Hardlight/Maps/Bake the Foundry map")]
        public static void Run()
        {
            UnityEngine.Debug.LogWarning(Refusal);
        }

        /// <summary>Writes the generator's bake (LF line ends, no BOM) to a scratch path and returns its text; refuses the map's own path.</summary>
        public static string Write(string path)
        {
            if (System.IO.Path.GetFullPath(path) == System.IO.Path.GetFullPath(Path)) { UnityEngine.Debug.LogWarning(Refusal); return null; }
            string json = FoundryMapBake.Json(DistrictProfile.FoundrySeed);
            File.WriteAllText(path, json, new System.Text.UTF8Encoding(false));
            return json;
        }
    }
}
