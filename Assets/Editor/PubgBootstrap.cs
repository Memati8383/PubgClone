using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PubgClone.EditorTools
{
    /// <summary>
    /// One-shot project wiring: layers, physics, the player prefab and the match scene.
    /// Menu: PubgClone/Bootstrap Project. Also runnable headless through -executeMethod.
    /// </summary>
    public static class PubgBootstrap
    {
        private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
        private const string ScenePath = "Assets/Scenes/Match.unity";

        [MenuItem("PubgClone/Build Android")]
        public static void BuildAndroid()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/PubgClone.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[PubgBootstrap] android build: " + report.summary.result + " " + report.summary.totalSize);
        }

        [MenuItem("PubgClone/Build Android Dev")]
        public static void BuildAndroidDev()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/PubgClone_dev.apk",
                target = BuildTarget.Android,
                options = BuildOptions.Development
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[PubgBootstrap] android dev build: " + report.summary.result + " " + report.summary.totalSize);
        }

        [MenuItem("PubgClone/Build Windows Client")]
        public static void BuildWindows()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Windows/PubgClone.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[PubgBootstrap] windows build: " + report.summary.result);
        }

        [MenuItem("PubgClone/Bootstrap Project")]
        public static void Run()
        {
            EnsureLayers();
            EnsureFolders();
            EnsureDefaultMaterial();
            EnsureTerrainMaterial();
            var playerPrefab = BuildPlayerPrefab();
            BuildScene(playerPrefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PubgBootstrap] done: " + ScenePath);
        }

        // ---- Layers -------------------------------------------------------------------

        private static void EnsureLayers()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                Debug.LogError("[PubgBootstrap] TagManager.asset not found");
                return;
            }

            var so = new SerializedObject(assets[0]);
            var layers = so.FindProperty("layers");

            SetLayer(layers, GameInfo.LayerPlayerRoot, GameInfo.LayerNamePlayerRoot);
            SetLayer(layers, GameInfo.LayerHitbox, GameInfo.LayerNameHitbox);
            SetLayer(layers, GameInfo.LayerWorld, GameInfo.LayerNameWorld);
            SetLayer(layers, GameInfo.LayerLoot, GameInfo.LayerNameLoot);

            so.ApplyModifiedProperties();
        }

        private static void SetLayer(SerializedProperty layers, int index, string name)
        {
            if (layers == null || index >= layers.arraySize) return;
            var element = layers.GetArrayElementAtIndex(index);
            if (element.stringValue != name) element.stringValue = name;
        }

        // A material asset in Resources keeps URP/Lit inside the player build. Shader.Find alone
        // returns null in a built player when no asset references the shader.
        private static void EnsureDefaultMaterial()
        {
            const string path = "Assets/Resources/DefaultLit.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) { Debug.LogError("[PubgBootstrap] lit shader bulunamadi"); return; }

            var mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        // Same trick for the terrain shader: URP Terrain/Lit is only kept in the build when an
        // asset in Resources references it.
        private static void EnsureTerrainMaterial()
        {
            const string path = "Assets/Resources/DefaultTerrain.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;

            var shader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (shader == null) shader = Shader.Find("Nature/Terrain/Diffuse");
            if (shader == null) { Debug.LogError("[PubgBootstrap] terrain shader bulunamadi"); return; }

            var mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        }

        // ---- Player prefab ------------------------------------------------------------

        private static GameObject BuildPlayerPrefab()
        {
            var root = new GameObject("Player");
            root.layer = GameInfo.LayerPlayerRoot;

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.32f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 50f;

            var no = root.AddComponent<NetworkObject>();
            var nt = root.AddComponent<NetworkTransform>();
            nt.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            nt.Interpolate = true;
            nt.InLocalSpace = false;

            root.AddComponent<PlayerMotor>();
            root.AddComponent<PlayerCamera>();
            root.AddComponent<PlayerInventory>();
            root.AddComponent<PlayerNet>();
            root.AddComponent<WeaponController>();
            root.AddComponent<PlayerLocalDriver>();
            root.AddComponent<PlayerInteractor>();
            root.AddComponent<PlayerRevive>();
            root.AddComponent<BotBrain>();
            root.AddComponent<PlayerFlight>();
            root.AddComponent<ParachuteVisual>();

            var visual = root.AddComponent<CharacterVisual>();
            visual.IsBot = false;
            visual.BodyColor = new Color(0.35f, 0.45f, 0.30f, 1f);

            BuildHitbox(root.transform, "Head", HitZone.Head, new Vector3(0f, 1.62f, 0f), 0.15f, 0.15f);
            BuildHitbox(root.transform, "Torso", HitZone.Torso, new Vector3(0f, 1.05f, 0f), 0.55f, 0.62f);
            BuildHitbox(root.transform, "Legs", HitZone.Limb, new Vector3(0f, 0.45f, 0f), 0.55f, 0.9f);

            // Head box must not block the torso box; both are on Hitbox layer only.
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath) != null)
            {
                AssetDatabase.DeleteAsset(PlayerPrefabPath);
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            if (prefab == null) Debug.LogError("[PubgBootstrap] prefab save failed: " + PlayerPrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.Refresh();
            return prefab;
        }

        private static void BuildHitbox(Transform parent, string name, HitZone zone, Vector3 localPos, float width, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.layer = GameInfo.LayerHitbox;

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(width, height, 0.45f);
            col.isTrigger = true;

            var hb = go.AddComponent<Hitbox>();
            hb.Zone = zone;
        }

        // ---- Scene --------------------------------------------------------------------

        private static void BuildScene(GameObject playerPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.farClipPlane = 900f;
            cam.nearClipPlane = 0.08f;
            cam.fieldOfView = PlayerCamera.BaseFov;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 120f, 0f);

            var lightGo = new GameObject("Sun");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(48f, 35f, 0f);

            // NetworkManager must live alone: a GameObject with NetworkManager may not also
            // carry a NetworkObject anywhere under it (Unity refuses the scene otherwise).
            var netGo = new GameObject("Network");
            var manager = netGo.AddComponent<NetworkManager>();
            var transport = netGo.AddComponent<UnityTransport>();
            transport.SetConnectionData("127.0.0.1", 7777);
            var bootstrap = netGo.AddComponent<NetBootstrap>();

            // In-scene NetworkObjects live on their own root.
            var sysGo = new GameObject("NetworkSystems");
            sysGo.AddComponent<NetworkObject>();
            var director = sysGo.AddComponent<MatchDirector>();
            sysGo.AddComponent<ZoneController>();
            sysGo.AddComponent<FlightController>();
            sysGo.AddComponent<ProjectileSystem>();
            sysGo.AddComponent<LootSpawner>();
            sysGo.AddComponent<IslandGenerator>();

            manager.NetworkConfig.NetworkTransport = transport;
            bootstrap.Manager = manager;
            bootstrap.Transport = transport;
            manager.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = playerPrefab });
            // Scene management ON: the in-scene NetworkBehaviours (director, zone, loot) spawn
            // automatically when a client connects. With it off they stay unspawned and every
            // NetworkBehaviour call throws "no NetworkManager assigned".
            manager.NetworkConfig.EnableSceneManagement = true;
            manager.NetworkConfig.ConnectionApproval = false;
            manager.NetworkConfig.TickRate = 30;

            director.PlayerPrefab = playerPrefab;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(ScenePath, true)
            }.ToArray();
            AssetDatabase.SaveAssets();
        }
    }
}
