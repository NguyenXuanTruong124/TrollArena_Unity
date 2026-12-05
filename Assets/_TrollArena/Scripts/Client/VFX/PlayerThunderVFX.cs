using Unity.Netcode;
using UnityEngine;
using TrollArena.Shared.Player;

public class PlayerThunderVfx : NetworkBehaviour
{
    [SerializeField] private GameObject electroHitVfx;
    [SerializeField] private AudioSource electroAudioSource;

    private NetworkPlayerState playerState;

    private void Awake()
    {
        playerState = GetComponent<NetworkPlayerState>();
    }

    public override void OnNetworkSpawn()
    {
        if (playerState == null || electroHitVfx == null)
            return;

        playerState.IsThunderElectroActive.OnValueChanged += OnThunderChanged;

        SetElectroVfx(playerState.IsThunderElectroActive.Value);
    }

    public override void OnNetworkDespawn()
    {
        if (playerState != null)
            playerState.IsThunderElectroActive.OnValueChanged -= OnThunderChanged;

        if (electroHitVfx != null)
            electroHitVfx.SetActive(false);
    }

    private void OnThunderChanged(bool previous, bool current)
    {
        SetElectroVfx(current);
    }

    private void SetElectroVfx(bool active)
    {
        if (electroHitVfx == null) return;
        if (!active)
        {
            if (electroAudioSource != null)
                electroAudioSource.Stop();

            electroHitVfx.SetActive(false);
            return;
        }
        electroHitVfx.SetActive(active);
        foreach (ParticleSystem particle in
             electroHitVfx.GetComponentsInChildren<ParticleSystem>(true))
        {
            particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particle.Play(true);
        }

        if (electroAudioSource != null)
        {
            electroAudioSource.Stop();
            electroAudioSource.Play();
        }
    }
}