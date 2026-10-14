using TrollArena.Shared.Player;
using TrollArena.Client.UI;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Player
{
    public class ClientDeathOverlayTrigger : NetworkBehaviour
    {
        [SerializeField]
        private NetworkPlayerState playerState;

        private ClientDeathOverlay deathOverlay;

        private void Awake()
        {
            if (playerState == null)
                playerState = GetComponent<NetworkPlayerState>();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            Debug.Log(
                $"[DEATH OVERLAY] Spawn | " +
                $"Owner={IsOwner} | " +
                $"ClientId={OwnerClientId}"
            );

            if (!IsOwner || playerState == null)
                return;

            deathOverlay =
                FindFirstObjectByType<ClientDeathOverlay>();

            Debug.Log(
                $"[DEATH OVERLAY] Overlay found: {deathOverlay != null}"
            );

            playerState.IsAlive.OnValueChanged += OnAliveChanged;
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner && playerState != null)
                playerState.IsAlive.OnValueChanged -= OnAliveChanged;

            base.OnNetworkDespawn();
        }

        private void OnAliveChanged(bool previous, bool current)
        {
            Debug.Log(
                $"[DEATH OVERLAY] IsAlive: {previous} -> {current}"
            );

            if (previous && !current)
            {
                if (deathOverlay == null)
                    deathOverlay =
                        FindFirstObjectByType<ClientDeathOverlay>();

                Debug.Log("[DEATH OVERLAY] Play death effect");

                deathOverlay?.PlayDeathEffect();
            }
        }
    }
}