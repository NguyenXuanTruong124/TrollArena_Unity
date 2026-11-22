
using TrollArena.Shared.Map;
using TrollArena.Shared.Room;
using UnityEngine;

namespace TrollArena.Client.Gameplay
{
    public class GameplayMapController : MonoBehaviour
    {
        [Header("Map Prefabs")]
        [SerializeField] private GameObject winterMap;
        [SerializeField] private GameObject arenaMap;
        private MapId selectedMapId;
        private bool hasSelectedMap;
        private bool isMapVisible = true;

        //private void Start()
        //{
        //    RoomClientController controller = RoomClientController.Instance;

        //    if (controller == null)
        //    {
        //        Debug.LogError(
        //            "[GAMEPLAY MAP] Cannot get selected MapId."
        //        );

        //        // Không tự bật Winter khi chưa có dữ liệu.
        //        winterMap.SetActive(false);
        //        arenaMap.SetActive(false);
        //        return;
        //    }

        //    ActivateMap(mapId);
        //}

        private void Start()
        {
            RoomClientController controller = RoomClientController.Instance;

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
                Debug.LogError($"[GAMEPLAY MAP] Invalid MapId={mapId}");
                return;
            }
            selectedMapId = mapId;
            hasSelectedMap = true;

            RefreshMapVisibility();

            GameObject activeObj = mapId == MapId.Arena ? arenaMap : winterMap;
            MapGameplayMetadata metadata = activeObj != null ? activeObj.GetComponent<MapGameplayMetadata>() : null;
            if (metadata != null)
            {
                metadata.EnsureInitialized();
                metadata.ApplyAtmosphere();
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
