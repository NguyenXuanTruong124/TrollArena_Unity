using System;
using System.Collections.Generic;
using System.Linq;
using TrollArena.Client.Gift;
using TrollArena.Client.Map;
using TrollArena.Client.UI;
using TrollArena.Shared.Gift;
using TrollArena.Shared.Map;
using TrollArena.Shared.Player;
using TrollArena.Shared.Result;
using TrollArena.Shared.Room;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TrollArena.Editor.MapIntegration
{
    public static class MapGameplayIntegrationBuilder
    {
        private const string WinterScenePath = "Assets/Scenes/Map_Winter_VNext_Pass2C_FinalHandoff_2026_11_21.unity";
        private const string FireScenePath = "Assets/TrollArena/Maps/Fire/Scenes/Map_Fire_V01_GiftSpawns_FinalHandoff_2026_11_21.unity";
        private const string WinterPrefabPath = "Assets/_TrollArena/Prefabs/Map/Winter_Map.prefab";
        private const string FirePrefabPath = "Assets/_TrollArena/Prefabs/Map/Fire_Map.prefab";
        private const string GameplayScenePath = "Assets/_TrollArena/Scenes/GamePlay/GamePlay.unity";
        private const string DeveloperMapConfigPath = "Assets/_TrollArena/Data/Maps/DeveloperMapConfig.asset";

        [MenuItem("TrollArena/Map Integration/Build & Wire Winter + Fire Gameplay Integration")]
        public static void RunFullIntegrationBuild()
        {
            Debug.Log("[MapGameplayIntegrationBuilder] Starting full Winter + Fire gameplay integration build...");

            ReadAtmosphereFromScene(WinterScenePath, out Material winterSky, out bool winterFog, out Color winterFogCol, out FogMode winterFogMode, out float winterFogDensity);
            ReadAtmosphereFromScene(FireScenePath, out Material fireSky, out bool fireFog, out Color fireFogCol, out FogMode fireFogMode, out float fireFogDensity);

            WireWinterPrefab(winterSky, winterFog, winterFogCol, winterFogMode, winterFogDensity);
            WireFirePrefab(fireSky, fireFog, fireFogCol, fireFogMode, fireFogDensity);
            CreateOrUpdateDeveloperMapConfig();
            EnsureGameplayMapControllerUsesFinalPrefabs();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MapGameplayIntegrationBuilder] Full Winter + Fire prefab metadata & GameplayMapController sync COMPLETE.");
        }

        private static void ReadAtmosphereFromScene(
            string scenePath,
            out Material skybox,
            out bool fog,
            out Color fogColor,
            out FogMode fogMode,
            out float fogDensity)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            skybox = RenderSettings.skybox;
            fog = RenderSettings.fog;
            fogColor = RenderSettings.fogColor;
            fogMode = RenderSettings.fogMode;
            fogDensity = RenderSettings.fogDensity;
            Debug.Log($"[MapGameplayIntegrationBuilder] Captured atmosphere from {scene.name}: skybox={(skybox != null ? skybox.name : "null")}, fog={fog}, fogDensity={fogDensity}");
        }

        private static void WireWinterPrefab(
            Material skybox,
            bool fog,
            Color fogColor,
            FogMode fogMode,
            float fogDensity)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(WinterPrefabPath);
            try
            {
                // 1. Ensure DeliveryTrigger_Placeholder has ClientDepositTrigger
                Transform deliveryTrigger = FindDeepChild(root.transform, "DeliveryTrigger_Placeholder");
                if (deliveryTrigger != null)
                {
                    if (deliveryTrigger.GetComponent<ClientDepositTrigger>() == null)
                        deliveryTrigger.gameObject.AddComponent<ClientDepositTrigger>();
                }
                else
                {
                    Debug.LogWarning("[MapGameplayIntegrationBuilder] Winter: DeliveryTrigger_Placeholder not found!");
                }

                // 2. Ensure Lake_Fall_Reset_Trigger has FallRespawnZone
                Transform lakeFall = FindDeepChild(root.transform, "Lake_Fall_Reset_Trigger");
                if (lakeFall != null)
                {
                    if (lakeFall.GetComponent<FallRespawnZone>() == null)
                        lakeFall.gameObject.AddComponent<FallRespawnZone>();
                }

                // 2b. Fix any non-URP/Built-in LOD materials on Ice_Platform* so far-distance LODs never render pink in URP
                int fixedLodMats = 0;
                foreach (LODGroup lodGroup in root.GetComponentsInChildren<LODGroup>(true))
                {
                    if (lodGroup.name.IndexOf("Ice_Platform", StringComparison.OrdinalIgnoreCase) < 0 &&
                        (lodGroup.transform.parent == null || lodGroup.transform.parent.name.IndexOf("Ice_Platform", StringComparison.OrdinalIgnoreCase) < 0))
                        continue;

                    LOD[] lods = lodGroup.GetLODs();
                    if (lods == null || lods.Length < 2) continue;

                    Material lod0Mat = null;
                    if (lods[0].renderers != null)
                    {
                        foreach (Renderer r0 in lods[0].renderers)
                        {
                            if (r0 != null && r0.sharedMaterial != null && r0.sharedMaterial.shader != null &&
                                r0.sharedMaterial.shader.name.StartsWith("Universal Render Pipeline", StringComparison.OrdinalIgnoreCase))
                            {
                                lod0Mat = r0.sharedMaterial;
                                break;
                            }
                        }
                    }

                    if (lod0Mat == null) continue;

                    for (int l = 1; l < lods.Length; l++)
                    {
                        if (lods[l].renderers == null) continue;
                        foreach (Renderer rl in lods[l].renderers)
                        {
                            if (rl == null) continue;
                            Material[] mats = rl.sharedMaterials;
                            bool changed = false;
                            for (int m = 0; m < mats.Length; m++)
                            {
                                if (mats[m] == null || mats[m].shader == null ||
                                    mats[m].shader.name == "Standard" ||
                                    mats[m].shader.name.StartsWith("Legacy Shaders/", StringComparison.OrdinalIgnoreCase) ||
                                    mats[m].shader.name == "Hidden/InternalErrorShader")
                                {
                                    mats[m] = lod0Mat;
                                    changed = true;
                                    fixedLodMats++;
                                }
                            }
                            if (changed) rl.sharedMaterials = mats;
                        }
                    }
                }
                if (fixedLodMats > 0)
                    Debug.Log($"[MapGameplayIntegrationBuilder] Replaced {fixedLodMats} non-URP LOD materials on Winter Ice_Platform* with URP LOD0 ice material.");

                // 3. Collect existing 4 authoritative player spawns (directly under PlayerSpawnRegion)
                Transform spawnRegion = FindDeepChild(root.transform, "PlayerSpawnRegion");
                Transform[] spawns;
                if (spawnRegion != null)
                {
                    spawns = spawnRegion.Cast<Transform>()
                        .Where(t => t.name.StartsWith("Spawn_P", StringComparison.OrdinalIgnoreCase))
                        .OrderBy(t => t.name, StringComparer.Ordinal)
                        .Take(4)
                        .ToArray();
                }
                else
                {
                    spawns = root.GetComponentsInChildren<Transform>(false)
                        .Where(t => t.name == "Spawn_P1" || t.name == "Spawn_P2" || t.name == "Spawn_P3" || t.name == "Spawn_P4")
                        .OrderBy(t => t.name, StringComparer.Ordinal)
                        .Take(4)
                        .ToArray();
                }

                // 4. Rebuild MapRegionVolumes under _GAMEPLAY
                Transform gameplayRoot = FindDeepChild(root.transform, "_GAMEPLAY") ?? root.transform;
                Transform regionsParent = RecreateChild(gameplayRoot, "MapRegionVolumes");

                AddRegion(regionsParent, "Region_Village_Safe", PlayableRegionType.SAFE_PLAYABLE, new Vector3(0f, 2f, -10f), new Vector3(48f, 14f, 34f));
                AddRegion(regionsParent, "Region_WestWorkshop_Safe", PlayableRegionType.SAFE_PLAYABLE, new Vector3(-34f, 8f, 52f), new Vector3(30f, 18f, 48f));
                AddRegion(regionsParent, "Region_EastRoute_Safe", PlayableRegionType.SAFE_PLAYABLE, new Vector3(38f, 6f, 48f), new Vector3(28f, 18f, 52f));
                AddRegion(regionsParent, "Region_Lake_Hazard", PlayableRegionType.HAZARD, new Vector3(14f, -2.0f, 64f), new Vector3(54f, 3.0f, 50f));
                AddRegion(regionsParent, "Region_MidLakeIce_HighRisk", PlayableRegionType.HIGH_RISK_PLAYABLE, new Vector3(18.86f, 0.5f, 65.0f), new Vector3(10f, 4f, 10f));
                AddRegion(regionsParent, "Region_ConflictRegion_Contested", PlayableRegionType.CONTESTED_PLAYABLE, new Vector3(6f, 10f, 92f), new Vector3(46f, 18f, 26f));
                AddRegion(regionsParent, "Region_AscentA_Transit", PlayableRegionType.TRANSIT_ONLY, new Vector3(-12f, 16f, 112f), new Vector3(22f, 18f, 28f));
                AddRegion(regionsParent, "Region_AscentB_Transit", PlayableRegionType.TRANSIT_ONLY, new Vector3(28f, 16f, 112f), new Vector3(22f, 18f, 28f));
                AddRegion(regionsParent, "Region_SummitDelivery_Contested", PlayableRegionType.CONTESTED_PLAYABLE, new Vector3(14f, 22f, 128f), new Vector3(32f, 18f, 26f));
                AddRegion(regionsParent, "Region_CaveSealed_NonPlayable", PlayableRegionType.NON_PLAYABLE, new Vector3(-42f, 6f, 22f), new Vector3(16f, 14f, 16f));

                // 5. Configure MapGameplayMetadata
                Transform giftRoot = FindDeepChild(root.transform, "GiftDistribution");
                MapGameplayMetadata meta = root.GetComponent<MapGameplayMetadata>() ?? root.AddComponent<MapGameplayMetadata>();
                meta.Configure(
                    id: MapId.Winter,
                    killY: -12f,
                    bounds: new Bounds(new Vector3(10f, 25f, 62f), new Vector3(140f, 100f, 200f)),
                    spawns: spawns,
                    giftRoot: giftRoot,
                    specialVisual: null,
                    delivery: deliveryTrigger,
                    skybox: skybox,
                    fog: fog,
                    fogCol: fogColor,
                    mode: fogMode,
                    density: fogDensity);

                EditorUtility.SetDirty(root);
                PrefabUtility.SaveAsPrefabAsset(root, WinterPrefabPath);
                Debug.Log($"[MapGameplayIntegrationBuilder] Wired Winter_Map.prefab: Spawns={spawns.Length}, GiftAnchors={meta.GiftAnchors.Count}, Regions={meta.RegionVolumes.Count}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireFirePrefab(
            Material skybox,
            bool fog,
            Color fogColor,
            FogMode fogMode,
            float fogDensity)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(FirePrefabPath);
            try
            {
                Transform gameplayRoot = FindDeepChild(root.transform, "_GAMEPLAY");
                if (gameplayRoot == null)
                {
                    var go = new GameObject("_GAMEPLAY");
                    go.transform.SetParent(root.transform, false);
                    gameplayRoot = go.transform;
                }

                // 1. Add 4 physics-validated Player Spawns facing the central Star Platform
                Transform spawnsParent = RecreateChild(gameplayRoot, "PlayerSpawns");
                Vector3 centerFocus = new Vector3(130.812f, 17.571f, 11.542f);
                Vector3[] spawnPositions =
                {
                    new Vector3(95.00f, 14.765f, 5.00f),    // Team A - West
                    new Vector3(99.00f, 14.365f, 33.00f),   // Team A - NW
                    new Vector3(127.00f, 14.365f, -19.00f), // Team B - South
                    new Vector3(151.00f, 14.765f, -27.00f)  // Team B - SE
                };

                var spawnTransforms = new Transform[spawnPositions.Length];
                for (int i = 0; i < spawnPositions.Length; i++)
                {
                    var sp = new GameObject($"PlayerSpawn_0{i + 1}");
                    sp.transform.SetParent(spawnsParent, false);
                    sp.transform.position = spawnPositions[i];
                    Vector3 lookDir = centerFocus - spawnPositions[i];
                    lookDir.y = 0f;
                    if (lookDir.sqrMagnitude > 0.01f)
                        sp.transform.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
                    spawnTransforms[i] = sp.transform;
                }

                // 2. Add Fire_DeliveryTrigger on open front plaza of PlatformStar_001
                Transform delivery = RecreateChild(gameplayRoot, "Fire_DeliveryTrigger");
                delivery.position = new Vector3(126.0f, 17.6f, 6.0f);
                SphereCollider deliveryCol = delivery.gameObject.AddComponent<SphereCollider>();
                deliveryCol.isTrigger = true;
                deliveryCol.radius = 4.5f;
                delivery.gameObject.AddComponent<ClientDepositTrigger>();

                // 3. Add Lava & OutOfBounds Hazard Triggers
                Transform hazardsParent = RecreateChild(gameplayRoot, "Hazards");

                Transform lavaTrig = new GameObject("Lava_Hazard_Trigger").transform;
                lavaTrig.SetParent(hazardsParent, false);
                lavaTrig.position = new Vector3(125f, 9.5f, 5f);
                BoxCollider lavaBox = lavaTrig.gameObject.AddComponent<BoxCollider>();
                lavaBox.isTrigger = true;
                lavaBox.size = new Vector3(170f, 4.0f, 170f);
                lavaTrig.gameObject.AddComponent<FallRespawnZone>();

                Transform oobTrig = new GameObject("World_OutOfBounds_Trigger").transform;
                oobTrig.SetParent(hazardsParent, false);
                oobTrig.position = new Vector3(125f, -15f, 5f);
                BoxCollider oobBox = oobTrig.gameObject.AddComponent<BoxCollider>();
                oobBox.isTrigger = true;
                oobBox.size = new Vector3(320f, 10f, 320f);
                oobTrig.gameObject.AddComponent<FallRespawnZone>();

                // 4. Add MapRegionVolumes
                Transform regionsParent = RecreateChild(gameplayRoot, "MapRegionVolumes");
                AddRegion(regionsParent, "Region_WestPlatforms_Safe", PlayableRegionType.SAFE_PLAYABLE, new Vector3(98f, 16f, 18f), new Vector3(28f, 10f, 46f));
                AddRegion(regionsParent, "Region_SouthPlatforms_Safe", PlayableRegionType.SAFE_PLAYABLE, new Vector3(136f, 16f, -22f), new Vector3(48f, 10f, 24f));
                AddRegion(regionsParent, "Region_EastPlatforms_Contested", PlayableRegionType.CONTESTED_PLAYABLE, new Vector3(156f, 17f, 14f), new Vector3(28f, 10f, 42f));
                AddRegion(regionsParent, "Region_NorthPlatforms_Contested", PlayableRegionType.CONTESTED_PLAYABLE, new Vector3(130f, 17f, 42f), new Vector3(44f, 10f, 24f));
                AddRegion(regionsParent, "Region_CentralStar_HighRisk", PlayableRegionType.HIGH_RISK_PLAYABLE, new Vector3(130.8f, 18.5f, 11.5f), new Vector3(22f, 8f, 22f));
                AddRegion(regionsParent, "Region_Lava_Hazard", PlayableRegionType.HAZARD, new Vector3(125f, 9.5f, 5f), new Vector3(170f, 4.0f, 170f));

                // 5. Bind Special Visual (ChestBig_001 + nearby Lid_002) & MapGameplayMetadata
                Transform chestVisual = FindDeepChild(root.transform, "ChestBig_001");
                Transform giftRoot = FindDeepChild(root.transform, "GiftDistribution");
                Vector3 fireSpecialPos = new Vector3(130.812f, 17.571f, 11.542f);
                GameObject[] extraSpecialVisuals = root.GetComponentsInChildren<Transform>(true)
                    .Where(t => t != chestVisual &&
                                t.name.IndexOf("Lid_002", StringComparison.OrdinalIgnoreCase) >= 0 &&
                                Vector3.Distance(t.position, fireSpecialPos) < 3.0f)
                    .Select(t => t.gameObject)
                    .ToArray();

                MapGameplayMetadata meta = root.GetComponent<MapGameplayMetadata>() ?? root.AddComponent<MapGameplayMetadata>();
                meta.Configure(
                    id: MapId.Arena,
                    killY: 11.5f,
                    bounds: new Bounds(new Vector3(128f, 20f, 8f), new Vector3(150f, 60f, 150f)),
                    spawns: spawnTransforms,
                    giftRoot: giftRoot,
                    specialVisual: chestVisual != null ? chestVisual.gameObject : null,
                    delivery: delivery,
                    skybox: skybox,
                    fog: fog,
                    fogCol: fogColor,
                    mode: fogMode,
                    density: fogDensity);
                meta.SetSpecialBoundExtraVisuals(extraSpecialVisuals);

                EditorUtility.SetDirty(root);
                PrefabUtility.SaveAsPrefabAsset(root, FirePrefabPath);
                Debug.Log($"[MapGameplayIntegrationBuilder] Wired Fire_Map.prefab: Spawns={spawnTransforms.Length}, GiftAnchors={meta.GiftAnchors.Count}, SpecialVisual={(chestVisual != null ? chestVisual.name : "null")}, Regions={meta.RegionVolumes.Count}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static DeveloperMapConfig CreateOrUpdateDeveloperMapConfig()
        {
            string dir = System.IO.Path.GetDirectoryName(DeveloperMapConfigPath);
            if (!AssetDatabase.IsValidFolder(dir))
            {
                if (!AssetDatabase.IsValidFolder("Assets/_TrollArena/Data"))
                    AssetDatabase.CreateFolder("Assets/_TrollArena", "Data");
                AssetDatabase.CreateFolder("Assets/_TrollArena/Data", "Maps");
            }

            DeveloperMapConfig config = AssetDatabase.LoadAssetAtPath<DeveloperMapConfig>(DeveloperMapConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<DeveloperMapConfig>();
                AssetDatabase.CreateAsset(config, DeveloperMapConfigPath);
            }

            GameObject winterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WinterPrefabPath);
            GameObject firePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FirePrefabPath);
            config.SetMapPrefabs(winterPrefab, firePrefab);
            EditorUtility.SetDirty(config);
            Debug.Log($"[MapGameplayIntegrationBuilder] Configured {DeveloperMapConfigPath} (Default={config.SelectedMap})");
            return config;
        }

        private static void EnsureGameplayMapControllerUsesFinalPrefabs()
        {
            Scene scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            TrollArena.Client.Gameplay.GameplayMapController ctrl =
                UnityEngine.Object.FindFirstObjectByType<TrollArena.Client.Gameplay.GameplayMapController>(FindObjectsInactive.Include);
            if (ctrl == null)
            {
                Debug.LogWarning("[MapGameplayIntegrationBuilder] GameplayMapController not found in GamePlay.unity.");
                return;
            }

            var so = new SerializedObject(ctrl);
            SerializedProperty winterProp = so.FindProperty("winterMap");
            SerializedProperty arenaProp = so.FindProperty("arenaMap");

            GameObject winterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WinterPrefabPath);
            GameObject firePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FirePrefabPath);

            GameObject curWinter = winterProp.objectReferenceValue as GameObject;
            if (curWinter == null || curWinter.GetComponent<MapGameplayMetadata>() == null ||
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(curWinter) != WinterPrefabPath)
            {
                Transform parent = curWinter != null ? curWinter.transform.parent : null;
                if (curWinter != null) UnityEngine.Object.DestroyImmediate(curWinter);
                GameObject newWinter = (GameObject)PrefabUtility.InstantiatePrefab(winterPrefab, scene);
                if (parent != null) newWinter.transform.SetParent(parent, false);
                newWinter.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                newWinter.SetActive(false);
                winterProp.objectReferenceValue = newWinter;
                Debug.Log("[MapGameplayIntegrationBuilder] Bound GameplayMapController.winterMap -> final Winter_Map.prefab.");
            }

            GameObject curArena = arenaProp.objectReferenceValue as GameObject;
            if (curArena == null || curArena.GetComponent<MapGameplayMetadata>() == null ||
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(curArena) != FirePrefabPath)
            {
                Transform parent = curArena != null ? curArena.transform.parent : null;
                if (curArena != null) UnityEngine.Object.DestroyImmediate(curArena);
                GameObject newArena = (GameObject)PrefabUtility.InstantiatePrefab(firePrefab, scene);
                if (parent != null) newArena.transform.SetParent(parent, false);
                newArena.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                newArena.SetActive(false);
                arenaProp.objectReferenceValue = newArena;
                Debug.Log("[MapGameplayIntegrationBuilder] Bound GameplayMapController.arenaMap -> final Fire_Map.prefab.");
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ctrl);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void WireGameplayScene(DeveloperMapConfig config)
        {
            Scene scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            // 1. Remove legacy static Map instance if present
            GameObject[] roots = scene.GetRootGameObjects();
            foreach (GameObject r in roots)
            {
                if (r.name == "Map" && PrefabUtility.GetCorrespondingObjectFromSource(r) != null)
                {
                    Debug.Log("[MapGameplayIntegrationBuilder] Removing legacy static Map prefab instance from GamePlay.unity.");
                    UnityEngine.Object.DestroyImmediate(r);
                }
            }

            // 2. Create or reuse MapRoot with GameplayMapLoader
            GameObject mapRoot = GameObject.Find("MapRoot");
            if (mapRoot == null)
            {
                mapRoot = new GameObject("MapRoot");
            }
            mapRoot.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            GameplayMapLoader loader = mapRoot.GetComponent<GameplayMapLoader>() ?? mapRoot.AddComponent<GameplayMapLoader>();
            loader.SetConfig(config);
            EditorUtility.SetDirty(loader);

            // 3. Wire MatchResultUI.map & GameplayCountdownUI.map -> MapRoot
            MatchResultUI matchResultUi = UnityEngine.Object.FindFirstObjectByType<MatchResultUI>(FindObjectsInactive.Include);
            if (matchResultUi != null)
            {
                var so = new SerializedObject(matchResultUi);
                SerializedProperty mapProp = so.FindProperty("map");
                if (mapProp != null)
                {
                    mapProp.objectReferenceValue = mapRoot;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(matchResultUi);
                    Debug.Log("[MapGameplayIntegrationBuilder] Wired MatchResultUI.map -> MapRoot.");
                }
            }

            GameplayCountdownUI countdownUi = UnityEngine.Object.FindFirstObjectByType<GameplayCountdownUI>(FindObjectsInactive.Include);
            if (countdownUi != null)
            {
                var so = new SerializedObject(countdownUi);
                SerializedProperty mapProp = so.FindProperty("map");
                if (mapProp != null)
                {
                    mapProp.objectReferenceValue = mapRoot;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(countdownUi);
                    Debug.Log("[MapGameplayIntegrationBuilder] Wired GameplayCountdownUI.map -> MapRoot.");
                }
            }

            // 4. Create or reuse MapGameplaySystems (ScoringGiftCatalog + ServerMapGiftSpawner + LocalMapMatchHarness)
            GameObject sysObj = GameObject.Find("MapGameplaySystems");
            if (sysObj == null)
            {
                sysObj = new GameObject("MapGameplaySystems");
            }

            ScoringGiftCatalog catalog = sysObj.GetComponent<ScoringGiftCatalog>() ?? sysObj.AddComponent<ScoringGiftCatalog>();
            ScoringGiftData[] allGiftData = new[]
            {
                "Assets/_TrollArena/Data/Gifts/EducationBook.asset",
                "Assets/_TrollArena/Data/Gifts/NotebookPackage.asset",
                "Assets/_TrollArena/Data/Gifts/WinterClothesBox.asset",
                "Assets/_TrollArena/Data/Gifts/Toy.asset",
                "Assets/_TrollArena/Data/Gifts/Food.asset",
                "Assets/_TrollArena/Data/Gifts/MedicalSupplies.asset"
            }
            .Select(p => AssetDatabase.LoadAssetAtPath<ScoringGiftData>(p))
            .Where(a => a != null)
            .ToArray();

            var catSo = new SerializedObject(catalog);
            SerializedProperty listProp = catSo.FindProperty("giftDataList");
            if (listProp != null)
            {
                listProp.arraySize = allGiftData.Length;
                for (int i = 0; i < allGiftData.Length; i++)
                    listProp.GetArrayElementAtIndex(i).objectReferenceValue = allGiftData[i];
                catSo.ApplyModifiedPropertiesWithoutUndo();
            }

            ServerMapGiftSpawner spawner = sysObj.GetComponent<ServerMapGiftSpawner>() ?? sysObj.AddComponent<ServerMapGiftSpawner>();
            var bindings = new[]
            {
                MakeBinding(ScoringGiftType.EDUCATION_BOOK, "Assets/_TrollArena/Prefabs/Network/EducationBook.prefab"),
                MakeBinding(ScoringGiftType.NOTEBOOK_PACKAGE, "Assets/_TrollArena/Prefabs/Network/NotebookPackage.prefab"),
                MakeBinding(ScoringGiftType.WINTER_CLOTHES_BOX, "Assets/_TrollArena/Prefabs/Network/WinterClothesBox.prefab"),
                MakeBinding(ScoringGiftType.TOY, "Assets/_TrollArena/Prefabs/Network/Toy.prefab"),
                MakeBinding(ScoringGiftType.FOOD, "Assets/_TrollArena/Prefabs/Network/Food.prefab"),
                MakeBinding(ScoringGiftType.MEDICAL_SUPPLIES, "Assets/_TrollArena/Prefabs/Network/MedicalSupplies.prefab")
            };
            NetworkScoringGift fallbackPrefab = LoadNetworkGift("Assets/_TrollArena/Prefabs/Network/ScoringGift.prefab");
            spawner.ConfigureReferences(config, catalog, bindings, fallbackPrefab);
            EditorUtility.SetDirty(spawner);

            LocalMapMatchHarness harness = sysObj.GetComponent<LocalMapMatchHarness>() ?? sysObj.AddComponent<LocalMapMatchHarness>();
            GiftNetworkBridge giftBridgePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TrollArena/Prefabs/Network/GiftNetwork.prefab")?.GetComponent<GiftNetworkBridge>();
            MatchResultNetworkBridge resultBridgePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TrollArena/Prefabs/Network/MatchResultNetworkBridge.prefab")?.GetComponent<MatchResultNetworkBridge>();
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TrollArena/Prefabs/Network/NetworkPlayer.prefab");
            Unity.Netcode.NetworkPrefabsList prefabsList = AssetDatabase.LoadAssetAtPath<Unity.Netcode.NetworkPrefabsList>("Assets/_TrollArena/Prefabs/Network/NetworkPrefabsList.asset");
            harness.Configure(loader, spawner, giftBridgePrefab, resultBridgePrefab, playerPrefab, prefabsList);
            EditorUtility.SetDirty(harness);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[MapGameplayIntegrationBuilder] Saved GamePlay.unity cleanly.");
        }

        private static ServerMapGiftSpawner.GiftPrefabBinding MakeBinding(ScoringGiftType type, string prefabPath)
        {
            return new ServerMapGiftSpawner.GiftPrefabBinding
            {
                GiftType = type,
                Prefab = LoadNetworkGift(prefabPath)
            };
        }

        private static NetworkScoringGift LoadNetworkGift(string prefabPath)
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            return go != null ? go.GetComponent<NetworkScoringGift>() : null;
        }

        private static void AddRegion(Transform parent, string name, PlayableRegionType type, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            MapRegionVolume vol = go.AddComponent<MapRegionVolume>();
            bool allowCommon = type == PlayableRegionType.SAFE_PLAYABLE || type == PlayableRegionType.CONTESTED_PLAYABLE;
            bool allowValuable = type == PlayableRegionType.CONTESTED_PLAYABLE || type == PlayableRegionType.HIGH_RISK_PLAYABLE;
            bool allowSpecial = type == PlayableRegionType.HIGH_RISK_PLAYABLE;
            bool allowDrops = type == PlayableRegionType.SAFE_PLAYABLE || type == PlayableRegionType.CONTESTED_PLAYABLE || type == PlayableRegionType.TRANSIT_ONLY;
            vol.Configure(name, type, size, allowCommon, allowValuable, allowSpecial, allowDrops);
        }

        private static Transform RecreateChild(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null)
                UnityEngine.Object.DestroyImmediate(existing.gameObject);

            var go = new GameObject(childName);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static Transform FindDeepChild(Transform parent, string targetName)
        {
            if (parent.name == targetName) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = FindDeepChild(parent.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
