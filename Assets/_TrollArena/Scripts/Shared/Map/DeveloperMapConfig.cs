using System;
using TrollArena.Shared.Room;
using UnityEngine;

namespace TrollArena.Shared.Map
{
    /// <summary>
    /// Developer/test configuration for selecting the active gameplay map (Winter or Fire)
    /// and configuring gift spawn/drop balance parameters without adding any map-selection UI.
    /// </summary>
    [CreateAssetMenu(
        fileName = "DeveloperMapConfig",
        menuName = "TrollArena/Map/Developer Map Config"
    )]
    public class DeveloperMapConfig : ScriptableObject
    {
        [Header("Developer Map Selection (No UI)")]
        [SerializeField] private MapId selectedMap = MapId.Winter;
        [SerializeField] private bool allowCommandLineOverride = true;

        [Header("Authoritative Map Prefabs")]
        [SerializeField] private GameObject winterMapPrefab;
        [SerializeField] private GameObject fireMapPrefab;

        [Header("Gift Spawning Configuration (Testing Defaults — Configurable)")]
        [Min(1)] [SerializeField] private int maxSimultaneousCommonGifts = 6;
        [Min(1)] [SerializeField] private int maxSimultaneousValuableGifts = 3;
        [SerializeField] private bool guaranteeSingleSpecialGift = true;
        [Min(1f)] [SerializeField] private float giftRespawnDelaySeconds = 12f;
        [Range(0.1f, 2f)] [SerializeField] private float commonSpawnWeight = 1.0f;
        [Range(0.1f, 2f)] [SerializeField] private float valuableSpawnWeight = 0.65f;

        [Header("Combat Gift Drop Configuration (Testing Defaults — Configurable)")]
        [Tooltip("Drop chance for low-value gifts (baseScore <= 15). Never 0% for any tier.")]
        [Range(0.05f, 1f)] [SerializeField] private float commonDropChance = 0.75f;
        [Tooltip("Drop chance for mid/valuable gifts (baseScore 16..25).")]
        [Range(0.05f, 1f)] [SerializeField] private float valuableDropChance = 0.45f;
        [Tooltip("Drop chance for high-value/special gifts (baseScore > 25). Never fully protected.")]
        [Range(0.05f, 1f)] [SerializeField] private float specialDropChance = 0.25f;

        public MapId SelectedMap => selectedMap;
        public GameObject WinterMapPrefab => winterMapPrefab;
        public GameObject FireMapPrefab => fireMapPrefab;

        public int MaxSimultaneousCommonGifts => maxSimultaneousCommonGifts;
        public int MaxSimultaneousValuableGifts => maxSimultaneousValuableGifts;
        public bool GuaranteeSingleSpecialGift => guaranteeSingleSpecialGift;
        public float GiftRespawnDelaySeconds => giftRespawnDelaySeconds;
        public float CommonSpawnWeight => commonSpawnWeight;
        public float ValuableSpawnWeight => valuableSpawnWeight;

        public float CommonDropChance => commonDropChance;
        public float ValuableDropChance => valuableDropChance;
        public float SpecialDropChance => specialDropChance;

        public MapId ResolveEffectiveMapId()
        {
            if (allowCommandLineOverride)
            {
                string[] args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i].Equals("-map=winter", StringComparison.OrdinalIgnoreCase) ||
                        (args[i].Equals("-map", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length && args[i + 1].Equals("winter", StringComparison.OrdinalIgnoreCase)))
                    {
                        return MapId.Winter;
                    }
                    if (args[i].Equals("-map=fire", StringComparison.OrdinalIgnoreCase) ||
                        args[i].Equals("-map=arena", StringComparison.OrdinalIgnoreCase) ||
                        (args[i].Equals("-map", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length &&
                         (args[i + 1].Equals("fire", StringComparison.OrdinalIgnoreCase) || args[i + 1].Equals("arena", StringComparison.OrdinalIgnoreCase))))
                    {
                        return MapId.Arena;
                    }
                }
            }
            return selectedMap;
        }

        public GameObject GetPrefabFor(MapId mapId)
        {
            return mapId == MapId.Arena ? fireMapPrefab : winterMapPrefab;
        }

        public float GetDropChanceForScore(int baseScore)
        {
            if (baseScore > 25) return specialDropChance;
            if (baseScore > 15) return valuableDropChance;
            return commonDropChance;
        }

        public void SetMapPrefabs(GameObject winterPrefab, GameObject firePrefab)
        {
            winterMapPrefab = winterPrefab;
            fireMapPrefab = firePrefab;
        }

        public void SetSelectedMap(MapId mapId)
        {
            selectedMap = mapId;
        }
    }
}
