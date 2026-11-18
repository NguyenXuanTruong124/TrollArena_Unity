
using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

public class PlayerShieldVisualController : NetworkBehaviour
{
    [SerializeField] private GameObject shieldVisualRoot;

    private NetworkPlayerState playerState;

    private void Awake()
    {
        playerState = GetComponent<NetworkPlayerState>();

        if (shieldVisualRoot != null)
            shieldVisualRoot.SetActive(false);
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (playerState == null)
            return;

        playerState.IsShieldActive.OnValueChanged += OnShieldChanged;

        // Apply initial synchronized state.
        SetShieldVisual(playerState.IsShieldActive.Value);
    }

    public override void OnNetworkDespawn()
    {
        if (playerState != null)
            playerState.IsShieldActive.OnValueChanged -= OnShieldChanged;

        SetShieldVisual(false);

        base.OnNetworkDespawn();
    }

    private void OnShieldChanged(bool previous, bool current)
    {
        SetShieldVisual(current);
    }

    private void SetShieldVisual(bool active)
    {
        if (shieldVisualRoot == null)
            return;

        if (shieldVisualRoot.activeSelf != active)
            shieldVisualRoot.SetActive(active);
    }
}
