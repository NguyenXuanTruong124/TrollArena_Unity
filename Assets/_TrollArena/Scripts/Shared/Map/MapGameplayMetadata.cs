using System;
using System.Collections.Generic;
using System.Linq;
using TrollArena.Shared.Player;
using TrollArena.Shared.Room;
using UnityEngine;

namespace TrollArena.Shared.Map
{
    [Serializable]
    public struct GiftAnchorEntry
    {
        public string AnchorId;
        public string ZoneName;
        public GiftSpawnTier Tier;
        public Transform Transform;
    }

    /// <summary>
    /// Authoritative runtime metadata for a Troll Arena gameplay map.
    /// Attached to the root of Winter_Map.prefab and Fire_Map.prefab.
    /// </summary>
    public class MapGameplayMetadata : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private MapId mapId = MapId.Winter;
        [SerializeField] private float fallKillY = -30f;
        [SerializeField] private Bounds playableBounds = new Bounds(new Vector3(10f, 15f, 55f), new Vector3(140f, 90f, 195f));

        [Header("Lighting / Atmosphere Override")]
        [SerializeField] private Material skyboxMaterial;
        [SerializeField] private bool enableFog = true;
        [SerializeField] private Color fogColor = new Color(0.12f, 0.16f, 0.28f, 1f);
        [SerializeField] private FogMode fogMode = FogMode.ExponentialSquared;
        [SerializeField] private float fogDensity = 0.0025f;

        [Header("Authoritative References (Auto-Resolved if Empty)")]
        [SerializeField] private Transform[] playerSpawns = Array.Empty<Transform>();
        [SerializeField] private Transform giftDistributionRoot;
        [SerializeField] private GameObject specialBoundVisual;
        [SerializeField] private GameObject[] specialBoundExtraVisuals = Array.Empty<GameObject>();
        [SerializeField] private Transform deliveryPoint;

        private readonly List<GiftAnchorEntry> giftAnchors = new List<GiftAnchorEntry>();
        private MapRegionVolume[] regionVolumes = Array.Empty<MapRegionVolume>();
        private FallRespawnZone[] hazardZones = Array.Empty<FallRespawnZone>();
        private bool initialized;

        public MapId MapId => mapId;
        public float FallKillY => fallKillY;
        public Bounds PlayableBounds => playableBounds;
        public Material SkyboxMaterial => skyboxMaterial;
        public bool EnableFog => enableFog;
        public Color FogColor => fogColor;
        public FogMode FogMode => fogMode;
        public float FogDensity => fogDensity;
        public GameObject SpecialBoundVisual => specialBoundVisual;
        public IReadOnlyList<GameObject> SpecialBoundExtraVisuals => specialBoundExtraVisuals;
        public Transform DeliveryPoint => deliveryPoint;

        public void SetSpecialBoundVisualActive(bool active)
        {
            if (specialBoundVisual != null)
                specialBoundVisual.SetActive(active);
            if (specialBoundExtraVisuals != null)
            {
                for (int i = 0; i < specialBoundExtraVisuals.Length; i++)
                {
                    if (specialBoundExtraVisuals[i] != null)
                        specialBoundExtraVisuals[i].SetActive(active);
                }
            }
        }

        public bool IsSpecialBoundVisualTransform(Transform t)
        {
            if (t == null) return false;
            if (specialBoundVisual != null && t.IsChildOf(specialBoundVisual.transform))
                return true;
            if (specialBoundExtraVisuals != null)
            {
                for (int i = 0; i < specialBoundExtraVisuals.Length; i++)
                {
                    if (specialBoundExtraVisuals[i] != null && t.IsChildOf(specialBoundExtraVisuals[i].transform))
                        return true;
                }
            }
            return false;
        }

        public void SetSpecialBoundExtraVisuals(GameObject[] extras)
        {
            specialBoundExtraVisuals = extras ?? Array.Empty<GameObject>();
        }

        public IReadOnlyList<Transform> PlayerSpawns
        {
            get { EnsureInitialized(); return playerSpawns; }
        }

        public IReadOnlyList<GiftAnchorEntry> GiftAnchors
        {
            get { EnsureInitialized(); return giftAnchors; }
        }

        public IReadOnlyList<MapRegionVolume> RegionVolumes
        {
            get { EnsureInitialized(); return regionVolumes; }
        }

        public IReadOnlyList<FallRespawnZone> HazardZones
        {
            get { EnsureInitialized(); return hazardZones; }
        }

        public void Configure(
            MapId id,
            float killY,
            Bounds bounds,
            Transform[] spawns,
            Transform giftRoot,
            GameObject specialVisual,
            Transform delivery,
            Material skybox,
            bool fog,
            Color fogCol,
            FogMode mode,
            float density)
        {
            mapId = id;
            fallKillY = killY;
            playableBounds = bounds;
            playerSpawns = spawns ?? Array.Empty<Transform>();
            giftDistributionRoot = giftRoot;
            specialBoundVisual = specialVisual;
            deliveryPoint = delivery;
            skyboxMaterial = skybox;
            enableFog = fog;
            fogColor = fogCol;
            fogMode = mode;
            fogDensity = density;
            initialized = false;
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;

            ResolvePlayerSpawnsIfEmpty();
            ResolveGiftAnchors();
            regionVolumes = GetComponentsInChildren<MapRegionVolume>(true);
            hazardZones = GetComponentsInChildren<FallRespawnZone>(true);
        }

