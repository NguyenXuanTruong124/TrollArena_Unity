using System.Runtime.CompilerServices;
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
        private const float MovementSendRate = 30f;
        private float nextMovementSendTime;

        private void Awake()    
        {
            networkPlayerMovement = GetComponent<NetworkPlayerMovement>();
            inputActions = new TrollArenaInputActions();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (!IsOwner) return;
            mainCamera = UnityEngine.Camera.main.transform;
            inputActions.Player.Enable();
        }

        private void Update()
        {
            if (!IsOwner || !IsSpawned) return;
            if (NetworkManager.Singleton == null) return;
            if (!NetworkManager.Singleton.IsClient) return;
            if (!NetworkManager.Singleton.IsConnectedClient) return;
            if (mainCamera == null) return;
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
            if (Time.unscaledTime >= nextMovementSendTime)
            {
                nextMovementSendTime = Time.unscaledTime + (1f / MovementSendRate);
                networkPlayerMovement.SubmitMovementInputRpc(movementInput);
            }

        }

        public override void OnNetworkDespawn()
        {

            if (!IsOwner) return;
            inputActions.Player.Disable();
            base.OnNetworkDespawn();
        }

        private void OnDestroy()
        {
            inputActions?.Dispose();
        }
    }
}
