using Capstone.Gameplay;
using System;
using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Shared.Item
{
    [RequireComponent(typeof(NetworkObject))]
    public class NetworkAutoPickup : NetworkBehaviour
    {
        [SerializeField]
        private PowerUpDefinition definition;

        public PowerUpDefinition Definition => definition;

        public static event Func<NetworkAutoPickup, NetworkPlayerState, bool>
            ServerPickupRequested;

        private bool consumed;

        public override void OnNetworkSpawn()
        {
            consumed = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            Debug.Log(
        $"[POWERUP TRIGGER] " +
        $"IsServer={IsServer} | " +
        $"IsSpawned={IsSpawned} | " +
        $"Other={other.name}"
    );
            if (!IsServer || !IsSpawned || consumed)
                return;

            if (definition == null)
                return;

            NetworkPlayerState player =
                other.GetComponentInParent<NetworkPlayerState>();

            if (player == null ||
                !player.IsSpawned ||
                !player.IsAlive.Value ||
                player.IsActionDisabled ||
                player.IsInForcedMovement)
                return;

            // Server xử lý hiệu ứng thông qua event.
            var handlers = ServerPickupRequested;
            Debug.Log(
    $"[PICKUP DEBUG] Item={definition.name} | " +
    $"Handlers={handlers?.GetInvocationList().Length ?? 0} | " +
    $"Player={player.OwnerClientId}"
);
            if (handlers == null)
                return;

            bool applied = false;

            foreach (
                Func<NetworkAutoPickup, NetworkPlayerState, bool> handler
                in handlers.GetInvocationList()
            )
            {
                if (handler(this, player))
                {
                    applied = true;
                    break;
                }
            }

            if (!applied) return;

            consumed = true;
            NetworkObject.Despawn(true);
        }
    }
}