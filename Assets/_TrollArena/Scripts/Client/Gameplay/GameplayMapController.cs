
using TrollArena.Shared.Room;
using UnityEngine;

namespace TrollArena.Client.Gameplay
{
    public class GameplayMapController : MonoBehaviour
    {
        [Header("Map Prefabs")]
        [SerializeField] private GameObject winterMap;
        [SerializeField] private GameObject arenaMap;

        [Header("Map Lighting")]
        [SerializeField] private MapLightingController lightingController;

        private MapId selectedMapId;
        private bool hasSelectedMap;
        private bool isMapVisible = true;

        public bool IsReconnectMapReady(MapId expected) => hasSelectedMap && selectedMapId == expected &&
            isMapVisible && winterMap != null && arenaMap != null &&
            winterMap.activeSelf == (expected == MapId.Winter) && arenaMap.activeSelf == (expected == MapId.Arena);
        private void Start()
        {
            RoomClientController controller =
                RoomClientController.Instance;

            if (controller == null)
            {
                Debug.LogError(
                    "[GAMEPLAY MAP] RoomClientController.Instance is null."
                );
                return;
            }

            if (!controller.TryGetSelectedMapId(out MapId mapId))
            {
                Debug.LogError(
                    "[GAMEPLAY MAP] Cannot get selected MapId."
                );
                return;
            }

            Debug.Log(
                $"[GAMEPLAY MAP] Received MapId={mapId} ({(int)mapId})"
            );

            ActivateMap(mapId);

            Debug.Log(
                $"[GAMEPLAY MAP] WinterActive={winterMap.activeSelf}, " +
                $"ArenaActive={arenaMap.activeSelf}"
            );
        }

        private void ActivateMap(MapId mapId)
        {
            if (winterMap == null || arenaMap == null)
            {
                Debug.LogError(
                    "[GAMEPLAY MAP] Map references missing."
                );
                return;
            }

            if (mapId != MapId.Winter && mapId != MapId.Arena)
            {
                Debug.LogError(
                    $"[GAMEPLAY MAP] Invalid MapId={mapId}"
                );
                return;
            }

            selectedMapId = mapId;
            hasSelectedMap = true;

            RefreshMapVisibility();

            // Apply lighting based on selected map.
            if (lightingController != null)
            {
                lightingController.ApplyMapLighting((int)mapId);
            }
            else
            {
                Debug.LogWarning(
                    "[GAMEPLAY MAP] MapLightingController is missing."
                );
            }

            Debug.Log($"[GAMEPLAY MAP] Selected Map={mapId}");
        }

        public void SetMapVisible(bool visible)
        {
            isMapVisible = visible;
            RefreshMapVisibility();
        }

        private void RefreshMapVisibility()
        {
            if (winterMap == null || arenaMap == null)
                return;

            winterMap.SetActive(
                hasSelectedMap &&
                isMapVisible &&
                selectedMapId == MapId.Winter
            );

            arenaMap.SetActive(
                hasSelectedMap &&
                isMapVisible &&
                selectedMapId == MapId.Arena
            );
        }
    }
}
