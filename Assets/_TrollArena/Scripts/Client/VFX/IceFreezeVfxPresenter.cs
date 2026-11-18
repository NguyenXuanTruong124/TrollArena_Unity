
using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

public class IceFreezeVfxPresenter : NetworkBehaviour
{
    [SerializeField] private NetworkPlayerState playerState;
    [SerializeField] private GameObject iceFreezeEffect;
    [SerializeField] private GameObject iceBreakPrefab;
    [SerializeField] private Vector3 breakOffset = new(0f, 1f, 0f);
    [SerializeField] private float breakLifetime = 3f;

    private bool wasSlowed;

    private void Awake()
    {
        if (playerState == null)
            playerState = GetComponentInParent<NetworkPlayerState>();

        if (iceFreezeEffect != null)
            iceFreezeEffect.SetActive(false);
    }

    public override void OnNetworkSpawn()
    {
        if (!IsClient || playerState == null)
            return;

        playerState.IsSlowed.OnValueChanged += OnSlowChanged;

        wasSlowed = playerState.IsSlowed.Value;
        SetFreezeVisible(wasSlowed);
    }

    private void OnSlowChanged(bool previous, bool current)
    {
        if (!IsClient)
            return;

        SetFreezeVisible(current);

        if (previous && !current && wasSlowed)
            PlayIceBreak();

        wasSlowed = current;
    }

    private void SetFreezeVisible(bool visible)
    {
        if (iceFreezeEffect != null)
            iceFreezeEffect.SetActive(visible);
    }

    private void PlayIceBreak()
    {
        if (iceBreakPrefab == null)
            return;

        GameObject effect = Instantiate(
            iceBreakPrefab,
            transform.position + breakOffset,
            Quaternion.identity
        );

        Destroy(effect, breakLifetime);
    }

    public override void OnNetworkDespawn()
    {
        if (playerState != null)
            playerState.IsSlowed.OnValueChanged -= OnSlowChanged;

        wasSlowed = false;
        SetFreezeVisible(false);
    }
}
