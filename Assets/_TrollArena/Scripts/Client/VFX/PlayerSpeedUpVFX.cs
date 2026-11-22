using Unity.Netcode;
using UnityEngine;
using TrollArena.Shared.Player;

public class PlayerSpeedUpVfx : NetworkBehaviour
{
    [Header("Speed Up VFX")]
    [SerializeField] private GameObject speedUpVfx;

    private NetworkPlayerState playerState;
    private bool initialized;

    private void Awake()
    {
        playerState = GetComponent<NetworkPlayerState>();
    }

    public override void OnNetworkSpawn()
    {
        if (playerState == null)
        {
            Debug.LogWarning("[SPEED UP] NetworkPlayerState missing.");
            return;
        }

        playerState.IsSpeedUpActive.OnValueChanged += OnSpeedUpChanged;

        initialized = true;

        SetSpeedUpVfx(playerState.IsSpeedUpActive.Value);
    }

    public override void OnNetworkDespawn()
    {
        if (playerState != null && initialized)
        {
            playerState.IsSpeedUpActive.OnValueChanged -= OnSpeedUpChanged;
        }

        initialized = false;

        SetSpeedUpVfx(false);
    }

    private void OnSpeedUpChanged(bool previous, bool current)
    {
        SetSpeedUpVfx(current);
    }

    private void SetSpeedUpVfx(bool active)
    {
        if (speedUpVfx == null) return;

        if (!active)
        {
            speedUpVfx.SetActive(false);
            return;
        }

        speedUpVfx.SetActive(true);

        ParticleSystem[] particles = speedUpVfx.GetComponentsInChildren<ParticleSystem>(true);

        foreach (ParticleSystem particle in particles)
        {
            particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particle.Play(true);
        }
    }
}