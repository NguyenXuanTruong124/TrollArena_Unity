using TMPro;
using TrollArena.Shared.Room;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Shared.Player
{
    public class NetworkPlayerNameTag : NetworkBehaviour
    {
        [Header("UI")]
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Transform nameTagCanvas;

        private NetworkPlayerState playerState;
        private Camera mainCamera;
        private RoomClientController roomController;
        private Color defaultNameColor;

        private static readonly Color TeamAColor = new Color32(207, 29, 38, 255);

        private static readonly Color TeamBColor = new Color32(0, 88, 239, 255);

        private void Awake()
        {
            playerState = GetComponent<NetworkPlayerState>();
            if (nameText != null)
            {
                defaultNameColor = nameText.color;
            }
        }

        public override void OnNetworkSpawn()
        {
            if (nameTagCanvas != null)
            {
                nameTagCanvas.gameObject.SetActive(!IsOwner);
            }
            if (playerState == null)
            {
                Debug.LogError("[NAMETAG] NetworkPlayerState missing.");
                return;
            }

            playerState.PlayerId.OnValueChanged += OnPlayerIdChanged;

            UpdateName(playerState.PlayerId.Value);
            if (IsClient)
            {
                BindRoomController();
            }
        }

        public override void OnNetworkDespawn()
        {
            
            if (playerState != null)
            {
                playerState.PlayerId.OnValueChanged -= OnPlayerIdChanged;
            }
            UnbindRoomController();

            if (nameText != null)
            {
                nameText.color = defaultNameColor;
            }
        }

        private void OnPlayerIdChanged(
            FixedString64Bytes previous,
            FixedString64Bytes current)
        {
            UpdateName(current);
        }

        private void UpdateName(FixedString64Bytes playerId)
        {
            if (nameText == null)
                return;

            nameText.text = playerId.ToString();
        }
        private void BindRoomController()
        {
            RoomClientController controller = RoomClientController.Instance;

            if (roomController == controller && roomController != null)
                return;

            UnbindRoomController();

            roomController = controller;

            if (roomController == null)
            {
                RefreshTeamColor(null);
                return;
            }

            roomController.RoomStateChanged += HandleRoomStateChanged;
            roomController.RoomLeft += HandleRoomLeft;

            RefreshTeamColor(roomController.CurrentRoomState);
        }

        private void UnbindRoomController()
        {
            if (roomController != null)
            {
                roomController.RoomStateChanged -= HandleRoomStateChanged;
                roomController.RoomLeft -= HandleRoomLeft;
            }

            roomController = null;
        }

        private void HandleRoomStateChanged(RoomStateSnapshot snapshot)
        {
            RefreshTeamColor(snapshot);
        }

        private void HandleRoomLeft()
        {
            RefreshTeamColor(null);
        }

        private void RefreshTeamColor(RoomStateSnapshot snapshot)
        {
            if (nameText == null)
                return;

            nameText.color = defaultNameColor;

            if (snapshot == null || snapshot.Players == null)
                return;

            if (snapshot.GameMode != GameMode.TEAM_2V2)
                return;

            foreach (RoomPlayerSnapshot player in snapshot.Players)
            {
                if (player == null)
                    continue;

                if (player.ClientId != OwnerClientId)
                    continue;

                switch (player.PlayerTeam)
                {
                    case PlayerTeam.TEAM_A:
                        nameText.color = TeamAColor;
                        break;

                    case PlayerTeam.TEAM_B:
                        nameText.color = TeamBColor;
                        break;
                }

                return;
            }
        }
        private void LateUpdate()
        {
            if (!IsClient || !IsSpawned)
                return;
            if (roomController == null || roomController != RoomClientController.Instance)
            {
                BindRoomController();
            }

            if (nameTagCanvas == null) return;
            if (mainCamera == null) mainCamera = Camera.main;

            if (mainCamera != null)
            {
                nameTagCanvas.rotation = mainCamera.transform.rotation;
            }
        }
    }
}