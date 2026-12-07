using System;
using UnityEngine;

namespace TrollArena.Shared.Room
{
    public class RoomClientController : MonoBehaviour
    {
        private RoomNetworkBridge networkBridge;

        private RoomStateSnapshot currentRoomState;
        public RoomStateSnapshot CurrentRoomState => currentRoomState;

        private NetworkRoomClient networkRoomClient;
        public event Action LocalRoomClientReady;

        public bool IsLocalRoomClientReady =>
            networkRoomClient != null &&
            networkRoomClient.IsSpawned &&
            networkRoomClient.IsOwner;

        public event Action<RoomStateSnapshot> RoomStateChanged;

        public event Action<string> RoomEntered;
        public event Action<string> RoomCreateFailed;
        public event Action<string> RoomJoinFailed;
        public event Action RoomLeft;

        private static RoomClientController instance;
        public static RoomClientController Instance => instance;

        public event Action MatchStarting;

        public event Action MatchEnded;
        public event Action ReturnToLobbyAccepted;

        private void Awake()
        {
            Debug.Log("[ROOM CLIENT] Controller Awake.");
            if(instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

        private void OnEnable()
        {
            RoomNetworkBridge.BridgeSpawned += HandleBridgeSpawned;
            RoomNetworkBridge.BridgeDespawned += HandleBridgeDespawned;
            NetworkRoomClient.RoomLeft += HandleRoomLeft;
            NetworkRoomClient.NetworkRoomSpawned += HandleNetworkRoomSpawned;
            NetworkRoomClient.NetworkRoomDespawned += HandleNetworkRoomDespawned;
            if (TrollArena.Client.Auth.AuthManager.Instance != null)
            {
                TrollArena.Client.Auth.AuthManager.Instance.OnProfileUpdated += HandleProfileUpdated;
            }
        }

        private void OnDisable()
        {
            RoomNetworkBridge.BridgeSpawned -= HandleBridgeSpawned;
            RoomNetworkBridge.BridgeDespawned -= HandleBridgeDespawned;
            NetworkRoomClient.RoomLeft -= HandleRoomLeft;
            NetworkRoomClient.NetworkRoomSpawned -= HandleNetworkRoomSpawned;
            NetworkRoomClient.NetworkRoomDespawned -= HandleNetworkRoomDespawned;
            if (TrollArena.Client.Auth.AuthManager.Instance != null)
            {
                TrollArena.Client.Auth.AuthManager.Instance.OnProfileUpdated -= HandleProfileUpdated;
            }
            if(networkBridge != null)
            {
                networkBridge.OnRoomStateChanged -= HandleRoomStateChanged;
            }
        }

        private void HandleProfileUpdated(TrollArena.Client.Auth.UserData user)
        {
            if (user != null)
            {
                string skinOrAvatar = (!string.IsNullOrEmpty(user.equippedSkin) && user.equippedSkin != "reiny_default")
                    ? user.equippedSkin
                    : user.avatar;

                if (!string.IsNullOrEmpty(skinOrAvatar))
                {
                    UpdateAvatar(skinOrAvatar);
                }
            }
        }

        public void UpdateAvatar(string avatarId)
        {
            if (networkRoomClient == null || !networkRoomClient.IsSpawned || !networkRoomClient.IsOwner) return;
            if (string.IsNullOrEmpty(avatarId)) return;
            Debug.Log($"[ROOM CLIENT] Updating avatar to {avatarId}");
            networkRoomClient.UpdateAvatarRpc(avatarId);
        }

        public void SyncLatestAvatarIfNeeded()
        {
            if (TrollArena.Client.Auth.AuthManager.Instance?.CurrentUser != null)
            {
                var user = TrollArena.Client.Auth.AuthManager.Instance.CurrentUser;
                string skinOrAvatar = (!string.IsNullOrEmpty(user.equippedSkin) && user.equippedSkin != "reiny_default")
                    ? user.equippedSkin
                    : user.avatar;

                if (!string.IsNullOrEmpty(skinOrAvatar))
                {
                    UpdateAvatar(skinOrAvatar);
                }
            }
        }

        public void CreateRoom(GameMode gameMode)
        {
            if (networkRoomClient == null)
            {
                Debug.LogWarning(
                "[ROOM] Local NetworkRoomClient not found."
            );
                return;
            }
            if (!networkRoomClient.IsOwner) return;
            SyncLatestAvatarIfNeeded();
            Debug.Log(
                    "[ROOM] Sending create room request."
                );
            networkRoomClient.CreateRoomRpc(gameMode);
        }

        public void JoinRoom(string roomId)
        {
            if (networkRoomClient == null) 
            {
                Debug.LogWarning(
                    "[ROOM CLIENT] Local NetworkRoomClient not found."
                );
                return;
            }
            if(!networkRoomClient.IsOwner) return;
            SyncLatestAvatarIfNeeded();
            Debug.Log(
                $"[ROOM CLIENT] Sending join request. " +
                $"RoomId={roomId}"
            );
            networkRoomClient.JoinRoomRpc(roomId);
        }

        public void LeaveRoom()
        {
            if (networkRoomClient == null) 
            {
                Debug.LogWarning(
                    "[ROOM CLIENT] Local NetworkRoomClient not found."
                );
                return;
            }
            if(!networkRoomClient.IsOwner) return;
            Debug.Log(
                $"[ROOM CLIENT] Sending leave request. " +
                $"CurrentRoomId={networkRoomClient.CurrentRoomId}"
            );
            TrollArena.Client.Network.ClientReconnectManager.Instance?.IntentionalExit();
            networkRoomClient.LeaveRoomRpc();
        }

        private void HandleRoomStateChanged(RoomStateSnapshot roomStateSnapshot)
        {
            RoomStateSnapshot oldState = currentRoomState;
            currentRoomState = roomStateSnapshot;
            TrollArena.Client.Network.ClientReconnectManager.Instance?.Observe(roomStateSnapshot);
            Debug.Log(
                $"[ROOM STATE] Result: " +
                $"CurrentRoomId={currentRoomState.RoomId} " +
                $"HostClientId={currentRoomState.HostClientId} " +
                $"NumberOfPlayers={currentRoomState.Players.Length} " +
                $"RoomState={currentRoomState.RoomState}"
            );
            RoomStateChanged?.Invoke(roomStateSnapshot);
            bool wasStarting = oldState != null && oldState.RoomState == RoomState.STARTING;
            bool isStarting = currentRoomState.RoomState == RoomState.STARTING;
            bool wasEnded = oldState != null && oldState.RoomState == RoomState.ENDED;
            bool isEnded = currentRoomState.RoomState == RoomState.ENDED;
            if (!wasStarting && isStarting)
            {
                MatchStarting?.Invoke();
            }
            if (!wasEnded && isEnded)
            {
                MatchEnded?.Invoke();
            }

            // Đồng bộ trạng thái vào trận / kết thúc trận với Backend để quản lý Single Device Login
            bool wasInMatch = oldState != null && (oldState.RoomState == RoomState.STARTING || oldState.RoomState == RoomState.IN_MATCH);
            bool isInMatch = currentRoomState.RoomState == RoomState.STARTING || currentRoomState.RoomState == RoomState.IN_MATCH;
            if (!wasInMatch && isInMatch)
            {
                TrollArena.Client.Auth.AuthManager.Instance?.NotifyStartMatch();
            }
            else if (wasInMatch && !isInMatch)
            {
                TrollArena.Client.Auth.AuthManager.Instance?.NotifyEndMatch();
            }
        }

        private void HandleBridgeSpawned(RoomNetworkBridge roomNetworkBridge)
        {
            if(networkBridge != null) HandleBridgeDespawned(networkBridge);
            networkBridge = roomNetworkBridge;
            networkBridge.OnRoomStateChanged += HandleRoomStateChanged;
        }

        private void HandleBridgeDespawned(RoomNetworkBridge roomNetworkBridge)
        {
            if (networkBridge != roomNetworkBridge) return;
            networkBridge.OnRoomStateChanged -= HandleRoomStateChanged;
            networkBridge = null;
            currentRoomState = null;
        }

        private void HandleRoomLeft()
        {
            bool leftActiveMatch = currentRoomState != null &&
                (currentRoomState.RoomState == RoomState.STARTING || currentRoomState.RoomState == RoomState.IN_MATCH);
            currentRoomState = null;
            // Accepted active-match leave is cleared by PlayerSessionManager on the server.
            if (!leftActiveMatch)
                TrollArena.Client.Auth.AuthManager.Instance?.NotifyEndMatch();
            RoomLeft?.Invoke();
        }

        private void HandleNetworkRoomSpawned(NetworkRoomClient networkRoomClient)
        {
            if (networkRoomClient == null) return;
            if (!networkRoomClient.IsOwner) return;

            this.networkRoomClient = networkRoomClient;

            Debug.Log(
                $"[CLIENT CONTROLLER] OwnerClientId={networkRoomClient.OwnerClientId}"
            );

            networkRoomClient.RoomCreated += HandleRoomEntered;
            networkRoomClient.RoomJoined += HandleRoomEntered;
            networkRoomClient.ReconnectResponded += HandleReconnectResponse;
            networkRoomClient.RoomCreateFailed += HandleRoomCreateFailed;
            networkRoomClient.RoomJoinFailed += HandleRoomJoinFailed;
            networkRoomClient.ReturnToLobbyAccepted += HandleReturnToLobbyAccepted;
            SyncLatestAvatarIfNeeded();

            LocalRoomClientReady?.Invoke();
        }

        private void HandleNetworkRoomDespawned(NetworkRoomClient networkRoomClient)
        {
            if(this.networkRoomClient != networkRoomClient) return;
            networkRoomClient.RoomCreated -= HandleRoomEntered;
            networkRoomClient.RoomJoined -= HandleRoomEntered;
            networkRoomClient.ReconnectResponded -= HandleReconnectResponse;
            networkRoomClient.RoomCreateFailed -= HandleRoomCreateFailed;
            networkRoomClient.RoomJoinFailed -= HandleRoomJoinFailed;
            this.networkRoomClient = null;
            networkRoomClient.ReturnToLobbyAccepted -= HandleReturnToLobbyAccepted;
            currentRoomState = null;
        }

        public void ChangeGameMode(GameMode gameMode)
        {
            if (networkRoomClient == null) return;
            if(!networkRoomClient.IsOwner) return;
            networkRoomClient.ChangeModeRpc(gameMode);
        }
        public void RequestReconnect(ReconnectRequest request)
        {
            TrollArena.Client.Network.ClientReconnectManager.DiagnosticEvent("MANUAL_REQUEST", $"Phase=ClientSend | RoomId={request?.RoomId} | MatchSessionId={request?.MatchSessionId} | Request={request?.RequestId} | Mode={request?.Mode} | RoomChannelReady={IsLocalRoomClientReady}");
            if (IsLocalRoomClientReady) networkRoomClient.RequestReconnectRpc(JsonUtility.ToJson(request));
        }
        public void AcknowledgeReconnect(ReconnectRequest acknowledgement)
        {
            // Manager logs stage transitions; only record channel rejection here to avoid ACK retry spam.
            if (!IsLocalRoomClientReady)
                TrollArena.Client.Network.ClientReconnectManager.Instance?.DiagnosticBlocked("ACK_CHANNEL_BLOCKED", "OwnedRoomChannelNotReady");
            if (IsLocalRoomClientReady) networkRoomClient.AcknowledgeReconnectRpc(JsonUtility.ToJson(acknowledgement));
        }
        public void NotifyReconnectCompleted(string roomId) { HandleRoomEntered(roomId); }
        private void HandleReconnectResponse(ReconnectResult result)
        {
            if (result == null) return;
            TrollArena.Client.Network.ClientReconnectManager.Instance?.DiagnosticResponse(result);
            if (result.RequestId != 0)
            { TrollArena.Client.Network.ClientReconnectManager.Instance?.Receive(result); return; }
            if (TrollArena.Client.Network.ClientReconnectManager.Instance?.State == TrollArena.Client.Network.ClientReconnectState.Synchronizing)
            { TrollArena.Client.Network.ClientReconnectManager.Instance.ReceiveSynchronization(result); return; }
            if (result.FailureReason == ReconnectFailureReason.MatchIdentityRequired)
            { RequestReconnect(new ReconnectRequest { RoomId = result.RoomId, MatchSessionId = result.MatchSessionId, Mode = ReconnectMode.Manual }); return; }
            if (!result.Accepted) HandleRoomJoinFailed(result.FailureReason.ToString());
            else if (result.Stage == ReconnectStage.Prepared &&
                TrollArena.Client.Network.ClientReconnectManager.Instance?.State != TrollArena.Client.Network.ClientReconnectState.ConnectedAndRestored)
                TrollArena.Client.Network.ClientReconnectManager.Instance?.PrepareManualSynchronization(result);
            // Accepted restore remains input-suspended until Step 09. No room-enter success is synthesized here.
        }

        public void ChangeMap(MapId mapId)
        {
            if (!IsLocalRoomClientReady)
                return;

            if (currentRoomState == null)
                return;

            if (currentRoomState.RoomState != RoomState.LOBBY)
                return;

            if (currentRoomState.HostClientId != networkRoomClient.OwnerClientId)
                return;

            if (mapId != MapId.Winter && mapId != MapId.Arena)
                return;

            if (currentRoomState.SelectedMapId == mapId)
                return;

            Debug.Log(
                $"[ROOM CLIENT] Change map requested. " +
                $"MapId={mapId}"
            );

            networkRoomClient.ChangeMapRpc(mapId);
        }


        public void ToggleReady()
        {
            if (networkRoomClient == null)
            {
                Debug.LogWarning("[ROOM CLIENT] NetworkRoomClient not found.");
                return;
            }
            if (currentRoomState == null || currentRoomState.Players == null) return;
            
            RoomPlayerSnapshot roomPlayer = null;
            foreach(RoomPlayerSnapshot roomPlayerSnapshot in currentRoomState.Players)
            {
                if (roomPlayerSnapshot.ClientId == networkRoomClient.OwnerClientId)
                {
                    roomPlayer = roomPlayerSnapshot;
                    break;
                }
            }
            if (roomPlayer == null) return;

            Debug.Log(
                $"[ROOM CLIENT] Set ready requested. " +
                $"IsReady={!roomPlayer.IsReady}"
            );
            if (currentRoomState.HostClientId == networkRoomClient.OwnerClientId) return;
            networkRoomClient.SetPlayerReadyRpc(!roomPlayer.IsReady);
        }

        public void StartGame()
        {
            if (networkRoomClient == null)
            {
                Debug.LogWarning("[ROOM CLIENT] NetworkRoomClient not found.");
                return;
            }

            Debug.Log("[ROOM CLIENT] Start game requested.");

            networkRoomClient.StartGameRpc();
        }

        private void HandleRoomEntered(string roomId)
        {
            RoomEntered?.Invoke(roomId);
        }
        private void HandleRoomCreateFailed(string error)
        {
            Debug.LogWarning(
                $"[ROOM CLIENT] Create room failed: {error}"
            );

            RoomCreateFailed?.Invoke(error);
        }

        private void HandleRoomJoinFailed(string error)
        {
            Debug.LogWarning(
                $"[ROOM CLIENT] Join room failed: {error}"
            );

            RoomJoinFailed?.Invoke(error);
        }
        public bool TryGetLocalClientId(out ulong clientId)
        {
            clientId = 0;
            if (networkRoomClient == null) return false;
            clientId = networkRoomClient.OwnerClientId;
            return true;
        }

        public bool TryGetMatchStartTime(out double matchStartTime)
        {
            matchStartTime = 0;
            if(currentRoomState == null) return false;
            if(currentRoomState.MatchStartTime == 0) return false;
            matchStartTime = currentRoomState.MatchStartTime;
            return true;
        }

        public bool TryGetMatchEndTime(out double matchEndTime) 
        {
            matchEndTime = 0;
            if (currentRoomState == null) return false;
            if (currentRoomState.MatchEndTime == 0) return false;
            matchEndTime = currentRoomState.MatchEndTime;
            return true;
        }

        public void ReturnToLobby()
        {
            if (networkRoomClient == null || !networkRoomClient.IsOwner) return;

            if (currentRoomState == null || currentRoomState.RoomState != RoomState.ENDED) return;

            networkRoomClient.ReturnToLobbyRpc();
        }

        private void HandleReturnToLobbyAccepted()
        {
            Debug.Log("[ROOM CLIENT] Return to lobby accepted.");
            TrollArena.Client.Auth.AuthManager.Instance?.NotifyEndMatch();
            ReturnToLobbyAccepted?.Invoke();
        }
        public bool TryGetSelectedMapId(out MapId mapId)
        {
            mapId = MapId.Winter;

            if (currentRoomState == null)
                return false;

            mapId = currentRoomState.SelectedMapId;
            return true;
        }
    }
}

