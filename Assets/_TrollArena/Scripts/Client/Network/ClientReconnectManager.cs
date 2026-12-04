using System;
using System.Collections;
using TrollArena.Client.Scene;
using TrollArena.Shared.Room;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Network
{
    public sealed class ClientReconnectManager : MonoBehaviour
    {
        public static ClientReconnectManager Instance { get; private set; }
        public static bool AutomaticReconnectEnabled => false; // Coordinated controlled activation only; controlled runtime validation required.
        public ClientReconnectState State { get; private set; }
        public ActiveMatchConnectionContext Context { get; private set; }
        public bool InputSuspended => Context != null && State != ClientReconnectState.Connected &&
            State != ClientReconnectState.ConnectedAndRestored;
        public event Action<ClientReconnectState> StateChanged;
        public event Action<ReconnectResult> SynchronizationRequired;
        // Optional extension hooks run after the concrete consumer readiness checks.
        public event Func<ReconnectResult, bool> ApplySynchronizationPresentation;
        public event Func<Unity.Netcode.NetworkObject, bool> LocalPresentationReady;
        public string SynchronizationBlockReason { get; private set; }
        private ClientMultiplayerBootstrap bootstrap;
        private Coroutine retry;
        private bool retryActive;
        private uint operation;
        private uint nextRequestId;
        private uint pendingRequestId;
        private float localBudgetEnd;
        private ReconnectResult response;
        private ReconnectResult synchronization;
        private ReconnectResult finalConfirmation;
        private ulong appliedRevision;
        private float nextAcknowledgement;
        private bool gameplaySceneRequested;
        private bool postOwnershipPrepared;
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this; DontDestroyOnLoad(gameObject);
        }
        public void Initialize(ClientMultiplayerBootstrap owner) { bootstrap = owner; }
        private void SetState(ClientReconnectState state) { if (State != state) Debug.Log("[RECONNECT] State=" + state); State = state; StateChanged?.Invoke(state); }
        public void Observe(RoomStateSnapshot snapshot)
        {
            if (snapshot == null) return;
            if (snapshot.RoomState == RoomState.ENDED || snapshot.RoomState == RoomState.LOBBY)
            {
                Cancel(); Context = null;
                SetState(snapshot.RoomState == RoomState.ENDED ? ClientReconnectState.MatchEnded : ClientReconnectState.Idle);
                return;
            }
            if (string.IsNullOrEmpty(snapshot.MatchSessionId)) return;
            bool same = Context != null && Context.MatchSessionId == snapshot.MatchSessionId && Context.RoomId == snapshot.RoomId;
            if (!same) { Cancel(); Context = new ActiveMatchConnectionContext(snapshot.RoomId, snapshot.MatchSessionId); SetState(ClientReconnectState.Connected); }
        }
        public void IntentionalExit() { Cancel(); Context = null; SetState(ClientReconnectState.IntentionalExit); }
        public void UnexpectedDisconnect()
        {
            if (Context == null || State == ClientReconnectState.IntentionalExit || State == ClientReconnectState.MatchEnded ||
                State == ClientReconnectState.Failed || retryActive) return;
            SetState(ClientReconnectState.Disconnected);
            if (!AutomaticReconnectEnabled) { Fail("SynchronizationUnavailable"); return; }
            localBudgetEnd = Time.realtimeSinceStartup + 60f;
            retryActive = true;
            retry = StartCoroutine(RetryLoop(++operation));
        }
        public void Receive(ReconnectResult result)
        {
            if (State == ClientReconnectState.Synchronizing) { ReceiveSynchronization(result); return; }
            if (result == null || Context == null || result.RoomId != Context.RoomId ||
                result.MatchSessionId != Context.MatchSessionId || result.RequestId != pendingRequestId ||
                State != ClientReconnectState.Reconnecting) return;
            response = result;
            if (result.ReconnectDeadline > 0 && NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient)
                localBudgetEnd = Mathf.Min(localBudgetEnd, Time.realtimeSinceStartup +
                    Mathf.Max(0f, (float)(result.ReconnectDeadline - NetworkManager.Singleton.ServerTime.Time)));
        }
        public void ReceiveSynchronization(ReconnectResult result)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsConnectedClient || NetworkManager.Singleton.ShutdownInProgress) return;
            if (result == null || !result.Accepted || State != ClientReconnectState.Synchronizing || synchronization == null ||
                result.RoomId != synchronization.RoomId || result.MatchSessionId != synchronization.MatchSessionId ||
                result.RequestId != synchronization.RequestId || result.ConnectionGeneration != synchronization.ConnectionGeneration ||
                result.Mode != synchronization.Mode ||
                result.TransportClientId != NetworkManager.Singleton.LocalClientId) return;
            if (result.Stage == ReconnectStage.Completed || result.Stage == ReconnectStage.ReceiptConfirmed)
            {
                if (!result.RequiresSynchronization && result.HasCharacter && result.CharacterObjectId == synchronization.CharacterObjectId &&
                    result.SynchronizationRevision == synchronization.SynchronizationRevision &&
                    result.StateFingerprint == synchronization.StateFingerprint &&
                    (finalConfirmation == null || result.Stage >= finalConfirmation.Stage)) finalConfirmation = result;
            }
            else if (result.Stage == ReconnectStage.Prepared && result.SynchronizationRevision > synchronization.SynchronizationRevision)
            { synchronization = result; appliedRevision = 0; nextAcknowledgement = 0; }
        }

        private void Update()
        {
            if (State != ClientReconnectState.Synchronizing || synchronization == null) return;
            var network = NetworkManager.Singleton;
            var currentRoom = RoomClientController.Instance?.CurrentRoomState;
            if (network == null || !network.IsConnectedClient || network.ShutdownInProgress) return;
            if (currentRoom == null || currentRoom.RoomId != synchronization.RoomId || currentRoom.MatchSessionId != synchronization.MatchSessionId) return;
            if (!UnityEngine.SceneManagement.SceneManager.GetSceneByName("Gameplay").isLoaded)
            {
                if (!gameplaySceneRequested && ClientSceneManager.Instance != null)
                { gameplaySceneRequested = true; ClientSceneManager.Instance.ShowGameplay(); }
                return;
            }
            if (network == null || !network.IsConnectedClient || network.ShutdownInProgress || network.SpawnManager == null || !synchronization.HasCharacter ||
                !network.SpawnManager.SpawnedObjects.TryGetValue(synchronization.CharacterObjectId, out NetworkObject character) || !character.IsSpawned) return;
            var map = FindFirstObjectByType<TrollArena.Client.Gameplay.GameplayMapController>();
            if (map == null || !map.IsReconnectMapReady(synchronization.Map)) { SynchronizationBlockReason = "MapNotReady"; return; }
            if (!TrollArena.Shared.Gift.GiftNetworkBridge.IsReceivingReady) { SynchronizationBlockReason = "GiftBridgeNotReady"; return; }
            var setup = character.GetComponent<TrollArena.Client.Player.ClientPlayerSetup>();
            if (setup == null) return;
            if (finalConfirmation != null)
            {
                // Do not reapply the old carry/score/pose snapshot after completion: live state may already be newer.
                if (!character.IsOwner || !setup.FinalizeReconnectLocalPlayer(finalConfirmation))
                { SynchronizationBlockReason = "PostOwnershipPresentationNotReady"; return; }
                var inventoryInput = character.GetComponent<TrollArena.Client.Item.ClientInventoryInput>();
                var itemInput = character.GetComponent<TrollArena.Client.Item.ClientItemUse>();
                var interaction = character.GetComponent<TrollArena.Client.Item.ClientItemInteraction>();
                var death = character.GetComponent<TrollArena.Client.Player.ClientDeathOverlayTrigger>();
                if (inventoryInput == null || itemInput == null || interaction == null || death == null) return;
                if (!postOwnershipPrepared)
                {
                    if (!inventoryInput.PrepareReconnectOwner() || !itemInput.PrepareReconnectOwner() ||
                        !interaction.PrepareReconnectOwner() || !death.PrepareReconnectOwner()) return;
                    postOwnershipPrepared = true;
                }
                if (!inventoryInput.ReconnectOwnerReady || !itemInput.ReconnectOwnerReady ||
                    !interaction.ReconnectOwnerReady || !death.ReconnectOwnerReady) return;
                try { foreach (Func<NetworkObject, bool> ready in LocalPresentationReady?.GetInvocationList() ?? Array.Empty<Delegate>()) if (!ready(character)) return; }
                catch (Exception) { Fail("LocalPresentationFailed"); return; }
                SynchronizationBlockReason = null;
                if (finalConfirmation.Stage == ReconnectStage.Completed && Time.realtimeSinceStartup >= nextAcknowledgement)
                {
                    RoomClientController.Instance?.AcknowledgeReconnect(ToAcknowledgement(finalConfirmation, true));
                    nextAcknowledgement = Time.realtimeSinceStartup + 0.5f;
                }
                if (CompleteSynchronization(finalConfirmation.RoomId, finalConfirmation.MatchSessionId, finalConfirmation.ConnectionGeneration))
                {
                    setup.ResumeReconnectActions();
                    inventoryInput.ResumeReconnectInput(); itemInput.ResumeReconnectInput(); interaction.ResumeReconnectInput();
                    RoomClientController.Instance?.NotifyReconnectCompleted(finalConfirmation.RoomId);
                }
                return;
            }
            var room = RoomClientController.Instance?.CurrentRoomState;
            if (room == null || room.RoomId != synchronization.RoomId || room.MatchSessionId != synchronization.MatchSessionId ||
                room.RoomState != synchronization.RoomState || room.SelectedMapId != synchronization.Map || room.GameMode != synchronization.GameMode ||
                room.MatchStartTime != synchronization.MatchStartTime || room.MatchEndTime != synchronization.MatchEndTime) return;
            bool teamReady = false;
            if (room.Players == null || synchronization.VisibleObjectIds == null) return;
            foreach (var member in room.Players)
                if (member != null && member.ClientId == network.LocalClientId && (int)member.PlayerTeam == synchronization.Team) teamReady = true;
            if (!teamReady) return;
            foreach (ulong id in synchronization.VisibleObjectIds)
                if (!network.SpawnManager.SpawnedObjects.TryGetValue(id, out NetworkObject observed) || !observed.IsSpawned) return;
            if (!setup.PrepareReconnectReplica(synchronization)) { SynchronizationBlockReason = "ReplicatedCharacterBaselineNotReady"; return; }
            if (appliedRevision != synchronization.SynchronizationRevision)
            {
                var carry = FindFirstObjectByType<TrollArena.Client.Gift.ClientCarryState>();
                if (carry == null || synchronization.GiftIds == null || synchronization.GiftTypes == null || synchronization.GiftWeights == null ||
                    synchronization.GiftIds.Length != synchronization.GiftTypes.Length || synchronization.GiftIds.Length != synchronization.GiftWeights.Length) return;
                var gifts = new TrollArena.Shared.Gift.CarriedGiftSnapshot[synchronization.GiftIds.Length];
                for (int i = 0; i < gifts.Length; i++) gifts[i] = new TrollArena.Shared.Gift.CarriedGiftSnapshot(
                    synchronization.GiftIds[i], (TrollArena.Shared.Gift.ScoringGiftType)synchronization.GiftTypes[i], synchronization.GiftWeights[i]);
                var carrySnapshot = new TrollArena.Shared.Gift.PlayerCarrySnapshot(network.LocalClientId, gifts);
                var carryHud = FindFirstObjectByType<TrollArena.Client.UI.CarryHUDController>();
                var scoreReplay = FindFirstObjectByType<TrollArena.Client.Gift.ClientScoreState>();
                if (carryHud == null || !carryHud.ApplyReconnectSnapshot(synchronization, carrySnapshot) ||
                    scoreReplay == null || !scoreReplay.ApplyReconnectSnapshot(synchronization)) return;
                carry.ApplySnapShot(carryHud.SelectReconnectSnapshot(carrySnapshot, synchronization.SynchronizationRevision));
                TrollArena.Shared.Gift.GiftNetworkBridge.RegisterReconnectBaseline(synchronization.SynchronizationRevision,
                    network.LocalClientId, synchronization.ScoreClientIds);
                if (!scoreReplay.RefreshReconnectPresentation()) { SynchronizationBlockReason = "ScorePresentationNotReady"; return; }
                try { foreach (Func<ReconnectResult, bool> apply in ApplySynchronizationPresentation?.GetInvocationList() ?? Array.Empty<Delegate>()) if (!apply(synchronization)) return; }
                catch (Exception) { Fail("PresentationReplayFailed"); return; }
                var scores = FindFirstObjectByType<TrollArena.Client.Gift.ClientScoreState>();
                if (scores == null || synchronization.ScoreClientIds == null || synchronization.Scores == null ||
                    synchronization.ScoreClientIds.Length != synchronization.Scores.Length) return;
                appliedRevision = synchronization.SynchronizationRevision;
                SynchronizationBlockReason = null;
            }
            if (Time.realtimeSinceStartup >= nextAcknowledgement)
            {
                RoomClientController.Instance?.AcknowledgeReconnect(ToAcknowledgement(synchronization, false));
                nextAcknowledgement = Time.realtimeSinceStartup + 0.5f; // Resend an applied ACK, never a readiness delay.
            }
        }
        private static ReconnectRequest ToAcknowledgement(ReconnectResult snapshot, bool finalReceipt) => new ReconnectRequest {
            RoomId = snapshot.RoomId, MatchSessionId = snapshot.MatchSessionId, RequestId = snapshot.RequestId,
            ConnectionGeneration = snapshot.ConnectionGeneration, SynchronizationRevision = snapshot.SynchronizationRevision,
            CharacterObjectId = snapshot.CharacterObjectId, StateFingerprint = snapshot.StateFingerprint,
            FinalReceipt = finalReceipt, Mode = snapshot.Mode
        };
        private IEnumerator RetryLoop(uint token)
        {
            while (operation == token && Context != null && Time.realtimeSinceStartup < localBudgetEnd)
            {
                var network = NetworkManager.Singleton;
                if (network == null || bootstrap == null) break;
                SetState(ClientReconnectState.Reconnecting);
                network.Shutdown();
                float attemptEnd = Mathf.Min(localBudgetEnd, Time.realtimeSinceStartup + 12f);
                while ((network.IsListening || network.ShutdownInProgress) && Time.realtimeSinceStartup < attemptEnd)
                    yield return null;
                if (network.IsListening || network.ShutdownInProgress) break;
                bool credentialReady = false;
                yield return RefreshReconnectCredential(token, attemptEnd, ready => credentialReady = ready);
                if (operation != token) yield break;
                if (!credentialReady)
                {
                    SetState(ClientReconnectState.WaitingToRetry);
                    float retryAt = Time.realtimeSinceStartup + 3f;
                    while (operation == token && Time.realtimeSinceStartup < retryAt && Time.realtimeSinceStartup < localBudgetEnd) yield return null;
                    continue;
                }
                ManagedRoomInfo endpoint = null;
                var api = bootstrap.GetComponent<ServerManagerApi>() ?? FindFirstObjectByType<ServerManagerApi>();
                if (api == null) break;
                bool lookupDone = false;
                StartCoroutine(api.GetRoom(Context.RoomId,
                    value => { if (operation == token) { endpoint = value; lookupDone = true; } },
                    error => { if (operation == token) lookupDone = true; },
                    () => operation != token || Time.realtimeSinceStartup >= attemptEnd,
                    Mathf.Max(1f, attemptEnd - Time.realtimeSinceStartup)));
                while (!lookupDone && operation == token && Time.realtimeSinceStartup < attemptEnd) yield return null;
                if (!lookupDone) yield return null;
                if (operation != token) yield break;
                response = null;
                if (endpoint != null && Time.realtimeSinceStartup < attemptEnd &&
                    bootstrap.SetServerEndpoint(endpoint.serverIp, endpoint.port, endpoint.relayTicket))
                {
                    bootstrap.Connect();
                    while ((!network.IsConnectedClient || RoomClientController.Instance == null ||
                        !RoomClientController.Instance.IsLocalRoomClientReady) && Time.realtimeSinceStartup < attemptEnd)
                        yield return null;
                    if (network.IsConnectedClient && RoomClientController.Instance != null && RoomClientController.Instance.IsLocalRoomClientReady)
                    {
                        RoomClientController.Instance.RequestReconnect(new ReconnectRequest { RoomId = Context.RoomId,
                            MatchSessionId = Context.MatchSessionId, Mode = ReconnectMode.Auto, RequestId = pendingRequestId = ++nextRequestId });
                        while (response == null && Time.realtimeSinceStartup < attemptEnd) yield return null;
                        if (response != null && response.Accepted)
                        {
                            finalConfirmation = null; postOwnershipPrepared = false;
                            appliedRevision = 0; nextAcknowledgement = 0;
                            synchronization = response;
                            SetState(ClientReconnectState.Synchronizing); SynchronizationRequired?.Invoke(response);
                            float syncEnd = Mathf.Min(localBudgetEnd, Time.realtimeSinceStartup + 15f);
                            while (State == ClientReconnectState.Synchronizing && operation == token && Time.realtimeSinceStartup < syncEnd)
                                yield return null;
                            if (State == ClientReconnectState.ConnectedAndRestored) { retry = null; retryActive = false; yield break; }
                        }
                        else if (response != null && response.FailureReason != ReconnectFailureReason.RestoreInProgress &&
                            response.FailureReason != ReconnectFailureReason.RestoreFailed) break;
                    }
                }
                network.Shutdown();
                SetState(ClientReconnectState.WaitingToRetry);
                float next = Time.realtimeSinceStartup + 3f;
                while (operation == token && Time.realtimeSinceStartup < next && Time.realtimeSinceStartup < localBudgetEnd)
                    yield return null;
            }
            retry = null;
            retryActive = false;
            if (operation == token) Fail(response?.FailureReason.ToString() ?? "ReconnectBudgetExpired");
        }
        // Only the final-confirmation path can resume local input.
        private bool CompleteSynchronization(string roomId, string matchSessionId, uint connectionGeneration)
        {
            if (State != ClientReconnectState.Synchronizing || synchronization == null || Context == null ||
                finalConfirmation == null || finalConfirmation.Stage != ReconnectStage.ReceiptConfirmed ||
                finalConfirmation.RoomId != roomId || finalConfirmation.MatchSessionId != matchSessionId ||
                finalConfirmation.ConnectionGeneration != connectionGeneration ||
                finalConfirmation.RequestId != synchronization.RequestId ||
                finalConfirmation.Mode != synchronization.Mode ||
                finalConfirmation.SynchronizationRevision != synchronization.SynchronizationRevision ||
                Context.RoomId != roomId || Context.MatchSessionId != matchSessionId ||
                synchronization.ConnectionGeneration != connectionGeneration) return false;
            SetState(ClientReconnectState.ConnectedAndRestored); return true;
        }
        private void Fail(string reason)
        {
            Debug.LogWarning("[RECONNECT] Stopped: " + reason + " | Readiness=" + SynchronizationBlockReason);
            SetState(ClientReconnectState.Failed);
            retryActive = false;
            NetworkManager.Singleton?.Shutdown();
            ClientSceneManager.Instance?.ShowRoomMenu();
            // Keep Context for manual rejoin. Never clear backend match membership here.
        }
        public void PrepareManualSynchronization(ReconnectResult result)
        {
            var network = NetworkManager.Singleton;
            if (result == null || !result.Accepted || result.Stage != ReconnectStage.Prepared || !result.RequiresSynchronization ||
                network == null || !network.IsConnectedClient || network.ShutdownInProgress || result.TransportClientId != network.LocalClientId) return;
            Cancel();
            Context = new ActiveMatchConnectionContext(result.RoomId, result.MatchSessionId);
            synchronization = result;
            SetState(ClientReconnectState.Synchronizing);
            SynchronizationRequired?.Invoke(result);
            retryActive = true;
            retry = StartCoroutine(WaitForManualSynchronization(operation));
        }
        private IEnumerator WaitForManualSynchronization(uint token)
        {
            float end = Time.realtimeSinceStartup + 15f;
            while (operation == token && State == ClientReconnectState.Synchronizing && Time.realtimeSinceStartup < end)
                yield return null;
            retry = null; retryActive = false;
            if (operation == token && State == ClientReconnectState.Synchronizing) Fail("RestoreTimeout");
        }
        private void Cancel()
        {
            operation++; if (retry != null) StopCoroutine(retry);
            retry = null; response = synchronization = null;
            postOwnershipPrepared = false;
            finalConfirmation = null; appliedRevision = 0; nextAcknowledgement = 0; SynchronizationBlockReason = null;
            gameplaySceneRequested = false;
            retryActive = false;
        }
        private IEnumerator RefreshReconnectCredential(uint token, float end, Action<bool> done)
        {
            var auth = TrollArena.Client.Auth.AuthManager.Instance;
            if (auth == null || !auth.IsLoggedIn) { done(false); yield break; }
            while (auth.IsRefreshingToken && operation == token && Time.realtimeSinceStartup < end) yield return null;
            if (operation != token || auth.IsRefreshingToken || Time.realtimeSinceStartup >= end) { done(false); yield break; }
            if (string.IsNullOrEmpty(auth.RefreshToken)) { done(!string.IsNullOrEmpty(auth.AccessToken)); yield break; }
            bool finished = false, succeeded = false;
            auth.TryRefreshToken(() => { if (operation == token) { finished = true; succeeded = true; } },
                error => { if (operation == token) finished = true; });
            while (!finished && operation == token && Time.realtimeSinceStartup < end) yield return null;
            done(operation == token && finished && succeeded && !string.IsNullOrEmpty(auth.AccessToken));
        }
        private void OnDestroy() { Cancel(); if (Instance == this) Instance = null; }
    }
}
