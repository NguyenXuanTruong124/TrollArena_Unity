using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Player
{
    public class ClientPlayerAnimator : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField]
        private Animator animator;

        [SerializeField]
        private PlayerMovementSimulation movementSimulation;

        [Header("Local Movement")]
        [SerializeField]
        private float movementThreshold = 0.1f;

        [Header("Remote Movement")]
        [SerializeField]
        private float remoteMovementThreshold = 0.01f;

        [SerializeField]
        private float remoteMovementGraceTime = 0.15f;

        private NetworkPlayerState playerState;
        private NetworkPlayerMovement networkPlayerMovement;

        private Vector3 lastRemotePosition;
        private bool hasRemotePosition;
        private float lastRemoteMovementTime;

        private static readonly int SpeedHash =
            Animator.StringToHash("Speed");

        private void Awake()
        {
            playerState =
                GetComponent<NetworkPlayerState>();

            networkPlayerMovement =
                GetComponent<NetworkPlayerMovement>();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            if (!IsOwner &&
                networkPlayerMovement != null)
            {
                networkPlayerMovement.RemoteMovementStateReceived +=
                    HandleRemoteMovementSnapshot;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (!IsOwner &&
                networkPlayerMovement != null)
            {
                networkPlayerMovement.RemoteMovementStateReceived -=
                    HandleRemoteMovementSnapshot;
            }

            hasRemotePosition = false;

            base.OnNetworkDespawn();
        }

        private void Update()
        {
            if (!IsSpawned || animator == null)
                return;

            if (IsOwner)
            {
                UpdateLocalAnimator();
            }
            else
            {
                UpdateRemoteAnimator();
            }
        }

        private void UpdateLocalAnimator()
        {
            bool isStunned =
                playerState != null &&
                playerState.IsStunned.Value;

            bool isAirborne = false;

            if (movementSimulation != null)
            {
                float verticalVelocity =
                    movementSimulation.VerticalVelocity;

                isAirborne =
                    verticalVelocity > 0.1f ||
                    verticalVelocity < -2.5f;
            }

            bool isMoving =
                movementSimulation != null &&
                movementSimulation
                    .LastMovementInput
                    .sqrMagnitude >
                movementThreshold * movementThreshold;

            // Jump và Stun hiện tại dùng Idle
            if (isAirborne || isStunned)
            {
                isMoving = false;
            }

            animator.SetFloat(
                SpeedHash,
                isMoving ? 1f : 0f
            );
        }

        private void UpdateRemoteAnimator()
        {
            bool isStunned =
                playerState != null &&
                playerState.IsStunned.Value;

            bool isMoving =
                hasRemotePosition &&
                Time.time - lastRemoteMovementTime
                    <= remoteMovementGraceTime;

            if (isStunned)
            {
                isMoving = false;
            }

            animator.SetFloat(
                SpeedHash,
                isMoving ? 1f : 0f
            );
        }

        private void HandleRemoteMovementSnapshot(
            RemoteMovementSnapshot snapshot)
        {
            Vector3 currentPosition =
                snapshot.Position;

            if (!hasRemotePosition)
            {
                lastRemotePosition =
                    currentPosition;

                hasRemotePosition = true;
                return;
            }

            Vector3 delta =
                currentPosition -
                lastRemotePosition;

            delta.y = 0f;

            lastRemotePosition =
                currentPosition;

            if (delta.sqrMagnitude >
                remoteMovementThreshold *
                remoteMovementThreshold)
            {
                lastRemoteMovementTime =
                    Time.time;
            }
        }
    }
}