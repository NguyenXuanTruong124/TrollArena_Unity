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
        public static bool AutomaticReconnectEnabled => true; // Controlled Step 09 runtime validation only; restore false after testing.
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
        private const float ReconnectDuration = 60f;
        private const float RetryDelay = 3f;

        private float nextRetryAt;
        private bool retryNowRequested;

        public int CurrentAttempt { get; private set; }

        public bool IsAutomaticReconnecting { get; private set; }

        public bool IsReconnectUIVisible =>
            Context != null &&
            (State == ClientReconnectState.Disconnected ||
             State == ClientReconnectState.Reconnecting ||
             State == ClientReconnectState.WaitingToRetry ||
             State == ClientReconnectState.Synchronizing);

        public float RemainingSeconds =>
            IsReconnectUIVisible
                ? Mathf.Max(0f, localBudgetEnd - Time.realtimeSinceStartup)
                : 0f;

        public float RetryRemainingSeconds =>
            State == ClientReconnectState.WaitingToRetry
                ? Mathf.Max(0f, nextRetryAt - Time.realtimeSinceStartup)
                : 0f;

        public bool CanRetryNow =>
            IsAutomaticReconnecting &&
            retryActive &&
            State == ClientReconnectState.WaitingToRetry &&
            RemainingSeconds > 0f &&
            !retryNowRequested;
        private ReconnectResult response;
        private ReconnectResult synchronization;
        private ReconnectResult finalConfirmation;
        private ulong appliedRevision;
        private float nextAcknowledgement;
        private bool gameplaySceneRequested;
        private bool postOwnershipPrepared;
        private readonly System.Collections.Generic.Dictionary<string, string> diagnosticReasons = new();
        private string diagnosticLastStage;
        private string diagnosticResponseKey;
        private const double MatchTimeTolerance = 0.000001d;
#if UNITY_EDITOR
        private int debugFailedAttempts;

        public void DebugSimulateFailedAttempts(int count)
        {
            debugFailedAttempts = Mathf.Max(0, count);
        }
