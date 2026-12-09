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

        private bool ownerBound;
        public bool ReconnectOwnerReady => IsSpawned && IsOwner && ownerBound && deathOverlay != null;
        public bool PrepareReconnectOwner()
        {
            BindOwner();
            return ReconnectOwnerReady && deathOverlay.ReconcileCurrentState(playerState.IsAlive.Value);
        }
        private void BindOwner()
        {
            if (!IsSpawned || !IsOwner || playerState == null) return;
            if (deathOverlay == null) deathOverlay = FindFirstObjectByType<ClientDeathOverlay>();
            if (!ownerBound)
            {
                playerState.IsAlive.OnValueChanged += OnAliveChanged;
                ownerBound = true;
                if (!playerState.IsAlive.Value) deathOverlay?.ReconcileCurrentState(false);
            }
        }
        private void CleanupOwner()
        {
            if (playerState != null) playerState.IsAlive.OnValueChanged -= OnAliveChanged;
            if (ownerBound) deathOverlay?.ReconcileCurrentState(true);
            ownerBound = false;
        }
        public override void OnNetworkSpawn() { base.OnNetworkSpawn(); BindOwner(); }
        public override void OnGainedOwnership() { base.OnGainedOwnership(); BindOwner(); }
        public override void OnLostOwnership() { CleanupOwner(); base.OnLostOwnership(); }
        public override void OnNetworkDespawn() { CleanupOwner(); base.OnNetworkDespawn(); }
        private void OnDestroy() { CleanupOwner(); }

        private void OnAliveChanged(bool previous, bool current)
        {
            Debug.Log(
                $"[DEATH OVERLAY] IsAlive: {previous} -> {current}"
            );

            if (current) deathOverlay?.ClearReconciledDeath();
            if (TrollArena.Client.Network.ClientReconnectManager.Instance?.InputSuspended ?? false)
            { deathOverlay?.ReconcileCurrentState(current); return; }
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