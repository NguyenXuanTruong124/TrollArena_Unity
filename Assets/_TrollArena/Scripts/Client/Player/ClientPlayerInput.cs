using TrollArena.Client.Chat;
using TrollArena.Client.Network;
using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Player
{
    [RequireComponent(typeof(NetworkPlayerMovement))]
    public class ClientPlayerInput : NetworkBehaviour
    {
        private NetworkPlayerMovement networkPlayerMovement;
        private TrollArenaInputActions inputActions;
        private Transform mainCamera;
        private NetworkPlayerState playerState;

        private float movementAccumulator;
        private uint nextInputSequence;
        private string diagnosticLocalInputOperation;
        private string diagnosticRpcOperation;
        public void DiagnosticInputState(string eventName)
        {
            TrollArena.Client.Network.ClientReconnectManager.DiagnosticEvent(eventName, $"Component=ClientPlayerInput | CharacterObjectId={NetworkObjectId} | OwnerClientId={OwnerClientId} | IsOwner={IsOwner} | Enabled={enabled} | ActionMapEnabled={inputActions?.Player.enabled} | PredictionPresent={movementPrediction != null} | PredictionReady={movementPrediction?.DiagnosticReady} | Sequence={nextInputSequence} | InputEpoch={networkPlayerMovement?.MovementEpoch} | Alive={playerState?.IsAlive.Value} | Forced={networkPlayerMovement?.IsForcedMovementLocked} | RespawnAckPending={networkPlayerMovement?.IsWaitingForRespawnAck}");
        }

        private bool jumpBuffered;
        private bool sprintHeld;
        public bool IsSprintHeld => !ClientChatInputLock.IsInputBlocked && (sprintHeld || (inputActions != null && inputActions.Player.Sprint.IsPressed()));

        [SerializeField]
        private ClientPlayerMovementPrediction movementPrediction;

        private void Awake()
        {
            networkPlayerMovement = GetComponent<NetworkPlayerMovement>();
            playerState = GetComponent<NetworkPlayerState>();
            inputActions = new TrollArenaInputActions();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            if (IsOwner)
            {
                EnableInput();
            }
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner)
            {
                DisableInput();
            }
            base.OnNetworkDespawn();
        }

        public override void OnGainedOwnership()
        {
            base.OnGainedOwnership();
            DiagnosticInputState("OWNERSHIP_GAINED");
            Debug.Log($"[PLAYER INPUT] OnGainedOwnership ClientId={OwnerClientId}");
            EnableInput();
        }

        public override void OnLostOwnership()
        {
            DiagnosticInputState("OWNERSHIP_LOST");
            DisableInput();
            base.OnLostOwnership();
        }

        private void EnableInput()
        {
            RefreshMainCamera();
            if (inputActions == null) inputActions = new TrollArenaInputActions();

            inputActions.Player.Enable();
            if (networkPlayerMovement != null)
            {
                networkPlayerMovement.RespawnTeleportReceived -= HandleRespawnTeleport;
                networkPlayerMovement.RespawnTeleportReceived += HandleRespawnTeleport;
            }
            inputActions.Player.Jump.performed -= HandleJumpPerformed;
            inputActions.Player.Jump.performed += HandleJumpPerformed;
            inputActions.Player.Sprint.performed -= HandleSprintPerformed;
            inputActions.Player.Sprint.performed += HandleSprintPerformed;
            inputActions.Player.Sprint.canceled -= HandleSprintCanceled;
            inputActions.Player.Sprint.canceled += HandleSprintCanceled;

            nextInputSequence = 0;
            movementAccumulator = 0f;
            jumpBuffered = false;
            sprintHeld = false;
        }

        private void DisableInput()
        {
            if (networkPlayerMovement != null)
            {
                networkPlayerMovement.RespawnTeleportReceived -= HandleRespawnTeleport;
            }
            if (inputActions != null)
            {
                inputActions.Player.Jump.performed -= HandleJumpPerformed;
                inputActions.Player.Sprint.performed -= HandleSprintPerformed;
                inputActions.Player.Sprint.canceled -= HandleSprintCanceled;
                inputActions.Player.Disable();
            }
            nextInputSequence = 0;
            movementAccumulator = 0f;
            jumpBuffered = false;
            sprintHeld = false;
            mainCamera = null;
        }

        private void HandleJumpPerformed(
            UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (ClientChatInputLock.IsInputBlocked) return;
            jumpBuffered = true;
        }

        private void HandleSprintPerformed(
            UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (ClientChatInputLock.IsInputBlocked) return;
            sprintHeld = true;
        }

        private void HandleSprintCanceled(
            UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            sprintHeld = false;
        }

        private void Update()
        {
            if (TrollArena.Client.Network.ClientReconnectManager.Instance?.InputSuspended == true)
            { 
                movementAccumulator = 0f; 
                jumpBuffered = sprintHeld = false; 
                return; 
            }
            if (!IsOwner || !IsSpawned) return;

            if (NetworkManager.Singleton == null) return;

            if (!NetworkManager.Singleton.IsClient) return;

            if (!NetworkManager.Singleton.IsConnectedClient) return;

            if (mainCamera == null)
            {
                RefreshMainCamera();
            }

            if (playerState != null && !playerState.IsAlive.Value)
            {
                movementAccumulator = 0f;
                jumpBuffered = false;
                return;
            }
            bool chatInputBlocked = ClientChatInputLock.IsInputBlocked;
            if (chatInputBlocked)
            {
                jumpBuffered = false;
                sprintHeld = false;
            }
            Vector2 movementInput = ReadMovementInput();
            if (ClientReconnectManager.Instance?.State == ClientReconnectState.ConnectedAndRestored &&
                diagnosticLocalInputOperation != ClientReconnectManager.DiagnosticOperationIdentity)
            {
                diagnosticLocalInputOperation = ClientReconnectManager.DiagnosticOperationIdentity;
                DiagnosticInputState("FIRST_LOCAL_MOVEMENT_INPUT");
                ClientReconnectManager.DiagnosticEvent("LOCAL_MOVEMENT_SAMPLE", $"Input={movementInput} | Jump={jumpBuffered} | Sprint={sprintHeld}");
            }

            movementAccumulator += Time.unscaledDeltaTime;

            while (movementAccumulator >= MovementConstants.TickDeltaTime)
            {
                movementAccumulator -= MovementConstants.TickDeltaTime;
                bool jumpPressed = jumpBuffered;
                jumpBuffered = false;
                bool sprintPressed = !chatInputBlocked && IsSprintHeld;
                SimulateMovementTick(movementInput, jumpPressed, sprintPressed);
            }
        }
        public void ClearReconnectBufferedInput()
        {
            nextInputSequence = 0;
            movementAccumulator = 0f;
            jumpBuffered = false;
            sprintHeld = false;
        }

        private void RefreshMainCamera()
        {
            if (UnityEngine.Camera.main != null)
            {
                mainCamera = UnityEngine.Camera.main.transform;
            }
        }

        private Vector2 ReadMovementInput()
        {
            Vector2 input = inputActions.Player.Move.ReadValue<Vector2>();

            if (mainCamera == null)
            {
                RefreshMainCamera();
                if (mainCamera == null)
                {
                    return input;
                }
            }

            Vector3 cameraForward = mainCamera.forward;
            Vector3 cameraRight = mainCamera.right;

            cameraForward.y = 0f;
            cameraRight.y = 0f;

            cameraForward.Normalize();
            cameraRight.Normalize();

            Vector3 worldDirection = cameraForward * input.y + cameraRight * input.x;
            worldDirection = Vector3.ClampMagnitude(worldDirection, 1f);

            Vector2 movementInput = new Vector2(worldDirection.x, worldDirection.z);

            if (inputActions.Player.TestInvalidMovement.IsPressed())
            {
                movementInput = new Vector2(float.NaN, 1f);
            }
            return movementInput;
        }

        private void SimulateMovementTick(
            Vector2 movementInput,
            bool jumpPressed,
            bool sprintPressed)
        {
            if (ClientChatInputLock.IsInputBlocked)
            {
                movementInput = Vector2.zero;
                jumpPressed = false;
                sprintPressed = false;
            }
            nextInputSequence++;

            MovementInputCommand command =
                new MovementInputCommand(
                    nextInputSequence,
                    movementInput,
                    MovementConstants.TickDeltaTime,
                    jumpPressed,
                    sprintPressed
                );
            movementPrediction.ReceiveInputCommand(command);
            networkPlayerMovement.SubmitMovementInputRpc(movementInput, jumpPressed, sprintPressed, nextInputSequence, networkPlayerMovement.MovementEpoch);
            if (TrollArena.Client.Network.ClientReconnectManager.Instance?.State == TrollArena.Client.Network.ClientReconnectState.ConnectedAndRestored &&
                diagnosticRpcOperation != TrollArena.Client.Network.ClientReconnectManager.DiagnosticOperationIdentity)
            {
                diagnosticRpcOperation = TrollArena.Client.Network.ClientReconnectManager.DiagnosticOperationIdentity;
                DiagnosticInputState("FIRST_MOVEMENT_RPC_SENT");
            }
        }

        private void OnDestroy()
        {
            inputActions?.Dispose();
        }

        private void HandleRespawnTeleport(Vector3 position, Quaternion rotation)
        {
            if (!IsOwner || !IsSpawned) return;

            if (movementPrediction == null || networkPlayerMovement == null) return;
            movementAccumulator = 0f;
            jumpBuffered = false;
            sprintHeld = false;

            movementPrediction.ResetForRespawn(position, rotation);

            networkPlayerMovement.ClientConfirmRespawn(nextInputSequence);

            Debug.Log("[RESPAWN] Client prediction reset");
        }
    }
}
