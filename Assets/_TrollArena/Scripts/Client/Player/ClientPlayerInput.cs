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

        //test data 
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float rotationSpeed = 12f;
        [SerializeField] private float gravity = -9.81f;
        [SerializeField] private float groundedVelocity = -2f;
        private const float MovementSendRate = 30f;
        private float nextMovementSendTime;

        private CharacterController characterController;
        private float verticalVelocity;

        private void Awake()    
        {
            networkPlayerMovement = GetComponent<NetworkPlayerMovement>();
            characterController = GetComponent<CharacterController>();
            inputActions = new TrollArenaInputActions();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (!IsOwner) return;
            mainCamera = UnityEngine.Camera.main.transform;
            inputActions.Player.Enable();
            Debug.Log(
                $"[INPUT] Local player input enabled. " +
                $"OwnerClientId={OwnerClientId}"
            );
            CharacterController controller =
        GetComponent<CharacterController>();

            if (controller != null)
            {
                controller.enabled = false;
            }
        }

        private void Update()
        {
            if (!IsOwner || !IsSpawned) return;
            if (NetworkManager.Singleton == null) return;
            if (!NetworkManager.Singleton.IsClient) return;
            if (!NetworkManager.Singleton.IsConnectedClient) return;
            if (mainCamera == null)
                return;
            if (!networkPlayerMovement.IsSpawnInitialized)
                return;
            Vector2 input = inputActions.Player.Move.ReadValue<Vector2>();
            Vector3 cameraForward = mainCamera.forward;
            Vector3 cameraRight = mainCamera.right;

            cameraForward.y = 0f;
            cameraRight.y = 0f;

            cameraForward.Normalize();
            cameraRight.Normalize();

            Vector3 worldDirection = cameraForward * input.y + cameraRight * input.x;

            worldDirection = Vector3.ClampMagnitude(worldDirection, 1f);
            MoveLocalPlayer(worldDirection);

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

        private void MoveLocalPlayer(Vector3 direction)
        {
            if (characterController == null) return;

            if (direction.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation =
                    Quaternion.LookRotation(direction, Vector3.up);

                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    rotationSpeed * Time.deltaTime
                );
            }

            if (characterController.isGrounded &&
                verticalVelocity < 0f)
            {
                verticalVelocity = groundedVelocity;
            }
            else
            {
                verticalVelocity += gravity * Time.deltaTime;
            }

            Vector3 velocity = direction * moveSpeed;
            velocity.y = verticalVelocity;

            characterController.Move(
                velocity * Time.deltaTime
            );
        }
    }
}
