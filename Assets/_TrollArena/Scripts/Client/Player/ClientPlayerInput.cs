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

        private float movementAccumulator;
        private uint nextInputSequence;

        private bool jumpBuffered;

        [SerializeField]
        private ClientPlayerMovementPrediction movementPrediction;

        private void Awake()
        {
            networkPlayerMovement = GetComponent<NetworkPlayerMovement>();

            inputActions = new TrollArenaInputActions();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            if (!IsOwner)
                return;

            if (UnityEngine.Camera.main != null)
            {
                mainCamera = UnityEngine.Camera.main.transform;
            }

            inputActions.Player.Enable();

            inputActions.Player.Jump.performed +=
                HandleJumpPerformed;

            nextInputSequence = 0;
            movementAccumulator = 0f;
            jumpBuffered = false;
        }

        private void HandleJumpPerformed(
            UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            jumpBuffered = true;
        }

        private void Update()
        {
            if (!IsOwner || !IsSpawned)
                return;

            if (NetworkManager.Singleton == null)
                return;

            if (!NetworkManager.Singleton.IsClient)
                return;

            if (!NetworkManager.Singleton.IsConnectedClient)
                return;

            if (mainCamera == null)
                return;

            Vector2 movementInput =
                ReadMovementInput();

            movementAccumulator +=
                Time.unscaledDeltaTime;

            while (movementAccumulator >=
                   MovementConstants.TickDeltaTime)
            {
                movementAccumulator -=
                    MovementConstants.TickDeltaTime;

                bool jumpPressed =
                    jumpBuffered;

                jumpBuffered = false;

                SimulateMovementTick(
                    movementInput,
                    jumpPressed
                );
            }
        }

        private Vector2 ReadMovementInput()
        {
            Vector2 input = inputActions.Player.Move.ReadValue<Vector2>();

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
            bool jumpPressed)
        {
            nextInputSequence++;

            MovementInputCommand command =
                new MovementInputCommand(
                    nextInputSequence,
                    movementInput,
                    MovementConstants.TickDeltaTime,
                    jumpPressed
                );
            movementPrediction.ReceiveInputCommand(
                command
            );

            networkPlayerMovement
                .SubmitMovementInputRpc(
                    movementInput,
                    jumpPressed,
                    nextInputSequence
                );
        }

        public override void OnNetworkDespawn()
        {
            if (!IsOwner)
            {
                base.OnNetworkDespawn();
                return;
            }

            inputActions.Player.Jump.performed -=
                HandleJumpPerformed;

            inputActions.Player.Disable();

            nextInputSequence = 0;
            movementAccumulator = 0f;
            jumpBuffered = false;

            base.OnNetworkDespawn();
        }

        private void OnDestroy()
        {
            inputActions?.Dispose();
        }
    }
}