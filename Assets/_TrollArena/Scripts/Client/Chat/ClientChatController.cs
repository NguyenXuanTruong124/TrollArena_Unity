using System;
using System.Collections.Generic;
using System.Text;
using TrollArena.Client.Network;
using TrollArena.Shared.Chat;
using TrollArena.Shared.Room;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Chat
{
    public class ClientChatController : MonoBehaviour
    {
        private const int MaxMessageLength = 120;
        private const int MaxStoredMessages = 30;

        private readonly List<ChatMessage> messages = new();

        private ChatChannel currentChannel = ChatChannel.All;
        private GameMode currentGameMode = GameMode.FFA;
        private FixedString64Bytes currentMatchSessionId;
        private bool chatAvailable;
        private RoomClientController roomController;
        private ClientReconnectManager reconnectManager;

        public event Action<bool> ChatAvailabilityChanged;
        public ChatChannel CurrentChannel => currentChannel;
        public IReadOnlyList<ChatMessage> Messages => messages;
        public bool IsChatAvailable => chatAvailable;
        public bool CanUseTeamChat => currentGameMode == GameMode.TEAM_2V2;
        private string lastChatBlockReason;

        public event Action<ChatMessage> MessageReceived;
        public event Action<ChatChannel> ChannelChanged;
        public event Action MessagesCleared;

        private void OnEnable()
        {
            Debug.Log($"[CHAT-DEBUG] Controller enabled | Scene={gameObject.scene.name}");
            ChatNetworkBridge.ChatMessageReceived += HandleMessageReceived;
            BindLifecycleEvents();
        }

        private void OnDisable()
        {
            ChatNetworkBridge.ChatMessageReceived -= HandleMessageReceived;
            UnbindLifecycleEvents();
            DeactivateChat();
        }
        public void ActivateChat(GameMode gameMode, string matchSessionId)
        {
            if (string.IsNullOrEmpty(matchSessionId) || Encoding.UTF8.GetByteCount(matchSessionId) > 61)
            {
                DeactivateChat();
                return;
            }

            FixedString64Bytes sessionId = new FixedString64Bytes(matchSessionId);

            if (chatAvailable && currentMatchSessionId.Equals(sessionId) && currentGameMode == gameMode)
                return;

            bool wasAvailable = chatAvailable;

            currentGameMode = gameMode;
            currentMatchSessionId = sessionId;
            chatAvailable = true;

            SetChannel(ChatChannel.All);
            ClearMessages();

            if (!wasAvailable)
                ChatAvailabilityChanged?.Invoke(true);

            Debug.Log($"[CHAT] Activated | Match={matchSessionId} | Mode={gameMode}");
        }

        public void DeactivateChat()
        {
            if (!chatAvailable && currentMatchSessionId.Length == 0 && messages.Count == 0)
                return;

            bool wasAvailable = chatAvailable;

            chatAvailable = false;
            currentMatchSessionId = default;
            currentGameMode = GameMode.FFA;

            SetChannel(ChatChannel.All);
            ClearMessages();

            if (wasAvailable)
                ChatAvailabilityChanged?.Invoke(false);

            Debug.Log("[CHAT] Deactivated.");
        }

        public bool TrySendMessage(string content)
        {
            if (!chatAvailable || currentMatchSessionId.Length == 0)
                return false;
            if (!TryGetChatRoom(out RoomStateSnapshot room) || room.MatchSessionId != currentMatchSessionId.ToString())
                return false;
            NetworkManager networkManager = NetworkManager.Singleton;

            if (networkManager == null || !networkManager.IsConnectedClient)
                return false;

            ChatNetworkBridge bridge = ChatNetworkBridge.Instance;

            if (bridge == null || !bridge.IsSpawned)
                return false;

            if (string.IsNullOrWhiteSpace(content))
                return false;

            content = content.Trim();

            if (content.Length > MaxMessageLength)
                return false;

            foreach (char character in content)
            {
                if (char.IsControl(character))
                    return false;
            }

            if (currentChannel == ChatChannel.Team && !CanUseTeamChat)
                return false;

            bridge.SendChatRequestRpc(currentChannel, new FixedString512Bytes(content), currentMatchSessionId);

            return true;
        }

        public void SetChannel(ChatChannel channel)
        {
            if (channel != ChatChannel.All && channel != ChatChannel.Team)
                return;

            if (channel == ChatChannel.Team && !CanUseTeamChat)
                return;

            if (currentChannel == channel)
                return;

            currentChannel = channel;
            ChannelChanged?.Invoke(currentChannel);
        }

        public void ToggleChannel()
        {
            if (!chatAvailable || !CanUseTeamChat)
                return;

            SetChannel(currentChannel == ChatChannel.All ? ChatChannel.Team : ChatChannel.All);
        }

        private void HandleMessageReceived(ChatMessage message)
        {
            if (!chatAvailable) return;
            if (!TryGetChatRoom(out RoomStateSnapshot room) || room.MatchSessionId != currentMatchSessionId.ToString())
                return;
            NetworkManager networkManager = NetworkManager.Singleton;

            if (networkManager == null || !networkManager.IsConnectedClient)
                return;

            if (!message.MatchSessionId.Equals(currentMatchSessionId))
                return;

            if (message.Channel != ChatChannel.All && message.Channel != ChatChannel.Team)
                return;

            if (message.Channel == ChatChannel.Team && !CanUseTeamChat)
                return;

            if (messages.Count >= MaxStoredMessages)
                messages.RemoveAt(0);

            messages.Add(message);
            MessageReceived?.Invoke(message);
        }

        public void ClearMessages()
        {
            messages.Clear();
            MessagesCleared?.Invoke();
        }
        private void Update()
        {
            BindLifecycleEvents();
            RefreshChatAvailability();
        }

        private void BindLifecycleEvents()
        {
            RoomClientController currentRoomController = RoomClientController.Instance;

            if (roomController != currentRoomController)
            {
                if (roomController != null)
                {
                    roomController.RoomStateChanged -= HandleRoomStateChanged;
                    roomController.RoomLeft -= HandleRoomLeft;
                }

                roomController = currentRoomController;

                if (roomController != null)
                {
                    roomController.RoomStateChanged += HandleRoomStateChanged;
                    roomController.RoomLeft += HandleRoomLeft;
                }
            }

            ClientReconnectManager currentReconnectManager = ClientReconnectManager.Instance;

            if (reconnectManager != currentReconnectManager)
            {
                if (reconnectManager != null)
                    reconnectManager.StateChanged -= HandleReconnectStateChanged;

                reconnectManager = currentReconnectManager;

                if (reconnectManager != null)
                    reconnectManager.StateChanged += HandleReconnectStateChanged;
            }
        }

        private void UnbindLifecycleEvents()
        {
            if (roomController != null)
            {
                roomController.RoomStateChanged -= HandleRoomStateChanged;
                roomController.RoomLeft -= HandleRoomLeft;
            }

            if (reconnectManager != null)
                reconnectManager.StateChanged -= HandleReconnectStateChanged;

            roomController = null;
            reconnectManager = null;
        }

        private void HandleRoomStateChanged(RoomStateSnapshot snapshot)
        {
            if (snapshot == null || snapshot.RoomState != RoomState.IN_MATCH)
                DeactivateChat();
        }

        private void HandleRoomLeft()
        {
            DeactivateChat();
        }

        private void HandleReconnectStateChanged(ClientReconnectState state)
        {
            if (state != ClientReconnectState.Connected && state != ClientReconnectState.ConnectedAndRestored)
                DeactivateChat();
        }
        private bool TryGetChatRoom(out RoomStateSnapshot room)
        {
            room = null;

            if (!isActiveAndEnabled)
                return DebugChatBlocked("ControllerDisabled");

            if (gameObject.scene.name != "GamePlay")
                return DebugChatBlocked($"InvalidScene: {gameObject.scene.name}");

            NetworkManager networkManager = NetworkManager.Singleton;

            if (networkManager == null)
                return DebugChatBlocked("NetworkManagerMissing");

            if (!networkManager.IsConnectedClient)
                return DebugChatBlocked("ClientNotConnected");

            if (networkManager.ShutdownInProgress)
                return DebugChatBlocked("NetworkShutdownInProgress");

            if (roomController == null)
                return DebugChatBlocked("RoomClientControllerMissing");

            if (!roomController.IsLocalRoomClientReady)
                return DebugChatBlocked("LocalRoomClientNotReady");

            room = roomController.CurrentRoomState;

            if (room == null)
                return DebugChatBlocked("RoomSnapshotMissing");

            if (room.RoomState != RoomState.IN_MATCH)
                return DebugChatBlocked($"InvalidRoomState: {room.RoomState}");

            if (string.IsNullOrEmpty(room.MatchSessionId))
                return DebugChatBlocked("MatchSessionIdMissing");

            if (networkManager.ServerTime.Time >= room.MatchEndTime)
                return DebugChatBlocked("MatchTimeEnded");

            if (reconnectManager == null)
                return DebugChatBlocked("ReconnectManagerMissing");

            if (reconnectManager.Context == null)
                return DebugChatBlocked("ReconnectContextMissing");

            if (reconnectManager.State != ClientReconnectState.Connected && reconnectManager.State != ClientReconnectState.ConnectedAndRestored)
                return DebugChatBlocked($"InvalidReconnectState: {reconnectManager.State}");

            if (reconnectManager.Context.RoomId != room.RoomId)
                return DebugChatBlocked("RoomIdMismatch");

            if (reconnectManager.Context.MatchSessionId != room.MatchSessionId)
                return DebugChatBlocked("MatchSessionIdMismatch");

            ChatNetworkBridge bridge = ChatNetworkBridge.Instance;

            if (bridge == null)
                return DebugChatBlocked("ChatNetworkBridgeMissing");

            if (!bridge.IsSpawned)
                return DebugChatBlocked("ChatNetworkBridgeNotSpawned");

            if (room.Players == null)
                return DebugChatBlocked("RoomPlayersMissing");

            foreach (RoomPlayerSnapshot player in room.Players)
            {
                if (player != null && player.ClientId == networkManager.LocalClientId)
                {
                    lastChatBlockReason = null;
                    return true;
                }
            }

            return DebugChatBlocked($"LocalPlayerNotFound: {networkManager.LocalClientId}");
        }

        private void RefreshChatAvailability()
        {
            if (!TryGetChatRoom(out RoomStateSnapshot room))
            {
                DeactivateChat();
                return;
            }

            ActivateChat(room.GameMode, room.MatchSessionId);
        }
        private bool DebugChatBlocked(string reason)
        {
            if (lastChatBlockReason != reason)
            {
                lastChatBlockReason = reason;
                Debug.LogWarning($"[CHAT-BLOCKED] {reason}");
            }

            return false;
        }
    }
}