        public void ApplyAtmosphere()
        {
            if (skyboxMaterial != null)
            {
                RenderSettings.skybox = skyboxMaterial;
            }
            RenderSettings.fog = enableFog;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogMode = fogMode;
            RenderSettings.fogDensity = fogDensity;
            DynamicGI.UpdateEnvironment();
        }

        /// <summary>
        /// Returns a deterministic spawn transform for FFA (slotIndex 0..3) or 2v2 (Team A: 0,1; Team B: 2,3).
        /// </summary>
        public Transform GetPlayerSpawn(int slotIndex, PlayerTeam team = PlayerTeam.NONE)
        {
            EnsureInitialized();
            if (playerSpawns == null || playerSpawns.Length == 0) return transform;

            int index;
            if (team == PlayerTeam.TEAM_A && playerSpawns.Length >= 4)
            {
                index = Mathf.Abs(slotIndex) % 2;
            }
            else if (team == PlayerTeam.TEAM_B && playerSpawns.Length >= 4)
            {
                index = 2 + (Mathf.Abs(slotIndex) % 2);
            }
            else
            {
                index = Mathf.Abs(slotIndex) % playerSpawns.Length;
            }

            return playerSpawns[index] != null ? playerSpawns[index] : transform;
        }

        public bool IsPointInHazard(Vector3 worldPoint)
        {
            EnsureInitialized();
            if (worldPoint.y < fallKillY) return true;

            foreach (MapRegionVolume vol in regionVolumes)
            {
                if (vol != null && vol.gameObject.activeInHierarchy &&
                    (vol.RegionType == PlayableRegionType.HAZARD || vol.RegionType == PlayableRegionType.NON_PLAYABLE) &&
                    vol.ContainsPoint(worldPoint))
                {
                    return true;
                }
            }

            foreach (FallRespawnZone hz in hazardZones)
            {
                if (hz == null || !hz.gameObject.activeInHierarchy) continue;
                Collider col = hz.GetComponent<Collider>();
                if (col != null && col.enabled && col.bounds.Contains(worldPoint))
                {
                    // Skip giant outer world bounds box that encompasses the entire map
                    if (col.bounds.size.x > 150f && col.bounds.size.z > 150f) continue;
                    return true;
                }
            }

            return false;
        }

        public bool IsPointSafeForDroppedGift(Vector3 worldPoint)
        {
            EnsureInitialized();
            if (!playableBounds.Contains(worldPoint)) return false;
            if (IsPointInHazard(worldPoint)) return false;

            foreach (MapRegionVolume vol in regionVolumes)
            {
                if (vol != null && vol.gameObject.activeInHierarchy && vol.ContainsPoint(worldPoint))
                {
                    if (!vol.AllowDroppedGifts) return false;
                }
            }
            return true;
        }

        private void ResolvePlayerSpawnsIfEmpty()
        {
            if (playerSpawns != null && playerSpawns.Length > 0 && playerSpawns.All(s => s != null))
                return;

            var found = new List<Transform>();
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Spawn_P", StringComparison.OrdinalIgnoreCase) ||
                    t.name.StartsWith("PlayerSpawn_", StringComparison.OrdinalIgnoreCase))
                {
                    found.Add(t);
                }
            }
            playerSpawns = found.OrderBy(t => t.name, StringComparer.Ordinal).ToArray();
        }

        private void ResolveGiftAnchors()
        {
            giftAnchors.Clear();
            Transform root = giftDistributionRoot;
            if (root == null)
            {
                root = GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name == "GiftDistribution");
                giftDistributionRoot = root;
            }
            if (root == null) return;

            foreach (Transform t in root.GetComponentsInChildren<Transform>(false))
            {
                if (!t.name.StartsWith("GS_", StringComparison.Ordinal)) continue;
                if (!t.gameObject.activeSelf) continue;

                GiftSpawnTier tier = t.name.IndexOf("SPECIAL", StringComparison.OrdinalIgnoreCase) >= 0
                    ? GiftSpawnTier.Special
                    : (t.name.Contains("_V_") ? GiftSpawnTier.Valuable : GiftSpawnTier.Common);

                string zone = t.parent != null ? t.parent.name : "Unknown";
                giftAnchors.Add(new GiftAnchorEntry
                {
                    AnchorId = t.name,
                    ZoneName = zone,
                    Tier = tier,
                    Transform = t
                });
            }

            giftAnchors.Sort((a, b) => string.Compare(a.AnchorId, b.AnchorId, StringComparison.Ordinal));
        }
    }
}
