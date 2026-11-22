using System;
using TrollArena.Shared.Map;
using TrollArena.Shared.Room;
using UnityEngine;

namespace TrollArena.Client.Map
{
    /// <summary>
    /// Instantiates the single developer-configured gameplay map (Winter or Fire) under MapRoot
    /// in GamePlay.unity without any map-selection UI or random selection.
    /// Ensures both maps are never simultaneously active.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameplayMapLoader : MonoBehaviour
    {
        public static GameplayMapLoader Instance { get; private set; }

        [SerializeField] private DeveloperMapConfig developerMapConfig;
        [SerializeField] private bool loadOnAwake = true;

        public GameObject ActiveMapInstance { get; private set; }
        public MapGameplayMetadata ActiveMapMetadata { get; private set; }
        public MapId ActiveMapId { get; private set; }
        public DeveloperMapConfig Config => developerMapConfig;

        public event Action<MapGameplayMetadata> MapLoaded;

        public void SetConfig(DeveloperMapConfig config)
        {
            developerMapConfig = config;
        }

        private void Awake()
        {
            Instance = this;
            if (loadOnAwake)
            {
                LoadConfiguredMap();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public MapGameplayMetadata LoadConfiguredMap()
        {
            if (developerMapConfig == null)
            {
                Debug.LogError("[GameplayMapLoader] DeveloperMapConfig is not assigned.");
                return null;
            }

            MapId targetMap = developerMapConfig.ResolveEffectiveMapId();
            return LoadMap(targetMap);
        }

        public MapGameplayMetadata LoadMap(MapId mapId)
        {
            if (developerMapConfig == null)
            {
                Debug.LogError("[GameplayMapLoader] Cannot load map: DeveloperMapConfig is null.");
                return null;
            }

            GameObject prefab = developerMapConfig.GetPrefabFor(mapId);
            if (prefab == null)
            {
                Debug.LogError($"[GameplayMapLoader] No map prefab configured for {mapId}.");
                return null;
            }

            ClearLoadedMap();

            ActiveMapInstance = Instantiate(prefab, transform);
            ActiveMapInstance.name = prefab.name;
            ActiveMapInstance.transform.localPosition = Vector3.zero;
            ActiveMapInstance.transform.localRotation = Quaternion.identity;
            ActiveMapInstance.transform.localScale = Vector3.one;

            ActiveMapId = mapId;
            ActiveMapMetadata = ActiveMapInstance.GetComponent<MapGameplayMetadata>();
            if (ActiveMapMetadata != null)
            {
                ActiveMapMetadata.EnsureInitialized();
                ActiveMapMetadata.ApplyAtmosphere();
            }
            else
            {
                Debug.LogWarning($"[GameplayMapLoader] Map prefab {prefab.name} is missing MapGameplayMetadata.");
            }

            Debug.Log($"[GameplayMapLoader] Loaded {mapId} ({prefab.name}) under {name}.");
            MapLoaded?.Invoke(ActiveMapMetadata);
            return ActiveMapMetadata;
        }

        public void ClearLoadedMap()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (Application.isPlaying)
                    Destroy(child.gameObject);
                else
                    DestroyImmediate(child.gameObject);
            }

            ActiveMapInstance = null;
            ActiveMapMetadata = null;
        }
    }
}
