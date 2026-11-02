using System.IO;
using NetPoc;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NetPoc.EditorTools
{
    /// Rebuilds the net POC's materials, mech prefab and scene from code, so the scene file is never edited by hand.
    /// Run from the menu or the CLI: `unity command eval --code 'NetPoc.EditorTools.NetPocSetup.Rebuild()'`.
    public static class NetPocSetup
    {
        const string Root = "Assets/Legacy/NetPoc";
        public const string ScenePath = "Assets/Legacy/Scenes/NetPoc.unity";

        [MenuItem("Metr0niks/Net POC/Rebuild scene and prefab")]
        public static void Rebuild()
        {
            Directory.CreateDirectory(Root + "/Materials");
            Directory.CreateDirectory(Root + "/Prefabs");
            var gunmetal = Mat("Gunmetal", "Universal Render Pipeline/Lit", new Color(0.34f, 0.36f, 0.4f), 0.35f);
            var paint = Mat("Paint", "Universal Render Pipeline/Lit", Color.white, 0.5f);
            var ground = Mat("Ground", "Universal Render Pipeline/Lit", new Color(0.15f, 0.16f, 0.19f), 0.15f);
            var glow = Mat("Glow", "Universal Render Pipeline/Unlit", new Color(0.35f, 0.4f, 0.55f), 0f);

            var mechGo = new GameObject("NetMech");
            mechGo.AddComponent<NetworkObject>();
            var nt = mechGo.AddComponent<NetworkTransform>();
            nt.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            nt.SyncPositionY = false;
            nt.SyncRotAngleX = false;
            nt.SyncRotAngleZ = false;
            nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = false;
            nt.Interpolate = true;
            mechGo.AddComponent<CharacterController>();
            mechGo.AddComponent<NetMech>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(mechGo, Root + "/Prefabs/NetMech.prefab");
            Object.DestroyImmediate(mechGo);

            // The match is spawned by the host when it starts (in-scene network objects need scene management).
            var matchGo = new GameObject("NetMatch");
            matchGo.AddComponent<NetworkObject>();
            matchGo.AddComponent<NetMatch>();
            var matchPrefab = PrefabUtility.SaveAsPrefabAsset(matchGo, Root + "/Prefabs/NetMatch.prefab");
            Object.DestroyImmediate(matchGo);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var nmGo = new GameObject("NetworkManager");
            var nm = nmGo.AddComponent<NetworkManager>();
            var transport = nmGo.AddComponent<UnityTransport>();
            nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                PlayerPrefab = prefab,
                ConnectionApproval = true,
                TickRate = 30,
                // One scene, loaded by every build, so there is no scene to sync.
                EnableSceneManagement = false,
            };
            // Prefabs a guest may be asked to spawn must be in a serialized list, or the guest silently skips them.
            var listPath = Root + "/Prefabs/NetPocPrefabs.asset";
            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(listPath);
            if (list == null)
            {
                list = ScriptableObject.CreateInstance<NetworkPrefabsList>();
                AssetDatabase.CreateAsset(list, listPath);
            }
            foreach (var p in new[] { prefab, matchPrefab })
                if (!list.Contains(p)) list.Add(new NetworkPrefab { Prefab = p });
            EditorUtility.SetDirty(list);
            nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(list);


            var boot = new GameObject("NetPocBoot").AddComponent<NetPocBoot>();
            boot.Gunmetal = gunmetal;
            boot.Paint = paint;
            boot.Ground = ground;
            boot.Glow = glow;
            boot.MatchPrefab = matchPrefab.GetComponent<NetworkObject>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("NETPOC setup: rebuilt " + ScenePath);
        }

        static Material Mat(string name, string shader, Color c, float smooth)
        {
            var path = $"{Root}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find(shader);
            m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
