using System;
using System.Collections.Generic;
using System.Linq;
using TrollArena.Shared.Map;
using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Shared.Gift
{
    /// <summary>
    /// Server-authoritative region-based Gift spawner, carry-slot tracker, deposit scorer,
    /// and combat-drop manager. Strictly gated on NetworkManager.Singleton.IsServer so
    /// remote Dedicated Server clients never execute local spawning.
    /// </summary>
    public class ServerMapGiftSpawner : MonoBehaviour
    {
        public const int MaxCarrySlots = 6;
        private const int SpecialGiftBonusScore = 20;

        [Serializable]
        public struct GiftPrefabBinding
        {
            public ScoringGiftType GiftType;
            public NetworkScoringGift Prefab;
        }

        private class ActiveWorldGift
        {
            public int GiftInstanceId;
            public ScoringGiftType GiftType;
            public GiftSpawnTier Tier;
            public int BaseScore;
            public int Weight;
            public string AnchorId;
            public bool IsDroppedGift;
            public NetworkScoringGift NetworkGift;
        }

        private class CarriedGiftRecord
        {
            public int GiftInstanceId;
            public ScoringGiftType GiftType;
            public GiftSpawnTier Tier;
            public int BaseScore;
            public int Weight;
        }

        [Header("Configuration")]
        [SerializeField] private DeveloperMapConfig mapConfig;
        [SerializeField] private ScoringGiftCatalog giftCatalog;
        [SerializeField] private GiftPrefabBinding[] giftPrefabs = Array.Empty<GiftPrefabBinding>();
        [SerializeField] private NetworkScoringGift fallbackGiftPrefab;

        private MapGameplayMetadata activeMetadata;
        private GiftNetworkBridge giftBridge;
        private int nextGiftInstanceId = 1;
        private bool isRunning;

        private readonly Dictionary<int, ActiveWorldGift> activeGiftsById = new Dictionary<int, ActiveWorldGift>();
        private readonly Dictionary<string, int> occupiedAnchors = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, float> anchorRespawnAt = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly Dictionary<ulong, List<CarriedGiftRecord>> carriedByClient = new Dictionary<ulong, List<CarriedGiftRecord>>();
        private readonly Dictionary<ulong, int> playerScores = new Dictionary<ulong, int>();
        private readonly Dictionary<PlayerTeam, int> teamScores = new Dictionary<PlayerTeam, int>();
        private readonly Dictionary<ulong, PlayerTeam> playerTeams = new Dictionary<ulong, PlayerTeam>();
        private readonly Dictionary<ScoringGiftType, NetworkScoringGift> prefabLookup = new Dictionary<ScoringGiftType, NetworkScoringGift>();
        private readonly System.Random rng = new System.Random(20261121);

        private static readonly ScoringGiftType[] CommonGiftTypes =
        {
            ScoringGiftType.TOY,
            ScoringGiftType.EDUCATION_BOOK,
            ScoringGiftType.NOTEBOOK_PACKAGE
        };

        private static readonly ScoringGiftType[] ValuableGiftTypes =
        {
            ScoringGiftType.FOOD,
            ScoringGiftType.MEDICAL_SUPPLIES
        };

        private static readonly ScoringGiftType[] SpecialGiftTypes =
        {
            ScoringGiftType.WINTER_CLOTHES_BOX
        };

        public int ActiveGiftCount => activeGiftsById.Count;
        public bool IsRunning => isRunning;

        public void ConfigureReferences(
            DeveloperMapConfig config,
            ScoringGiftCatalog catalog,
            GiftPrefabBinding[] bindings,
            NetworkScoringGift fallback)
        {
            mapConfig = config;
            giftCatalog = catalog;
            giftPrefabs = bindings ?? Array.Empty<GiftPrefabBinding>();
            fallbackGiftPrefab = fallback;
            BuildPrefabLookup();
        }

        private void Awake()
        {
            BuildPrefabLookup();
        }

        private void OnEnable()
        {
            NetworkPlayerPickupController.ServerGiftPickupCompleted += HandleServerGiftPickupCompleted;
            GiftNetworkBridge.PickupGiftRequested += HandleDirectPickupRequested;
            GiftNetworkBridge.DepositRequested += HandleDepositRequested;
        }

        private void OnDisable()
        {
            NetworkPlayerPickupController.ServerGiftPickupCompleted -= HandleServerGiftPickupCompleted;
            GiftNetworkBridge.PickupGiftRequested -= HandleDirectPickupRequested;
            GiftNetworkBridge.DepositRequested -= HandleDepositRequested;
        }

        public void RegisterPlayerTeam(ulong clientId, PlayerTeam team)
        {
            playerTeams[clientId] = team;
        }

        public int GetPlayerScore(ulong clientId)
        {
            return playerScores.TryGetValue(clientId, out int score) ? score : 0;
        }

        public int GetTeamScore(PlayerTeam team)
        {
            return teamScores.TryGetValue(team, out int score) ? score : 0;
        }

        public int GetCarriedCount(ulong clientId)
        {
            return carriedByClient.TryGetValue(clientId, out List<CarriedGiftRecord> list) ? list.Count : 0;
        }

        public int GetCarriedWeight(ulong clientId)
        {
            if (!carriedByClient.TryGetValue(clientId, out List<CarriedGiftRecord> list)) return 0;
            int total = 0;
            for (int i = 0; i < list.Count; i++) total += list[i].Weight;
            return total;
        }

        public IReadOnlyCollection<int> GetActiveGiftIds()
        {
            return activeGiftsById.Keys;
        }

        public bool TryGetActiveGiftTransform(int giftId, out Transform giftTransform)
        {
            giftTransform = null;
            if (activeGiftsById.TryGetValue(giftId, out ActiveWorldGift gift) && gift.NetworkGift != null)
            {
                giftTransform = gift.NetworkGift.transform;
                return true;
            }
            return false;
        }

        public void ServerStartForMap(MapGameplayMetadata metadata, GiftNetworkBridge bridge)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
                return;

            ServerStopAndClear();

            activeMetadata = metadata;
            giftBridge = bridge;
            if (activeMetadata == null)
            {
                Debug.LogWarning("[ServerMapGiftSpawner] Cannot start: MapGameplayMetadata is null.");
                return;
            }

            activeMetadata.EnsureInitialized();
            BuildPrefabLookup();
            isRunning = true;

            SpawnInitialGifts();
        }

        public void ServerStopAndClear()
        {
            isRunning = false;

            foreach (ActiveWorldGift gift in activeGiftsById.Values.ToList())
            {
                if (gift.NetworkGift != null)
                {
                    if (gift.NetworkGift.IsSpawned)
                    {
                        gift.NetworkGift.NetworkObject.Despawn(true);
                    }
                    else
                    {
                        Destroy(gift.NetworkGift.gameObject);
                    }
                }
            }

            if (activeMetadata != null)
            {
                activeMetadata.SetSpecialBoundVisualActive(true);
            }

            activeGiftsById.Clear();
            occupiedAnchors.Clear();
            anchorRespawnAt.Clear();
            carriedByClient.Clear();
            playerScores.Clear();
            teamScores.Clear();
        }

        private void Update()
        {
            if (!isRunning || activeMetadata == null) return;
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;

            ProcessPendingRespawns();
        }

        private void SpawnInitialGifts()
        {
            if (activeMetadata == null) return;

            int maxCommon = mapConfig != null ? mapConfig.MaxSimultaneousCommonGifts : 6;
            int maxValuable = mapConfig != null ? mapConfig.MaxSimultaneousValuableGifts : 3;
            bool spawnSpecial = mapConfig == null || mapConfig.GuaranteeSingleSpecialGift;

            List<GiftAnchorEntry> commonAnchors = activeMetadata.GiftAnchors.Where(a => a.Tier == GiftSpawnTier.Common && a.Transform != null).ToList();
            List<GiftAnchorEntry> valuableAnchors = activeMetadata.GiftAnchors.Where(a => a.Tier == GiftSpawnTier.Valuable && a.Transform != null).ToList();
            List<GiftAnchorEntry> specialAnchors = activeMetadata.GiftAnchors.Where(a => a.Tier == GiftSpawnTier.Special && a.Transform != null).ToList();

            Shuffle(commonAnchors);
            Shuffle(valuableAnchors);

            int spawnedCommon = 0;
            foreach (GiftAnchorEntry anchor in commonAnchors)
            {
                if (spawnedCommon >= maxCommon) break;
                if (SpawnGiftAtAnchor(anchor) != null) spawnedCommon++;
            }

            int spawnedValuable = 0;
            foreach (GiftAnchorEntry anchor in valuableAnchors)
            {
                if (spawnedValuable >= maxValuable) break;
                if (SpawnGiftAtAnchor(anchor) != null) spawnedValuable++;
            }

            if (spawnSpecial && specialAnchors.Count > 0)
            {
                // Guarantee single Special Gift at the authoritative map anchor
                SpawnGiftAtAnchor(specialAnchors[0]);
            }

            Debug.Log($"[ServerMapGiftSpawner] Initialized {activeMetadata.MapId}: Common={spawnedCommon}, Valuable={spawnedValuable}, Special={(spawnSpecial && specialAnchors.Count > 0 ? 1 : 0)}, Total={activeGiftsById.Count}");
        }

        private void ProcessPendingRespawns()
        {
            if (anchorRespawnAt.Count == 0) return;

            float now = Time.time;
            List<string> readyAnchors = null;

            foreach (KeyValuePair<string, float> kvp in anchorRespawnAt)
            {
                if (now >= kvp.Value)
                {
                    readyAnchors ??= new List<string>();
                    readyAnchors.Add(kvp.Key);
                }
            }

            if (readyAnchors == null) return;

            int maxCommon = mapConfig != null ? mapConfig.MaxSimultaneousCommonGifts : 6;
            int maxValuable = mapConfig != null ? mapConfig.MaxSimultaneousValuableGifts : 3;

            foreach (string anchorId in readyAnchors)
            {
                anchorRespawnAt.Remove(anchorId);
                if (occupiedAnchors.ContainsKey(anchorId)) continue;

                GiftAnchorEntry entry = activeMetadata.GiftAnchors.FirstOrDefault(a => a.AnchorId == anchorId);
                if (entry.Transform == null) continue;

                if (entry.Tier == GiftSpawnTier.Common && CountActiveTier(GiftSpawnTier.Common) >= maxCommon)
                    continue;
                if (entry.Tier == GiftSpawnTier.Valuable && CountActiveTier(GiftSpawnTier.Valuable) >= maxValuable)
                    continue;
                if (entry.Tier == GiftSpawnTier.Special && CountActiveTier(GiftSpawnTier.Special) >= 1)
                    continue;

                SpawnGiftAtAnchor(entry);
            }
        }

        private ActiveWorldGift SpawnGiftAtAnchor(GiftAnchorEntry anchor)
        {
            if (anchor.Transform == null || occupiedAnchors.ContainsKey(anchor.AnchorId))
                return null;

            // Enforce single Special Gift across the entire map
            if (anchor.Tier == GiftSpawnTier.Special && CountActiveTier(GiftSpawnTier.Special) >= 1)
                return null;

            ScoringGiftType giftType = PickGiftTypeForTier(anchor.Tier);
            Vector3 spawnPos = anchor.Transform.position;
            Quaternion spawnRot = anchor.Transform.rotation;

            ActiveWorldGift spawned = SpawnWorldGiftInternal(giftType, anchor.Tier, spawnPos, spawnRot, anchor.AnchorId, false);
            if (spawned != null)
            {
                occupiedAnchors[anchor.AnchorId] = spawned.GiftInstanceId;

                // Hide decorative chest (+ lid) on Fire Map while the networked Special Gift is active so two chests never overlap
                if (anchor.Tier == GiftSpawnTier.Special && activeMetadata != null)
                {
                    activeMetadata.SetSpecialBoundVisualActive(false);
                }
            }

            return spawned;
        }

        private ActiveWorldGift SpawnWorldGiftInternal(
            ScoringGiftType giftType,
            GiftSpawnTier tier,
            Vector3 position,
            Quaternion rotation,
            string anchorId,
            bool isDropped)
        {
            NetworkScoringGift prefab = ResolvePrefab(giftType);
            if (prefab == null)
            {
                Debug.LogError($"[ServerMapGiftSpawner] No NetworkScoringGift prefab found for {giftType}.");
                return null;
            }

            GetGiftStats(giftType, tier, out int baseScore, out int weight);

            NetworkScoringGift instance = Instantiate(prefab, position, rotation);
            int giftId = nextGiftInstanceId++;
            instance.NetworkObject.Spawn(true);
            instance.GiftInstanceId.Value = giftId;
            instance.GiftType.Value = giftType;
            instance.Weight.Value = weight;

            var record = new ActiveWorldGift
            {
                GiftInstanceId = giftId,
                GiftType = giftType,
                Tier = tier,
                BaseScore = baseScore,
                Weight = weight,
                AnchorId = anchorId,
                IsDroppedGift = isDropped,
                NetworkGift = instance
            };

            activeGiftsById[giftId] = record;
            return record;
        }

        private void HandleServerGiftPickupCompleted(ulong clientId, int giftId)
        {
            ServerTryPickupGift(clientId, giftId);
        }

        private void HandleDirectPickupRequested(int giftId, ulong clientId, GiftNetworkBridge bridge)
        {
            if (giftBridge == null) giftBridge = bridge;
            ServerTryPickupGift(clientId, giftId);
        }

        public bool ServerTryPickupGift(ulong clientId, int giftId)
        {
            if (!isRunning || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
                return false;

            if (!activeGiftsById.TryGetValue(giftId, out ActiveWorldGift worldGift))
                return false;

            if (!carriedByClient.TryGetValue(clientId, out List<CarriedGiftRecord> carried))
            {
                carried = new List<CarriedGiftRecord>(MaxCarrySlots);
                carriedByClient[clientId] = carried;
            }

            // Preserve 6-slot carrying limit
            if (carried.Count >= MaxCarrySlots)
                return false;

            // Remove from world
            activeGiftsById.Remove(giftId);

            if (!string.IsNullOrEmpty(worldGift.AnchorId))
            {
                occupiedAnchors.Remove(worldGift.AnchorId);
                float respawnDelay = mapConfig != null ? mapConfig.GiftRespawnDelaySeconds : 12f;
                anchorRespawnAt[worldGift.AnchorId] = Time.time + respawnDelay;
            }

            if (worldGift.NetworkGift != null)
            {
                if (worldGift.NetworkGift.IsSpawned)
                    worldGift.NetworkGift.NetworkObject.Despawn(true);
                else
                    Destroy(worldGift.NetworkGift.gameObject);
            }

            carried.Add(new CarriedGiftRecord
            {
                GiftInstanceId = worldGift.GiftInstanceId,
                GiftType = worldGift.GiftType,
                Tier = worldGift.Tier,
                BaseScore = worldGift.BaseScore,
                Weight = worldGift.Weight
            });

            UpdatePlayerStaminaFromCarry(clientId, carried);
            SyncCarrySnapshotToClient(clientId, carried);
            return true;
        }

        private void HandleDepositRequested(ulong clientId, GiftNetworkBridge bridge)
        {
            if (giftBridge == null) giftBridge = bridge;
            ServerDepositCarriedGifts(clientId);
        }

        public int ServerDepositCarriedGifts(ulong clientId)
        {
            if (!isRunning || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
                return 0;

            if (!carriedByClient.TryGetValue(clientId, out List<CarriedGiftRecord> carried) || carried.Count == 0)
                return 0;

            int gainedScore = 0;
            var popups = new DepositScorePopupData[carried.Count];

            for (int i = 0; i < carried.Count; i++)
            {
                gainedScore += carried[i].BaseScore;
                popups[i] = new DepositScorePopupData
                {
                    GiftType = carried[i].GiftType,
                    Score = carried[i].BaseScore
                };
            }

            carried.Clear();

            int newPlayerScore = GetPlayerScore(clientId) + gainedScore;
            playerScores[clientId] = newPlayerScore;

            UpdatePlayerStaminaFromCarry(clientId, carried);
            SyncCarrySnapshotToClient(clientId, carried);

            if (giftBridge != null && giftBridge.IsSpawned)
            {
                RpcParams targetParams = giftBridge.RpcTarget.Single(clientId, RpcTargetUse.Temp);
                giftBridge.SyncPlayerScoreRpc(new PlayerScoreSnapshot(clientId, newPlayerScore), targetParams);
                giftBridge.SyncDepositScorePopupRpc(popups, new DepositComboPopupData { HasCombo = false, BonusScore = 0, ComboName = string.Empty }, targetParams);

                if (playerTeams.TryGetValue(clientId, out PlayerTeam team) && team != PlayerTeam.NONE)
                {
                    int newTeamScore = GetTeamScore(team) + gainedScore;
                    teamScores[team] = newTeamScore;
                    giftBridge.SyncTeamScoreRpc(new TeamScoreSnapshot(team, newTeamScore), targetParams);
                }
            }

            return gainedScore;
        }

        /// <summary>
        /// Evaluates combat-hit Gift dropping using value-weighted probabilities from DeveloperMapConfig.
        /// Higher-value / Special Gifts have lower drop chance, but NEVER 0%.
        /// Dropped Gifts are placed via SafeGiftDropResolver so they never land in lava or OOB.
        /// </summary>
        public int ServerHandleCombatHitDrop(ulong victimClientId, Vector3 victimPosition, bool forceDropForTest = false)
        {
            if (!isRunning || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
                return 0;

            if (!carriedByClient.TryGetValue(victimClientId, out List<CarriedGiftRecord> carried) || carried.Count == 0)
                return 0;

            var occupiedPositions = new List<Vector3>(activeGiftsById.Count);
            foreach (ActiveWorldGift g in activeGiftsById.Values)
            {
                if (g.NetworkGift != null) occupiedPositions.Add(g.NetworkGift.transform.position);
            }

            int droppedCount = 0;
            for (int i = carried.Count - 1; i >= 0; i--)
            {
                CarriedGiftRecord item = carried[i];
                float dropChance = mapConfig != null
                    ? mapConfig.GetDropChanceForScore(item.BaseScore)
                    : (item.Tier == GiftSpawnTier.Special ? 0.25f : item.Tier == GiftSpawnTier.Valuable ? 0.45f : 0.75f);

                bool shouldDrop = forceDropForTest || (rng.NextDouble() <= dropChance);
                if (!shouldDrop) continue;

                SafeDropResult dropPlacement = SafeGiftDropResolver.ResolveSafeDropPosition(
                    victimPosition,
                    activeMetadata,
                    occupiedPositions,
                    seed: item.GiftInstanceId + droppedCount);

                ActiveWorldGift dropped = SpawnWorldGiftInternal(
                    item.GiftType,
                    item.Tier,
                    dropPlacement.Position,
                    Quaternion.identity,
                    anchorId: null,
                    isDropped: true);

                if (dropped != null)
                {
                    occupiedPositions.Add(dropPlacement.Position);
                    carried.RemoveAt(i);
                    droppedCount++;
                }
            }

            if (droppedCount > 0)
            {
                UpdatePlayerStaminaFromCarry(victimClientId, carried);
                SyncCarrySnapshotToClient(victimClientId, carried);
            }

            return droppedCount;
        }

        private void UpdatePlayerStaminaFromCarry(ulong clientId, List<CarriedGiftRecord> carried)
        {
            if (NetworkManager.Singleton == null) return;
            if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient client)) return;
            if (client.PlayerObject == null) return;

            NetworkPlayerStamina stamina = client.PlayerObject.GetComponent<NetworkPlayerStamina>();
            if (stamina == null) return;

            int totalWeight = 0;
            for (int i = 0; i < carried.Count; i++) totalWeight += carried[i].Weight;
            stamina.ServerUpdateCarryWeight(totalWeight);
        }

        private void SyncCarrySnapshotToClient(ulong clientId, List<CarriedGiftRecord> carried)
        {
            if (giftBridge == null || !giftBridge.IsSpawned) return;

            var snapshots = new CarriedGiftSnapshot[carried.Count];
            for (int i = 0; i < carried.Count; i++)
            {
                snapshots[i] = new CarriedGiftSnapshot(carried[i].GiftInstanceId, carried[i].GiftType, carried[i].Weight);
            }

            var carrySnapshot = new PlayerCarrySnapshot(clientId, snapshots);
            giftBridge.SyncCarrySnapshotRpc(carrySnapshot, giftBridge.RpcTarget.Single(clientId, RpcTargetUse.Temp));
        }

        private int CountActiveTier(GiftSpawnTier tier)
        {
            int count = 0;
            foreach (ActiveWorldGift g in activeGiftsById.Values)
            {
                if (!g.IsDroppedGift && g.Tier == tier) count++;
            }
            return count;
        }

        private ScoringGiftType PickGiftTypeForTier(GiftSpawnTier tier)
        {
            switch (tier)
            {
                case GiftSpawnTier.Special:
                    return SpecialGiftTypes[0];
                case GiftSpawnTier.Valuable:
                    return ValuableGiftTypes[rng.Next(ValuableGiftTypes.Length)];
                default:
                    return CommonGiftTypes[rng.Next(CommonGiftTypes.Length)];
            }
        }

        private void GetGiftStats(ScoringGiftType giftType, GiftSpawnTier tier, out int baseScore, out int weight)
        {
            if (giftCatalog != null && giftCatalog.TryGetGiftData(giftType, out ScoringGiftData data))
            {
                baseScore = data.BaseScore + (tier == GiftSpawnTier.Special ? SpecialGiftBonusScore : 0);
                weight = data.Weight;
                return;
            }

            switch (giftType)
            {
                case ScoringGiftType.TOY: baseScore = 10; weight = 15; break;
                case ScoringGiftType.EDUCATION_BOOK: baseScore = 15; weight = 10; break;
                case ScoringGiftType.NOTEBOOK_PACKAGE: baseScore = 15; weight = 10; break;
                case ScoringGiftType.FOOD: baseScore = 20; weight = 15; break;
                case ScoringGiftType.MEDICAL_SUPPLIES: baseScore = 20; weight = 20; break;
                case ScoringGiftType.WINTER_CLOTHES_BOX: baseScore = 20; weight = 25; break;
                default: baseScore = 10; weight = 10; break;
            }

            if (tier == GiftSpawnTier.Special)
                baseScore += SpecialGiftBonusScore;
        }

        private NetworkScoringGift ResolvePrefab(ScoringGiftType giftType)
        {
            if (prefabLookup.TryGetValue(giftType, out NetworkScoringGift prefab) && prefab != null)
                return prefab;
            return fallbackGiftPrefab;
        }

        private void BuildPrefabLookup()
        {
            prefabLookup.Clear();
            if (giftPrefabs == null) return;
            for (int i = 0; i < giftPrefabs.Length; i++)
            {
                if (giftPrefabs[i].GiftType == ScoringGiftType.NONE || giftPrefabs[i].Prefab == null) continue;
                prefabLookup[giftPrefabs[i].GiftType] = giftPrefabs[i].Prefab;
            }
        }

        private void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
