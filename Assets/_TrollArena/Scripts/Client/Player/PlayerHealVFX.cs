using System.Collections;
using TrollArena.Shared.Player;
using UnityEngine;

public class PlayerHealVFX : MonoBehaviour
{
    [SerializeField] private ParticleSystem healParticle;

    private Coroutine playRoutine;

    private void OnEnable()
    {
        NetworkPlayerState.HealEffectReceived += OnHealEffectReceived;
    }

    private void OnDisable()
    {
        NetworkPlayerState.HealEffectReceived -= OnHealEffectReceived;
    }

    private void OnHealEffectReceived(NetworkPlayerState player)
    {
        NetworkPlayerState myPlayer = GetComponentInParent<NetworkPlayerState>();

        if (myPlayer != player)
            return;

        PlayHeal();
    }

    public void PlayHeal()
    {
        if (healParticle == null)
        {
            Debug.LogWarning("[HEAL VFX] Particle missing.");
            return;
        }

        if (playRoutine != null)
            StopCoroutine(playRoutine);

        healParticle.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        healParticle.Play();

        playRoutine = StartCoroutine(StopAfterDelay());
    }

    private IEnumerator StopAfterDelay()
    {
        yield return new WaitForSeconds(1f);

        healParticle.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        playRoutine = null;
    }
}