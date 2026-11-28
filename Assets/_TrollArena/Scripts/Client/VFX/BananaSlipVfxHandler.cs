
using TrollArena.Shared.Combat;
using Unity.Netcode;
using UnityEngine;

public class BananaSlipVfxHandler : NetworkBehaviour
{
    [Header("Banana Slip VFX")]
    [SerializeField] private ParticleSystem boingVfx;

    private void OnEnable()
    {
        CombatVfxEvents.BananaSlipped += HandleBananaSlip;
    }

    private void OnDisable()
    {
        CombatVfxEvents.BananaSlipped -= HandleBananaSlip;
    }

    private void HandleBananaSlip(ulong playerNetworkObjectId)
    {
        if (!IsSpawned ||
            NetworkObjectId != playerNetworkObjectId)
            return;

        PlaySlipVfx();
    }
    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (boingVfx != null)
        {
            boingVfx.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }
    }

    public void PlaySlipVfx()
    {
        if (boingVfx == null)
        {
            Debug.LogWarning("[BANANA VFX] BOING not assigned.");
            return;
        }

        boingVfx.gameObject.SetActive(true);

        boingVfx.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        boingVfx.Play(true);
    }
}
