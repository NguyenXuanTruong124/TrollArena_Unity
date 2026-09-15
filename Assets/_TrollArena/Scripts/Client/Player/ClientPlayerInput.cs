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

        private void Awake()
        {
            networkPlayerMovement = GetComponent<NetworkPlayerMovement>();
            inputActions = new TrollArenaInputActions();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (!IsOwner) return;
            inputActions.Player.Enable();
            Debug.Log(
                $"[INPUT] Local player input enabled. " +
                $"OwnerClientId={OwnerClientId}"
            );
        }

        private void Update()
        {
            if (!IsOwner || !IsSpawned) return;
            Vector2 input = inputActions.Player.Move.ReadValue<Vector2>();
            if (inputActions.Player.TestInvalidMovement.IsPressed())
            {
                input = new Vector2(float.NaN, 1f);
            }
            networkPlayerMovement.SubmitMovementInputRpc(input);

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
