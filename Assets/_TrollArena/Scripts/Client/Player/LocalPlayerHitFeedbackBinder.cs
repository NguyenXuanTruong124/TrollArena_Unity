using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

public class LocalPlayerHitFeedbackBinder : NetworkBehaviour
{
    private NetworkPlayerHealth health;
    private NetworkPlayerState playerState;
    private PlayerHitFeedbackUI feedbackUI;

    private void Awake()
    {
        health = GetComponent<NetworkPlayerHealth>();
        playerState = GetComponent<NetworkPlayerState>();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (!IsOwner)
            return;

        feedbackUI = FindFirstObjectByType<PlayerHitFeedbackUI>(FindObjectsInactive.Include);

        if (feedbackUI == null)
        {
            Debug.LogWarning("[HIT FEEDBACK] UI not found.");
            return;
        }

        health.Health.OnValueChanged += OnHealthChanged;
        playerState.IsSlowed.OnValueChanged += OnSlowChanged;

        feedbackUI.SetSlowed(playerState.IsSlowed.Value);
    }

    private void OnHealthChanged(int previous, int current)
    {
        if (current < previous)
            feedbackUI.ShowDamage();
    }

    private void OnSlowChanged(bool previous, bool current)
    {
        if (feedbackUI != null) feedbackUI.SetSlowed(current);
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner)
        {
            health.Health.OnValueChanged -= OnHealthChanged;
            playerState.IsSlowed.OnValueChanged -= OnSlowChanged;

            if (feedbackUI != null)
                feedbackUI.SetSlowed(false);
        }

        base.OnNetworkDespawn();
    }
}