#endif
        private static bool IsSameMatchTime(double actual, double expected)
        {
            return System.Math.Abs(actual - expected)
                <= MatchTimeTolerance;
        }
        public void DiagnosticResponse(ReconnectResult result)
        {
            string key = $"{result.RoomId}:{result.MatchSessionId}:{result.RequestId}:{result.ConnectionGeneration}:{result.SynchronizationRevision}:{result.Stage}:{result.Accepted}:{result.FailureReason}";
            if (diagnosticResponseKey == key) return;
            diagnosticResponseKey = key;
            DiagnosticEvent("RESTORE_RESPONSE", $"ResponseRoom={result.RoomId} | ResponseMatch={result.MatchSessionId} | ResponseRequest={result.RequestId} | ResponseGeneration={result.ConnectionGeneration} | ResponseRevision={result.SynchronizationRevision} | Stage={result.Stage} | Accepted={result.Accepted} | Reason={result.FailureReason} | CharacterObjectId={(result.HasCharacter ? result.CharacterObjectId.ToString() : "unavailable")} | Mode={result.Mode}");
        }
        public static ulong? DiagnosticExpectedCharacter => Instance?.synchronization?.HasCharacter == true ? Instance.synchronization.CharacterObjectId : (ulong?)null;
        public static string DiagnosticOperationIdentity => $"{Instance?.operation}:{Instance?.synchronization?.ConnectionGeneration}";
        public static void DiagnosticEvent(string eventName, string detail)
        {
            try
            {
                var manager = Instance;
                var snapshot = manager?.synchronization;
                var provider = TrollArena.Client.Player.LocalPlayerProvider.LocalPlayer;
                NetworkObject character = null;
                if (snapshot?.HasCharacter == true && NetworkManager.Singleton?.SpawnManager != null)
                    NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(snapshot.CharacterObjectId, out character);
                Debug.Log($"[RECONNECT-DIAG][{eventName}] Utc={DateTime.UtcNow:O} | RoomId={snapshot?.RoomId ?? manager?.Context?.RoomId} | MatchSessionId={snapshot?.MatchSessionId ?? manager?.Context?.MatchSessionId} | UserId={TrollArena.Client.Auth.AuthManager.Instance?.CurrentUser?.id} | LocalClientId={NetworkManager.Singleton?.LocalClientId} | Operation={manager?.operation} | Request={snapshot?.RequestId} | Generation={snapshot?.ConnectionGeneration} | Revision={snapshot?.SynchronizationRevision} | ExpectedCharacterObjectId={DiagnosticExpectedCharacter} | OwnerClientId={character?.OwnerClientId} | IsOwner={character?.IsOwner} | ProviderCharacterObjectId={provider?.NetworkObjectId} | State={manager?.State} | InputSuspended={manager?.InputSuspended} | {detail}");
            }
            catch (Exception) { /* Diagnostics must never interrupt restoration. */ }
        }
        public void DiagnosticBlocked(string channel, string reason)
        {
            if (channel == "PRE_READY_BLOCKED" && finalConfirmation != null) channel = "POST_READY_BLOCKED";
            string key = $"{operation}:{synchronization?.ConnectionGeneration}:{synchronization?.SynchronizationRevision}:{reason}";
            if (diagnosticReasons.TryGetValue(channel, out string previous) && previous == key) return;
            diagnosticReasons[channel] = key;
            DiagnosticEvent(channel, "Reason=" + reason);
        }
        public bool DiagnosticReady(bool ready, string reason, bool post = false)
        {
            if (!ready) DiagnosticBlocked(post ? "POST_READY_BLOCKED" : "PRE_READY_BLOCKED", reason);
            return ready;
        }
        private void DiagnosticStage(string stage)
        {
            diagnosticLastStage = stage;
            DiagnosticEvent(stage, "Scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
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
            if (Context == null ||
                State == ClientReconnectState.IntentionalExit ||
                State == ClientReconnectState.MatchEnded ||
                State == ClientReconnectState.Failed ||
                retryActive)
                return;

            response = null;
            synchronization = null;
            finalConfirmation = null;

            gameplaySceneRequested = false;
            postOwnershipPrepared = false;

            appliedRevision = 0;
            nextAcknowledgement = 0;
            pendingRequestId = 0;

            SynchronizationBlockReason = null;

            diagnosticReasons.Clear();
            diagnosticLastStage = null;
            diagnosticResponseKey = null;

            Debug.Log("[RECONNECT-AUTO] Previous restore state reset");

            //SetState(ClientReconnectState.Disconnected);

            //if (!AutomaticReconnectEnabled)
            //{
            //    Fail("SynchronizationUnavailable");
            //    return;
            //}

            //localBudgetEnd = Time.realtimeSinceStartup + 60f;

            //retryActive = true;
            //retry = StartCoroutine(RetryLoop(++operation));
            CurrentAttempt = 0;
            nextRetryAt = 0f;
            retryNowRequested = false;

            IsAutomaticReconnecting = true;

            localBudgetEnd =
                Time.realtimeSinceStartup + ReconnectDuration;

            SetState(ClientReconnectState.Disconnected);

            if (!AutomaticReconnectEnabled)
            {
                Fail("SynchronizationUnavailable");
                return;
            }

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
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsConnectedClient || NetworkManager.Singleton.ShutdownInProgress)
            { DiagnosticBlocked("CONFIRMATION_REJECTED", "NetworkNotReady"); return; }
            if (result == null || !result.Accepted || State != ClientReconnectState.Synchronizing || synchronization == null ||
                result.RoomId != synchronization.RoomId || result.MatchSessionId != synchronization.MatchSessionId ||
                result.RequestId != synchronization.RequestId || result.ConnectionGeneration != synchronization.ConnectionGeneration ||
                result.Mode != synchronization.Mode ||
                result.TransportClientId != NetworkManager.Singleton.LocalClientId)
            { DiagnosticBlocked("CONFIRMATION_REJECTED", $"EnvelopeMismatch:Accepted={result?.Accepted},State={State},BaselinePresent={synchronization != null},Room={result?.RoomId}/{synchronization?.RoomId},Match={result?.MatchSessionId}/{synchronization?.MatchSessionId},Request={result?.RequestId}/{synchronization?.RequestId},Generation={result?.ConnectionGeneration}/{synchronization?.ConnectionGeneration},Mode={result?.Mode}/{synchronization?.Mode},Transport={result?.TransportClientId}/{NetworkManager.Singleton.LocalClientId}"); return; }
            if (result.Stage == ReconnectStage.Completed || result.Stage == ReconnectStage.ReceiptConfirmed)
            {
                if (!result.RequiresSynchronization && result.HasCharacter && result.CharacterObjectId == synchronization.CharacterObjectId &&
                    result.SynchronizationRevision == synchronization.SynchronizationRevision &&
                    result.StateFingerprint == synchronization.StateFingerprint &&
                    (finalConfirmation == null || result.Stage >= finalConfirmation.Stage))
                {
                    bool changed = finalConfirmation == null || finalConfirmation.Stage != result.Stage;
                    finalConfirmation = result;
                    if (changed) DiagnosticStage(result.Stage == ReconnectStage.ReceiptConfirmed ? "RECEIPT_CONFIRMED_RECEIVED" : "COMPLETED_RECEIVED");
                }
                else DiagnosticBlocked("CONFIRMATION_REJECTED", $"CompletionMismatch:RequiresSynchronization={result.RequiresSynchronization},HasCharacter={result.HasCharacter},Object={result.CharacterObjectId}/{synchronization.CharacterObjectId},Revision={result.SynchronizationRevision}/{synchronization.SynchronizationRevision},Fingerprint={result.StateFingerprint}/{synchronization.StateFingerprint},Stage={result.Stage},PreviousStage={finalConfirmation?.Stage}");
            }
            else if (result.Stage == ReconnectStage.Prepared && result.SynchronizationRevision > synchronization.SynchronizationRevision)
            { synchronization = result; appliedRevision = 0; nextAcknowledgement = 0; DiagnosticStage("SNAPSHOT_REVISION_RECEIVED"); }
        }

        private void Update()
        {
            if (State != ClientReconnectState.Synchronizing || synchronization == null) return;
            var network = NetworkManager.Singleton;
            var currentRoom = RoomClientController.Instance?.CurrentRoomState;
            if (!DiagnosticReady(network != null && network.IsConnectedClient && !network.ShutdownInProgress, "NetworkNotReady")) return;
            if (!DiagnosticReady(currentRoom != null && currentRoom.RoomId == synchronization.RoomId && currentRoom.MatchSessionId == synchronization.MatchSessionId,
                $"RoomOrMatchMismatch:ActualRoom={currentRoom?.RoomId},ActualMatch={currentRoom?.MatchSessionId}")) return;
            if (!UnityEngine.SceneManagement.SceneManager.GetSceneByName("Gameplay").isLoaded)
            {
                if (!gameplaySceneRequested && ClientSceneManager.Instance != null)
                { gameplaySceneRequested = true; ClientSceneManager.Instance.ShowGameplay(); }
                DiagnosticBlocked("PRE_READY_BLOCKED", "GameplaySceneNotLoaded");
                return;
            }
            if (network == null || !network.IsConnectedClient || network.ShutdownInProgress || network.SpawnManager == null || !synchronization.HasCharacter ||
                !network.SpawnManager.SpawnedObjects.TryGetValue(synchronization.CharacterObjectId, out NetworkObject character) || !character.IsSpawned)
            { DiagnosticBlocked("PRE_READY_BLOCKED", "OriginalCharacterMissing:Id=" + synchronization.CharacterObjectId); return; }
            var map = FindFirstObjectByType<TrollArena.Client.Gameplay.GameplayMapController>();
            if (map == null || !map.IsReconnectMapReady(synchronization.Map)) { SynchronizationBlockReason = "MapNotReady"; DiagnosticBlocked("PRE_READY_BLOCKED", "MapNotReady:" + synchronization.Map); return; }
            if (!TrollArena.Shared.Gift.GiftNetworkBridge.IsReceivingReady) { SynchronizationBlockReason = "GiftBridgeNotReady"; DiagnosticBlocked("PRE_READY_BLOCKED", "GiftBridgeNotReady"); return; }
            var setup = character.GetComponent<TrollArena.Client.Player.ClientPlayerSetup>();
            if (!DiagnosticReady(setup != null, "PlayerSetupMissing")) return;
            if (finalConfirmation != null)
            {
                // Do not reapply the old carry/score/pose snapshot after completion: live state may already be newer.
                if (!DiagnosticReady(character.IsOwner, "OriginalCharacterNotOwned", true) || !setup.FinalizeReconnectLocalPlayer(finalConfirmation))
                { SynchronizationBlockReason = "PostOwnershipPresentationNotReady"; return; }
                var inventoryInput = character.GetComponent<TrollArena.Client.Item.ClientInventoryInput>();
                var itemInput = character.GetComponent<TrollArena.Client.Item.ClientItemUse>();
                var interaction = character.GetComponent<TrollArena.Client.Item.ClientItemInteraction>();
                var death = character.GetComponent<TrollArena.Client.Player.ClientDeathOverlayTrigger>();
                if (!DiagnosticReady(inventoryInput != null, "InventoryComponentMissing", true) || !DiagnosticReady(itemInput != null, "ItemUseComponentMissing", true) ||
                    !DiagnosticReady(interaction != null, "InteractionComponentMissing", true) || !DiagnosticReady(death != null, "DeathOverlayComponentMissing", true)) return;
                if (!postOwnershipPrepared)
                {
                    if (!DiagnosticReady(inventoryInput.PrepareReconnectOwner(), "InventoryOwnerBindingNotReady", true) || !DiagnosticReady(itemInput.PrepareReconnectOwner(), "ItemUseBindingNotReady", true) ||
                        !DiagnosticReady(interaction.PrepareReconnectOwner(), "InteractionBindingNotReady", true) || !DiagnosticReady(death.PrepareReconnectOwner(), "DeathOverlayNotReady", true)) return;
                    postOwnershipPrepared = true;
                }
                if (!DiagnosticReady(inventoryInput.ReconnectOwnerReady, "InventoryOwnerBindingNotReady", true) || !DiagnosticReady(itemInput.ReconnectOwnerReady, "ItemUseBindingNotReady", true) ||
                    !DiagnosticReady(interaction.ReconnectOwnerReady, "InteractionBindingNotReady", true) || !DiagnosticReady(death.ReconnectOwnerReady, "DeathOverlayNotReady", true)) return;
                try { foreach (Func<NetworkObject, bool> ready in LocalPresentationReady?.GetInvocationList() ?? Array.Empty<Delegate>()) if (!DiagnosticReady(ready(character), "OptionalLocalPresentationHookNotReady", true)) return; }
                catch (Exception) { Fail("LocalPresentationFailed"); return; }
                SynchronizationBlockReason = null;
                if (finalConfirmation.Stage == ReconnectStage.Completed && Time.realtimeSinceStartup >= nextAcknowledgement)
                {
                    RoomClientController.Instance?.AcknowledgeReconnect(ToAcknowledgement(finalConfirmation, true));
                    if (diagnosticLastStage != "FINAL_RECEIPT_SENT") DiagnosticStage("FINAL_RECEIPT_SENT");
                    nextAcknowledgement = Time.realtimeSinceStartup + 0.5f;
                }
                if (CompleteSynchronization(finalConfirmation.RoomId, finalConfirmation.MatchSessionId, finalConfirmation.ConnectionGeneration))
                {
                    setup.ResumeReconnectActions();
                    inventoryInput.ResumeReconnectInput(); itemInput.ResumeReconnectInput(); interaction.ResumeReconnectInput();
                    DiagnosticStage("INPUT_RESUMED");
                    character.GetComponent<TrollArena.Client.Player.ClientPlayerInput>()?.DiagnosticInputState("INPUT_RESUMED");
                    RoomClientController.Instance?.NotifyReconnectCompleted(finalConfirmation.RoomId);
                }
                return;
            }
            var room = RoomClientController.Instance?.CurrentRoomState;
            if (room == null)
            {
                DiagnosticBlocked("PRE_READY_BLOCKED", "RoomSnapshotMissing");
                return;
            }

            if (room.RoomId != synchronization.RoomId)
            {
                DiagnosticBlocked(
                    "PRE_READY_BLOCKED",
                    $"RoomIdMismatch: Actual={room.RoomId}, " +
                    $"Expected={synchronization.RoomId}"
                );
                return;
            }

            if (room.MatchSessionId != synchronization.MatchSessionId)
            {
                DiagnosticBlocked(
                    "PRE_READY_BLOCKED",
                    $"MatchSessionIdMismatch: Actual={room.MatchSessionId}, " +
                    $"Expected={synchronization.MatchSessionId}"
                );
                return;
            }

            if (room.RoomState != synchronization.RoomState)
            {
                DiagnosticBlocked(
                    "PRE_READY_BLOCKED",
                    $"RoomStateMismatch: Actual={room.RoomState}, " +
                    $"Expected={synchronization.RoomState}"
                );
                return;
            }

            if (room.SelectedMapId != synchronization.Map)
            {
                DiagnosticBlocked(
                    "PRE_READY_BLOCKED",
                    $"MapMismatch: Actual={room.SelectedMapId}, " +
                    $"Expected={synchronization.Map}"
                );
                return;
            }

            if (room.GameMode != synchronization.GameMode)
            {
                DiagnosticBlocked(
                    "PRE_READY_BLOCKED",
                    $"GameModeMismatch: Actual={room.GameMode}, " +
                    $"Expected={synchronization.GameMode}"
                );
                return;
            }

            if (!IsSameMatchTime(room.MatchStartTime, synchronization.MatchStartTime))
            {
                double delta = System.Math.Abs(
                    room.MatchStartTime - synchronization.MatchStartTime
                );

                DiagnosticBlocked(
                    "PRE_READY_BLOCKED",
                    $"MatchStartTimeMismatch: " +
                    $"Actual={room.MatchStartTime:R}, " +
                    $"Expected={synchronization.MatchStartTime:R}, " +
                    $"Delta={delta:R}"
                );

                return;
            }

            if (!IsSameMatchTime(room.MatchEndTime, synchronization.MatchEndTime))
            {
                double delta = System.Math.Abs(
                    room.MatchEndTime - synchronization.MatchEndTime
                );

                DiagnosticBlocked(
                    "PRE_READY_BLOCKED",
                    $"MatchEndTimeMismatch: " +
                    $"Actual={room.MatchEndTime:R}, " +
                    $"Expected={synchronization.MatchEndTime:R}, " +
                    $"Delta={delta:R}"
                );

                return;
            }
            bool teamReady = false;
            if (!DiagnosticReady(room.Players != null && synchronization.VisibleObjectIds != null, "RosterOrVisibilityManifestMissing")) return;
            foreach (var member in room.Players)
                if (member != null && member.ClientId == network.LocalClientId && (int)member.PlayerTeam == synchronization.Team) teamReady = true;
            if (!DiagnosticReady(teamReady, "LocalMembershipOrTeamMismatch:ExpectedTeam=" + synchronization.Team)) return;
            foreach (ulong id in synchronization.VisibleObjectIds)
                if (!network.SpawnManager.SpawnedObjects.TryGetValue(id, out NetworkObject observed) || !observed.IsSpawned)
                { DiagnosticBlocked("PRE_READY_BLOCKED", "VisibleObjectMissing:Id=" + id); return; }
            if (!setup.PrepareReconnectReplica(synchronization)) { SynchronizationBlockReason = "ReplicatedCharacterBaselineNotReady"; DiagnosticBlocked("PRE_READY_BLOCKED", "CharacterBaseline:" + setup.DiagnosticReadinessReason); return; }
            if (appliedRevision != synchronization.SynchronizationRevision)
            {
                var carry = FindFirstObjectByType<
    TrollArena.Client.Gift.ClientCarryState>();

                if (synchronization.GiftIds == null ||
                    synchronization.GiftTypes == null ||
                    synchronization.GiftWeights == null)
                {
                    DiagnosticBlocked(
                        "PRE_READY_BLOCKED",
                        "CarryBaselineNullArrays"
                    );

                    return;
                }

                if (synchronization.GiftIds.Length !=
                        synchronization.GiftTypes.Length ||
                    synchronization.GiftIds.Length !=
                        synchronization.GiftWeights.Length)
                {
                    DiagnosticBlocked(
                        "PRE_READY_BLOCKED",
                        "CarryBaselineLengthMismatch"
                    );

                    return;
                }
                var gifts = new TrollArena.Shared.Gift.CarriedGiftSnapshot[synchronization.GiftIds.Length];
                for (int i = 0; i < gifts.Length; i++) gifts[i] = new TrollArena.Shared.Gift.CarriedGiftSnapshot(
                    synchronization.GiftIds[i], (TrollArena.Shared.Gift.ScoringGiftType)synchronization.GiftTypes[i], synchronization.GiftWeights[i]);
                var carrySnapshot = new TrollArena.Shared.Gift.PlayerCarrySnapshot(network.LocalClientId, gifts);
                var carryHud = FindFirstObjectByType<TrollArena.Client.UI.CarryHUDController>();
                var scoreReplay = FindFirstObjectByType<TrollArena.Client.Gift.ClientScoreState>();
                if (!DiagnosticReady(carryHud != null, "CarryHudMissing") || !DiagnosticReady(carryHud.ApplyReconnectSnapshot(synchronization, carrySnapshot), "CarryBaselineNotReady") ||
                    !DiagnosticReady(scoreReplay != null, "ScoreConsumerMissing") || !DiagnosticReady(scoreReplay.ApplyReconnectSnapshot(synchronization), "ScoreBaselineNotReady")) return;
                if (carry != null)
                {
                    carry.ApplySnapShot(
                        carryHud.SelectReconnectSnapshot(
                            carrySnapshot,
                            synchronization.SynchronizationRevision
                        )
                    );
                }
                TrollArena.Shared.Gift.GiftNetworkBridge.RegisterReconnectBaseline(synchronization.SynchronizationRevision, network.LocalClientId, synchronization.ScoreClientIds);
                if (!scoreReplay.RefreshReconnectPresentation()) { SynchronizationBlockReason = "ScorePresentationNotReady"; DiagnosticBlocked("PRE_READY_BLOCKED", "ScoreHudNotReady"); return; }
                try { foreach (Func<ReconnectResult, bool> apply in ApplySynchronizationPresentation?.GetInvocationList() ?? Array.Empty<Delegate>()) if (!DiagnosticReady(apply(synchronization), "OptionalPresentationHookNotReady")) return; }
                catch (Exception) { Fail("PresentationReplayFailed"); return; }
                var scores = FindFirstObjectByType<TrollArena.Client.Gift.ClientScoreState>();
                if (scores == null || synchronization.ScoreClientIds == null || synchronization.Scores == null ||
                    synchronization.ScoreClientIds.Length != synchronization.Scores.Length) { DiagnosticBlocked("PRE_READY_BLOCKED", "ScoreBaselineArraysOrConsumerNotReady"); return; }
                appliedRevision = synchronization.SynchronizationRevision;
                SynchronizationBlockReason = null;
            }
            if (Time.realtimeSinceStartup >= nextAcknowledgement)
            {
                RoomClientController.Instance?.AcknowledgeReconnect(ToAcknowledgement(synchronization, false));
                if (diagnosticLastStage != "SYNC_ACK_SENT") DiagnosticStage("SYNC_ACK_SENT");
                DiagnosticBlocked("POST_READY_BLOCKED", "CompletedConfirmationMissing");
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
            int attempt = 0;
            string stopReason = "ReconnectBudgetExpired";

            while (operation == token &&
                   Context != null &&
                   Time.realtimeSinceStartup < localBudgetEnd)
            {
                attempt++;
                CurrentAttempt = attempt;
                Debug.Log(
                    $"[RECONNECT-AUTO] Attempt={attempt} | " +
                    $"Remaining={localBudgetEnd - Time.realtimeSinceStartup:F2}s"
                );

                var network = NetworkManager.Singleton;

                if (network == null || bootstrap == null)
                {
                    stopReason = "NetworkOrBootstrapMissing";

                    Debug.LogError(
                        $"[RECONNECT-AUTO][BLOCKED] " +
                        $"NetworkMissing={network == null} | " +
                        $"BootstrapMissing={bootstrap == null}"
                    );

                    break;
                }

                SetState(ClientReconnectState.Reconnecting);

                network.Shutdown();

                float attemptEnd = Mathf.Min(
                    localBudgetEnd,
                    Time.realtimeSinceStartup + 12f
                );

                while ((network.IsListening ||
                        network.ShutdownInProgress) &&
                       Time.realtimeSinceStartup < attemptEnd)
                {
                    yield return null;
                }

                if (network.IsListening || network.ShutdownInProgress)
                {
                    stopReason = "ShutdownNotCompleted";

                    Debug.LogError(
                        $"[RECONNECT-AUTO][BLOCKED] {stopReason}"
                    );

                    break;
                }

                Debug.Log("[RECONNECT-AUTO] ShutdownCompleted");
#if UNITY_EDITOR
                if (debugFailedAttempts > 0)
                {
                    debugFailedAttempts--;

                    Debug.LogWarning(
                        $"[RECONNECT-TEST] Simulated connection failure | " +
                        $"Attempt={attempt} | " +
                        $"FailuresRemaining={debugFailedAttempts}"
                    );

                    //SetState(ClientReconnectState.WaitingToRetry);

                    //float debugRetryAt = Time.realtimeSinceStartup + 3f;

                    //while (operation == token &&
                    //       Time.realtimeSinceStartup < debugRetryAt &&
                    //       Time.realtimeSinceStartup < localBudgetEnd)
                    //{
                    //    yield return null;
                    //}

                    //continue;
                    yield return WaitBeforeRetry(token);
                    continue;
                }
#endif
                bool credentialReady = false;

                yield return RefreshReconnectCredential(
                    token,
                    attemptEnd,
                    ready => credentialReady = ready
                );

                if (operation != token)
                    yield break;

                Debug.Log(
                    $"[RECONNECT-AUTO] CredentialReady={credentialReady}"
                );

                if (!credentialReady)
                {
                    //SetState(ClientReconnectState.WaitingToRetry);

                    //float retryAt = Time.realtimeSinceStartup + 3f;

                    //while (operation == token &&
                    //       Time.realtimeSinceStartup < retryAt &&
                    //       Time.realtimeSinceStartup < localBudgetEnd)
                    //{
                    //    yield return null;
                    //}

                    //continue;
                    yield return WaitBeforeRetry(token);
                    continue;
                }

                ManagedRoomInfo endpoint = null;

                var api = bootstrap.GetComponent<ServerManagerApi>()
                    ?? FindFirstObjectByType<ServerManagerApi>();

                if (api == null)
                {
                    stopReason = "ServerManagerApiMissing";

                    Debug.LogError(
                        $"[RECONNECT-AUTO][BLOCKED] {stopReason}"
                    );

                    break;
                }

                Debug.Log(
                    $"[RECONNECT-AUTO] ServerManagerApiFound | " +
                    $"Object={api.gameObject.name} | " +
                    $"Scene={api.gameObject.scene.name}"
                );

                bool lookupDone = false;

                Debug.Log(
                    $"[RECONNECT-AUTO] LookingUpRoom={Context.RoomId}"
                );

                StartCoroutine(api.GetRoom(
                    Context.RoomId,

                    value =>
                    {
                        if (operation == token)
                        {
                            endpoint = value;
                            lookupDone = true;

                            Debug.Log(
                                $"[RECONNECT-AUTO] RoomLookupSuccess | " +
                                $"EndpointFound={endpoint != null}"
                            );
                        }
                    },

                    error =>
                    {
                        if (operation == token)
                        {
                            lookupDone = true;

                            Debug.LogWarning(
                                $"[RECONNECT-AUTO] RoomLookupFailed={error}"
                            );
                        }
                    },

                    () => operation != token ||
                          Time.realtimeSinceStartup >= attemptEnd,

                    Mathf.Max(
                        1f,
                        attemptEnd - Time.realtimeSinceStartup
                    )
                ));

                while (!lookupDone &&
                       operation == token &&
                       Time.realtimeSinceStartup < attemptEnd)
                {
                    yield return null;
                }

                if (!lookupDone)
                    yield return null;

                if (operation != token)
                    yield break;

                response = null;

                if (endpoint != null &&
                    Time.realtimeSinceStartup < attemptEnd &&
                    bootstrap.SetServerEndpoint(
                        endpoint.serverIp,
                        endpoint.port,
                        endpoint.relayTicket))
                {
                    Debug.Log(
                        "[RECONNECT-AUTO] ConnectingToDedicatedServer"
                    );

                    bootstrap.Connect();

                    while ((!network.IsConnectedClient ||
                            RoomClientController.Instance == null ||
                            !RoomClientController.Instance.IsLocalRoomClientReady) &&
                           Time.realtimeSinceStartup < attemptEnd)
                    {
                        yield return null;
                    }

                    Debug.Log(
                        $"[RECONNECT-AUTO] " +
                        $"Connected={network.IsConnectedClient} | " +
                        $"RoomClientReady=" +
                        $"{RoomClientController.Instance?.IsLocalRoomClientReady}"
                    );

                    if (network.IsConnectedClient &&
                        RoomClientController.Instance != null &&
                        RoomClientController.Instance.IsLocalRoomClientReady)
                    {
                        pendingRequestId = ++nextRequestId;

                        Debug.Log(
                            $"[RECONNECT-AUTO] SendingReconnectRequest | " +
                            $"RoomId={Context.RoomId} | " +
                            $"MatchSessionId={Context.MatchSessionId} | " +
                            $"RequestId={pendingRequestId}"
                        );

                        RoomClientController.Instance.RequestReconnect(
                            new ReconnectRequest
                            {
                                RoomId = Context.RoomId,
                                MatchSessionId = Context.MatchSessionId,
                                Mode = ReconnectMode.Auto,
                                RequestId = pendingRequestId
                            }
                        );

                        while (response == null &&
                               Time.realtimeSinceStartup < attemptEnd)
                        {
                            yield return null;
                        }

                        Debug.Log(
                            $"[RECONNECT-AUTO] " +
                            $"ResponseReceived={response != null} | " +
                            $"Accepted={response?.Accepted} | " +
                            $"Reason={response?.FailureReason}"
                        );

                        if (response != null && response.Accepted)
                        {
                            finalConfirmation = null;
                            postOwnershipPrepared = false;

                            // Reset yêu cầu load scene cho lần restore này
                            gameplaySceneRequested = false;

                            appliedRevision = 0;
                            nextAcknowledgement = 0;
                            SynchronizationBlockReason = null;

                            synchronization = response;

                            Debug.Log(
                                $"[RECONNECT-AUTO] Restore initialized | " +
                                $"Request={response.RequestId} | " +
                                $"Generation={response.ConnectionGeneration} | " +
                                $"GameplaySceneRequested={gameplaySceneRequested}"
                            );

                            SetState(
                                ClientReconnectState.Synchronizing
                            );

                            SynchronizationRequired?.Invoke(response);

                            float syncEnd = Mathf.Min(
                                localBudgetEnd,
                                Time.realtimeSinceStartup + 15f
                            );

                            while (State == ClientReconnectState.Synchronizing &&
                                   operation == token &&
                                   Time.realtimeSinceStartup < syncEnd)
                            {
                                yield return null;
                            }

                            if (State ==
                                ClientReconnectState.ConnectedAndRestored)
                            {
                                Debug.Log(
                                    "[RECONNECT-AUTO] RestoreSucceeded"
                                );

                                retry = null;
                                retryActive = false;

                                yield break;
                            }
                        }
                        else if (response != null &&
                                 response.FailureReason !=
                                 ReconnectFailureReason.RestoreInProgress &&
                                 response.FailureReason !=
                                 ReconnectFailureReason.RestoreFailed)
                        {
                            stopReason =
                                response.FailureReason.ToString();

                            Debug.LogError(
                                $"[RECONNECT-AUTO][BLOCKED] {stopReason}"
                            );

                            break;
                        }
                    }
                }
                else
                {
                    Debug.LogWarning(
                        $"[RECONNECT-AUTO] EndpointNotReady | " +
                        $"EndpointFound={endpoint != null}"
                    );
                }

                network.Shutdown();

                //SetState(ClientReconnectState.WaitingToRetry);
                yield return WaitBeforeRetry(token);
                Debug.Log("[RECONNECT-AUTO] RetryingIn3Seconds");

                float next = Time.realtimeSinceStartup + 3f;

                while (operation == token &&
                       Time.realtimeSinceStartup < next &&
                       Time.realtimeSinceStartup < localBudgetEnd)
                {
                    yield return null;
                }
            }

            retry = null;
            retryActive = false;

            if (operation == token)
            {
                Debug.LogError(
                    $"[RECONNECT-AUTO][STOPPED] " +
                    $"Reason={stopReason} | " +
                    $"Remaining={localBudgetEnd - Time.realtimeSinceStartup:F2}s"
                );

                Fail(stopReason);
            }
        }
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
            //SetState(ClientReconnectState.ConnectedAndRestored); return true;
            IsAutomaticReconnecting = false;
            retryNowRequested = false;
            nextRetryAt = 0f;

            SetState(ClientReconnectState.ConnectedAndRestored);

            return true;
        }
        private void Fail(string reason)
        {
            DiagnosticEvent("CLIENT_RESTORE_FAILED", $"Reason={reason} | LastStage={diagnosticLastStage} | LastBlocks={string.Join(";", diagnosticReasons.Values)} | SceneLoading={ClientSceneManager.Instance?.DiagnosticSceneState}");
            DiagnosticEvent("SCENE_ROUTE", "Phase=RestoreFailed | " + ClientSceneManager.Instance?.DiagnosticSceneState);
            Debug.LogWarning("[RECONNECT] Stopped: " + reason + " | Readiness=" + SynchronizationBlockReason);
            IsAutomaticReconnecting = false;
            retryNowRequested = false;
            nextRetryAt = 0f;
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
                network == null || !network.IsConnectedClient || network.ShutdownInProgress || result.TransportClientId != network.LocalClientId)
            { DiagnosticEvent("MANUAL_OPERATION", $"Phase=InitializationRejected | Accepted={result?.Accepted} | Stage={result?.Stage} | RequiresSynchronization={result?.RequiresSynchronization} | Connected={network?.IsConnectedClient} | Shutdown={network?.ShutdownInProgress} | TransportClientId={result?.TransportClientId}"); return; }
            Cancel();
            Context = new ActiveMatchConnectionContext(result.RoomId, result.MatchSessionId);
            synchronization = result;
            IsAutomaticReconnecting = false;
            localBudgetEnd = Time.realtimeSinceStartup + 15f;
            SetState(ClientReconnectState.Synchronizing);
            DiagnosticStage("MANUAL_OPERATION");
            SynchronizationRequired?.Invoke(result);
            retryActive = true;
            retry = StartCoroutine(WaitForManualSynchronization(operation));
        }
        private IEnumerator WaitForManualSynchronization(uint token)
        {
            //float end = Time.realtimeSinceStartup + 15f;
            float end = localBudgetEnd;
            while (operation == token && State == ClientReconnectState.Synchronizing && Time.realtimeSinceStartup < end)
                yield return null;
            retry = null; retryActive = false;
            if (operation == token && State == ClientReconnectState.Synchronizing) Fail("RestoreTimeout");
        }
        private void Cancel()
        {
            DiagnosticEvent("RESTORE_CANCELLED", "LastStage=" + diagnosticLastStage);
            DiagnosticEvent("SCENE_ROUTE", "Phase=RestoreCancelled | " + ClientSceneManager.Instance?.DiagnosticSceneState);
            diagnosticReasons.Clear(); diagnosticLastStage = null;
            operation++; if (retry != null) StopCoroutine(retry);
            retry = null; response = synchronization = null;
            postOwnershipPrepared = false;
            finalConfirmation = null; appliedRevision = 0; nextAcknowledgement = 0; SynchronizationBlockReason = null;
            gameplaySceneRequested = false;
            retryActive = false;
            IsAutomaticReconnecting = false;

            CurrentAttempt = 0;
            nextRetryAt = 0f;
            retryNowRequested = false;
            localBudgetEnd = 0f;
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
        private IEnumerator WaitBeforeRetry(uint token)
        {
            retryNowRequested = false;

            nextRetryAt = Time.realtimeSinceStartup + RetryDelay;

            SetState(ClientReconnectState.WaitingToRetry);

            while (operation == token &&
                   !retryNowRequested &&
                   Time.realtimeSinceStartup < nextRetryAt &&
                   Time.realtimeSinceStartup < localBudgetEnd)
            {
                yield return null;
            }

            retryNowRequested = false;
            nextRetryAt = 0f;
        }
        public void RetryNow()
        {
            if (!CanRetryNow)
                return;

            retryNowRequested = true;

            Debug.Log("[RECONNECT-UI] Retry Now requested");
        }
        public void ReturnToMenu()
        {
            if (!IsReconnectUIVisible)
                return;

            Debug.Log("[RECONNECT-UI] Return to Menu requested");

            Cancel();

            Fail("UserCancelledReconnect");
        }
    }
}
